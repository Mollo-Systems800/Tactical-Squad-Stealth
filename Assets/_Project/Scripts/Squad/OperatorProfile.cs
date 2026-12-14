using UnityEngine;

namespace BlackoutProtocol.Squad
{
    public enum OperatorRole : byte { Breacher, Infiltrator, Tech }

    [CreateAssetMenu(menuName = "Blackout Protocol/Squad/Operator Profile")]
    public sealed class OperatorProfile : ScriptableObject
    {
        [Range(0,2)] public int Id;
        public string DisplayName;
        public OperatorRole Role;
        [Min(1)] public int MaxHealth = 100;
        [Range(0f,1f)] public float TorsoArmorReduction;
        [Min(0.1f)] public float MovementMultiplier = 1f;
        [Min(0f)] public float MovementNoiseMultiplier = 1f;
        public Color SelectionColor = Color.cyan;
        public const float WalkSpeed = 2.2f;
        public const float CrouchSpeed = 1.4f;
        public const float RunSpeed = 4.8f;
        public float WalkingSpeed => WalkSpeed * MovementMultiplier;
        public bool IsValid => Id >= 0 && Id < 3 && !string.IsNullOrWhiteSpace(DisplayName)
            && MaxHealth > 0 && MovementMultiplier > 0f && !float.IsInfinity(MovementMultiplier)
            && TorsoArmorReduction >= 0f && TorsoArmorReduction <= 1f
            && MovementNoiseMultiplier >= 0f && !float.IsInfinity(MovementNoiseMultiplier);
    }
}
