#!/usr/bin/env python3
"""Stage an existing QA runtime without rebuilding gameplay or overwriting a previous capture."""
import argparse
import importlib.util
import json
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
spec = importlib.util.spec_from_file_location("qa_integrity", Path(__file__).with_name("Package-Benchmark.py"))
qa = importlib.util.module_from_spec(spec)
spec.loader.exec_module(qa)


def prepare(build, destination, reference, protocol, kit):
    build, destination, reference, protocol, kit = (Path(p).resolve() for p in (build, destination, reference, protocol, kit))
    if destination == build or destination.is_relative_to(build) or build.is_relative_to(destination):
        raise ValueError("Staging and source must be separate folders")
    if destination.exists():
        raise ValueError("Staging already exists; choose a new folder so captures are preserved")
    manifest = json.loads((build / "BenchmarkBuild.json").read_text(encoding="utf-8-sig"))
    if manifest.get("result") != "Succeeded" or manifest.get("errors") != 0 or manifest.get("options") != 0 or manifest.get("define") != "BLACKOUT_BENCHMARK":
        raise ValueError("Expected an accepted instrumented Release QA build")
    identity = qa.reference_identity(reference, manifest)
    text = protocol.read_text(encoding="utf-8-sig")
    if identity["sha256"] not in text:
        raise ValueError("QA protocol must identify the exact reference candidate hash")
    for path in build.rglob("*"):
        if path.is_symlink() or path.is_junction() or not path.resolve().is_relative_to(build):
            raise ValueError("Staging cannot copy a linked runtime")
    destination.mkdir(parents=True)
    for source in build.iterdir():
        if source.is_symlink() or source.is_junction():
            raise ValueError("Staging cannot follow links")
        if source.is_dir() and source.name in qa.RUNTIME_DIRS - {"LICENSES"}:
            shutil.copytree(source, destination / source.name,
                            ignore=shutil.ignore_patterns("BenchmarkResults", "Playtests", "Logs", "Captures", "*.log", "*.raw", "*.pdb", "*.mdb"))
        elif source.is_file() and (source.suffix.lower() in (".exe", ".dll") or source.name == "BenchmarkBuild.json"):
            shutil.copy2(source, destination / source.name)
    (destination / "README-Benchmark.md").write_text(text, encoding="utf-8")
    shutil.copy2(ROOT / "Tools/Start-ReferenceBenchmark.cmd", destination / "Start-Benchmark.cmd")
    shutil.copy2(kit / "THIRD_PARTY_NOTICES.md", destination / "THIRD_PARTY_NOTICES.md")
    shutil.copytree(kit / "LICENSES", destination / "LICENSES")
    return dict(staging=str(destination), sourceBuild=str(build), sourceBuildLabel=manifest.get("label"),
                referenceRelease=identity, note="Runtime copied unchanged; package and extract before launching Start-Benchmark.cmd.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--build", type=Path, default=ROOT / "Builds/Day22QA")
    parser.add_argument("--destination", type=Path, default=ROOT / "Builds/Day23QA")
    parser.add_argument("--reference-release", type=Path, default=ROOT / "Release/BlackoutProtocol-v0.1-MVP-rc3-Win64.zip")
    parser.add_argument("--protocol", type=Path, default=ROOT / "Docs/Day23ReferenceQA.md")
    parser.add_argument("--kit", type=Path, default=ROOT / "Release/Day22Kit")
    args = parser.parse_args()
    print(json.dumps(prepare(args.build, args.destination, args.reference_release, args.protocol, args.kit), indent=2))
