using BlackoutProtocol.Core;
using BlackoutProtocol.Stealth;
using NUnit.Framework;

namespace BlackoutProtocol.Tests
{
    public sealed class Day6DetectionMathTests
    {
        [TestCase(0.8f, 1f, 1f, 45.8f)]
        [TestCase(0.12f, 0.6f, 1f, 7.7f)]
        [TestCase(0.8f, 1.6f, 1f, 73.3f)]
        [TestCase(0.42f, 0.6f, 0.4f, 6.2f)]
        public void NormalFovealCalibrationMatchesGddRates(float light, float posture, float exposure, float expected)
        {
            float rate = DetectionMath.Rate(10f, VisionZone.Foveal, light, false, posture, exposure);
            Assert.That(rate, Is.EqualTo(expected).Within(expected * 0.01f));
        }

        [Test]
        public void LightBandsAndDirectBeamHaveExplicitBoundaries()
        {
            Assert.That(DetectionMath.LightFactor(0.249f, false), Is.EqualTo(0.35f));
            Assert.That(DetectionMath.LightFactor(0.25f, false), Is.EqualTo(0.70f));
            Assert.That(DetectionMath.LightFactor(0.599f, false), Is.EqualTo(0.70f));
            Assert.That(DetectionMath.LightFactor(0.6f, false), Is.EqualTo(1.25f));
            Assert.That(DetectionMath.LightFactor(0.6f, true), Is.EqualTo(1.6f));
        }

        [Test]
        public void DetectionUsesZoneRangeHardMultiplierAndStationaryCrouch()
        {
            Assert.That(DetectionMath.DistanceFactor(5f, VisionZone.Foveal), Is.EqualTo(1f));
            Assert.That(DetectionMath.DistanceFactor(20f, VisionZone.Foveal), Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(DetectionMath.DistanceFactor(10f, VisionZone.Peripheral), Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(DetectionMath.DistanceFactor(1.5f, VisionZone.Presence), Is.EqualTo(1f));
            Assert.That(DetectionMath.DistanceFactor(1.51f, VisionZone.Presence), Is.Zero);
            Assert.That(DetectionMath.DistanceFactor(22f, VisionZone.Foveal, 1.15f), Is.GreaterThan(0.2f));
            Assert.That(DetectionMath.DistanceFactor(23.01f, VisionZone.Foveal, 1.15f), Is.Zero);
            Assert.That(DetectionMath.Rate(10.1f, VisionZone.Peripheral, 1f, true, 1.6f, 1f), Is.Zero);
            Assert.That(DetectionMath.Rate(5f, VisionZone.Peripheral, 0.8f, false, 1f, 1f, DetectionDifficulty.Hard),
                Is.EqualTo(50f * 0.35f * 1.25f * 1.25f).Within(0.0001f));
            Assert.That(DetectionMath.Rate(10f, VisionZone.Foveal, 0.42f, false, 0.4f, 0.4f),
                Is.EqualTo(4.1067f).Within(0.001f));
        }

        [Test]
        public void GraceCountsOnlyUnseenTimeAndResetsOnReacquisition()
        {
            var progress = new DetectionProgress();
            progress.Step(true, 50f, 0.5f);
            Assert.That(progress.Stage, Is.EqualTo(DetectionStage.Suspicious));
            progress.Step(false, 0f, 0.8f);
            progress.Step(false, 0f, 0f);
            Assert.That(progress.Value, Is.EqualTo(25f));
            progress.Step(false, 0f, 0.4f);
            Assert.That(progress.Value, Is.EqualTo(22f).Within(0.0001f));
            progress.Step(true, 50f, 0.1f);
            progress.Step(false, 0f, 1f);
            Assert.That(progress.Value, Is.EqualTo(27f).Within(0.0001f));
            progress.Step(true, 50f, 5f);
            Assert.That(progress.Value, Is.EqualTo(100f));
            Assert.That(progress.Stage, Is.EqualTo(DetectionStage.Confirmed));
            progress.Step(false, 0f, 8f);
            Assert.That(progress.Stage, Is.EqualTo(DetectionStage.Hidden));
        }
    }
}
