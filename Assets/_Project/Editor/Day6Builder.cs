using System;
using System.IO;
using BlackoutProtocol.AI;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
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
    public static class Day6Builder
    {
        private const string OperatorPrefab = "Assets/_Project/Prefabs/Squad/Operator.prefab";
        private const string GuardPrefab = "Assets/_Project/Prefabs/AI/Guard.prefab";
        private const string LightingRoot = "TacticalLighting_Day6";
        private const string LogFolder = "Logs/Day6";

        [MenuItem("Tools/Blackout Protocol/Day 6/Integrate detection and light")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring.");
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException("Save the sandbox before integration.");

            UpdatePrefab(OperatorPrefab, ConfigureOperator);
            UpdatePrefab(GuardPrefab, ConfigureGuard);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                    if (root.name == LightingRoot) Object.DestroyImmediate(root);
                var lighting = new GameObject(LightingRoot);
                SceneManager.MoveGameObjectToScene(lighting, scene);
                CreateZone(lighting.transform, "Penumbra", new Vector3(-14f, 1.5f, 4f), new Vector3(7f, 3f, 9f), 0.42f);
                CreateZone(lighting.transform, "Illuminated", new Vector3(-10f, 1.5f, 4f), new Vector3(4f, 3f, 5f), 0.78f);
                CreateSpotlight(lighting.transform);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save Day 6 tactical lighting.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Blackout Protocol/Day 6/Validate detection and light")]
        public static void Validate()
        {
            Day5Builder.Validate();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                var guards = Day2Builder.ComponentsInScene<GuardController>(scene);
                foreach (GuardController guard in guards)
                {
                    var meter = guard.GetComponent<DetectionMeter>();
                    var indicator = guard.GetComponentInChildren<DetectionIndicator>(true);
                    if (meter == null || indicator == null || new SerializedObject(indicator).FindProperty("meter").objectReferenceValue != meter
                        || indicator.GetComponent<Canvas>().renderMode != RenderMode.WorldSpace)
                        throw new InvalidOperationException("A guard is missing its world-space detection indicator.");
                }
                foreach (Operator op in Day2Builder.ComponentsInScene<Operator>(scene))
                    if (op.GetComponent<LightingSampler>() == null)
                        throw new InvalidOperationException("An operator is missing its lighting sampler.");

                LightZone[] zones = Day2Builder.ComponentsInScene<LightZone>(scene);
                TacticalLight[] lights = Day2Builder.ComponentsInScene<TacticalLight>(scene);
                int worklights = 0;
                foreach (TacticalLight light in lights)
                    if (light.name == "Patrol_Worklight" && light.GetComponent<Light>().type == LightType.Spot) worklights++;
                if (zones.Length != 2 || worklights != 1)
                    throw new InvalidOperationException("Missing Day 6 sandbox zones or spotlight.");
                foreach (LightZone zone in zones)
                    if (!zone.GetComponent<BoxCollider>().isTrigger)
                        throw new InvalidOperationException("A light zone must use a trigger volume.");

                Directory.CreateDirectory(LogFolder);
                File.WriteAllText(LogFolder + "/Validation.txt", "PASS: patrol, per-operator light sampling, two trigger zones, spotlight, detection meter and world-space indicator.\n");
                Debug.Log("Day 6 detection and light integration passed asset validation.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        internal static void ConfigureOperator(GameObject root)
        {
            if (root.GetComponent<LightingSampler>() == null) root.AddComponent<LightingSampler>();
        }

        internal static void ConfigureGuard(GameObject root)
        {
            var meter = root.GetComponent<DetectionMeter>();
            if (meter == null) meter = root.AddComponent<DetectionMeter>();
            if (root.GetComponentInChildren<DetectionIndicator>(true) != null) return;

            var canvasObject = new GameObject("DetectionIndicator", typeof(RectTransform), typeof(Canvas));
            var canvasRect = (RectTransform)canvasObject.transform;
            canvasRect.SetParent(root.transform, false);
            canvasRect.localPosition = Vector3.up * 2.15f;
            canvasRect.localScale = Vector3.one * 0.014f;
            canvasRect.sizeDelta = new Vector2(100f, 48f);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            RectTransform content = AddRect("Content", canvasRect, Vector2.zero, Vector2.one);
            TMP_Text symbol = AddRect("Symbol", content, new Vector2(0f, 0.21f), Vector2.one).gameObject.AddComponent<TextMeshProUGUI>();
            symbol.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            symbol.text = "?";
            symbol.fontSize = 30f;
            symbol.fontStyle = FontStyles.Bold;
            symbol.alignment = TextAlignmentOptions.Center;
            symbol.raycastTarget = false;
            var background = AddRect("Bar", content, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.22f)).gameObject.AddComponent<Image>();
            background.color = new Color32(25, 21, 18, 230);
            background.raycastTarget = false;
            RectTransform fillRect = AddRect("Fill", background.rectTransform, new Vector2(0.02f, 0.19f), new Vector2(0.98f, 0.81f));
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            var fill = fillRect.gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            var indicator = canvasObject.AddComponent<DetectionIndicator>();
            Day2RigFactory.SetObject(indicator, "meter", meter);
            Day2RigFactory.SetObject(indicator, "content", content.gameObject);
            Day2RigFactory.SetObject(indicator, "symbol", symbol);
            Day2RigFactory.SetObject(indicator, "fill", fill);
            content.gameObject.SetActive(false);
        }

        private static RectTransform AddRect(string name, RectTransform parent, Vector2 minimum, Vector2 maximum)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = minimum;
            rect.anchorMax = maximum;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void UpdatePrefab(string path, Action<GameObject> configure)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                configure(root);
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                    throw new IOException("Could not save prefab " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void CreateZone(Transform parent, string name, Vector3 position, Vector3 size, float level)
        {
            var zone = new GameObject(name).AddComponent<LightZone>();
            zone.transform.SetParent(parent, false);
            zone.transform.position = position;
            var trigger = zone.GetComponent<BoxCollider>();
            trigger.size = size;
            trigger.isTrigger = true;
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("level").floatValue = level;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateSpotlight(Transform parent)
        {
            var light = new GameObject("Patrol_Worklight").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.SetPositionAndRotation(new Vector3(-10f, 4f, 4f), Quaternion.Euler(90f, 0f, 0f));
            light.type = LightType.Spot;
            light.range = 9f;
            light.spotAngle = 72f;
            light.innerSpotAngle = 48f;
            light.color = new Color(1f, 0.74f, 0.42f);
            light.intensity = 6f;
            light.shadows = LightShadows.Soft;
            light.gameObject.AddComponent<TacticalLight>();
        }
    }
}
