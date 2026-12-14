using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Squad.CameraSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class MissionPauseMenu : MonoBehaviour
    {
        [SerializeField] private MissionManager mission;
        [SerializeField] private MissionHud missionHud;
        [SerializeField] private SquadManager squad;
        [SerializeField] private SquadInputController input;
        [SerializeField] private TacticalCameraController cameraRig;
        [SerializeField] private TacticalRadial radial;
        [SerializeField] private SettingsMenu settings;
        [SerializeField] private GameObject overlay;
        [SerializeField] private Button show, resume, abandon;
        private bool ownsPause, restoreInput, restoreCamera;

        private void OnEnable()
        {
            show.onClick.AddListener(Open);
            resume.onClick.AddListener(Close);
            abandon.onClick.AddListener(Abandon);
        }

        private void OnDisable()
        {
            show.onClick.RemoveListener(Open);
            resume.onClick.RemoveListener(Close);
            abandon.onClick.RemoveListener(Abandon);
            ReleasePause();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || mission.IsFinished) return;
            if (settings.ClosePage()) return;
            if (overlay.activeSelf) Close();
            else if (!ModalInputScope.IsOpen && !radial.IsOpen && !missionHud.IsAbandonDialogOpen) Open();
        }

        private void Open()
        {
            if (mission.IsFinished || missionHud.IsAbandonDialogOpen || overlay.activeSelf) return;
            ownsPause = squad.Pause.SetPaused(true);
            restoreInput = input.enabled;
            restoreCamera = cameraRig.enabled;
            input.enabled = false;
            cameraRig.enabled = false;
            overlay.SetActive(true);
        }

        private void Close()
        {
            if (!overlay.activeSelf) return;
            settings.ClosePage();
            ReleasePause();
        }

        private void ReleasePause()
        {
            if (overlay == null || !overlay.activeSelf) return;
            overlay.SetActive(false);
            if (ownsPause && squad != null && squad.Pause != null) squad.Pause.SetPaused(false);
            ownsPause = false;
            if (input != null) input.enabled = restoreInput;
            if (cameraRig != null) cameraRig.enabled = restoreCamera;
        }

        private void Abandon()
        {
            Close();
            missionHud.RequestAbandon();
        }
    }
}
