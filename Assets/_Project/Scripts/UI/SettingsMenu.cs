using BlackoutProtocol.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    [DisallowMultipleComponent]
    public sealed class SettingsMenu : MonoBehaviour
    {
        [SerializeField] private GameObject settings, controls, credits;
        [SerializeField] private Button showSettings, showControls, showCredits;
        [SerializeField] private Button closeSettings, closeControls, closeCredits;
        [SerializeField] private Slider master, sfx, music, ui, sensitivity;
        [SerializeField] private TMP_Text masterValue, sfxValue, musicValue, uiValue, sensitivityValue;
        [SerializeField] private AudioSource click;
        [SerializeField] private bool handleEscape;
        private GameObject page;

        private void OnEnable()
        {
            showSettings.onClick.AddListener(OpenSettings);
            showControls.onClick.AddListener(OpenControls);
            showCredits.onClick.AddListener(OpenCredits);
            closeSettings.onClick.AddListener(Close);
            closeControls.onClick.AddListener(Close);
            closeCredits.onClick.AddListener(Close);
            master.onValueChanged.AddListener(SetMaster);
            sfx.onValueChanged.AddListener(SetSfx);
            music.onValueChanged.AddListener(SetMusic);
            ui.onValueChanged.AddListener(SetUi);
            sensitivity.onValueChanged.AddListener(SetSensitivity);
        }

        private void OnDisable()
        {
            showSettings.onClick.RemoveListener(OpenSettings);
            showControls.onClick.RemoveListener(OpenControls);
            showCredits.onClick.RemoveListener(OpenCredits);
            closeSettings.onClick.RemoveListener(Close);
            closeControls.onClick.RemoveListener(Close);
            closeCredits.onClick.RemoveListener(Close);
            master.onValueChanged.RemoveListener(SetMaster);
            sfx.onValueChanged.RemoveListener(SetSfx);
            music.onValueChanged.RemoveListener(SetMusic);
            ui.onValueChanged.RemoveListener(SetUi);
            sensitivity.onValueChanged.RemoveListener(SetSensitivity);
            ClosePage(playClick: false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (handleEscape && keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ClosePage();
        }

        public bool ClosePage(bool playClick = true)
        {
            if (page == null) return false;
            page.SetActive(false);
            page = null;
            GamePreferences.Save();
            if (playClick) PlayClick();
            return true;
        }

        private void Close() => ClosePage();

        private void OpenSettings()
        {
            Sync(master, masterValue, GamePreferences.Volume(AudioBus.Master));
            Sync(sfx, sfxValue, GamePreferences.Volume(AudioBus.Sfx));
            Sync(music, musicValue, GamePreferences.Volume(AudioBus.Music));
            Sync(ui, uiValue, GamePreferences.Volume(AudioBus.Ui));
            Sync(sensitivity, sensitivityValue, GamePreferences.Sensitivity);
            Open(settings);
        }

        private static void Sync(Slider slider, TMP_Text label, float value)
        {
            slider.SetValueWithoutNotify(value);
            label.SetText("{0:0} %", value * 100f);
        }

        private void OpenControls() => Open(controls);
        private void OpenCredits() => Open(credits);

        private void Open(GameObject next)
        {
            if (page != null) page.SetActive(false);
            page = next;
            page.SetActive(true);
            PlayClick();
        }

        private void PlayClick() { if (click != null) click.Play(); }
        private void SetMaster(float value) => SetVolume(AudioBus.Master, masterValue, value);
        private void SetSfx(float value) => SetVolume(AudioBus.Sfx, sfxValue, value);
        private void SetMusic(float value) => SetVolume(AudioBus.Music, musicValue, value);
        private void SetUi(float value) => SetVolume(AudioBus.Ui, uiValue, value);

        private static void SetVolume(AudioBus bus, TMP_Text label, float value)
        {
            GamePreferences.SetVolume(bus, value);
            label.SetText("{0:0} %", value * 100f);
        }

        private void SetSensitivity(float value)
        {
            GamePreferences.SetSensitivity(value);
            sensitivityValue.SetText("{0:0} %", value * 100f);
        }
    }
}
