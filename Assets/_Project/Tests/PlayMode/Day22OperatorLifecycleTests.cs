using System;
using System.Collections;
using System.Reflection;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day22OperatorLifecycleTests
    {
        private static readonly FieldInfo DamageSubscribers = typeof(EventBus).GetField("DamageApplied", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo Threat = typeof(Operator).GetField("threat", BindingFlags.Instance | BindingFlags.NonPublic);

        private static IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            SandboxFixture.IsolatePatrol(false);
            yield return null;
            yield return null;
        }

        private static int Subscriptions(Operator owner)
        {
            var handlers = (Action<DamageEvent>)DamageSubscribers.GetValue(null);
            int count = 0;
            if (handlers != null)
                foreach (Delegate handler in handlers.GetInvocationList())
                    if (ReferenceEquals(handler.Target, owner)) count++;
            return count;
        }

        [UnityTest]
        public IEnumerator IdleDisableDoesNotAllocateOnCallingThread()
        {
            yield return LoadSandbox();
            Operator op = Object.FindAnyObjectByType<SquadManager>()[0];
            op.enabled = false; op.enabled = true;
            op.enabled = false; op.enabled = true;
            long before = GC.GetAllocatedBytesForCurrentThread();
            op.enabled = false;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(bytes, Is.Zero, "Operator disable allocated while processing a potential lethal shot.");
            Assert.That(op.CanReceiveOrders, Is.False);
            Assert.That(op.WaypointCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator DisabledOperatorIgnoresDamageAndReenableTracksAttackerExactlyOnce()
        {
            yield return LoadSandbox();
            Operator op = Object.FindAnyObjectByType<SquadManager>()[1];
            var source = new GameObject("D22 hostile") { layer = 11 };
            Health attacker = source.AddComponent<Health>();
            try
            {
                var damage = new DamageEvent(op.gameObject, source, 1f, op.Vitality.Remaining);
                for (int cycle = 0; cycle < 4; cycle++)
                {
                    op.enabled = false;
                    EventBus.Publish(damage);
                    Assert.That(Threat.GetValue(op), Is.Null);
                    op.enabled = true;
                    Assert.That(Subscriptions(op), Is.EqualTo(1));
                    EventBus.Publish(damage);
                    Assert.That(Threat.GetValue(op), Is.SameAs(attacker));
                }
            }
            finally { Object.Destroy(source); }
        }

        [UnityTest]
        public IEnumerator LethalDamageCancelsPlanAndStopsOperatorBeforePublishingDamage()
        {
            yield return LoadSandbox();
            Operator op = Object.FindAnyObjectByType<SquadManager>()[0];
            Assert.That(op.TryMoveTo(new Vector3(-1.4f, op.transform.position.y, 2f)), Is.True);
            Assert.That(op.WaypointCount, Is.GreaterThan(0));
            bool observed = false;
            Action<DamageEvent> check = damage =>
            {
                if (damage.Target != op.gameObject) return;
                observed = true;
                Assert.That(op.enabled, Is.False);
                Assert.That(op.Agent.enabled, Is.False);
                Assert.That(op.WaypointCount, Is.Zero);
                Assert.That(op.CanReceiveOrders, Is.False);
            };
            EventBus.DamageApplied += check;
            try
            {
                Assert.That(op.Vitality.ApplyDamage(10000f, null, false), Is.True);
                Assert.That(observed, Is.True);
                Assert.That(op.Vitality.IsAlive, Is.False);
            }
            finally { EventBus.DamageApplied -= check; }
        }

        [UnityTest]
        public IEnumerator SceneUnloadReleasesSubscriptionsOfDisabledOperators()
        {
            yield return LoadSandbox();
            SquadManager squad = Object.FindAnyObjectByType<SquadManager>();
            Operator[] previous = { squad[0], squad[1], squad[2] };
            foreach (Operator op in previous) op.enabled = false;
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            double deadline = Time.realtimeSinceStartupAsDouble + 20d;
            while (Time.realtimeSinceStartupAsDouble < deadline
                && (GameManager.Instance == null || GameManager.Instance.Scenes.IsLoading || SceneManager.GetActiveScene().name != "01_MainMenu"))
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("01_MainMenu"));
            foreach (Operator op in previous) Assert.That(Subscriptions(op), Is.Zero, "Destroyed operator retained by EventBus.");
        }
    }
}
