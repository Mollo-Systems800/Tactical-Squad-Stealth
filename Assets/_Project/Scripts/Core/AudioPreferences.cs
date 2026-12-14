using UnityEngine;
using UnityEngine.Audio;

namespace BlackoutProtocol.Core
{
    [DisallowMultipleComponent]
    public sealed class AudioPreferences : MonoBehaviour
    {
        private static readonly string[] Names = { "MasterDb", "SfxDb", "MusicDb", "UiDb" };
        [SerializeField] private AudioMixer mixer;
        private bool started;

        private void OnEnable()
        {
            GamePreferences.VolumeChanged += OnVolume;
            if (started) Apply();
        }

        private void OnDisable() => GamePreferences.VolumeChanged -= OnVolume;
        private void Start() { started = true; Apply(); }

        private void Apply()
        {
            for (int i = 0; i < Names.Length; i++) OnVolume((AudioBus)i, GamePreferences.Volume((AudioBus)i));
        }

        private void OnVolume(AudioBus bus, float volume)
        {
            if (!started || mixer == null) return;
            mixer.SetFloat(Names[(int)bus], volume < 0.0001f ? -80f : 20f * Mathf.Log10(volume));
        }
    }
}
