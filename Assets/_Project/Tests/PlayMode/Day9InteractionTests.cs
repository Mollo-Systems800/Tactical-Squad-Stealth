using System;
using System.Collections;
using System.Reflection;
using BlackoutProtocol.AI;
using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Squad;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day9InteractionTests
    {
        private static IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            for (int i = 0; i < 4; i++) yield return null;
        }

        private static Door FindDoor(string side) => GameObject.Find("Door_" + side).GetComponent<Door>();

        private static IEnumerator WaitFor(Func<bool> condition, double limit = 8d)
        {
            double deadline = Time.timeAsDouble + limit;
            while (!condition() && Time.timeAsDouble < deadline) yield return null;
            // The calling test asserts the condition so its finally block also runs on failure.
        }

        [UnityTest]
        public IEnumerator ClosedDoorAutomaticallyStopsAndResumesARealMove()
        {
            yield return LoadSandbox();
            SandboxFixture.IsolatePatrol(false);
            var squad = Object.FindAnyObjectByType<SquadManager>();
            Door door = FindDoor("West");
            Operator op = squad[1];
            Assert.That(op.Agent.Warp(new Vector3(-8f, 0f, -9f)), Is.True);
            int openingEvents = 0;
            void OnNoise(NoiseEvent value)
            {
                if (value.Type == NoiseType.Door && value.Source == op.gameObject)
                {
                    openingEvents++;
                    Assert.That(value.Radius, Is.EqualTo(3f));
                }
            }

            EventBus.NoiseEmitted += OnNoise;
            float capture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 0.04f;
                Assert.That(op.TryMoveTo(new Vector3(-8f, 0f, -3f)), Is.True);
                yield return WaitFor(() => door.IsInUse);
                Assert.That(door.IsInUse, Is.True, "The trigger did not claim the moving agent.");
                double start = Time.timeAsDouble;
                Assert.That(op.Agent.isStopped, Is.True);
                Assert.That(op.transform.position.z, Is.LessThan(-6.3f));
                yield return WaitFor(() => door.State == DoorState.Open);
                Assert.That(door.State, Is.EqualTo(DoorState.Open));
                Assert.That(Time.timeAsDouble - start, Is.EqualTo(1.5d).Within(0.08d));
                yield return WaitFor(() => op.WaypointCount == 0);
                Assert.That(op.transform.position.z, Is.GreaterThan(-3.25f));
                Assert.That(openingEvents, Is.EqualTo(1));
            }
            finally
            {
                Time.captureDeltaTime = capture;
                EventBus.NoiseEmitted -= OnNoise;
            }
        }

        [UnityTest]
        public IEnumerator FastClickShowsProgressFreezesOnPauseAndHoldReleasesDoor()
        {
            yield return LoadSandbox();
            SandboxFixture.IsolatePatrol(false);
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var router = Object.FindAnyObjectByType<SquadInputController>();
            Operator bravo = squad[1], alpha = squad[0];
            Door door = FindDoor("West");
            Assert.That(door.TryGetApproach(new Vector3(-8f, 0f, -9f), out Vector3 approach), Is.True);
            Assert.That(bravo.Agent.Warp(approach), Is.True);
            Physics.SyncTransforms();

            GameObject bravoObject = bravo.gameObject;
            InteractionPhase bravoPhase = default;
            InteractionFailure bravoFailure = default, alphaFailure = default;
            int doorNoise = 0;
            double beganAt = -1d, completedAt = -1d;
            void OnInteraction(OperatorInteractionEvent value)
            {
                if (value.OperatorId == 0) { alphaFailure = value.Failure; return; }
                if (value.OperatorId != 1) return;
                bravoPhase = value.Phase;
                bravoFailure = value.Failure;
                if (value.Phase == InteractionPhase.Started) beganAt = Time.timeAsDouble;
                if (value.Phase == InteractionPhase.Completed) completedAt = Time.timeAsDouble;
            }
            void OnNoise(NoiseEvent value)
            {
                if (value.Type == NoiseType.Door && value.Source == bravoObject)
                {
                    Assert.That(value.Radius, Is.EqualTo(8f));
                    doorNoise++;
                }
            }

            EventBus.OperatorInteracted += OnInteraction;
            EventBus.NoiseEmitted += OnNoise;
            float capture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 0.04f;
                squad.SelectSingle(1);
                Vector3 screen = squad.ViewCamera.WorldToScreenPoint(door.transform.position + Vector3.up);
                router.ProcessFrame(new SquadInputFrame(screen, move: true, additive: true, interaction: InteractionMode.Fast), false);
                Assert.That(bravo.WaypointCount, Is.EqualTo(1));
                yield return WaitFor(() => bravoPhase == InteractionPhase.Progress);
                Assert.That(bravoPhase, Is.EqualTo(InteractionPhase.Progress), $"The click left Bravo at {bravoPhase}, {bravoFailure}.");
                Assert.That(GameObject.Find("InteractionProgress_D9"), Is.Not.Null);
                squad.Pause.SetPaused(true);
                double frozen = Time.timeAsDouble;
                for (int i = 0; i < 8; i++) yield return null;
                Assert.That(Time.timeAsDouble, Is.EqualTo(frozen));
                Assert.That(door.State, Is.EqualTo(DoorState.Closed));
                bravo.HoldPosition();
                Assert.That(bravoPhase, Is.EqualTo(InteractionPhase.Cancelled));
                Assert.That(GameObject.Find("InteractionProgress_D9"), Is.Null);
                Assert.That(door.IsInUse, Is.False);
                Assert.That(doorNoise, Is.Zero);
                squad.Pause.SetPaused(false);

                Assert.That(alpha.Agent.Warp(approach + Vector3.right * 0.8f), Is.True);
                Assert.That(bravo.TryInteract(door, mode: InteractionMode.Fast), Is.True);
                yield return WaitFor(() => bravoPhase == InteractionPhase.Progress);
                Assert.That(bravoPhase, Is.EqualTo(InteractionPhase.Progress));
                Assert.That(alpha.TryInteract(door), Is.True);
                yield return WaitFor(() => door.State == DoorState.Open);
                Assert.That(door.State, Is.EqualTo(DoorState.Open));
                Assert.That(alphaFailure, Is.EqualTo(InteractionFailure.Busy));
                Assert.That(completedAt - beganAt, Is.EqualTo(0.6d).Within(0.08d));
                Assert.That(doorNoise, Is.EqualTo(1));
            }
            finally
            {
                squad.Pause.SetPaused(false);
                Time.captureDeltaTime = capture;
                EventBus.OperatorInteracted -= OnInteraction;
                EventBus.NoiseEmitted -= OnNoise;
            }
        }

        [UnityTest]
        public IEnumerator LockpickRemovesCarvingOnBothAgentTypesAndKeycardRequiresPickup()
        {
            yield return LoadSandbox();
            var guard = Object.FindAnyObjectByType<GuardController>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            SandboxFixture.IsolatePatrol(false);
            Door door = FindDoor("Service");
            Operator bravo = squad[1], alpha = squad[0];
            var filters = new[]
            {
                new NavMeshQueryFilter { agentTypeID = bravo.Agent.agentTypeID, areaMask = NavMesh.AllAreas },
                new NavMeshQueryFilter { agentTypeID = guard.Agent.agentTypeID, areaMask = NavMesh.AllAreas }
            };
            Vector3 south = door.transform.position + Vector3.back * 1.2f;
            Vector3 north = door.transform.position + Vector3.forward * 1.2f;
            foreach (NavMeshQueryFilter filter in filters)
                Assert.That(NavMesh.Raycast(south, north, out _, filter), Is.True);
            Assert.That(bravo.Agent.Warp(south), Is.True);
            Assert.That(bravo.TryInteract(door, mode: InteractionMode.Keycard), Is.False);
            Assert.That(door.GetDuration(alpha, InteractionMode.Lockpick), Is.EqualTo(5f));

            double started = -1d, completed = -1d;
            int events = 0;
            void OnInteraction(OperatorInteractionEvent value)
            {
                if (value.OperatorId != 1) return;
                if (value.Phase == InteractionPhase.Started) started = Time.timeAsDouble;
                if (value.Phase == InteractionPhase.Completed) completed = Time.timeAsDouble;
            }
            void OnNoise(NoiseEvent value)
            {
                if (value.Type == NoiseType.Door && value.Source == bravo.gameObject)
                {
                    Assert.That(value.Radius, Is.EqualTo(2f));
                    events++;
                }
            }

            EventBus.OperatorInteracted += OnInteraction;
            EventBus.NoiseEmitted += OnNoise;
            float capture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 0.04f;
                Assert.That(bravo.TryInteract(door, mode: InteractionMode.Lockpick), Is.True);
                yield return WaitFor(() => door.State == DoorState.Closed);
                Assert.That(door.State, Is.EqualTo(DoorState.Closed));
                Assert.That(completed - started, Is.EqualTo(2.5d).Within(0.08d));
                Assert.That(events, Is.EqualTo(1));
                Assert.That(door.GetComponent<NavMeshObstacle>().enabled, Is.False);
                for (int i = 0; i < 4; i++) yield return null;
                foreach (NavMeshQueryFilter filter in filters)
                    Assert.That(NavMesh.Raycast(south, north, out _, filter), Is.False);
            }
            finally
            {
                Time.captureDeltaTime = capture;
                EventBus.OperatorInteracted -= OnInteraction;
                EventBus.NoiseEmitted -= OnNoise;
            }

            yield return LoadSandbox();
            SandboxFixture.IsolatePatrol(false);
            door = FindDoor("Service");
            alpha = Object.FindAnyObjectByType<SquadManager>()[0];
            var card = Object.FindAnyObjectByType<AccessCard>();
            Assert.That(alpha.Agent.Warp(card.ApproachPosition), Is.True);
            Assert.That(alpha.TryInteract(card), Is.True);
            yield return WaitFor(() => alpha.HasAccessCard);
            Assert.That(card.IsCollected, Is.True);
            Assert.That(alpha.Agent.Warp(north), Is.True);
            Assert.That(alpha.TryInteract(door, mode: InteractionMode.Keycard), Is.True);
            yield return WaitFor(() => door.State == DoorState.Closed);
            Assert.That(door.State, Is.EqualTo(DoorState.Closed));
            Assert.That(alpha.HasAccessCard, Is.True);
        }

        [UnityTest]
        public IEnumerator BreachStunsOnlyTheFarSideWithRoleSpecificRadiusAndDuration()
        {
            yield return CheckBreach(0, 4f, 2f, 3.5f);
            yield return CheckBreach(1, 3f, 1.5f, 2.5f);
        }

        private static IEnumerator CheckBreach(int slot, float radius, float seconds, float depth)
        {
            yield return LoadSandbox();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            GuardController west = GameObject.Find("GuardPatrol_Day5").GetComponentInChildren<GuardController>();
            GuardController near = GameObject.Find("Guard_East").GetComponent<GuardController>();
            GuardController far = GameObject.Find("Guard_North").GetComponent<GuardController>();
            var route = typeof(GuardController).GetField("route", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (GuardController guard in new[] { west, near, far }) route.SetValue(guard, null);
            Door door = FindDoor("Service");
            Operator op = squad[slot];
            Vector3 threshold = door.transform.position;
            Assert.That(op.Agent.Warp(threshold + Vector3.back * 1.2f), Is.True);
            Assert.That(west.Agent.Warp(threshold + new Vector3(0.3f, 0f, -1.8f)), Is.True);
            Assert.That(near.Agent.Warp(threshold + Vector3.forward * depth), Is.True);
            Assert.That(far.Agent.Warp(threshold + Vector3.forward * (radius + 0.4f)), Is.True);
            foreach (GuardController guard in new[] { west, near, far })
            {
                guard.transform.rotation = Quaternion.identity;
                guard.Agent.ResetPath();
            }
            Physics.SyncTransforms();
            double effectAt = -1d;
            int noises = 0;
            void OnBreach(DoorBreachEvent value)
            {
                effectAt = Time.timeAsDouble;
                Assert.That(value.Radius, Is.EqualTo(radius));
                Assert.That(value.StunSeconds, Is.EqualTo(seconds));
            }
            void OnNoise(NoiseEvent value)
            {
                if (value.Type == NoiseType.Breach)
                {
                    Assert.That(value.Radius, Is.EqualTo(25f));
                    noises++;
                }
            }

            EventBus.DoorBreached += OnBreach;
            EventBus.NoiseEmitted += OnNoise;
            float capture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 0.04f;
                double queued = Time.timeAsDouble;
                Assert.That(op.TryInteract(door, mode: InteractionMode.Breach), Is.True);
                yield return WaitFor(() => door.State == DoorState.Open);
                Assert.That(door.State, Is.EqualTo(DoorState.Open));
                Assert.That(effectAt - queued, Is.EqualTo(0.8d).Within(0.09d));
                Assert.That(near.IsStunned, Is.True);
                Assert.That(near.State, Is.EqualTo(GuardState.Suspicion));
                Assert.That(west.IsStunned, Is.False);
                Assert.That(far.IsStunned, Is.False);
                Assert.That(noises, Is.EqualTo(1));
                Assert.That(Object.FindAnyObjectByType<BlackoutProtocol.Stealth.AlertManager>().Level,
                    Is.EqualTo(AlertLevel.Search));
                yield return WaitFor(() => !near.IsStunned);
                Assert.That(near.IsStunned, Is.False);
                Assert.That(Time.timeAsDouble - effectAt, Is.EqualTo(seconds).Within(0.08d));
            }
            finally
            {
                Time.captureDeltaTime = capture;
                EventBus.DoorBreached -= OnBreach;
                EventBus.NoiseEmitted -= OnNoise;
            }
        }

        [UnityTest]
        public IEnumerator TakedownChecksAngleReachAndRevalidationThenRegistersOneBody()
        {
            yield return LoadSandbox();
            SandboxFixture.IsolatePatrol(true);
            GuardController guard = Object.FindAnyObjectByType<GuardController>();
            var route = typeof(GuardController).GetField("route", BindingFlags.Instance | BindingFlags.NonPublic);
            route.SetValue(guard, null);
            var target = guard.GetComponent<TakedownTarget>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            Operator bravo = squad[1], alpha = squad[0];
            Vector3 center = new Vector3(0f, 0f, 6f);
            Assert.That(guard.Agent.Warp(center), Is.True);
            guard.Agent.ResetPath();
            guard.transform.rotation = Quaternion.identity;
            Vector3 limit = center + new Vector3(Mathf.Sqrt(0.75f), 0f, -0.5f) * 1.5f;
            Assert.That(target.CanPlanFrom(limit), Is.True);
            Assert.That(bravo.Agent.Warp(limit), Is.True);
            Assert.That(target.IsInReach(bravo, default), Is.True);
            Assert.That(bravo.Agent.Warp(center + Vector3.back * 1.51f), Is.True);
            Assert.That(target.IsInReach(bravo, default), Is.False);
            Assert.That(bravo.Agent.Warp(center + Vector3.forward), Is.True);
            Assert.That(bravo.TryInteract(target), Is.False);
            Assert.That(target.GetDuration(alpha), Is.EqualTo(1.2f));

            int takedowns = 0, bodies = 0;
            double started = -1d, completed = -1d;
            void OnInteraction(OperatorInteractionEvent value)
            {
                if (value.OperatorId != 1) return;
                if (value.Phase == InteractionPhase.Started) started = Time.timeAsDouble;
                if (value.Phase == InteractionPhase.Completed) completed = Time.timeAsDouble;
            }
            void OnNoise(NoiseEvent value)
            {
                if (value.Type == NoiseType.Takedown) { Assert.That(value.Radius, Is.EqualTo(3f)); takedowns++; }
                if (value.Type == NoiseType.Body) { Assert.That(value.Radius, Is.EqualTo(6f)); bodies++; }
            }

            EventBus.OperatorInteracted += OnInteraction;
            EventBus.NoiseEmitted += OnNoise;
            float capture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 0.04f;
                Assert.That(bravo.Agent.Warp(center + Vector3.back * 1.3f), Is.True);
                Assert.That(bravo.TryInteract(target), Is.True);
                yield return WaitFor(() => started >= 0d);
                Assert.That(started, Is.GreaterThanOrEqualTo(0d));
                guard.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                yield return WaitFor(() => bravo.WaypointCount == 0);
                Assert.That(guard.IsNeutralized, Is.False);
                Assert.That(takedowns, Is.Zero);

                guard.transform.rotation = Quaternion.identity;
                Assert.That(bravo.Agent.Warp(center + Vector3.back * 0.95f), Is.True);
                target.IsInReach(bravo, default);
                long before = GC.GetAllocatedBytesForCurrentThread();
                bool valid = true;
                for (int i = 0; i < 1000; i++) valid &= target.IsInReach(bravo, default);
                Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
                Assert.That(valid, Is.True);

                Assert.That(bravo.TryInteract(target), Is.True);
                yield return WaitFor(() => guard.IsNeutralized);
                Assert.That(guard.IsNeutralized, Is.True);
                Assert.That(completed - started, Is.EqualTo(0.8d).Within(0.08d));
                Assert.That(guard.Agent.enabled, Is.False);
                Assert.That(BodyRegistry.Count, Is.EqualTo(1));
                Assert.That(BodyRegistry.GetBody(0), Is.SameAs(guard));
                Assert.That(takedowns, Is.EqualTo(1));
                Assert.That(bodies, Is.EqualTo(1));
                Assert.That(bravo.TryInteract(target), Is.False);
            }
            finally
            {
                Time.captureDeltaTime = capture;
                EventBus.OperatorInteracted -= OnInteraction;
                EventBus.NoiseEmitted -= OnNoise;
            }
        }
    }
}
