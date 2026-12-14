"""Synthetic fixtures verify analysis and rejection; they never become measurement evidence."""
import copy
import csv
import importlib.util
import json
import tempfile
import unittest
from pathlib import Path

spec = importlib.util.spec_from_file_location("analysis", Path(__file__).with_name("Analyze-Benchmark.py"))
analysis = importlib.util.module_from_spec(spec)
spec.loader.exec_module(analysis)


class BenchmarkAnalysisTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix="blackout_benchmark_test_")
        self.folder = Path(self.temp.name)
        self.meta = {"schema": 1, "status": "Completed", "origin": "Automated", "runId": "SYNTHETIC-TEST-ONLY",
                     "editor": False, "development": False, "width": 1920, "height": 1080,
                     "vSyncDisabled": True, "frameRateUncapped": True, "difficulty": "Normal",
                     "counterNames": ["Main Thread", "Draw Calls Count", "GC Allocated In Frame"],
                     "counterUnits": ["TimeNanoseconds", "Count", "Bytes"], "phases": []}
        self.rows = []
        frame = 0
        for name, duration in (("Patrol", 20), ("Cones", 20), ("Contact", 4)):
            self.meta["phases"].append(dict(name=name, frames=duration * 60, measuredSeconds=duration + .01, loadSeconds=2, endReason="DurationReached"))
            for i in range(duration * 60):
                frame += 1
                self.rows.append(dict(phase=name, frame=frame, elapsedSeconds=(i + 1) / 60, frameMs=1000 / 60,
                                      mainThreadNs=8000000, drawCalls=250, allocatedBytes=0, gen0Collections=1,
                                      focused=1, activeGuards=10, combatGuards=2 if name == "Contact" else 0, activeSensors=14, survivors=3))
        self.write()

    def tearDown(self):
        self.temp.cleanup()

    def write(self):
        (self.folder / "report.json").write_text(json.dumps(self.meta), encoding="utf-8")
        with (self.folder / "frames.csv").open("w", newline="", encoding="utf-8") as stream:
            writer = csv.DictWriter(stream, fieldnames=list(self.rows[0]))
            writer.writeheader(); writer.writerows(self.rows)

    def test_percentiles_and_fps_use_frame_times_and_never_certify_reference(self):
        result = analysis.analyze(self.folder)
        self.assertAlmostEqual(result["scenarios"][0]["averageFps"], 60)
        self.assertEqual(analysis.percentile([1, 2, 3, 100], .95), 100)
        self.assertEqual(result["referenceHardwareCertification"], "PENDING")
        self.assertEqual(result["gcPauseUnder2ms"], "PENDING")

    def test_missing_counters_are_null_not_zero_and_gate_is_pending(self):
        self.meta["counterUnits"][1] = "Unavailable"
        for row in self.rows: row["drawCalls"] = -1
        self.write()
        sample = analysis.analyze(self.folder)["scenarios"][0]
        self.assertIsNone(sample["metrics"]["drawCalls"])
        self.assertEqual(sample["localGates"]["drawCallsBelow1500"], "PENDING")

    def test_configured_long_window_and_terminal_interval_are_required(self):
        self.meta["phaseSeconds"] = 30; self.write()
        with self.assertRaisesRegex(ValueError, "requested window"): analysis.analyze(self.folder)
        self.meta["phaseSeconds"] = 20
        self.meta["terminalIntervalIncluded"] = True; self.write()
        with self.assertRaisesRegex(ValueError, "terminal"): analysis.analyze(self.folder)
        for phase in self.meta["phases"]: phase["measuredSeconds"] -= .01
        self.write()
        self.assertEqual(len(analysis.analyze(self.folder)["scenarios"]), 3)

    def test_incomplete_editor_development_wrong_resolution_or_origin_rejected(self):
        original = copy.deepcopy(self.meta)
        for key, value in (("status", "Interrupted"), ("schema", 2), ("editor", True), ("development", True), ("width", 1024), ("origin", "Human")):
            self.meta = dict(original, **{key: value}); self.write()
            with self.assertRaises(ValueError): analysis.analyze(self.folder)

    def test_missing_commit_and_duplicate_frames_rejected(self):
        (self.folder / "report.json").unlink()
        with self.assertRaises(ValueError): analysis.analyze(self.folder)
        self.rows[1]["frame"] = self.rows[0]["frame"]; self.write()
        with self.assertRaisesRegex(ValueError, "duplicate"): analysis.analyze(self.folder)

    def test_nan_truncated_and_inconsistent_duration_rejected(self):
        original = copy.deepcopy(self.rows)
        for key, value in (("frameMs", float("nan")), ("elapsedSeconds", -1), ("frameMs", 10000)):
            self.rows = copy.deepcopy(original); self.rows[1][key] = value; self.write()
            with self.assertRaises(ValueError): analysis.analyze(self.folder)
        self.rows = original[:-1]; self.write()
        with self.assertRaises(ValueError): analysis.analyze(self.folder)

    def test_focus_population_and_stalls_fail_gates_even_with_high_average_fps(self):
        self.rows[0]["frameMs"] = 200
        for row in self.rows[:1200]: row["focused"] = 0; row["activeSensors"] = 13
        self.write()
        sample = analysis.analyze(self.folder)["scenarios"][0]
        self.assertEqual(sample["localGates"]["focused"], "FAIL")
        self.assertEqual(sample["localGates"]["population"], "FAIL")
        self.assertEqual(sample["frameMs"]["max"], 200)
        self.assertEqual(sample["framesOver16_67ms"], 1)

    def test_unordered_phases_and_wrong_units_cannot_hide_measurement_errors(self):
        self.rows[1]["phase"] = "Contact"; self.write()
        with self.assertRaises(ValueError): analysis.analyze(self.folder)
        self.rows[1]["phase"] = "Patrol"; self.meta["counterUnits"][0] = "Bytes"; self.write()
        self.assertIsNone(analysis.analyze(self.folder)["scenarios"][0]["metrics"]["mainThreadNs"])

    def test_native_timings_are_optional_asynchronous_and_missing_gpu_is_null(self):
        for i, row in enumerate(self.rows):
            row.update(timingStamp=i+1, cpuFrameMs=15, mainWorkMs=3, renderWorkMs=4, presentWaitMs=8, gpuMs=0)
        self.write()
        timing = analysis.analyze(self.folder)["scenarios"][0]["frameTiming"]
        self.assertEqual(timing["coverage"], 1)
        self.assertEqual(timing["presentWaitMs"]["mean"], 8)
        self.assertIsNone(timing["gpuMs"])

    def test_duplicate_native_timestamp_and_nonfinite_timings_are_rejected(self):
        for i, row in enumerate(self.rows):
            row.update(timingStamp=i+1, cpuFrameMs=15, mainWorkMs=3, renderWorkMs=4, presentWaitMs=8, gpuMs=5)
        self.rows[1]["timingStamp"] = self.rows[0]["timingStamp"]; self.write()
        with self.assertRaisesRegex(ValueError, "timestamp"): analysis.analyze(self.folder)
        self.rows[1]["timingStamp"] = 2; self.rows[1]["gpuMs"] = float("nan"); self.write()
        with self.assertRaisesRegex(ValueError, "timing"): analysis.analyze(self.folder)


if __name__ == "__main__": unittest.main()
