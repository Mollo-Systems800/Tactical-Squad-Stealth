using UnityEngine;

namespace BlackoutProtocol.Squad.CameraSystem
{
    // Pure value state: no object creation, physics queries or input dependencies per step.
    public struct TacticalCameraState
    {
        public Vector3 Pivot { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Distance { get; private set; }
        private Vector3 targetPivot;
        private float targetYaw, targetPitch, targetDistance;

        public void Reset(TacticalCameraProfile profile)
        {
            Pivot = targetPivot = ClampPivot(profile.InitialPivot, profile);
            Yaw = targetYaw = Mathf.Repeat(profile.InitialYaw, 360f);
            Pitch = targetPitch = Mathf.Clamp(profile.InitialPitch, 45f, 70f);
            Distance = targetDistance = Mathf.Clamp(profile.InitialDistance, profile.MinDistance, profile.MaxDistance);
        }

        public void Step(TacticalCameraProfile profile, Vector2 pan, Vector2 orbitPixels, float scroll, bool fast, float dt, float sensitivity = 1f)
        {
            if (!(dt > 0f) || float.IsInfinity(dt)) return;
            targetYaw = Mathf.Repeat(targetYaw + orbitPixels.x * profile.OrbitDegreesPerPixel * sensitivity, 360f);
            targetPitch = Mathf.Clamp(targetPitch - orbitPixels.y * profile.OrbitDegreesPerPixel * sensitivity, 45f, 70f);
            targetDistance = Mathf.Clamp(targetDistance * Mathf.Exp(Mathf.Clamp(-scroll * profile.ZoomPerScrollUnit * sensitivity, -4f, 4f)),
                profile.MinDistance, profile.MaxDistance);
            Vector2 normalizedPan = Vector2.ClampMagnitude(pan, 1f);
            Vector3 motion = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(normalizedPan.x, 0f, normalizedPan.y);
            float zoomScale = targetDistance / profile.InitialDistance;
            targetPivot = ClampPivot(targetPivot + motion * (profile.PanSpeed * zoomScale * (fast ? profile.FastMultiplier : 1f) * dt), profile);
            float blend = 1f - Mathf.Exp(-profile.Smoothing * dt);
            Pivot = Vector3.LerpUnclamped(Pivot, targetPivot, blend);
            Yaw = Mathf.Repeat(Mathf.LerpAngle(Yaw, targetYaw, blend), 360f);
            Pitch = Mathf.LerpUnclamped(Pitch, targetPitch, blend);
            Distance = Mathf.LerpUnclamped(Distance, targetDistance, blend);
        }

        private static Vector3 ClampPivot(Vector3 point, TacticalCameraProfile profile)
        {
            point.x = Mathf.Clamp(point.x, profile.BoundsMin.x, profile.BoundsMax.x);
            point.z = Mathf.Clamp(point.z, profile.BoundsMin.y, profile.BoundsMax.y);
            return point;
        }
    }
}
