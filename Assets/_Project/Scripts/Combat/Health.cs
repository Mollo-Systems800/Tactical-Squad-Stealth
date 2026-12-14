using System;
using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Combat
{
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maximum = 100f;
        private float torsoArmor, headMultiplier = 2.5f;
        private float incomingDamage = 1f;
        public void ConfigureDifficulty(DifficultyProfile profile) => incomingDamage = profile != null ? profile.IncomingDamage : 1f;
        private IDetectable detectable;
        private Transform pose;
        public float Maximum => maximum;
        public float Remaining { get; private set; }
        public bool IsIncapacitated { get; private set; }
        public bool IsAlive => Remaining > 0f && !IsIncapacitated;
        public event Action Died;

        private void Awake()
        {
            Remaining = maximum;
            pose = transform;
            TryGetComponent(out detectable);
        }

        public Vector3 AimPoint
        {
            get
            {
                Transform[] points = detectable?.SamplePoints;
                return points != null && points.Length == 3 && points[1] != null ? points[1].position : pose.position + Vector3.up * 1.15f;
            }
        }

        public void MarkDead() => Remaining = 0f;
        public void Incapacitate() => IsIncapacitated = true;

        public bool ApplyImpact(float damage, Vector3 hitPoint, GameObject source)
        {
            Transform[] points = detectable?.SamplePoints;
            float torso = AimPoint.y;
            float head = points != null && points.Length == 3 && points[0] != null ? points[0].position.y : torso + 0.55f;
            float feet = pose.position.y;
            if (hitPoint.y >= (torso + head) * 0.5f) return ApplyDamage(damage * headMultiplier, source, false);
            if (hitPoint.y < (feet + torso) * 0.5f) return ApplyDamage(damage * 0.7f, source, false);
            return ApplyDamage(damage, source);
        }

        public void Configure(float hitPoints, float armor, bool helmet = false)
        {
            maximum = Mathf.Max(1f, hitPoints);
            Remaining = maximum;
            IsIncapacitated = false;
            torsoArmor = Mathf.Clamp01(armor);
            headMultiplier = helmet ? 1.5f : 2.5f;
        }

        public bool ApplyDamage(float amount, GameObject source, bool torso = true)
        {
            if (!IsAlive || !(amount > 0f) || float.IsInfinity(amount)) return false;
            float applied = Mathf.Min(Remaining, amount * incomingDamage * (torso ? 1f - torsoArmor : 1f));
            if (applied <= 0f) return false;
            Remaining -= applied;
            if (Remaining <= 0f) Died?.Invoke();
            EventBus.Publish(new DamageEvent(gameObject, source, applied, Remaining));
            return true;
        }
    }
}
