using System;
using System.IO;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Squad.CameraSystem;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    public static class Day13Builder
    {
        internal const string Root = "Assets/_Project/";
        private const string SystemsPath = Root + "Scenes/10_M01_Systems.unity";
        private const string SandboxPath = Root + "Scenes/02_Sandbox_Dev.unity";
        private const string MenuPath = Root + "Scenes/01_MainMenu.unity";
        private const string RuntimeName = "M01_Runtime_D13";
        internal const string PopulationName = "M01_Population_D13";
        private const string LightsName = "M01_Lighting_D13";
        private const string MenuButton = "StartMission01";
        internal static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        internal static Material Accent => Load<Material>("Art/Greybox/SafetyAmber.mat");

        [MenuItem("Tools/Blackout Protocol/Day 13/Integrate Mission")]
        public static void Generate()
        {
            WithMissionScenes((systems, geometry, lighting, gameplay, menu) =>
            {
                Transform layout = Find(gameplay, "Gameplay_Root").Find(Day12Builder.AnchorsName);
                Transform pools = Find(lighting, "Lighting_Root").Find(Day12Builder.PoolsName);
                if (layout == null || pools == null) throw new InvalidOperationException("Generate Day 12 first.");
                GameObject bundle = CloneSystems(systems);
                var missionSet = Load<SceneSet>("Settings/Mission01.asset");
                var menuSet = Load<SceneSet>("Settings/MainMenu.asset");
                ConfigureSystems(bundle, layout, missionSet, menuSet);
                Day13Population.Generate(gameplay, layout);
                foreach (CoverPoint point in layout.GetComponentsInChildren<CoverPoint>())
                    Day10Builder.MarkCover(point, Accent);
                ConfigureLighting(lighting, pools);
                ConfigureMenu(menu, missionSet);
                foreach (Scene scene in new[] { systems, lighting, gameplay, menu })
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + scene.path);
                AssetDatabase.SaveAssets();
                ValidateScenes(systems, geometry, lighting, gameplay, menu);
            });
        }

        [MenuItem("Tools/Blackout Protocol/Day 13/Validate Mission")]
        public static void Validate() => WithMissionScenes(ValidateScenes);

        private static void WithMissionScenes(Action<Scene, Scene, Scene, Scene, Scene> action)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty || string.IsNullOrEmpty(scene.path)) throw new InvalidOperationException("Save open scenes first.");
            }
            try
            {
                Scene systems = EditorSceneManager.OpenScene(SystemsPath, OpenSceneMode.Single);
                Scene geometry = EditorSceneManager.OpenScene(Day12Builder.GeometryPath, OpenSceneMode.Additive);
                Scene lighting = EditorSceneManager.OpenScene(Day12Builder.LightingPath, OpenSceneMode.Additive);
                Scene gameplay = EditorSceneManager.OpenScene(Day12Builder.GameplayPath, OpenSceneMode.Additive);
                Scene menu = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Additive);
                SceneManager.SetActiveScene(systems);
                action(systems, geometry, lighting, gameplay, menu);
            }
            finally { if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        private static GameObject CloneSystems(Scene destination)
        {
            Transform target = Find(destination, "Systems_Root");
            Delete(target.Find(RuntimeName));
            Delete(target.Find("M01_Bootstrap_D13"));
            Scene source = EditorSceneManager.OpenScene(SandboxPath, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(source);
                var template = new GameObject(RuntimeName);
                template.SetActive(false);
                var roots = new[]
                {
                    Day2Builder.ComponentsInScene<SquadManager>(source)[0].transform.root,
                    Day2Builder.ComponentsInScene<SquadHud>(source)[0].transform.root,
                    Day2Builder.ComponentsInScene<TacticalCameraController>(source)[0].transform.root,
                    Day2Builder.ComponentsInScene<EventSystem>(source)[0].transform.root,
                    Day2Builder.ComponentsInScene<SandboxObjectives>(source)[0].transform.root
                };
                foreach (Transform root in roots) root.SetParent(template.transform, true);
                GameObject copy = Object.Instantiate(template);
                SceneManager.MoveGameObjectToScene(copy, destination);
                copy.transform.SetParent(target, false);
                copy.name = RuntimeName;
                return copy;
            }
            finally
            {
                SceneManager.SetActiveScene(destination);
                EditorSceneManager.CloseScene(source, true);
            }
        }

        private static void ConfigureSystems(GameObject bundle, Transform layout, SceneSet missionSet, SceneSet menuSet)
        {
            var squad = bundle.GetComponentInChildren<SquadManager>(true);
            foreach (Operator op in bundle.GetComponentsInChildren<Operator>(true))
                op.transform.position = layout.Find("OperatorSpawns/" + op.Profile.DisplayName).position;
            var camera = bundle.GetComponentInChildren<TacticalCameraController>(true);
            Set(camera, "profile", CameraProfile());
            var objectives = bundle.GetComponentInChildren<SandboxObjectives>(true);
            Delete(objectives.transform.Find("M3_Manifest"));
            Delete(objectives.transform.Find("M3_Beacon"));

            var objectiveHud = bundle.GetComponentInChildren<ObjectivesHud>(true);
            Set(objectiveHud, "alarm", null);
            Set(objectiveHud, "card", null);
            var combat = bundle.GetComponentInChildren<CombatHud>(true);
            Set(combat, "alert", bundle.AddComponent<AlertManager>());
            Set(combat, "defeat", null);
            Day2RigFactory.SetObjects(combat, "guards", Array.Empty<DetectionMeter>());
            var threats = bundle.GetComponentInChildren<ThreatEdgeHud>(true);
            Day2RigFactory.SetObjects(threats, "observers", Array.Empty<DetectionIndicator>());
            var arrows = new TMP_Text[14];
            var sourceArrows = new SerializedObject(threats).FindProperty("arrows");
            for (int i = 0; i < arrows.Length; i++)
            {
                if (i < sourceArrows.arraySize) arrows[i] = (TMP_Text)sourceArrows.GetArrayElementAtIndex(i).objectReferenceValue;
                else arrows[i] = Object.Instantiate(arrows[0], arrows[0].transform.parent, false);
            }
            Day2RigFactory.SetObjects(threats, "arrows", arrows);
            var vision = bundle.AddComponent<VisionOverlayController>();

            ExtractionZone zone = CreateExtraction(bundle.transform, layout.Find("F_Extraction").position);
            var mission = bundle.AddComponent<MissionManager>();
            Set(mission, "squad", squad);
            Set(mission, "objectives", objectives);
            Set(mission, "extraction", zone);
            Day13MissionUi.Create(objectiveHud, mission, missionSet, menuSet);

            var bootstrap = Child(bundle.transform.parent, "M01_Bootstrap_D13", Vector3.zero).gameObject.AddComponent<MissionBootstrap>();
            Set(bootstrap, "sceneSet", missionSet);
            Set(bootstrap, "systems", bundle);
            Set(bootstrap, "objectives", objectives);
            Set(bootstrap, "mission", mission);
            Set(bootstrap, "objectivesHud", objectiveHud);
            Set(bootstrap, "combatHud", combat);
            Set(bootstrap, "edgeHud", threats);
            Set(bootstrap, "visionHud", vision);
            var fields = new SerializedObject(bootstrap);
            fields.FindProperty("gameplayPath").stringValue = Day12Builder.GameplayPath;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ExtractionZone CreateExtraction(Transform parent, Vector3 center)
        {
            Transform root = Child(parent, "M01_Extraction", center);
            LineRenderer ring = AddRing(root, ExtractionZone.Radius, 0.11f, 64, new Color32(90, 241, 178, 255));
            var zone = root.gameObject.AddComponent<ExtractionZone>();
            Set(zone, "ring", ring);
            return zone;
        }

        internal static LineRenderer AddRing(Transform root, float radius, float width, int segments, Color32 color)
        {
            var ring = root.gameObject.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.widthMultiplier = width;
            ring.startColor = ring.endColor = color;
            ring.sharedMaterial = Load<Material>("Art/Operators/SquadLine.mat");
            ring.alignment = LineAlignment.View;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.positionCount = segments;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * 2f * Mathf.PI / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0.05f, Mathf.Sin(angle) * radius));
            }
            ring.enabled = false;
            return ring;
        }

        private static TacticalCameraProfile CameraProfile()
        {
            const string path = Root + "Settings/Mission01Camera.asset";
            var profile = AssetDatabase.LoadAssetAtPath<TacticalCameraProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<TacticalCameraProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            profile.BoundsMin = new Vector2(-44f, -34f);
            profile.BoundsMax = new Vector2(44f, 34f);
            profile.InitialPivot = new Vector3(0f, 0f, -24f);
            profile.InitialDistance = 33f;
            profile.MaxDistance = 74f;
            profile.PanSpeed = 19f;
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void ConfigureMenu(Scene menu, SceneSet mission)
        {
            Button sandbox = Array.Find(Day2Builder.ComponentsInScene<Button>(menu), button => button.name == "ENTRAR AL SANDBOX");
            Transform parent = sandbox.transform.parent;
            Delete(parent.Find(MenuButton));
            var button = Object.Instantiate(sandbox, parent, false);
            button.name = MenuButton;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(0.1f, 0.45f);
            rect.anchorMax = new Vector2(0.36f, 0.53f);
            button.GetComponentInChildren<TMP_Text>().text = "INICIAR MISIÓN";
            var nav = button.gameObject.AddComponent<SceneNavigationPanel>();
            Set(nav, "navigateButton", button);
            Set(nav, "destination", mission);
            foreach (TMP_Text label in Day2Builder.ComponentsInScene<TMP_Text>(menu))
                if (label.text is "ENTRENAMIENTO TACTICO / ESCUADRON" or "INFILTRACIÓN TÁCTICA  /  M01")
                    label.text = "OPERACIÓN MUELLE FRÍO";
        }

        private static void ConfigureLighting(Scene scene, Transform plan)
        {
            Transform parent = Find(scene, "Lighting_Root");
            Delete(parent.Find(LightsName));
            Transform root = Child(parent, LightsName, Vector3.zero);
            foreach (MissionLayoutMarker pool in plan.GetComponentsInChildren<MissionLayoutMarker>())
                AddSpot(root, pool.name, pool.transform.position, 6.5f, pool.Radius, new Color(1f, 0.68f, 0.37f), 5f, true);
            AddSpot(root, "E_ControlRoom", new Vector3(31f, 0f, 4f), 3.3f, 4f, new Color(0.83f, 1f, 0.91f), 1.1f, false);
            AddSpot(root, "C_Loading", new Vector3(16f, 0f, 9f), 4.5f, 5f, new Color(0.68f, 0.78f, 1f), 1.2f, false);
            AddSpot(root, "D_Corridor", new Vector3(-27f, 0f, 18f), 3.2f, 4f, new Color(0.76f, 0.86f, 1f), 0.9f, false);
            AddSpot(root, "F_NorthGate", new Vector3(27.5f, 0f, 25f), 4.5f, 4f, new Color(0.71f, 0.84f, 1f), 1.2f, false);
            Transform moon = Child(root, "Moon_Fill", Vector3.zero);
            moon.localRotation = Quaternion.Euler(50f, -38f, 0f);
            var fill = moon.gameObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.59f, 0.72f, 1f);
            fill.intensity = 0.75f;
            fill.shadows = LightShadows.None;
        }

        private static void AddSpot(Transform parent, string name, Vector3 ground, float height, float radius,
            Color color, float intensity, bool tower)
        {
            Transform t = Child(parent, name, ground + Vector3.up * height);
            t.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var light = t.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = Mathf.Sqrt(height * height + radius * radius) + 1f;
            light.spotAngle = 2f * Mathf.Atan(radius / height) * Mathf.Rad2Deg;
            light.innerSpotAngle = light.spotAngle * 0.66f;
            light.intensity = intensity;
            light.color = tower ? Color.white : color;
            light.useColorTemperature = tower;
            if (tower) light.colorTemperature = 2200f;
            light.shadows = tower ? LightShadows.Soft : LightShadows.None;
            var tactical = t.gameObject.AddComponent<TacticalLight>();
            var settings = new SerializedObject(tactical);
            settings.FindProperty("providesDirectLight").boolValue = tower;
            settings.FindProperty("peakLevel").floatValue = tower ? 1f : 0.62f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ValidateScenes(Scene systems, Scene geometry, Scene lighting, Scene gameplay, Scene menu)
        {
            if (Find(systems, "Systems_Root").Find(RuntimeName).gameObject.activeSelf
                || Find(gameplay, PopulationName).gameObject.activeSelf)
                throw new InvalidOperationException("Mission systems and population must wait for the additive transition.");
            if (Day2Builder.ComponentsInScene<MissionManager>(systems).Length != 1
                || Day2Builder.ComponentsInScene<ExtractionZone>(systems).Length != 1
                || Day2Builder.ComponentsInScene<MissionHud>(systems).Length != 1
                || Day2Builder.ComponentsInScene<Button>(menu).Length < 3)
                throw new InvalidOperationException("Missing mission flow.");
            Day13Population.Validate(geometry, gameplay);
            int shadowLights = 0;
            foreach (Light light in Day2Builder.ComponentsInScene<Light>(lighting))
                if (light.lightmapBakeType != LightmapBakeType.Baked && light.shadows != LightShadows.None) shadowLights++;
            if (shadowLights != 2) throw new InvalidOperationException("Expected two shadow-casting yard spotlights.");
            Directory.CreateDirectory("Logs/Day13");
            File.WriteAllText("Logs/Day13/Validation.txt", "PASS: mission population, guard routes, primary objectives, camera network, alarm, entries, extraction, menu and two shadow lights.\n");
        }

        internal static T Load<T>(string path) where T : Object
        {
            string full = Root + path;
            T asset = AssetDatabase.LoadAssetAtPath<T>(full);
            return asset != null ? asset : throw new FileNotFoundException(full);
        }

        internal static Transform Find(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            throw new InvalidOperationException("Missing root " + name + " in " + scene.name);
        }

        internal static Transform Child(Transform parent, string name, Vector3 localPosition)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        internal static void Set(Object target, string field, Object value) => Day2RigFactory.SetObject(target, field, value);
        internal static void Set(Object target, string field, bool value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null || property.propertyType != SerializedPropertyType.Boolean)
                throw new InvalidOperationException("Missing boolean field " + field + " on " + target.GetType().Name + ".");
            property.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        internal static void Delete(Transform value) { if (value != null) Object.DestroyImmediate(value.gameObject); }
    }
}
