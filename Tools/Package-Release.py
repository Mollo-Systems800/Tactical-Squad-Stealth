#!/usr/bin/env python3
"""Package and verify a completed Windows release, preserving the full Unity runtime."""
import argparse
import hashlib
import json
import os
import re
import struct
import zipfile
from pathlib import Path, PurePosixPath

LABEL = "BlackoutProtocol-v0.1-MVP-rc1-Win64"
REQUIRED = (
    "BlackoutProtocol.exe", "UnityPlayer.dll", "BuildManifest.json",
    "BlackoutProtocol_Data/globalgamemanagers",
    "BlackoutProtocol_Data/Managed/Game.Core.dll",
    "BlackoutProtocol_Data/Managed/Game.Squad.dll",
    "BlackoutProtocol_Data/Managed/Game.Stealth.dll",
    "BlackoutProtocol_Data/Managed/Game.Mission.dll",
    "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll",
)
DOCUMENTS = ("README.txt", "CONTROLES.md", "RELEASE_NOTES.md", "THIRD_PARTY_NOTICES.md", "Feedback.html", "QA_MAQUINA_LIMPIA.md")
LICENSES = ("Kenney-Car-Kit.txt", "Kenney-Factory-Kit.txt", "LiberationSans-OFL.txt", "Unity-UGUI-LICENSE.md")


def digest(path):
    result = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            result.update(block)
    return result.hexdigest()


def assert_x64(path):
    with path.open("rb") as stream:
        if stream.read(2) != b"MZ":
            raise ValueError("Executable is not a Windows PE image")
        stream.seek(0x3C)
        offset = struct.unpack("<I", stream.read(4))[0]
        stream.seek(offset)
        if stream.read(4) != b"PE\0\0" or struct.unpack("<H", stream.read(2))[0] != 0x8664:
            raise ValueError("Executable is not Windows AMD64")


def validate_member(name):
    path = PurePosixPath(name)
    if path.is_absolute() or ".." in path.parts or "\\" in name or ":" in name or not path.parts:
        raise ValueError("Unsafe archive member " + name)


def validate_label(label):
    reserved = {"CON", "PRN", "AUX", "NUL", *("COM" + str(i) for i in range(1, 10)), *("LPT" + str(i) for i in range(1, 10))}
    if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._-]{0,95}", label) or label.endswith(".") or label.split(".")[0].upper() in reserved:
        raise ValueError("Release label must be one safe Windows folder name")


def package(build, kit, output, label=LABEL):
    validate_label(label)
    build, kit, output = Path(build).resolve(), Path(kit).resolve(), Path(output).resolve()
    if output.is_relative_to(build) or output.is_relative_to(kit):
        raise ValueError("Archive output must be outside both input folders")
    for name in REQUIRED:
        if not (build / name).is_file():
            raise ValueError("Missing runtime file " + name)
    manifest = json.loads((build / "BuildManifest.json").read_text(encoding="utf-8-sig"))
    if manifest.get("result") != "Succeeded" or manifest.get("target") != "StandaloneWindows64" or manifest.get("errors") != 0 or manifest.get("buildOptions") != 0:
        raise ValueError("Build manifest does not describe a successful non-development Windows x64 release")
    assert_x64(build / "BlackoutProtocol.exe")
    for name in DOCUMENTS:
        if not (kit / name).is_file():
            raise ValueError("Missing release document " + name)
    for name in LICENSES:
        if not (kit / "LICENSES" / name).is_file():
            raise ValueError("Missing third-party license " + name)
    files, seen = [], set()
    for folder in (build, kit):
        for path in sorted(folder.rglob("*")):
            if not path.is_file():
                continue
            if path.is_symlink() or not path.resolve().is_relative_to(folder):
                raise ValueError("Release may not follow links outside its source folder")
            relative = path.relative_to(folder)
            if any(part.endswith("_DoNotShip") or "DontShip" in part for part in relative.parts) or path.suffix.lower() in (".pdb", ".meta", ".tmp"):
                continue
            member = label + "/" + relative.as_posix()
            validate_member(member)
            if member.casefold() in seen:
                raise ValueError("Duplicate Windows archive path " + member)
            seen.add(member.casefold())
            files.append((path, member))
    total = sum(path.stat().st_size for path, _ in files)
    if total >= 1_000_000_000:
        raise ValueError("Uncompressed release exceeds the GDD 1 GB gate")
    output.parent.mkdir(parents=True, exist_ok=True)
    temporary = output.with_suffix(output.suffix + ".tmp")
    checksums = {member.removeprefix(label + "/"): digest(path) for path, member in files}
    with zipfile.ZipFile(temporary, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for path, member in files:
            archive.write(path, member)
        archive.writestr(label + "/SHA256SUMS.txt", "".join(f"{value}  {name}\n" for name, value in checksums.items()))
    with zipfile.ZipFile(temporary) as archive:
        damaged = archive.testzip()
        if damaged:
            raise ValueError("ZIP CRC failure in " + damaged)
        for name in archive.namelist():
            validate_member(name)
        for name, expected in checksums.items():
            actual = hashlib.sha256()
            with archive.open(label + "/" + name) as stream:
                for block in iter(lambda: stream.read(1024 * 1024), b""):
                    actual.update(block)
            if actual.hexdigest() != expected:
                raise ValueError("ZIP SHA-256 mismatch in " + name)
    os.replace(temporary, output)
    report = dict(label=label, archive=str(output), zipBytes=output.stat().st_size,
                  uncompressedBytes=total, files=len(files), sha256=digest(output),
                  crcVerified=True, allFileHashesVerified=True, windowsAmd64Verified=True)
    output.with_suffix(output.suffix + ".sha256").write_text(f"{report['sha256']}  {output.name}\n", encoding="ascii")
    output.with_suffix(".manifest.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--build", type=Path, default=Path("Builds/Day18"))
    parser.add_argument("--kit", type=Path, default=Path("Release/Kit"))
    parser.add_argument("--label", default=LABEL)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    print(json.dumps(package(args.build, args.kit, args.output or Path("Release") / (args.label + ".zip"), args.label), indent=2))
