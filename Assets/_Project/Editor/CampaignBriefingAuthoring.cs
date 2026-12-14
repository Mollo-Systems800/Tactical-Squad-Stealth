using System;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Squad.CameraSystem;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    public static class CampaignBriefingAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const int CampaignLevels = 10;
        private static readonly Color32 Background = new Color32(4, 10, 16, 246);
        private static readonly Color32 Panel = new Color32(12, 24, 33, 255);
        private static readonly Color32 MutedPanel = new Color32(17, 34, 45, 255);
        private static readonly Color32 Accent = new Color32(76, 224, 198, 255);
        private static readonly Color32 Alpha = new Color32(255, 187, 92, 255);
        private static readonly Color32 Bravo = new Color32(112, 192, 255, 255);
        private static readonly Color32 Charlie = new Color32(183, 147, 255, 255);
        private static CampaignCatalog authoringCatalog;

        [MenuItem("Tools/Blackout Protocol/Campaign/Refresh Tactical Briefings")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before authoring campaign briefings.");

            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                CampaignCatalog catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(Root + "Resources/CampaignCatalog.asset");
                if (catalog == null)
                    throw new InvalidOperationException("CampaignCatalog.asset is missing.");
                if (catalog.Count != CampaignLevels)
                    throw new InvalidOperationException("CampaignCatalog must contain exactly ten missions.");
                if (!catalog.TryValidate(out string error))
                    throw new InvalidOperationException("A valid ten-level CampaignCatalog is required: " + error);
                authoringCatalog = catalog;

                for (int level = 1; level <= CampaignLevels; level++)
                {
                    SceneSet mission = authoringCatalog.Mission(level - 1);
                    Scene systems = EditorSceneManager.OpenScene(SystemsPath(level), OpenSceneMode.Single);
                    Configure(systems, mission);
                    EditorSceneManager.MarkSceneDirty(systems);
                    if (!EditorSceneManager.SaveScene(systems))
                        throw new InvalidOperationException("Could not save briefing scene for level " + level + ".");
                }

                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
                authoringCatalog = null;
            }
        }

        private static void Configure(Scene scene, SceneSet mission)
        {
            MissionBootstrap bootstrap = Day2Builder.ComponentsInScene<MissionBootstrap>(scene)[0];
            GameObject systemsRoot = (GameObject)new SerializedObject(bootstrap).FindProperty("systems").objectReferenceValue;
            if (systemsRoot == null) throw new InvalidOperationException("MissionBootstrap has no Systems root in " + scene.name + ".");
            Transform existing = systemsRoot.transform.Find("MissionBriefingCanvas");
            GameObject old = existing != null ? existing.gameObject : FindRoot(scene, "MissionBriefingCanvas");
            if (old != null) Object.DestroyImmediate(old);

            var canvasObject = new GameObject("MissionBriefingCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            canvasObject.transform.SetParent(systemsRoot.transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            CanvasGroup modalGroup = canvasObject.GetComponent<CanvasGroup>();

            RectTransform screen = (RectTransform)canvasObject.transform;
            Day11Builder.ImageOn(screen, Background, true);
            RectTransform card = Day11Builder.Rect("BriefingCard", screen,
                new Vector2(0.14f, 0.055f), new Vector2(0.86f, 0.945f));
            Day11Builder.ImageOn(card, Panel, false);
            RectTransform topRule = Day11Builder.Rect("TopAccent", card,
                new Vector2(0.035f, 0.972f), new Vector2(0.965f, 0.979f));
            Day11Builder.ImageOn(topRule, Accent, false);

            CanvasGroup headingGroup = Group(card, "Header", 0.84f, 0.97f);
            TMP_Text operationCode = Text("OperationCode", headingGroup.transform,
                new Vector2(0.035f, 0.72f), new Vector2(0.96f, 1f), "PROTOCOLO DE DESPLIEGUE", 17f, Accent);
            TMP_Text operationTitle = Text("OperationTitle", headingGroup.transform,
                new Vector2(0.035f, 0.02f), new Vector2(0.96f, 0.76f), "", 34f, Color.white);

            CanvasGroup intelligenceGroup = Group(card, "Intelligence", 0.72f, 0.835f);
            SectionLabel(intelligenceGroup.transform, "INTELIGENCIA", 0.67f, 1f, Accent);
            TMP_Text intelligence = Body(intelligenceGroup.transform, "Briefing", 0f, 0.69f, "", 19f);

            CanvasGroup planGroup = Group(card, "TacticalPlan", 0.555f, 0.705f);
            SectionLabel(planGroup.transform, "PLAN TÁCTICO", 0.78f, 1f, Accent);
            RectTransform planCard = Day11Builder.Rect("PlanCard", planGroup.transform,
                new Vector2(0f, 0f), new Vector2(1f, 0.75f));
            Day11Builder.ImageOn(planCard, MutedPanel, false);
            TMP_Text tacticalPlan = Body(planCard, "Plan", 0.05f, 0.95f, "", 18f);

            CanvasGroup objectivesGroup = Group(card, "PrimaryObjectives", 0.405f, 0.54f);
            SectionLabel(objectivesGroup.transform, "OBJETIVOS Y EXTRACCIÓN", 0.79f, 1f, Accent);
            RectTransform objectiveCard = Day11Builder.Rect("PrimaryCard", objectivesGroup.transform,
                new Vector2(0f, 0f), new Vector2(1f, 0.76f));
            Day11Builder.ImageOn(objectiveCard, MutedPanel, false);
            TMP_Text primaryObjectives = Body(objectiveCard, "Objectives", 0.03f, 0.97f, "", 18f);

            CanvasGroup ordersGroup = Group(card, "OperatorOrders", 0.12f, 0.39f);
            SectionLabel(ordersGroup.transform, "ÓRDENES INDIVIDUALES · LOS TRES OPERADORES SON NECESARIOS", 0.86f, 1f, Accent);
            TMP_Text alphaOrders = RoleCard(ordersGroup.transform, "AlphaOrders", "ALPHA · BREACHER", Alpha,
                new Vector2(0f, 0.59f), new Vector2(1f, 0.83f));
            TMP_Text bravoOrders = RoleCard(ordersGroup.transform, "BravoOrders", "BRAVO · INFILTRATOR", Bravo,
                new Vector2(0f, 0.30f), new Vector2(1f, 0.54f));
            TMP_Text charlieOrders = RoleCard(ordersGroup.transform, "CharlieOrders", "CHARLIE · TECH", Charlie,
                new Vector2(0f, 0.01f), new Vector2(1f, 0.25f));

            CanvasGroup closureGroup = Group(card, "ExtractionRule", 0.065f, 0.11f);
            TMP_Text closure = Text("ExtractionInstruction", closureGroup.transform,
                Vector2.zero, Vector2.one,
                "Completa P1, P2 y los cinco encargos. Luego reúne a los operadores vivos en F durante 5 segundos.",
                17f, new Color32(213, 228, 234, 255));
            closure.alignment = TextAlignmentOptions.Center;

            Button skip = Day11Builder.AddButton(card, "SkipBriefingAnimation", "OMITIR ANIMACIÓN",
                new Vector2(0.035f, 0.012f), new Vector2(0.46f, 0.061f));
            Button begin = Day11Builder.AddButton(card, "BeginMission", "INICIAR OPERACIÓN",
                new Vector2(0.54f, 0.012f), new Vector2(0.965f, 0.061f));
            begin.GetComponent<Image>().color = new Color32(23, 91, 82, 255);

            var briefing = canvasObject.AddComponent<MissionBriefingOverlay>();
            var serialized = new SerializedObject(briefing);
            Set(serialized, "missionScenes", mission);
            Set(serialized, "canvasGroup", modalGroup);
            Set(serialized, "operationCode", operationCode);
            Set(serialized, "operationTitle", operationTitle);
            Set(serialized, "intelligence", intelligence);
            Set(serialized, "tacticalPlan", tacticalPlan);
            Set(serialized, "primaryObjectives", primaryObjectives);
            Set(serialized, "alphaOrders", alphaOrders);
            Set(serialized, "bravoOrders", bravoOrders);
            Set(serialized, "charlieOrders", charlieOrders);
            Set(serialized, "revealGroups", new[] { headingGroup, intelligenceGroup, planGroup, objectivesGroup, ordersGroup, closureGroup });
            Set(serialized, "revealRects", new[] { (RectTransform)headingGroup.transform, (RectTransform)intelligenceGroup.transform,
                (RectTransform)planGroup.transform, (RectTransform)objectivesGroup.transform, (RectTransform)ordersGroup.transform,
                (RectTransform)closureGroup.transform });
            Set(serialized, "beginMission", begin);
            Set(serialized, "skipAnimation", skip);
            Set(serialized, "squad", Day2Builder.ComponentsInScene<SquadManager>(scene)[0]);
            Set(serialized, "squadInput", Day2Builder.ComponentsInScene<SquadInputController>(scene)[0]);
            Set(serialized, "tacticalCamera", Day2Builder.ComponentsInScene<TacticalCameraController>(scene)[0]);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var modal = canvasObject.AddComponent<ModalInputScope>();
            Set(modal, "background", Array.Empty<Object>());
            Set(modal, "initialSelection", skip);
        }

        private static CanvasGroup Group(Transform parent, string name, float minY, float maxY)
        {
            RectTransform rect = Day11Builder.Rect(name, parent, new Vector2(0.035f, minY), new Vector2(0.965f, maxY));
            return rect.gameObject.AddComponent<CanvasGroup>();
        }

        private static void SectionLabel(Transform parent, string value, float minY, float maxY, Color color)
        {
            TMP_Text label = Text("SectionTitle", parent, new Vector2(0.015f, minY), new Vector2(0.985f, maxY), value, 15f, color);
            label.fontStyle = FontStyles.Bold;
        }

        private static TMP_Text RoleCard(Transform parent, string name, string heading, Color color, Vector2 min, Vector2 max)
        {
            RectTransform card = Day11Builder.Rect(name, parent, min, max);
            Day11Builder.ImageOn(card, MutedPanel, false);
            RectTransform strip = Day11Builder.Rect("RoleAccent", card, new Vector2(0f, 0f), new Vector2(0.006f, 1f));
            Day11Builder.ImageOn(strip, color, false);
            TMP_Text role = Text("Role", card, new Vector2(0.018f, 0.48f), new Vector2(0.98f, 0.98f), heading, 15f, color);
            role.fontStyle = FontStyles.Bold;
            return Text("Order", card, new Vector2(0.018f, 0.04f), new Vector2(0.98f, 0.55f), "", 17f, Color.white);
        }

        private static TMP_Text Body(Transform parent, string name, float minY, float maxY, string value, float size)
            => Text(name, parent, new Vector2(0.025f, minY), new Vector2(0.975f, maxY), value, size,
                new Color32(219, 230, 236, 255));

        private static TMP_Text Text(string name, Transform parent, Vector2 min, Vector2 max, string value, float size, Color color)
        {
            TMP_Text text = Day8Builder.Text(name, parent, Day13Builder.Font, min, max, value, size);
            text.color = color;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(12f, size - 3f);
            text.fontSizeMax = size;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        private static void Set(SerializedObject serialized, string name, Object value)
        {
            serialized.FindProperty(name).objectReferenceValue = value;
        }

        private static void Set(SerializedObject serialized, string name, Object[] values)
        {
            SerializedProperty property = serialized.FindProperty(name);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void Set(Object target, string name, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(name).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string name, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(name);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects()) if (root.name == name) return root;
            return null;
        }

        private static string SystemsPath(int level) => level == 1
            ? Root + "Scenes/10_M01_Systems.unity"
            : Root + "Scenes/Campaign/L" + level.ToString("00") + "_Systems.unity";
    }
}
