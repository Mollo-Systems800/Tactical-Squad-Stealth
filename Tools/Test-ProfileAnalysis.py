"""Synthetic identities test the diagnosis pipeline; these fixtures are never performance evidence."""
import copy
import csv
import importlib.util
import json
import tempfile
import unittest
from pathlib import Path

spec = importlib.util.spec_from_file_location("profile_analysis", Path(__file__).with_name("Analyze-Profile.py"))
analysis = importlib.util.module_from_spec(spec)
spec.loader.exec_module(analysis)


class ProfileAnalysisTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.folder = Path(self.temp.name)
        self.report = dict(schema=1, status="Completed", origin="Automated", development=True, editor=False,
                           profileCapture=True, frameIdentityGuid=analysis.IDENTITY, width=1920, height=1080,
                           difficulty="Normal", phaseSeconds=20, requestedFrameRate=60, runId="SYNTHETIC-ONLY", phases=[])
        self.rows = []
        self.traces = {}
        for p, name in enumerate(analysis.PHASES):
            count = 1200 if p < 2 else 240
            self.report["phases"].append(dict(name=name, frames=count, measuredSeconds=count / 60,
                                             profiledFrames=count, endReason="DurationReached"))
            self.traces[name] = []
            for n in range(count):
                number = p * 2000 + n + 100
                self.rows.append(dict(phase=name, frame=number, frameMs=1000 / 60, elapsedSeconds=(n + 1) / 60,
                                      focused=1, gen0Collections=2, activeGuards=10, activeSensors=14, combatGuards=int(p == 2), survivors=3))
                trace = dict(phase=name, engineFrame=number, rawFrame=n + 25)
                trace.update({key: 0 for key in analysis.FLOATS + analysis.BYTES})
                trace["mainFrameMs"] = 1000 / 60
                self.traces[name].append(trace)
        self.write()

    def tearDown(self):
        self.temp.cleanup()

    def write(self):
        (self.folder / "report.json").write_text(json.dumps(self.report), encoding="utf-8")
        (self.folder / "ProfileExport.txt").write_text(analysis.IDENTITY)
        for path, rows in [("frames.csv", self.rows)] + [(name + "ProfileFrames.csv", rows) for name, rows in self.traces.items()]:
            with (self.folder / path).open("w", newline="", encoding="utf-8") as file:
                writer = csv.DictWriter(file, fieldnames=rows[0].keys())
                writer.writeheader(); writer.writerows(rows)

    def test_exact_identity_and_both_neighbours_are_retained(self):
        self.rows[30]["frameMs"] = 124
        self.traces["Patrol"][29]["mainPresentWaitMs"] = 120
        self.write()
        result = analysis.analyze(self.folder)
        scenario = result["scenarios"][0]
        self.assertEqual(scenario["identityCoverage"], 1)
        self.assertEqual(scenario["framesOver33_33ms"], 1)
        outlier = scenario["outliers"][0]
        self.assertEqual([r["engineFrame"] for r in outlier["cpuContext"]], [129, 130, 131])
        self.assertEqual(outlier["cpuContext"][0]["mainPresentWaitMs"], 120)
        self.assertEqual(outlier["cpuContext"][0]["rawFrame"], 54)
        self.assertIn("sourceSHA256", result)

    def test_raw_indices_are_never_used_as_identity(self):
        for trace in self.traces.values():
            for row in trace: row["rawFrame"] += 9999
        self.write()
        self.assertEqual(analysis.analyze(self.folder)["scenarios"][0]["identityCoverage"], 1)

    def test_duplicate_missing_or_wrong_phase_identities_rejected(self):
        original = copy.deepcopy(self.traces)
        for field, value in (("engineFrame", 100), ("engineFrame", 999999), ("phase", "Cones")):
            self.traces = copy.deepcopy(original)
            self.traces["Patrol"][1][field] = value; self.write()
            with self.assertRaises(ValueError): analysis.analyze(self.folder)

    def test_truncated_trace_and_uncommitted_export_rejected(self):
        self.traces["Cones"] = self.traces["Cones"][:100]; self.write()
        with self.assertRaisesRegex(ValueError, "coverage"): analysis.analyze(self.folder)
        (self.folder / "ProfileExport.txt").unlink()
        with self.assertRaises(FileNotFoundError): analysis.analyze(self.folder)

    def test_release_editor_human_wrong_guid_or_resolution_rejected(self):
        original = copy.deepcopy(self.report)
        for key, value in (("development", False), ("editor", True), ("origin", "Human"), ("frameIdentityGuid", "wrong"), ("width", 1024)):
            self.report = dict(original, **{key: value}); self.write()
            with self.assertRaises(ValueError): analysis.analyze(self.folder)

    def test_nonfinite_cpu_trace_and_incomplete_measurement_rejected(self):
        self.traces["Patrol"][0]["mainFrameMs"] = float("nan"); self.write()
        with self.assertRaises(ValueError): analysis.analyze(self.folder)
        self.traces["Patrol"][0]["mainFrameMs"] = 16
        self.rows.pop(); self.write()
        with self.assertRaises(ValueError): analysis.analyze(self.folder)

    def test_focus_and_census_failures_are_preserved(self):
        self.rows[0]["focused"] = 0; self.rows[0]["activeSensors"] = 12; self.write()
        result = analysis.analyze(self.folder)["scenarios"][0]
        self.assertLess(result["focusedFraction"], 1)
        self.assertFalse(result["populationValid"])

    def test_terminal_interval_is_required_when_build_promises_it(self):
        self.report["terminalIntervalIncluded"] = True; self.write()
        self.assertTrue(analysis.analyze(self.folder)["terminalIntervalIncluded"])
        self.report["phases"][0]["measuredSeconds"] += .1; self.write()
        with self.assertRaisesRegex(ValueError, "terminal"): analysis.analyze(self.folder)

    def test_even_one_missing_identity_is_rejected(self):
        self.traces["Cones"].pop(); self.write()
        with self.assertRaisesRegex(ValueError, "coverage"): analysis.analyze(self.folder)

    def test_chunk_paths_are_validated_and_hashed(self):
        self.report["profileChunkFrames"] = 1200
        for name, rows in self.traces.items():
            chunk = name + "-000.raw"
            (self.folder / chunk).write_bytes(b"SYNTHETIC HASH FIXTURE ONLY")
            for row in rows: row["traceChunk"] = chunk
        self.write()
        result = analysis.analyze(self.folder)
        self.assertEqual(len(result["sourceSHA256"]["Patrol-000.raw"]), 64)
        self.traces["Patrol"][1]["traceChunk"] = "../Patrol-000.raw"; self.write()
        with self.assertRaisesRegex(ValueError, "unsafe"): analysis.analyze(self.folder)


if __name__ == "__main__":
    unittest.main()
