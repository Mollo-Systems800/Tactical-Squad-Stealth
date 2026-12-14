using System;
using System.IO;
using BlackoutProtocol.Squad;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Operator = BlackoutProtocol.Squad.Operator;

namespace BlackoutProtocol.Editor
{
    public static class Day2Builder
    {
        private const string Root="Assets/_Project/";
        private const string InputPath=Root+"Settings/BlackoutInput.inputactions";
        private const string SquadRootName="Squad_Day2";
        private const string HudRootName="SquadHUD_Day2";
        private static TMP_FontAsset font;

        [MenuItem("Tools/Blackout Protocol/Day 2/Integrate operators and squad")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring.");
            if (!File.Exists(Day1Builder.SandboxPath)) throw new InvalidOperationException("Generate the Day 1 foundation first.");
            Directory.CreateDirectory(Day2RigFactory.Animation);
            Directory.CreateDirectory(Root+"Data/Operators");
            Directory.CreateDirectory(Root+"Prefabs/Squad");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureLayer();
            InputActionAsset input=ConfigureInput();
            OperatorProfile[] profiles=CreateProfiles();
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ThirdParty/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font==null) throw new InvalidOperationException("Missing Day 1 TMP essential resources.");
            Operator[] prefabs=Day2RigFactory.CreatePrefabs(profiles);
            Scene original=SceneManager.GetActiveScene();
            Scene scene=SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened=!scene.isLoaded;
            if (opened) scene=EditorSceneManager.OpenScene(Day1Builder.SandboxPath,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                RemoveOwnedRoot(scene,SquadRootName);
                RemoveOwnedRoot(scene,HudRootName);
                var root=new GameObject(SquadRootName);
                var roster=new Operator[3];
                int agentType=Day1Builder.FindAgent("Operator");
                var filter=new NavMeshQueryFilter { agentTypeID=agentType,areaMask=NavMesh.AllAreas };
                for (int i=0;i<3;i++)
                {
                    Vector3 spawn=new Vector3((i-1)*1.4f,0f,-3f);
                    if (!NavMesh.SamplePosition(spawn,out NavMeshHit hit,0.5f,filter)) throw new InvalidOperationException("Operator spawn is outside its NavMesh.");
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[i].gameObject,scene);
                    instance.transform.SetParent(root.transform,true); instance.transform.position=hit.position;
                    roster[i]=instance.GetComponent<Operator>();
                }
                Camera camera=FindInScene<Camera>(scene);
                var manager=root.AddComponent<SquadManager>();
                Day2RigFactory.SetObjects(manager,"operators",roster);
                Day2RigFactory.SetObject(manager,"viewCamera",camera);
                var controller=root.AddComponent<SquadInputController>();
                Day2RigFactory.SetObject(controller,"squad",manager);
                Day2RigFactory.SetObject(controller,"inputActions",input);
                CreateHud(manager);
                UpdateControls(scene);
                Day3Builder.ConfigureSandbox(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save integrated sandbox.");
                UpdateMenu();
                AssetDatabase.SaveAssets();
                Validate();
                Directory.CreateDirectory("Logs/Day2");
                File.WriteAllText("Logs/Day2/Generation.txt","Operator prefabs, five animation clips, locomotion blend trees, input and squad HUD integrated.\n");
                Debug.Log("Blackout Protocol Day 2 integrated into the sandbox.");
            }
            finally
            {
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                if (opened) EditorSceneManager.CloseScene(scene,true);
            }
        }

        [MenuItem("Tools/Blackout Protocol/Day 2/Validate integration")]
        public static void Validate()
        {
            Day1Builder.Validate();
            Scene original=SceneManager.GetActiveScene();
            Scene scene=SceneManager.GetSceneByPath(Day1Builder.SandboxPath);
            bool opened=!scene.isLoaded;
            if (opened) scene=EditorSceneManager.OpenScene(Day1Builder.SandboxPath,OpenSceneMode.Additive);
            try
            {
                Operator[] roster=ComponentsInScene<Operator>(scene);
                if (roster.Length!=3) throw new InvalidOperationException("The sandbox must contain exactly three operators.");
                if (ComponentsInScene<SquadManager>(scene).Length!=1 || ComponentsInScene<SquadInputController>(scene).Length!=1
                    || ComponentsInScene<SquadHud>(scene).Length!=1) throw new InvalidOperationException("Squad systems are missing or duplicated.");
                foreach (Operator op in roster)
                {
                    if (op.Profile==null || !op.Profile.IsValid) throw new InvalidOperationException("Invalid operator profile.");
                    NavMeshAgent agent=op.GetComponent<NavMeshAgent>();
                    if (agent.agentTypeID!=Day1Builder.FindAgent("Operator") || !Mathf.Approximately(agent.radius,0.35f)
                        || !Mathf.Approximately(agent.height,1.8f) || !Mathf.Approximately(agent.speed,op.Profile.WalkingSpeed))
                        throw new InvalidOperationException("Operator agent metrics differ from GDD.");
                    Animator animator=op.GetComponentInChildren<Animator>();
                    if (animator==null || animator.avatar==null || !animator.avatar.isValid || animator.runtimeAnimatorController==null || animator.applyRootMotion)
                        throw new InvalidOperationException("Operator animation is not configured.");
                    if (op.SamplePoints==null || op.SamplePoints.Length!=3) throw new InvalidOperationException("Missing body sample points.");
                    float[] heights={1.7f,1.2f,0.3f};
                    for (int i=0;i<3;i++) if (Mathf.Abs(op.SamplePoints[i].position.y-op.transform.position.y-heights[i])>0.015f)
                        throw new InvalidOperationException("Incorrect sample-point height.");
                }
                InputActionAsset input=AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
                foreach (string action in new[] {"Point","Select","Move","Select1","Select2","Select3","Cycle","SelectAll","AdditiveSelection"})
                    if (input.FindAction("Gameplay/"+action)==null) throw new InvalidOperationException("Missing input: "+action);
                foreach (string clipName in new[] {"Idle","Walk","Run","CrouchIdle","CrouchWalk"})
                {
                    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Day2RigFactory.Animation+clipName+".anim");
                    if (clip==null || clip.length<=0f || clip.legacy) throw new InvalidOperationException("Missing animator clip: "+clipName);
                }
                Directory.CreateDirectory("Logs/Day2");
                File.WriteAllText("Logs/Day2/Validation.txt","PASS: 3 operators, unique squad/input/HUD, GDD agent metrics, generic avatars, animator clips, sample heights and gameplay bindings.\n");
                Debug.Log("Day 2 asset validation passed.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene,true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
        }

        [MenuItem("Tools/Blackout Protocol/Day 2/Build Windows x64")]
        public static void BuildWindows()
        {
            Validate();
            Directory.CreateDirectory("Builds/Day2");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            var enabled=new System.Collections.Generic.List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes) if (scene.enabled) enabled.Add(scene.path);
            BuildReport report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=enabled.ToArray(),
                locationPathName="Builds/Day2/BlackoutProtocol.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development });
            if (report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException("Windows build failed: "+report.summary.result);
            Directory.CreateDirectory("Logs/Day2");
            File.WriteAllText("Logs/Day2/Build.txt","Windows x64: "+report.summary.result+"\nBytes: "+report.summary.totalSize
                +"\nErrors: "+report.summary.totalErrors+"\nWarnings: "+report.summary.totalWarnings+"\nDuration: "+report.summary.totalTime);
        }

        private static void ConfigureLayer()
        {
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layer=tags.FindProperty("layers").GetArrayElementAtIndex(9);
            if (!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue!="Operators") throw new InvalidOperationException("Layer 9 is occupied.");
            layer.stringValue="Operators"; tags.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static InputActionAsset ConfigureInput()
        {
            var source=AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (source==null) throw new InvalidOperationException("Missing shared input asset.");
            var copy=Object.Instantiate(source); copy.name="BlackoutInput";
            var map=copy.FindActionMap("Gameplay",true);
            Add(map,"Point",InputActionType.PassThrough,"<Mouse>/position","Vector2");
            Add(map,"Select",InputActionType.Button,"<Mouse>/leftButton");
            Add(map,"Move",InputActionType.Button,"<Mouse>/rightButton");
            Add(map,"Select1",InputActionType.Button,"<Keyboard>/1");
            Add(map,"Select2",InputActionType.Button,"<Keyboard>/2");
            Add(map,"Select3",InputActionType.Button,"<Keyboard>/3");
            // Keyboard control names are "1"/"2"/"3"; Digit1 is the C# Key enum name.
            for (int i=1;i<=3;i++)
            {
                InputAction action=map.FindAction("Select"+i,true);
                for (int binding=0;binding<action.bindings.Count;binding++)
                    if (action.bindings[binding].path=="<Keyboard>/digit"+i)
                        action.ChangeBinding(binding).WithPath("<Keyboard>/"+i);
            }
            Add(map,"Cycle",InputActionType.Button,"<Keyboard>/tab");
            if (map.FindAction("SelectAll")==null)
            {
                var all=map.AddAction("SelectAll",InputActionType.Button);
                all.AddCompositeBinding("ButtonWithOneModifier").With("Modifier","<Keyboard>/leftCtrl").With("Button","<Keyboard>/a");
                all.AddCompositeBinding("ButtonWithOneModifier").With("Modifier","<Keyboard>/rightCtrl").With("Button","<Keyboard>/a");
            }
            if (map.FindAction("AdditiveSelection")==null)
            {
                var additive=map.AddAction("AdditiveSelection",InputActionType.Button);
                additive.AddBinding("<Keyboard>/leftShift"); additive.AddBinding("<Keyboard>/rightShift");
            }
            Add(map,"Pause",InputActionType.Button,"<Keyboard>/space");
            Add(map,"Crouch",InputActionType.Button,"<Keyboard>/c");
            Add(map,"Hold",InputActionType.Button,"<Keyboard>/h");
            Add(map,"Column",InputActionType.Button,"<Keyboard>/g");
            Add(map,"VisionOverlay",InputActionType.Button,"<Keyboard>/v");
            Add(map,"DebugOverlay",InputActionType.Button,"<Keyboard>/f1");
            Add(map,"BreachModifier",InputActionType.Button,"<Keyboard>/b");
            Add(map,"LockpickModifier",InputActionType.Button,"<Keyboard>/l");
            Add(map,"KeycardModifier",InputActionType.Button,"<Keyboard>/k");
            Add(map,"FocusFireModifier",InputActionType.Button,"<Keyboard>/f");
            Add(map,"FireRule",InputActionType.Button,"<Keyboard>/y");
            Add(map,"ReloadWeapon",InputActionType.Button,"<Keyboard>/r");
            Add(map,"RadialMenu",InputActionType.Button,"<Keyboard>/q");
            Add(map,"CloseRadial",InputActionType.Button,"<Keyboard>/escape");
            Add(map,"Objectives",InputActionType.Button,"<Keyboard>/o");
            for (int key = 4; key <= 8; key++) Add(map,"Radial" + key,InputActionType.Button,"<Keyboard>/" + key);
            if (map.FindAction("RunModifier")==null)
            {
                var run=map.AddAction("RunModifier",InputActionType.Button);
                run.AddBinding("<Keyboard>/leftCtrl"); run.AddBinding("<Keyboard>/rightCtrl");
            }
            var tactical=copy.FindActionMap("Tactical",true);
            if (tactical.FindAction("SuppressPan")==null)
            {
                var suppress=tactical.AddAction("SuppressPan",InputActionType.Button);
                suppress.AddBinding("<Keyboard>/leftCtrl"); suppress.AddBinding("<Keyboard>/rightCtrl");
            }
            File.WriteAllText(InputPath,copy.ToJson()); Object.DestroyImmediate(copy);
            AssetDatabase.ImportAsset(InputPath,ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        }

        private static void Add(InputActionMap map,string name,InputActionType type,string binding,string layout=null)
        { if (map.FindAction(name)==null) map.AddAction(name,type,binding,expectedControlLayout:layout); }

        private static OperatorProfile[] CreateProfiles()
        {
            string[] names={"Alpha","Bravo","Charlie"};
            int[] health={100,80,90}; float[] armor={0.35f,0f,0.15f}; float[] speed={0.92f,1f,1f}; float[] noise={1.2f,0.7f,1f};
            Color[] colors={new Color(1f,0.69f,0.28f),new Color(0.32f,0.78f,1f),new Color(0.38f,0.95f,0.65f)};
            var profiles=new OperatorProfile[3];
            for (int i=0;i<3;i++)
            {
                string path=Root+"Data/Operators/"+names[i]+".asset";
                var profile=AssetDatabase.LoadAssetAtPath<OperatorProfile>(path);
                if (profile==null) { profile=ScriptableObject.CreateInstance<OperatorProfile>(); AssetDatabase.CreateAsset(profile,path); }
                profile.Id=i; profile.DisplayName=names[i]; profile.Role=(OperatorRole)i; profile.MaxHealth=health[i];
                profile.TorsoArmorReduction=armor[i]; profile.MovementMultiplier=speed[i]; profile.MovementNoiseMultiplier=noise[i]; profile.SelectionColor=colors[i];
                EditorUtility.SetDirty(profile); profiles[i]=profile;
            }
            return profiles;
        }

        private static void CreateHud(SquadManager manager)
        {
            var root=new GameObject(HudRootName,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay; root.GetComponent<Canvas>().sortingOrder=10;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920f,1080f); scaler.matchWidthOrHeight=0.5f;
            var buttons=new Button[3]; var states=new TMP_Text[3];
            string[] roles={"BREACHER","INFILTRATOR","TECH"};
            for (int i=0;i<3;i++)
            {
                var button=new GameObject(manager[i].Profile.DisplayName,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button)).GetComponent<Button>();
                Layout(button.GetComponent<RectTransform>(),root.transform,new Vector2(0.02f+i*0.16f,0.09f),new Vector2(0.17f+i*0.16f,0.205f));
                button.GetComponent<Image>().color=new Color(0.09f,0.14f,0.18f,0.97f);
                Text(button.transform,(i+1)+" / "+manager[i].Profile.DisplayName.ToUpperInvariant(),24f,new Vector2(0.06f,0.59f),new Vector2(0.96f,0.96f));
                Text(button.transform,roles[i],16f,new Vector2(0.06f,0.31f),new Vector2(0.96f,0.58f));
                states[i]=Text(button.transform,"Listo",18f,new Vector2(0.06f,0.03f),new Vector2(0.96f,0.31f));
                buttons[i]=button;
            }
            var drag=new GameObject("SelectionRectangle",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Outline)).GetComponent<Image>();
            drag.transform.SetParent(root.transform,false); drag.color=new Color(0.2f,0.9f,0.8f,0.12f); drag.raycastTarget=false;
            drag.GetComponent<Outline>().effectColor=new Color(0.3f,1f,0.85f,0.9f);
            drag.rectTransform.anchorMin=drag.rectTransform.anchorMax=new Vector2(0.5f,0.5f); drag.rectTransform.pivot=Vector2.zero;
            drag.gameObject.SetActive(false);
            TMP_Text status=Text(root.transform,"",23f,new Vector2(0.52f,0.1f),new Vector2(0.98f,0.15f));
            Text(root.transform,"CAMARA  WASD / Central / Rueda / Home",18f,new Vector2(0.55f,0.16f),new Vector2(0.98f,0.195f));
            var hud=root.AddComponent<SquadHud>();
            Day2RigFactory.SetObject(hud,"squad",manager); Day2RigFactory.SetObjects(hud,"operatorButtons",buttons);
            Day2RigFactory.SetObjects(hud,"operatorStates",states); Day2RigFactory.SetObject(hud,"status",status);
            Day2RigFactory.SetObject(hud,"dragBox",drag.rectTransform); Day2RigFactory.SetObject(hud,"canvasRect",root.GetComponent<RectTransform>());
        }

        private static void UpdateControls(Scene scene)
        {
            foreach (TMP_Text label in ComponentsInScene<TMP_Text>(scene))
                if (label.text.StartsWith("WASD  Mover",StringComparison.Ordinal))
                    label.text="1/2/3  Elegir    |    Tab  Cambiar    |    Ctrl+A  Todos    |    Clic / arrastre  Seleccion    |    Clic derecho  Mover";
        }

        private static void UpdateMenu()
        {
            const string path=Root+"Scenes/01_MainMenu.unity";
            Scene scene=SceneManager.GetSceneByPath(path); bool opened=!scene.isLoaded;
            Scene original=SceneManager.GetActiveScene();
            if (opened) scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            foreach (TMP_Text label in ComponentsInScene<TMP_Text>(scene))
                if (label.text.Contains("LABORATORIO TACTICO")) { label.text="ENTRENAMIENTO TACTICO / ESCUADRON"; EditorUtility.SetDirty(label); }
            EditorSceneManager.SaveScene(scene);
            if (opened) EditorSceneManager.CloseScene(scene,true);
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
        }

        private static void RemoveOwnedRoot(Scene scene,string name)
        { foreach (GameObject root in scene.GetRootGameObjects()) if (root.name==name) Object.DestroyImmediate(root); }

        private static T FindInScene<T>(Scene scene) where T:Component
        { T[] values=ComponentsInScene<T>(scene); if (values.Length==0) throw new InvalidOperationException("Missing "+typeof(T).Name); return values[0]; }

        internal static T[] ComponentsInScene<T>(Scene scene) where T:Component
        {
            var values=new System.Collections.Generic.List<T>();
            foreach (GameObject root in scene.GetRootGameObjects()) values.AddRange(root.GetComponentsInChildren<T>(true));
            return values.ToArray();
        }

        private static TMP_Text Text(Transform parent,string value,float size,Vector2 min,Vector2 max)
        {
            var text=new GameObject("Text",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.font=font; text.text=value; text.fontSize=size; text.color=new Color(0.88f,0.95f,0.96f);
            text.raycastTarget=false; text.alignment=TextAlignmentOptions.MidlineLeft; text.textWrappingMode=TextWrappingModes.NoWrap;
            Layout(text.rectTransform,parent,min,max); return text;
        }

        private static void Layout(RectTransform rect,Transform parent,Vector2 min,Vector2 max)
        { rect.SetParent(parent,false); rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero; }
    }
}
