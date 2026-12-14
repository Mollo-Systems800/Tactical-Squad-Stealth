using BlackoutProtocol.Core;
using Unity.Profiling;
using UnityEngine;

namespace BlackoutProtocol.Combat
{
    [DisallowMultipleComponent]
    public sealed class GuardHitscan : MonoBehaviour
    {
        public const float Range = 30f, Damage = 22f, ShotInterval = 60f / 800f;
        private static readonly ProfilerMarker FireMarker = new ProfilerMarker("Blackout.Guard.Fire");
        [SerializeField] private LayerMask shotMask = (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11);
        private double nextShot, reactionUntil;
        private WeaponController weapon;
        private float profileReaction = -1f;
        public void ConfigureDifficulty(DifficultyProfile profile) => profileReaction = profile != null ? profile.Reaction : -1f;
        private void Awake() => TryGetComponent(out weapon);
        public void Tick(double now) { if (weapon != null) weapon.Tick(now); }

        public void BeginContact(double now, bool hard)
        {
            reactionUntil = now + (profileReaction > 0f ? profileReaction : hard ? 0.4d : 0.6d);
            nextShot = reactionUntil;
        }

        public bool TryFire(double now, Vector3 origin, Vector3 aim, Health target, int samplePoint, float spread = 1f)
        {
            if (weapon != null)
            {
                return now >= reactionUntil && weapon.TryFire(now, origin, aim, target, spread);
            }
            if (now < reactionUntil || now < nextShot || target == null || !target.IsAlive) return false;
            Vector3 ray = aim - origin;
            float distance = ray.magnitude;
            if (!(distance > 0.001f) || distance > Range) return false;
            using (FireMarker.Auto())
            {
                // The ray stops on the first collider. A blocked lane produces no damage or shot.
                if (!Physics.Raycast(origin, ray / distance, out RaycastHit hit, distance + 0.15f, shotMask, QueryTriggerInteraction.Ignore)
                    || hit.collider.GetComponentInParent<Health>() != target)
                {
                    nextShot = now + ShotInterval;
                    return false;
                }
                float scale = Mathf.Lerp(1f, 0.5f, Mathf.InverseLerp(Range * 0.5f, Range, distance));
                float hitMultiplier = samplePoint == 0 ? 2.5f : 1f;
                // Maintain the 800 RPM schedule without replaying several shots after a stalled frame.
                nextShot = now - nextShot >= ShotInterval ? now + ShotInterval : nextShot + ShotInterval;
                if (!target.ApplyDamage(Damage * scale * hitMultiplier, gameObject, torso: samplePoint == 1)) return false;
                EventBus.Publish(new NoiseEvent(origin, 35f, NoiseType.Gunshot, gameObject));
                EventBus.Publish(new ShotFeedbackEvent(gameObject, target.gameObject, origin, ray / distance,
                    hit.point, hit.normal, true, false, 35f));
                return true;
            }
        }
    }
}
