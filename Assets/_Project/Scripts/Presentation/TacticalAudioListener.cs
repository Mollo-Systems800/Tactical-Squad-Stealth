using BlackoutProtocol.Squad.CameraSystem;
using UnityEngine;

namespace BlackoutProtocol.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(AudioListener))]
    public sealed class TacticalAudioListener : MonoBehaviour
    {
        [SerializeField] private TacticalCameraController cameraRig;
        private Transform pose;

        private void Awake() => pose = transform;

        private void LateUpdate()
        {
            var cameraState = cameraRig.State;
            pose.SetPositionAndRotation(cameraState.Pivot + Vector3.up * 3.2f,
                Quaternion.Euler(0f, cameraState.Yaw, 0f));
        }
    }
}
