using System;
using System.Collections.Generic;
using System.IO;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    public static class Day8Builder
    {
        private const string RootName = "M2_GuardsSeeAndHear";
        private const string GuardPath = "Assets/_Project/Prefabs/AI/Guard.prefab";
        private const string OperatorPath = "Assets/_Project/Prefabs/Squad/Operator.prefab";
        private const string BuildPath = "Builds/Day8/BlackoutProtocol.exe";

        [MenuItem("Tools/Blackout Protocol/Day 8/Integrate M2")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring.");
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException("Save the sandbox before integration.");
            Day2Builder.ConfigureInput();
            PatchPrefab(OperatorPath, ConfigureOperator);
            PatchPrefab(GuardPath, ConfigureGuard);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                SquadHud hud = Day2Builder.ComponentsInScene<SquadHud>(scene)[0];
                foreach (GameObject root in scene.GetRootGameObjects())
                    if (root.name == RootName) Object.DestroyImmediate(root);
                Transform oldHud = hud.transform.Find("CombatHud_Day8");
                if (oldHud != null) Object.DestroyImmediate(oldHud.gameObject);

                var group = new GameObject(RootName);
                SceneManager.MoveGameObjectToScene(group, scene);
                var alert = group.AddComponent<AlertManager>();
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GuardPath);
                AddPatrol(scene, group.transform, prefab, "Guard_East", 1,
                    new Vector3(15f, 0f, -12.5f), new Vector3(17f, 0f, -10f), new Vector3(17f, 0f, -15.5f), 90f);
                AddPatrol(scene, group.transform, prefab, "Guard_North", 3,
                    new Vector3(9.8f, 0f, 13f), new Vector3(12f, 0f, 16.5f), new Vector3(15.7f, 0f, 16.5f), 0f);
                foreach (Vector3 point in new[] { new Vector3(11f, 0f, 9f), new Vector3(13f, 0f, 9f),
                    new Vector3(11f, 0f, 11f), new Vector3(13f, 0f, 11f) })
                    CreateCover(group.transform, point);
                var overlays = Day2Builder.ComponentsInScene<VisionOverlayController>(scene)[0];
                Day2RigFactory.SetObjects(overlays, "overlays", Day2Builder.ComponentsInScene<VisionConeOverlay>(scene));
                CreateHud(hud, Day2Builder.ComponentsInScene<SquadManager>(scene)[0], alert,
                    Array.FindAll(Day2Builder.ComponentsInScene<DetectionMeter>(scene), meter => meter.TryGetComponent<GuardController>(out _)));
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the M2 sandbox.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Blackout Protocol/Day 8/Validate M2")]
        public static void Validate()
        {
            Day7Builder.Validate();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                var guards = Day2Builder.ComponentsInScene<GuardController>(scene);
                if (guards.Length != 3 || Day2Builder.ComponentsInScene<AlertManager>(scene).Length != 1
                    || Day2Builder.ComponentsInScene<CombatHud>(scene).Length != 1)
                    throw new InvalidOperationException("M2 requires three guards, one alert manager and one HUD.");
                int phases = 0;
                foreach (GuardController guard in guards)
                {
                    int phase = 1 << (guard.GetComponent<VisionSensor>().SensorId % VisionSensor.PhaseCount);
                    if ((phases & phase) != 0 || !guard.TryGetComponent<Health>(out _) || !guard.TryGetComponent<GuardHitscan>(out _))
                        throw new InvalidOperationException("Guard combat components or vision phases are invalid.");
                    phases |= phase;
                }
                foreach (Operator op in Day2Builder.ComponentsInScene<Operator>(scene))
                    if (!op.TryGetComponent<Health>(out _)) throw new InvalidOperationException("Missing operator Health.");
                if (Day2Builder.ComponentsInScene<CoverPoint>(scene).Length < 4)
                    throw new InvalidOperationException("Missing sandbox cover points.");
                Directory.CreateDirectory("Logs/Day8");
                File.WriteAllText("Logs/Day8/Validation.txt", "PASS: three guards, patrol routes and sensor phases, health, cover, alert and debug HUD.\n");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [MenuItem("Tools/Blackout Protocol/Day 8/Build Windows x64 M2")]
        public static void BuildWindows()
        {
            Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(BuildPath));
            var scenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.enabled) scenes.Add(scene.path);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(), locationPathName = BuildPath,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development
            }).summary;
            File.WriteAllText("Logs/Day8/Build.txt", $"Windows x64 Development: {report.result}\nBytes: {report.totalSize}\nErrors: {report.totalErrors}\nWarnings: {report.totalWarnings}\nDuration: {report.totalTime}\n");
            if (report.result != BuildResult.Succeeded) throw new InvalidOperationException("M2 build failed: " + report.result);
        }

        internal static void ConfigureOperator(GameObject root)
        {
            if (!root.TryGetComponent<Health>(out _)) root.AddComponent<Health>();
        }

        internal static void ConfigureGuard(GameObject root)
        {
            ConfigureOperator(root);
            if (!root.TryGetComponent<GuardHitscan>(out _)) root.AddComponent<GuardHitscan>();
        }

        private static void PatchPrefab(string path, Action<GameObject> configure)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                configure(root);
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null) throw new IOException("Could not save " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        internal static GuardController AddPatrol(Scene scene, Transform parent, GameObject prefab, string name, int id,
            Vector3 first, Vector3 second, Vector3 third, float heading)
        {
            var holder = new GameObject(name + "Route");
            holder.transform.SetParent(parent, false);
            var route = holder.AddComponent<PatrolRoute>();
            var serialized = new SerializedObject(route);
            var points = serialized.FindProperty("waypoints");
            points.arraySize = 3;
            var positions = new[] { first, second, third };
            for (int i = 0; i < positions.Length; i++)
            {
                Transform marker = new GameObject("Waypoint " + (i + 1)).transform;
                marker.SetParent(holder.transform, false);
                marker.SetPositionAndRotation(positions[i], Quaternion.Euler(0f, heading + i * 20f, 0f));
                var point = points.GetArrayElementAtIndex(i);
                point.FindPropertyRelative("marker").objectReferenceValue = marker;
                point.FindPropertyRelative("waitSeconds").floatValue = 2f + i;
                point.FindPropertyRelative("sweepHalfAngle").floatValue = 35f;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(first, Quaternion.Euler(0f, heading, 0f));
            Day2RigFactory.SetObject(instance.GetComponent<GuardController>(), "route", route);
            var sensor = new SerializedObject(instance.GetComponent<VisionSensor>());
            sensor.FindProperty("sensorId").intValue = id;
            sensor.ApplyModifiedPropertiesWithoutUndo();
            return instance.GetComponent<GuardController>();
        }

        private static void CreateCover(Transform parent, Vector3 position)
        {
            var point = new GameObject("LowCover");
            point.transform.SetParent(parent, false);
            point.transform.position = position;
            point.AddComponent<CoverPoint>();
        }

        private static void CreateHud(SquadHud existing, SquadManager squad, AlertManager alert, DetectionMeter[] guards)
        {
            var textSample = existing.GetComponentInChildren<TMP_Text>(true);
            TMP_FontAsset font = textSample.font;
            RectTransform root = Rect("CombatHud_Day8", existing.transform, Vector2.zero, Vector2.one);
            TMP_Text alertText = Text("AlertLevel", root, font, new Vector2(0.02f, 0.855f), new Vector2(0.23f, 0.905f), "0  INFILTRACIÓN", 24f);
            TMP_Text defeat = Text("SquadDefeated", root, font, new Vector2(0.28f, 0.65f), new Vector2(0.72f, 0.75f), "ESCUADRÓN ABATIDO", 42f);
            defeat.alignment = TextAlignmentOptions.Center;
            defeat.color = new Color32(255, 120, 120, 255);
            defeat.gameObject.SetActive(false);
            RectTransform debug = Rect("M2DebugPanel", root, new Vector2(0.70f, 0.57f), new Vector2(0.98f, 0.885f));
            var background = debug.gameObject.AddComponent<Image>();
            background.color = new Color32(12, 22, 32, 232);
            background.raycastTarget = false;
            Text("Title", debug, font, new Vector2(0.06f, 0.82f), new Vector2(0.95f, 0.98f), "F1  ·  GUARDIAS", 25f);
            TMP_Text debugAlert = Text("DebugAlert", debug, font, new Vector2(0.06f, 0.67f), new Vector2(0.95f, 0.82f), "", 20f);
            var states = new TMP_Text[guards.Length];
            var values = new TMP_Text[guards.Length];
            for (int i = 0; i < guards.Length; i++)
            {
                float top = 0.65f - i * 0.19f, bottom = top - 0.17f;
                Text("Name", debug, font, new Vector2(0.06f, bottom), new Vector2(0.40f, top),
                    "Guardia " + guards[i].GetComponent<VisionSensor>().SensorId, 20f);
                states[i] = Text("State", debug, font, new Vector2(0.42f, bottom), new Vector2(0.76f, top), "Patrulla", 20f);
                values[i] = Text("Value", debug, font, new Vector2(0.79f, bottom), new Vector2(0.98f, top), "0 %", 20f);
            }
            debug.gameObject.SetActive(false);
            var health = new TMP_Text[squad.Count];
            for (int i = 0; i < health.Length; i++)
                health[i] = Text("Health", root, font, new Vector2(0.021f + i * 0.16f, 0.203f),
                    new Vector2(0.165f + i * 0.16f, 0.237f), "", 19f);
            var hud = root.gameObject.AddComponent<CombatHud>();
            Day2RigFactory.SetObject(hud, "alert", alert);
            Day2RigFactory.SetObject(hud, "squad", squad);
            Day2RigFactory.SetObject(hud, "alertText", alertText);
            Day2RigFactory.SetObject(hud, "debugAlert", debugAlert);
            Day2RigFactory.SetObject(hud, "defeat", defeat.gameObject);
            Day2RigFactory.SetObject(hud, "debug", debug.gameObject);
            Day2RigFactory.SetObjects(hud, "guards", guards);
            Day2RigFactory.SetObjects(hud, "guardStates", states);
            Day2RigFactory.SetObjects(hud, "guardValues", values);
            Day2RigFactory.SetObjects(hud, "healthValues", health);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, Vector2 min, Vector2 max, string content, float size)
        {
            var text = Rect(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.text = content;
            text.raycastTarget = false;
            text.color = new Color32(225, 237, 246, 255);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            return text;
        }
    }
}
