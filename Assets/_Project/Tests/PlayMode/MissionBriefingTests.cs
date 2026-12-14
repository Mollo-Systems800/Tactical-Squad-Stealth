using System.Collections;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Squad.CameraSystem;
using BlackoutProtocol.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BlackoutProtocol.Tests
{
    public sealed class MissionBriefingTests
    {
        [UnityTest]
        public IEnumerator CampaignBriefingPresentsTheSelectedOperationAndBlocksGameplayUntilConfirmation()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitFor(() => GameManager.Instance != null
                && SceneManager.GetActiveScene().name == "01_MainMenu" && !GameManager.Instance.Scenes.IsLoading);

            CampaignSession.Select(0);
            GameObject.Find("StartMission01").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return WaitFor(() => Object.FindAnyObjectByType<MissionBriefingOverlay>() != null
                && !GameManager.Instance.Scenes.IsLoading);

            MissionBriefingOverlay overlay = Object.FindAnyObjectByType<MissionBriefingOverlay>();
            CampaignCatalog catalog = CampaignSession.Catalog;
            Assert.That(overlay.gameObject.activeInHierarchy, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Object.FindAnyObjectByType<SquadInputController>().enabled, Is.False);
            Assert.That(Object.FindAnyObjectByType<TacticalCameraController>().enabled, Is.False);
            Assert.That(GameObject.Find("OperationTitle").GetComponent<TMP_Text>().text, Is.EqualTo(catalog.Title(0).ToUpperInvariant()));
            Assert.That(GameObject.Find("Briefing").GetComponent<TMP_Text>().text, Is.EqualTo(catalog.Briefing(0)));
            Assert.That(GameObject.Find("Plan").GetComponent<TMP_Text>().text, Is.EqualTo(catalog.Plan(0)));
            Assert.That(GameObject.Find("Objectives").GetComponent<TMP_Text>().text, Is.EqualTo(catalog.PrimaryObjectives(0)));
            Assert.That(GameObject.Find("AlphaOrders/Order").GetComponent<TMP_Text>().text, Is.EqualTo(catalog.AlphaOrders(0)));
            Assert.That(GameObject.Find("BravoOrders/Order").GetComponent<TMP_Text>().text, Is.EqualTo(catalog.BravoOrders(0)));
            Assert.That(GameObject.Find("CharlieOrders/Order").GetComponent<TMP_Text>().text, Is.EqualTo(catalog.CharlieOrders(0)));

            MissionTestFlow.ContinueFromBriefing();
            yield return null;
            Assert.That(Object.FindAnyObjectByType<MissionBriefingOverlay>(), Is.Null);
            Assert.That(Object.FindAnyObjectByType<SquadInputController>().enabled, Is.True);
            Assert.That(Object.FindAnyObjectByType<TacticalCameraController>().enabled, Is.True);
            Assert.That(Object.FindAnyObjectByType<MissionManager>(), Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator RestoreMenu()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitFor(() => GameManager.Instance != null
                && SceneManager.GetActiveScene().name == "01_MainMenu" && !GameManager.Instance.Scenes.IsLoading);
        }

        private static IEnumerator WaitFor(System.Func<bool> predicate)
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "Mission briefing scene transition timed out.");
        }
    }
}
