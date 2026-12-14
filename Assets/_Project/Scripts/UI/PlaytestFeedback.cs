using BlackoutProtocol.Mission;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class PlaytestFeedback : MonoBehaviour
    {
        [SerializeField] private MissionManager mission;
        [SerializeField] private PlaytestRecorder recorder;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button[] scores;
        private bool observedWrite, observedFeedback;
        private void OnEnable()
        {
            panel.SetActive(false);
            mission.Finished += OnFinished;
            scores[0].onClick.AddListener(One); scores[1].onClick.AddListener(Two);
            scores[2].onClick.AddListener(Three); scores[3].onClick.AddListener(Four); scores[4].onClick.AddListener(Five);
        }
        private void OnDisable()
        {
            mission.Finished -= OnFinished;
            scores[0].onClick.RemoveListener(One); scores[1].onClick.RemoveListener(Two);
            scores[2].onClick.RemoveListener(Three); scores[3].onClick.RemoveListener(Four); scores[4].onClick.RemoveListener(Five);
        }
        private void One() => Submit(1);
        private void Two() => Submit(2);
        private void Three() => Submit(3);
        private void Four() => Submit(4);
        private void Five() => Submit(5);
        private void OnFinished(MissionResult result)
        {
            panel.SetActive(recorder.IsRecording);
            if (recorder.IsRecording) status.text = "Guardando sesión local…";
        }
        private void Submit(int value)
        {
            if (!recorder.SubmitFairness(value)) return;
            foreach (Button button in scores) button.interactable = false;
            status.text = "Guardando valoración…";
        }
        private void Update()
        {
            if (!panel.activeInHierarchy) return;
            if (!observedWrite && recorder.WriteTask != null && recorder.WriteTask.IsCompleted)
            {
                observedWrite = true;
                status.text = recorder.WriteTask.IsFaulted ? "Error al guardar CSV. Revisa permisos y espacio libre."
                    : "CSV guardado en Playtests. Valorar es opcional.";
            }
            if (!observedFeedback && recorder.FeedbackTask != null && recorder.FeedbackTask.IsCompleted)
            {
                observedFeedback = true;
                status.text = recorder.FeedbackTask.IsFaulted ? "No se pudo guardar la valoración." : "Gracias. Valoración guardada.";
            }
        }
    }
}
