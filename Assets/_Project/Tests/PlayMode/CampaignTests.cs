using System;
using System.Collections;
using BlackoutProtocol.AI;
using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class CampaignTests
    {
        private bool hadProgress;
        private int priorProgress;

        [SetUp]
        public void SaveProgress()
        {
            hadProgress=PlayerPrefs.HasKey(CampaignSession.ProgressKey);
            priorProgress=PlayerPrefs.GetInt(CampaignSession.ProgressKey,1);
            PlayerPrefs.SetInt(CampaignSession.ProgressKey,1); CampaignSession.Select(0);
            PlaytestContext.Clear();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator CampaignLoadsCompletesAndAdvancesThroughAllTenLevels()
        {
            yield return Menu();
            Assert.That(CampaignSession.Catalog.IsValid,Is.True);
            Click("NextLevel"); Assert.That(CampaignSession.CanEnterSelected,Is.False);
            Click("StartMission01"); yield return null;
            Assert.That(Object.FindAnyObjectByType<MissionManager>(),Is.Null,"Locked levels must not load.");
            Click("PreviousLevel"); Click("StartMission01");
            for(int level=1;level<=10;level++)
            {
                yield return Ready(level);
                Assert.That(Object.FindObjectsByType<GuardController>().Length,Is.EqualTo(level<=3?10:level<=6?11:12));
                foreach(GuardController guard in Object.FindObjectsByType<GuardController>())
                {
                    guard.enabled=false; guard.Agent.isStopped=true; guard.Agent.ResetPath();
                    foreach(VisionSensor sensor in guard.GetComponentsInChildren<VisionSensor>(true)) sensor.enabled=false;
                    foreach(HearingSensor sensor in guard.GetComponentsInChildren<HearingSensor>(true)) sensor.enabled=false;
                }
                foreach(SecurityCamera camera in Object.FindObjectsByType<SecurityCamera>()) camera.GetComponent<VisionSensor>().enabled=false;
                var squad=Object.FindAnyObjectByType<SquadManager>();
                var mission=Object.FindAnyObjectByType<MissionManager>();
                var objectives=Object.FindAnyObjectByType<SandboxObjectives>();
                var filter=new NavMeshQueryFilter { agentTypeID=squad[0].Agent.agentTypeID,areaMask=NavMesh.AllAreas };
                var path=new NavMeshPath();
                EventBus.Publish(new OperatorMissionActionEvent(0,OperatorMissionActionKind.CampaignAccessBreached));
                EventBus.Publish(new OperatorMissionActionEvent(1,OperatorMissionActionKind.SilentTakedown));
                EventBus.Publish(new OperatorMissionActionEvent(2,OperatorMissionActionKind.CameraNetworkDisabled));
                Time.timeScale=8f;
                if(level==1)
                {
                    // M01 intentionally starts outside a sealed compound and has a locked office.
                    // Open its real access interactions before expecting a complete interior route.
                    yield return InteractAt(squad[1],Object.FindAnyObjectByType<FenceCut>());
                    foreach(Door door in Object.FindObjectsByType<Door>())
                        if(door.name=="D_OfficeD3")
                        {
                            yield return InteractAt(squad[1],door,InteractionMode.Lockpick);
                            yield return InteractAt(squad[1],door,InteractionMode.Quiet);
                        }
                }
                TrainingObjectiveTarget[] targets=Object.FindObjectsByType<TrainingObjectiveTarget>();
                Assert.That(targets.Length,Is.EqualTo(2));
                // Navigation checks include the runtime carve of locked security doors.
                yield return null; yield return null;
                foreach(TrainingObjectiveTarget target in targets)
                {
                    Assert.That(NavMesh.CalculatePath(squad[0].transform.position,target.ApproachPosition,filter,path),Is.True);
                    Assert.That(path.status,Is.EqualTo(NavMeshPathStatus.PathComplete),"Level "+level+": "+target.name);
                    Operator actor=target.name.Contains("P1")?squad[1]:squad[2];
                    Assert.That(actor.Agent.Warp(target.ApproachPosition),Is.True);
                    Assert.That(actor.TryInteract(target),Is.True,"Assigned operator's real interaction command must be accepted.");
                    Time.timeScale=8f;
                    yield return Wait(()=>actor.WaypointCount==0,"Objective interaction",12f);
                }
                Assert.That(objectives.IsComplete,Is.True);
                Assert.That(mission.Extraction.IsUnlocked,Is.True);
                for(int i=0;i<squad.Count;i++) Assert.That(squad[i].Agent.Warp(mission.Extraction.transform.position+Vector3.right*(i-1)*1.2f),Is.True);
                yield return Wait(()=>mission.IsFinished,"Extraction",12f);
                Assert.That(mission.Result.Primaries,Is.EqualTo(2)); Assert.That(mission.Result.Extracted,Is.EqualTo(3));
                Assert.That(CampaignSession.Unlocked,Is.EqualTo(Mathf.Min(level+1,10)));
                Button next=FindButton("NextMission",true);
                Assert.That(next.gameObject.activeSelf,Is.EqualTo(level<10));
                if(level<10) next.onClick.Invoke(); else Click("ReturnToMenu");
            }
            yield return Wait(()=>SceneManager.GetActiveScene().name=="01_MainMenu" && !GameManager.Instance.Scenes.IsLoading,"Campaign ending");
            Assert.That(CampaignSession.Unlocked,Is.EqualTo(10));
            CampaignSession.Select(-10); Assert.That(CampaignSession.Selected,Is.Zero);
            CampaignSession.Select(100); Assert.That(CampaignSession.Selected,Is.EqualTo(9));
        }

        [UnityTest]
        public IEnumerator SuccessfulMissionPersistsProgressWhenResultsPresenterIsDisabled()
        {
            PlayerPrefs.SetInt(CampaignSession.ProgressKey,2); CampaignSession.Select(1);
            yield return Menu(); Click("StartMission01"); yield return Ready(2);
            Object.FindAnyObjectByType<BlackoutProtocol.UI.MissionHud>().enabled=false;
            foreach(GuardController guard in Object.FindObjectsByType<GuardController>()) guard.gameObject.SetActive(false);
            foreach(SecurityCamera camera in Object.FindObjectsByType<SecurityCamera>()) camera.Shutdown();
            var mission=Object.FindAnyObjectByType<MissionManager>();
            var squad=Object.FindAnyObjectByType<SquadManager>();
            var objectives=Object.FindAnyObjectByType<SandboxObjectives>();
            objectives.Complete(TrainingObjective.Manifest); objectives.Complete(TrainingObjective.Beacon);
            EventBus.Publish(new OperatorMissionActionEvent(0,OperatorMissionActionKind.CampaignAccessBreached));
            EventBus.Publish(new OperatorMissionActionEvent(1,OperatorMissionActionKind.SilentTakedown));
            EventBus.Publish(new OperatorMissionActionEvent(1,OperatorMissionActionKind.ManifestRecovered));
            EventBus.Publish(new OperatorMissionActionEvent(2,OperatorMissionActionKind.CameraNetworkDisabled));
            EventBus.Publish(new OperatorMissionActionEvent(2,OperatorMissionActionKind.BeaconActivated));
            for(int i=0;i<squad.Count;i++) Assert.That(squad[i].Agent.Warp(mission.Extraction.transform.position+Vector3.right*(i-1)*1.2f),Is.True);
            Time.timeScale=8f; yield return Wait(()=>mission.IsFinished,"Extraction without results presenter");
            Assert.That(CampaignSession.Unlocked,Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator DefeatDoesNotUnlockAndRetryRebuildsCurrentLevel()
        {
            PlayerPrefs.SetInt(CampaignSession.ProgressKey,2); CampaignSession.Select(1);
            yield return Menu(); Click("StartMission01"); yield return Ready(2);
            var mission=Object.FindAnyObjectByType<MissionManager>();
            var squad=Object.FindAnyObjectByType<SquadManager>();
            for(int i=0;i<squad.Count;i++) squad[i].Vitality.ApplyDamage(500f,null,false);
            Assert.That(mission.IsFinished,Is.True); Assert.That(CampaignSession.Unlocked,Is.EqualTo(2));
            Assert.That(FindButton("NextMission",true).gameObject.activeSelf,Is.False);
            Click("RetryMission"); yield return Ready(2);
            Assert.That(Object.FindAnyObjectByType<MissionManager>().IsFinished,Is.False);
            Assert.That(Object.FindAnyObjectByType<SquadManager>()[0].CanReceiveOrders,Is.True);
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            CampaignSession.Select(0); PlaytestContext.Clear(); Time.timeScale=1f;
            yield return Menu();
            Time.timeScale=1f;
            if(hadProgress) PlayerPrefs.SetInt(CampaignSession.ProgressKey,priorProgress); else PlayerPrefs.DeleteKey(CampaignSession.ProgressKey);
            PlayerPrefs.Save();
        }
        private static IEnumerator Menu()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap",LoadSceneMode.Single);
            yield return Wait(()=>SceneManager.GetActiveScene().name=="01_MainMenu" && GameManager.Instance!=null && !GameManager.Instance.Scenes.IsLoading,"Menu");
        }
        private static IEnumerator InteractAt(Operator op,InteractionTarget target,InteractionMode mode=InteractionMode.Default)
        {
            Assert.That(target.TryGetApproach(op.transform.position,out Vector3 point),Is.True);
            Assert.That(op.Agent.Warp(point),Is.True);
            Assert.That(op.TryInteract(target,mode:mode),Is.True,target.name);
            yield return Wait(()=>op.WaypointCount==0,"Access interaction: "+target.name,12f);
            yield return null; yield return null;
        }
        private static IEnumerator Ready(int level)
        {
            yield return Wait(()=>GameManager.Instance!=null && !GameManager.Instance.Scenes.IsLoading
                && SceneManager.GetActiveScene().path==CampaignSession.Catalog.Mission(level-1)[0]
                && Object.FindAnyObjectByType<MissionManager>()!=null,"Level "+level,20f);
            yield return null;
            MissionTestFlow.ContinueFromBriefing();
        }
        private static IEnumerator Wait(Func<bool> condition,string context,float seconds=15f)
        {
            float deadline=Time.realtimeSinceStartup+seconds;
            while(!condition() && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.That(condition(),Is.True,"Timed out: "+context);
        }
        private static Button FindButton(string name,bool inactive=false)
        {
            foreach(Button button in Object.FindObjectsByType<Button>(inactive?FindObjectsInactive.Include:FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                if(button.name==name) return button;
            throw new InvalidOperationException("Missing button "+name);
        }
        private static void Click(string name)=>FindButton(name).onClick.Invoke();
    }
}
