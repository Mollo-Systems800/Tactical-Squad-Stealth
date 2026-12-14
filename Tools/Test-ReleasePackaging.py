"""Release integrity tests use synthetic files in temporary directories only."""
import importlib.util
import json
import struct
import tempfile
import unittest
import zipfile
from pathlib import Path

spec = importlib.util.spec_from_file_location("packager", Path(__file__).with_name("Package-Release.py"))
packager = importlib.util.module_from_spec(spec)
spec.loader.exec_module(packager)


class ReleasePackagingTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix="blackout_packaging_test_")
        self.root = Path(self.temporary.name)
        self.build, self.kit = self.root / "build", self.root / "kit"
        for name in packager.REQUIRED:
            target = self.build / name
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(b"SYNTHETIC UNIT TEST FIXTURE")
        self.manifest = dict(result="Succeeded", target="StandaloneWindows64", errors=0, buildOptions=0)
        (self.build / "BuildManifest.json").write_text(json.dumps(self.manifest), encoding="utf-8")
        image = bytearray(128)
        image[:2] = b"MZ"
        struct.pack_into("<I", image, 0x3C, 80)
        image[80:84] = b"PE\0\0"
        struct.pack_into("<H", image, 84, 0x8664)
        (self.build / "BlackoutProtocol.exe").write_bytes(image)
        for name in packager.DOCUMENTS:
            path = self.kit / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text("SYNTHETIC UNIT TEST FIXTURE", encoding="utf-8")
        for name in packager.LICENSES:
            path = self.kit / "LICENSES" / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text("SYNTHETIC UNIT TEST FIXTURE", encoding="utf-8")

    def tearDown(self):
        self.temporary.cleanup()

    def run_package(self, output=None):
        return packager.package(self.build, self.kit, output or self.root / "release.zip")

    def test_complete_runtime_and_hashes_are_verified_and_debug_files_excluded(self):
        debug = self.build / "BlackoutProtocol_BurstDebugInformation_DoNotShip"
        debug.mkdir()
        (debug / "symbols.txt").write_text("not for distribution")
        report = self.run_package()
        self.assertTrue(report["crcVerified"] and report["allFileHashesVerified"] and report["windowsAmd64Verified"])
        with zipfile.ZipFile(report["archive"]) as archive:
            self.assertFalse(any("DoNotShip" in name for name in archive.namelist()))
            self.assertIn(packager.LABEL + "/SHA256SUMS.txt", archive.namelist())
        self.assertTrue(Path(report["archive"] + ".sha256").is_file())

    def test_failed_or_development_build_is_rejected(self):
        for key, value in (("errors", 1), ("buildOptions", 1), ("result", "Failed")):
            manifest = dict(self.manifest, **{key: value})
            (self.build / "BuildManifest.json").write_text(json.dumps(manifest))
            with self.assertRaises(ValueError):
                self.run_package()

    def test_missing_runtime_or_license_is_rejected(self):
        path = self.kit / "LICENSES" / packager.LICENSES[0]
        path.unlink()
        with self.assertRaisesRegex(ValueError, "license"):
            self.run_package()
        (self.build / "UnityPlayer.dll").unlink()
        with self.assertRaisesRegex(ValueError, "runtime"):
            self.run_package()

    def test_wrong_architecture_is_rejected(self):
        path = self.build / "BlackoutProtocol.exe"
        image = bytearray(path.read_bytes())
        struct.pack_into("<H", image, 84, 0x14C)
        path.write_bytes(image)
        with self.assertRaisesRegex(ValueError, "AMD64"):
            self.run_package()

    def test_output_inside_input_and_unsafe_archive_names_are_rejected(self):
        with self.assertRaisesRegex(ValueError, "outside"):
            self.run_package(self.kit / "release.zip")
        for name in ("../bad", "/absolute", "C:/bad", "root\\bad"):
            with self.assertRaises(ValueError):
                packager.validate_member(name)

    def test_case_collisions_are_rejected_for_windows_extraction(self):
        (self.kit / "UnityPlayer.dll").write_text("collision")
        with self.assertRaisesRegex(ValueError, "Duplicate"):
            self.run_package()

    def test_candidate_label_applies_to_archive_root_hashes_and_manifest(self):
        label = "BlackoutProtocol-v0.1-MVP-rc2-Win64"
        report = packager.package(self.build, self.kit, self.root / "rc2.zip", label)
        self.assertEqual(report["label"], label)
        with zipfile.ZipFile(report["archive"]) as archive:
            self.assertTrue(all(name.startswith(label + "/") for name in archive.namelist()))
            self.assertIn(label + "/SHA256SUMS.txt", archive.namelist())

    def test_unsafe_or_reserved_candidate_label_is_rejected(self):
        for label in ("../other", "nested/folder", "CON", "NUL.txt", ".", "candidate.", "C:bad"):
            with self.assertRaises(ValueError): packager.package(self.build, self.kit, self.root / "bad.zip", label)


if __name__ == "__main__":
    unittest.main()
