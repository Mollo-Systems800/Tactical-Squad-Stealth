#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day17IntegrationTests
    {
        private DifficultyLevel previousDifficulty;
        [UnitySetUp]
        public IEnumerator Setup()
        {
            previousDifficulty = GamePreferences.Difficulty;
            PlaytestContext.Clear();
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "01_MainMenu" && !GameManager.Instance.Scenes.IsLoading);
        }

        [UnityTest]
        public IEnumerator HardProfileAffectsSensorsReactionDamageAlertAndRecordedRetry()
        {
            GamePreferences.SetDifficulty(DifficultyLevel.Hard);
            string folder = Path.GetFullPath("Logs/Day17/AutomatedRuns");
            PlaytestContext.Begin("AUTO_D17", PlaytestOrigin.Automated, folder);
            string session = PlaytestContext.SessionId;
            var missionSet = AssetDatabase.LoadAssetAtPath<SceneSet>("Assets/_Project/Settings/Mission01.asset");
            Assert.That(GameManager.Instance.Scenes.TryLoad(missionSet), Is.True);
            yield return WaitFor(() => Object.FindAnyObjectByType<PlaytestRecorder>() != null && !GameManager.Instance.Scenes.IsLoading);
            MissionTestFlow.ContinueFromBriefing();
            var recorder = Object.FindAnyObjectByType<PlaytestRecorder>();
            var mission = Object.FindAnyObjectByType<MissionManager>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var alert = Object.FindAnyObjectByType<AlertManager>();
            Assert.That(recorder.Profile.Level, Is.EqualTo(DifficultyLevel.Hard));
            var guards = Object.FindObjectsByType<GuardController>();
            foreach (GuardController guard in guards)
            {
                var sensor = guard.GetComponent<VisionSensor>();
                Assert.That(sensor.EffectiveRangeMultiplier / sensor.RangeMultiplier, Is.EqualTo(1.15f).Within(0.00001f));
                Assert.That(guard.GetComponent<HearingSensor>().EffectiveRadiusMultiplier, Is.EqualTo(1.2f).Within(0.00001f));
                Assert.That(guard.GetComponent<DetectionMeter>().Difficulty, Is.EqualTo(DetectionDifficulty.Hard));
            }
            foreach (SecurityCamera camera in Object.FindObjectsByType<SecurityCamera>())
            {
                Assert.That(camera.GetComponent<VisionSensor>().EffectiveRangeMultiplier, Is.EqualTo(1.15f).Within(0.00001f));
                camera.Shutdown();
            }
            var gun = guards[0].GetComponent<GuardHitscan>();
            gun.BeginContact(10d, false);
            Assert.That((double)typeof(GuardHitscan).GetField("reactionUntil", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gun), Is.EqualTo(10.4d).Within(0.00001));
            foreach (GuardController guard in guards) guard.gameObject.SetActive(false);
            float hp = squad[1].Vitality.Remaining;
            Assert.That(squad[1].Vitality.ApplyDamage(10f, null), Is.True);
            Assert.That(hp - squad[1].Vitality.Remaining, Is.EqualTo(12f).Within(0.0001f));
            EventBus.Publish(new AlertStimulus(AlertCause.CameraContact, Vector3.zero));
            Assert.That(alert.Level, Is.EqualTo(AlertLevel.Search));
            Assert.That(alert.Remaining, Is.EqualTo(60f / 0.7f).Within(0.15f));

            var tutorial = Object.FindAnyObjectByType<MissionTutorial>();
            Assert.That(tutorial.ShownMask, Is.EqualTo(1));
            squad.Pause.SetPaused(true);
            float elapsed = mission.Elapsed; int rows = recorder.RowCount;
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(mission.Elapsed, Is.EqualTo(elapsed));
            Assert.That(recorder.RowCount, Is.EqualTo(rows));
            squad.Pause.SetPaused(false);

            // Segment classification and hot-path allocation measurement use the real roster transforms.
            Operator alpha = squad[0];
            alpha.enabled = false; alpha.Agent.enabled = false;
            alpha.transform.position = new Vector3(-30f, 0f, -19.4f); recorder.SampleRoute(false);
            alpha.transform.position = new Vector3(-30f, 0f, -16.6f); recorder.SampleRoute(false);
            Assert.That(recorder.FirstEntry, Is.EqualTo(1)); Assert.That(recorder.EntryMask, Is.EqualTo(1));
            for (int i = 0; i < 64; i++) recorder.SampleRoute(true);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) recorder.SampleRoute(true);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero, "Recorder route tick allocated managed memory.");
            Directory.CreateDirectory("Logs/Day17");
            File.WriteAllText("Logs/Day17/RecorderAllocation.txt", $"SampleRoute 1000 calls / 3000 operator samples: {allocated} managed bytes on calling thread after 64 warmups. Background CSV writes and UI transitions excluded.\n");
            Assert.That(recorder.Dropped, Is.Zero);
            string attempt = recorder.AttemptId;
            mission.Abort();
            Assert.That(recorder.SubmitFairness(4), Is.True);
            Assert.That(recorder.SubmitFairness(5), Is.False);
            yield return WaitFor(() => recorder.WriteTask.IsCompleted && recorder.FeedbackTask.IsCompleted);
            Assert.That(recorder.WriteTask.IsFaulted || recorder.FeedbackTask.IsFaulted, Is.False);
            Assert.That(File.Exists(Path.Combine(folder, attempt + ".summary.csv")), Is.True);
            StringAssert.Contains("\"Automated\",\"Hard\"", File.ReadAllText(Path.Combine(folder, attempt + ".summary.csv")));
            Click("RetryMission");
            yield return WaitFor(() => recorder == null && Object.FindAnyObjectByType<PlaytestRecorder>() != null && !GameManager.Instance.Scenes.IsLoading);
            MissionTestFlow.ContinueFromBriefing();
            var retried = Object.FindAnyObjectByType<PlaytestRecorder>();
            Assert.That(retried.IsRecording, Is.True);
            Assert.That(retried.AttemptId, Is.Not.EqualTo(attempt));
            Assert.That(PlaytestContext.SessionId, Is.EqualTo(session));
            Assert.That(Object.FindAnyObjectByType<MissionTutorial>().ShownMask, Is.EqualTo(1));
            var retriedMission = Object.FindAnyObjectByType<MissionManager>();
            retriedMission.Abort();
            yield return WaitFor(() => retried.WriteTask.IsCompleted);
            Assert.That(retried.WriteTask.IsFaulted, Is.False);
        }

        [UnityTest]
        public IEnumerator SaturationIsExplicitAndFinalKiaIncludesTheDefeatTriggeringDamage()
        {
            GamePreferences.SetDifficulty(DifficultyLevel.Normal);
            string folder = Path.GetFullPath("Logs/Day17/AutomatedRuns");
            PlaytestContext.Begin("AUTO_OVERFLOW", PlaytestOrigin.Automated, folder);
            Assert.That(GameManager.Instance.Scenes.TryLoad(AssetDatabase.LoadAssetAtPath<SceneSet>("Assets/_Project/Settings/Mission01.asset")), Is.True);
            yield return WaitFor(() => Object.FindAnyObjectByType<PlaytestRecorder>() != null && !GameManager.Instance.Scenes.IsLoading);
            MissionTestFlow.ContinueFromBriefing();
            var recorder = Object.FindAnyObjectByType<PlaytestRecorder>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            for (int i = 0; i < PlaytestRecorder.Capacity / 3 + 10; i++) recorder.SampleRoute(true);
            Assert.That(recorder.RowCount, Is.EqualTo(PlaytestRecorder.Capacity));
            Assert.That(recorder.Dropped, Is.GreaterThan(0));
            for (int i = 0; i < squad.Count; i++) squad[i].Vitality.ApplyDamage(10000f, null, false);
            var mission = Object.FindAnyObjectByType<MissionManager>();
            Assert.That(mission.IsFinished, Is.True);
            yield return WaitFor(() => recorder.WriteTask.IsCompleted);
            Assert.That(recorder.WriteTask.IsFaulted, Is.False);
            string summary = File.ReadAllText(Path.Combine(folder, recorder.AttemptId + ".summary.csv"));
            StringAssert.Contains(",0,\"Defeated\",\"F\",0,3,0,0,0,0,0,", summary);
        }

        [UnityTest]
        public IEnumerator SceneUnloadCommitsInterruptedAttemptWithoutBlockingTheMenu()
        {
            PlaytestContext.Begin("AUTO_UNLOAD", PlaytestOrigin.Automated, Path.GetFullPath("Logs/Day17/AutomatedRuns"));
            Assert.That(GameManager.Instance.Scenes.TryLoad(AssetDatabase.LoadAssetAtPath<SceneSet>("Assets/_Project/Settings/Mission01.asset")), Is.True);
            yield return WaitFor(() => Object.FindAnyObjectByType<PlaytestRecorder>() != null && !GameManager.Instance.Scenes.IsLoading);
            var recorder = Object.FindAnyObjectByType<PlaytestRecorder>();
            string id = recorder.AttemptId, folder = recorder.OutputDirectory;
            Assert.That(GameManager.Instance.Scenes.TryLoad(AssetDatabase.LoadAssetAtPath<SceneSet>("Assets/_Project/Settings/MainMenu.asset")), Is.True);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "01_MainMenu" && !GameManager.Instance.Scenes.IsLoading);
            yield return WaitFor(() => File.Exists(Path.Combine(folder, id + ".summary.csv")));
            StringAssert.Contains("\"Interrupted\",\"F\"", File.ReadAllText(Path.Combine(folder, id + ".summary.csv")));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator PracticeClearsSessionAndControlsAndSurveyRemainUsable()
        {
            GamePreferences.SetDifficulty(DifficultyLevel.Normal);
            PlaytestContext.Begin("AUTO_PRACTICE", PlaytestOrigin.Automated, Path.GetFullPath("Logs/Day17/AutomatedRuns"));
            Click("MenuControls");
            var bindings = GameObject.Find("ControlsOverlay").GetComponentInChildren<TMP_Text>();
            Assert.That(bindings, Is.Not.Null);
            var start = GameObject.Find("StartPlaytest").GetComponent<Button>();
            Assert.That(start.IsInteractable(), Is.False, "Controls modal must gate the playtest entry button.");
            Click("CloseControls");
            Assert.That(start.IsInteractable(), Is.True);
            Click("StartMission01");
            yield return WaitFor(() => Object.FindAnyObjectByType<MissionManager>() != null && !GameManager.Instance.Scenes.IsLoading);
            MissionTestFlow.ContinueFromBriefing();
            Assert.That(PlaytestContext.Origin, Is.EqualTo(PlaytestOrigin.Practice));
            var recorder = Object.FindAnyObjectByType<PlaytestRecorder>();
            Assert.That(recorder.IsRecording, Is.False);
            Object.FindAnyObjectByType<MissionManager>().Abort();
            Assert.That(GameObject.Find("Fairness_D17"), Is.Null);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            GamePreferences.SetDifficulty(previousDifficulty); PlaytestContext.Clear();
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "01_MainMenu" && !GameManager.Instance.Scenes.IsLoading);
        }

        private static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
        private static IEnumerator WaitFor(Func<bool> predicate)
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "D17 transition or CSV write timeout.");
        }
    }
}
#endif
