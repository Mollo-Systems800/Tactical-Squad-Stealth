using UnityEngine;

namespace BlackoutProtocol.Squad.CameraSystem
{
    [CreateAssetMenu(menuName = "Blackout Protocol/Squad/Tactical Camera Profile")]
    public sealed class TacticalCameraProfile : ScriptableObject
    {
        public Vector2 BoundsMin = new Vector2(-19f, -19f);
        public Vector2 BoundsMax = new Vector2(19f, 19f);
        public Vector3 InitialPivot = Vector3.zero;
        [Range(45f, 70f)] public float InitialPitch = 58f;
        public float InitialYaw = 0f;
        [Min(1f)] public float InitialDistance = 30f;
        [Min(1f)] public float MinDistance = 12f;
        [Min(1f)] public float MaxDistance = 44f;
        [Min(0.1f)] public float PanSpeed = 14f;
        [Min(1f)] public float FastMultiplier = 2f;
        [Min(0.001f)] public float OrbitDegreesPerPixel = 0.18f;
        [Min(0.001f)] public float ZoomPerScrollUnit = 0.0025f;
        [Min(0.1f)] public float Smoothing = 12f;

        public bool IsValid => Finite(BoundsMin.x) && Finite(BoundsMin.y) && Finite(BoundsMax.x) && Finite(BoundsMax.y)
            && Finite(InitialPivot.x) && Finite(InitialPivot.y) && Finite(InitialPivot.z)
            && Finite(InitialYaw) && Finite(InitialPitch) && Finite(InitialDistance) && Finite(MinDistance)
            && Finite(MaxDistance) && Finite(PanSpeed) && Finite(FastMultiplier) && Finite(Smoothing)
            && Finite(OrbitDegreesPerPixel) && Finite(ZoomPerScrollUnit)
            && BoundsMin.x < BoundsMax.x && BoundsMin.y < BoundsMax.y
            && MinDistance > 0f && MaxDistance >= MinDistance && InitialDistance >= MinDistance
            && InitialDistance <= MaxDistance && InitialPitch >= 45f && InitialPitch <= 70f
            && PanSpeed > 0f && Smoothing > 0f && FastMultiplier >= 1f
            && OrbitDegreesPerPixel > 0f && ZoomPerScrollUnit > 0f;

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
