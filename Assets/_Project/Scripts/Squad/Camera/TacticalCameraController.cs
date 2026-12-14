using BlackoutProtocol.Core;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BlackoutProtocol.Squad.CameraSystem
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent, RequireComponent(typeof(CinemachineCamera))]
    public sealed class TacticalCameraController : MonoBehaviour
    {
        [SerializeField] private TacticalCameraProfile profile;
        [SerializeField] private InputActionAsset inputActions;
        private InputActionAsset ownedActions;
        private InputAction pan, orbit, orbitHeld, zoom, fast, reset, suppressPan;
        private TacticalCameraState state;
        private bool focused = true;

        public TacticalCameraState State => state;

        private void Awake()
        {
            if (profile == null || !profile.IsValid || inputActions == null)
            {
                Debug.LogError("Tactical camera needs a valid profile and input action asset.", this);
                enabled = false;
                return;
            }
            ownedActions = Instantiate(inputActions);
            InputActionMap map = ownedActions.FindActionMap("Tactical", true);
            pan = map.FindAction("Pan", true);
            orbit = map.FindAction("Orbit", true);
            orbitHeld = map.FindAction("OrbitHeld", true);
            zoom = map.FindAction("Zoom", true);
            fast = map.FindAction("Fast", true);
            reset = map.FindAction("ResetCamera", true);
            suppressPan = map.FindAction("SuppressPan", false);
            state.Reset(profile);
            ApplyPose();
        }

        private void OnEnable()
        {
            if (ownedActions != null) ownedActions.FindActionMap("Tactical").Enable();
        }

        private void OnDisable()
        {
            if (ownedActions != null) ownedActions.FindActionMap("Tactical").Disable();
        }

        private void OnDestroy()
        {
            if (ownedActions != null) Destroy(ownedActions);
        }

        private void OnApplicationFocus(bool hasFocus) => focused = hasFocus;

        private void Update()
        {
            if (!focused || ownedActions == null) return;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Vector2 orbitDelta = !overUi && orbitHeld.IsPressed() ? orbit.ReadValue<Vector2>() : Vector2.zero;
            float scroll = overUi ? 0f : zoom.ReadValue<Vector2>().y;
            Vector2 panInput = suppressPan != null && suppressPan.IsPressed() ? Vector2.zero : pan.ReadValue<Vector2>();
            ProcessFrame(panInput, orbitDelta, scroll, fast.IsPressed(), reset.WasPressedThisFrame());
        }

        internal void ProcessFrame(Vector2 panInput, Vector2 orbitDelta, float scroll, bool fastMove, bool resetCamera)
        {
            if (resetCamera) state.Reset(profile);
            state.Step(profile, panInput, orbitDelta, scroll, fastMove, Time.unscaledDeltaTime, GamePreferences.Sensitivity);
            ApplyPose();
        }

        private void ApplyPose()
        {
            Quaternion rotation = Quaternion.Euler(state.Pitch, state.Yaw, 0f);
            transform.SetPositionAndRotation(state.Pivot - rotation * Vector3.forward * state.Distance, rotation);
        }
    }
}
