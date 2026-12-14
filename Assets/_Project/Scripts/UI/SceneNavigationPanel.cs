using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    public sealed class SceneNavigationPanel : MonoBehaviour
    {
        [SerializeField] private Button navigateButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private SceneSet destination;
        [SerializeField] private TMP_Text status;
        [SerializeField] private bool startsPractice;
        [SerializeField] private bool startsCampaign;
        [SerializeField] private bool startsTutorial;

        private void OnEnable()
        {
            if (navigateButton != null) navigateButton.onClick.AddListener(Navigate);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
            EventBus.SceneTransitioned += OnTransition;
            if (navigateButton != null) navigateButton.interactable = GameManager.Instance != null && !GameManager.Instance.Scenes.IsLoading;
        }

        private void OnDisable()
        {
            if (navigateButton != null) navigateButton.onClick.RemoveListener(Navigate);
            if (quitButton != null) quitButton.onClick.RemoveListener(Quit);
            EventBus.SceneTransitioned -= OnTransition;
        }

        private void Navigate()
        {
            if (GameManager.Instance == null || GameManager.Instance.Scenes.IsLoading) return;
            if (startsTutorial)
            {
                CampaignSession.Select(0);
                SceneSet firstMission = CampaignSession.SelectedMission;
                if (firstMission == null || !CampaignSession.CanEnterSelected)
                {
                    if (status != null) status.text = "El nivel 1 no está disponible.";
                    return;
                }
                PlaytestContext.Clear();
                TutorialSession.Begin(firstMission);
                if (!GameManager.Instance.Scenes.TryLoad(firstMission)) TutorialSession.Cancel(firstMission);
                return;
            }
            if (startsCampaign && !CampaignSession.CanEnterSelected)
            {
                if (status != null) status.text = "Completa el nivel anterior para desbloquear este destino.";
                return;
            }
            if (startsPractice) PlaytestContext.Clear();
            GameManager.Instance.Scenes.TryLoad(startsCampaign ? CampaignSession.SelectedMission : destination);
        }

        private void OnTransition(SceneTransitionEvent value)
        {
            if (navigateButton != null) navigateButton.interactable = value.Phase != SceneTransitionPhase.Started;
            if (startsTutorial && value.Phase == SceneTransitionPhase.Failed)
                TutorialSession.Cancel(CampaignSession.SelectedMission);
            if (status != null) status.text = value.Phase == SceneTransitionPhase.Started ? "Cargando..."
                : value.Phase == SceneTransitionPhase.Failed ? "No se pudo cargar la escena. Consulta el registro." : string.Empty;
        }

        private static void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
