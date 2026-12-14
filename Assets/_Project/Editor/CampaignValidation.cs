using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Presentation;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Squad.CameraSystem;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace BlackoutProtocol.Editor
{
    internal static class CampaignValidation
    {
        private static CampaignCatalog validationCatalog;
        internal static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode.");
            var catalog=AssetDatabase.LoadAssetAtPath<CampaignCatalog>(Day13Builder.Root+"Resources/CampaignCatalog.asset");
            if(catalog==null || !catalog.IsValid || catalog.Count!=10) throw new InvalidOperationException("Expected ten distinct valid campaign missions.");
            validationCatalog=catalog;
            var enabled=new HashSet<string>();
            foreach(var entry in EditorBuildSettings.scenes) if(entry.enabled) enabled.Add(entry.path);
            if(enabled.Count!=53) throw new InvalidOperationException("Expected 53 enabled scenes.");
            SceneSetup[] setup=EditorSceneManager.GetSceneManagerSetup();
            var report=new StringBuilder("level,title,guards,heavyGuards,cameras,operatorNavMesh,guardNavMesh,primaryRouteMetres,shadowLights\n");
            try
            {
                for(int i=0;i<catalog.Count;i++)
                {
                    SceneSet set=catalog.Mission(i);
                    if(set.Count!=5 || set.LoadMode!=LoadSceneMode.Additive) throw new InvalidOperationException("Each mission requires five additive layers.");
                    foreach(int layer in new[]{0,1,2,3,4}) if(!enabled.Contains(set[layer])) throw new InvalidOperationException("Scene missing from build: "+set[layer]);
                    Scene systems=EditorSceneManager.OpenScene(set[0],OpenSceneMode.Single);
                    Scene geometry=EditorSceneManager.OpenScene(set[1],OpenSceneMode.Additive);
                    Scene lighting=EditorSceneManager.OpenScene(set[2],OpenSceneMode.Additive);
                    Scene gameplay=EditorSceneManager.OpenScene(set[3],OpenSceneMode.Additive);
                    Scene audio=EditorSceneManager.OpenScene(set[4],OpenSceneMode.Additive);
                    if(set==null) throw new InvalidOperationException("Campaign mission asset unloaded during validation.");
                    for(int s=0;s<SceneManager.sceneCount;s++)
                        foreach(GameObject root in SceneManager.GetSceneAt(s).GetRootGameObjects())
                            foreach(Component component in root.GetComponentsInChildren<Component>(true))
                                if(component==null) throw new InvalidOperationException("Missing script in level "+(i+1));
                    var bootstrap=ExactlyOne<MissionBootstrap>(systems);
                    var boot=new SerializedObject(bootstrap);
                    if(boot.FindProperty("sceneSet").objectReferenceValue==null || boot.FindProperty("sceneSet").objectReferenceValue!=set || boot.FindProperty("gameplayPath").stringValue!=set[3]
                        || ((GameObject)boot.FindProperty("systems").objectReferenceValue).activeSelf)
                        throw new InvalidOperationException("Invalid additive activation binding in level "+(i+1));
                    var missionHud=ExactlyOne<MissionHud>(systems);
                    var missionBriefing=ExactlyOne<MissionBriefingOverlay>(systems);
                    var briefingFields=new SerializedObject(missionBriefing);
                    GameObject systemsRoot=(GameObject)new SerializedObject(bootstrap).FindProperty("systems").objectReferenceValue;
                    if(briefingFields.FindProperty("missionScenes").objectReferenceValue!=set
                        || systemsRoot==null || !missionBriefing.transform.IsChildOf(systemsRoot.transform)
                        || systemsRoot.activeSelf || !missionBriefing.gameObject.activeSelf
                        || briefingFields.FindProperty("squad").objectReferenceValue!=ExactlyOne<SquadManager>(systems)
                        || briefingFields.FindProperty("squadInput").objectReferenceValue!=ExactlyOne<SquadInputController>(systems)
                        || briefingFields.FindProperty("tacticalCamera").objectReferenceValue!=ExactlyOne<TacticalCameraController>(systems)
                        || briefingFields.FindProperty("revealGroups").arraySize!=6
                        || briefingFields.FindProperty("revealRects").arraySize!=6
                        || briefingFields.FindProperty("beginMission").objectReferenceValue==null
                        || briefingFields.FindProperty("skipAnimation").objectReferenceValue==null)
                        throw new InvalidOperationException("Mission briefing animation or input bindings are incomplete at level "+(i+1));
                    foreach(string field in new[]{"canvasGroup","operationCode","operationTitle","intelligence","tacticalPlan",
                        "primaryObjectives","alphaOrders","bravoOrders","charlieOrders"})
                        if(briefingFields.FindProperty(field).objectReferenceValue==null)
                            throw new InvalidOperationException("Mission briefing is missing "+field+" at level "+(i+1));
                    SerializedProperty revealGroups=briefingFields.FindProperty("revealGroups");
                    SerializedProperty revealRects=briefingFields.FindProperty("revealRects");
                    for(int reveal=0;reveal<revealGroups.arraySize;reveal++)
                        if(revealGroups.GetArrayElementAtIndex(reveal).objectReferenceValue==null
                            || revealRects.GetArrayElementAtIndex(reveal).objectReferenceValue
                                !=((Component)revealGroups.GetArrayElementAtIndex(reveal).objectReferenceValue).transform)
                            throw new InvalidOperationException("Mission briefing reveal section is unbound at level "+(i+1));
                    var briefingScope=missionBriefing.GetComponent<ModalInputScope>();
                    if(briefingScope==null || new SerializedObject(briefingScope).FindProperty("initialSelection").objectReferenceValue
                        !=briefingFields.FindProperty("skipAnimation").objectReferenceValue)
                        throw new InvalidOperationException("Mission briefing modal navigation is incomplete at level "+(i+1));
                    if(new SerializedObject(ExactlyOne<MissionManager>(systems)).FindProperty("campaignMission").objectReferenceValue!=set)
                        throw new InvalidOperationException("Mission completion must persist progress independently of the HUD.");
                    if(new SerializedObject(missionHud).FindProperty("missionScenes").objectReferenceValue!=set
                        || new SerializedObject(ExactlyOne<MissionMediaEntry>(audio)).FindProperty("mission").objectReferenceValue!=set)
                        throw new InvalidOperationException("Results/audio reference a different mission.");
                    var binding=ExactlyOne<MissionGameplayBindings>(gameplay);
                    if(binding.gameObject.activeSelf || binding.transform.parent!=null) throw new InvalidOperationException("Population must be an inactive root.");
                    var guards=Day2Builder.ComponentsInScene<GuardController>(gameplay);
                    var cameras=Day2Builder.ComponentsInScene<SecurityCamera>(gameplay);
                    var doors=Day2Builder.ComponentsInScene<Door>(gameplay);
                    var terminals=Day2Builder.ComponentsInScene<SecurityTerminal>(gameplay);
                    int assignmentDoors=0, techTerminals=0;
                    foreach(Door door in doors)
                    {
                        if(!new SerializedObject(door).FindProperty("campaignAssignmentDoor").boolValue) continue;
                        assignmentDoors++;
                        if(door.name!=(i==0?"E2_ServiceEast":"SecurityDoor_0"))
                            throw new InvalidOperationException("Wrong Alpha breach target at level "+(i+1));
                    }
                    foreach(SecurityTerminal terminal in terminals)
                        if(new SerializedObject(terminal).FindProperty("campaignTechTerminal").boolValue) techTerminals++;
                    var bindingFields=new SerializedObject(binding);
                    if(assignmentDoors!=1 || techTerminals!=1 || terminals.Length!=2
                        || bindingFields.FindProperty("doors").arraySize!=doors.Length
                        || bindingFields.FindProperty("terminals").arraySize!=terminals.Length)
                        throw new InvalidOperationException("Campaign role-action targets are not fully bound at level "+(i+1));
                    TrainingObjectiveTarget[] campaignPrimaries = Day2Builder.ComponentsInScene<TrainingObjectiveTarget>(gameplay);
                    SerializedProperty boundPrimaries = bindingFields.FindProperty("primaries");
                    if (campaignPrimaries.Length != 2 || boundPrimaries.arraySize != campaignPrimaries.Length)
                        throw new InvalidOperationException("Mission gameplay bindings must reference both campaign objectives at level "+(i+1));
                    for (int primaryIndex = 0; primaryIndex < campaignPrimaries.Length; primaryIndex++)
                        if (boundPrimaries.GetArrayElementAtIndex(primaryIndex).objectReferenceValue != campaignPrimaries[primaryIndex])
                            throw new InvalidOperationException("Primary objective is missing from mission gameplay bindings at level "+(i+1));
                    var assignmentStatus=new SerializedObject(missionHud).FindProperty("assignmentStatus");
                    if(assignmentStatus==null || assignmentStatus.objectReferenceValue==null)
                        throw new InvalidOperationException("Missing operator-assignment HUD at level "+(i+1));
                    int expectedGuards=i==0?10:i+1<=3?10:i+1<=6?11:12;
                    int expectedCameras=i==0?4:i+1<=4?4:i+1<=7?5:6;
                    if(guards.Length!=expectedGuards || cameras.Length!=expectedCameras) throw new InvalidOperationException("Wrong population in level "+(i+1));
                    int heavyCount=0;
                    foreach(GuardController guard in guards) if(new SerializedObject(guard).FindProperty("heavyArmor").boolValue) heavyCount++;
                    int expectedHeavy=i+1<6?1:i+1<9?2:3;
                    if(heavyCount!=expectedHeavy) throw new InvalidOperationException("Incorrect heavy-guard progression.");
                    var ids=new HashSet<int>();
                    foreach(VisionSensor sensor in Day2Builder.ComponentsInScene<VisionSensor>(gameplay))
                        if(!ids.Add(new SerializedObject(sensor).FindProperty("sensorId").intValue)) throw new InvalidOperationException("Duplicate sensor ID.");
                    var surfaces=Day2Builder.ComponentsInScene<NavMeshSurface>(geometry);
                    if(surfaces.Length!=2 || surfaces[0].navMeshData==null || surfaces[1].navMeshData==null
                        || surfaces[0].agentTypeID==surfaces[1].agentTypeID) throw new InvalidOperationException("Missing dual-agent navigation.");
                    foreach(var surface in surfaces) surface.AddData();
                    var opFilter=new NavMeshQueryFilter{agentTypeID=Day12Builder.AgentId("Operator"),areaMask=NavMesh.AllAreas};
                    var guardFilter=new NavMeshQueryFilter{agentTypeID=Day12Builder.AgentId("Guard"),areaMask=NavMesh.AllAreas};
                    var path=new NavMeshPath();
                    Operator[] operators=Day2Builder.ComponentsInScene<Operator>(systems);
                    if(operators.Length!=3) throw new InvalidOperationException("Three operators required.");
                    Vector3 spawn=operators[0].transform.position;
                    foreach(Operator op in operators) CheckPath(spawn,op.transform.position,opFilter,path,"operator spawn");
                    TrainingObjectiveTarget[] primaries=campaignPrimaries;
                    var zone=ExactlyOne<ExtractionZone>(systems);
                    float metres=CheckPath(spawn,primaries[0].ApproachPosition,opFilter,path,"P1")
                        +CheckPath(primaries[0].ApproachPosition,primaries[1].ApproachPosition,opFilter,path,"P2")
                        +CheckPath(primaries[1].ApproachPosition,zone.transform.position,opFilter,path,"extraction");
                    foreach(InteractionTarget target in Day2Builder.ComponentsInScene<InteractionTarget>(gameplay))
                        if(target.HasApproachPoint && !target.FollowsTarget) CheckPath(spawn,target.ApproachPosition,opFilter,path,target.name);
                    foreach(CoverPoint cover in Day2Builder.ComponentsInScene<CoverPoint>(gameplay)) CheckPath(spawn,cover.Position,opFilter,path,cover.name);
                    foreach(GuardController guard in guards)
                    {
                        if(!NavMesh.SamplePosition(guard.transform.position,out _,0.4f,guardFilter)) throw new InvalidOperationException("Guard off NavMesh: "+guard.name);
                        if(guard.Route==null) continue;
                        Vector3 start=guard.transform.position;
                        for(int p=0;p<=guard.Route.Count;p++)
                        {
                            Vector3 destination=guard.Route.GetWaypoint(p%guard.Route.Count).Marker.position;
                            CheckPath(start,destination,guardFilter,path,guard.name); start=destination;
                        }
                    }
                    int shadows=0;
                    foreach(Light light in Day2Builder.ComponentsInScene<Light>(lighting))
                        if(light.lightmapBakeType!=LightmapBakeType.Baked && light.shadows!=LightShadows.None) shadows++;
                    if(shadows>3) throw new InvalidOperationException("Shadow light budget exceeded.");
                    var hud=new SerializedObject(ExactlyOne<ThreatEdgeHud>(systems));
                    if(hud.FindProperty("arrows").arraySize<guards.Length+cameras.Length) throw new InvalidOperationException("Insufficient preallocated observer arrows.");
                    report.Append(i+1).Append(',').Append(catalog.Title(i)).Append(',').Append(guards.Length).Append(',').Append(heavyCount).Append(',').Append(cameras.Length)
                        .Append(",PASS,PASS,").Append(metres.ToString("F1",CultureInfo.InvariantCulture)).Append(',').Append(shadows).Append('\n');
                    foreach(var surface in surfaces) surface.RemoveData();
                }
            }
            finally { if(setup.Length>0) EditorSceneManager.RestoreSceneManagerSetup(setup); validationCatalog=null; }
            Directory.CreateDirectory("Logs/Campaign"); File.WriteAllText("Logs/Campaign/Levels.csv",report.ToString());
            Debug.Log("PASS: ten campaign levels, 53 scenes, dual navigation, objectives, patrols, mandatory role actions, animated mission briefings, observer and shadow budgets.");
        }

        private static T ExactlyOne<T>(Scene scene) where T:Component
        {
            T[] values=Day2Builder.ComponentsInScene<T>(scene);
            if(values.Length!=1) throw new InvalidOperationException(scene.name+" needs one "+typeof(T).Name);
            return values[0];
        }
        private static float CheckPath(Vector3 from,Vector3 to,NavMeshQueryFilter filter,NavMeshPath path,string label)
        {
            if(!NavMesh.SamplePosition(to,out _,0.45f,filter) || !NavMesh.CalculatePath(from,to,filter,path) || path.status!=NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("Unreachable "+label+" from "+from+" to "+to);
            Vector3[] corners=path.corners; float distance=0f;
            for(int i=1;i<corners.Length;i++) distance+=Vector3.Distance(corners[i-1],corners[i]);
            return distance;
        }
    }
}
