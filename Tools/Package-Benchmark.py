#!/usr/bin/env python3
"""Distribute only the QA runtime and support files; never mix it with the public MVP ZIP."""
import importlib.util
import argparse
import hashlib
import json
import os
import zipfile
from pathlib import Path

spec = importlib.util.spec_from_file_location("release_integrity", Path(__file__).with_name("Package-Release.py"))
integrity = importlib.util.module_from_spec(spec)
spec.loader.exec_module(integrity)

LABEL = "BlackoutProtocol-D19-QA-1080p"
RUNTIME_DIRS = {"BlackoutProtocol_Data", "MonoBleedingEdge", "D3D12", "D3D11", "LICENSES"}
SUPPORT_FILES = {"BenchmarkBuild.json", "README-Benchmark.md", "Start-Benchmark.cmd", "THIRD_PARTY_NOTICES.md"}
CAPTURE_DIRS = {"benchmarkresults", "playtests", "logs", "captures", "profilecaptures"}
CAPTURE_FILES = {"frames.csv", "report.json", "analysis.json", "profile-analysis.json", "profileexport.txt", "running.txt"}


def reference_identity(archive, qa_manifest):
    archive = Path(archive).resolve()
    commit = json.loads(archive.with_suffix(".manifest.json").read_text(encoding="utf-8-sig"))
    label = commit.get("label", "")
    integrity.validate_label(label)
    actual = integrity.digest(archive)
    if commit.get("sha256") != actual or commit.get("zipBytes") != archive.stat().st_size:
        raise ValueError("Reference release archive differs from its committed identity")
    with zipfile.ZipFile(archive) as source:
        if source.testzip() is not None:
            raise ValueError("Reference release CRC failed")
        manifest = json.loads(source.read(label + "/BuildManifest.json"))
    if (manifest.get("result") != "Succeeded" or manifest.get("errors") != 0
            or manifest.get("buildOptions") != 0 or manifest.get("define") != ""
            or manifest.get("target") != "StandaloneWindows64" or manifest.get("frameTimingStats") is not False):
        raise ValueError("Reference must be the non-instrumented Windows release")
    if (qa_manifest.get("diagnosticProtocol") != 2 or qa_manifest.get("frameTimingStats") is not True
            or qa_manifest.get("target") != manifest["target"] or qa_manifest.get("version") != manifest.get("version")
            or qa_manifest.get("graphicsApis") != manifest.get("graphicsApis")
            or qa_manifest.get("useFlipModelSwapchain") != manifest.get("useFlipModelSwapchain")):
        raise ValueError("QA protocol, version, target or presentation differs from the reference release")
    return dict(label=label, archive=archive.name, sha256=actual, productVersion=manifest["version"],
                note="Integrity-verified reference candidate. This instrumented QA build is distributed separately; this link does not certify source equivalence or external hardware.")


def package(build=Path("Builds/Day19QA"), output=Path("Release/BlackoutProtocol-D19-QA-1080p.zip"), label=LABEL, reference_release=None):
    integrity.validate_label(label)
    build, output = Path(build).resolve(), Path(output).resolve()
    if output.is_relative_to(build):
        raise ValueError("QA archive must be outside the input folder")
    manifest = json.loads((build / "BenchmarkBuild.json").read_text(encoding="utf-8-sig"))
    if manifest.get("result") != "Succeeded" or manifest.get("errors") != 0 or manifest.get("options") != 0 or manifest.get("define") != "BLACKOUT_BENCHMARK":
        raise ValueError("Expected an accepted QA-only Release benchmark build")
    if label != LABEL and reference_release is None:
        raise ValueError("A versioned QA package requires its reference release ZIP")
    reference = reference_identity(reference_release, manifest) if reference_release is not None else None
    if reference is not None:
        candidate = Path(reference_release).resolve()
        protected = {candidate, candidate.with_suffix(".manifest.json"), candidate.with_suffix(candidate.suffix + ".sha256")}
        if output in protected or output.with_suffix(output.suffix + ".tmp") in protected or label == reference["label"]:
            raise ValueError("QA must not overwrite or reuse the public release identity")
    if output.exists() and zipfile.is_zipfile(output):
        with zipfile.ZipFile(output) as existing:
            if any(name.endswith("/BuildManifest.json") for name in existing.namelist()):
                raise ValueError("QA must not overwrite an existing public game archive")
    for name in ("BlackoutProtocol.exe", "UnityPlayer.dll", "BlackoutProtocol_Data/globalgamemanagers",
                 "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll", "BlackoutProtocol_Data/Managed/Game.Diagnostics.dll",
                 "README-Benchmark.md", "Start-Benchmark.cmd", "THIRD_PARTY_NOTICES.md"):
        if not (build / name).is_file():
            raise ValueError("Missing QA runtime/support file " + name)
    for name in integrity.LICENSES:
        if not (build / "LICENSES" / name).is_file():
            raise ValueError("Missing QA license " + name)
    integrity.assert_x64(build / "BlackoutProtocol.exe")
    files, seen = [], set()
    for path in sorted(build.rglob("*")):
        if path.is_symlink() or path.is_junction():
            raise ValueError("QA package cannot follow links")
        if not path.is_file():
            continue
        relative = path.relative_to(build)
        if any(part.endswith("_DoNotShip") or "DontShip" in part or part.lower() in CAPTURE_DIRS for part in relative.parts) or path.suffix.lower() in (".pdb", ".mdb", ".tmp", ".meta", ".log", ".raw") or path.name.lower() in CAPTURE_FILES:
            continue
        # Native runtime roots and explicit support files only. Arbitrary local notes/results never become a package.
        if relative.parts[0] not in RUNTIME_DIRS and not (len(relative.parts) == 1
                and (relative.name in SUPPORT_FILES or path.suffix.lower() in (".exe", ".dll"))):
            continue
        if path.is_symlink() or not path.resolve().is_relative_to(build):
            raise ValueError("QA package cannot follow external links")
        name = label + "/" + relative.as_posix()
        integrity.validate_member(name)
        if name.casefold() in seen:
            raise ValueError("Duplicate Windows QA archive path")
        seen.add(name.casefold())
        files.append((path, name))
    if sum(p.stat().st_size for p, _ in files) >= 1_000_000_000:
        raise ValueError("QA package exceeds the 1 GB limit")
    output.parent.mkdir(parents=True, exist_ok=True)
    temporary = output.with_suffix(output.suffix + ".tmp")
    hashes = {name: integrity.digest(path) for path, name in files}
    encoded_identity = None
    if reference is not None:
        identity = dict(schema=1, purpose="Automated QA only; not Human or the public game", referenceRelease=reference,
                        qaBuild=manifest, qaBuildManifestSHA256=integrity.digest(build / "BenchmarkBuild.json"),
                        executableSHA256=integrity.digest(build / "BlackoutProtocol.exe"))
        encoded_identity = (json.dumps(identity, indent=2) + "\n").encode("utf-8")
        hashes[label + "/REFERENCE_RELEASE.json"] = hashlib.sha256(encoded_identity).hexdigest()
    with zipfile.ZipFile(temporary, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for path, name in files:
            archive.write(path, name)
        if encoded_identity is not None:
            archive.writestr(label + "/REFERENCE_RELEASE.json", encoded_identity)
        archive.writestr(label + "/SHA256SUMS.txt", "".join(f"{h}  {name.removeprefix(label + '/')}\n" for name, h in hashes.items()))
    with zipfile.ZipFile(temporary) as archive:
        if archive.testzip() is not None:
            raise ValueError("QA ZIP CRC failed")
        for name, expected in hashes.items():
            with archive.open(name) as source:
                digest = hashlib.file_digest(source, "sha256").hexdigest()
            if digest != expected:
                raise ValueError("QA ZIP hash mismatch")
    os.replace(temporary, output)
    result = dict(label=label, archive=str(output), sha256=integrity.digest(output), bytes=output.stat().st_size,
                  files=len(hashes), crcVerified=True, allFileHashesVerified=True, referenceRelease=reference,
                  note="QA only. Automated benchmark; distribute the public game candidate separately.")
    output.with_suffix(".manifest.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    output.with_suffix(output.suffix + ".sha256").write_text(f"{result['sha256']}  {output.name}\n", encoding="ascii")
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--build", type=Path, default=Path("Builds/Day19QA"))
    parser.add_argument("--label", default=LABEL)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--reference-release", type=Path)
    args = parser.parse_args()
    print(json.dumps(package(args.build, args.output or Path("Release") / (args.label + ".zip"), args.label, args.reference_release), indent=2))
