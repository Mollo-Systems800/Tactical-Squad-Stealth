using System.Collections;
using BlackoutProtocol.Combat;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Presentation;
using BlackoutProtocol.Squad;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BlackoutProtocol.Tests
{
    public sealed class Day15PresentationTests
    {
        [UnityTest]
        public IEnumerator M4RoutesWorldSoundsAndEffectsThroughPauseRetryAndMenu()
        {
            float previousSensitivity = GamePreferences.Sensitivity;
            float previousSfx = GamePreferences.Volume(AudioBus.Sfx);
            try
            {
                yield return SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
                yield return WaitForScene("01_MainMenu");
                Click("MenuOptions");
                var sfx = Find<Slider>("SfxVolume");
                var mixer = Find<AudioSource>("Options presenter").outputAudioMixerGroup.audioMixer;
                sfx.value = 0.32f;
                Find<Slider>("CameraSensitivity").value = 1.47f;
                Assert.That(mixer.GetFloat("SfxDb", out float db), Is.True);
                Assert.That(db, Is.EqualTo(20f * Mathf.Log10(0.32f)).Within(0.1f));
                Click("CloseSettings");
                Click("MenuControls");
                Assert.That(GameObject.Find("ControlsOverlay"), Is.Not.Null);
                Click("CloseControls");
                Click("MenuCredits");
                Assert.That(GameObject.Find("CreditsOverlay"), Is.Not.Null);
                Click("CloseCredits");

                Click("StartMission01");
                yield return WaitForScene("10_M01_Systems");
                MissionTestFlow.ContinueFromBriefing();
                var audio = Object.FindAnyObjectByType<MissionAudio>();
                var effects = Object.FindAnyObjectByType<MissionEffects>();
                Assert.That(audio, Is.Not.Null);
                Assert.That(effects, Is.Not.Null);
                Assert.That(Object.FindObjectsByType<AudioListener>().Length, Is.EqualTo(1));
                Assert.That(Object.FindObjectsByType<FlashlightBeam>().Length, Is.EqualTo(10));
                Assert.That(Find<AudioSource>("Harbor wind").outputAudioMixerGroup.name, Is.EqualTo("SFX"));
                Assert.That(Find<AudioSource>("Infiltration drone").outputAudioMixerGroup.name, Is.EqualTo("Music"));

                int baseline = audio.SoundsPlayed;
                EventBus.Publish(new StepSoundEvent(new Vector3(0f, 0f, -25f), StepSoundSurface.Grass, OperatorStance.Crouch));
                EventBus.Publish(new NoiseEvent(new Vector3(0f, 0f, -22f), 8f, NoiseType.Door, null));
                Assert.That(audio.SoundsPlayed, Is.EqualTo(baseline + 2));
                Assert.That(Find<AudioSource>("Voice 1").clip.name, Does.StartWith("StepGrass"));
                Assert.That(Find<AudioSource>("Voice 2").clip.name, Is.EqualTo("DoorFast"));

                var squad = Object.FindAnyObjectByType<SquadManager>();
                var alpha = squad[0];
                GameObject dummy = new GameObject("M4 shot target", typeof(CapsuleCollider), typeof(Health));
                dummy.layer = 11;
                dummy.transform.position = alpha.transform.position + Vector3.forward * 2.2f;
                dummy.GetComponent<CapsuleCollider>().center = Vector3.up;
                var health = dummy.GetComponent<Health>();
                Vector3 origin = alpha.transform.position + Vector3.up * 1.1f;
                Physics.SyncTransforms();
                Assert.That(alpha.Weapon.TryFire(Time.timeAsDouble + 0.01d, origin, health.AimPoint, health, 0f), Is.True);
                Assert.That(health.Remaining, Is.LessThan(health.Maximum));
                Assert.That(effects.RenderedShots, Is.EqualTo(1));
                Object.Destroy(dummy);

                var shot = new ShotFeedbackEvent(alpha.gameObject, null, origin, Vector3.forward, origin + Vector3.forward * 5f,
                    Vector3.back, true, true, 35f);
                for (int i = 0; i < 22; i++) EventBus.Publish(shot);
                Assert.That(effects.ActiveDecals, Is.EqualTo(18));
                EventBus.Publish(new DetectionChangedEvent(null, alpha.gameObject, 25f,
                    DetectionStage.Tracking, DetectionStage.Suspicious, true, default));
                yield return null;
                Assert.That(GameObject.Find("Radio").GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
                bool sawRadio = false;
                foreach (TMP_Text line in GameObject.Find("Radio").GetComponentsInChildren<TMP_Text>())
                    sawRadio |= line.text.Contains("Alpha");
                Assert.That(sawRadio, Is.True);

                Click("OpenPauseMenu");
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(Object.FindAnyObjectByType<SquadInputController>().enabled, Is.False);
                int pausedShots = effects.RenderedShots, pausedSounds = audio.SoundsPlayed;
                EventBus.Publish(shot);
                EventBus.Publish(new StepSoundEvent(origin, StepSoundSurface.Metal, OperatorStance.Run));
                Assert.That(effects.RenderedShots, Is.EqualTo(pausedShots));
                Assert.That(audio.SoundsPlayed, Is.EqualTo(pausedSounds));
                Click("PauseOptions");
                Assert.That(Find<Slider>("CameraSensitivity").value, Is.EqualTo(1.47f).Within(0.001f));
                Assert.That(Find<Slider>("SfxVolume").value, Is.EqualTo(0.32f).Within(0.001f));
                Click("CloseSettings");
                Click("ClosePauseMenu");
                Assert.That(Time.timeScale, Is.EqualTo(1f));
                Assert.That(Object.FindAnyObjectByType<SquadInputController>().enabled, Is.True);

                Object.FindAnyObjectByType<MissionManager>().Abort();
                Click("RetryMission");
                yield return WaitForScene("10_M01_Systems");
                MissionTestFlow.ContinueFromBriefing();
                Assert.That(audio == null && effects == null, Is.True);
                Assert.That(Object.FindAnyObjectByType<MissionEffects>().ActiveDecals, Is.Zero);
                Assert.That(Object.FindObjectsByType<AudioListener>().Length, Is.EqualTo(1));
                Object.FindAnyObjectByType<MissionManager>().Abort();
                Click("ReturnToMenu");
                yield return WaitForScene("01_MainMenu");
                Assert.That(Object.FindAnyObjectByType<MissionAudio>(), Is.Null);
                Assert.That(Object.FindAnyObjectByType<MissionEffects>(), Is.Null);
            }
            finally
            {
                GamePreferences.SetVolume(AudioBus.Sfx, previousSfx);
                GamePreferences.SetSensitivity(previousSensitivity);
                GamePreferences.Save();
            }
        }

        private static T Find<T>(string name) where T : Component
        {
            var item = GameObject.Find(name);
            Assert.That(item, Is.Not.Null, name);
            return item.GetComponent<T>();
        }

        private static void Click(string name) => Find<Button>(name).onClick.Invoke();

        private static IEnumerator WaitForScene(string scene)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 19d;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                if (GameManager.Instance != null && !GameManager.Instance.Scenes.IsLoading
                    && SceneManager.GetActiveScene().name == scene)
                {
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("M4 scene timed out: " + scene);
        }
    }
}
