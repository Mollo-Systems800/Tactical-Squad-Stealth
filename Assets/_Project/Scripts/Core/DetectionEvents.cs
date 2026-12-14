using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum DetectionStage : byte { Hidden, Tracking, Suspicious, Confirmed }

    public readonly struct DetectionEvidence
    {
        public readonly float Distance, Exposure, LightLevel, PostureFactor, ZoneFactor, Rate;
        public readonly bool DirectLight;

        public DetectionEvidence(float distance, float exposure, float lightLevel, float postureFactor,
            float zoneFactor, float rate, bool directLight)
        {
            Distance = distance;
            Exposure = exposure;
            LightLevel = lightLevel;
            PostureFactor = postureFactor;
            ZoneFactor = zoneFactor;
            Rate = rate;
            DirectLight = directLight;
        }
    }

    public readonly struct DetectionChangedEvent
    {
        public readonly GameObject Observer, Target;
        public readonly float Value;
        public readonly DetectionStage PreviousStage, Stage;
        public readonly bool Visible;
        public readonly DetectionEvidence Evidence;
        // Simulation time of an upward 25/100 crossing, or -1 for other changes.
        public readonly double ThresholdTime;

        public DetectionChangedEvent(GameObject observer, GameObject target, float value, DetectionStage previousStage,
            DetectionStage stage, bool visible, DetectionEvidence evidence, double thresholdTime = -1d)
        {
            Observer = observer;
            Target = target;
            Value = value;
            PreviousStage = previousStage;
            Stage = stage;
            Visible = visible;
            Evidence = evidence;
            ThresholdTime = thresholdTime;
        }
    }

    public readonly struct ObserverDetectionEvent
    {
        public readonly GameObject Observer, Target;
        public readonly float Value;
        public readonly DetectionStage Stage;

        public ObserverDetectionEvent(GameObject observer, GameObject target, float value, DetectionStage stage)
        { Observer = observer; Target = target; Value = value; Stage = stage; }
    }
}
