using BlackoutProtocol.Core;
using Unity.Profiling;
using UnityEngine;

namespace BlackoutProtocol.Combat
{
    [DisallowMultipleComponent]
    public sealed class WeaponController : MonoBehaviour
    {
        private static readonly ProfilerMarker FireMarker = new ProfilerMarker("Blackout.Weapon.Fire");
        [SerializeField] private WeaponData data;
        [SerializeField] private LayerMask shotMask = (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11);
        private double nextShot, reloadUntil;
        private int consecutive;

        public WeaponData Data => data;
        public int Magazine { get; private set; }
        public int Reserve { get; private set; }
        public bool IsReloading => reloadUntil > 0d;
        public bool CanSustainFire => Magazine > 0 || Reserve > 0;
        public float MaxRange => data == null ? 0f : data.MaxRange;

        private void Awake()
        {
            if (data == null) return;
            Magazine = data.MagazineSize;
            Reserve = data.StartingReserve;
        }

        public void CancelReload() => reloadUntil = 0d;

        public bool RequestReload(double now)
        {
            if (data == null || IsReloading || Reserve <= 0 || Magazine >= data.MagazineSize) return false;
            reloadUntil = now + data.ReloadSeconds;
            consecutive = 0;
            return true;
        }

        public void Tick(double now)
        {
            if (!IsReloading || now < reloadUntil) return;
            int rounds = Mathf.Min(Reserve, data.MagazineSize - Magazine);
            Magazine += rounds;
            Reserve -= rounds;
            reloadUntil = 0d;
        }

        public bool HasLane(Vector3 origin, Vector3 aim, Health target)
        {
            Vector3 ray = aim - origin;
            float distance = ray.magnitude;
            return target != null && target.IsAlive && distance > 0.001f && distance <= MaxRange
                && Physics.Raycast(origin, ray / distance, out RaycastHit hit, distance + 0.3f, shotMask, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Health>() == target;
        }

        public bool TryFire(double now, Vector3 origin, Vector3 aim, Health target, float spreadMultiplier)
        {
            if (data == null || !isActiveAndEnabled || Time.timeScale <= 0f || !CanSustainFire
                || IsReloading || now < nextShot || !HasLane(origin, aim, target)) return false;
            if (Magazine == 0) { RequestReload(now); return false; }

            using (FireMarker.Auto())
            {
                if (now - nextShot >= data.Interval * 2d) consecutive = 0;
                Vector3 forward = (aim - origin).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                if (right.sqrMagnitude < 0.001f) right = Vector3.right;
                Vector3 up = Vector3.Cross(forward, right);
                float spread = data.BaseSpread * spreadMultiplier * (1f + 0.1f * consecutive);
                Vector2 offset = Random.insideUnitCircle * Mathf.Tan(spread * Mathf.Deg2Rad);
                Vector3 direction = (forward + right * offset.x + up * offset.y).normalized;
                nextShot = now - nextShot >= data.Interval ? now + data.Interval : nextShot + data.Interval;
                consecutive = Mathf.Min(consecutive + 1, 10);
                Magazine--;

                bool contact = Physics.Raycast(origin, direction, out RaycastHit hit, data.MaxRange, shotMask, QueryTriggerInteraction.Ignore);
                GameObject damaged = null;
                bool surface = false;
                if (contact)
                {
                    Health struck = hit.collider.GetComponentInParent<Health>();
                    if (struck == target && target.ApplyImpact(data.DamageAt(hit.distance), hit.point, gameObject))
                        damaged = target.gameObject;
                    int layer = hit.collider.gameObject.layer;
                    surface = layer == 8 || layer == 10;
                }
                EventBus.Publish(new NoiseEvent(origin, data.NoiseRadius, NoiseType.Gunshot, gameObject));
                EventBus.Publish(new ShotFeedbackEvent(gameObject, damaged, origin, direction,
                    contact ? hit.point : origin + direction * data.MaxRange, hit.normal, contact, surface, data.NoiseRadius));
                if (Magazine == 0) RequestReload(now);
                return true;
            }
        }
    }
}
