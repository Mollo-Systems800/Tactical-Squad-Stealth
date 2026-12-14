using BlackoutProtocol.Core;
using Unity.Profiling;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    [DefaultExecutionOrder(20), DisallowMultipleComponent, RequireComponent(typeof(VisionSensor))]
    public sealed class DetectionMeter : MonoBehaviour
    {
        private static readonly ProfilerMarker AdvanceMarker = new ProfilerMarker("Blackout.Detection.Advance");
        [SerializeField] private DetectionDifficulty difficulty;
        [SerializeField] private DifficultyProfile difficultyProfile;
        private readonly Track[] tracks = new Track[VisionSensor.CandidateCapacity];
        private VisionSensor vision;
        private GameObject observer;
        private double lastAdvance;

        private struct Track
        {
            public IDetectable Target;
            public Component Body;
            public GameObject TargetObject;
            public DetectionProgress Progress;
            public DetectionEvidence Evidence;
            public int Capture;
            public bool Visible;
        }

        public ObserverDetectionEvent Presentation { get; private set; }
        public DetectionDifficulty Difficulty => difficultyProfile != null
            ? (difficultyProfile.Level == DifficultyLevel.Hard ? DetectionDifficulty.Hard : DetectionDifficulty.Normal) : difficulty;

        public void ConfigureDifficulty(DifficultyProfile profile) => difficultyProfile = profile;

        private void Awake()
        {
            vision = GetComponent<VisionSensor>();
            observer = gameObject;
            Presentation = new ObserverDetectionEvent(observer, null, 0f, DetectionStage.Hidden);
        }

        private void OnEnable()
        {
            lastAdvance = Time.timeAsDouble;
            vision.Sampled += ProcessSnapshot;
            vision.Stopped += Clear;
        }

        private void OnDisable()
        {
            vision.Sampled -= ProcessSnapshot;
            vision.Stopped -= Clear;
            Clear();
        }

        private void Update()
        {
            if (Time.timeScale > 0f) AdvanceTo(Time.timeAsDouble);
        }

        public bool TryGetDetection(IDetectable target, out DetectionChangedEvent detection)
        {
            if (target != null)
            {
                int slot = FindTrack(target, false);
                if (slot >= 0 && IsAvailable(tracks[slot].Body))
                {
                    ref Track track = ref tracks[slot];
                    detection = BuildEvent(in track, track.Progress.Stage);
                    return true;
                }
            }
            detection = default;
            return false;
        }

        private void ProcessSnapshot(double now)
        {
            AdvanceTo(now);
            if (!isActiveAndEnabled || !vision.isActiveAndEnabled) return;
            int capture = vision.SampleCount;
            for (int i = 0; i < vision.ObservationCount; i++)
            {
                VisionObservation observation = vision.GetObservation(i);
                if (!(observation.Target is Component body) || !IsAvailable(body)) continue;
                bool visible = observation.Exposure > 0f;
                int slot = FindTrack(observation.Target, visible);
                if (slot < 0) continue;
                ref Track track = ref tracks[slot];
                if (track.Target == null)
                {
                    track.Target = observation.Target;
                    track.Body = body;
                    track.TargetObject = body.gameObject;
                }
                track.Capture = capture;
                float lightLevel = observation.Target.CurrentLightLevel;
                bool direct = observation.Target is IDirectLightDetectable light && light.IsInDirectTacticalLight;
                float posture = observation.Target.PostureMotionFactor;
                float multiplier = difficultyProfile != null ? difficultyProfile.Detection
                    : difficulty == DetectionDifficulty.Hard ? 1.25f : 1f;
                float rate = DetectionMath.RateWithMultiplier(observation.Distance, observation.Zone, lightLevel, direct, posture,
                    observation.Exposure, multiplier, observation.RangeMultiplier);
                track.Evidence = new DetectionEvidence(observation.Distance, observation.Exposure, lightLevel, posture,
                    DetectionMath.ZoneFactor(observation.Zone), rate, direct);
                SetVisible(ref track, visible);
                if (!isActiveAndEnabled || !vision.isActiveAndEnabled) return;
            }

            for (int i = 0; i < tracks.Length; i++)
            {
                ref Track track = ref tracks[i];
                if (track.Target == null || track.Capture == capture) continue;
                track.Evidence = default;
                SetVisible(ref track, false);
            }
            PublishPresentation();
        }

        private void AdvanceTo(double now)
        {
            double intervalStart = lastAdvance;
            float dt = (float)(now - intervalStart);
            if (!(dt > 0f)) return;
            lastAdvance = now;
            using (AdvanceMarker.Auto())
            {
                for (int i = 0; i < tracks.Length; i++)
                {
                    ref Track track = ref tracks[i];
                    if (track.Target == null) continue;
                    if (!IsAvailable(track.Body)) { Remove(ref track); continue; }

                    float previousValue = track.Progress.Value;
                    DetectionStage previousStage = track.Progress.Stage;
                    track.Progress.Step(track.Visible, track.Evidence.Rate, dt);
                    if (!track.Visible && track.Progress.Value <= 0f)
                    {
                        var lost = BuildEvent(in track, previousStage);
                        track = default;
                        if (previousValue > 0f) EventBus.Publish(lost);
                    }
                    else if (previousValue != track.Progress.Value)
                    {
                        double crossing = -1d;
                        DetectionStage stage = track.Progress.Stage;
                        if (track.Visible && stage > previousStage && stage >= DetectionStage.Suspicious && track.Evidence.Rate > 0f)
                        {
                            float threshold = stage == DetectionStage.Confirmed
                                ? DetectionMath.ConfirmationThreshold : DetectionMath.SuspicionThreshold;
                            crossing = System.Math.Min(now, intervalStart
                                + Mathf.Clamp((threshold - previousValue) / track.Evidence.Rate, 0f, dt));
                        }
                        EventBus.Publish(BuildEvent(in track, previousStage, crossing));
                    }
                }
                PublishPresentation();
            }
        }

        private int FindTrack(IDetectable target, bool allowEmpty)
        {
            int free = -1;
            for (int i = 0; i < tracks.Length; i++)
            {
                if (ReferenceEquals(tracks[i].Target, target)) return i;
                if (free < 0 && tracks[i].Target == null) free = i;
            }
            return allowEmpty ? free : -1;
        }

        private static bool IsAvailable(Component body)
            => body != null && body.gameObject.activeInHierarchy
                && (!(body is Behaviour behaviour) || behaviour.isActiveAndEnabled);

        private void SetVisible(ref Track track, bool visible)
        {
            if (track.Visible == visible) return;
            track.Visible = visible;
            EventBus.Publish(BuildEvent(in track, track.Progress.Stage));
        }

        private DetectionChangedEvent BuildEvent(in Track track, DetectionStage previous, double crossing = -1d)
            => new DetectionChangedEvent(observer, track.TargetObject, track.Progress.Value, previous,
                track.Progress.Stage, track.Visible, track.Evidence, crossing);

        private void Remove(ref Track track)
        {
            var lost = new DetectionChangedEvent(observer, track.TargetObject, 0f, track.Progress.Stage,
                DetectionStage.Hidden, false, default);
            bool report = track.Visible || track.Progress.Value > 0f;
            track = default;
            if (report) EventBus.Publish(lost);
        }

        private void Clear()
        {
            for (int i = 0; i < tracks.Length; i++)
                if (tracks[i].Target != null) Remove(ref tracks[i]);
            lastAdvance = Time.timeAsDouble;
            PublishPresentation();
        }

        private void PublishPresentation()
        {
            float bestValue = 0f;
            GameObject bestTarget = null;
            DetectionStage bestStage = DetectionStage.Hidden;
            bool bestVisible = false;
            for (int i = 0; i < tracks.Length; i++)
            {
                ref Track track = ref tracks[i];
                float value = track.Progress.Value;
                if (value <= 0f || value < bestValue || (value == bestValue && (bestVisible || !track.Visible))) continue;
                bestValue = value;
                bestTarget = track.TargetObject;
                bestStage = track.Progress.Stage;
                bestVisible = track.Visible;
            }
            if (bestValue == Presentation.Value && ReferenceEquals(bestTarget, Presentation.Target)) return;
            Presentation = new ObserverDetectionEvent(observer, bestTarget, bestValue, bestStage);
            EventBus.Publish(Presentation);
        }
    }
}
