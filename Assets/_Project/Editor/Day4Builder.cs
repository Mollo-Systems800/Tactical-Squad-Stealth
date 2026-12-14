using System;
using System.IO;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Squad;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    public static class Day4Builder
    {
        private const int InteractionLayer = 10;
        private const string ConsoleRoot = "TrainingConsole_Day4";
        private const string BuildPath = "Builds/Day4/BlackoutProtocol.exe";
        private const string ReportFolder = "Logs/Day4";

        [MenuItem("Tools/Blackout Protocol/Day 4/Integrate training console")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring.");
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException("Save the sandbox before integration.");

            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layer = tags.FindProperty("layers").GetArrayElementAtIndex(InteractionLayer);
            if (!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue != "Interactables")
                throw new InvalidOperationException("Layer 10 is occupied.");
            layer.stringValue = "Interactables";
            tags.ApplyModifiedPropertiesWithoutUndo();

            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                var input = Only<SquadInputController>(scene);
                var serialized = new SerializedObject(input);
                serialized.FindProperty("interactionMask").intValue = 1 << InteractionLayer;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                foreach (GameObject root in scene.GetRootGameObjects())
                    if (root.name == ConsoleRoot) Object.DestroyImmediate(root);
                CreateConsole(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the training console.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Blackout Protocol/Day 4/Validate M1")]
        public static void Validate()
        {
            Day3Builder.Validate();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                var console = Only<TrainingConsole>(scene);
                var router = new SerializedObject(Only<SquadInputController>(scene));
                var filter = new NavMeshQueryFilter { agentTypeID = Day1Builder.FindAgent("Operator"), areaMask = NavMesh.AllAreas };
                if (LayerMask.LayerToName(InteractionLayer) != "Interactables"
                    || console.GetComponentInChildren<BoxCollider>().gameObject.layer != InteractionLayer
                    || router.FindProperty("interactionMask").intValue != 1 << InteractionLayer
                    || !console.HasApproachPoint || !NavMesh.SamplePosition(console.ApproachPosition, out _, 0.25f, filter))
                    throw new InvalidOperationException("Console click or approach point is not configured.");
                foreach (Operator op in Day2Builder.ComponentsInScene<Operator>(scene))
                    if (!Mathf.Approximately(op.GetComponent<NavMeshAgent>().stoppingDistance, 0.15f))
                        throw new InvalidOperationException("The operator stopping distance must be 0.15 m.");
                Directory.CreateDirectory(ReportFolder);
                File.WriteAllText(ReportFolder + "/Validation.txt", "PASS: baked sandbox, squad and tactical pause, console input and approach, stopping distance 0.15 m.\n");
                Debug.Log("Day 4 M1 asset validation passed.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [MenuItem("Tools/Blackout Protocol/Day 4/Build Windows x64 M1")]
        public static void BuildWindows()
        {
            Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(BuildPath));
            var scenes = new System.Collections.Generic.List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.enabled) scenes.Add(scene.path);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            BuildSummary summary = report.summary;
            File.WriteAllText(ReportFolder + "/Build.txt", "Windows x64 Development: " + summary.result
                + "\nBytes: " + summary.totalSize + "\nErrors: " + summary.totalErrors + "\nWarnings: " + summary.totalWarnings
                + "\nDuration: " + summary.totalTime + "\n");
            if (summary.result != BuildResult.Succeeded) throw new InvalidOperationException("M1 build failed: " + summary.result);
            Debug.Log("M1 build succeeded: " + BuildPath);
        }

        private static void CreateConsole(Scene scene)
        {
            var root = new GameObject(ConsoleRoot);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = new Vector3(3.4f, 0f, -4.2f);
            Material concrete = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Greybox/Concrete.mat");
            Material amber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Greybox/SafetyAmber.mat");
            Material green = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Operators/BravoArmor.mat");
            var cabinet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabinet.name = "ConsoleBody";
            cabinet.layer = InteractionLayer;
            cabinet.transform.SetParent(root.transform, false);
            cabinet.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            cabinet.transform.localScale = new Vector3(0.85f, 0.96f, 0.55f);
            cabinet.GetComponent<Renderer>().sharedMaterial = concrete;

            var obstacle = root.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = cabinet.transform.localPosition;
            obstacle.size = cabinet.transform.localScale;
            obstacle.carving = true;

            var indicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
            indicator.name = "Indicator";
            Object.DestroyImmediate(indicator.GetComponent<Collider>());
            indicator.transform.SetParent(root.transform, false);
            indicator.transform.localPosition = new Vector3(0f, 1.02f, 0f);
            indicator.transform.localScale = new Vector3(0.35f, 0.1f, 0.28f);
            Renderer light = indicator.GetComponent<Renderer>();
            light.sharedMaterial = concrete;

            var anchor = new GameObject("ApproachPoint").transform;
            anchor.SetParent(root.transform, false);
            anchor.localPosition = new Vector3(0f, 0f, 0.95f);
            var console = root.AddComponent<TrainingConsole>();
            Day2RigFactory.SetObject(console, "approachPoint", anchor);
            Day2RigFactory.SetObject(console, "indicator", light);
            Day2RigFactory.SetObject(console, "idleMaterial", concrete);
            Day2RigFactory.SetObject(console, "inUseMaterial", amber);
            Day2RigFactory.SetObject(console, "activeMaterial", green);

            var label = new GameObject("ConsoleLabel").AddComponent<TextMeshPro>();
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            label.gameObject.AddComponent<CameraBillboard>();
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(3f, 0.45f);
            label.fontSize = 3f;
            label.text = "CONSOLA / CLIC DERECHO";
            label.color = new Color(0.86f, 0.94f, 1f);
        }

        private static T Only<T>(Scene scene) where T : Component
        {
            T[] values = Day2Builder.ComponentsInScene<T>(scene);
            if (values.Length != 1) throw new InvalidOperationException("Expected exactly one " + typeof(T).Name + " in the sandbox.");
            return values[0];
        }
    }
}
