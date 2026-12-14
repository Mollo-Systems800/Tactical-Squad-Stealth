using System.Collections;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BlackoutProtocol.Tests
{
    public sealed class Day16ModalTests
    {
        [UnityTest]
        public IEnumerator EscapeClosesOnlyTheTopmostPageAndPreservesPlanningPause()
        {
            Keyboard previousKeyboard = Keyboard.current;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            var previousBackgroundInput = InputSystem.settings.backgroundBehavior;
            // Keep the manager's settings instance alive across Single scene loads; restore its values below.
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
                yield return WaitForScene("01_MainMenu");
                Click("MenuOptions");
                yield return Escape(keyboard);
                Assert.That(GameObject.Find("SettingsOverlay"), Is.Null);
                Click("StartMission01");
                yield return WaitForScene("10_M01_Systems");
                MissionTestFlow.ContinueFromBriefing();
                var squad = Object.FindAnyObjectByType<SquadManager>();
                squad.Pause.SetPaused(true);
                Click("OpenPauseMenu");
                Click("PauseOptions");
                yield return Escape(keyboard);
                Assert.That(GameObject.Find("SettingsOverlay"), Is.Null);
                Assert.That(GameObject.Find("PauseMenu"), Is.Not.Null);
                Assert.That(Time.timeScale, Is.Zero);
                yield return Escape(keyboard);
                Assert.That(GameObject.Find("PauseMenu"), Is.Null);
                Assert.That(squad.Pause.IsPaused, Is.True);
                squad.Pause.SetPaused(false);
                yield return Escape(keyboard);
                Assert.That(GameObject.Find("PauseMenu"), Is.Not.Null);
                yield return Escape(keyboard);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (previousKeyboard != null) previousKeyboard.MakeCurrent();
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                InputSystem.settings.backgroundBehavior = previousBackgroundInput;
            }
        }

        private static IEnumerator Escape(Keyboard keyboard)
        {
            // Synthetic input must be routed to the player even while the tester uses another window.
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseAndOptionsContainKeyboardSubmitAndRestoreTheirPreviousFocus()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitForScene("01_MainMenu");
            Click("StartMission01");
            yield return WaitForScene("10_M01_Systems");
            MissionTestFlow.ContinueFromBriefing();
            var squad = Object.FindAnyObjectByType<SquadManager>();
            var pause = Find("PauseButton");
            EventSystem.current.SetSelectedGameObject(pause.gameObject);
            pause.onClick.Invoke();
            Assert.That(Time.timeScale, Is.Zero);

            // Escape opens the menu while keyboard focus still belongs to the HUD pause button.
            Click("OpenPauseMenu");
            SubmitSelected();
            Assert.That(Time.timeScale, Is.Zero, "Background Submit resumed simulation through the pause menu.");
            // The initial menu selection is Resume, so submitting it should only close the menu.
            Assert.That(GameObject.Find("PauseMenu"), Is.Null);
            Assert.That(squad.Pause.IsPaused, Is.True, "The existing planning pause must survive closing the menu.");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(pause.gameObject));

            squad.Pause.SetPaused(false);
            Click("OpenPauseMenu");
            Assert.That(pause.IsInteractable(), Is.False);
            Click("PauseOptions");
            Assert.That(Find("ClosePauseMenu").IsInteractable(), Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject.transform.IsChildOf(GameObject.Find("SettingsOverlay").transform), Is.True);
            Click("CloseSettings");
            Assert.That(Find("ClosePauseMenu").IsInteractable(), Is.True);
            Assert.That(pause.IsInteractable(), Is.False);
            Click("ClosePauseMenu");
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(pause.IsInteractable(), Is.True);

            Click("OpenPauseMenu");
            Click("PauseAbandon");
            Assert.That(Find("OpenPauseMenu").IsInteractable(), Is.False);
            Assert.That(pause.IsInteractable(), Is.False);
            Click("KeepPlaying");
            Assert.That(pause.IsInteractable(), Is.True);
            Object.FindAnyObjectByType<MissionManager>().Abort();
            Assert.That(pause.IsInteractable(), Is.False);
            Assert.That(Find("ReturnToMenu").IsInteractable(), Is.True);
            Click("ReturnToMenu");
            yield return WaitForScene("01_MainMenu");
            Click("MenuOptions");
            Assert.That(Find("StartMission01").IsInteractable(), Is.False);
            Click("CloseSettings");
            Assert.That(Find("StartMission01").IsInteractable(), Is.True);
        }

        [UnityTearDown]
        public IEnumerator RestoreMenu()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
            yield return WaitForScene("01_MainMenu");
        }

        private static Button Find(string name) => GameObject.Find(name).GetComponent<Button>();
        private static void Click(string name) => Find(name).onClick.Invoke();
        private static void SubmitSelected()
            => ExecuteEvents.Execute(EventSystem.current.currentSelectedGameObject,
                new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);

        private static IEnumerator WaitForScene(string name)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 20d;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                if (GameManager.Instance != null && !GameManager.Instance.Scenes.IsLoading
                    && SceneManager.GetActiveScene().name == name) { yield return null; yield break; }
                yield return null;
            }
            Assert.Fail("Timed out loading " + name);
        }
    }
}
