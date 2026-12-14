using System.Collections;
using BlackoutProtocol.Core;
using BlackoutProtocol.Squad.CameraSystem;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BlackoutProtocol.Tests
{
    public sealed class SceneLifecycleTests
    {
        [UnityTest]
        public IEnumerator BootstrapMenuSandboxRoundTripKeepsOneServiceHost()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitForScene("01_MainMenu");
            GameManager services = GameManager.Instance;
            Assert.That(services, Is.Not.Null);
            for (int cycle = 0; cycle < 3; cycle++)
            {
                FindButton("ENTRAR AL SANDBOX").onClick.Invoke();
                yield return WaitForScene("02_Sandbox_Dev");
                Assert.That(Object.FindObjectsByType<GameManager>().Length, Is.EqualTo(1));
                Assert.That(GameManager.Instance, Is.SameAs(services));
                Assert.That(Object.FindObjectsByType<TacticalCameraController>().Length, Is.EqualTo(1));
                Assert.That(Object.FindObjectsByType<CinemachineBrain>().Length, Is.EqualTo(1));
                if (cycle == 0)
                {
                    System.IO.Directory.CreateDirectory("Logs/Day1");
                    ScreenCapture.CaptureScreenshot("Logs/Day1/Sandbox.png");
                    for (int frame = 0; frame < 5; frame++) yield return null;
                }
                FindButton("MENU").onClick.Invoke();
                yield return WaitForScene("01_MainMenu");
                Assert.That(Object.FindObjectsByType<GameManager>().Length, Is.EqualTo(1));
                Assert.That(Object.FindObjectsByType<TacticalCameraController>().Length, Is.Zero);
            }
        }

        private static Button FindButton(string name)
        {
            foreach (Button button in Object.FindObjectsByType<Button>())
                if (button.name == name) return button;
            Assert.Fail("Missing navigation button: " + name);
            return null;
        }

        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == name && GameManager.Instance != null && !GameManager.Instance.Scenes.IsLoading)
                { yield return null; yield break; }
                yield return null;
            }
            Assert.Fail("Timed out loading " + name);
        }
    }
}
