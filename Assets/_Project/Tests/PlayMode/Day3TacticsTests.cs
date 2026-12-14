using System;
using System.Collections;
using System.Reflection;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Squad.CameraSystem;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day3TacticsTests
    {
        private static IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            SandboxFixture.IsolatePatrol(false);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ThreeMouseWaypointsPreviewDuringPauseAndExecuteInOrder()
        {
            yield return LoadSandbox();
            var squad = Object.FindFirstObjectByType<SquadManager>();
            var input = Object.FindFirstObjectByType<SquadInputController>();
            var op = squad[0];
            var start = op.transform.position;
            var targets = new[] { new Vector3(-1.4f, 0f, 0f), new Vector3(-1.4f, 0f, 3f), new Vector3(2.5f, 0f, 3f) };
            var arrivals = new Vector3[3];
            int arrived = 0, steps = 0;
            void OnMove(OperatorMoveEvent evt)
            { if (evt.OperatorId == 0 && evt.Phase == MovementPhase.Arrived && arrived < arrivals.Length) arrivals[arrived++] = evt.Destination; }
            void OnNoise(NoiseEvent evt) { if (evt.Source == op.gameObject) steps++; }
            EventBus.OperatorMoved += OnMove;
            EventBus.NoiseEmitted += OnNoise;
            try
            {
                input.ProcessFrame(new SquadInputFrame(default, pause: true), false);
                Assert.That(squad.Pause.IsPaused, Is.True);
                Assert.That(Time.timeScale, Is.Zero);
                for (int i = 0; i < targets.Length; i++)
                    input.ProcessFrame(new SquadInputFrame(squad.ViewCamera.WorldToScreenPoint(targets[i]),
                        move: true, additive: i > 0), false);

                Assert.That(op.WaypointCount, Is.EqualTo(3));
                Assert.That(op.PreviewPointCount, Is.GreaterThanOrEqualTo(4));
                Assert.That(GameObject.Find("PauseBanner"), Is.Not.Null);
                System.IO.Directory.CreateDirectory("Logs/Day3");
                ScreenCapture.CaptureScreenshot("Logs/Day3/Plan.png");
                for (int i = 0; i < 8; i++) yield return null;
                Assert.That(op.transform.position, Is.EqualTo(start));
                Assert.That(arrived, Is.Zero);
                Assert.That(steps, Is.Zero);
                Assert.That(op.TryMoveTo(new Vector3(500f, 0f, 500f)), Is.False);
                Assert.That(op.WaypointCount, Is.EqualTo(3));

                input.ProcessFrame(new SquadInputFrame(default, pause: true), false);
                float deadline = Time.realtimeSinceStartup + 16f;
                while (op.IsMoving && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(arrived, Is.EqualTo(3));
                for (int i = 0; i < targets.Length; i++)
                    Assert.That(Vector3.Distance(arrivals[i], targets[i]), Is.LessThan(0.2f));
                Assert.That(op.PreviewPointCount, Is.Zero);
                Assert.That(steps, Is.GreaterThan(0));
            }
            finally
            {
                EventBus.OperatorMoved -= OnMove;
                EventBus.NoiseEmitted -= OnNoise;
                if (squad != null && squad.Pause != null) squad.Pause.SetPaused(false);
            }
        }

        [UnityTest]
        public IEnumerator TacticalCameraRespondsToInputWhileGameplayIsPaused()
        {
            yield return LoadSandbox();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var camera = Object.FindAnyObjectByType<TacticalCameraController>();
            MethodInfo processFrame = typeof(TacticalCameraController).GetMethod("ProcessFrame", BindingFlags.Instance | BindingFlags.NonPublic);
            var applyInput = (Action<Vector2, Vector2, float, bool, bool>)processFrame.CreateDelegate(
                typeof(Action<Vector2, Vector2, float, bool, bool>), camera);
            try
            {
                Assert.That(squad.Pause.SetPaused(true), Is.True);
                Vector3 pivot = camera.State.Pivot, view = squad.ViewCamera.transform.position;
                float deadline = Time.realtimeSinceStartup + 1.5f;
                while (((camera.State.Pivot - pivot).sqrMagnitude < 0.25f
                    || (squad.ViewCamera.transform.position - view).sqrMagnitude <= 0.1f) && Time.realtimeSinceStartup < deadline)
                {
                    applyInput(Vector2.right, Vector2.zero, 0f, false, false);
                    yield return null;
                }
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That((camera.State.Pivot - pivot).sqrMagnitude, Is.GreaterThanOrEqualTo(0.25f));
                var brain = squad.ViewCamera.GetComponent<CinemachineBrain>();
                var virtualCamera = camera.GetComponent<CinemachineCamera>();
                Assert.That((squad.ViewCamera.transform.position - view).sqrMagnitude, Is.GreaterThan(0.1f),
                    $"Brain enabled: {brain.isActiveAndEnabled}, method: {brain.UpdateMethod}/{brain.BlendUpdateMethod}, live: {brain.IsLiveChild(virtualCamera)}, virtual pose: {virtualCamera.transform.position}, state: {virtualCamera.State.GetFinalPosition()}, output: {squad.ViewCamera.transform.position}.");
            }
            finally { squad.Pause.SetPaused(false); }
        }

        [UnityTest]
        public IEnumerator CrouchAndRunUseTheirGaitsAndHoldInterruptsWithoutStepsAtRest()
        {
            yield return LoadSandbox();
            var squad = Object.FindFirstObjectByType<SquadManager>();
            var input = Object.FindFirstObjectByType<SquadInputController>();
            var op = squad[0];
            IDetectable detectable = op;
            Assert.That(detectable.SampleWeights, Is.EqualTo(new[] { 0.4f, 0.4f, 0.2f }));
            Assert.That(detectable.SampleWeights, Is.SameAs(detectable.SampleWeights));
            Assert.That(detectable.PostureMotionFactor, Is.EqualTo(0.7f));
            float standingHead = detectable.SamplePoints[0].position.y;
            int steps = 0;
            float radius = 0f;
            void OnNoise(NoiseEvent evt)
            { if (evt.Source == op.gameObject && evt.Type == NoiseType.Step) { steps++; radius = evt.Radius; } }
            EventBus.NoiseEmitted += OnNoise;
            try
            {
                input.ProcessFrame(new SquadInputFrame(default, crouch: true), false);
                for (int i = 0; i < 30; i++) yield return null;
                Assert.That(op.Stance, Is.EqualTo(OperatorStance.Crouch));
                Assert.That(op.Agent.speed, Is.EqualTo(1.4f * 0.92f).Within(0.001f));
                Assert.That(detectable.PostureMotionFactor, Is.EqualTo(0.4f));
                Assert.That(detectable.SamplePoints[0].position.y, Is.LessThan(standingHead - 0.16f));
                Assert.That(steps, Is.Zero);
                Assert.That(op.TryMoveTo(new Vector3(-1.4f, 0f, 4f)), Is.True);
                float deadline = Time.realtimeSinceStartup + 6f;
                while (steps == 0 && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(steps, Is.GreaterThan(0));
                Assert.That(radius, Is.EqualTo(2f * 1.2f).Within(0.001f));
                Assert.That(detectable.PostureMotionFactor, Is.EqualTo(0.6f));

                int beforeRun = steps;
                Assert.That(op.TryMoveTo(new Vector3(-1.4f, 0f, 7f), run: true), Is.True);
                deadline = Time.realtimeSinceStartup + 6f;
                while (steps == beforeRun && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(steps, Is.GreaterThan(beforeRun));
                Assert.That(op.Agent.speed, Is.EqualTo(4.8f * 0.92f).Within(0.001f));
                Assert.That(radius, Is.EqualTo(14f * 1.2f).Within(0.001f));
                Assert.That(detectable.PostureMotionFactor, Is.EqualTo(1.6f));

                Assert.That(op.TryMoveTo(new Vector3(2f, 0f, 6f), enqueue: true), Is.True);
                input.ProcessFrame(new SquadInputFrame(default, pause: true, hold: true), false);
                Assert.That(op.IsHolding, Is.True);
                Assert.That(op.HoldForward.sqrMagnitude, Is.EqualTo(1f).Within(0.001f));
                Assert.That(op.WaypointCount, Is.Zero);
                Assert.That(op.PreviewPointCount, Is.Zero);
                Assert.That(op.Agent.hasPath, Is.False);
                input.ProcessFrame(new SquadInputFrame(default, pause: true), false);
                int stoppedAt = steps;
                Vector3 stop = op.transform.position;
                for (int i = 0; i < 12; i++) yield return null;
                Assert.That(steps, Is.EqualTo(stoppedAt));
                Assert.That(Vector3.Distance(op.transform.position, stop), Is.LessThan(0.03f));
                Assert.That(op.Stance, Is.EqualTo(OperatorStance.Crouch));
                Assert.That(op.TryMoveTo(new Vector3(-1.4f, 0f, 4f)), Is.True);
                deadline = Time.realtimeSinceStartup + 4f;
                while (Vector3.Distance(op.transform.position, stop) < 0.25f && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(Vector3.Distance(op.transform.position, stop), Is.GreaterThanOrEqualTo(0.25f));
            }
            finally
            {
                EventBus.NoiseEmitted -= OnNoise;
                if (squad != null && squad.Pause != null) squad.Pause.SetPaused(false);
            }
        }

        [UnityTest]
        public IEnumerator ColumnFollowsPrimaryThroughDoorAndHoldStopsTheGroup()
        {
            yield return LoadSandbox();
            var squad = Object.FindFirstObjectByType<SquadManager>();
            var input = Object.FindFirstObjectByType<SquadInputController>();
            Assert.That(squad[1].Agent.Warp(new Vector3(-8f, 0f, -8.7f)), Is.True);
            Assert.That(squad[0].Agent.Warp(new Vector3(-8f, 0f, -10.5f)), Is.True);
            Assert.That(squad[2].Agent.Warp(new Vector3(-8f, 0f, -12.2f)), Is.True);
            yield return null;
            squad.SelectSingle(1);
            squad.SelectAll();
            input.ProcessFrame(new SquadInputFrame(default, column: true), false);
            Assert.That(squad.MoveSelection(new Vector3(-8f, 0f, 1f)), Is.True);
            Assert.That(squad[0].IsFollowingColumn && squad[2].IsFollowingColumn, Is.True);

            float deadline = Time.realtimeSinceStartup + 20f;
            while ((squad[1].IsMoving || squad[0].transform.position.z < -1f || squad[2].transform.position.z < -2.7f)
                && Time.realtimeSinceStartup < deadline)
            {
                for (int slot = 0; slot < squad.Count; slot++)
                    if (Mathf.Abs(squad[slot].transform.position.z + 6f) < 0.3f)
                        Assert.That(squad[slot].transform.position.x, Is.EqualTo(-8f).Within(0.3f));
                yield return null;
            }
            Assert.That(squad[1].transform.position.z, Is.GreaterThan(0.7f));
            Assert.That(squad[0].transform.position.z, Is.GreaterThan(-1f));
            Assert.That(squad[2].transform.position.z, Is.GreaterThan(-2.7f));
            Assert.That(squad[0].transform.position.z, Is.GreaterThan(squad[2].transform.position.z + 1f));

            squad.SelectSingle(1);
            input.ProcessFrame(new SquadInputFrame(default, hold: true), false);
            for (int i = 0; i < squad.Count; i++)
            {
                Assert.That(squad[i].IsHolding, Is.True);
                Assert.That(squad[i].IsFollowingColumn, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator UnloadingPausedSandboxRestoresTheGameplayClock()
        {
            yield return LoadSandbox();
            var pause = Object.FindFirstObjectByType<TacticalPause>();
            Assert.That(pause.SetPaused(true), Is.True);
            try
            {
                yield return SceneManager.LoadSceneAsync("01_MainMenu", LoadSceneMode.Single);
                Assert.That(pause == null, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
            }
            finally { Time.timeScale = 1f; }
        }

        [UnityTest]
        public IEnumerator AppendingWaypointsUsesPreallocatedPlanningBuffers()
        {
            yield return LoadSandbox();
            var op = Object.FindFirstObjectByType<SquadManager>()[0];
            Vector3 first = new Vector3(-1.4f, 0f, 0f), second = new Vector3(-1.4f, 0f, 3f);
            bool accepted = true;
            for (int i = 0; i < 32; i++) { op.TryMoveTo(first); op.TryMoveTo(second, true); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) { accepted &= op.TryMoveTo(first); accepted &= op.TryMoveTo(second, true); }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(accepted, Is.True);
            Assert.That(allocated, Is.Zero, "Measures planning, including the route preview, after warmup.");
            op.CancelMovement();
        }
    }
}
