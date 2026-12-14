using System;
using System.Collections;
using BlackoutProtocol.AI;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Interaction;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day10SystemsTests
    {
        private static IEnumerator LoadSandbox(bool keepWest = false, bool keepSecurity = false)
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            SandboxFixture.IsolatePatrol(keepWest, keepSecurity);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WeaponDataAndLiveHitscanMatchAllSixIdealTtks()
        {
            yield return LoadSandbox();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var standardTimes = new[] { 0.30d, 0.45d, 0.18d };
            var heavyTimes = new[] { 0.45d, 0.75d, 0.37d };
            var standardHits = new[] { 5, 4, 3 };
            var heavyHits = new[] { 7, 6, 5 };
            var target = Dummy(new Vector3(0f, 0f, 4f));
            Vector3 origin = new Vector3(0f, 1.15f, 0f);
            for (int i = 0; i < squad.Count; i++)
            {
                WeaponController weapon = squad[i].Weapon;
                Assert.That(weapon.Magazine, Is.EqualTo(weapon.Data.MagazineSize));
                Assert.That(weapon.Reserve, Is.EqualTo(weapon.Data.StartingReserve));
                Assert.That(weapon.Data.DamageAt(weapon.Data.EffectiveRange), Is.EqualTo(weapon.Data.Damage));
                Assert.That(weapon.Data.DamageAt(weapon.MaxRange), Is.EqualTo(weapon.Data.Damage * 0.5f));
                Assert.That(weapon.Data.DamageAt(weapon.MaxRange + 0.01f), Is.Zero);
                VerifyTtk(weapon, target, origin, 10d, false, standardTimes[i], standardHits[i]);
                VerifyTtk(weapon, target, origin, 20d, true, heavyTimes[i], heavyHits[i]);
                Assert.That(weapon.RequestReload(30d), Is.True);
                int before = weapon.Magazine;
                weapon.Tick(30d + weapon.Data.ReloadSeconds - 0.01d);
                Assert.That(weapon.Magazine, Is.EqualTo(before));
                weapon.Tick(30d + weapon.Data.ReloadSeconds);
                Assert.That(weapon.Magazine, Is.EqualTo(weapon.Data.MagazineSize));
                Assert.That(weapon.Reserve, Is.EqualTo(weapon.Data.StartingReserve - standardHits[i] - heavyHits[i]));
            }

            target.Configure(100f, 0f);
            WeaponController pistol = squad[1].Weapon;
            Vector3 aim = target.AimPoint;
            Assert.That(pistol.HasLane(origin, aim, target), Is.True);
            long beforeBytes = GC.GetAllocatedBytesForCurrentThread();
            bool clear = true;
            for (int i = 0; i < 1000; i++) clear &= pistol.HasLane(origin, aim, target);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - beforeBytes, Is.Zero);
            Assert.That(clear, Is.True);

            var wall = new GameObject("Shot wall").AddComponent<BoxCollider>();
            wall.gameObject.layer = 8;
            wall.transform.position = new Vector3(0f, 1f, 2f);
            wall.size = new Vector3(2f, 2f, 0.2f);
            Physics.SyncTransforms();
            Assert.That(pistol.TryFire(40d, origin, aim, target, 0f), Is.False);
            Assert.That(target.Remaining, Is.EqualTo(100f));
        }

        [UnityTest]
        public IEnumerator CoverOrderReservesThenFocusFirePeeksAndDepartureReleases()
        {
            yield return LoadSandbox(keepSecurity: true);
            var squad = Object.FindAnyObjectByType<SquadManager>();
            Operator op = squad[1];
            CoverPoint low = null, high = null;
            for (int i = 0; i < CoverPoint.Count; i++)
            {
                CoverPoint point = CoverPoint.At(i);
                if (point.Height == CoverHeight.Low && point.Position.x < 12f && point.Position.z < 10f) low = point;
                if (point.Height == CoverHeight.High && point.Position.x < 12f) high = point;
            }
            Assert.That(low, Is.Not.Null);
            Assert.That(high, Is.Not.Null);
            Assert.That(op.Agent.Warp(low.Position + Vector3.back * 0.65f), Is.True);
            Assert.That(op.TryTakeCover(low), Is.True);
            yield return Until(() => op.OccupiedCover == low, 4d);
            Assert.That(op.OccupiedCover, Is.SameAs(low));
            Assert.That(op.Stance, Is.EqualTo(OperatorStance.Crouch));
            Assert.That(squad[0].TryTakeCover(low), Is.False);
            Assert.That(op.TryTakeCover(high), Is.True);
            yield return Until(() => op.OccupiedCover == high, 8d);
            Assert.That(op.OccupiedCover, Is.SameAs(high));
            Assert.That(low.IsAvailable(squad[0]), Is.True);
            Assert.That(op.Stance, Is.EqualTo(OperatorStance.Stand));

            Health target = Dummy(new Vector3(9f, 0f, 16.5f));
            target.Configure(200f, 0f);
            int ammo = op.Weapon.Magazine;
            squad.Pause.SetPaused(true);
            try
            {
                Assert.That(op.FireAtWill, Is.False);
                Assert.That(op.TryFocusFire(target, enqueue: true), Is.True);
                yield return null;
                Assert.That(op.Weapon.Magazine, Is.EqualTo(ammo));
            }
            finally { squad.Pause.SetPaused(false); }
            yield return Until(() => op.IsPeeking, 3d);
            Assert.That(op.IsPeeking, Is.True);
            Assert.That(op.Weapon.Magazine, Is.LessThan(ammo));
            Assert.That(op.TryMoveTo(high.Position + Vector3.back), Is.True);
            yield return null;
            yield return null;
            Assert.That(op.IsPeeking, Is.False);
            Assert.That(high.IsAvailable(squad[0]), Is.True);
        }

        [UnityTest]
        public IEnumerator CameraUsesLiveMeterAndCharliePermanentlyHacksItsNetwork()
        {
            yield return LoadSandbox(keepSecurity: true);
            var camera = Object.FindAnyObjectByType<SecurityCamera>();
            var alert = Object.FindAnyObjectByType<AlertManager>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var terminal = GameObject.Find("CameraTerminal").GetComponent<SecurityTerminal>();
            Assert.That(terminal.GetDuration(squad[0]), Is.EqualTo(8f));
            Assert.That(terminal.GetDuration(squad[2]), Is.EqualTo(4f));
            var target = new GameObject("Camera calibration target");
            target.layer = 9;
            target.transform.position = camera.transform.position + Vector3.right * 3.5f;
            target.AddComponent<CapsuleCollider>().center = Vector3.up * 0.9f;
            target.AddComponent<Day10CameraTarget>().Initialize();
            Physics.SyncTransforms();

            float previousCapture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 40f;
                var vision = camera.GetComponent<VisionSensor>();
                var probe = target.GetComponent<Day10CameraTarget>();
                double deadline = Time.timeAsDouble + 10d;
                bool sawTarget = false;
                while (alert.Level != AlertLevel.Search && Time.timeAsDouble < deadline)
                {
                    if (vision.TryGetObservation(probe, out VisionObservation sample) && sample.Exposure > 0f)
                    {
                        sawTarget = true;
                        Assert.That(sample.Zone, Is.EqualTo(VisionZone.SecurityCamera));
                    }
                    yield return null;
                }
                Assert.That(sawTarget, Is.True);
                Assert.That(alert.Level, Is.EqualTo(AlertLevel.Search));
                Assert.That(camera.LastContact, Is.EqualTo(target.transform.position));
                Assert.That(camera.GetComponent<DetectionMeter>().Presentation.Value, Is.EqualTo(100f));

                Operator charlie = squad[2];
                Assert.That(charlie.Agent.Warp(terminal.ApproachPosition), Is.True);
                Assert.That(charlie.TryInteract(terminal), Is.True);
                yield return Until(() => camera.IsShutdown, 5d);
                Assert.That(camera.IsShutdown, Is.True);
                Assert.That(vision.enabled, Is.False);
                Assert.That(terminal.CanInteract(charlie), Is.False);
            }
            finally { Time.captureDeltaTime = previousCapture; }
        }

        [UnityTest]
        public IEnumerator CombatGuardTravelsToAlarmAndSabotagePreventsActivation()
        {
            yield return LoadSandbox(true, true);
            var guard = Object.FindAnyObjectByType<GuardController>();
            var alarm = Object.FindAnyObjectByType<AlarmDevice>();
            var alert = Object.FindAnyObjectByType<AlertManager>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            Operator target = squad[0];
            guard.GetComponent<WeaponController>().enabled = false;
            Assert.That(guard.Agent.Warp(alarm.ApproachPosition + Vector3.forward * 3f), Is.True);
            Assert.That(target.Agent.Warp(alarm.ApproachPosition + Vector3.forward * 7f), Is.True);
            guard.transform.rotation = Quaternion.identity;
            Physics.SyncTransforms();

            float previousCapture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 40f;
                EventBus.Publish(new DetectionChangedEvent(guard.gameObject, target.gameObject, 100f,
                    DetectionStage.Suspicious, DetectionStage.Confirmed, true, default));
                Assert.That(guard.State, Is.EqualTo(GuardState.Combat));
                Assert.That(alert.IsLocked, Is.False);
                yield return Until(() => alarm.IsActivated, 7d);
                Assert.That(alarm.IsActivated, Is.True);
                Assert.That(alert.IsLocked, Is.True);
                Assert.That(alert.Level, Is.EqualTo(AlertLevel.Combat));
            }
            finally { Time.captureDeltaTime = previousCapture; }

            yield return LoadSandbox(false, true);
            alarm = Object.FindAnyObjectByType<AlarmDevice>();
            alert = Object.FindAnyObjectByType<AlertManager>();
            Operator op = Object.FindAnyObjectByType<SquadManager>()[2];
            var panel = alarm.GetComponent<SecurityTerminal>();
            try
            {
                Time.captureDeltaTime = 1f / 40f;
                Assert.That(panel.GetDuration(op), Is.EqualTo(6f));
                Assert.That(op.Agent.Warp(panel.ApproachPosition), Is.True);
                Assert.That(op.TryInteract(panel), Is.True);
                yield return Until(() => alarm.IsDisabled, 7d);
                Assert.That(alarm.IsDisabled, Is.True);
                Assert.That(alarm.TryReserve(op), Is.False);
                Assert.That(alert.IsLocked, Is.False);
            }
            finally { Time.captureDeltaTime = previousCapture; }
        }

        [UnityTest]
        public IEnumerator InputTogglesFireRuleAndReloadWithSelfDefenseInHoldFire()
        {
            yield return LoadSandbox();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var router = Object.FindAnyObjectByType<SquadInputController>();
            Operator op = squad[1];
            squad.SelectSingle(1);
            Assert.That(op.Agent.Warp(new Vector3(0f, 0f, 1f)), Is.True);
            Health enemy = Dummy(new Vector3(0f, 0f, 5f));
            enemy.Configure(600f, 0f);
            int initial = op.Weapon.Magazine;
            for (int i = 0; i < 12; i++) yield return null;
            Assert.That(op.Weapon.Magazine, Is.EqualTo(initial));

            router.ProcessFrame(new SquadInputFrame(default, fireRule: true), false);
            Assert.That(op.FireAtWill, Is.True);
            yield return Until(() => op.Weapon.Magazine < initial, 2d);
            Assert.That(op.Weapon.Magazine, Is.LessThan(initial));
            router.ProcessFrame(new SquadInputFrame(default, fireRule: true), false);
            Assert.That(op.FireAtWill, Is.False);
            int beforeDefense = op.Weapon.Magazine;
            op.Vitality.ApplyDamage(1f, enemy.gameObject);
            yield return Until(() => op.Weapon.Magazine < beforeDefense, 2d);
            Assert.That(op.Weapon.Magazine, Is.LessThan(beforeDefense));

            enemy.MarkDead();
            router.ProcessFrame(new SquadInputFrame(default, reload: true), false);
            yield return Until(() => op.Weapon.IsReloading, 1d);
            Assert.That(op.Weapon.IsReloading, Is.True);
            yield return Until(() => !op.Weapon.IsReloading, 3d);
            Assert.That(op.Weapon.Magazine, Is.EqualTo(initial));
            Assert.That(op.Weapon.Reserve, Is.LessThan(op.Weapon.Data.StartingReserve));

            enemy.Configure(1000f, 0f);
            Vector3 origin = new Vector3(0f, 1.15f, 1f);
            double first = Time.timeAsDouble + 3d;
            for (int i = 0; i < initial; i++)
                Assert.That(op.Weapon.TryFire(first + i * 0.2d, origin, enemy.AimPoint, enemy, 0f), Is.True);
            Assert.That(op.Weapon.Magazine, Is.Zero);
            Assert.That(op.Weapon.IsReloading, Is.True);
        }

        private static IEnumerator Until(Func<bool> condition, double seconds)
        {
            double limit = Time.timeAsDouble + seconds;
            double watchdog = Time.realtimeSinceStartupAsDouble + 50d;
            while (!condition() && Time.timeAsDouble < limit && Time.realtimeSinceStartupAsDouble < watchdog) yield return null;
        }

        private static Health Dummy(Vector3 position)
        {
            var dummy = new GameObject("Ballistic target");
            dummy.layer = 11;
            dummy.transform.position = position;
            var capsule = dummy.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.3f;
            capsule.center = Vector3.up * 0.9f;
            var health = dummy.AddComponent<Health>();
            Physics.SyncTransforms();
            return health;
        }

        private static void VerifyTtk(WeaponController weapon, Health target, Vector3 origin, double start, bool heavy,
            double expected, int expectedHits)
        {
            target.Configure(100f, heavy ? 0.35f : 0f, heavy);
            int ammo = weapon.Magazine;
            double first = -1d, last = -1d;
            for (int step = 0; step <= 240 && target.IsAlive; step++)
            {
                double now = start + step / 240d;
                if (!weapon.TryFire(now, origin, target.AimPoint, target, 0f)) continue;
                if (first < 0d) first = now;
                last = now;
            }
            Assert.That(target.IsAlive, Is.False);
            Assert.That(ammo - weapon.Magazine, Is.EqualTo(expectedHits));
            Assert.That(last - first, Is.EqualTo(expected).Within(expected * 0.15d));
            Debug.Log($"Day 10 {weapon.Data.name} heavy={heavy}: {last - first:F4}s, {expectedHits} hits.");
        }
    }

    public sealed class Day10CameraTarget : MonoBehaviour, IDetectable
    {
        public Transform[] SamplePoints { get; private set; }
        public float[] SampleWeights { get; } = new[] { 0.4f, 0.4f, 0.2f };
        public float CurrentLightLevel => 0.8f;
        public float PostureMotionFactor => 1.6f;
        public void Initialize()
        {
            float[] heights = { 1.7f, 1.2f, 0.3f };
            SamplePoints = new Transform[3];
            for (int i = 0; i < heights.Length; i++)
            {
                var point = new GameObject("Sample").transform;
                point.SetParent(transform, false);
                point.localPosition = Vector3.up * heights[i];
                SamplePoints[i] = point;
            }
        }
    }
}
