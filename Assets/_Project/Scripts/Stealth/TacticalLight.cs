using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    [DisallowMultipleComponent, RequireComponent(typeof(Light))]
    public sealed class TacticalLight : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float peakLevel = 1f;
        [SerializeField] private bool providesDirectLight = true;
        [SerializeField, Range(0.01f, 1f)] private float directThreshold = 0.6f;
        [SerializeField] private LayerMask occlusionMask = (1 << 8) | (1 << 10);
        private Light source;
        private Transform pose;

        private void Awake()
        {
            source = GetComponent<Light>();
            pose = transform;
        }
        private void OnEnable() => LightingSampler.Lights.Add(this);
        private void OnDisable() => LightingSampler.Lights.Remove(this);

        public float SampleAt(Vector3 point, out bool direct)
        {
            direct = false;
            if (!isActiveAndEnabled || source == null || !source.isActiveAndEnabled || source.intensity <= 0f
                || (source.type != LightType.Point && source.type != LightType.Spot) || source.range <= 0f) return 0f;

            Vector3 origin = pose.position;
            Vector3 offset = point - origin;
            float distanceSq = offset.sqrMagnitude;
            float rangeSq = source.range * source.range;
            if (distanceSq >= rangeSq) return 0f;
            float distance = Mathf.Sqrt(distanceSq);
            float level = peakLevel * (1f - distanceSq / rangeSq);
            if (distance > 0.001f)
            {
                Vector3 direction = offset / distance;
                if (source.type == LightType.Spot)
                {
                    float dot = Vector3.Dot(pose.forward, direction);
                    float outer = Mathf.Cos(source.spotAngle * 0.5f * Mathf.Deg2Rad);
                    if (dot < outer) return 0f;
                    float inner = Mathf.Cos(source.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
                    if (inner > outer) level *= Mathf.InverseLerp(outer, inner, dot);
                }
                if (level <= 0f || Physics.Raycast(origin, direction, distance, occlusionMask, QueryTriggerInteraction.Ignore))
                    return 0f;
            }
            direct = providesDirectLight && level >= directThreshold;
            return level;
        }
    }
}
