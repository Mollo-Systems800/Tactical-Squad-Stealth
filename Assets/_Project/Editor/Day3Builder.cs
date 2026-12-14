using System;
using System.IO;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Operator = BlackoutProtocol.Squad.Operator;

namespace BlackoutProtocol.Editor
{
    public static class Day3Builder
    {
        private const string OperatorPrefab = "Assets/_Project/Prefabs/Squad/Operator.prefab";
        private const string InputPath = "Assets/_Project/Settings/BlackoutInput.inputactions";

        [MenuItem("Tools/Blackout Protocol/Day 3/Integrate tactical planning")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring.");
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException("Save the sandbox before integration.");

            Day2Builder.ConfigureInput();
            GameObject prefab = PrefabUtility.LoadPrefabContents(OperatorPrefab);
            try
            {
                if (!prefab.TryGetComponent<NoiseEmitter>(out _)) prefab.AddComponent<NoiseEmitter>();
                ConfigureHoldArc(prefab.GetComponentInChildren<DestinationFeedback>(true));
                PrefabUtility.SaveAsPrefabAsset(prefab, OperatorPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }

            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                ConfigureSandbox(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save tactical planning.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
            AssetDatabase.SaveAssets();
            Validate();
        }

        internal static void ConfigureHoldArc(DestinationFeedback feedback)
        {
            var serialized = new SerializedObject(feedback);
            SerializedProperty reference = serialized.FindProperty("holdArc");
            var route = (LineRenderer)serialized.FindProperty("route").objectReferenceValue;
            route.widthMultiplier = 0.09f;
            if (reference.objectReferenceValue != null) return;
            var line = new GameObject("HoldArc").AddComponent<LineRenderer>();
            line.transform.SetParent(feedback.transform, false);
            line.useWorldSpace = true;
            line.positionCount = 0;
            line.widthMultiplier = 0.032f;
            line.startColor = line.endColor = new Color(1f, 0.73f, 0.28f);
            line.sharedMaterial = route.sharedMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
            Day2RigFactory.SetObject(feedback, "holdArc", line);
        }

        internal static void ConfigureSandbox(Scene scene)
        {
            var squad = Only<SquadManager>(scene);
            if (!squad.TryGetComponent<TacticalPause>(out _)) squad.gameObject.AddComponent<TacticalPause>();
            var hud = Only<SquadHud>(scene);
            Transform hudRoot = hud.transform;
            Transform previous = hudRoot.Find("TacticalPlanning_Day3");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            TMP_FontAsset font = hud.GetComponentInChildren<TMP_Text>().font;
            var root = Rect("TacticalPlanning_Day3", hudRoot, Vector2.zero, Vector2.one);
            var banner = Rect("PauseBanner", root, new Vector2(0.29f, 0.75f), new Vector2(0.71f, 0.965f));
            var background = banner.gameObject.AddComponent<Image>();
            background.raycastTarget = false;
            background.color = new Color(0.035f, 0.07f, 0.10f, 0.95f);
            Label(banner, font, "PAUSA TÁCTICA", 30, new Vector2(0.04f, 0.73f), new Vector2(0.96f, 0.98f), TextAlignmentOptions.Center);
            Label(banner, font, "Espacio para ejecutar el plan", 18, new Vector2(0.04f, 0.55f), new Vector2(0.96f, 0.74f), TextAlignmentOptions.Center);

            var orders = new TMP_Text[3];
            for (int i = 0; i < orders.Length; i++)
            {
                float top = 0.52f - i * 0.155f, bottom = top - 0.14f;
                var name = Label(banner, font, squad[i].Profile.DisplayName, 18,
                    new Vector2(0.055f, bottom), new Vector2(0.19f, top));
                name.color = squad[i].Profile.SelectionColor;
                orders[i] = Label(banner, font, "Sin órdenes", 18, new Vector2(0.2f, bottom), new Vector2(0.965f, top));
                orders[i].enableAutoSizing = true;
                orders[i].fontSizeMin = 12f;
                orders[i].fontSizeMax = 18f;
            }
            banner.gameObject.SetActive(false);
            Label(root, font, "Espacio · Pausar/reanudar   |   Shift + clic derecho · Añadir parada   |   Ctrl + clic derecho · Correr   |   C · Agacharse   |   H · Esperar",
                16, new Vector2(0.02f, 0.045f), new Vector2(0.82f, 0.085f));
            TMP_Text column = Label(root, font, "G  Columna", 18, new Vector2(0.82f, 0.145f), new Vector2(0.98f, 0.185f), TextAlignmentOptions.MidlineRight);
            Day2RigFactory.SetObject(hud, "pauseBanner", banner.gameObject);
            Day2RigFactory.SetObjects(hud, "plannedOrders", orders);
            Day2RigFactory.SetObject(hud, "columnStatus", column);

            foreach (Transform item in Day2Builder.ComponentsInScene<Transform>(scene))
            {
                if (item.name != "Ramp_18.4deg") continue;
                if (!item.TryGetComponent(out NoiseSurface surface)) surface = item.gameObject.AddComponent<NoiseSurface>();
                var serialized = new SerializedObject(surface);
                serialized.FindProperty("surface").enumValueIndex = (int)FootstepSurface.MetalOrGravel;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                break;
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }

        [MenuItem("Tools/Blackout Protocol/Day 3/Validate integration")]
        public static void Validate()
        {
            Day2Builder.Validate();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                if (Only<TacticalPause>(scene).gameObject != Only<SquadManager>(scene).gameObject)
                    throw new InvalidOperationException("The squad must own the sandbox tactical clock.");
                var hud = new SerializedObject(Only<SquadHud>(scene));
                if (hud.FindProperty("pauseBanner").objectReferenceValue == null || hud.FindProperty("plannedOrders").arraySize != 3)
                    throw new InvalidOperationException("The tactical planning HUD is incomplete.");
                foreach (Operator op in Day2Builder.ComponentsInScene<Operator>(scene))
                    if (!op.TryGetComponent<NoiseEmitter>(out _) || op.GetComponentInChildren<DestinationFeedback>(true).transform.Find("HoldArc") == null)
                        throw new InvalidOperationException("The operator is missing noise or Hold feedback.");
                var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
                foreach (string name in new[] { "Pause", "Crouch", "Hold", "Column", "RunModifier" })
                    if (input.FindAction("Gameplay/" + name) == null) throw new InvalidOperationException("Missing input: " + name);
                Debug.Log("Day 3 sandbox assets validated.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        private static T Only<T>(Scene scene) where T : Component
        {
            T[] values = Day2Builder.ComponentsInScene<T>(scene);
            if (values.Length != 1) throw new InvalidOperationException("Expected exactly one " + typeof(T).Name + " in the sandbox.");
            return values[0];
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static TMP_Text Label(Transform parent, TMP_FontAsset font, string value, float size,
            Vector2 min, Vector2 max, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var label = Rect("Text", parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = value; label.fontSize = size; label.alignment = alignment;
            label.color = new Color(0.87f, 0.96f, 1f);
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }
    }
}
