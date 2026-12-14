using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Squad.CameraSystem;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static BlackoutProtocol.Editor.Day13Builder;

namespace BlackoutProtocol.Editor
{
    public static class CampaignBuilder
    {
        internal static readonly string[] Titles = { "Muelle frío", "Puerto de aduanas", "Almacenes del distrito",
            "Terminal ferroviaria", "Prisión del norte", "Centro de comunicaciones", "Búnker de mando",
            "Laboratorio Helix", "Planta química", "Base Blackout" };
        private static readonly string[] Briefings =
        {
            "Infiltra el muelle original. Recupera el manifiesto en D y activa la baliza en C. Extrae por F.",
            "Cruza las filas de contenedores y las grúas de aduanas. Los pasos laterales permiten rodear las cámaras.",
            "Usa los pasillos de estanterías para cortar visión. El despacho del fondo está separado del patio de carga.",
            "Los vagones obligan a alternar entre vías y andenes. Planea los cruces abiertos antes de avanzar.",
            "Dos alas de celdas rodean el corredor de vigilancia. Evita quedar expuesto en la espina central.",
            "Las casetas de relés forman sectores de vigilancia cruzada. Desactiva la red antes de tomar el patio norte.",
            "Los muros de explosión fuerzan rodeos alternados. La puerta bloqueada abre un atajo si recuperas la tarjeta.",
            "Las cámaras cubren el eje de laboratorios. Usa cámaras laterales y mesas como cobertura física.",
            "Los tanques rompen visión y el metal amplifica pasos. Dos barreras separan los corredores de mantenimiento.",
            "Tres cinturones defensivos protegen el mando. Combina accesos, hackeo y ventanas de patrulla para extraer."
        };
        private static readonly string[] Plans =
        {
            "Avanza entre contenedores y usa las grúas como referencia. Cruza el muelle expuesto solo cuando la patrulla se aleje.",
            "Rodea aduanas por los pasillos entre contenedores; reserva el cruce abierto para el cambio de barrido de las cámaras.",
            "Sigue los pasillos de estanterías y cambia de fila detrás de la carga. Evita atravesar el patio central a la vista.",
            "Usa los vagones para cortar la línea de visión. Cruza las vías en diagonal cuando las patrullas cubran el andén opuesto.",
            "Flanquea por una de las alas de celdas y evita la espina central vigilada. Conserva una ruta de retirada hacia el perímetro.",
            "Avanza de caseta en caseta; las antenas señalan los relés y la vigilancia se solapa en el patio norte.",
            "Alterna cobertura entre muros de explosión. La tarjeta del sector permite abrir el acceso bloqueado sin exponer al equipo.",
            "Evita el eje observado por cámaras y usa mesas y módulos laterales para acercarte al terminal.",
            "Rodea los tanques para romper visión. El suelo metálico propaga más ruido: desplázate despacio antes de cruzar cada barrera.",
            "Divide el avance en tres cinturones: perímetro, ala de servicio y mando. Desactiva la vigilancia antes del último cruce."
        };
        private static readonly string[] PrimaryObjectives =
        {
            "P1 · Recuperar el manifiesto de carga.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F.",
            "P1 · Recuperar el registro aduanero.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F.",
            "P1 · Recuperar el manifiesto del almacén.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F.",
            "P1 · Recuperar la hoja de carga ferroviaria.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F.",
            "P1 · Recuperar el registro de traslados.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F.",
            "P1 · Recuperar el plan de comunicaciones.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F.",
            "P1 · Recuperar las órdenes del búnker.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F.",
            "P1 · Recuperar el expediente Helix.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F.",
            "P1 · Recuperar el informe de producción.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F.",
            "P1 · Recuperar el protocolo Blackout.\nP2 · Activar la baliza de extracción.\nEXTRACCIÓN · Reunir al escuadrón en F."
        };
        private static readonly string[] AlphaOrders =
        {
            "BREACHER · Abre con brecha la puerta de seguridad que corta la ruta directa. Avanza primero y cubre el cruce del muelle.",
            "BREACHER · Abre con brecha el acceso de aduanas cuando el pasillo principal esté vigilado; cubre a Bravo durante P1.",
            "BREACHER · Abre el portón de seguridad si bloquea el cambio de pasillo. Protege el avance entre las filas de carga.",
            "BREACHER · Abre con brecha el acceso ferroviario cuando convenga al equipo. Cubre el cruce de vías desde el andén.",
            "BREACHER · Abre la puerta de seguridad del ala elegida y sostiene el cruce de la espina central.",
            "BREACHER · Fuerza el acceso de seguridad del sector de relés y protege el cruce del patio norte.",
            "BREACHER · Abre con brecha el acceso bloqueado si el equipo no usa la tarjeta. Protege a Charlie durante el hackeo.",
            "BREACHER · Abre el acceso del laboratorio que interrumpa la ruta segura y cubre el corredor durante la recuperación.",
            "BREACHER · Fuerza la barrera de mantenimiento si impide el paso. Cubre al equipo mientras cruza el suelo metálico.",
            "BREACHER · Abre el acceso del cinturón defensivo que bloquee al escuadrón y sostiene la entrada al mando."
        };
        private static readonly string[] BravoOrders =
        {
            "INFILTRATOR · Neutraliza en silencio a un guardia del muelle y recupera el manifiesto P1 antes de que rote la patrulla.",
            "INFILTRATOR · Rodea las grúas por el pasillo lateral, neutraliza en silencio a un guardia y recupera el registro P1.",
            "INFILTRATOR · Usa las estanterías para aislar a un guardia, neutralízalo en silencio y recupera el manifiesto P1.",
            "INFILTRATOR · Usa la cobertura de los vagones, neutraliza en silencio a un guardia de carga y recupera P1.",
            "INFILTRATOR · Entra por el ala con menor vigilancia, neutraliza en silencio a un guardia y recupera P1.",
            "INFILTRATOR · Se infiltra entre las casetas, neutraliza en silencio a un guardia y recupera el plan P1.",
            "INFILTRATOR · Rodea el muro de explosión, neutraliza en silencio a un guardia del archivo y recupera P1.",
            "INFILTRATOR · Se acerca al archivo por los módulos laterales, neutraliza en silencio a un guardia y recupera P1.",
            "INFILTRATOR · Se mueve agachado alrededor de los tanques, neutraliza en silencio a un guardia y recupera P1.",
            "INFILTRATOR · Usa los flancos entre cinturones, neutraliza en silencio a un guardia y recupera el protocolo P1."
        };
        private static readonly string[] CharlieOrders =
        {
            "TECH · Desactiva las cámaras desde el terminal y activa P2. Avisa al equipo cuando el corredor quede libre.",
            "TECH · Hackea la red de cámaras de aduanas, confirma el corredor seguro y activa la baliza P2.",
            "TECH · Desactiva la red de vigilancia antes de abandonar el almacén y activa la baliza P2.",
            "TECH · Hackea las cámaras antes del cruce final y activa P2 cuando Bravo confirme la ruta despejada.",
            "TECH · Desactiva la vigilancia central antes de cruzar la espina y activa la baliza P2.",
            "TECH · Hackea las cámaras de los relés, reduce la vigilancia del patio y activa P2.",
            "TECH · Desactiva la red del búnker desde el terminal y activa P2 tras asegurar el segundo sector.",
            "TECH · Apaga las cámaras desde el terminal y activa P2 después de confirmar la salida del laboratorio.",
            "TECH · Desactiva las cámaras de la planta y activa P2 cuando el escuadrón haya superado la última barrera.",
            "TECH · Hackea la red de mando antes del último cinturón y activa P2 para habilitar la extracción."
        };
        private static readonly string[] Layers = { "Systems", "Geometry", "Lighting", "Gameplay", "Audio" };
        private static readonly float[] GuardColumns = { -0.43f, -0.14f, 0.14f, 0.43f };
        private const string MenuPath = Root + "Scenes/01_MainMenu.unity";
        // Opening scenes can unload assets held only on the managed call stack. Keep the authoring
        // catalog rooted until all serialized SceneSet references have been written to disk.
        private static CampaignCatalog authoringCatalog;
        private static string ScenePath(int level, int layer) => level == 1
            ? Root + "Scenes/" + (10 + layer) + "_M01_" + Layers[layer] + ".unity"
            : Root + "Scenes/Campaign/L" + level.ToString("00") + "_" + Layers[layer] + ".unity";

        [MenuItem("Tools/Blackout Protocol/Campaign/Create Ten Levels")]
        public static void Generate()
        {
            RequireStoppedAndSaved();
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Directory.CreateDirectory(Root + "Scenes/Campaign");
                Directory.CreateDirectory(Root + "Art/Campaign");
                Directory.CreateDirectory(Root + "Resources");
                Directory.CreateDirectory("Logs/Campaign");
                AssetDatabase.Refresh();
                var sets = new SceneSet[10]; sets[0] = Load<SceneSet>("Settings/Mission01.asset");
                for(int level=2;level<=10;level++)
                {
                    string setPath=Root+"Settings/Mission"+level.ToString("00")+".asset";
                    var set=AssetDatabase.LoadAssetAtPath<SceneSet>(setPath);
                    if(set==null) { set=ScriptableObject.CreateInstance<SceneSet>(); AssetDatabase.CreateAsset(set,setPath); }
                    var data=new SerializedObject(set);
                    data.FindProperty("loadMode").intValue=(int)LoadSceneMode.Additive;
                    SerializedProperty paths=data.FindProperty("scenePaths"); paths.arraySize=5;
                    for(int layer=0;layer<5;layer++) paths.GetArrayElementAtIndex(layer).stringValue=ScenePath(level,layer);
                    data.ApplyModifiedPropertiesWithoutUndo(); sets[level-1]=set;
                }
                string catalogPath=Root+"Resources/CampaignCatalog.asset";
                var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>(catalogPath);
                if(catalog==null) { catalog=ScriptableObject.CreateInstance<CampaignCatalog>(); AssetDatabase.CreateAsset(catalog,catalogPath); }
                Day2RigFactory.SetObjects(catalog,"missions",sets);
                var fields=new SerializedObject(catalog);
                SetStrings(fields.FindProperty("titles"),Titles); SetStrings(fields.FindProperty("briefings"),Briefings);
                SetStrings(fields.FindProperty("plans"),Plans); SetStrings(fields.FindProperty("primaryObjectives"),PrimaryObjectives);
                SetStrings(fields.FindProperty("alphaOrders"),AlphaOrders); SetStrings(fields.FindProperty("bravoOrders"),BravoOrders);
                SetStrings(fields.FindProperty("charlieOrders"),CharlieOrders);
                fields.ApplyModifiedPropertiesWithoutUndo();
                authoringCatalog=catalog;
                AssetDatabase.SaveAssets();
                // Add progression to M01's UI, keeping its geometry, lighting and population intact.
                Scene original=EditorSceneManager.OpenScene(ScenePath(1,0),OpenSceneMode.Single);
                ConfigureResults(original); Save(original);
                for(int level=2;level<=10;level++) GenerateLevel(level,authoringCatalog.Mission(level-1),authoringCatalog.Mission(0));
                Scene menu=EditorSceneManager.OpenScene(MenuPath,OpenSceneMode.Single);
                ConfigureMenu(menu); Save(menu);
                var build=new List<EditorBuildSettingsScene>();
                foreach(string path in new[]{Root+"Scenes/00_Bootstrap.unity",MenuPath,Root+"Scenes/02_Sandbox_Dev.unity"})
                    build.Add(new EditorBuildSettingsScene(path,true));
                for(int level=1;level<=10;level++) for(int layer=0;layer<5;layer++)
                    build.Add(new EditorBuildSettingsScene(ScenePath(level,layer),true));
                EditorBuildSettings.scenes=build.ToArray(); AssetDatabase.SaveAssets();
            }
            finally { if(setup.Length>0) EditorSceneManager.RestoreSceneManagerSetup(setup); authoringCatalog=null; }
            Validate();
        }

        private static void GenerateLevel(int level,SceneSet set,SceneSet original)
        {
            // Independent scenes preserve cross-object references inside the proven systems/audio graphs.
            CopyScene(ScenePath(1,0),ScenePath(level,0)); CopyScene(ScenePath(1,4),ScenePath(level,4));
            Scene geometry=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            SceneManager.SetActiveScene(geometry);
            var root=new GameObject("L"+level.ToString("00")+"_Geometry");
            var layout=new CampaignLayout(level,root.transform); layout.Generate(); layout.Bake();
            Save(geometry,ScenePath(level,1));
            SnapLayout(layout);
            Scene gameplay=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(gameplay); GeneratePopulation(gameplay,layout);
            Save(gameplay,ScenePath(level,3));
            Scene lighting=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(lighting); GenerateLighting(layout); Save(lighting,ScenePath(level,2));
            // Load the copied systems last so they cannot activate before serialized mission references change.
            Scene systems=EditorSceneManager.OpenScene(ScenePath(level,0),OpenSceneMode.Additive);
            SceneManager.SetActiveScene(systems); ReplaceSceneSet(systems,original,set);
            ConfigureSystems(systems,layout,set); Save(systems);
            Scene audio=EditorSceneManager.OpenScene(ScenePath(level,4),OpenSceneMode.Additive);
            ReplaceSceneSet(audio,original,set); Save(audio);
            Debug.Log("Authored campaign level "+level+": "+Titles[level-1]);
        }

        private static void ConfigureSystems(Scene scene,CampaignLayout layout,SceneSet set)
        {
            Operator[] operators=Day2Builder.ComponentsInScene<Operator>(scene);
            for(int i=0;i<operators.Length;i++) operators[i].transform.position=layout.Spawn+Vector3.right*(i-1)*1.25f;
            Day2Builder.ComponentsInScene<ExtractionZone>(scene)[0].transform.position=layout.Extraction;
            MissionBootstrap bootstrap=Day2Builder.ComponentsInScene<MissionBootstrap>(scene)[0];
            var fields=new SerializedObject(bootstrap);
            fields.FindProperty("gameplayPath").stringValue=ScenePath(layout.Level,3); fields.ApplyModifiedPropertiesWithoutUndo();
            string profilePath=Root+"Settings/Mission"+layout.Level.ToString("00")+"Camera.asset";
            var profile=AssetDatabase.LoadAssetAtPath<TacticalCameraProfile>(profilePath);
            if(profile==null)
            {
                profile=Object.Instantiate(Load<TacticalCameraProfile>("Settings/Mission01Camera.asset"));
                AssetDatabase.CreateAsset(profile,profilePath);
            }
            profile.BoundsMin=new Vector2(-layout.Width/2+2f,-layout.Depth/2+2f);
            profile.BoundsMax=-profile.BoundsMin; profile.InitialPivot=layout.Spawn+new Vector3(18f,0f,12f);
            profile.InitialDistance=38f; profile.MaxDistance=Mathf.Max(layout.Width,layout.Depth)*1.05f;
            profile.PanSpeed=19f; EditorUtility.SetDirty(profile);
            Set(Day2Builder.ComponentsInScene<TacticalCameraController>(scene)[0],"profile",profile);
            foreach(Camera view in Day2Builder.ComponentsInScene<Camera>(scene)) view.useOcclusionCulling=false;
            // UI arrows are baked up front for every observer; no buffer grows in a detection tick.
            var edge=Day2Builder.ComponentsInScene<ThreatEdgeHud>(scene)[0];
            var arrowsProperty=new SerializedObject(edge).FindProperty("arrows");
            var arrows=new TMP_Text[layout.GuardCount+layout.CameraCount];
            for(int i=0;i<arrows.Length;i++) arrows[i]=i<arrowsProperty.arraySize
                ?(TMP_Text)arrowsProperty.GetArrayElementAtIndex(i).objectReferenceValue
                :Object.Instantiate(arrows[0],arrows[0].transform.parent,false);
            Day2RigFactory.SetObjects(edge,"arrows",arrows);
            foreach(TMP_Text label in Day2Builder.ComponentsInScene<TMP_Text>(scene))
                if(label.name=="ObjectivesTitle") label.text="OBJETIVOS · NIVEL "+layout.Level;
            foreach(MissionTutorial tutorial in Day2Builder.ComponentsInScene<MissionTutorial>(scene))
            {
                var tutorialData=new SerializedObject(tutorial);
                tutorialData.FindProperty("genericObjectives").boolValue=true; tutorialData.ApplyModifiedPropertiesWithoutUndo();
            }
            // The M01 research protocol contains authored entry planes specific to that map.
            foreach(PlaytestRecorder recorder in Day2Builder.ComponentsInScene<PlaytestRecorder>(scene)) recorder.enabled=false;
            ConfigureResults(scene); ModalScopeAuthoring.Configure(scene);
            // New blockouts do not reuse M01's baked occlusion or lightmaps.
            Lightmapping.lightingDataAsset=null; LightmapSettings.lightmaps=Array.Empty<LightmapData>();
            RenderSettings.fog=false; RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(0.39f,0.44f,0.53f); RenderSettings.ambientIntensity=1f;
            SceneManager.SetActiveScene(scene);
        }

        private static void GeneratePopulation(Scene scene,CampaignLayout layout)
        {
            var population=new GameObject("L"+layout.Level.ToString("00")+"_Population"); population.SetActive(false);
            Transform root=population.transform, guardRoot=Child(root,"Guards",Vector3.zero);
            var prefab=Load<GameObject>("Prefabs/AI/Guard.prefab");
            var guards=new GuardController[layout.GuardCount];
            var filter=new NavMeshQueryFilter { agentTypeID=Day12Builder.AgentId("Guard"),areaMask=NavMesh.AllAreas };
            for(int i=0;i<guards.Length;i++)
            {
                float x=GuardColumns[i%4];
                // In ten/eleven-guard layouts the final row still protects both objective wings.
                if(i>=8 && guards.Length<12) x=i==8?-0.43f:i==guards.Length-1?0.43f:0f;
                float z=-0.08f+(i/4)*0.16f;
                Vector3 first=Snap(layout.At(x,z),filter,9f,layout.Spawn), second=Snap(first+Vector3.forward*4f,filter,4f,first);
                Vector3 third=Snap(first+Vector3.right*(i%2==0?5f:-5f),filter,4f,first);
                guards[i]=Day8Builder.AddPatrol(scene,guardRoot,prefab,"Patrol_"+(i+1),i,first,second,third,i%2==0?0f:180f);
                if(i>=guards.Length-layout.HeavyCount)
                {
                    var data=new SerializedObject(guards[i]); data.FindProperty("heavyArmor").boolValue=true; data.ApplyModifiedPropertiesWithoutUndo();
                    Set(guards[i].GetComponent<WeaponController>(),"data",Load<WeaponData>("Data/Weapons/Carbine556.asset"));
                }
            }
            var cameras=new SecurityCamera[layout.CameraCount];
            Material coneMaterial=prefab.GetComponentInChildren<VisionConeOverlay>(true).GetComponent<Renderer>().sharedMaterial;
            Transform cameraRoot=Child(root,"Cameras",Vector3.zero);
            for(int i=0;i<cameras.Length;i++)
            {
                float x=i%2==0?-0.18f:0.18f, z=-0.18f+(i/2)*0.23f;
                Vector3 point=Snap(layout.At(x,z),filter,8f,layout.Spawn);
                SecurityCamera camera=Day10Builder.AddCamera(cameraRoot,Accent,"Camera_"+(i+1),point,
                    Quaternion.Euler(0f,i%2==0?90f:270f,0f),guards.Length+i,Vector3.up*2.7f);
                Day6Builder.ConfigureGuard(camera.gameObject);
                camera.GetComponentInChildren<DetectionIndicator>(true).transform.localPosition=Vector3.up*3f;
                var cone=new GameObject("CameraCone",typeof(MeshFilter),typeof(MeshRenderer),typeof(VisionConeOverlay));
                cone.transform.SetParent(camera.transform,false);
                var renderer=cone.GetComponent<MeshRenderer>(); renderer.sharedMaterial=coneMaterial;
                renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
                Set(cone.GetComponent<VisionConeOverlay>(),"sensor",camera.GetComponent<VisionSensor>());
                Day2RigFactory.SetObjects(cone.GetComponent<VisionConeOverlay>(),"blindSpots",Array.Empty<Renderer>());
                cameras[i]=camera;
            }
            TrainingObjectiveTarget[] objectives=
            {
                Day13Population.Primary(root,Child(root,"P1_ManifestSocket",layout.Manifest),TrainingObjective.Manifest,Vector3.forward*0.65f),
                Day13Population.Primary(root,Child(root,"P2_BeaconSocket",layout.Beacon),TrainingObjective.Beacon,Vector3.forward*0.65f)
            };
            SecurityTerminal hack=Day13Population.Terminal(root,Child(root,"CameraTerminalSocket",layout.Terminal),"HACKEAR RED DE CÁMARAS");
            Day2RigFactory.SetObjects(hack,"network",cameras);
            Set(hack,"campaignTechTerminal",true);
            SecurityTerminal panel=Day13Population.Terminal(root,Child(root,"AlarmSocket",layout.Alarm),"S1 SABOTEAR ALARMA");
            var alarm=panel.gameObject.AddComponent<AlarmDevice>(); Set(alarm,"approach",panel.transform.Find("Approach")); Set(panel,"alarm",alarm);
            AccessCard card=Day13Population.CreateCard(root,Child(root,"KeycardSocket",layout.Card));
            for(int i=0;i<layout.Doors.Count;i++)
            {
                Door door=Day9Builder.CreateDoor(root,"SecurityDoor_"+i,layout.Doors[i],
                    i==0?DoorState.Locked:DoorState.Closed,Accent,width:3.3f,
                    label:i==0?"ALPHA · BRECHA":"ACCESO DE SEGURIDAD");
                Set(door,"campaignAssignmentDoor",i==0);
            }
            for(int i=0;i<layout.Cover.Count;i++)
            {
                Vector3 at=Snap(layout.Cover[i],filter,1f,layout.Spawn);
                var point=Child(root,"Cover_"+i,at).gameObject.AddComponent<CoverPoint>(); Day10Builder.MarkCover(point,Accent);
            }
            Day13Population.Bind(population,guards,cameras,objectives,alarm,card);
        }

        private static void GenerateLighting(CampaignLayout layout)
        {
            var root=new GameObject("L"+layout.Level.ToString("00")+"_Lighting");
            Transform moon=Child(root.transform,"Moon",Vector3.zero); moon.rotation=Quaternion.Euler(55f,-35f,0f);
            Light fill=moon.gameObject.AddComponent<Light>(); fill.type=LightType.Directional; fill.intensity=0.9f;
            fill.color=new Color(0.65f,0.75f,1f); fill.shadows=LightShadows.None;
            for(int i=0;i<2;i++)
            {
                Vector3 at=layout.At(i==0?-0.22f:0.22f,i==0?-0.10f:0.25f);
                Transform t=Child(root.transform,"SearchLight_"+i,at+Vector3.up*8f); t.rotation=Quaternion.Euler(90f,0f,0f);
                Light light=t.gameObject.AddComponent<Light>(); light.type=LightType.Spot; light.range=25f;
                light.spotAngle=100f; light.innerSpotAngle=65f; light.intensity=7f; light.shadows=LightShadows.Soft;
                light.color=i==0?new Color(0.72f,0.85f,1f):new Color(1f,0.78f,0.49f);
                t.gameObject.AddComponent<TacticalLight>();
            }
            for(int i=0;i<layout.Level/2;i++)
            {
                Transform zone=Child(root.transform,"LitCrossing_"+i,layout.At(-0.25f+i*0.12f,0.10f)+Vector3.up*1.5f);
                var volume=zone.gameObject.AddComponent<BoxCollider>(); volume.size=new Vector3(7f,4f,layout.Depth*0.52f); volume.isTrigger=true;
                var lightZone=zone.gameObject.AddComponent<LightZone>();
                var data=new SerializedObject(lightZone); data.FindProperty("level").floatValue=layout.Level>=8?0.7f:0.48f; data.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ConfigureResults(Scene scene)
        {
            MissionHud hud=Day2Builder.ComponentsInScene<MissionHud>(scene)[0];
            SceneSet set=(SceneSet)new SerializedObject(hud).FindProperty("missionScenes").objectReferenceValue;
            if(set==null) throw new InvalidOperationException("Results require a persistent mission SceneSet.");
            Set(Day2Builder.ComponentsInScene<MissionManager>(scene)[0],"campaignMission",set);
            Button retry=null,back=null,next=null;
            foreach(Button button in Day2Builder.ComponentsInScene<Button>(scene))
            { if(button.name=="RetryMission") retry=button; if(button.name=="ReturnToMenu") back=button; if(button.name=="NextMission") next=button; }
            if(retry==null || back==null) throw new InvalidOperationException("Missing results buttons.");
            if(next==null) next=Day11Builder.AddButton(retry.transform.parent,"NextMission","SIGUIENTE NIVEL",new Vector2(0.10f,0.015f),new Vector2(0.90f,0.09f));
            Set(hud,"nextMission",next); next.gameObject.SetActive(false);
            ((RectTransform)retry.transform).anchorMin=new Vector2(0.10f,0.105f); ((RectTransform)retry.transform).anchorMax=new Vector2(0.47f,0.195f);
            ((RectTransform)back.transform).anchorMin=new Vector2(0.53f,0.105f); ((RectTransform)back.transform).anchorMax=new Vector2(0.90f,0.195f);
        }

        private static void ConfigureMenu(Scene menu)
        {
            Transform canvas=Day2Builder.ComponentsInScene<Canvas>(menu)[0].transform;
            ApplyCampaignBackdrop(canvas);
            Transform old=canvas.Find("CampaignSelector"); if(old!=null) Object.DestroyImmediate(old.gameObject);
            // Replace the old short control reminder; full controls remain available in their modal.
            foreach(TMP_Text text in Day2Builder.ComponentsInScene<TMP_Text>(menu))
                if(text.text.StartsWith("WASD / flechas",StringComparison.Ordinal)) text.gameObject.SetActive(false);
            TMP_FontAsset displayFont=LoadMenuFont("Assets/ThirdParty/Fonts/Rajdhani-SemiBold.ttf",
                "Assets/_Project/Art/MainMenu/Fonts/Rajdhani SDF.asset");
            TMP_FontAsset dataFont=LoadMenuFont("Assets/ThirdParty/Fonts/IBM-Plex-Mono-Medium.ttf",
                "Assets/_Project/Art/MainMenu/Fonts/IBM Plex Mono SDF.asset");
            ConfigureBrandPanel(menu,canvas,displayFont,dataFont);
            ConfigureUtilityRail(menu,canvas,displayFont,dataFont);
            ConfigurePlaytestFooter(menu,canvas,displayFont,dataFont);

            RectTransform panel=Day11Builder.Rect("CampaignSelector",canvas,new Vector2(0.32f,0.19f),new Vector2(0.73f,0.95f));
            panel.SetSiblingIndex(2);
            Day11Builder.ImageOn(panel,new Color32(7,18,28,235),false);
            AddAccent(panel,new Color32(61,199,188,255),new Vector2(0f,0.988f),new Vector2(1f,1f));

            Image artwork=CreateImage(panel,"MissionArtwork",new Vector2(0.045f,0.625f),new Vector2(0.955f,0.955f),
                LoadMenuSprite("Mission_01.png"),Color.white,true);
            AddAccent(panel,new Color32(224,162,78,220),new Vector2(0.045f,0.607f),new Vector2(0.955f,0.612f));
            TMP_Text title=Day8Builder.Text("CampaignTitle",panel,displayFont,new Vector2(0.055f,0.525f),new Vector2(0.73f,0.598f),"",29f);
            title.enableAutoSizing=true; title.fontSizeMin=20f; title.fontSizeMax=30f;
            title.fontStyle=FontStyles.Bold; title.characterSpacing=1.4f; title.color=new Color32(224,238,233,255);
            TMP_Text imageTag=Day8Builder.Text("MissionImageTag",panel,dataFont,new Vector2(0.065f,0.895f),new Vector2(0.61f,0.945f),"ARCHIVO DE OPERACIÓN",14f);
            imageTag.fontStyle=FontStyles.Bold; imageTag.characterSpacing=1.6f; imageTag.color=new Color32(119,226,210,255);
            Button previous=Day11Builder.AddButton(panel,"PreviousLevel","◀",new Vector2(0.765f,0.525f),new Vector2(0.855f,0.598f));
            Button next=Day11Builder.AddButton(panel,"NextLevel","▶",new Vector2(0.865f,0.525f),new Vector2(0.955f,0.598f));
            StyleMenuButton(previous,displayFont,new Color32(17,46,57,245),new Color32(201,224,222,255),21f,FontStyles.Bold,0.5f);
            StyleMenuButton(next,displayFont,new Color32(17,46,57,245),new Color32(201,224,222,255),21f,FontStyles.Bold,0.5f);
            ScrollRect detailScroll=CreateMissionDetailScroll(panel,Day13Builder.Font,dataFont);

            var campaign=panel.gameObject.AddComponent<CampaignMenu>();
            Set(campaign,"previous",previous); Set(campaign,"next",next);
            Set(campaign,"title",title); Set(campaign,"briefing",detailScroll.content.GetComponentInChildren<TMP_Text>());
            Set(campaign,"missionArtwork",artwork);
            var campaignFields=new SerializedObject(campaign);
            SerializedProperty missionArtworks=campaignFields.FindProperty("missionArtworks");
            Sprite[] art=LoadAllMissionSprites();
            missionArtworks.arraySize=art.Length;
            for(int i=0;i<art.Length;i++) missionArtworks.GetArrayElementAtIndex(i).objectReferenceValue=art[i];
            campaignFields.ApplyModifiedPropertiesWithoutUndo();
            Set(campaign,"detailScroll",detailScroll); Set(campaign,"detailContent",(RectTransform)detailScroll.content);

            AddOperatorRoster(canvas,dataFont,displayFont);
            foreach(TMP_Text text in Day2Builder.ComponentsInScene<TMP_Text>(menu))
                if(text.text=="OPERACIÓN MUELLE FRÍO") text.text="CAMPAÑA · 10 OPERACIONES";
            foreach(SceneNavigationPanel navigation in Day2Builder.ComponentsInScene<SceneNavigationPanel>(menu))
            {
                if(navigation.name!="StartMission01") continue;
                var fields=new SerializedObject(navigation); fields.FindProperty("startsCampaign").boolValue=true;
                // The selector already explains locks. The legacy status occupies the playtest
                // input row, so this button must not write a second overlapping lock message.
                fields.FindProperty("status").objectReferenceValue=null;
                fields.ApplyModifiedPropertiesWithoutUndo();
                navigation.GetComponentInChildren<TMP_Text>(true).text="INICIAR NIVEL";
            }
            Button start=FindButton(menu,"StartMission01");
            Button sandbox=FindButton(menu,"ENTRAR AL SANDBOX");
            Button exit=FindButton(menu,"SALIR");
            SceneNavigationPanel tutorialNavigation=sandbox.GetComponentInParent<SceneNavigationPanel>();
            if(tutorialNavigation==null) throw new InvalidOperationException("The tutorial menu button has no scene navigation component.");
            Set(tutorialNavigation,"startsTutorial",true);
            Set(tutorialNavigation,"startsPractice",false);
            Set(tutorialNavigation,"startsCampaign",false);
            Set(tutorialNavigation,"status",null);
            sandbox.GetComponentInChildren<TMP_Text>(true).text="TUTORIAL COMPLETO";
            StyleMenuButton(start,displayFont,new Color32(33,104,99,250),new Color32(232,245,238,255),23f,FontStyles.Bold,1.8f);
            StyleMenuButton(sandbox,Day13Builder.Font,new Color32(17,48,61,245),new Color32(193,222,222,255),18f,FontStyles.Bold,0.7f);
            StyleMenuButton(exit,dataFont,new Color32(12,31,42,240),new Color32(168,194,195,255),14f,FontStyles.Normal,0.5f);
            AddButtonIcon(start,LoadMenuSprite("Icon_Difficulty.png"));
            AddButtonIcon(sandbox,LoadMenuSprite("Icon_Controls.png"));
            ModalScopeAuthoring.Configure(menu);
        }

        private static void ConfigureBrandPanel(Scene menu,Transform canvas,TMP_FontAsset displayFont,TMP_FontAsset dataFont)
        {
            RectTransform panel=canvas.Find("Panel") as RectTransform;
            if(panel==null) throw new InvalidOperationException("Main menu brand panel is missing.");
            Place(panel,new Vector2(0.035f,0.245f),new Vector2(0.295f,0.95f));
            Image panelImage=panel.GetComponent<Image>();
            if(panelImage!=null) panelImage.color=new Color32(5,16,27,232);
            AddAccent(panel,new Color32(59,199,188,255),new Vector2(0f,0.985f),new Vector2(1f,1f));

            TMP_Text logo=null,subtitle=null;
            foreach(TMP_Text text in Day2Builder.ComponentsInScene<TMP_Text>(menu))
            {
                if(text.text=="BLACKOUT\nPROTOCOL") logo=text;
                else if(text.text=="CAMPAÑA · 10 OPERACIONES") subtitle=text;
            }
            if(logo==null || subtitle==null) throw new InvalidOperationException("Main menu title or campaign label is missing.");
            Place((RectTransform)logo.transform,new Vector2(0.075f,0.755f),new Vector2(0.275f,0.925f));
            logo.font=displayFont; logo.fontSize=47f; logo.enableAutoSizing=true;
            logo.fontSizeMin=31f; logo.fontSizeMax=48f; logo.fontStyle=FontStyles.Bold;
            logo.characterSpacing=1.1f; logo.lineSpacing=1f; logo.color=new Color32(222,239,233,255);
            logo.alignment=TextAlignmentOptions.TopLeft;
            Place((RectTransform)subtitle.transform,new Vector2(0.075f,0.695f),new Vector2(0.28f,0.745f));
            subtitle.font=dataFont; subtitle.fontSize=12f; subtitle.enableAutoSizing=true;
            subtitle.fontSizeMin=10f; subtitle.fontSizeMax=13f; subtitle.fontStyle=FontStyles.Bold;
            subtitle.characterSpacing=1.4f; subtitle.color=new Color32(97,213,199,255);
            subtitle.alignment=TextAlignmentOptions.MidlineLeft;

            Place((RectTransform)FindButton(menu,"StartMission01").transform,new Vector2(0.075f,0.545f),new Vector2(0.265f,0.635f));
            Place((RectTransform)FindButton(menu,"ENTRAR AL SANDBOX").transform,new Vector2(0.075f,0.425f),new Vector2(0.265f,0.515f));
            Place((RectTransform)FindButton(menu,"SALIR").transform,new Vector2(0.075f,0.315f),new Vector2(0.265f,0.395f));
        }

        private static void ConfigureUtilityRail(Scene menu,Transform canvas,TMP_FontAsset displayFont,TMP_FontAsset dataFont)
        {
            var rail=Day11Builder.Rect("UtilityRail",canvas,new Vector2(0.755f,0.125f),new Vector2(0.972f,0.955f));
            rail.SetAsLastSibling();
            Day11Builder.ImageOn(rail,new Color32(6,18,28,218),false);
            AddAccent(rail,new Color32(224,162,78,230),new Vector2(0f,0.996f),new Vector2(1f,1f));
            TMP_Text heading=Day8Builder.Text("SquadHeading",rail,dataFont,new Vector2(0.06f,0.935f),new Vector2(0.94f,0.99f),"EQUIPO DE INSERCIÓN",12f);
            heading.fontStyle=FontStyles.Bold; heading.characterSpacing=1f; heading.color=new Color32(125,177,181,255);

            StyleUtility(menu,"MenuOptions",displayFont,new Vector2(0.765f,0.445f),new Vector2(0.962f,0.535f),"Icon_Options.png",new Color32(18,52,61,248));
            StyleUtility(menu,"MenuControls",displayFont,new Vector2(0.765f,0.340f),new Vector2(0.962f,0.430f),"Icon_Controls.png",new Color32(15,42,54,248));
            StyleUtility(menu,"MenuCredits",displayFont,new Vector2(0.765f,0.235f),new Vector2(0.962f,0.325f),"Icon_Credits.png",new Color32(42,36,30,248));
            Button difficulty=FindButton(menu,"SelectDifficulty");
            Place((RectTransform)difficulty.transform,new Vector2(0.765f,0.130f),new Vector2(0.962f,0.220f));
            StyleMenuButton(difficulty,dataFont,new Color32(25,50,43,248),new Color32(181,220,187,255),12f,FontStyles.Bold,0.5f);
            AddButtonIcon(difficulty,LoadMenuSprite("Icon_Difficulty.png"));
            Transform menuRoot=canvas.Find("Menu_D15"); if(menuRoot!=null) menuRoot.SetAsLastSibling();
        }

        private static void AddOperatorRoster(Transform canvas,TMP_FontAsset dataFont,TMP_FontAsset displayFont)
        {
            Transform existing=canvas.Find("OperatorRoster"); if(existing!=null) Object.DestroyImmediate(existing.gameObject);
            RectTransform roster=Day11Builder.Rect("OperatorRoster",canvas,new Vector2(0.765f,0.565f),new Vector2(0.962f,0.955f));
            roster.SetAsLastSibling(); Day11Builder.ImageOn(roster,new Color32(6,18,28,225),false);
            AddAccent(roster,new Color32(60,191,178,190),new Vector2(0f,0f),new Vector2(0.015f,1f));
            var roles=new[]{("ALPHA","BREACHER",new Color32(230,161,78,255)),
                ("BRAVO","INFILTRATOR",new Color32(75,188,208,255)),
                ("CHARLIE","TECH",new Color32(78,198,143,255))};
            var images=new[]{"Operator_Alpha.png","Operator_Bravo.png","Operator_Charlie.png"};
            for(int i=0;i<roles.Length;i++)
            {
                float top=0.79f-i*0.24f, bottom=top-0.21f;
                RectTransform card=Day11Builder.Rect("OperatorCard_"+roles[i].Item1,roster,new Vector2(0.035f,bottom),new Vector2(0.965f,top));
                Day11Builder.ImageOn(card,new Color32(12,31,42,232),false);
                Image portrait=CreateImage(card,"Portrait_"+roles[i].Item1,new Vector2(0.025f,0.06f),new Vector2(0.235f,0.94f),
                    LoadMenuSprite(images[i]),Color.white,true);
                portrait.preserveAspect=true;
                TMP_Text name=Day8Builder.Text("Role_"+roles[i].Item1,card,displayFont,new Vector2(0.27f,0.49f),new Vector2(0.96f,0.92f),roles[i].Item1,19f);
                name.fontStyle=FontStyles.Bold; name.characterSpacing=1f; name.color=roles[i].Item3;
                TMP_Text role=Day8Builder.Text("Class_"+roles[i].Item1,card,dataFont,new Vector2(0.27f,0.10f),new Vector2(0.96f,0.47f),roles[i].Item2,11f);
                role.fontStyle=FontStyles.Bold; role.characterSpacing=0.6f; role.color=new Color32(189,209,208,255);
            }
        }

        private static void ConfigurePlaytestFooter(Scene menu,Transform canvas,TMP_FontAsset displayFont,TMP_FontAsset dataFont)
        {
            Transform root=canvas.Find("Playtest_D17");
            if(root==null) throw new InvalidOperationException("Playtest menu controls are missing.");
            Transform old=canvas.Find("PlaytestFooterCard"); if(old!=null) Object.DestroyImmediate(old.gameObject);
            RectTransform footer=Day11Builder.Rect("PlaytestFooterCard",canvas,new Vector2(0.035f,0.025f),new Vector2(0.735f,0.195f));
            Day11Builder.ImageOn(footer,new Color32(5,16,26,238),false);
            AddAccent(footer,new Color32(64,192,184,210),new Vector2(0f,0.985f),new Vector2(1f,1f));
            footer.SetSiblingIndex(1);

            Place((RectTransform)root.Find("SessionTitle"),new Vector2(0.055f,0.135f),new Vector2(0.69f,0.175f));
            TMP_Text sessionTitle=root.Find("SessionTitle").GetComponent<TMP_Text>();
            sessionTitle.font=dataFont; sessionTitle.fontSize=11f; sessionTitle.fontStyle=FontStyles.Bold;
            sessionTitle.characterSpacing=1f; sessionTitle.color=new Color32(132,202,197,255);
            Place((RectTransform)root.Find("ParticipantCode"),new Vector2(0.055f,0.055f),new Vector2(0.32f,0.12f));
            Place((RectTransform)root.Find("StartPlaytest"),new Vector2(0.345f,0.055f),new Vector2(0.69f,0.12f));
            Place((RectTransform)root.Find("PlaytestStatus"),new Vector2(0.055f,0.012f),new Vector2(0.69f,0.048f));
            TMP_Text placeholder=root.Find("ParticipantCode/Viewport/Placeholder").GetComponent<TMP_Text>();
            placeholder.font=dataFont; placeholder.fontSize=12f; placeholder.color=new Color32(131,165,169,255);
            StyleMenuButton(FindButton(menu,"StartPlaytest"),displayFont,new Color32(29,88,86,245),new Color32(224,241,236,255),15f,FontStyles.Bold,1f);
            root.SetAsLastSibling();
        }

        private static ScrollRect CreateMissionDetailScroll(RectTransform parent,TMP_FontAsset bodyFont,TMP_FontAsset dataFont)
        {
            RectTransform root=Day11Builder.Rect("MissionDetailScroll",parent,new Vector2(0.05f,0.075f),new Vector2(0.95f,0.505f));
            Day11Builder.ImageOn(root,new Color32(9,24,35,230),false);
            TMP_Text hint=Day8Builder.Text("DetailScrollHint",root,dataFont,new Vector2(0.035f,0.94f),new Vector2(0.9f,0.995f),"DESPLAZA PARA LEER EL BRIEFING COMPLETO",10f);
            hint.fontStyle=FontStyles.Bold; hint.characterSpacing=0.5f; hint.color=new Color32(104,190,188,255);
            RectTransform viewport=Day11Builder.Rect("Viewport",root,new Vector2(0.025f,0.055f),new Vector2(0.955f,0.92f));
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content=Day11Builder.Rect("Content",viewport,new Vector2(0f,1f),new Vector2(1f,1f));
            content.pivot=new Vector2(0.5f,1f); content.sizeDelta=new Vector2(0f,0f);
            TMP_Text briefing=Day8Builder.Text("CampaignBriefing",content,bodyFont,new Vector2(0.015f,0f),new Vector2(0.965f,1f),"",16f);
            briefing.alignment=TextAlignmentOptions.TopLeft; briefing.enableAutoSizing=false;
            briefing.textWrappingMode=TextWrappingModes.Normal; briefing.overflowMode=TextOverflowModes.Overflow;
            briefing.lineSpacing=2f; briefing.color=new Color32(199,215,214,255);
            RectTransform track=Day11Builder.Rect("VerticalTrack",root,new Vector2(0.972f,0.055f),new Vector2(0.99f,0.92f));
            Day11Builder.ImageOn(track,new Color32(16,35,43,255),false);
            RectTransform handle=Day11Builder.Rect("Handle",track,new Vector2(0.05f,0.82f),new Vector2(0.95f,1f));
            Image handleImage=Day11Builder.ImageOn(handle,new Color32(62,175,171,220),false);
            Scrollbar scrollbar=track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect=handle; scrollbar.targetGraphic=handleImage; scrollbar.direction=Scrollbar.Direction.BottomToTop;
            var scroll=root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=viewport; scroll.content=content; scroll.vertical=true; scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped; scroll.inertia=false; scroll.scrollSensitivity=28f;
            scroll.verticalScrollbar=scrollbar; scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.verticalScrollbarSpacing=2f;
            return scroll;
        }

        private static void StyleUtility(Scene menu,string buttonName,TMP_FontAsset font,Vector2 min,Vector2 max,string icon,Color32 fill)
        {
            Button button=FindButton(menu,buttonName); Place((RectTransform)button.transform,min,max);
            StyleMenuButton(button,font,fill,new Color32(206,227,224,255),15f,FontStyles.Bold,1.2f);
            AddButtonIcon(button,LoadMenuSprite(icon));
        }

        private static void StyleMenuButton(Button button,TMP_FontAsset font,Color32 normal,Color32 textColor,float size,FontStyles style,float spacing)
        {
            if(button==null) throw new InvalidOperationException("A required menu button was not found.");
            Image background=button.GetComponent<Image>();
            if(background!=null) { background.color=normal; background.raycastTarget=true; }
            button.targetGraphic=background; button.transition=Selectable.Transition.ColorTint;
            var colors=button.colors;
            colors.normalColor=Color.white; colors.highlightedColor=new Color32(112,205,194,255);
            colors.pressedColor=new Color32(47,126,124,255); colors.selectedColor=new Color32(80,166,162,255);
            colors.disabledColor=new Color32(49,64,68,175); colors.colorMultiplier=1f; colors.fadeDuration=0.10f;
            button.colors=colors;
            TMP_Text caption=button.GetComponentInChildren<TMP_Text>(true);
            if(caption==null) return;
            caption.font=font; caption.fontSize=size; caption.enableAutoSizing=true;
            caption.fontSizeMin=Mathf.Max(10f,size-4f); caption.fontSizeMax=size;
            caption.fontStyle=style; caption.characterSpacing=spacing; caption.color=textColor;
            caption.alignment=TextAlignmentOptions.Center;
        }

        private static void AddButtonIcon(Button button,Sprite sprite)
        {
            Transform old=button.transform.Find("MenuIcon"); if(old!=null) Object.DestroyImmediate(old.gameObject);
            var iconObject=new GameObject("MenuIcon",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            iconObject.transform.SetParent(button.transform,false);
            RectTransform iconRect=(RectTransform)iconObject.transform;
            Place(iconRect,new Vector2(0.055f,0.16f),new Vector2(0.225f,0.84f));
            Image image=iconObject.GetComponent<Image>(); image.sprite=sprite; image.preserveAspect=true; image.raycastTarget=false;
            TMP_Text caption=button.GetComponentInChildren<TMP_Text>(true);
            if(caption!=null) Place((RectTransform)caption.transform,new Vector2(0.25f,0.03f),new Vector2(0.96f,0.97f));
        }

        private static Image CreateImage(Transform parent,string name,Vector2 min,Vector2 max,Sprite sprite,Color tint,bool preserveAspect)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            go.transform.SetParent(parent,false); Place((RectTransform)go.transform,min,max);
            Image image=go.GetComponent<Image>(); image.sprite=sprite; image.color=tint;
            image.preserveAspect=preserveAspect; image.raycastTarget=false; return image;
        }

        private static void AddAccent(Transform parent,Color color,Vector2 min,Vector2 max)
        {
            Transform old=parent.Find("AccentLine"); if(old!=null) Object.DestroyImmediate(old.gameObject);
            RectTransform accent=Day11Builder.Rect("AccentLine",parent,min,max);
            Image image=Day11Builder.ImageOn(accent,color,false); image.raycastTarget=false;
        }

        private static void Place(RectTransform rect,Vector2 min,Vector2 max)
        {
            rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=Vector2.zero; rect.offsetMax=Vector2.zero;
        }

        private static Button FindButton(Scene scene,string name)
        {
            foreach(Button button in Day2Builder.ComponentsInScene<Button>(scene)) if(button.name==name) return button;
            throw new InvalidOperationException("Missing main menu button "+name);
        }

        private static TMP_FontAsset LoadMenuFont(string sourcePath,string assetPath)
        {
            TMP_FontAsset asset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if(asset!=null) return asset;
            Font source=AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if(source==null) { AssetDatabase.ImportAsset(sourcePath,ImportAssetOptions.ForceSynchronousImport); source=AssetDatabase.LoadAssetAtPath<Font>(sourcePath); }
            if(source==null) throw new InvalidOperationException("Could not import menu font "+sourcePath);
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            asset=TMP_FontAsset.CreateFontAsset(source,90,9,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
            if(asset==null) throw new InvalidOperationException("Could not build TextMesh Pro font "+source.name);
            asset.name=Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(asset,assetPath);
            if(asset.material!=null) AssetDatabase.AddObjectToAsset(asset.material,assetPath);
            foreach(Texture2D texture in asset.atlasTextures) if(texture!=null) AssetDatabase.AddObjectToAsset(texture,assetPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        }

        private static Sprite LoadMenuSprite(string fileName)
        {
            string path="Assets/_Project/Art/MainMenu/"+fileName;
            AssetImporter raw=AssetImporter.GetAtPath(path);
            if(raw==null) { AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport); raw=AssetImporter.GetAtPath(path); }
            if(raw is TextureImporter importer && (importer.textureType!=TextureImporterType.Sprite
                || importer.spriteImportMode!=SpriteImportMode.Single || importer.alphaIsTransparency!=(fileName.StartsWith("Operator_",StringComparison.Ordinal)||fileName.StartsWith("Icon_",StringComparison.Ordinal))))
            {
                importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=fileName.StartsWith("Operator_",StringComparison.Ordinal)||fileName.StartsWith("Icon_",StringComparison.Ordinal);
                importer.mipmapEnabled=false; importer.SaveAndReimport();
            }
            Sprite sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(sprite==null) throw new InvalidOperationException("Missing main menu art sprite "+path);
            return sprite;
        }

        private static Sprite[] LoadAllMissionSprites()
        {
            var sprites=new Sprite[10];
            for(int i=0;i<sprites.Length;i++) sprites[i]=LoadMenuSprite("Mission_"+(i+1).ToString("00",CultureInfo.InvariantCulture)+".png");
            return sprites;
        }

        private static void ApplyCampaignBackdrop(Transform canvas)
        {
            Sprite background=LoadMenuSprite("MenuBackdrop.png");
            Transform existing = canvas.Find("CampaignArtwork");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var art = new GameObject("CampaignArtwork", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            art.transform.SetParent(canvas, false);
            art.transform.SetAsFirstSibling();
            RectTransform rect = (RectTransform)art.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            Image image = art.GetComponent<Image>();
            image.sprite = background;
            image.type = Image.Type.Simple; image.preserveAspect = false; image.raycastTarget = false;
            image.color = new Color32(104,126,136,255);
        }

        private static void SnapLayout(CampaignLayout layout)
        {
            var filter=new NavMeshQueryFilter { agentTypeID=Day12Builder.AgentId("Operator"),areaMask=NavMesh.AllAreas };
            Physics.SyncTransforms();
            layout.Spawn=Snap(layout.Spawn,filter,2f); layout.Extraction=Snap(layout.Extraction,filter,2f,layout.Spawn);
            layout.Manifest=Snap(layout.Manifest,filter,5f,layout.Spawn); layout.Beacon=Snap(layout.Beacon,filter,5f,layout.Spawn);
            layout.Terminal=Snap(layout.Terminal,filter,6f,layout.Spawn); layout.Alarm=Snap(layout.Alarm,filter,6f,layout.Spawn); layout.Card=Snap(layout.Card,filter,3f,layout.Spawn);
        }
        private static Vector3 Snap(Vector3 point,NavMeshQueryFilter filter,float radius,Vector3? origin=null)
        {
            // SamplePosition can choose an isolated polygon inside a solid prop. Require physical
            // clearance, ground height and connectivity instead of trusting proximity alone.
            var path=new NavMeshPath();
            bool Valid(Vector3 candidate,out Vector3 result)
            {
                result=default;
                if(!NavMesh.SamplePosition(candidate,out NavMeshHit hit,0.35f,filter)
                    || Mathf.Abs(hit.position.y-point.y)>0.3f
                    || Physics.CheckCapsule(hit.position+Vector3.up*0.48f,hit.position+Vector3.up*1.5f,
                        0.35f,1<<8,QueryTriggerInteraction.Ignore)) return false;
                if(origin.HasValue && (!NavMesh.CalculatePath(origin.Value,hit.position,filter,path) || path.status!=NavMeshPathStatus.PathComplete)) return false;
                result=hit.position; return true;
            }
            if(Valid(point,out Vector3 snapped)) return snapped;
            for(float distance=0.5f;distance<=radius;distance+=0.5f)
                for(int sample=0;sample<24;sample++)
                {
                    float angle=sample*Mathf.PI*2f/24f;
                    if(Valid(point+new Vector3(Mathf.Cos(angle)*distance,0f,Mathf.Sin(angle)*distance),out snapped)) return snapped;
                }
            throw new InvalidOperationException("No clear connected ground navigation near "+point);
        }
        private static void ReplaceSceneSet(Scene scene,SceneSet source,SceneSet destination)
        {
            if(source==null || destination==null || !EditorUtility.IsPersistent(destination))
                throw new InvalidOperationException("Mission assets must remain loaded and persistent during authoring.");
            foreach(MonoBehaviour behaviour in Day2Builder.ComponentsInScene<MonoBehaviour>(scene))
            {
                if(behaviour==null) throw new InvalidOperationException("Missing script in "+scene.path);
                var fields=new SerializedObject(behaviour); SerializedProperty p=fields.GetIterator();
                while(p.NextVisible(true)) if(p.propertyType==SerializedPropertyType.ObjectReference && p.objectReferenceValue==source) p.objectReferenceValue=destination;
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        private static void CopyScene(string source,string destination)
        {
            // Regeneration preserves a scene's GUID and external references.
            if(File.Exists(destination)) File.Copy(source,destination,true);
            else if(!AssetDatabase.CopyAsset(source,destination)) throw new IOException("Could not copy "+source);
            string sceneText=File.ReadAllText(destination);
            sceneText=Regex.Replace(sceneText,@"(?m)^  m_OcclusionCullingData:.*$","  m_OcclusionCullingData: {fileID: 0}");
            File.WriteAllText(destination,sceneText);
            AssetDatabase.ImportAsset(destination,ImportAssetOptions.ForceSynchronousImport);
        }
        private static void SetStrings(SerializedProperty property,string[] values)
        { property.arraySize=values.Length; for(int i=0;i<values.Length;i++) property.GetArrayElementAtIndex(i).stringValue=values[i]; }
        private static void Save(Scene scene,string path=null)
        { if(!EditorSceneManager.SaveScene(scene,path??scene.path)) throw new IOException("Could not save "+scene.name); }
        private static void RequireStoppedAndSaved()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save scene changes first.");
        }

        [MenuItem("Tools/Blackout Protocol/Campaign/Validate All Levels")]
        public static void Validate() => CampaignValidation.Run();

        [MenuItem("Tools/Blackout Protocol/Campaign/Refresh Main Menu Artwork")]
        public static void RefreshMenuOnly()
        {
            RequireStoppedAndSaved();
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Scene menu = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
                ConfigureMenu(menu);
                Save(menu);
                AssetDatabase.SaveAssets();
            }
            finally { if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        [MenuItem("Tools/Blackout Protocol/Campaign/Refresh Mission Briefings")]
        public static void RefreshMissionBriefings()
        {
            RequireStoppedAndSaved();
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                CampaignCatalog catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(Root + "Resources/CampaignCatalog.asset");
                if (catalog == null) throw new InvalidOperationException("CampaignCatalog.asset is missing.");
                authoringCatalog = catalog;
                var fields = new SerializedObject(catalog);
                SetStrings(fields.FindProperty("titles"), Titles); SetStrings(fields.FindProperty("briefings"), Briefings);
                SetStrings(fields.FindProperty("plans"), Plans); SetStrings(fields.FindProperty("primaryObjectives"), PrimaryObjectives);
                SetStrings(fields.FindProperty("alphaOrders"), AlphaOrders); SetStrings(fields.FindProperty("bravoOrders"), BravoOrders);
                SetStrings(fields.FindProperty("charlieOrders"), CharlieOrders);
                fields.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();

                Scene menu = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
                ConfigureMenu(menu); Save(menu); AssetDatabase.SaveAssets();
                if (!catalog.TryValidate(out string validationError))
                    throw new InvalidOperationException("Campaign briefings failed catalog validation: " + validationError);
            }
            finally
            {
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
                authoringCatalog = null;
            }
        }

        [MenuItem("Tools/Blackout Protocol/Campaign/Enforce Operator Assignments")]
        public static void RefreshCampaignAssignments()
        {
            RequireStoppedAndSaved();
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                for (int level = 1; level <= 10; level++)
                {
                    Scene gameplay = EditorSceneManager.OpenScene(ScenePath(level, 3), OpenSceneMode.Single);
                    Door[] doors = Day2Builder.ComponentsInScene<Door>(gameplay);
                    string requiredDoorName = level == 1 ? "E2_ServiceEast" : "SecurityDoor_0";
                    Door requiredDoor = null;
                    for (int i = 0; i < doors.Length; i++)
                    {
                        bool isRequired = doors[i].name == requiredDoorName;
                        if (isRequired) requiredDoor = doors[i];
                        var doorData = new SerializedObject(doors[i]);
                        doorData.FindProperty("campaignAssignmentDoor").boolValue = isRequired;
                        doorData.ApplyModifiedPropertiesWithoutUndo();
                        if (isRequired)
                        {
                            TMP_Text label = doors[i].GetComponentInChildren<TMP_Text>(true);
                            if (label != null) label.text = "ALPHA · BRECHA";
                        }
                    }
                    MissionGameplayBindings[] bindings = Day2Builder.ComponentsInScene<MissionGameplayBindings>(gameplay);
                    SecurityTerminal[] terminals = Day2Builder.ComponentsInScene<SecurityTerminal>(gameplay);
                    int cameraTaskTerminals = 0;
                    foreach (SecurityTerminal terminal in terminals)
                    {
                        bool isCameraTask = terminal.name.Contains("CameraTerminal");
                        if (isCameraTask) cameraTaskTerminals++;
                        var terminalData = new SerializedObject(terminal);
                        terminalData.FindProperty("campaignTechTerminal").boolValue = isCameraTask;
                        terminalData.ApplyModifiedPropertiesWithoutUndo();
                    }
                    if (requiredDoor == null || bindings.Length != 1 || doors.Length == 0
                        || terminals.Length != 2 || cameraTaskTerminals != 1)
                        throw new InvalidOperationException("Campaign assignment targets are incomplete at level " + level + ".");
                    Day2RigFactory.SetObjects(bindings[0], "doors", doors);
                    Day2RigFactory.SetObjects(bindings[0], "terminals", terminals);
                    Save(gameplay);

                    Scene systems = EditorSceneManager.OpenScene(ScenePath(level, 0), OpenSceneMode.Single);
                    MissionHud missionHud = Day2Builder.ComponentsInScene<MissionHud>(systems)[0];
                    Day13MissionUi.ConfigureAssignmentStatus(missionHud);
                    MissionManager mission = Day2Builder.ComponentsInScene<MissionManager>(systems)[0];
                    Set(mission, "campaignMission", Load<SceneSet>("Settings/Mission" + level.ToString("00") + ".asset"));
                    Save(systems);
                }
                AssetDatabase.SaveAssets();
            }
            finally { if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        [MenuItem("Tools/Blackout Protocol/Campaign/Refresh Menu And Initial Cameras")]
        public static void RefreshPresentation()
        {
            RequireStoppedAndSaved();
            SceneSetup[] setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                for(int level=2;level<=10;level++)
                {
                    Scene scene=EditorSceneManager.OpenScene(ScenePath(level,0),OpenSceneMode.Single);
                    Operator[] operators=Day2Builder.ComponentsInScene<Operator>(scene);
                    Vector3 center=Vector3.zero; foreach(Operator op in operators) center+=op.transform.position;
                    var controller=Day2Builder.ComponentsInScene<TacticalCameraController>(scene)[0];
                    var profile=(TacticalCameraProfile)new SerializedObject(controller).FindProperty("profile").objectReferenceValue;
                    profile.InitialPivot=center/operators.Length+new Vector3(18f,0f,12f);
                    if(!profile.IsValid) throw new InvalidOperationException("Invalid campaign camera profile.");
                    EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
                }
                Scene menu=EditorSceneManager.OpenScene(MenuPath,OpenSceneMode.Single);
                ConfigureMenu(menu); Save(menu); AssetDatabase.SaveAssets();
            }
            finally { if(setup.Length>0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }
    }
}
