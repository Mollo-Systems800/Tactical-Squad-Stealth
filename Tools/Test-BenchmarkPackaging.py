"""Ensure portable QA packages cannot be confused with the MVP or include captured session data."""
import importlib.util
import json
import struct
import tempfile
import unittest
import zipfile
import hashlib
from pathlib import Path

spec = importlib.util.spec_from_file_location("qa_packager", Path(__file__).with_name("Package-Benchmark.py"))
qa = importlib.util.module_from_spec(spec)
spec.loader.exec_module(qa)


class BenchmarkPackagingTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix="blackout_qa_packaging_")
        self.root = Path(self.temp.name)
        self.build = self.root / "build"
        names = ("BlackoutProtocol.exe", "UnityPlayer.dll", "BlackoutProtocol_Data/globalgamemanagers",
                 "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll", "BlackoutProtocol_Data/Managed/Game.Diagnostics.dll",
                 "README-Benchmark.md", "Start-Benchmark.cmd", "THIRD_PARTY_NOTICES.md")
        for name in names + tuple("LICENSES/" + name for name in qa.integrity.LICENSES):
            p = self.build / name; p.parent.mkdir(parents=True, exist_ok=True); p.write_bytes(b"SYNTHETIC TEST ONLY")
        pe = bytearray(128); pe[:2] = b"MZ"; struct.pack_into("<I", pe, 0x3C, 80)
        pe[80:84] = b"PE\0\0"; struct.pack_into("<H", pe, 84, 0x8664)
        (self.build / "BlackoutProtocol.exe").write_bytes(pe)
        self.manifest = dict(result="Succeeded", errors=0, options=0, define="BLACKOUT_BENCHMARK")
        self.write_manifest()

    def tearDown(self): self.temp.cleanup()

    def write_manifest(self):
        (self.build / "BenchmarkBuild.json").write_text(json.dumps(self.manifest), encoding="utf-8")

    def package(self): return qa.package(self.build, self.root / "qa.zip")

    def test_success_verifies_runtime_and_excludes_results_logs_and_symbols(self):
        for name in ("BenchmarkResults/attempt/frames.csv", "Player.log", "symbols.pdb", "QA_DoNotShip/debug.txt"):
            p = self.build / name; p.parent.mkdir(parents=True, exist_ok=True); p.write_bytes(b"DO NOT DISTRIBUTE")
        report = self.package()
        self.assertTrue(report["crcVerified"] and report["allFileHashesVerified"])
        with zipfile.ZipFile(report["archive"]) as archive:
            self.assertFalse(any("BenchmarkResults" in n or n.endswith((".log", ".pdb")) or "DoNotShip" in n for n in archive.namelist()))
            self.assertTrue(any(n.endswith("Game.Diagnostics.dll") for n in archive.namelist()))

    def test_failed_development_and_non_qa_builds_rejected(self):
        for key, value in (("errors", 1), ("options", 1), ("define", ""), ("result", "Failed")):
            previous = self.manifest[key]; self.manifest[key] = value; self.write_manifest()
            with self.assertRaises(ValueError): self.package()
            self.manifest[key] = previous

    def test_missing_diagnostics_license_and_output_inside_input_rejected(self):
        with self.assertRaises(ValueError): qa.package(self.build, self.build / "qa.zip")
        p = self.build / "BlackoutProtocol_Data/Managed/Game.Diagnostics.dll"; p.unlink()
        with self.assertRaises(ValueError): self.package()
        p.write_bytes(b"SYNTHETIC")
        (self.build / "LICENSES" / qa.integrity.LICENSES[0]).unlink()
        with self.assertRaises(ValueError): self.package()

    def make_reference(self):
        self.manifest.update(diagnosticProtocol=2, frameTimingStats=True, target="StandaloneWindows64", version="0.1.0",
                             graphicsApis=["Direct3D11", "Direct3D12"], useFlipModelSwapchain=False)
        self.write_manifest()
        label = "BlackoutProtocol-v0.1-MVP-rc3-Win64"
        path = self.root / (label + ".zip")
        build = dict(self.manifest, result="Succeeded", define="", frameTimingStats=False, buildOptions=0)
        with zipfile.ZipFile(path, "w") as archive:
            archive.writestr(label + "/BuildManifest.json", json.dumps(build))
        path.with_suffix(".manifest.json").write_text(json.dumps(dict(label=label, sha256=hashlib.sha256(path.read_bytes()).hexdigest(), zipBytes=path.stat().st_size)), encoding="utf-8")
        return path

    def test_versioned_package_records_reference_and_hashes_generated_identity(self):
        reference = self.make_reference()
        report = qa.package(self.build, self.root / "current.zip", "BlackoutProtocol-rc3-QA-1080p", reference)
        self.assertEqual(report["referenceRelease"]["sha256"], hashlib.sha256(reference.read_bytes()).hexdigest())
        with zipfile.ZipFile(report["archive"]) as archive:
            root = "BlackoutProtocol-rc3-QA-1080p/"
            identity = archive.read(root + "REFERENCE_RELEASE.json")
            checksums = archive.read(root + "SHA256SUMS.txt").decode()
            self.assertIn(hashlib.sha256(identity).hexdigest() + "  REFERENCE_RELEASE.json", checksums)
            self.assertEqual(json.loads(identity)["qaBuild"]["define"], "BLACKOUT_BENCHMARK")

    def test_unsafe_labels_and_missing_reference_rejected(self):
        for label in ("../QA", "CON", "folder/QA", "QA."):
            with self.assertRaises(ValueError): qa.package(self.build, self.root / "out.zip", label)
        with self.assertRaisesRegex(ValueError, "reference release"):
            qa.package(self.build, self.root / "out.zip", "BlackoutProtocol-rc3-QA-1080p")

    def test_reference_hash_target_renderer_and_version_must_match(self):
        reference = self.make_reference()
        original = dict(self.manifest)
        for key, value in (("version", "wrong"), ("graphicsApis", ["Direct3D12"]), ("target", "Android"), ("useFlipModelSwapchain", True), ("diagnosticProtocol", 1)):
            self.manifest = dict(original, **{key: value}); self.write_manifest()
            with self.assertRaises(ValueError): qa.package(self.build, self.root / "out.zip", "QA-current", reference)
        self.manifest = original; self.write_manifest()
        reference.write_bytes(reference.read_bytes() + b"tampered")
        with self.assertRaisesRegex(ValueError, "identity"):
            qa.package(self.build, self.root / "out.zip", "QA-current", reference)

    def test_qa_cannot_overwrite_public_candidate_or_reuse_its_label(self):
        reference = self.make_reference()
        before = reference.read_bytes()
        with self.assertRaises(ValueError): qa.package(self.build, reference, "QA-current", reference)
        with self.assertRaises(ValueError): qa.package(self.build, reference.with_suffix(".manifest.json"), "QA-current", reference)
        with self.assertRaises(ValueError): qa.package(self.build, self.root / "out.zip", reference.stem, reference)
        with self.assertRaises(ValueError): qa.package(self.build, reference)
        self.assertEqual(reference.read_bytes(), before)

    def test_local_capture_files_excluded_and_native_support_preserved(self):
        for name in ("Playtests/P01.csv", "notes.json", "participant.csv", "BlackoutProtocol_Data/Playtests/P01.csv", "Captures/report.json"):
            path = self.build / name; path.parent.mkdir(parents=True, exist_ok=True); path.write_text("PRIVATE SYNTHETIC FIXTURE")
        for name in ("dstorage.dll", "dstoragecore.dll", "D3D12/D3D12Core.dll"):
            path = self.build / name; path.parent.mkdir(parents=True, exist_ok=True); path.write_bytes(b"NATIVE FIXTURE")
        report = self.package()
        with zipfile.ZipFile(report["archive"]) as archive:
            self.assertFalse(any("P01" in n or n.endswith(("notes.json", "participant.csv")) for n in archive.namelist()))
            self.assertTrue(any(n.endswith("dstoragecore.dll") for n in archive.namelist()))
            self.assertTrue(any(n.endswith("D3D12/D3D12Core.dll") for n in archive.namelist()))
if __name__ == "__main__": unittest.main()
