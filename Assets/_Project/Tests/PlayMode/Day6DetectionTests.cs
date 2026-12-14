using System;
using System.Collections;
using System.Reflection;
using BlackoutProtocol.AI;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using BlackoutProtocol.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day6DetectionTests
    {
        private static readonly int[] Cases = { 0, 1, 2, 3 };
        private static readonly float[] LightLevels = { 0.8f, 0.12f, 0.8f, 0.42f };
        private static readonly float[] Postures = { 1f, 0.6f, 1.6f, 0.6f };
        private static readonly double[] SuspicionSeconds = { 0.55, 3.2, 0.34, 4.1 };
        private static readonly double[] ConfirmationSeconds = { 2.2, 13.0, 1.4, 16.2 };

        [UnityTest]
        public IEnumerator GddCalibrationRunsThroughTheLiveSensorAndMeter([ValueSource(nameof(Cases))] int index)
        {
            yield return LoadSandbox();
            GuardController guard = Object.FindAnyObjectByType<GuardController>();
            DetectionMeter meter = guard.GetComponent<DetectionMeter>();
            bool lowCover = index == 3;
            SetObserver(guard, lowCover ? new Vector3(12f, 0f, 1f) : Vector3.zero);
            DisableOperators();
            Vector3 position = lowCover ? new Vector3(12f, 0f, 11f) : new Vector3(0f, 0f, 10f);
            var target = CreateTarget(position, LightLevels[index], Postures[index], lowCover);
            GameObject targetObject = target.gameObject;
            GameObject observerObject = guard.gameObject;
            Transform content = guard.transform.Find("DetectionIndicator/Content");
            TMP_Text symbol = content.Find("Symbol").GetComponent<TMP_Text>();
            Transform fill = content.Find("Bar/Fill");
            double start = -1d, suspicion = -1d, confirmation = -1d;
            double suspicionShown = -1d, confirmationShown = -1d;
            DetectionEvidence evidence = default;

            void Track(DetectionChangedEvent value)
            {
                if (value.Observer != observerObject || value.Target != targetObject || !value.Visible) return;
                double now = Time.timeAsDouble;
                if (start < 0d) { start = now; evidence = value.Evidence; }
                if (value.Stage == DetectionStage.Suspicious && suspicion < 0d)
                {
                    suspicion = value.ThresholdTime - start;
                    suspicionShown = now - start;
                }
                if (value.Stage == DetectionStage.Confirmed && confirmation < 0d)
                {
                    confirmation = value.ThresholdTime - start;
                    confirmationShown = now - start;
                }
            }

            float previousCaptureDelta = Time.captureDeltaTime;
            EventBus.DetectionChanged += Track;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                Physics.SyncTransforms();
                double deadline = Time.timeAsDouble + ConfirmationSeconds[index] + 4d;
                float watchdog = Time.realtimeSinceStartup + 90f;
                while (suspicion < 0d && Time.timeAsDouble < deadline && Time.realtimeSinceStartup < watchdog)
                    yield return null;
                Assert.That(suspicion, Is.EqualTo(SuspicionSeconds[index]).Within(SuspicionSeconds[index] * 0.1));
                Assert.That(suspicion, Is.EqualTo(25d / evidence.Rate).Within(0.001d));
                Assert.That(suspicionShown, Is.EqualTo(SuspicionSeconds[index]).Within(SuspicionSeconds[index] * 0.1));
                Assert.That(suspicionShown - suspicion, Is.InRange(0d, 0.017d));
                Assert.That(guard.GetComponentInChildren<DetectionIndicator>().HasThreat, Is.True);
                Assert.That(symbol.text, Is.EqualTo("?"));
                Assert.That(fill.localScale.x, Is.InRange(0.25f, 0.36f));
                while (confirmation < 0d && Time.timeAsDouble < deadline && Time.realtimeSinceStartup < watchdog)
                    yield return null;
                Assert.That(confirmation, Is.EqualTo(ConfirmationSeconds[index]).Within(ConfirmationSeconds[index] * 0.1));
                Assert.That(confirmation, Is.EqualTo(100d / evidence.Rate).Within(0.001d));
                Assert.That(confirmationShown, Is.EqualTo(ConfirmationSeconds[index]).Within(ConfirmationSeconds[index] * 0.1));
                Assert.That(confirmationShown - confirmation, Is.InRange(0d, 0.017d));
                Assert.That(evidence.Distance, Is.EqualTo(10f).Within(0.01f));
                Assert.That(evidence.Exposure, Is.EqualTo(lowCover ? 0.4f : 1f).Within(0.001f));
                Assert.That(meter.Presentation.Value, Is.EqualTo(100f));
                Assert.That(symbol.text, Is.EqualTo("!"));
                Assert.That(fill.localScale.x, Is.EqualTo(1f));
                Debug.Log($"Day 6 calibration {(char)('A' + index)}: suspicion={suspicion:F3}s confirmation={confirmation:F3}s shown={suspicionShown:F3}/{confirmationShown:F3}s exposure={evidence.Exposure:F2}");

                if (index == 0)
                {
                    System.IO.Directory.CreateDirectory("Logs/Day6");
                    ScreenCapture.CaptureScreenshot("Logs/Day6/Confirmed.png");
                    for (int i = 0; i < 4; i++) yield return null;
                }
            }
            finally
            {
                Time.captureDeltaTime = previousCaptureDelta;
                EventBus.DetectionChanged -= Track;
                Object.Destroy(targetObject);
            }
        }

        [UnityTest]
        public IEnumerator LightUsesMaximumAtFiveHertzAndAnOccludedBeamContributesNothing()
        {
            yield return LoadSandbox();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            Operator op = squad[0];
            LightingSampler sampler = op.GetComponent<LightingSampler>();
            TacticalLight spot = GameObject.Find("Patrol_Worklight").GetComponent<TacticalLight>();
            var lamp = spot.GetComponent<Light>();

            yield return NextLightSample(sampler);
            Assert.That(op.CurrentLightLevel, Is.EqualTo(0.12f).Within(0.001f));
            Assert.That(op.IsInDirectTacticalLight, Is.False);

            lamp.enabled = false;
            Assert.That(op.Agent.Warp(new Vector3(-15f, 0f, 4f)), Is.True);
            yield return NextLightSample(sampler);
            Assert.That(op.CurrentLightLevel, Is.EqualTo(0.42f).Within(0.001f));

            Assert.That(op.Agent.Warp(new Vector3(-11f, 0f, 4f)), Is.True);
            yield return NextLightSample(sampler);
            Assert.That(op.CurrentLightLevel, Is.EqualTo(0.78f).Within(0.001f));

            lamp.enabled = true;
            Assert.That(op.Agent.Warp(new Vector3(-10f, 0f, 4f)), Is.True);
            yield return NextLightSample(sampler);
            Assert.That(op.IsInDirectTacticalLight, Is.True);
            Assert.That(op.CurrentLightLevel, Is.GreaterThan(0.78f));

            float near = spot.SampleAt(new Vector3(-10f, 3f, 4f), out bool directNear);
            float far = spot.SampleAt(new Vector3(-10f, 0.5f, 4f), out _);
            Assert.That(directNear, Is.True);
            Assert.That(near, Is.GreaterThan(far));
            Assert.That(far, Is.GreaterThan(0f));
            Assert.That(spot.SampleAt(new Vector3(-5f, 3.5f, 4f), out _), Is.Zero);
            Assert.That(spot.SampleAt(new Vector3(-10f, -7f, 4f), out _), Is.Zero);

            int before = sampler.SampleCount;
            double start = Time.timeAsDouble;
            yield return new WaitForSeconds(1.5f);
            Assert.That(sampler.SampleCount - before, Is.EqualTo((Time.timeAsDouble - start) * 5d).Within(1.1d));
            try
            {
                squad.Pause.SetPaused(true);
                before = sampler.SampleCount;
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.That(sampler.SampleCount, Is.EqualTo(before));
            }
            finally { squad.Pause.SetPaused(false); }

            var capture = Bind<Action>(typeof(LightingSampler), "Capture", sampler);
            for (int i = 0; i < 40; i++) capture();
            long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) capture();
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocatedBefore, Is.Zero);

            spot.transform.SetPositionAndRotation(new Vector3(12f, 1.65f, 11.6f), Quaternion.identity);
            Assert.That(spot.SampleAt(new Vector3(12f, 1.5f, 12.6f), out bool beforeWall), Is.GreaterThan(0.6f));
            Assert.That(beforeWall, Is.True);
            Assert.That(spot.SampleAt(new Vector3(12f, 1.5f, 15.3f), out bool behindWall), Is.Zero);
            Assert.That(behindWall, Is.False);
        }

        [UnityTest]
        public IEnumerator PairMetersStaySeparateAndDecayAfterOneUnseenSecond()
        {
            yield return LoadSandbox();
            var guard = Object.FindAnyObjectByType<GuardController>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var meter = guard.GetComponent<DetectionMeter>();
            SetObserver(guard, Vector3.zero);
            DisableOperators();
            var bright = CreateTarget(new Vector3(-1f, 0f, 6f), 0.8f, 1f);
            var dark = CreateTarget(new Vector3(1f, 0f, 6f), 0.12f, 1f);
            try
            {
                Physics.SyncTransforms();
                yield return new WaitForSeconds(0.72f);
                Assert.That(meter.TryGetDetection(bright, out var brightReading), Is.True);
                Assert.That(meter.TryGetDetection(dark, out var darkReading), Is.True);
                Assert.That(brightReading.Value, Is.GreaterThan(darkReading.Value * 3f));
                Assert.That(meter.Presentation.Target, Is.EqualTo(bright.gameObject));

                var advance = Bind<Action<double>>(typeof(DetectionMeter), "AdvanceTo", meter);
                double now = Time.timeAsDouble;
                for (int i = 0; i < 30; i++) { now += 0.00001; advance(now); }
                long baseline = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 1000; i++) { now += 0.00001; advance(now); }
                Assert.That(GC.GetAllocatedBytesForCurrentThread() - baseline, Is.Zero);

                guard.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                float deadline = Time.realtimeSinceStartup + 2f;
                while (meter.TryGetDetection(bright, out brightReading) && brightReading.Visible && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.That(brightReading.Visible, Is.False);
                float atLoss = brightReading.Value;
                double lossTime = Time.timeAsDouble;
                Assert.That(squad.Pause.SetPaused(true), Is.True);
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.That(meter.TryGetDetection(bright, out brightReading), Is.True);
                Assert.That(brightReading.Value, Is.EqualTo(atLoss));
                squad.Pause.SetPaused(false);

                yield return new WaitForSeconds(0.65f);
                Assert.That(meter.TryGetDetection(bright, out brightReading), Is.True);
                Assert.That(brightReading.Value, Is.EqualTo(atLoss).Within(0.001f));
                yield return new WaitForSeconds(0.65f);
                Assert.That(meter.TryGetDetection(bright, out brightReading), Is.True);
                float expected = atLoss - 15f * (float)(Time.timeAsDouble - lossTime - 1d);
                Assert.That(brightReading.Value, Is.EqualTo(expected).Within(0.55f));

                Object.Destroy(bright.gameObject);
                yield return null;
                Assert.That(meter.TryGetDetection(bright, out _), Is.False);
                guard.Vision.enabled = false;
                Assert.That(meter.Presentation.Value, Is.Zero);
                Assert.That(guard.GetComponentInChildren<DetectionIndicator>().HasThreat, Is.False);
            }
            finally
            {
                squad.Pause.SetPaused(false);
                if (bright != null) Object.Destroy(bright.gameObject);
                if (dark != null) Object.Destroy(dark.gameObject);
            }
        }

        private static IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            SandboxFixture.IsolatePatrol(true);
            yield return null;
            yield return null;
        }

        private static void SetObserver(GuardController guard, Vector3 position)
        {
            guard.enabled = false;
            guard.Agent.updateRotation = false;
            Assert.That(guard.Agent.Warp(position), Is.True);
            guard.transform.rotation = Quaternion.identity;
            guard.Vision.enabled = true;
        }

        private static void DisableOperators()
        {
            foreach (Operator op in Object.FindObjectsByType<Operator>(FindObjectsSortMode.None))
                op.gameObject.SetActive(false);
        }

        private static IEnumerator NextLightSample(LightingSampler sampler)
        {
            int before = sampler.SampleCount;
            float deadline = Time.realtimeSinceStartup + 1f;
            while (sampler.SampleCount == before && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(sampler.SampleCount, Is.GreaterThan(before));
        }

        private static T Bind<T>(Type type, string method, object instance) where T : Delegate
            => (T)type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).CreateDelegate(typeof(T), instance);

        private static DetectionCalibrationTarget CreateTarget(Vector3 position, float light, float posture, bool crouch = false)
        {
            var root = new GameObject("Calibration target");
            root.layer = 9;
            root.transform.position = position;
            var collider = root.AddComponent<CapsuleCollider>();
            collider.height = 1.8f;
            collider.radius = 0.35f;
            collider.center = Vector3.up * 0.9f;
            var target = root.AddComponent<DetectionCalibrationTarget>();
            target.Initialize(light, posture, crouch);
            return target;
        }
    }

    public sealed class DetectionCalibrationTarget : MonoBehaviour, IDetectable
    {
        public Transform[] SamplePoints { get; private set; }
        public float[] SampleWeights { get; } = new[] { 0.4f, 0.4f, 0.2f };
        public float PostureMotionFactor { get; private set; }
        public float CurrentLightLevel { get; private set; }

        public void Initialize(float light, float posture, bool crouch)
        {
            CurrentLightLevel = light;
            PostureMotionFactor = posture;
            SamplePoints = new[] { Point(crouch ? 1.34f : 1.7f), Point(crouch ? 0.82f : 1.2f), Point(0.3f) };
        }

        private Transform Point(float height)
        {
            Transform point = new GameObject("Sample point").transform;
            point.SetParent(transform, false);
            point.localPosition = Vector3.up * height;
            return point;
        }
    }
}
