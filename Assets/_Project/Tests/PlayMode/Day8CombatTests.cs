using System;
using System.Collections;
using System.Reflection;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day8CombatTests
    {
        private static IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ContactCalloutDistinguishesTwentyFiveMetersFromConvergence()
        {
            yield return LoadSandbox();
            var west = GameObject.Find("GuardPatrol_Day5").GetComponentInChildren<GuardController>();
            var near = GameObject.Find("Guard_East").GetComponent<GuardController>();
            var far = GameObject.Find("Guard_North").GetComponent<GuardController>();
            var target = Object.FindAnyObjectByType<SquadManager>()[1];
            Assert.That(west.Agent.Warp(new Vector3(-17f, 0f, 0f)), Is.True);
            Assert.That(near.Agent.Warp(new Vector3(7.2f, 0f, 0f)), Is.True);
            Assert.That(far.Agent.Warp(new Vector3(11f, 0f, 0f)), Is.True);
            EventBus.Publish(new GuardContactEvent(west.gameObject, target.gameObject, target.transform.position, true));
            EventBus.Publish(new GuardCalloutEvent(west.gameObject, target.gameObject, west.transform.position, target.transform.position));
            Assert.That(near.State, Is.EqualTo(GuardState.Combat));
            Assert.That(far.State, Is.EqualTo(GuardState.Search));
            Assert.That(Object.FindAnyObjectByType<AlertManager>().Level, Is.EqualTo(AlertLevel.Combat));
        }

        [UnityTest]
        public IEnumerator AlertDecaysInThreeStepsAndAlarmLocksLevelThree()
        {
            yield return LoadSandbox();
            SandboxFixture.IsolatePatrol(false);
            AlertManager alert = Object.FindAnyObjectByType<AlertManager>();
            var advance = (Action<double>)typeof(AlertManager).GetMethod("Advance", BindingFlags.Instance | BindingFlags.NonPublic)
                .CreateDelegate(typeof(Action<double>), alert);
            var squad = Object.FindAnyObjectByType<SquadManager>();
            double start = Time.timeAsDouble;
            EventBus.Publish(new GuardContactEvent(null, squad[0].gameObject, Vector3.zero, true));
            advance(start + 44.9);
            Assert.That(alert.Level, Is.EqualTo(AlertLevel.Combat));
            advance(start + 45.1);
            Assert.That(alert.Level, Is.EqualTo(AlertLevel.Search));
            advance(start + 105);
            Assert.That(alert.Level, Is.EqualTo(AlertLevel.Search));
            advance(start + 105.2);
            Assert.That(alert.Level, Is.EqualTo(AlertLevel.Suspicion));
            advance(start + 135.3);
            Assert.That(alert.Level, Is.EqualTo(AlertLevel.Infiltration));
            EventBus.Publish(new AlertStimulus(AlertCause.CameraContact, Vector3.zero));
            Assert.That(alert.Level, Is.EqualTo(AlertLevel.Search));
            EventBus.Publish(new AlertStimulus(AlertCause.Alarm, Vector3.zero));
            advance(start + 1000d);
            Assert.That(alert.IsLocked, Is.True);
            Assert.That(alert.Level, Is.EqualTo(AlertLevel.Combat));
            EventBus.RequestDebugOverlayToggle();
            Assert.That(GameObject.Find("M2DebugPanel"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator GuardReservesReachableCoverWithAFiringLane()
        {
            yield return LoadSandbox();
            SandboxFixture.IsolatePatrol(true);
            var guard = Object.FindAnyObjectByType<GuardController>();
            var target = Object.FindAnyObjectByType<SquadManager>()[1];
            Assert.That(guard.Agent.Warp(new Vector3(12f, 0f, 8f)), Is.True);
            Assert.That(target.Agent.Warp(new Vector3(12f, 0f, 12f)), Is.True);
            guard.transform.rotation = Quaternion.identity;
            Physics.SyncTransforms();
            EventBus.Publish(new DetectionChangedEvent(guard.gameObject, target.gameObject, 100f,
                DetectionStage.Suspicious, DetectionStage.Confirmed, true, default));
            yield return null;
            bool reserved = false;
            for (int i = 0; i < CoverPoint.Count; i++)
                reserved |= !CoverPoint.At(i).IsAvailable(null);
            Assert.That(reserved, Is.True);
            guard.enabled = false;
            for (int i = 0; i < CoverPoint.Count; i++)
                Assert.That(CoverPoint.At(i).IsAvailable(null), Is.True);
        }

        [UnityTest]
        public IEnumerator GuardFireRespectsReactionCadenceWallsAndSquadDefeat()
        {
            yield return LoadSandbox();
            SandboxFixture.IsolatePatrol(true);
            var guard = Object.FindAnyObjectByType<GuardController>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var target = squad[1];
            target.Vitality.Configure(100f, 0f);
            Assert.That(guard.Agent.Warp(new Vector3(0f, 0f, 1f)), Is.True);
            Assert.That(target.Agent.Warp(new Vector3(0f, 0f, 5f)), Is.True);
            guard.transform.rotation = Quaternion.identity;
            var wall = new GameObject("Test ballistic wall").AddComponent<BoxCollider>();
            wall.gameObject.layer = 8;
            wall.transform.position = new Vector3(0f, 1f, 3f);
            wall.size = new Vector3(2f, 2f, 0.2f);
            Physics.SyncTransforms();
            var gun = guard.GetComponent<GuardHitscan>();
            double now = Time.timeAsDouble;
            gun.BeginContact(now, false);
            gun.TryFire(now + 1d, guard.Vision.EyePosition, target.SamplePoints[1].position, target.Vitality, 1);
            Assert.That(target.Vitality.Remaining, Is.EqualTo(100f));
            wall.enabled = false;
            Physics.SyncTransforms();

            int hits = 0;
            double first = 0d, last = 0d;
            void Observe(DamageEvent value)
            {
                if (value.Source != guard.gameObject || value.Target != target.gameObject) return;
                if (hits++ == 0) first = Time.timeAsDouble;
                last = Time.timeAsDouble;
            }
            EventBus.DamageApplied += Observe;
            float previousCapture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                double confirmed = Time.timeAsDouble;
                EventBus.Publish(new DetectionChangedEvent(guard.gameObject, target.gameObject, 100f,
                    DetectionStage.Suspicious, DetectionStage.Confirmed, true, default));
                float deadline = Time.realtimeSinceStartup + 5f;
                while (target.Vitality.IsAlive && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(hits, Is.EqualTo(5));
                Assert.That(first - confirmed, Is.InRange(0.599d, 0.63d));
                Assert.That(last - first, Is.EqualTo(0.30d).Within(0.045d));
                Assert.That(squad.IsDefeated, Is.False);
                squad[0].Vitality.ApplyDamage(999f, null, false);
                squad[2].Vitality.ApplyDamage(999f, null, false);
                Assert.That(squad.IsDefeated, Is.True);
                Assert.That(GameObject.Find("SquadDefeated"), Is.Not.Null);
                Assert.That(Time.timeScale, Is.Zero);
            }
            finally
            {
                Time.captureDeltaTime = previousCapture;
                EventBus.DamageApplied -= Observe;
                squad.Pause.SetPaused(false);
                Object.Destroy(wall.gameObject);
            }
        }
    }
}
