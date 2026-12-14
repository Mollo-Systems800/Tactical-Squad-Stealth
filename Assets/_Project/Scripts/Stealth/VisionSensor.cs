using BlackoutProtocol.Core;
using Unity.Profiling;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    public enum VisionZone : byte { Outside, Foveal, Peripheral, Presence, SecurityCamera }

    public readonly struct VisionObservation
    {
        public readonly IDetectable Target;
        public readonly VisionZone Zone;
        public readonly float Distance, Exposure, RangeMultiplier;
        // Bit 0 is head, 1 torso, 2 feet.
        public readonly byte VisiblePoints;

        public VisionObservation(IDetectable target, VisionZone zone, float distance, float exposure, byte visiblePoints,
            float rangeMultiplier = 1f)
        { Target = target; Zone = zone; Distance = distance; Exposure = exposure; VisiblePoints = visiblePoints; RangeMultiplier = rangeMultiplier; }
    }

    [DisallowMultipleComponent]
    public sealed class VisionSensor : MonoBehaviour
    {
        public const float FovealAngle = 70f, PeripheralAngle = 140f;
        public const float FovealRange = 20f, PeripheralRange = 10f, PresenceRange = 1.5f;
        public const double SamplePeriod = 0.1;
        public const int PhaseCount = 6;
        internal const int CandidateCapacity = 32;
        private static readonly float FovealDot = Mathf.Cos(FovealAngle * 0.5f * Mathf.Deg2Rad);
        private static readonly float PeripheralDot = Mathf.Cos(PeripheralAngle * 0.5f * Mathf.Deg2Rad);
        private static readonly ProfilerMarker SampleMarker = new ProfilerMarker("Blackout.Vision.Sample");

        [SerializeField, Min(0)] private int sensorId;
        [SerializeField] private bool securityCamera;
        public const float CameraRange = 18f;
        private const float CameraDot = 0.8660254f;
        [SerializeField] private Transform eye;
        [SerializeField] private LayerMask targetMask = 1 << 9;
        [SerializeField] private LayerMask occlusionMask = (1 << 8) | (1 << 10);
        private readonly Collider[] candidates = new Collider[CandidateCapacity];
        private readonly VisionObservation[] observations = new VisionObservation[CandidateCapacity];
        private double nextSample;
        private float difficultyRange = 1f;

        public int SensorId => sensorId;
        public bool IsSecurityCamera => securityCamera;
        public float RangeMultiplier { get; set; } = 1f;
        public float EffectiveRangeMultiplier => RangeMultiplier * difficultyRange;
        public void ConfigureDifficulty(DifficultyProfile profile) => difficultyRange = profile != null ? profile.Vision : 1f;
        public Vector3 EyePosition => eye != null ? eye.position : transform.position;
        public int SampleCount { get; private set; }
        public int ObservationCount { get; private set; }
        public bool CandidateBufferSaturated { get; private set; }
        public event System.Action<double> Sampled;
        public event System.Action Stopped;

        private void OnEnable()
        {
            if (eye == null)
            {
                Debug.LogError("VisionSensor requires an eye transform.", this);
                enabled = false;
                return;
            }
            nextSample = NextSampleAfter(Time.timeAsDouble, sensorId);
        }

        private void OnDisable()
        {
            ClearResults();
            Stopped?.Invoke();
        }

        private void Update()
        {
            double now = Time.timeAsDouble;
            if (Time.timeScale <= 0f || now < nextSample) return;
            nextSample = NextSampleAfter(now, sensorId);
            Capture();
            Sampled?.Invoke(now);
        }

        internal static double NextSampleAfter(double now, int id)
        {
            double offset = id % PhaseCount * SamplePeriod / PhaseCount;
            double next = (System.Math.Floor((now - offset) / SamplePeriod) + 1d) * SamplePeriod + offset;
            return next > now + 1e-9 ? next : next + SamplePeriod;
        }

        public bool TryGetObservation(IDetectable target, out VisionObservation observation)
        {
            for (int i = 0; i < ObservationCount; i++)
            {
                if (!ReferenceEquals(observations[i].Target, target)) continue;
                observation = observations[i];
                return true;
            }
            observation = default;
            return false;
        }

        public VisionObservation GetObservation(int index)
        {
            if ((uint)index >= (uint)ObservationCount) throw new System.ArgumentOutOfRangeException(nameof(index));
            return observations[index];
        }

        internal void Capture()
        {
            using (SampleMarker.Auto())
            {
                ClearResults();
                Vector3 origin = transform.position;
                float rangeMultiplier = EffectiveRangeMultiplier;
                int count = Physics.OverlapSphereNonAlloc(origin, (securityCamera ? CameraRange : FovealRange) * rangeMultiplier, candidates, targetMask, QueryTriggerInteraction.Collide);
                CandidateBufferSaturated = count == candidates.Length;
                Vector3 forward = transform.forward;
                Vector3 eyePosition = EyePosition;
                for (int i = 0; i < count; i++)
                {
                    Collider candidate = candidates[i];
                    candidates[i] = null;
                    if (candidate == null) continue;
                    IDetectable target = candidate.GetComponentInParent<IDetectable>();
                    if (!(target is Component component) || component == null || !component.gameObject.activeInHierarchy
                        || (component is Behaviour behaviour && !behaviour.isActiveAndEnabled)
                        || TryGetObservation(target, out _)) continue;
                    Vector3 offset = component.transform.position - origin;
                    float distance;
                    VisionZone zone = securityCamera ? ClassifyCamera(forward, offset, out distance, rangeMultiplier)
                        : Classify(forward, offset, out distance, rangeMultiplier);
                    if (zone == VisionZone.Outside) continue;
                    Transform[] points = target.SamplePoints;
                    float[] weights = target.SampleWeights;
                    if (points == null || weights == null || points.Length != 3 || weights.Length != 3) continue;

                    float exposure = 0f;
                    byte visiblePoints = 0;
                    for (int j = 0; j < 3; j++)
                    {
                        if (points[j] == null) continue;
                        Vector3 ray = points[j].position - eyePosition;
                        float length = ray.magnitude;
                        if (length > 0.001f && ClipRay(eyePosition, ray / length, length) < length) continue;
                        exposure += weights[j];
                        visiblePoints |= (byte)(1 << j);
                    }
                    observations[ObservationCount++] = new VisionObservation(target, zone, distance, Mathf.Clamp01(exposure),
                        visiblePoints, rangeMultiplier);
                }
                SampleCount++;
            }
        }

        private void ClearResults()
        {
            System.Array.Clear(observations, 0, ObservationCount);
            ObservationCount = 0;
            CandidateBufferSaturated = false;
        }

        public static VisionZone Classify(Vector3 forward, Vector3 offset, out float distance, float rangeMultiplier = 1f)
        {
            distance = offset.magnitude;
            if (distance <= PresenceRange) return VisionZone.Presence;
            if (distance > FovealRange * rangeMultiplier) return VisionZone.Outside;
            offset.y = forward.y = 0f;
            float dot = Vector3.Dot(forward.normalized, offset.normalized);
            if (dot >= FovealDot) return VisionZone.Foveal;
            return distance <= PeripheralRange * rangeMultiplier && dot >= PeripheralDot ? VisionZone.Peripheral : VisionZone.Outside;
        }

        public static VisionZone ClassifyCamera(Vector3 forward, Vector3 offset, out float distance, float rangeMultiplier = 1f)
        {
            distance = offset.magnitude;
            forward.y = offset.y = 0f;
            return distance <= CameraRange * rangeMultiplier && Vector3.Dot(forward.normalized, offset.normalized) >= CameraDot
                ? VisionZone.SecurityCamera : VisionZone.Outside;
        }

        public float ClipRay(Vector3 origin, Vector3 direction, float distance)
            => Physics.Raycast(origin, direction, out RaycastHit hit, distance, occlusionMask, QueryTriggerInteraction.Ignore)
                ? hit.distance : distance;

        private void OnDrawGizmosSelected()
        {
            if (eye == null) return;
            if (securityCamera) { DrawArc(-30f, 30f, CameraRange, Color.cyan); return; }
            DrawArc(-70f, -35f, PeripheralRange, new Color(1f, 0.72f, 0.17f));
            DrawArc(35f, 70f, PeripheralRange, new Color(1f, 0.72f, 0.17f));
            DrawArc(-35f, 35f, FovealRange, new Color(1f, 0.35f, 0.18f));
        }

        private void DrawArc(float start, float end, float range, Color color)
        {
            range *= EffectiveRangeMultiplier;
            Gizmos.color = color;
            Vector3 origin = EyePosition;
            Vector3 previous = origin;
            const int segments = 14;
            for (int i = 0; i <= segments; i++)
            {
                Vector3 direction = Quaternion.AngleAxis(Mathf.Lerp(start, end, i / (float)segments), Vector3.up) * transform.forward;
                Vector3 point = origin + direction * ClipRay(origin, direction, range);
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
            Gizmos.DrawLine(previous, origin);
        }
    }
}
