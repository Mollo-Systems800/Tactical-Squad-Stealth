using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class MissionHud : MonoBehaviour
    {
        [SerializeField] private MissionManager mission;
        [SerializeField] private SceneSet menu, missionScenes;
        [SerializeField] private GameObject results;
        [SerializeField] private TMP_Text rank, summary, extractionStatus, ghostStatus;
        [SerializeField] private TMP_Text assignmentStatus;
        [SerializeField] private Button retry, returnToMenu, abandon, cancelAbandon, confirmAbandon;
        [SerializeField] private GameObject abandonDialog;
        private int shownTenths = -1, shownInside = -1, shownSurvivors = -1;
        private bool ghostLost;
        private int shownAssignmentMask = -1;
        [SerializeField] private Button nextMission;
        public bool IsAbandonDialogOpen => abandonDialog.activeSelf;

        private void OnEnable()
        {
            mission.Finished += ShowResults;
            mission.ProgressChanged += RefreshAssignmentStatus;
            EventBus.SceneTransitioned += OnTransition;
            retry.onClick.AddListener(Retry);
            returnToMenu.onClick.AddListener(ReturnToMenu);
            abandon.onClick.AddListener(RequestAbandon);
            cancelAbandon.onClick.AddListener(HideAbandon);
            confirmAbandon.onClick.AddListener(mission.Abort);
            if (nextMission != null) { nextMission.onClick.AddListener(NextMission); nextMission.gameObject.SetActive(false); }
            RefreshAssignmentStatus();
        }

        private void OnDisable()
        {
            mission.Finished -= ShowResults;
            mission.ProgressChanged -= RefreshAssignmentStatus;
            EventBus.SceneTransitioned -= OnTransition;
            retry.onClick.RemoveListener(Retry);
            returnToMenu.onClick.RemoveListener(ReturnToMenu);
            abandon.onClick.RemoveListener(RequestAbandon);
            cancelAbandon.onClick.RemoveListener(HideAbandon);
            confirmAbandon.onClick.RemoveListener(mission.Abort);
            if (nextMission != null) nextMission.onClick.RemoveListener(NextMission);
        }

        private void Update()
        {
            if (mission.IsFinished) return;
            if (!ghostLost && mission.PeakAlert > AlertLevel.Suspicion)
            {
                ghostLost = true;
                ghostStatus.text = "BONO PERDIDO · Un guardia detectó al equipo";
            }

            ExtractionZone zone = mission.Extraction;
            if (!zone.IsUnlocked) return;
            int tenths = Mathf.FloorToInt(zone.Progress * 10f);
            if (tenths == shownTenths && zone.Inside == shownInside && zone.Survivors == shownSurvivors) return;
            shownTenths = tenths;
            shownInside = zone.Inside;
            shownSurvivors = zone.Survivors;
            extractionStatus.SetText("EXTRACCIÓN F    ·    {0:0}/{1:0}   ·   {2:0.0}/5 s", zone.Inside, zone.Survivors, tenths * 0.1f);
        }

        private void RefreshAssignmentStatus()
        {
            if (assignmentStatus == null) return;
            bool visible = mission.RequiresCampaignAssignments && !mission.IsFinished && !mission.IsExtractionUnlocked;
            GameObject statusRoot = assignmentStatus.transform.parent != null
                ? assignmentStatus.transform.parent.gameObject : assignmentStatus.gameObject;
            if (statusRoot.activeSelf != visible) statusRoot.SetActive(visible);
            if (!visible) { shownAssignmentMask = -1; return; }
            int mask = mission.CampaignAssignmentMask;
            if (shownAssignmentMask == mask) return;
            shownAssignmentMask = mask;
            assignmentStatus.SetText(
                "ALPHA · Abre la puerta marcada {0:0}/1\nBRAVO · Detén un guardia sin ruido y recoge el documento {1:0}/2\nCHARLIE · Apaga las cámaras y enciende la baliza {2:0}/2\nP1 = documento en D · P2 = baliza en C\n0/2 = ninguna tarea hecha · 1/2 = una · 2/2 = ambas",
                mission.AlphaAssignmentCount, mission.BravoAssignmentCount, mission.CharlieAssignmentCount);
        }

        private void ShowResults(MissionResult result)
        {
            HideAbandon();
            bool assignmentsComplete = !mission.RequiresCampaignAssignments
                || result.CampaignAssignmentMask == SandboxObjectives.RequiredCampaignAssignmentMask;
            bool success = result.Extracted > 0 && result.Primaries == 2 && assignmentsComplete;
            if (assignmentStatus != null && assignmentStatus.transform.parent != null)
                assignmentStatus.transform.parent.gameObject.SetActive(false);
            int level = CampaignSession.Catalog == null ? -1 : CampaignSession.Catalog.IndexOf(missionScenes);
            if (nextMission != null) nextMission.gameObject.SetActive(success && level >= 0 && level + 1 < CampaignSession.Catalog.Count);
            int seconds = Mathf.FloorToInt(result.Elapsed);
            rank.text = result.Extracted > 0 ? $"EXTRACCIÓN  ·  {result.Rank}" : $"MISIÓN FALLIDA  ·  {result.Rank}";
            if (success && level >= 0 && level == CampaignSession.Catalog.Count - 1) rank.text = $"CAMPAÑA COMPLETADA · {result.Rank}";
            string assignmentLine = mission.RequiresCampaignAssignments
                ? $"\nÓrdenes · Alpha {Count(result.CampaignAssignmentMask, 0)}/1 · Bravo {Count(result.CampaignAssignmentMask, 1) + Count(result.CampaignAssignmentMask, 2)}/2 · Charlie {Count(result.CampaignAssignmentMask, 3) + Count(result.CampaignAssignmentMask, 4)}/2"
                : string.Empty;
            summary.text = $"Tiempo {seconds / 60:00}:{seconds % 60:00}     Alerta máxima {(int)result.PeakAlert}\n"
                + $"Primarios {result.Primaries}/2     Operadores extraídos {result.Extracted}/3{assignmentLine}\n\n"
                + $"{Mark(result, MissionSecondary.Alarm)} Bono · Alarma apagada\n"
                + $"{Mark(result, MissionSecondary.Ghost)} Bono · Evitar que te detecten\n"
                + $"{Mark(result, MissionSecondary.Keycard)} Bono · Tarjeta recogida\n"
                + $"{Mark(result, MissionSecondary.FullSquad)} Bono · Todo el equipo rescatado";
            results.SetActive(true);
        }

        private static string Mark(MissionResult result, MissionSecondary flag)
            => (result.Secondaries & flag) != 0 ? "[OK]" : "[ ]";

        private static int Count(byte mask, int bit) => (mask & (1 << bit)) != 0 ? 1 : 0;

        private void Retry() => GameManager.Instance.Scenes.TryReload(missionScenes, menu);
        private void NextMission()
        {
            CampaignCatalog catalog = CampaignSession.Catalog;
            int index = catalog == null ? -1 : catalog.IndexOf(missionScenes);
            if (!mission.IsFinished || mission.Result.Extracted <= 0 || mission.Result.Primaries != 2
                || !mission.CampaignAssignmentsComplete || index < 0 || index + 1 >= catalog.Count) return;
            TutorialSession.Clear(missionScenes);
            CampaignSession.Select(index + 1);
            PlaytestContext.Clear();
            GameManager.Instance.Scenes.TryReload(catalog.Mission(index + 1), menu);
        }
        private void ReturnToMenu()
        {
            TutorialSession.Clear(missionScenes);
            GameManager.Instance.Scenes.TryLoad(menu);
        }
        public void RequestAbandon()
        {
            if (!mission.IsFinished) abandonDialog.SetActive(true);
        }
        private void HideAbandon() => abandonDialog.SetActive(false);

        private void OnTransition(SceneTransitionEvent value)
        {
            bool available = value.Phase != SceneTransitionPhase.Started;
            retry.interactable = returnToMenu.interactable = available;
            if (nextMission != null) nextMission.interactable = available;
        }
    }
}
