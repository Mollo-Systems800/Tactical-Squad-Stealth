using System;
using System.IO;
using BlackoutProtocol.AI;
using BlackoutProtocol.Stealth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlackoutProtocol.Editor
{
    public static class Day7Builder
    {
        private const string GuardPrefab = "Assets/_Project/Prefabs/AI/Guard.prefab";
        private const string DataFolder = "Assets/_Project/Data/AI";
        private const string ProfilePath = DataFolder + "/SandboxGuard.asset";
        private static readonly string[] AcousticWalls =
        {
            "North", "South", "West", "East", "Door_Left", "Door_Right", "Door_Lintel_2.2m",
            "Corridor_Left", "Corridor_Right", "Platform_2m", "Cover_Low_1m", "Cover_High_2m"
        };

        [MenuItem("Tools/Blackout Protocol/Day 7/Integrate guard states and hearing")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring.");
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException("Save the sandbox before integration.");

            GameObject root = PrefabUtility.LoadPrefabContents(GuardPrefab);
            try
            {
                ConfigureGuard(root);
                if (PrefabUtility.SaveAsPrefabAsset(root, GuardPrefab) == null)
                    throw new IOException("Could not save the guard prefab.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                MarkAcousticWalls(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the acoustic walls.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Blackout Protocol/Day 7/Validate guard states and hearing")]
        public static void Validate()
        {
            Day6Builder.Validate();
            Scene scene = SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Day1Builder.SandboxPath, OpenSceneMode.Additive);
            try
            {
                foreach (GuardController guard in Day2Builder.ComponentsInScene<GuardController>(scene))
                {
                    GuardProfile profile = guard.Profile;
                    var flashlight = new SerializedObject(guard).FindProperty("flashlight").objectReferenceValue as Light;
                    if (profile == null || guard.GetComponent<HearingSensor>() == null || flashlight == null
                        || flashlight.enabled || flashlight.type != LightType.Spot || flashlight.GetComponent<TacticalLight>() == null)
                        throw new InvalidOperationException("Guard profile, hearing or flashlight is missing.");
                    if (!Mathf.Approximately(profile.PatrolSpeed, 1.5f) || !Mathf.Approximately(profile.SuspicionSpeed, 2f)
                        || !Mathf.Approximately(profile.SearchSpeed, 2.5f) || !Mathf.Approximately(profile.CombatSpeed, 4f)
                        || !Mathf.Approximately(profile.InvestigationDuration, 8f) || !Mathf.Approximately(profile.SearchTimeout, 25f)
                        || !Mathf.Approximately(profile.ContactLossDuration, 8f) || !Mathf.Approximately(profile.SearchRadius, 8f)
                        || !Mathf.Approximately(profile.SearchScanDuration, 3f) || !Mathf.Approximately(profile.CautiousDuration, 30f)
                        || !Mathf.Approximately(profile.SecondStimulusWindow, 10f) || !Mathf.Approximately(profile.SearchHearing, 1.2f)
                        || !Mathf.Approximately(profile.CautiousVision, 1.1f) || !Mathf.Approximately(profile.SearchVision, 1.15f)
                        || profile.TurnDuration < 1f || profile.TurnDuration > 2f
                        || profile.SearchPointCount < 3 || profile.SearchPointCount > 5)
                        throw new InvalidOperationException("Sandbox GuardProfile does not match Day 7 parameters.");
                }
                Transform geometry = Geometry(scene);
                foreach (string wall in AcousticWalls)
                    if (geometry.Find(wall)?.GetComponent<AcousticObstacle>() == null)
                        throw new InvalidOperationException("Missing acoustic obstacle on " + wall);

                Directory.CreateDirectory("Logs/Day7");
                File.WriteAllText("Logs/Day7/Validation.txt", "PASS: guard profile, event-driven hearing, search flashlight and twelve acoustic obstacles.\n");
                Debug.Log("Day 7 guard states and hearing passed asset validation.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        internal static void ConfigureGuard(GameObject root)
        {
            GuardProfile profile = AssetDatabase.LoadAssetAtPath<GuardProfile>(ProfilePath);
            if (profile == null)
            {
                if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder("Assets/_Project/Data", "AI");
                profile = ScriptableObject.CreateInstance<GuardProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            var guard = root.GetComponent<GuardController>();
            if (root.GetComponent<HearingSensor>() == null) root.AddComponent<HearingSensor>();
            Day2RigFactory.SetObject(guard, "profile", profile);
            Transform child = root.transform.Find("Flashlight");
            if (child != null) return;

            var flashlight = new GameObject("Flashlight").AddComponent<Light>();
            flashlight.transform.SetParent(root.transform, false);
            flashlight.transform.localPosition = new Vector3(0f, 1.55f, 0.29f);
            flashlight.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
            flashlight.type = LightType.Spot;
            flashlight.range = 12f;
            flashlight.spotAngle = 46f;
            flashlight.innerSpotAngle = 32f;
            flashlight.intensity = 4f;
            flashlight.color = new Color(0.86f, 0.92f, 1f);
            flashlight.shadows = LightShadows.None;
            flashlight.enabled = false;
            flashlight.gameObject.AddComponent<TacticalLight>();
            Day2RigFactory.SetObject(guard, "flashlight", flashlight);
        }

        private static void MarkAcousticWalls(Scene scene)
        {
            Transform geometry = Geometry(scene);
            foreach (string wall in AcousticWalls)
            {
                Transform item = geometry.Find(wall);
                if (item == null) throw new InvalidOperationException("Missing sandbox geometry " + wall);
                if (item.GetComponent<AcousticObstacle>() == null) item.gameObject.AddComponent<AcousticObstacle>();
            }
        }

        private static Transform Geometry(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == "Geometry_40x40") return root.transform;
            throw new InvalidOperationException("Missing sandbox greybox.");
        }
    }
}
