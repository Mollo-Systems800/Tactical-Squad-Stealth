using BlackoutProtocol.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class PlaytestMenu : MonoBehaviour
    {
        [SerializeField] private SceneSet mission;
        [SerializeField] private TMP_InputField participant;
        [SerializeField] private TMP_Text status, difficultyLabel;
        [SerializeField] private Button begin, difficulty;

        private void OnEnable()
        {
            begin.onClick.AddListener(Begin);
            difficulty.onClick.AddListener(ChangeDifficulty);
            EventBus.SceneTransitioned += OnTransition;
            participant.SetTextWithoutNotify(PlaytestContext.Participant);
            RefreshDifficulty();
        }
        private void OnDisable()
        {
            begin.onClick.RemoveListener(Begin);
            difficulty.onClick.RemoveListener(ChangeDifficulty);
            EventBus.SceneTransitioned -= OnTransition;
        }
        private void Begin()
        {
            if (GameManager.Instance == null || GameManager.Instance.Scenes.IsLoading) return;
            if (!PlaytestContext.IsValidParticipant(participant.text))
            { status.text = "Usa un código anónimo de 1–24 letras, números, _ o -"; return; }
            PlaytestContext.Begin(participant.text, PlaytestOrigin.Human);
            GamePreferences.Save();
            if (!GameManager.Instance.Scenes.TryLoad(mission)) PlaytestContext.Clear();
        }
        private void ChangeDifficulty()
        {
            GamePreferences.SetDifficulty(GamePreferences.Difficulty == DifficultyLevel.Normal ? DifficultyLevel.Hard : DifficultyLevel.Normal);
            GamePreferences.Save();
            RefreshDifficulty();
        }
        private void RefreshDifficulty() => difficultyLabel.text = GamePreferences.Difficulty == DifficultyLevel.Hard ? "DIFICULTAD · HARD" : "DIFICULTAD · NORMAL";
        private void OnTransition(SceneTransitionEvent value)
        {
            bool available = value.Phase != SceneTransitionPhase.Started;
            begin.interactable = difficulty.interactable = participant.interactable = available;
            status.text = available ? (value.Phase == SceneTransitionPhase.Failed ? "No se pudo cargar la misión." : "") : "Cargando…";
        }
    }
}
