"""Synthetic fixtures exercise analysis only. They are not human playtest evidence."""
import csv
import importlib.util
import tempfile
import unittest
from pathlib import Path

spec = importlib.util.spec_from_file_location("playtest_analysis", Path(__file__).with_name("Analyze-Playtests.py"))
analysis = importlib.util.module_from_spec(spec)
spec.loader.exec_module(analysis)


class PlaytestAnalysisTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix="blackout_analysis_")
        self.root = Path(self.temporary.name)

    def tearDown(self):
        self.temporary.cleanup()

    def write(self, path, row):
        with path.open("w", encoding="utf-8", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=list(row))
            writer.writeheader()
            writer.writerow(row)

    def attempt(self, index, origin="Human", success=1, route=1, feedback=4, commit=True, revision="gdd-v1"):
        identity = dict(schema="1", attempt=f"fixture-{index}", session=f"session-{index // 2}",
                        participant=f"P{index // 2}", origin=origin, difficulty="Normal", revision=revision,
                        build="SYNTHETIC", started_utc="2026-11-22T00:00:00Z", tuning="fixture-only")
        self.write(self.root / f"fixture-{index}.started.csv", identity)
        if commit:
            self.write(self.root / f"fixture-{index}.summary.csv", dict(identity, elapsed_s="600.5", wall_s="680",
                       success=str(success), outcome="Extracted" if success else "Abandoned", rank="S" if success else "F",
                       peak_alert="1", kia="0", primaries="2", secondaries="10", extracted="3" if success else "0",
                       entry_mask=str(1 << (route - 1)), first_entry=str(route), dropped="0"))
            (self.root / f"fixture-{index}.events.csv").write_text("time_s,event,actor,value,extra,x,y,z\n", encoding="utf-8")
        if feedback is not None:
            self.write(self.root / f"fixture-{index}.feedback.csv", dict(attempt=f"fixture-{index}", fairness=str(feedback)))

    def cohort(self, **kwargs):
        for i in range(6):
            self.attempt(i, route=i % 2 + 1, **kwargs)

    def notes(self, blocker="0"):
        path = self.root / "notes.csv"
        with path.open("w", encoding="utf-8", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=["attempt", "blocker", "notes"])
            writer.writeheader()
            for i in range(6):
                writer.writerow(dict(attempt=f"fixture-{i}", blocker=blocker if i == 0 else "0", notes="SYNTHETIC"))
        return path

    def test_complete_fixture_passes_and_automation_is_excluded(self):
        self.cohort()
        self.attempt(99, origin="Automated", success=0)
        result = analysis.analyze(self.root, qualitative=self.notes())
        self.assertEqual(result["status"], "GO")
        self.assertEqual(result["attempts"], 6)
        self.assertEqual(result["participants"], 3)
        self.assertEqual(result["completion_rate"], 1)

    def test_empty_or_unrated_cohort_is_pending(self):
        self.assertEqual(analysis.analyze(self.root)["status"], "PENDING")
        self.cohort(feedback=None)
        result = analysis.analyze(self.root, qualitative=self.notes())
        self.assertEqual(result["status"], "PENDING")
        self.assertIsNone(result["fairness_participant_mean"])

    def test_interruptions_count_as_failures_and_require_recovery(self):
        self.cohort()
        self.attempt(6, commit=False, feedback=None)
        result = analysis.analyze(self.root, qualitative=self.notes())
        self.assertEqual(result["status"], "PENDING")
        self.assertAlmostEqual(result["completion_rate"], 6 / 7)

    def test_blockers_and_failed_metrics_are_no_go(self):
        self.cohort(success=0, feedback=3)
        result = analysis.analyze(self.root, qualitative=self.notes(blocker="1"))
        self.assertEqual(result["status"], "NO_GO")
        self.assertEqual(result["completion_rate"], 0)
        self.assertFalse(result["gates"]["zero_reported_blockers"])

    def test_mixed_revisions_cannot_be_combined(self):
        self.cohort()
        self.attempt(0, route=1, revision="changed")
        self.assertEqual(analysis.analyze(self.root, qualitative=self.notes())["status"], "PENDING")

    def test_malformed_rating_is_invalid(self):
        self.cohort()
        self.write(self.root / "fixture-0.feedback.csv", dict(attempt="fixture-0", fairness="99"))
        self.assertEqual(analysis.analyze(self.root)["status"], "INVALID")


if __name__ == "__main__":
    unittest.main()
