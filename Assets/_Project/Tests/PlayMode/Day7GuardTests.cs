using System;
using System.Collections;
using System.Reflection;
using BlackoutProtocol.AI;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day7GuardTests
    {
        private static IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            SandboxFixture.IsolatePatrol(true);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator PatrolInvestigatesSearchesAndReturnsThirtyTimes()
        {
            yield return LoadSandbox();
            GuardController guard = Object.FindAnyObjectByType<GuardController>();
            DisableOperators();
            Light flashlight = guard.transform.Find("Flashlight").GetComponent<Light>();
            HearingSensor hearing = guard.GetComponent<HearingSensor>();
            Vector3 origin = guard.Route.GetWaypoint(0).Marker.position;
            Vector3 first = origin + new Vector3(2.7f, 0f, 0.8f);
            int transitions = 0;
            void Count(GuardStateChangedEvent value) { if (value.Guard == guard.gameObject) transitions++; }
            EventBus.GuardStateChanged += Count;
            float previousScale = Time.timeScale;
            float previousCapture = Time.captureDeltaTime;
            try
            {
                Time.timeScale = 1f;
                Time.captureDeltaTime = 0.2f;
                for (int cycle = 0; cycle < 30; cycle++)
                {
                    Assert.That(guard.State, Is.EqualTo(GuardState.Patrol), $"cycle {cycle + 1}");
                    Assert.That(guard.Agent.Warp(origin), Is.True);
                    EventBus.Publish(new NoiseEvent(first, 6f, NoiseType.Step, null));
                    Assert.That(guard.State, Is.EqualTo(GuardState.Suspicion));
                    Assert.That(guard.Agent.speed, Is.EqualTo(2f));
                    Assert.That(guard.GetComponentInChildren<DetectionIndicator>().HasThreat, Is.True);
                    yield return new WaitForSeconds(2.6f);
                    Assert.That(Vector3.Distance(guard.transform.position, first), Is.LessThan(Vector3.Distance(origin, first) - 0.2f), $"cycle {cycle + 1}");
                    Assert.That(guard.State, Is.EqualTo(GuardState.Suspicion));

                    EventBus.Publish(new NoiseEvent(first + Vector3.forward, 6f, NoiseType.Step, null));
                    double searchAt = Time.timeAsDouble;
                    Assert.That(guard.State, Is.EqualTo(GuardState.Search));
                    Assert.That(guard.SearchPointCount, Is.InRange(3, 5));
                    Assert.That(flashlight.enabled, Is.True);
                    Assert.That(guard.Vision.RangeMultiplier, Is.EqualTo(1.15f));
                    Assert.That(hearing.RadiusMultiplier, Is.EqualTo(1.2f));
                    Assert.That(guard.Agent.speed, Is.EqualTo(2.5f));
                    if (cycle == 0) AssertSearchTicksAllocateNothing(guard, searchAt);
                    double previousFrame = searchAt;
                    float deadline = Time.realtimeSinceStartup + 30f;
                    while (guard.State == GuardState.Search && Time.timeAsDouble - searchAt < 26d
                        && Time.realtimeSinceStartup < deadline)
                    {
                        previousFrame = Time.timeAsDouble;
                        yield return null;
                    }
                    Assert.That(guard.State, Is.EqualTo(GuardState.Patrol),
                        $"cycle {cycle + 1} after {Time.timeAsDouble - searchAt:F1} s of simulation");
                    Assert.That(previousFrame - searchAt, Is.LessThan(25d));
                    Assert.That(Time.timeAsDouble - searchAt, Is.GreaterThanOrEqualTo(25d));
                    Assert.That(guard.SearchScansCompleted, Is.GreaterThanOrEqualTo(3), $"cycle {cycle + 1}");
                    Assert.That(flashlight.enabled, Is.False);
                    Assert.That(guard.Vision.RangeMultiplier, Is.EqualTo(1.1f));
                    Assert.That(hearing.RadiusMultiplier, Is.EqualTo(1f));
                }
                Assert.That(transitions, Is.EqualTo(90));
                yield return new WaitForSeconds(30.4f);
                Assert.That(guard.Vision.RangeMultiplier, Is.EqualTo(1f));
                Debug.Log("Day 7: completed 30 live NavMesh cycles and 90 state transitions.");
            }
            finally
            {
                Time.captureDeltaTime = previousCapture;
                Time.timeScale = previousScale;
                EventBus.GuardStateChanged -= Count;
            }
        }

        [UnityTest]
        public IEnumerator HearingCountsUniqueWallsCapsAttenuationAndStopsInPause()
        {
            yield return LoadSandbox();
            GuardController guard = Object.FindAnyObjectByType<GuardController>();
            guard.enabled = false;
            guard.GetComponent<HearingSensor>().enabled = true;
            Assert.That(guard.Agent.Warp(Vector3.zero), Is.True);
            DisableOperators();
            var fixture = new GameObject("Acoustic test walls");
            Vector3 sound = new Vector3(0f, 0f, 6f);
            int heard = 0;
            GuardHeardNoiseEvent last = default;
            void Track(GuardHeardNoiseEvent value)
            {
                if (value.Guard != guard.gameObject) return;
                heard++;
                last = value;
            }

            EventBus.GuardHeardNoise += Track;
            try
            {
                EventBus.Publish(new NoiseEvent(sound, 6f, NoiseType.Step, null));
                Assert.That(heard, Is.Zero);
                EventBus.Publish(new NoiseEvent(sound, 6.1f, NoiseType.Step, null));
                Assert.That(heard, Is.EqualTo(1));
                Assert.That(last.Walls, Is.Zero);

                AddWall(fixture.transform, 2f, duplicate: true);
                Physics.SyncTransforms();
                EventBus.Publish(new NoiseEvent(sound, 8.9f, NoiseType.Step, null));
                Assert.That(heard, Is.EqualTo(1));
                EventBus.Publish(new NoiseEvent(sound, 9.1f, NoiseType.Step, null));
                Assert.That(heard, Is.EqualTo(2));
                Assert.That(last.Walls, Is.EqualTo(1));
                Assert.That(last.EffectiveDistance, Is.EqualTo(9f).Within(0.001f));
                Assert.That(last.EffectiveRadius, Is.EqualTo(9.1f));

                AddWall(fixture.transform, 4f, duplicate: false);
                AddWall(fixture.transform, 5f, duplicate: false);
                Physics.SyncTransforms();
                EventBus.Publish(new NoiseEvent(sound, 11.9f, NoiseType.Step, null));
                Assert.That(heard, Is.EqualTo(2));
                var audible = new NoiseEvent(sound, 12.1f, NoiseType.Step, null);
                EventBus.Publish(audible);
                Assert.That(heard, Is.EqualTo(3));
                Assert.That(last.Walls, Is.EqualTo(2));
                Assert.That(last.EffectiveDistance, Is.EqualTo(12f).Within(0.001f));

                for (int i = 0; i < 40; i++) EventBus.Publish(audible);
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 1000; i++) EventBus.Publish(audible);
                Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
                int previouslyHeard = heard;
                var pause = Object.FindAnyObjectByType<TacticalPause>();
                try
                {
                    Assert.That(pause.SetPaused(true), Is.True);
                    EventBus.Publish(audible);
                    Assert.That(heard, Is.EqualTo(previouslyHeard));
                }
                finally { pause.SetPaused(false); }
            }
            finally { EventBus.GuardHeardNoise -= Track; Object.Destroy(fixture); }
        }

        [UnityTest]
        public IEnumerator RealFootstepStartsSuspicionAndNoSecondStimulusReturnsToPatrol()
        {
            yield return LoadSandbox();
            GuardController guard = Object.FindAnyObjectByType<GuardController>();
            SquadManager squad = Object.FindAnyObjectByType<SquadManager>();
            guard.Vision.enabled = false;
            squad[0].gameObject.SetActive(false);
            squad[2].gameObject.SetActive(false);
            Operator bravo = squad[1];
            Assert.That(bravo.Agent.Warp(new Vector3(-16f, 0f, 6.1f)), Is.True);
            yield return null;
            float radius = 0f;
            double started = 0d;
            void RecordNoise(GuardHeardNoiseEvent value)
            {
                if (value.Guard != guard.gameObject || value.Noise.Source != bravo.gameObject) return;
                radius = value.EffectiveRadius;
                started = Time.timeAsDouble;
            }

            EventBus.GuardHeardNoise += RecordNoise;
            float previousScale = Time.timeScale;
            float previousCapture = Time.captureDeltaTime;
            try
            {
                Assert.That(bravo.TryMoveTo(new Vector3(-16f, 0f, 4.3f)), Is.True);
                yield return WaitForState(guard, GuardState.Suspicion, 5f);
                Assert.That(radius, Is.EqualTo(4.2f).Within(0.001f));
                bravo.gameObject.SetActive(false);
                var pause = squad.Pause;
                Vector3 beforePause = guard.transform.position;
                Assert.That(pause.SetPaused(true), Is.True);
                EventBus.Publish(new NoiseEvent(beforePause, 10f, NoiseType.Step, null));
                yield return new WaitForSecondsRealtime(0.25f);
                Assert.That(guard.State, Is.EqualTo(GuardState.Suspicion));
                Assert.That(guard.transform.position, Is.EqualTo(beforePause));
                pause.SetPaused(false);
                Time.captureDeltaTime = 0.1f;
                yield return WaitForState(guard, GuardState.Patrol, 5f);
                Assert.That(Time.timeAsDouble - started, Is.EqualTo(8d).Within(0.35d));
                Assert.That(guard.Vision.RangeMultiplier, Is.EqualTo(1.1f));
            }
            finally
            {
                squad.Pause.SetPaused(false);
                Time.captureDeltaTime = previousCapture;
                Time.timeScale = previousScale;
                EventBus.GuardHeardNoise -= RecordNoise;
            }
        }

        [UnityTest]
        public IEnumerator ConfirmedVisionEntersCombatThenSearchesAfterEightSecondsWithoutContact()
        {
            yield return LoadSandbox();
            GuardController guard = Object.FindAnyObjectByType<GuardController>();
            DisableOperators();
            var target = new GameObject("Combat contact");
            target.layer = 9;
            target.transform.position = guard.Route.GetWaypoint(0).Marker.position + Vector3.right * 4f;
            var collider = target.AddComponent<CapsuleCollider>();
            collider.height = 1.8f;
            collider.center = Vector3.up * 0.9f;
            target.AddComponent<DetectionCalibrationTarget>().Initialize(0.8f, 1.6f, false);
            float previousScale = Time.timeScale;
            GuardTransitionCause cause = default;
            double lastContact = -1d;
            void Record(GuardStateChangedEvent value)
            {
                if (value.Guard == guard.gameObject && value.Current == GuardState.Search) cause = value.Cause;
            }
            void RecordContact(GuardContactEvent value)
            {
                if (value.Guard == guard.gameObject && value.Target == target) lastContact = Time.timeAsDouble;
            }
            EventBus.GuardStateChanged += Record;
            EventBus.GuardContact += RecordContact;
            try
            {
                Physics.SyncTransforms();
                yield return WaitForState(guard, GuardState.Combat, 6f);
                Assert.That(guard.Agent.speed, Is.EqualTo(4f));
                Assert.That(guard.transform.Find("Flashlight").GetComponent<Light>().enabled, Is.True);
                Vector3 lastKnown = target.transform.position;
                target.transform.position = new Vector3(16f, 0f, 16f);
                Physics.SyncTransforms();
                Time.timeScale = 5f;
                Assert.That(lastContact, Is.GreaterThanOrEqualTo(0d));
                double previousFrame = Time.timeAsDouble;
                float deadline = Time.realtimeSinceStartup + 5f;
                while (guard.State == GuardState.Combat && Time.realtimeSinceStartup < deadline)
                {
                    previousFrame = Time.timeAsDouble;
                    yield return null;
                }
                Assert.That(guard.State, Is.EqualTo(GuardState.Search));
                Assert.That(cause, Is.EqualTo(GuardTransitionCause.ContactLost));
                Assert.That(previousFrame - lastContact, Is.LessThan(8d));
                Assert.That(Time.timeAsDouble - lastContact, Is.GreaterThanOrEqualTo(8d));
                Assert.That(guard.LastStimulus, Is.EqualTo(lastKnown));
            }
            finally
            {
                Time.timeScale = previousScale;
                EventBus.GuardStateChanged -= Record;
                EventBus.GuardContact -= RecordContact;
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator NeutralizedGuardStopsAndCanBeFoundAsEvidence()
        {
            yield return LoadSandbox();
            GuardController guard = Object.FindAnyObjectByType<GuardController>();
            DisableOperators();
            GuardController body = Object.Instantiate(guard);
            Assert.That(body.Agent.Warp(guard.transform.position + Vector3.right * 2.5f), Is.True);
            Assert.That(body.Neutralize(), Is.True);
            Assert.That(body.Neutralize(), Is.False);
            Assert.That(body.IsNeutralized, Is.True);
            Assert.That(body.Agent.enabled || body.Vision.enabled || body.GetComponent<HearingSensor>().enabled, Is.False);
            Assert.That(BodyRegistry.Count, Is.EqualTo(1));
            Assert.That(BodyRegistry.GetBody(0), Is.EqualTo(body));
            GuardTransitionCause cause = default;
            void Record(GuardStateChangedEvent value) { if (value.Guard == guard.gameObject) cause = value.Cause; }
            EventBus.GuardStateChanged += Record;
            try
            {
                Physics.SyncTransforms();
                yield return WaitForState(guard, GuardState.Suspicion, 3f);
                Assert.That(cause, Is.EqualTo(GuardTransitionCause.Evidence));
                Object.Destroy(body.gameObject);
                yield return null;
                Assert.That(BodyRegistry.Count, Is.Zero);
            }
            finally
            {
                EventBus.GuardStateChanged -= Record;
                if (body != null) Object.Destroy(body.gameObject);
            }
        }

        private static IEnumerator WaitForState(GuardController guard, GuardState target, float realSeconds)
        {
            float deadline = Time.realtimeSinceStartup + realSeconds;
            while (guard.State != target && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(guard.State, Is.EqualTo(target));
        }

        private static void AssertSearchTicksAllocateNothing(GuardController guard, double now)
        {
            var method = typeof(GuardController).GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic);
            var tick = (Action<float, double>)method.CreateDelegate(typeof(Action<float, double>), guard);
            for (int i = 0; i < 40; i++) tick(0.00001f, now);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) tick(0.00001f, now);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        private static void DisableOperators()
        {
            foreach (Operator op in Object.FindObjectsByType<Operator>(FindObjectsSortMode.None))
                op.gameObject.SetActive(false);
        }

        private static void AddWall(Transform fixture, float z, bool duplicate)
        {
            var wall = new GameObject("Acoustic wall").AddComponent<AcousticObstacle>();
            wall.transform.SetParent(fixture, false);
            AddCollider(wall.transform, z);
            if (duplicate) AddCollider(wall.transform, z + 0.12f);
        }

        private static void AddCollider(Transform parent, float z)
        {
            var collider = new GameObject("Wall collider").AddComponent<BoxCollider>();
            collider.transform.SetParent(parent, false);
            collider.gameObject.layer = 8;
            collider.transform.position = new Vector3(0f, 1f, z);
            collider.size = new Vector3(2f, 2f, 0.08f);
        }
    }
}
