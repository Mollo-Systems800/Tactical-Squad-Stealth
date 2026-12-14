using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day11UiTests
    {
        private static IEnumerator Load(bool guard = false)
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            SandboxFixture.IsolatePatrol(guard, keepSecurity: true);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator RadialAndWorldCancelCompleteBothSandboxObjectives()
        {
            yield return Load();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var objectives = Object.FindAnyObjectByType<SandboxObjectives>();
            var hud = Object.FindAnyObjectByType<ObjectivesHud>();
            var radial = Object.FindAnyObjectByType<TacticalRadial>();
            var pause = GameObject.Find("PauseButton").GetComponent<Button>();
            var objectiveButton = GameObject.Find("ObjectivesButton").GetComponent<Button>();
            var first = GameObject.Find("M3_Manifest").GetComponent<TrainingObjectiveTarget>();
            var second = GameObject.Find("M3_Beacon").GetComponent<TrainingObjectiveTarget>();
            Assert.That(hud.IsPanelOpen, Is.True);
            EventBus.RequestObjectivesToggle();
            Assert.That(hud.IsPanelOpen, Is.False);
            objectiveButton.onClick.Invoke();
            Assert.That(hud.IsPanelOpen, Is.True);
            squad.SelectSingle(2);
            Operator charlie = squad[2];
            Assert.That(charlie.Agent.Warp(first.ApproachPosition), Is.True);
            Physics.SyncTransforms();

            float capture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 0.04f;
                pause.onClick.Invoke();
                Assert.That(squad.Pause.IsPaused, Is.True);
                Open(radial, squad, first.transform.position + Vector3.up * 0.55f, true);
                Assert.That(radial.SectorCount, Is.EqualTo(6));
                yield return null;
                Canvas.ForceUpdateCanvases();
                RadialWedge sector = GameObject.Find("Sector 1").GetComponent<RadialWedge>();
                var click = new PointerEventData(EventSystem.current)
                {
                    position = RectTransformUtility.WorldToScreenPoint(null, sector.rectTransform.TransformPoint(Vector3.up * 96f)),
                    button = PointerEventData.InputButton.Left
                };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(click, hits);
                Assert.That(hits.Exists(hit => hit.gameObject == sector.gameObject), Is.True);
                Assert.That(ExecuteEvents.Execute(sector.gameObject, click, ExecuteEvents.pointerClickHandler), Is.True);
                Assert.That(radial.IsOpen, Is.False);
                Assert.That(charlie.WaypointCount, Is.EqualTo(1));
                yield return null;
                Assert.That(objectives.HasCompleted(TrainingObjective.Manifest), Is.False);
                pause.onClick.Invoke();

                yield return WaitFor(() => GameObject.Find("CancelInteraction") != null, 2d);
                GameObject cancel = GameObject.Find("CancelInteraction");
                Assert.That(cancel, Is.Not.Null);
                cancel.GetComponent<Button>().onClick.Invoke();
                Assert.That(charlie.WaypointCount, Is.Zero);
                Assert.That(GameObject.Find("CancelInteraction"), Is.Null);
                Assert.That(objectives.HasCompleted(TrainingObjective.Manifest), Is.False);

                Open(radial, squad, first.transform.position + Vector3.up * 0.55f);
                radial.Choose(0);
                yield return WaitFor(() => objectives.HasCompleted(TrainingObjective.Manifest), 4d);
                Assert.That(objectives.HasCompleted(TrainingObjective.Manifest), Is.True);
                Assert.That(objectives.IsComplete, Is.False);

                Assert.That(charlie.Agent.Warp(second.ApproachPosition), Is.True);
                Physics.SyncTransforms();
                Open(radial, squad, second.transform.position + Vector3.up * 0.55f);
                radial.Choose(0);
                yield return WaitFor(() => objectives.IsComplete, 5d);
                Assert.That(objectives.IsComplete, Is.True);
                Assert.That(GameObject.Find("M3Complete"), Is.Not.Null);
            }
            finally
            {
                Time.captureDeltaTime = capture;
                squad.Pause.SetPaused(false);
            }
            yield return SceneManager.LoadSceneAsync("01_MainMenu", LoadSceneMode.Single);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("01_MainMenu"));
        }

        [UnityTest]
        public IEnumerator GuardRadialMarksThenAppliesNonLethalTakedown()
        {
            yield return Load(guard: true);
            var guard = Object.FindAnyObjectByType<GuardController>();
            typeof(GuardController).GetField("route", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(guard, null);
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var radial = Object.FindAnyObjectByType<TacticalRadial>();
            Assert.That(guard.Agent.Warp(new Vector3(0f, 0f, 5f)), Is.True);
            guard.Agent.ResetPath();
            guard.transform.rotation = Quaternion.identity;
            squad.SelectSingle(1);
            Assert.That(squad[1].Agent.Warp(new Vector3(0f, 0f, 4.05f)), Is.True);
            Physics.SyncTransforms();
            Vector3 cursor = guard.transform.position + Vector3.up;
            Open(radial, squad, cursor);
            Assert.That(radial.SectorCount, Is.EqualTo(6));
            radial.Choose(3);
            Assert.That(GameObject.Find("GuardMark"), Is.Not.Null);
            Open(radial, squad, cursor);
            radial.Choose(0);
            yield return WaitFor(() => guard.IsNeutralized, 3d);
            Assert.That(guard.IsNeutralized, Is.True);
            Assert.That(guard.IsUnconscious, Is.True);
            Health health = guard.GetComponent<Health>();
            Assert.That(health.Remaining, Is.GreaterThan(0f));
            Assert.That(health.IsAlive, Is.False);
            Assert.That(BodyRegistry.Count, Is.EqualTo(1));
            yield return null;
            Assert.That(GameObject.Find("GuardMark"), Is.Null);
        }

        [UnityTest]
        public IEnumerator ConeButtonAndFeedbackUseLiveEvents()
        {
            yield return Load(guard: true);
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var camera = Object.FindAnyObjectByType<SecurityCamera>();
            var guard = Object.FindAnyObjectByType<GuardController>();
            var overlay = camera.GetComponentInChildren<VisionConeOverlay>();
            var guardOverlay = guard.GetComponentInChildren<VisionConeOverlay>();
            Assert.That(overlay.IsVisible, Is.False);
            GameObject.Find("VisionButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(overlay.IsVisible, Is.True);
            Assert.That(guardOverlay.IsVisible, Is.True);
            var mesh = guardOverlay.GetComponent<MeshFilter>().sharedMesh;
            Color32 before = mesh.colors32[0];
            guard.ReportEvidence(guard.transform.position + Vector3.right);
            yield return null;
            Assert.That(mesh.colors32[0], Is.Not.EqualTo(before));
            camera.Shutdown();
            yield return null;
            Assert.That(overlay.IsVisible, Is.False);

            Operator op = squad[0];
            var feedback = GameObject.Find("Feedback Alpha").GetComponent<OperatorFeedback>();
            var noise = op.transform.Find("D11_FeedbackAnchor/NoiseRing").GetComponent<LineRenderer>();
            EventBus.Publish(new NoiseEvent(op.transform.position, 6f, NoiseType.Step, op.gameObject));
            Assert.That(feedback.IsShowingNoise, Is.True);
            Assert.That(noise.GetPosition(0).magnitude, Is.EqualTo(6f).Within(0.001f));
            op.Vitality.ApplyDamage(8f, null, false);
            Assert.That(feedback.IsShowingDamage, Is.True);
            Assert.That(RadialWedge.SectorAt(Vector2.up * 110f, 7), Is.EqualTo(0));
            Assert.That(RadialWedge.SectorAt(Vector2.zero, 7), Is.EqualTo(-1));
        }

        private static void Open(TacticalRadial radial, SquadManager squad, Vector3 position, bool enqueue = false)
        {
            Vector2 screen = squad.ViewCamera.WorldToScreenPoint(position);
            Assert.That(radial.Open(screen, enqueue), Is.True);
        }

        private static IEnumerator WaitFor(Func<bool> condition, double seconds)
        {
            double end = Time.timeAsDouble + seconds;
            double watchdog = Time.realtimeSinceStartupAsDouble + 25d;
            while (!condition() && Time.timeAsDouble < end && Time.realtimeSinceStartupAsDouble < watchdog) yield return null;
        }
    }
}
