using System;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad.CameraSystem;
using NUnit.Framework;
using UnityEngine;

namespace BlackoutProtocol.Tests
{
    public sealed class Day1Tests
    {
        private TacticalCameraProfile profile;

        [SetUp] public void SetUp() => profile = ScriptableObject.CreateInstance<TacticalCameraProfile>();
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(profile);

        [Test]
        public void CameraRespectsBoundsPitchAndZoomUnderExtremeInput()
        {
            var state = new TacticalCameraState();
            state.Reset(profile);
            for (int i = 0; i < 1000; i++)
                state.Step(profile, new Vector2(1000f, 1000f), new Vector2(10000f, 10000f), 10000f, true, 0.1f);
            Assert.That(state.Pivot.x, Is.InRange(profile.BoundsMin.x, profile.BoundsMax.x));
            Assert.That(state.Pivot.z, Is.InRange(profile.BoundsMin.y, profile.BoundsMax.y));
            Assert.That(state.Pitch, Is.InRange(45f, 70f));
            Assert.That(state.Distance, Is.InRange(profile.MinDistance, profile.MaxDistance));
            Assert.That(state.Yaw, Is.InRange(0f, 360f));
            for (int i = 0; i < 100; i++) state.Step(profile, Vector2.zero, new Vector2(0f,-10000f), -10000f, false, 0.1f);
            Assert.That(state.Pitch, Is.EqualTo(70f).Within(0.001f));
            Assert.That(state.Distance, Is.EqualTo(profile.MaxDistance).Within(0.001f));
        }

        [Test]
        public void CameraPanDoesNotDependMateriallyOnFrameRate()
        {
            var slow = new TacticalCameraState();
            var fast = new TacticalCameraState();
            slow.Reset(profile); fast.Reset(profile);
            for (int i = 0; i < 30; i++) slow.Step(profile, Vector2.up, Vector2.zero, 0f, false, 1f/30f);
            for (int i = 0; i < 144; i++) fast.Step(profile, Vector2.up, Vector2.zero, 0f, false, 1f/144f);
            Assert.That(Vector3.Distance(slow.Pivot, fast.Pivot), Is.LessThan(0.2f));
        }

        [Test]
        public void CameraRejectsInvalidDeltaAndResetClearsPendingMotion()
        {
            var state = new TacticalCameraState(); state.Reset(profile);
            state.Step(profile, Vector2.one, Vector2.one, 10f, true, float.NaN);
            state.Step(profile, Vector2.one, Vector2.one, 10f, true, float.PositiveInfinity);
            state.Step(profile, Vector2.one, Vector2.one, 10f, true, -1f);
            Assert.That(state.Pivot, Is.EqualTo(profile.InitialPivot));
            state.Step(profile, Vector2.one, Vector2.one, 100f, true, 1f);
            state.Reset(profile);
            state.Step(profile, Vector2.zero, Vector2.zero, 0f, false, 1f);
            Assert.That(state.Pivot, Is.EqualTo(profile.InitialPivot));
            Assert.That(state.Distance, Is.EqualTo(profile.InitialDistance));
        }

        [Test]
        public void CameraMathAllocatesNoManagedBytesAfterWarmup()
        {
            var state = new TacticalCameraState(); state.Reset(profile);
            for (int i = 0; i < 100; i++) state.Step(profile, Vector2.up, Vector2.one, 0f, false, 1f/60f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10000; i++) state.Step(profile, Vector2.up, Vector2.one, 0f, false, 1f/60f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero, "This measures only camera state integration, not the full Unity frame.");
        }

        [Test]
        public void CameraProfileRejectsNonFiniteTuning()
        {
            profile.FastMultiplier = float.PositiveInfinity;
            Assert.That(profile.IsValid, Is.False);
            profile.FastMultiplier = 2f;
            profile.InitialPivot = new Vector3(float.NaN, 0f, 0f);
            Assert.That(profile.IsValid, Is.False);
        }

        [Test]
        public void NoiseEventRejectsInvalidRadii()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NoiseEvent(Vector3.zero, -1f, NoiseType.Step, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NoiseEvent(Vector3.zero, float.NaN, NoiseType.Step, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NoiseEvent(Vector3.zero, float.PositiveInfinity, NoiseType.Step, null));
        }

        [Test]
        public void EventBusPreservesPayloadAndUnsubscription()
        {
            int calls = 0;
            NoiseEvent received = default;
            Action<NoiseEvent> listener = value => { calls++; received = value; };
            var noise = new NoiseEvent(new Vector3(1f,2f,3f), 6f, NoiseType.Step, null);
            try { EventBus.NoiseEmitted += listener; EventBus.Publish(noise); }
            finally { EventBus.NoiseEmitted -= listener; }
            EventBus.Publish(noise);
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(received.Position, Is.EqualTo(noise.Position));
            Assert.That(received.Radius, Is.EqualTo(6f));
            Assert.That(received.Type, Is.EqualTo(NoiseType.Step));
        }
    }
}
