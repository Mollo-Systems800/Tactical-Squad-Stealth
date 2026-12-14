using System.Collections;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BlackoutProtocol.Tests
{
    public sealed class Day14LightingTests
    {
        [UnityTest]
        public IEnumerator AdditiveLightingRemainsValidAfterRetryAndUnloadsInMenu()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitForScene("01_MainMenu");

            Click("StartMission01");
            yield return WaitForScene("10_M01_Systems");
            int mapCount = LightmapSettings.lightmaps.Length;
            int probes = LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0;
            Assert.That(mapCount, Is.GreaterThan(0));
            Assert.That(probes, Is.GreaterThan(80));
            VerifyMissionLighting();

            var mission = Object.FindAnyObjectByType<MissionManager>();
            mission.Abort();
            Click("RetryMission");
            yield return WaitForScene("10_M01_Systems");
            Assert.That(mission == null, Is.True, "Retry must unload the first mission.");
            Assert.That(LightmapSettings.lightmaps.Length, Is.EqualTo(mapCount));
            Assert.That(LightmapSettings.lightProbes.count, Is.EqualTo(probes));
            VerifyMissionLighting();

            Object.FindAnyObjectByType<MissionManager>().Abort();
            Click("ReturnToMenu");
            yield return WaitForScene("01_MainMenu");
            Assert.That(RenderSettings.fog, Is.False);
            Assert.That(LightmapSettings.lightmaps.Length, Is.Zero);
            Assert.That(Object.FindAnyObjectByType<ReflectionProbe>(), Is.Null);
        }

        private static void VerifyMissionLighting()
        {
            Assert.That(RenderSettings.fog, Is.True);
            Assert.That(RenderSettings.skybox.name, Is.EqualTo("OvercastNight"));
            Assert.That(Camera.main.useOcclusionCulling, Is.True);
            var probes = Object.FindObjectsByType<ReflectionProbe>();
            Assert.That(probes.Length, Is.EqualTo(2));
            foreach (ReflectionProbe probe in probes) Assert.That(probe.bakedTexture, Is.Not.Null, probe.name);
            int mapped = 0;
            Transform geometry = GameObject.Find("M01_Blockout_D12").transform;
            foreach (MeshRenderer renderer in geometry.GetComponentsInChildren<MeshRenderer>())
                if (renderer.enabled && renderer.lightmapIndex >= 0 && renderer.lightmapIndex < LightmapSettings.lightmaps.Length)
                    mapped++;
            Assert.That(mapped, Is.GreaterThan(100), "The visible geometry must use its baked lightmaps.");
        }

        private static void Click(string name)
        {
            GameObject control = GameObject.Find(name);
            Assert.That(control, Is.Not.Null, name);
            control.GetComponent<Button>().onClick.Invoke();
        }

        private static IEnumerator WaitForScene(string scene)
        {
            double timeout = Time.realtimeSinceStartupAsDouble + 25d;
            while (Time.realtimeSinceStartupAsDouble < timeout)
            {
                if (GameManager.Instance != null && !GameManager.Instance.Scenes.IsLoading
                    && SceneManager.GetActiveScene().name == scene)
                {
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("Scene transition timed out: " + scene);
        }
    }
}
