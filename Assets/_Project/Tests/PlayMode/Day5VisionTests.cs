using System;
using System.Collections;
using System.Reflection;
using BlackoutProtocol.AI;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    public sealed class Day5VisionTests
    {
        private static IEnumerator LoadSandbox()
        {
            yield return SceneManager.LoadSceneAsync("02_Sandbox_Dev", LoadSceneMode.Single);
            SandboxFixture.IsolatePatrol(true);
            yield return null;
            yield return null;
        }

        [Test]
        public void ConesUseTheirOwnRangesAndPresenceTakesPrecedence()
        {
            Assert.That(VisionSensor.Classify(Vector3.forward, Vector3.back * 1.4f, out _), Is.EqualTo(VisionZone.Presence));
            Assert.That(VisionSensor.Classify(Vector3.forward, Vector3.back * 1.6f, out _), Is.EqualTo(VisionZone.Outside));
            Assert.That(VisionSensor.Classify(Vector3.forward, new Vector3(0f, 0f, 19.9f), out _), Is.EqualTo(VisionZone.Foveal));
            Assert.That(VisionSensor.Classify(Vector3.forward, new Vector3(0f, 0f, 20.1f), out _), Is.EqualTo(VisionZone.Outside));
            Vector3 peripheral = Quaternion.Euler(0f, 55f, 0f) * Vector3.forward;
            Assert.That(VisionSensor.Classify(Vector3.forward, peripheral * 9.9f, out _), Is.EqualTo(VisionZone.Peripheral));
            Assert.That(VisionSensor.Classify(Vector3.forward, peripheral * 10.1f, out _), Is.EqualTo(VisionZone.Outside));
            Vector3 outside = Quaternion.Euler(0f, 71f, 0f) * Vector3.forward;
            Assert.That(VisionSensor.Classify(Vector3.forward, outside * 5f, out _), Is.EqualTo(VisionZone.Outside));
        }

        [Test]
        public void SensorCadenceHasSixPhasesAndSkipsMissedSlots()
        {
            MethodInfo method = typeof(VisionSensor).GetMethod("NextSampleAfter", BindingFlags.Static | BindingFlags.NonPublic);
            var next = (Func<double, int, double>)method.CreateDelegate(typeof(Func<double, int, double>));
            double previous = 0d;
            for (int id = 0; id < VisionSensor.PhaseCount; id++)
            {
                double phase = next(-0.0001, id);
                if (id > 0) Assert.That(phase - previous, Is.EqualTo(1d / 60d).Within(1e-9));
                Assert.That(next(phase, id) - phase, Is.EqualTo(0.1d).Within(1e-9));
                Assert.That(next(0.037, id + 6), Is.EqualTo(next(0.037, id)).Within(1e-9));
                double afterStall = next(3.57, id);
                Assert.That(afterStall, Is.GreaterThan(3.57).And.LessThanOrEqualTo(3.67));
                Assert.That(afterStall, Is.EqualTo(phase + Math.Round((afterStall - phase) / 0.1d) * 0.1d).Within(1e-9));
                previous = phase;
            }
        }

        [UnityTest]
        public IEnumerator GuardLoopsAndScansAtWaypointsWithTacticalPause()
        {
            yield return LoadSandbox();
            var guard = Object.FindAnyObjectByType<GuardController>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            Assert.That(guard.Agent.speed, Is.EqualTo(1.5f));
            float deadline = Time.realtimeSinceStartup + 2f;
            while (!guard.IsScanning && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(guard.IsScanning, Is.True);
            Quaternion start = guard.transform.rotation;

            deadline = Time.realtimeSinceStartup + 1f;
            while (Quaternion.Angle(start, guard.transform.rotation) < 12f && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(Quaternion.Angle(start, guard.transform.rotation), Is.GreaterThanOrEqualTo(12f));

            try
            {
                Assert.That(squad.Pause.SetPaused(true), Is.True);
                int samples = guard.Vision.SampleCount;
                Quaternion paused = guard.transform.rotation;
                yield return new WaitForSecondsRealtime(0.24f);
                Assert.That(guard.Vision.SampleCount, Is.EqualTo(samples));
                Assert.That(Quaternion.Angle(paused, guard.transform.rotation), Is.LessThan(0.01f));
                squad.Pause.SetPaused(false);

                Time.timeScale = 2.5f;
                int visited = 1;
                deadline = Time.realtimeSinceStartup + 17f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    if (guard.IsScanning) visited |= 1 << guard.WaypointIndex;
                    if (visited == 7 && guard.WaypointIndex == 0 && guard.IsScanning) break;
                    yield return null;
                }
                Assert.That(visited, Is.EqualTo(7));
                Assert.That(guard.WaypointIndex, Is.Zero);
                Assert.That(guard.IsScanning, Is.True);
                Assert.That(Vector3.Distance(guard.transform.position, guard.Route.GetWaypoint(0).Marker.position), Is.LessThan(0.3f));
            }
            finally
            {
                if (squad != null) squad.Pause.SetPaused(false);
                Time.timeScale = 1f;
            }
        }

        [UnityTest]
        public IEnumerator VisionMeasuresLowCoverAndClipsTheOverlayAtHighCover()
        {
            yield return LoadSandbox();
            var guard = Object.FindAnyObjectByType<GuardController>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var router = Object.FindAnyObjectByType<SquadInputController>();
            var op = squad[0];
            var overlay = Object.FindAnyObjectByType<VisionConeOverlay>();
            SetObserver(guard, new Vector3(12f, 0f, -1.5f));
            Assert.That(op.Agent.Warp(new Vector3(12f, 0f, 7f)), Is.True);
            Physics.SyncTransforms();
            yield return NextSample(guard.Vision);
            AssertObservation(guard.Vision, op, 7, 1f);

            op.ToggleCrouch();
            Assert.That(op.Agent.Warp(new Vector3(12f, 0f, 11f)), Is.True);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.45f);
            yield return NextSample(guard.Vision);
            AssertObservation(guard.Vision, op, 1, 0.4f);

            SetObserver(guard, new Vector3(12f, 0f, 11.6f));
            Assert.That(op.Agent.Warp(new Vector3(12f, 0f, 15.3f)), Is.True);
            Physics.SyncTransforms();
            yield return NextSample(guard.Vision);
            AssertObservation(guard.Vision, op, 0, 0f);

            try
            {
                Assert.That(squad.Pause.SetPaused(true), Is.True);
                Assert.That(overlay.IsVisible, Is.False);
                router.ProcessFrame(new SquadInputFrame(default, visionOverlay: true), overUi: false);
                Assert.That(overlay.IsVisible, Is.True);
                float center = 0f;
                foreach (Vector3 vertex in overlay.GetComponent<MeshFilter>().sharedMesh.vertices)
                    if (Mathf.Abs(vertex.x) < 0.001f && vertex.z > 0f) center = vertex.z;
                Assert.That(center, Is.EqualTo(1.9f).Within(0.12f), "The center ray should stop at the front face of high cover.");
                router.ProcessFrame(new SquadInputFrame(default, visionOverlay: true), overUi: false);
                Assert.That(overlay.IsVisible, Is.False);
            }
            finally { squad.Pause.SetPaused(false); }

            SetObserver(guard, new Vector3(-10f, 0f, -9f));
            Assert.That(op.Agent.Warp(new Vector3(-10f, 0f, -3f)), Is.True);
            Physics.SyncTransforms();
            yield return NextSample(guard.Vision);
            AssertObservation(guard.Vision, op, 0, 0f);

            Assert.That(op.Agent.Warp(new Vector3(14f, 0f, 1f)), Is.True);
            Physics.SyncTransforms();
            yield return NextSample(guard.Vision);
            Assert.That(guard.Vision.TryGetObservation(op, out _), Is.False);
        }

        [UnityTest]
        public IEnumerator VisionSamplesAtTenHertzAndReusesBuffersForThreeOperators()
        {
            yield return LoadSandbox();
            var guard = Object.FindAnyObjectByType<GuardController>();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            SetObserver(guard, new Vector3(0f, 0f, 3f));
            for (int i = 0; i < squad.Count; i++)
                Assert.That(squad[i].Agent.Warp(new Vector3(i - 1f, 0f, 7f + i)), Is.True);
            Physics.SyncTransforms();
            yield return NextSample(guard.Vision);
            double start = Time.timeAsDouble;
            int before = guard.Vision.SampleCount;
            yield return new WaitForSeconds(1.7f);
            int actual = guard.Vision.SampleCount - before;
            Assert.That(actual, Is.EqualTo((Time.timeAsDouble - start) * 10d).Within(1.2d));
            Assert.That(guard.Vision.ObservationCount, Is.EqualTo(3));

            MethodInfo method = typeof(VisionSensor).GetMethod("Capture", BindingFlags.Instance | BindingFlags.NonPublic);
            var capture = (Action)method.CreateDelegate(typeof(Action), guard.Vision);
            for (int i = 0; i < 50; i++) capture();
            long baseline = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) capture();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - baseline;
            Assert.That(allocated, Is.Zero);
            Assert.That(guard.Vision.ObservationCount, Is.EqualTo(3));
        }

        private static void SetObserver(GuardController guard, Vector3 position)
        {
            guard.enabled = false;
            guard.Agent.updateRotation = false;
            Assert.That(guard.Agent.Warp(position), Is.True);
            guard.transform.rotation = Quaternion.identity;
            guard.Vision.enabled = true;
        }

        private static IEnumerator NextSample(VisionSensor vision)
        {
            int sample = vision.SampleCount;
            float deadline = Time.realtimeSinceStartup + 1f;
            while (sample == vision.SampleCount && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(vision.SampleCount, Is.GreaterThan(sample));
        }

        private static void AssertObservation(VisionSensor vision, Operator target, byte points, float exposure)
        {
            Assert.That(vision.TryGetObservation(target, out VisionObservation observation), Is.True);
            Assert.That(observation.Zone, Is.EqualTo(VisionZone.Foveal));
            Assert.That(observation.VisiblePoints, Is.EqualTo(points));
            Assert.That(observation.Exposure, Is.EqualTo(exposure).Within(0.001f));
        }
    }
}
