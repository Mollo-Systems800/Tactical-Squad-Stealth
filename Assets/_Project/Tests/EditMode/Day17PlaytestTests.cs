using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Stealth;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlackoutProtocol.Tests
{
    public sealed class Day17PlaytestTests
    {
        [Test]
        public void ProfilesMatchGddAndHardRangeDoesNotReplaceGuardStateModifier()
        {
            var normal = AssetDatabase.LoadAssetAtPath<DifficultyProfile>("Assets/_Project/Data/Difficulty/Normal.asset");
            var hard = AssetDatabase.LoadAssetAtPath<DifficultyProfile>("Assets/_Project/Data/Difficulty/Hard.asset");
            Assert.That(normal != null && normal.IsValid && hard != null && hard.IsValid, Is.True);
            Assert.That(normal.Vision, Is.EqualTo(1f)); Assert.That(normal.Detection, Is.EqualTo(1f));
            Assert.That(normal.Reaction, Is.EqualTo(0.6f)); Assert.That(normal.Hearing, Is.EqualTo(1f));
            Assert.That(normal.AlertDecay, Is.EqualTo(1f)); Assert.That(normal.IncomingDamage, Is.EqualTo(1f));
            Assert.That(hard.Vision, Is.EqualTo(1.15f)); Assert.That(hard.Detection, Is.EqualTo(1.25f));
            Assert.That(hard.Reaction, Is.EqualTo(0.4f)); Assert.That(hard.Hearing, Is.EqualTo(1.2f));
            Assert.That(hard.AlertDecay, Is.EqualTo(0.7f)); Assert.That(hard.IncomingDamage, Is.EqualTo(1.2f));
            var body = new GameObject("D17 inactive profile test"); body.SetActive(false);
            try
            {
                var vision = body.AddComponent<VisionSensor>();
                var hearing = body.AddComponent<HearingSensor>();
                vision.ConfigureDifficulty(hard); hearing.ConfigureDifficulty(hard);
                vision.RangeMultiplier = 1.15f; hearing.RadiusMultiplier = 1.2f;
                Assert.That(vision.EffectiveRangeMultiplier, Is.EqualTo(1.15f * 1.15f).Within(0.00001f));
                Assert.That(hearing.EffectiveRadiusMultiplier, Is.EqualTo(1.44f).Within(0.00001f));
                Assert.That(VisionSensor.ClassifyCamera(Vector3.forward, Vector3.forward * 20f, out _, hard.Vision), Is.EqualTo(VisionZone.SecurityCamera));
                Assert.That(VisionSensor.ClassifyCamera(Vector3.forward, Vector3.forward * 20f, out _), Is.EqualTo(VisionZone.Outside));
                float baseline = DetectionMath.Rate(4f, VisionZone.Foveal, 0.65f, false, 0.7f, 0.4f);
                Assert.That(DetectionMath.RateWithMultiplier(4f, VisionZone.Foveal, 0.65f, false, 0.7f, 0.4f, hard.Detection), Is.EqualTo(baseline * 1.25f).Within(0.0001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(body); }
        }

        [Test]
        public void EntryCrossingUsesSegmentIntersectionAndRejectsBackwardOrOutsideGate()
        {
            var gate = new PlaytestEntry { Center = Vector3.zero, Inward = Vector3.forward, HalfWidth = 0.85f };
            Assert.That(gate.Crossed(new Vector3(0.4f, 0f, -2f), new Vector3(-0.4f, 0f, 2f)), Is.True);
            Assert.That(gate.Crossed(new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, -2f)), Is.False);
            Assert.That(gate.Crossed(new Vector3(2f, 0f, -2f), new Vector3(2f, 0f, 2f)), Is.False);
            Assert.That(gate.Crossed(new Vector3(0f, 4f, -2f), new Vector3(0f, 4f, 2f)), Is.False);
        }

        [TestCase("P01", true)]
        [TestCase("qa-test_2", true)]
        [TestCase("../P01", false)]
        [TestCase("nombre@correo.com", false)]
        [TestCase("", false)]
        public void ParticipantCodesAreBoundedAndDoNotAcceptPaths(string code, bool expected)
            => Assert.That(PlaytestContext.IsValidParticipant(code), Is.EqualTo(expected));

        [Test]
        public void CsvCommitsInvariantEventsThenSummaryAndOptionalRealRating()
        {
            string folder = Path.GetFullPath("Logs/Day17/EditModeCsv"), id = Guid.NewGuid().ToString("N");
            var attempt = new PlaytestAttempt(folder, id, "test-session", "AUTO", "Automated", "Normal", "gdd-v1", "qa,\"v1\"", "2026-11-22T00:00:00Z", "baseline");
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                Task start = PlaytestCsv.Start(attempt);
                var rows = new[] { new PlaytestRow(1.25, PlaytestEventKind.Position, 0, 0, 80.5f, 1.5f, 0f, -2.5f) };
                var summary = new PlaytestSummary(512.5f, 600f, 1, 1, 0, 2, 10, 3, 1, 1, 0, "Extracted", "S");
                Task write = PlaytestCsv.Complete(start, attempt, rows, rows.Length, summary);
                Assert.That(write.Wait(10000), Is.True);
                string events = File.ReadAllText(Path.Combine(folder, id + ".events.csv"));
                StringAssert.Contains("1.25,Position,0,0,80.5,1.5,0,-2.5", events);
                string result = File.ReadAllText(Path.Combine(folder, id + ".summary.csv"));
                StringAssert.Contains("\"qa,\"\"v1\"\"\"", result);
                StringAssert.Contains(",512.5,600,1,\"Extracted\",\"S\",1,0,2,10,3,1,1,0", result);
                Assert.That(File.Exists(Path.Combine(folder, id + ".feedback.csv")), Is.False);
                Assert.That(PlaytestCsv.Feedback(write, attempt, 4).Wait(10000), Is.True);
                StringAssert.Contains("\"" + id + "\",4", File.ReadAllText(Path.Combine(folder, id + ".feedback.csv")));
                Assert.That(File.Exists(Path.Combine(folder, id + ".summary.csv.tmp")), Is.False);
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }

        [Test]
        public void WriteFailureNeverPublishesASuccessfulSummary()
        {
            string blocked = Path.GetFullPath("Logs/Day17/blocked-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.GetDirectoryName(blocked)); File.WriteAllText(blocked, "This is a file, not an output directory.");
            try
            {
                var attempt = new PlaytestAttempt(blocked, "test", "test", "AUTO", "Automated", "Normal", "test", "test", "test", "test");
                Task write = PlaytestCsv.Complete(PlaytestCsv.Start(attempt), attempt, Array.Empty<PlaytestRow>(), 0, default);
                Assert.Throws<AggregateException>(() => write.Wait(10000));
                Assert.That(write.IsFaulted, Is.True);
                Assert.That(File.Exists(Path.Combine(blocked, "test.summary.csv")), Is.False);
            }
            finally { File.Delete(blocked); }
        }
    }
}
