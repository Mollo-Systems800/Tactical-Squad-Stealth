using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    public enum DetectionDifficulty : byte { Normal, Hard }

    public static class DetectionMath
    {
        public const float BaseRate = 50f;
        public const float SuspicionThreshold = 25f;
        public const float ConfirmationThreshold = 100f;
        public const float LossGrace = 1f;
        public const float DecayRate = 15f;

        public static float DistanceFactor(float distance, VisionZone zone, float rangeMultiplier = 1f)
        {
            float range = zone switch
            {
                VisionZone.Foveal => VisionSensor.FovealRange * rangeMultiplier,
                VisionZone.Peripheral => VisionSensor.PeripheralRange * rangeMultiplier,
                VisionZone.Presence => VisionSensor.PresenceRange,
                VisionZone.SecurityCamera => VisionSensor.CameraRange * rangeMultiplier,
                _ => -1f
            };
            if (!(distance >= 0f && distance <= range)) return 0f;
            return distance <= 5f ? 1f : Mathf.Lerp(1f, 0.2f, (distance - 5f) / (range - 5f));
        }

        public static float LightFactor(float level, bool direct)
        {
            if (direct) return 1.6f;
            if (level < 0.25f) return 0.35f;
            return level < 0.6f ? 0.70f : 1.25f;
        }

        public static float ZoneFactor(VisionZone zone) => zone switch
        {
            VisionZone.Foveal or VisionZone.Presence or VisionZone.SecurityCamera => 1f,
            VisionZone.Peripheral => 0.35f,
            _ => 0f
        };

        public static float Rate(float distance, VisionZone zone, float lightLevel, bool directLight, float postureFactor,
            float exposure, DetectionDifficulty difficulty = DetectionDifficulty.Normal, float rangeMultiplier = 1f)
            => RateWithMultiplier(distance, zone, lightLevel, directLight, postureFactor, exposure,
                difficulty == DetectionDifficulty.Hard ? 1.25f : 1f, rangeMultiplier);

        public static float RateWithMultiplier(float distance, VisionZone zone, float lightLevel, bool directLight,
            float postureFactor, float exposure, float difficultyMultiplier, float rangeMultiplier = 1f)
            => (zone == VisionZone.SecurityCamera ? 35f : BaseRate) * DistanceFactor(distance, zone, rangeMultiplier) * LightFactor(lightLevel, directLight) * postureFactor
                * Mathf.Clamp01(exposure) * ZoneFactor(zone) * difficultyMultiplier;
    }

    public struct DetectionProgress
    {
        private float unseenTime;
        public float Value { get; private set; }
        public DetectionStage Stage => Value >= DetectionMath.ConfirmationThreshold ? DetectionStage.Confirmed
            : Value >= DetectionMath.SuspicionThreshold ? DetectionStage.Suspicious
            : Value > 0f ? DetectionStage.Tracking : DetectionStage.Hidden;

        public void Step(bool visible, float rate, float dt)
        {
            if (!(dt > 0f) || float.IsInfinity(dt)) return;
            if (visible)
            {
                unseenTime = 0f;
                Value = Mathf.Min(DetectionMath.ConfirmationThreshold, Value + Mathf.Max(0f, rate) * dt);
                return;
            }

            // Only the part of this interval after the grace period can decay.
            float decayTime = Mathf.Max(0f, dt - (DetectionMath.LossGrace - unseenTime));
            unseenTime = Mathf.Min(DetectionMath.LossGrace, unseenTime + dt);
            Value = Mathf.Max(0f, Value - DetectionMath.DecayRate * decayTime);
        }
    }
}
