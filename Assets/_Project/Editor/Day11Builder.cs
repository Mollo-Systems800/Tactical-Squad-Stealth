using System;
using System.Collections.Generic;
using System.IO;
using BlackoutProtocol.AI;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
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
    public static class Day11Builder
    {
        private const string LogFolder = "Logs/Day11";
        private const string PlayerPath = "Builds/Day11/BlackoutProtocol.exe";
        private static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        [MenuItem("Tools/Blackout Protocol/Day 11/Integrate M3")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException("Save the sandbox first.");
            Day2Builder.ConfigureInput();
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                foreach (GameObject old in scene.GetRootGameObjects())
                    if (old.name == "D11_Objectives") Object.DestroyImmediate(old);
                var world = new GameObject("D11_Objectives");
                SceneManager.MoveGameObjectToScene(world, scene);
                var objectives = world.AddComponent<SandboxObjectives>();
                AddObjective(objectives, TrainingObjective.Manifest, new Vector3(3.6f, 0f, -7.8f));
                AddObjective(objectives, TrainingObjective.Beacon, new Vector3(-3.65f, 0f, -8.6f));

                var squad = Day2Builder.ComponentsInScene<SquadManager>(scene)[0];
                var oldHud = Day2Builder.ComponentsInScene<SquadHud>(scene)[0];
                DeleteChild(oldHud.transform, "M3Hud");
                var hud = Rect("M3Hud", oldHud.transform, Vector2.zero, Vector2.one);
                var wheel = Rect("RadialWheel", hud, Vector2.one * 0.5f, Vector2.one * 0.5f);
                wheel.sizeDelta = Vector2.one * 300f;
                wheel.SetAsLastSibling();
                var radial = hud.gameObject.AddComponent<TacticalRadial>();
                var mark = WorldText(world.transform, "GuardMark", "V  MARCADO", Vector3.zero, 3.9f);
                mark.color = new Color32(113, 217, 255, 255);
                mark.gameObject.SetActive(false);
                Day2RigFactory.SetObject(radial, "squad", squad);
                Day2RigFactory.SetObject(radial, "wheel", wheel);
                Day2RigFactory.SetObject(radial, "font", Font);
                Day2RigFactory.SetObject(radial, "markedLabel", mark);
                Day2RigFactory.SetObject(Day2Builder.ComponentsInScene<SquadInputController>(scene)[0], "radialView", radial);
                wheel.gameObject.SetActive(false);

                CreateObjectivesHud(scene, hud, objectives, squad);
                CreateOperatorFeedback(oldHud, squad, world.transform);
                ConfigureThreats(scene, hud, squad);
                ConfigureAlert(Day2Builder.ComponentsInScene<CombatHud>(scene)[0]);
                wheel.SetAsLastSibling();
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save M3.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Blackout Protocol/Day 11/Validate M3")]
        public static void Validate()
        {
            Day10Builder.Validate();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                if (Day2Builder.ComponentsInScene<TacticalRadial>(scene).Length != 1
                    || Day2Builder.ComponentsInScene<ObjectivesHud>(scene).Length != 1
                    || Day2Builder.ComponentsInScene<TrainingObjectiveTarget>(scene).Length != 2
                    || Day2Builder.ComponentsInScene<OperatorFeedback>(scene).Length != 3
                    || Day2Builder.ComponentsInScene<VisionConeOverlay>(scene).Length != 4)
                    throw new InvalidOperationException("M3 radial, HUD, objectives or overlays are incomplete.");
                Directory.CreateDirectory(LogFolder);
                File.WriteAllText(LogFolder + "/Validation.txt", "PASS: M3 radial, 2 objectives, 3 operator feedback panels and 4 cone overlays.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [MenuItem("Tools/Blackout Protocol/Day 11/Build Windows x64 M3")]
        public static void BuildWindows()
        {
            Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(PlayerPath));
            var scenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.enabled) scenes.Add(scene.path);
            var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(), locationPathName = PlayerPath,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development
            }).summary;
            File.WriteAllText(LogFolder + "/Build.txt",
                $"Windows x64 Development: {summary.result}\nBytes: {summary.totalSize}\nErrors: {summary.totalErrors}\nWarnings: {summary.totalWarnings}\nDuration: {summary.totalTime}\n");
            if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new InvalidOperationException("M3 build failed.");
        }

        private static void AddObjective(SandboxObjectives objectives, TrainingObjective id, Vector3 position)
        {
            bool manifest = id == TrainingObjective.Manifest;
            var root = new GameObject(manifest ? "M3_Manifest" : "M3_Beacon");
            root.transform.SetParent(objectives.transform, false);
            root.transform.position = position;
            var target = root.AddComponent<TrainingObjectiveTarget>();
            var stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stand.name = "Objective prop";
            stand.layer = 10;
            stand.transform.SetParent(root.transform, false);
            stand.transform.localPosition = Vector3.up * 0.55f;
            stand.transform.localScale = new Vector3(0.72f, 1.1f, 0.55f);
            stand.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Greybox/SafetyAmber.mat");
            var approach = new GameObject("Approach").transform;
            approach.SetParent(root.transform, false);
            approach.localPosition = Vector3.back * 0.85f;
            var data = new SerializedObject(target);
            data.FindProperty("objective").intValue = (int)id;
            data.FindProperty("approachPoint").objectReferenceValue = approach;
            data.FindProperty("objectives").objectReferenceValue = objectives;
            data.ApplyModifiedPropertiesWithoutUndo();
            WorldText(root.transform, "Objective label", manifest ? "P1  MANIFIESTO" : "P2  BALIZA", Vector3.up * 1.52f, 3.6f);
        }

        private static void CreateObjectivesHud(Scene scene, RectTransform hud, SandboxObjectives objectives, SquadManager squad)
        {
            var panel = Rect("ObjectivesPanel", hud, new Vector2(0.77f, 0.72f), new Vector2(0.985f, 0.955f));
            ImageOn(panel, new Color32(13, 24, 33, 237), false);
            Text("ObjectivesTitle", panel, 0.83f, 0.98f, "OBJETIVOS  ·  M3", 21f);
            TMP_Text manifest = Text("Manifest", panel, 0.63f, 0.78f, "", 18f);
            TMP_Text beacon = Text("Beacon", panel, 0.46f, 0.61f, "", 18f);
            TMP_Text alarm = Text("Alarm", panel, 0.29f, 0.44f, "", 17f);
            TMP_Text card = Text("Card", panel, 0.12f, 0.27f, "", 17f);
            TMP_Text done = Day8Builder.Text("M3Complete", hud, Font, new Vector2(0.26f, 0.74f),
                new Vector2(0.74f, 0.81f), "OBJETIVOS DE PRUEBA COMPLETADOS", 31f);
            done.alignment = TextAlignmentOptions.Center;
            done.color = new Color32(102, 239, 176, 255);
            done.gameObject.SetActive(false);
            var controls = Rect("TacticalControls", hud, new Vector2(0.72f, 0.035f), new Vector2(0.985f, 0.082f));
            Button pause = AddButton(controls, "PauseButton", "PAUSA", new Vector2(0f, 0f), new Vector2(0.31f, 1f));
            Button vision = AddButton(controls, "VisionButton", "CONOS", new Vector2(0.34f, 0f), new Vector2(0.65f, 1f));
            Button toggle = AddButton(controls, "ObjectivesButton", "OBJETIVOS", new Vector2(0.68f, 0f), Vector2.one);
            var ui = hud.gameObject.AddComponent<ObjectivesHud>();
            Set(ui, "objectives", objectives);
            Set(ui, "alarm", Day2Builder.ComponentsInScene<AlarmDevice>(scene)[0]);
            Set(ui, "card", Day2Builder.ComponentsInScene<AccessCard>(scene)[0]);
            Set(ui, "squad", squad);
            Set(ui, "panel", panel.gameObject);
            Set(ui, "completion", done.gameObject);
            Set(ui, "manifest", manifest);
            Set(ui, "beacon", beacon);
            Set(ui, "alarmStatus", alarm);
            Set(ui, "cardStatus", card);
            Set(ui, "pauseButton", pause);
            Set(ui, "visionButton", vision);
            Set(ui, "objectivesButton", toggle);
        }

        private static void CreateOperatorFeedback(SquadHud hud, SquadManager squad, Transform lifetime)
        {
            var serialized = new SerializedObject(hud);
            var cards = serialized.FindProperty("operatorButtons");
            var states = serialized.FindProperty("operatorStates");
            Material lineMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Operators/SquadLine.mat");
            for (int i = 0; i < squad.Count; i++)
            {
                Operator op = squad[i];
                DeleteChild(op.transform, "D11_FeedbackAnchor");
                var anchor = new GameObject("D11_FeedbackAnchor").transform;
                anchor.SetParent(op.transform, false);
                var ring = new GameObject("NoiseRing").AddComponent<LineRenderer>();
                ring.transform.SetParent(anchor, false);
                ring.transform.localPosition = Vector3.up * 0.08f;
                ring.useWorldSpace = false;
                ring.sharedMaterial = lineMaterial;
                ring.widthMultiplier = 0.065f;
                ring.startColor = ring.endColor = new Color32(255, 180, 82, 155);
                ring.enabled = false;

                var frame = Rect("OperatorWorldHud", anchor, Vector2.one * 0.5f, Vector2.one * 0.5f);
                frame.anchoredPosition3D = Vector3.up * 3.6f;
                frame.localScale = Vector3.one * 0.011f;
                frame.sizeDelta = new Vector2(185f, 85f);
                var canvas = frame.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingOrder = 12;
                frame.gameObject.AddComponent<GraphicRaycaster>();
                frame.gameObject.AddComponent<CameraBillboard>();
                TMP_Text light = Text("LightIcon", frame, 0.03f, 0.3f, "", 15f);
                light.alignment = TextAlignmentOptions.Center;
                TMP_Text damage = Text("Damage", frame, 0.62f, 0.98f, "", 22f);
                damage.alignment = TextAlignmentOptions.Center;
                damage.color = new Color32(255, 103, 94, 255);
                damage.gameObject.SetActive(false);
                var progress = Rect("WorldProgress", frame, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.64f));
                ImageOn(progress, new Color32(9, 22, 33, 245), false);
                var fill = ImageOn(Rect("Fill", progress, Vector2.zero, new Vector2(0.8f, 1f)),
                    new Color32(80, 224, 170, 255), false);
                Button cancel = AddButton(progress, "CancelInteraction", "X", new Vector2(0.81f, 0f), Vector2.one);
                progress.gameObject.SetActive(false);

                Button card = (Button)cards.GetArrayElementAtIndex(i).objectReferenceValue;
                DeleteChild(card.transform, "HealthMeter_D11");
                DeleteChild(card.transform, "Identity_D11");
                var icon = Rect("Identity_D11", card.transform, new Vector2(0.76f, 0.50f), new Vector2(0.94f, 0.9f));
                ImageOn(icon, (Color32)(op.Profile.SelectionColor * 0.6f), false);
                Text("Initial", icon, 0f, 1f, op.Profile.DisplayName.Substring(0, 1), 24f).alignment = TextAlignmentOptions.Center;
                var state = (TMP_Text)states.GetArrayElementAtIndex(i).objectReferenceValue;
                state.rectTransform.anchorMin = new Vector2(0.06f, 0.13f);
                state.rectTransform.anchorMax = new Vector2(0.95f, 0.30f);
                var health = Rect("HealthMeter_D11", card.transform, new Vector2(0.04f, 0.305f), new Vector2(0.96f, 0.355f));
                ImageOn(health, new Color32(8, 19, 26, 255), false);
                Image healthFill = ImageOn(Rect("Fill", health, Vector2.zero, Vector2.one),
                    new Color32(115, 217, 161, 255), false);
                var feedback = new GameObject("Feedback " + op.Profile.DisplayName).AddComponent<OperatorFeedback>();
                feedback.transform.SetParent(lifetime, false);
                Set(feedback, "owner", op);
                Set(feedback, "worldCanvas", canvas);
                Set(feedback, "noiseRing", ring);
                Set(feedback, "lightIcon", light);
                Set(feedback, "damageLabel", damage);
                Set(feedback, "progressGroup", progress.gameObject);
                Set(feedback, "progressFill", fill);
                Set(feedback, "cancelButton", cancel);
                Set(feedback, "healthFill", healthFill);
            }
        }

        private static void ConfigureThreats(Scene scene, RectTransform hud, SquadManager squad)
        {
            SecurityCamera camera = Day2Builder.ComponentsInScene<SecurityCamera>(scene)[0];
            Day6Builder.ConfigureGuard(camera.gameObject);
            camera.GetComponentInChildren<DetectionIndicator>(true).transform.localPosition = Vector3.up * 2.98f;
            var sample = Day2Builder.ComponentsInScene<GuardController>(scene)[0].GetComponentInChildren<VisionConeOverlay>(true);
            if (camera.GetComponentInChildren<VisionConeOverlay>(true) == null)
            {
                var cone = new GameObject("CameraCone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeOverlay));
                cone.transform.SetParent(camera.transform, false);
                var renderer = cone.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = sample.GetComponent<MeshRenderer>().sharedMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                Set(cone.GetComponent<VisionConeOverlay>(), "sensor", camera.GetComponent<VisionSensor>());
            }
            Day2RigFactory.SetObjects(Day2Builder.ComponentsInScene<VisionOverlayController>(scene)[0], "overlays",
                Day2Builder.ComponentsInScene<VisionConeOverlay>(scene));
            var edge = hud.gameObject.AddComponent<ThreatEdgeHud>();
            DetectionIndicator[] observers = Day2Builder.ComponentsInScene<DetectionIndicator>(scene);
            var arrows = new TMP_Text[observers.Length];
            for (int i = 0; i < arrows.Length; i++)
            {
                TMP_Text arrow = Text("ThreatArrow", hud, 0.5f, 0.5f, ">", 36f);
                arrow.alignment = TextAlignmentOptions.Center;
                arrow.rectTransform.sizeDelta = new Vector2(48f, 46f);
                arrow.gameObject.SetActive(false);
                arrows[i] = arrow;
            }
            Set(edge, "squad", squad);
            Day2RigFactory.SetObjects(edge, "observers", observers);
            Day2RigFactory.SetObjects(edge, "arrows", arrows);
        }

        private static void ConfigureAlert(CombatHud hud)
        {
            var data = new SerializedObject(hud);
            var alert = (TMP_Text)data.FindProperty("alertText").objectReferenceValue;
            alert.rectTransform.anchorMin = new Vector2(0.34f, 0.934f);
            alert.rectTransform.anchorMax = new Vector2(0.66f, 0.985f);
            alert.alignment = TextAlignmentOptions.Center;
            DeleteChild(hud.transform, "AlertTimer_D11");
            TMP_Text timer = Day8Builder.Text("AlertTimer_D11", hud.transform, Font, new Vector2(0.36f, 0.9f),
                new Vector2(0.64f, 0.932f), "", 16f);
            timer.alignment = TextAlignmentOptions.Center;
            Set(hud, "alertTimer", timer);
        }

        private static void Set(Object target, string field, Object value) => Day2RigFactory.SetObject(target, field, value);

        private static void DeleteChild(Transform parent, string name)
        {
            Transform old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        private static TMP_Text Text(string name, Transform parent, float bottom, float top, string value, float size)
            => Day8Builder.Text(name, parent, Font, new Vector2(0.04f, bottom), new Vector2(0.96f, top), value, size);

        internal static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static Image ImageOn(RectTransform rect, Color color, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        internal static Button AddButton(Transform parent, string name, string caption, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, min, max);
            var image = ImageOn(rect, new Color32(25, 56, 70, 255), true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text("Caption", rect, 0f, 1f, caption, 17f).alignment = TextAlignmentOptions.Center;
            return button;
        }

        internal static TMP_Text WorldText(Transform parent, string name, string caption, Vector3 position, float size)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.font = Font;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.text = caption;
            label.gameObject.AddComponent<CameraBillboard>();
            return label;
        }
    }
}
