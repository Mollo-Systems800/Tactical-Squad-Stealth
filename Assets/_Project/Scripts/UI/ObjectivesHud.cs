using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    public sealed class ObjectivesHud : MonoBehaviour
    {
        [SerializeField] private SandboxObjectives objectives;
        [SerializeField] private AlarmDevice alarm;
        [SerializeField] private AccessCard card;
        [SerializeField] private SquadManager squad;
        [SerializeField] private GameObject panel, completion;
        [SerializeField] private TMP_Text manifest, beacon, alarmStatus, cardStatus;
        [SerializeField] private Button objectivesButton, pauseButton, visionButton;
        private int status = -1;
        private bool training = true;

        public void BindSecurity(AlarmDevice device, AccessCard accessCard)
        {
            alarm = device;
            card = accessCard;
            training = false;
        }
        public bool IsPanelOpen => panel.activeSelf;

        private void OnEnable()
        {
            objectives.Changed += Refresh;
            EventBus.ObjectivesToggleRequested += Toggle;
            objectivesButton.onClick.AddListener(Toggle);
            pauseButton.onClick.AddListener(TogglePause);
            visionButton.onClick.AddListener(EventBus.RequestVisionOverlayToggle);
            Refresh();
        }

        private void OnDisable()
        {
            objectives.Changed -= Refresh;
            EventBus.ObjectivesToggleRequested -= Toggle;
            if (objectivesButton != null) objectivesButton.onClick.RemoveListener(Toggle);
            if (pauseButton != null) pauseButton.onClick.RemoveListener(TogglePause);
            if (visionButton != null) visionButton.onClick.RemoveListener(EventBus.RequestVisionOverlayToggle);
        }

        private void Update()
        {
            if (panel.activeSelf) Refresh();
        }

        private void Refresh()
        {
            bool p1 = objectives.HasCompleted(TrainingObjective.Manifest), p2 = objectives.HasCompleted(TrainingObjective.Beacon);
            bool s1 = alarm != null && alarm.IsDisabled, s3 = card != null && card.IsCollected;
            int next = (p1 ? 1 : 0) + (p2 ? 2 : 0) + (s1 ? 4 : 0) + (s3 ? 8 : 0);
            if (status == next) return;
            status = next;
            manifest.text = p1 ? "[OK] MANIFIESTO · Recogido en D" : training
                ? "[ ] Manifiesto · Recógelo en el lugar marcado" : "[ ] P1 · Bravo recoge el manifiesto en D";
            beacon.text = p2 ? "[OK] BALIZA · Encendida en C" : training
                ? "[ ] Baliza · Enciéndela en el lugar marcado" : "[ ] P2 · Charlie enciende la baliza en C";
            alarmStatus.text = s1 ? "[OK] BONO · Alarma apagada" : "[ ] BONO · Apagar la alarma (opcional)";
            cardStatus.text = s3 ? "[OK] BONO · Tarjeta recogida" : "[ ] BONO · Recoger tarjeta (opcional)";
            completion.SetActive(training && objectives.IsComplete);
        }

        private void Toggle()
        {
            panel.SetActive(!panel.activeSelf);
            if (panel.activeSelf) Refresh();
        }

        private void TogglePause()
        {
            if (!squad.IsDefeated && squad.Pause != null) squad.Pause.Toggle();
        }
    }
}
