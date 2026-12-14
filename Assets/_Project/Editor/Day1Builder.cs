using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad.CameraSystem;
using BlackoutProtocol.UI;
using TMPro;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Editor
{
    // All construction is editor-only. No geometry generation or NavMesh baking at runtime.
    public static class Day1Builder
    {
        public const string Root = "Assets/_Project";
        public const string Scenes = Root + "/Scenes/";
        public const string SandboxPath = Scenes + "02_Sandbox_Dev.unity";
        private const string Settings = Root + "/Settings/";
        private const string Art = Root + "/Art/Greybox/";
        private const string InputPath = Settings + "BlackoutInput.inputactions";
        private const string WorkspacePath = Root + "/Editor/Day1Workspace.unity";
        private static readonly string[] SceneNames = { "00_Bootstrap", "01_MainMenu", "02_Sandbox_Dev",
            "10_M01_Systems", "11_M01_Geometry", "12_M01_Lighting", "13_M01_Gameplay", "14_M01_Audio" };
        private static Material groundMaterial, wallMaterial, coverMaterial, accentMaterial;
        private static TMP_FontAsset font;

        [MenuItem("Tools/Blackout Protocol/Day 1/Generate scenes and assets")]
        private static async void GenerateFromMenu()
        {
            try { await Generate(); }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        public static async Task Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring.");
            Scene original = SceneManager.GetActiveScene();
            string originalPath = original.path;
            bool preserveOpenScenes = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene open = SceneManager.GetSceneAt(i);
                preserveOpenScenes |= open.isDirty && !(string.IsNullOrEmpty(open.path) && open.rootCount == 0);
                if (string.IsNullOrEmpty(open.path) && open.rootCount != 0)
                    throw new InvalidOperationException("Save untitled scenes before generating the sandbox.");
            }
            // A loaded scene cannot safely be replaced by another scene saved to the same path.
            // Keep unrelated scenes open and refuse to overwrite unsaved generated scenes.
            foreach (string sceneName in SceneNames)
            {
                Scene existing = SceneManager.GetSceneByPath(Scenes + sceneName + ".unity");
                if (existing.isLoaded && existing.isDirty)
                    throw new InvalidOperationException("Save or close the edited scene before regeneration: " + existing.path);
            }
            Scene workspace = SceneManager.GetSceneByPath(WorkspacePath);
            if (!workspace.isLoaded)
                workspace = string.IsNullOrEmpty(original.path) && original.rootCount == 0
                    ? original : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            // Unity refuses further additive creation while an untitled scene is open.
            if (!EditorSceneManager.SaveScene(workspace, WorkspacePath)) throw new IOException("Could not save generation workspace.");
            try
            {
                foreach (string sceneName in SceneNames)
                {
                    Scene existing = SceneManager.GetSceneByPath(Scenes + sceneName + ".unity");
                    if (existing.isLoaded) EditorSceneManager.CloseScene(existing, true);
                }
                EnsureFolders();
                ConfigureProject();
                int operatorId = ConfigureAgent("Operator");
                int guardId = ConfigureAgent("Guard");
                ConfigureAreas();
                await ImportFont();
                CreateMaterials();
                InputActionAsset input = CreateInput();
                TacticalCameraProfile profile = GetOrCreate<TacticalCameraProfile>(Settings + "SandboxCamera.asset");
                GameManager services = CreateServicesPrefab();
                SceneSet menu = CreateSceneSet("MainMenu", LoadSceneMode.Single, "01_MainMenu");
                SceneSet sandbox = CreateSceneSet("Sandbox", LoadSceneMode.Single, "02_Sandbox_Dev");
                CreateSceneSet("Mission01", LoadSceneMode.Additive, "10_M01_Systems", "11_M01_Geometry",
                    "12_M01_Lighting", "13_M01_Gameplay", "14_M01_Audio");

                Scene bootstrap = NewScene("00_Bootstrap");
                CreateEntry(services, menu);
                SaveAndClose(bootstrap);

                Scene mainMenu = NewScene("01_MainMenu");
                CreateEntry(services, null);
                CreateMenu(sandbox, input);
                SaveAndClose(mainMenu);

                Scene sandboxScene = NewScene("02_Sandbox_Dev");
                CreateEntry(services, null);
                Transform geometry = CreateGreybox();
                CreateLighting();
                CreateCamera(input, profile);
                CreateSandboxHud(menu, input);
                Physics.SyncTransforms();
                BakeSurface(geometry.gameObject, operatorId, "Sandbox_Operator");
                BakeSurface(geometry.gameObject, guardId, "Sandbox_Guard");
                string navigation = ValidateNavigation(operatorId) + ValidateNavigation(guardId);
                SaveAndClose(sandboxScene);

                // Mission responsibilities are established now; mission content belongs to D12-D15.
                for (int i = 3; i < SceneNames.Length; i++)
                {
                    string path = Scenes + SceneNames[i] + ".unity";
                    if (File.Exists(path)) continue; // Never replace later mission work on regeneration.
                    Scene scene = NewScene(SceneNames[i]);
                    new GameObject(SceneNames[i].Substring(7) + "_Root");
                    SaveAndClose(scene);
                }
                var buildScenes = new EditorBuildSettingsScene[SceneNames.Length];
                for (int i = 0; i < buildScenes.Length; i++) buildScenes[i] = new EditorBuildSettingsScene(Scenes + SceneNames[i] + ".unity", true);
                EditorBuildSettings.scenes = buildScenes;
                AssetDatabase.SaveAssets();
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                if (!preserveOpenScenes) EditorSceneManager.OpenScene(SandboxPath, OpenSceneMode.Single);
                else if (workspace.IsValid() && workspace.isLoaded && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(workspace, true);
                AssetDatabase.DeleteAsset(WorkspacePath);
                Directory.CreateDirectory("Logs/Day1");
                File.WriteAllText("Logs/Day1/Generation.txt", "Generated successfully\n" + navigation, Encoding.UTF8);
                Debug.Log("Blackout Protocol Day 1 generated.\n" + navigation);
            }
            catch
            {
                // Only scenes created after the untitled-scene preflight can reach this branch.
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    Scene staged = SceneManager.GetSceneAt(i);
                    if (string.IsNullOrEmpty(staged.path) && Array.IndexOf(SceneNames, staged.name) >= 0)
                        EditorSceneManager.CloseScene(staged, true);
                }
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                else if (File.Exists(originalPath)) EditorSceneManager.OpenScene(originalPath, OpenSceneMode.Additive);
                if (workspace.IsValid() && workspace.isLoaded && SceneManager.sceneCount > 1)
                    EditorSceneManager.CloseScene(workspace, true);
                if (!SceneManager.GetSceneByPath(WorkspacePath).isLoaded) AssetDatabase.DeleteAsset(WorkspacePath);
                throw;
            }
        }

        [MenuItem("Tools/Blackout Protocol/Day 1/Validate sandbox")]
        public static void Validate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Validation requires Edit Mode.");
            Scene original = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(SandboxPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(SandboxPath, OpenSceneMode.Additive);
            try
            {
                var result = new StringBuilder("Blackout Protocol D1 validation\n");
                result.Append(ValidateNavigation(FindAgent("Operator")));
                result.Append(ValidateNavigation(FindAgent("Guard")));
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                        if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) != 0)
                            throw new InvalidOperationException("Missing script on " + child.name);
                if (Object.FindObjectsByType<TacticalCameraController>().Length == 0)
                    throw new InvalidOperationException("Missing tactical camera.");
                var profile = AssetDatabase.LoadAssetAtPath<TacticalCameraProfile>(Settings + "SandboxCamera.asset");
                if (profile == null || !profile.IsValid) throw new InvalidOperationException("Invalid camera profile.");
                var settings = NavMesh.GetSettingsByID(FindAgent("Operator"));
                if (!Mathf.Approximately(settings.agentRadius, 0.35f) || !Mathf.Approximately(settings.agentHeight, 1.8f)
                    || !Mathf.Approximately(settings.agentClimb, 0.4f) || !Mathf.Approximately(settings.agentSlope, 40f))
                    throw new InvalidOperationException("NavMesh agent metrics differ from GDD.");
                if (NavMesh.GetAreaCost(NavMesh.GetAreaFromName("Door")) != 2f
                    || NavMesh.GetAreaCost(NavMesh.GetAreaFromName("Restricted")) != 3f)
                    throw new InvalidOperationException("Incorrect NavMesh area costs.");
                if (EditorBuildSettings.scenes[0].path != Scenes + "00_Bootstrap.unity")
                    throw new InvalidOperationException("Bootstrap is not build index zero.");
                result.AppendLine("PASS: scripts, camera profile, agent metrics, area costs, Bootstrap index.");
                Directory.CreateDirectory("Logs/Day1");
                File.WriteAllText("Logs/Day1/Validation.txt", result.ToString(), Encoding.UTF8);
                Debug.Log(result.ToString());
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
        }

        [MenuItem("Tools/Blackout Protocol/Day 1/Build Windows x64")]
        public static void BuildWindows()
        {
            Validate();
            Directory.CreateDirectory("Builds/Day1");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var paths = new string[SceneNames.Length];
            for (int i = 0; i < paths.Length; i++) paths[i] = Scenes + SceneNames[i] + ".unity";
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = paths, locationPathName = "Builds/Day1/BlackoutProtocol.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build failed: " + report.summary.result);
            File.WriteAllText("Logs/Day1/Build.txt", "Windows x64: " + report.summary.result + "\nBytes: "
                + report.summary.totalSize + "\nErrors: " + report.summary.totalErrors + "\nWarnings: "
                + report.summary.totalWarnings + "\nDuration: " + report.summary.totalTime, Encoding.UTF8);
            Debug.Log("Day 1 Windows build succeeded: Builds/Day1/BlackoutProtocol.exe");
        }

        private static void EnsureFolders()
        {
            foreach (string folder in new[] { "Art/Greybox", "Audio", "Prefabs/Core", "Prefabs/Squad", "Scenes", "Settings",
                "Data/Weapons", "Data/Guards", "Data/Operators", "Data/Difficulty", "Data/Missions", "Data/Navigation" })
                Directory.CreateDirectory(Root + "/" + folder);
            Directory.CreateDirectory("Assets/ThirdParty");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void ConfigureProject()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            UnityEditor.VersionControlSettings.mode = "Visible Meta Files";
            PlayerSettings.productName = "Blackout Protocol";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = true;
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(8).stringValue)) layers.GetArrayElementAtIndex(8).stringValue = "Environment";
            if (layers.GetArrayElementAtIndex(8).stringValue != "Environment")
                throw new InvalidOperationException("Layer 8 is occupied. Assign a free Environment layer before generation.");
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        public static int FindAgent(string name)
        {
            for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
            {
                int id = NavMesh.GetSettingsByIndex(i).agentTypeID;
                if (NavMesh.GetSettingsNameFromID(id) == name) return id;
            }
            return -1;
        }

        private static int ConfigureAgent(string name)
        {
            int id = FindAgent(name);
            if (id == -1) id = NavMesh.CreateSettings().agentTypeID;
            var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("NavMeshProjectSettings"));
            var entries = settings.FindProperty("m_Settings");
            var names = settings.FindProperty("m_SettingNames");
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("agentTypeID").intValue != id) continue;
                names.GetArrayElementAtIndex(i).stringValue = name;
                entry.FindPropertyRelative("agentRadius").floatValue = 0.35f;
                entry.FindPropertyRelative("agentHeight").floatValue = 1.8f;
                entry.FindPropertyRelative("agentClimb").floatValue = 0.4f;
                entry.FindPropertyRelative("agentSlope").floatValue = 40f;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            return id;
        }

        private static void ConfigureAreas()
        {
            var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("NavMeshProjectSettings"));
            var areas = settings.FindProperty("areas");
            SetArea(areas, "Door", 2f);
            SetArea(areas, "Restricted", 3f);
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArea(SerializedProperty areas, string name, float cost)
        {
            int index = -1;
            for (int i = 3; i < areas.arraySize; i++)
                if (areas.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name) { index = i; break; }
            if (index < 0)
                for (int i = 3; i < areas.arraySize; i++)
                    if (string.IsNullOrEmpty(areas.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue)) { index = i; break; }
            if (index < 0) throw new InvalidOperationException("No free NavMesh area for " + name);
            areas.GetArrayElementAtIndex(index).FindPropertyRelative("name").stringValue = name;
            areas.GetArrayElementAtIndex(index).FindPropertyRelative("cost").floatValue = cost;
        }

        private static async Task ImportFont()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font != null) return;
            if (!Directory.Exists("Assets/TextMesh Pro"))
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly);
                AssetDatabase.ImportPackage(Path.Combine(package.resolvedPath, "Package Resources/TMP Essential Resources.unitypackage"), false);
            }
            // ImportPackage schedules work; the font is not necessarily available when it returns.
            double deadline = EditorApplication.timeSinceStartup + 45d;
            while (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset") == null)
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("TMP essential resources import timed out.");
                await Task.Delay(100);
            }
            if (Directory.Exists("Assets/TextMesh Pro") && !Directory.Exists("Assets/ThirdParty/TextMesh Pro"))
            {
                string error = AssetDatabase.MoveAsset("Assets/TextMesh Pro", "Assets/ThirdParty/TextMesh Pro");
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null) throw new InvalidOperationException("TMP font import failed.");
        }

        private static void CreateMaterials()
        {
            groundMaterial = Material("TrainingFloor", new Color(0.09f, 0.14f, 0.18f));
            wallMaterial = Material("Concrete", new Color(0.28f, 0.34f, 0.39f));
            coverMaterial = Material("LowCover", new Color(0.22f, 0.37f, 0.35f));
            accentMaterial = Material("SafetyAmber", new Color(0.95f, 0.57f, 0.16f));
        }

        private static Material Material(string name, Color color)
        {
            string path = Art + name + ".mat";
            var result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (result == null) { result = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(result, path); }
            result.color = color;
            result.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(result);
            return result;
        }

        private static InputActionAsset CreateInput()
        {
            var existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (existing != null) return existing; // Preserve rebinding IDs and future actions.
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "BlackoutInput";
            asset.AddActionMap("Gameplay");
            var tactical = asset.AddActionMap("Tactical");
            var pan = tactical.AddAction("Pan", InputActionType.Value, expectedControlLayout: "Vector2");
            pan.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            pan.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            tactical.AddAction("Orbit", InputActionType.PassThrough, "<Mouse>/delta", expectedControlLayout: "Vector2");
            tactical.AddAction("OrbitHeld", InputActionType.Button, "<Mouse>/middleButton");
            tactical.AddAction("Zoom", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
            tactical.AddAction("Fast", InputActionType.Button, "<Keyboard>/leftShift");
            tactical.AddAction("ResetCamera", InputActionType.Button, "<Keyboard>/home");
            var ui = asset.AddActionMap("UI");
            ui.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
            ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
            ui.AddAction("ScrollWheel", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
            var move = ui.AddAction("Navigate", InputActionType.PassThrough, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            ui.AddAction("Submit", InputActionType.Button, "<Keyboard>/enter");
            ui.AddAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
            File.WriteAllText(InputPath, asset.ToJson());
            Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        }

        private static SceneSet CreateSceneSet(string name, LoadSceneMode mode, params string[] scenes)
        {
            var set = GetOrCreate<SceneSet>(Settings + name + ".asset");
            var serialized = new SerializedObject(set);
            serialized.FindProperty("loadMode").enumValueIndex = (int)mode;
            var paths = serialized.FindProperty("scenePaths");
            paths.arraySize = scenes.Length;
            for (int i = 0; i < scenes.Length; i++) paths.GetArrayElementAtIndex(i).stringValue = Scenes + scenes[i] + ".unity";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return set;
        }

        private static GameManager CreateServicesPrefab()
        {
            var root = new GameObject("GameServices");
            root.AddComponent<GameManager>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Core/GameServices.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<GameManager>();
        }

        private static void CreateEntry(GameManager services, SceneSet initial)
        {
            var entry = new GameObject("SceneEntry").AddComponent<GameServicesEntry>();
            SetObject(entry, "servicesPrefab", services);
            SetObject(entry, "initialDestination", initial);
        }

        private static Scene NewScene(string name)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            scene.name = name;
            return scene;
        }

        private static void SaveAndClose(Scene scene)
        {
            if (!EditorSceneManager.SaveScene(scene, Scenes + scene.name + ".unity")) throw new IOException("Could not save " + scene.name);
            EditorSceneManager.CloseScene(scene, true);
        }

        private static Transform CreateGreybox()
        {
            var root = new GameObject("Geometry_40x40").transform;
            Block("Floor_40m", root, new Vector3(0f, -0.25f, 0f), new Vector3(40f, 0.5f, 40f), groundMaterial);
            Block("North", root, new Vector3(0f, 1f, 20f), new Vector3(40f, 2f, 0.5f), wallMaterial);
            Block("South", root, new Vector3(0f, 1f, -20f), new Vector3(40f, 2f, 0.5f), wallMaterial);
            Block("West", root, new Vector3(-20f, 1f, 0f), new Vector3(0.5f, 2f, 40f), wallMaterial);
            Block("East", root, new Vector3(20f, 1f, 0f), new Vector3(0.5f, 2f, 40f), wallMaterial);
            Block("Door_Left", root, new Vector3(-10.775f, 1.3f, -6f), new Vector3(4.45f, 2.6f, 0.4f), wallMaterial);
            Block("Door_Right", root, new Vector3(-5.225f, 1.3f, -6f), new Vector3(4.45f, 2.6f, 0.4f), wallMaterial);
            Block("Door_Lintel_2.2m", root, new Vector3(-8f, 2.4f, -6f), new Vector3(1.1f, 0.4f, 0.4f), accentMaterial);
            AreaVolume(root, "Door", new Vector3(-8f, 1f, -6f), new Vector3(1.1f, 3f, 1f));
            AreaVolume(root, "Restricted", new Vector3(16f, 1f, -11f), new Vector3(3f, 3f, 3f));
            Block("Corridor_Left", root, new Vector3(6f, 1.25f, -3f), new Vector3(0.4f, 2.5f, 10f), wallMaterial);
            Block("Corridor_Right", root, new Vector3(8.4f, 1.25f, -3f), new Vector3(0.4f, 2.5f, 10f), wallMaterial);
            Block("Platform_2m", root, new Vector3(-9f, 0.9f, 12f), new Vector3(6f, 2.2f, 4f), wallMaterial);
            CreateRamp(root);
            Block("Cover_Low_1m", root, new Vector3(12f, 0.5f, 10f), new Vector3(4f, 1f, 1f), coverMaterial);
            Block("Cover_High_2m", root, new Vector3(12f, 1f, 14f), new Vector3(4f, 2f, 1f), wallMaterial);
            // A 2 m grid is authored as thin, collider-free geometry. No per-frame generation.
            for (int i = -18; i <= 18; i += 2)
            {
                GridLine(root, new Vector3(i, 0.006f, 0f), new Vector3(0.014f, 0.008f, 39f));
                GridLine(root, new Vector3(0f, 0.006f, i), new Vector3(39f, 0.008f, 0.014f));
            }
            WorldLabel(root, "01 / PUERTA  1.1 x 2.2 m", new Vector3(-8f, 0.04f, -11f));
            WorldLabel(root, "02 / PASILLO  2.0 m", new Vector3(7.2f, 0.04f, -12f));
            WorldLabel(root, "03 / RAMPA  18.4 grados", new Vector3(-9f, 0.04f, 2f));
            WorldLabel(root, "04 / COBERTURA  1.0 / 2.0 m", new Vector3(12f, 0.04f, 6f));
            return root;
        }

        private static void AreaVolume(Transform parent, string area, Vector3 position, Vector3 size)
        {
            var volume = new GameObject("Area_" + area).AddComponent<NavMeshModifierVolume>();
            volume.gameObject.layer = 8;
            volume.transform.SetParent(parent, false);
            volume.transform.position = position;
            volume.center = Vector3.zero;
            volume.size = size;
            volume.area = NavMesh.GetAreaFromName(area);
        }

        private static GameObject Block(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            GameObject go = mesh.gameObject;
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = 8;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            // Use simple collider geometry for baking and future movement.
            foreach (Collider collider in go.GetComponents<Collider>()) Object.DestroyImmediate(collider);
            go.AddComponent<BoxCollider>().size = size;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        private static void GridLine(Transform parent, Vector3 position, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Grid_2m";
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = coverMaterial;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        private static void CreateRamp(Transform parent)
        {
            var mesh = new Mesh { name = "Ramp_4x6x2" };
            mesh.vertices = new[] { new Vector3(-2f,-0.1f,-3f), new Vector3(2f,-0.1f,-3f), new Vector3(2f,-0.1f,3f), new Vector3(-2f,-0.1f,3f),
                new Vector3(-2f,0f,-3f), new Vector3(2f,0f,-3f), new Vector3(2f,2f,3f), new Vector3(-2f,2f,3f) };
            mesh.triangles = new[] { 4,7,6,4,6,5, 0,1,2,0,2,3, 0,4,5,0,5,1, 3,2,6,3,6,7, 0,3,7,0,7,4, 1,5,6,1,6,2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Ramp.asset");
            if (saved == null) { AssetDatabase.CreateAsset(mesh, Art + "Ramp.asset"); saved = mesh; }
            else { EditorUtility.CopySerialized(mesh, saved); Object.DestroyImmediate(mesh); }
            var go = new GameObject("Ramp_18.4deg", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-9f, 0f, 7f);
            go.layer = 8;
            go.GetComponent<MeshFilter>().sharedMesh = saved;
            go.GetComponent<MeshCollider>().sharedMesh = saved;
            go.GetComponent<MeshRenderer>().sharedMaterial = coverMaterial;
        }

        private static void WorldLabel(Transform parent, string value, Vector3 position)
        {
            var label = new GameObject(value).AddComponent<TextMeshPro>();
            label.transform.SetParent(parent, false);
            label.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, 0f, 0f));
            label.font = font;
            label.text = value;
            label.fontSize = 3f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.75f, 0.9f, 0.88f);
            label.rectTransform.sizeDelta = new Vector2(10f, 2f);
        }

        private static void BakeSurface(GameObject geometry, int agentId, string name)
        {
            var surface = geometry.AddComponent<NavMeshSurface>();
            surface.agentTypeID = agentId;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << 8;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.05f;
            RebakeSurface(surface, name);
        }

        internal static void RebakeSurface(NavMeshSurface surface, string name)
        {
            surface.BuildNavMesh();
            if (surface.navMeshData == null) throw new InvalidOperationException("NavMesh bake failed for " + name);
            var filter = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
            NavMesh.SamplePosition(new Vector3(-8f, 0f, -6f), out NavMeshHit freshDoor, 0.12f, filter);
            if ((freshDoor.mask & (1 << NavMesh.GetAreaFromName("Door"))) == 0)
                throw new InvalidOperationException("Fresh bake did not apply Door area: mask=" + freshDoor.mask);
            PersistNavMesh(surface, name);
        }

        internal static void PersistNavMesh(NavMeshSurface surface, string name)
        {
            string path = Root + "/Data/Navigation/" + name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (saved == null) AssetDatabase.CreateAsset(surface.navMeshData, path);
            else
            {
                surface.RemoveData();
                EditorUtility.CopySerialized(surface.navMeshData, saved);
                Object.DestroyImmediate(surface.navMeshData);
                surface.navMeshData = saved;
                surface.AddData();
            }
            EditorUtility.SetDirty(surface.navMeshData);
        }

        private static string ValidateNavigation(int id)
        {
            if (id == -1) throw new InvalidOperationException("Missing NavMesh agent type.");
            var filter = new NavMeshQueryFilter { agentTypeID = id, areaMask = NavMesh.AllAreas };
            var path = new NavMeshPath();
            CheckPath("open floor", new Vector3(-17f,0,-17f), new Vector3(17f,0,17f), filter, path);
            CheckPath("door 1.1 m", new Vector3(-8f,0,-9f), new Vector3(-8f,0,-3f), filter, path);
            CheckPath("corridor 2 m", new Vector3(7.2f,0,-9f), new Vector3(7.2f,0,3f), filter, path);
            CheckPath("ramp and platform", new Vector3(-9f,0,3f), new Vector3(-9f,2f,12f), filter, path);
            if (NavMesh.Raycast(new Vector3(-8f,0,-9f), new Vector3(-8f,0,-3f), out _, filter))
                throw new InvalidOperationException("Door is blocked on the direct line.");
            if (!NavMesh.Raycast(new Vector3(-10f,0,-9f), new Vector3(-10f,0,-3f), out _, filter))
                throw new InvalidOperationException("Wall unexpectedly permits a direct crossing.");
            if (!NavMesh.SamplePosition(new Vector3(-8f,0,-6f), out NavMeshHit door, 0.12f, filter)
                || (door.mask & (1 << NavMesh.GetAreaFromName("Door"))) == 0)
                throw new InvalidOperationException("The doorway is not tagged with the Door area.");
            // Sample the open insertion area on a 2 m grid to detect bake holes.
            int samples = 0;
            for (int x = -16; x <= 16; x += 2)
                for (int z = -18; z <= -14; z += 2)
                {
                    if (!NavMesh.SamplePosition(new Vector3(x, 0, z), out _, 0.12f, filter))
                        throw new InvalidOperationException("NavMesh hole at " + x + "," + z);
                    samples++;
                }
            return "PASS " + NavMesh.GetSettingsNameFromID(id) + ": 4 complete routes, direct door crossing, wall occlusion, " + samples + " floor samples.\n";
        }

        private static void CheckPath(string name, Vector3 from, Vector3 to, NavMeshQueryFilter filter, NavMeshPath path)
        {
            if (!NavMesh.SamplePosition(from, out NavMeshHit start, 0.25f, filter)
                || !NavMesh.SamplePosition(to, out NavMeshHit end, 0.25f, filter)
                || !NavMesh.CalculatePath(start.position, end.position, filter, path) || path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("No complete NavMesh route: " + name + " (agent " + filter.agentTypeID + ")");
        }

        private static void CreateLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.34f, 0.43f);
            RenderSettings.skybox = null;
            var moon = new GameObject("Moon_Key").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.72f, 0.83f, 1f);
            moon.intensity = 1.4f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            RenderSettings.sun = moon;
            foreach (Vector3 position in new[] { new Vector3(-15f,5f,-10f), new Vector3(15f,5f,10f) })
            {
                var lamp = new GameObject("Warm_Worklight").AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.transform.position = position;
                lamp.range = 14f;
                lamp.intensity = 5f;
                lamp.color = new Color(1f, 0.65f, 0.3f);
                lamp.shadows = LightShadows.None;
            }
        }

        private static void CreateCamera(InputActionAsset input, TacticalCameraProfile profile)
        {
            var root = new GameObject("TacticalCameraRig");
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain));
            camera.transform.SetParent(root.transform, false);
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().backgroundColor = new Color(0.025f, 0.045f, 0.065f);
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().nearClipPlane = 0.1f;
            camera.GetComponent<Camera>().farClipPlane = 200f;
            var brain = camera.GetComponent<CinemachineBrain>();
            brain.IgnoreTimeScale = true;
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            var rig = new GameObject("Cinemachine_Tactical", typeof(CinemachineCamera), typeof(TacticalCameraController));
            rig.transform.SetParent(root.transform, false);
            rig.GetComponent<CinemachineCamera>().Lens.FieldOfView = 50f;
            SetObject(rig.GetComponent<TacticalCameraController>(), "profile", profile);
            SetObject(rig.GetComponent<TacticalCameraController>(), "inputActions", input);
            var state = new TacticalCameraState();
            state.Reset(profile);
            Quaternion rotation = Quaternion.Euler(state.Pitch, state.Yaw, 0f);
            rig.transform.SetPositionAndRotation(state.Pivot - rotation * Vector3.forward * state.Distance, rotation);
            camera.transform.SetPositionAndRotation(rig.transform.position, rotation);
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, Root + "/Prefabs/Squad/TacticalCameraRig.prefab", InteractionMode.AutomatedAction);
        }

        private static RectTransform CreateCanvas(InputActionAsset input)
        {
            var canvas = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = events.GetComponent<InputSystemUIInputModule>();
            module.actionsAsset = input;
            module.point = ActionReference("UI/Point");
            module.leftClick = ActionReference("UI/Click");
            module.scrollWheel = ActionReference("UI/ScrollWheel");
            module.move = ActionReference("UI/Navigate");
            module.submit = ActionReference("UI/Submit");
            module.cancel = ActionReference("UI/Cancel");
            return canvas.GetComponent<RectTransform>();
        }

        private static InputActionReference ActionReference(string path)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(InputPath))
                if (asset is InputActionReference reference && reference.action != null
                    && reference.action.actionMap.name + "/" + reference.action.name == path) return reference;
            throw new InvalidOperationException("Missing imported input action reference: " + path);
        }

        private static void CreateMenu(SceneSet sandbox, InputActionAsset input)
        {
            var camera = new GameObject("Menu Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.045f, 0.065f);
            RectTransform canvas = CreateCanvas(input);
            Panel(canvas, new Vector2(0.07f,0.16f), new Vector2(0.6f,0.84f), new Color(0.045f,0.075f,0.09f,0.96f));
            Text(canvas, "BLACKOUT\nPROTOCOL", 78, new Vector2(0.1f,0.58f), new Vector2(0.62f,0.82f));
            Text(canvas, "LABORATORIO TACTICO / DIA 1", 24, new Vector2(0.1f,0.49f), new Vector2(0.65f,0.55f));
            Button start = Button(canvas, "ENTRAR AL SANDBOX", new Vector2(0.1f,0.34f), new Vector2(0.36f,0.42f));
            Button quit = Button(canvas, "SALIR", new Vector2(0.1f,0.23f), new Vector2(0.36f,0.3f));
            Text(canvas, "WASD / flechas  Desplazar\nBoton central + arrastrar  Orbitar\nRueda  Zoom\nShift  Desplazamiento rapido\nHome  Restablecer camara", 24,
                new Vector2(0.67f,0.35f), new Vector2(0.94f,0.72f));
            TMP_Text status = Text(canvas, "", 22, new Vector2(0.1f,0.08f), new Vector2(0.9f,0.14f));
            BindNavigation(canvas.gameObject, start, quit, sandbox, status);
        }

        private static void CreateSandboxHud(SceneSet menu, InputActionAsset input)
        {
            RectTransform canvas = CreateCanvas(input);
            Panel(canvas, new Vector2(0f,0.9f), Vector2.one, new Color(0.025f,0.045f,0.065f,0.94f));
            Text(canvas, "BLACKOUT PROTOCOL  /  SANDBOX", 30, new Vector2(0.025f,0.925f), new Vector2(0.7f,0.98f));
            Button back = Button(canvas, "MENU", new Vector2(0.86f,0.92f), new Vector2(0.97f,0.98f));
            Panel(canvas, Vector2.zero, new Vector2(1f,0.075f), new Color(0.025f,0.045f,0.065f,0.94f));
            Text(canvas, "WASD  Mover    |    Central + arrastrar  Orbitar    |    Rueda  Zoom    |    Shift  Rapido    |    Home  Reiniciar", 22,
                new Vector2(0.025f,0.015f), new Vector2(0.975f,0.06f));
            TMP_Text status = Text(canvas, "", 22, new Vector2(0.025f,0.08f), new Vector2(0.9f,0.13f));
            BindNavigation(canvas.gameObject, back, null, menu, status);
        }

        private static void BindNavigation(GameObject root, Button navigate, Button quit, SceneSet destination, TMP_Text status)
        {
            var panel = root.AddComponent<SceneNavigationPanel>();
            SetObject(panel, "navigateButton", navigate);
            SetObject(panel, "quitButton", quit);
            SetObject(panel, "destination", destination);
            SetObject(panel, "status", status);
        }

        private static void Panel(Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var image = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            Layout(image.rectTransform, parent, min, max);
        }

        private static TMP_Text Text(Transform parent, string value, float size, Vector2 min, Vector2 max)
        {
            var text = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = new Color(0.82f,0.92f,0.92f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            Layout(text.rectTransform, parent, min, max);
            return text;
        }

        private static Button Button(Transform parent, string label, Vector2 min, Vector2 max)
        {
            var button = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button)).GetComponent<Button>();
            button.GetComponent<Image>().color = new Color(0.15f,0.35f,0.33f);
            Layout(button.GetComponent<RectTransform>(), parent, min, max);
            var text = Text(button.transform, label, 25f, new Vector2(0.08f,0.05f), new Vector2(0.92f,0.95f));
            text.alignment = TextAlignmentOptions.Center;
            return button;
        }

        private static void Layout(RectTransform rect, Transform parent, Vector2 min, Vector2 max)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void SetObject(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
