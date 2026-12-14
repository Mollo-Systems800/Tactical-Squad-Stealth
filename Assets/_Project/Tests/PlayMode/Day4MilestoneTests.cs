using System.Collections;
using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Squad;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day4MilestoneTests
    {
        private static readonly int[] CorridorTrials = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };

        private static IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            SandboxFixture.IsolatePatrol(false);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator SquadCrossesTwoMeterCorridor([ValueSource(nameof(CorridorTrials))] int trial)
        {
            yield return LoadSandbox();
            var squad = Object.FindFirstObjectByType<SquadManager>();
            int direction = trial % 2 == 0 ? 1 : -1;
            int leader = trial % squad.Count;
            bool column = trial % 4 < 2;
            bool run = trial >= 6;
            float entry = direction > 0 ? -9.4f : 3.4f;
            float finish = direction > 0 ? 7f : -13.5f;
            int rank = 0;
            Assert.That(squad[leader].Agent.Warp(new Vector3(7.2f, 0f, entry)), Is.True);
            for (int i = 0; i < squad.Count; i++)
            {
                if (i == leader) continue;
                rank++;
                float lateral = column ? 0f : rank == 1 ? -0.30f : 0.30f;
                Assert.That(squad[i].Agent.Warp(new Vector3(7.2f + lateral, 0f, entry - direction * rank * 1.6f)), Is.True);
            }
            yield return null;

            squad.SelectSingle(leader);
            squad.SelectAll();
            if (column) squad.ToggleColumn();
            int failures = 0;
            void TrackFailures(OperatorMoveEvent value) { if (value.Phase == MovementPhase.Failed) failures++; }
            EventBus.OperatorMoved += TrackFailures;
            try
            {
                Time.timeScale = 1.75f;
                Assert.That(squad.MoveSelection(new Vector3(7.2f, 0f, finish), run: run), Is.True);
                for (int i = 0; i < squad.Count; i++)
                    if (i != leader) Assert.That(squad[leader].Agent.avoidancePriority, Is.LessThan(squad[i].Agent.avoidancePriority));

                int crossed = 0;
                const float corridorMidpoint = -3f;
                var previous = new Vector3[squad.Count];
                var crossingX = new float[squad.Count];
                System.Array.Fill(crossingX, float.NaN);
                for (int i = 0; i < squad.Count; i++) previous[i] = squad[i].transform.position;
                float deadline = Time.realtimeSinceStartup + 15f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    bool allFinished = true;
                    for (int i = 0; i < squad.Count; i++)
                    {
                        Vector3 p = squad[i].transform.position;
                        Vector3 last = previous[i];
                        previous[i] = p;
                        if ((last.z - corridorMidpoint) * direction <= 0f && (p.z - corridorMidpoint) * direction > 0f)
                        {
                            float xAtMidpoint = Mathf.Lerp(last.x, p.x, (corridorMidpoint - last.z) / (p.z - last.z));
                            crossingX[i] = xAtMidpoint;
                            if (xAtMidpoint >= 6.35f && xAtMidpoint <= 8.05f) crossed |= 1 << i;
                        }
                        float exit = direction > 0 ? 2.25f : -8.25f;
                        allFinished &= (p.z - exit) * direction >= 0f && !squad[i].IsMoving;
                    }
                    if (allFinished) break;
                    yield return null;
                }

                Assert.That(crossed, Is.EqualTo(7),
                    $"All three operators must cross between the walls. Midpoint X: {string.Join(", ", crossingX)}. "
                    + $"Final positions: {squad[0].transform.position}, {squad[1].transform.position}, {squad[2].transform.position}. "
                    + $"Movement failures: {failures}.");
                Assert.That(failures, Is.Zero);
                for (int i = 0; i < squad.Count; i++)
                {
                    Assert.That(squad[i].IsMoving, Is.False, "An operator still has a pending route.");
                    float exit = direction > 0 ? 2.25f : -8.25f;
                    Assert.That((squad[i].transform.position.z - exit) * direction, Is.GreaterThanOrEqualTo(0f));
                }
            }
            finally
            {
                EventBus.OperatorMoved -= TrackFailures;
                Time.timeScale = 1f;
            }
        }

        [UnityTest]
        public IEnumerator LostRouteRetriesAndPersistentBlockEndsTheOrder()
        {
            yield return LoadSandbox();
            var op = Object.FindFirstObjectByType<SquadManager>()[1];
            int retries = 0;
            MoveFailure terminalFailure = MoveFailure.None;
            void Track(OperatorMoveEvent value)
            {
                if (value.OperatorId != op.Profile.Id) return;
                if (value.Phase == MovementPhase.Retrying) retries++;
                if (value.Phase == MovementPhase.Failed) terminalFailure = value.Failure;
            }
            EventBus.OperatorMoved += Track;
            try
            {
                Assert.That(op.TryMoveTo(new Vector3(0f, 0f, 3f)), Is.True);
                float pathDeadline = Time.realtimeSinceStartup + 2f;
                while (!op.Agent.hasPath && Time.realtimeSinceStartup < pathDeadline) yield return null;
                Assert.That(op.Agent.hasPath, Is.True);
                op.Agent.ResetPath();
                float deadline = Time.realtimeSinceStartup + 8f;
                while (op.IsMoving && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(retries, Is.GreaterThanOrEqualTo(1));
                Assert.That(terminalFailure, Is.EqualTo(MoveFailure.None));
                Assert.That(op.transform.position.z, Is.EqualTo(3f).Within(0.25f));

                retries = 0;
                Time.timeScale = 2f;
                Assert.That(op.TryMoveTo(new Vector3(0f, 0f, 8f)), Is.True);
                yield return null;
                deadline = Time.realtimeSinceStartup + 7f;
                while (op.IsMoving && Time.realtimeSinceStartup < deadline)
                {
                    op.Agent.isStopped = true;
                    yield return null;
                }
                Assert.That(op.IsMoving, Is.False);
                Assert.That(retries, Is.EqualTo(3));
                Assert.That(terminalFailure, Is.EqualTo(MoveFailure.Blocked));
            }
            finally
            {
                EventBus.OperatorMoved -= Track;
                Time.timeScale = 1f;
            }
        }

        [UnityTest]
        public IEnumerator ConsoleClickPlansApproachAndHoldReleasesExclusiveUse()
        {
            yield return LoadSandbox();
            var squad = Object.FindFirstObjectByType<SquadManager>();
            var router = Object.FindFirstObjectByType<SquadInputController>();
            var console = Object.FindFirstObjectByType<TrainingConsole>();
            var alpha = squad[0];
            var bravo = squad[1];
            bool busy = false, completed = false;
            float progress = 0f;
            void Track(OperatorInteractionEvent value)
            {
                if (value.OperatorId == 1 && value.Failure == InteractionFailure.Busy) busy = true;
                if (value.OperatorId == 0 && value.Phase == InteractionPhase.Progress) progress = value.Progress;
                if (value.OperatorId == 1 && value.Phase == InteractionPhase.Completed) completed = true;
            }
            EventBus.OperatorInteracted += Track;
            try
            {
                squad.Pause.SetPaused(true);
                Assert.That(alpha.TryMoveTo(new Vector3(-1.4f, 0f, 0f)), Is.True);
                Vector2 pointer = squad.ViewCamera.WorldToScreenPoint(console.transform.position + Vector3.up * 0.5f);
                router.ProcessFrame(new SquadInputFrame(pointer, move: true, additive: true), overUi: true);
                Assert.That(alpha.WaypointCount, Is.EqualTo(1));
                router.ProcessFrame(new SquadInputFrame(pointer, move: true, additive: true), overUi: false);
                Assert.That(alpha.WaypointCount, Is.EqualTo(2));
                Assert.That(alpha.PreviewPointCount, Is.GreaterThanOrEqualTo(3));
                Assert.That(console.IsInUse, Is.False);

                squad.Pause.SetPaused(false);
                float deadline = Time.realtimeSinceStartup + 12f;
                while (progress <= 0f && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(console.IsInUse, Is.True);
                Assert.That(Vector3.Distance(alpha.transform.position, console.ApproachPosition), Is.LessThan(0.65f));
                Assert.That(bravo.TryInteract(console), Is.True);
                yield return null;
                yield return null;
                Assert.That(busy, Is.True);

                squad.Pause.SetPaused(true);
                float beforePause = progress;
                for (int i = 0; i < 8; i++) yield return null;
                Assert.That(progress, Is.EqualTo(beforePause));
                router.ProcessFrame(new SquadInputFrame(default, hold: true), overUi: false);
                Assert.That(alpha.IsHolding, Is.True);
                Assert.That(console.IsInUse || console.IsPowered, Is.False);
                Assert.That(bravo.TryInteract(console), Is.True);
                // Clear the physical approach lane after checking that Hold released the console.
                Assert.That(alpha.TryMoveTo(new Vector3(4.5f, 0f, 1f)), Is.True);
                squad.Pause.SetPaused(false);

                deadline = Time.realtimeSinceStartup + 10f;
                while (!completed && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(completed && console.IsPowered, Is.True);
                Assert.That(console.IsInUse, Is.False);
            }
            finally
            {
                EventBus.OperatorInteracted -= Track;
                if (squad != null) squad.Pause.SetPaused(false);
            }
        }

        [UnityTest]
        public IEnumerator DestroyedInteractionTargetDoesNotBlockTheNextWaypoint()
        {
            yield return LoadSandbox();
            var op = Object.FindFirstObjectByType<SquadManager>()[1];
            var console = Object.FindFirstObjectByType<TrainingConsole>();
            Assert.That(op.TryInteract(console), Is.True);
            Assert.That(op.TryMoveTo(new Vector3(0f, 0f, 1f), enqueue: true), Is.True);
            float deadline = Time.realtimeSinceStartup + 9f;
            while (!console.IsInUse && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(console.IsInUse, Is.True);

            Object.Destroy(console.gameObject);
            while (op.IsMoving && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(op.IsMoving, Is.False);
            Assert.That(Vector3.Distance(op.transform.position, new Vector3(0f, 0f, 1f)), Is.LessThan(0.25f));
        }
    }
}
