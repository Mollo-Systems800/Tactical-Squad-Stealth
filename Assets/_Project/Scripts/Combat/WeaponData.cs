using UnityEngine;

namespace BlackoutProtocol.Combat
{
    [CreateAssetMenu(menuName = "Blackout Protocol/Weapon")]
    public sealed class WeaponData : ScriptableObject
    {
        [Min(1f)] public float Damage = 22f;
        [Min(1f)] public float RoundsPerMinute = 800f;
        [Min(1)] public int MagazineSize = 30;
        [Min(0)] public int StartingReserve = 120;
        [Min(0.1f)] public float ReloadSeconds = 2.2f;
        [Min(1f)] public float EffectiveRange = 30f;
        [Min(0f)] public float NoiseRadius = 35f;
        [Range(0f, 5f)] public float BaseSpread = 0.7f;
        public float MaxRange => EffectiveRange * 2f;
        public double Interval => 60d / RoundsPerMinute;
        public float DamageAt(float distance) => distance > MaxRange ? 0f
            : Damage * Mathf.Lerp(1f, 0.5f, Mathf.InverseLerp(EffectiveRange, MaxRange, distance));
    }
}
