using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BlackoutProtocol.Editor.Day13Builder;

namespace BlackoutProtocol.Editor
{
    internal static class Day13MissionUi
    {
        internal static void Create(ObjectivesHud objectives, MissionManager mission, SceneSet scenes, SceneSet menu)
        {
            Transform hud = objectives.transform;
            var status = new SerializedObject(objectives);
            var objectivePanel = (GameObject)status.FindProperty("panel").objectReferenceValue;
            var objectiveRect = (RectTransform)objectivePanel.transform;
            objectiveRect.anchorMin = new Vector2(0.77f, 0.635f);
            objectiveRect.Find("ObjectivesTitle").GetComponent<TMP_Text>().text = "TAREAS Y BONOS  ·  M01";
            MoveLine(objectiveRect, "Manifest", 0.68f);
            MoveLine(objectiveRect, "Beacon", 0.56f);
            MoveLine(objectiveRect, "Alarm", 0.44f);
            MoveLine(objectiveRect, "Card", 0.20f);
            TMP_Text ghost = Text(objectiveRect, "Ghost", "[ ] BONO · Evitar que te descubran", 17f, 0.06f, 0.32f, 0.97f, 0.44f);
            Text(objectiveRect, "FullSquad", "[ ] BONO · Rescatar a las tres personas", 17f, 0.06f, 0.08f, 0.97f, 0.20f);
            TMP_Text extraction = Text(hud, "ExtractionStatus", "", 24f, 0.29f, 0.72f, 0.71f, 0.77f);
            extraction.alignment = TextAlignmentOptions.Center;
            extraction.color = new Color32(90, 241, 178, 255);
            Button abandon = Day11Builder.AddButton(hud, "AbandonMission", "ABANDONAR", new Vector2(0.875f, 0.09f), new Vector2(0.985f, 0.13f));

            RectTransform dialog = Modal(hud, "AbandonDialog", out RectTransform confirmCard, 0.34f, 0.34f, 0.66f, 0.66f);
            TMP_Text prompt = Text(confirmCard, "Prompt", "¿Abandonar la misión?", 30f, 0.06f, 0.48f, 0.94f, 0.91f);
            prompt.alignment = TextAlignmentOptions.Center;
            Button keep = Day11Builder.AddButton(confirmCard, "KeepPlaying", "CONTINUAR", new Vector2(0.09f, 0.14f), new Vector2(0.47f, 0.39f));
            Button confirm = Day11Builder.AddButton(confirmCard, "ConfirmAbandon", "ABANDONAR", new Vector2(0.53f, 0.14f), new Vector2(0.91f, 0.39f));
            dialog.gameObject.SetActive(false);

            RectTransform results = Modal(hud, "MissionResults", out RectTransform resultsCard, 0.31f, 0.20f, 0.69f, 0.80f);
            TMP_Text rank = Text(resultsCard, "Rank", "", 38f, 0.08f, 0.77f, 0.92f, 0.93f);
            rank.alignment = TextAlignmentOptions.Center;
            rank.color = new Color32(98, 239, 176, 255);
            TMP_Text summary = Text(resultsCard, "Summary", "", 23f, 0.10f, 0.23f, 0.9f, 0.77f);
            Button retry = Day11Builder.AddButton(resultsCard, "RetryMission", "REINTENTAR", new Vector2(0.10f, 0.075f), new Vector2(0.47f, 0.20f));
            Button back = Day11Builder.AddButton(resultsCard, "ReturnToMenu", "MENÚ", new Vector2(0.53f, 0.075f), new Vector2(0.90f, 0.20f));
            results.gameObject.SetActive(false);

            var presenter = hud.gameObject.AddComponent<MissionHud>();
            Set(presenter, "mission", mission);
            Set(presenter, "menu", menu);
            Set(presenter, "missionScenes", scenes);
            Set(presenter, "results", results.gameObject);
            Set(presenter, "rank", rank);
            Set(presenter, "summary", summary);
            Set(presenter, "extractionStatus", extraction);
            Set(presenter, "ghostStatus", ghost);
            Set(presenter, "retry", retry);
            Set(presenter, "returnToMenu", back);
            Set(presenter, "abandon", abandon);
            Set(presenter, "abandonDialog", dialog.gameObject);
            Set(presenter, "cancelAbandon", keep);
            Set(presenter, "confirmAbandon", confirm);
            ConfigureAssignmentStatus(presenter);
        }

        internal static void ConfigureAssignmentStatus(MissionHud presenter)
        {
            Transform hud = presenter.transform;
            Delete(hud.Find("CampaignAssignmentPanel"));
            RectTransform panel = Day11Builder.Rect("CampaignAssignmentPanel", hud,
                new Vector2(0.10f, 0.56f), new Vector2(0.76f, 0.80f));
            Day11Builder.ImageOn(panel, new Color32(13, 24, 33, 220), false);
            TMP_Text status = Text(panel, "Status", "", 17f, 0.035f, 0.04f, 0.97f, 0.96f);
            status.alignment = TextAlignmentOptions.MidlineLeft;
            status.enableAutoSizing = true;
            status.fontSizeMin = 14f;
            status.fontSizeMax = 17f;
            status.textWrappingMode = TextWrappingModes.Normal;
            status.overflowMode = TextOverflowModes.Truncate;
            var fields = new SerializedObject(presenter);
            fields.FindProperty("assignmentStatus").objectReferenceValue = status;
            fields.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
        }

        private static RectTransform Modal(Transform hud, string name, out RectTransform card,
            float xMin, float yMin, float xMax, float yMax)
        {
            RectTransform overlay = Day11Builder.Rect(name, hud, Vector2.zero, Vector2.one);
            Day11Builder.ImageOn(overlay, new Color32(4, 12, 20, 207), true);
            card = Day11Builder.Rect("Card", overlay, new Vector2(xMin, yMin), new Vector2(xMax, yMax));
            Day11Builder.ImageOn(card, new Color32(13, 24, 33, 255), true);
            return overlay;
        }

        private static void MoveLine(Transform parent, string name, float y)
        {
            var rect = (RectTransform)parent.Find(name);
            rect.anchorMin = new Vector2(rect.anchorMin.x, y);
            rect.anchorMax = new Vector2(rect.anchorMax.x, y + 0.12f);
        }

        private static TMP_Text Text(Transform parent, string name, string text, float size,
            float xMin, float yMin, float xMax, float yMax)
            => Day8Builder.Text(name, parent, Day13Builder.Font, new Vector2(xMin, yMin), new Vector2(xMax, yMax), text, size);
    }
}
