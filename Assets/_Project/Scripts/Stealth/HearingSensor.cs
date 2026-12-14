using System;
using BlackoutProtocol.Core;
using Unity.Profiling;
using UnityEngine;

namespace BlackoutProtocol.Stealth
{
    [DisallowMultipleComponent]
    public sealed class HearingSensor : MonoBehaviour
    {
        private const int HitCapacity = 32;
        private static readonly ProfilerMarker HearMarker = new ProfilerMarker("Blackout.Hearing.Receive");
        [SerializeField] private LayerMask occlusionMask = (1 << 8) | (1 << 10);
        [SerializeField, Min(0f)] private float earHeight = 1.55f;
        private readonly RaycastHit[] hits = new RaycastHit[HitCapacity];
        private float difficultyRadius = 1f;

        public float RadiusMultiplier { get; set; } = 1f;
        public float EffectiveRadiusMultiplier => RadiusMultiplier * difficultyRadius;
        public void ConfigureDifficulty(DifficultyProfile profile) => difficultyRadius = profile != null ? profile.Hearing : 1f;
        public event Action<GuardHeardNoiseEvent> Heard;

        private void OnEnable() => NoiseSystem.Broadcast += Receive;
        private void OnDisable() => NoiseSystem.Broadcast -= Receive;

        public static float EffectiveDistance(float distance, int walls)
            => distance * (1f + 0.5f * Mathf.Clamp(walls, 0, 2));

        private void Receive(NoiseEvent noise)
        {
            using (HearMarker.Auto())
            {
                if (!isActiveAndEnabled || noise.Source == gameObject) return;
                Vector3 root = transform.position;
                float radius = noise.Radius * EffectiveRadiusMultiplier;
                float distanceSq = (root - noise.Position).sqrMagnitude;
                if (!(radius > 0f) || distanceSq >= radius * radius) return;
                int walls = CountWalls(root + Vector3.up * earHeight, noise.Position + Vector3.up * 0.12f);
                float distance = EffectiveDistance(Mathf.Sqrt(distanceSq), walls);
                if (distance >= radius) return;
                var heard = new GuardHeardNoiseEvent(gameObject, in noise, distance, radius, walls);
                Heard?.Invoke(heard);
                EventBus.Publish(heard);
            }
        }

        private int CountWalls(Vector3 origin, Vector3 end)
        {
            Vector3 ray = end - origin;
            float length = ray.magnitude;
            if (length <= 0.001f) return 0;
            int count = Physics.RaycastNonAlloc(origin, ray / length, hits, length, occlusionMask, QueryTriggerInteraction.Ignore);
            // The returned subset is unspecified when full. Use the maximum attenuation.
            if (count == hits.Length) return 2;
            Component first = null;
            for (int i = 0; i < count; i++)
            {
                Collider hit = hits[i].collider;
                if (hit == null) continue;
                Component key = hit.GetComponentInParent<AcousticObstacle>();
                if (key == null)
                {
                    Rigidbody body = hit.attachedRigidbody;
                    key = body != null ? (Component)body : hit.transform;
                }
                if (first == null) first = key;
                else if (first != key) return 2;
            }
            return first != null ? 1 : 0;
        }
    }
}
