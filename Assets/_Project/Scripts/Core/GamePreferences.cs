using System;
using UnityEngine;

namespace BlackoutProtocol.Core
{
    public enum AudioBus : byte { Master, Sfx, Music, Ui }

    public static class GamePreferences
    {
        public const float MinimumSensitivity = 0.4f, MaximumSensitivity = 2f;
        private const string SensitivityKey = "Blackout.CameraSensitivity";
        private static readonly string[] AudioKeys = { "Blackout.Master", "Blackout.Sfx", "Blackout.Music", "Blackout.Ui" };
        private static readonly float[] Defaults = { 0.85f, 0.88f, 0.60f, 0.75f };
        private static readonly float[] Volumes = { 0.85f, 0.88f, 0.60f, 0.75f };
        public static event Action<AudioBus, float> VolumeChanged;
        public static float Sensitivity { get; private set; } = 1f;
        public static DifficultyLevel Difficulty { get; private set; }
        public static float Volume(AudioBus bus) => Volumes[(int)bus];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Load()
        {
            VolumeChanged = null;
            Difficulty = PlayerPrefs.GetInt("Blackout.Difficulty", 0) == 1 ? DifficultyLevel.Hard : DifficultyLevel.Normal;
            for (int i = 0; i < Volumes.Length; i++)
                Volumes[i] = Clean(PlayerPrefs.GetFloat(AudioKeys[i], Defaults[i]), Defaults[i], 0f, 1f);
            Sensitivity = Clean(PlayerPrefs.GetFloat(SensitivityKey, 1f), 1f, MinimumSensitivity, MaximumSensitivity);
        }

        public static void SetVolume(AudioBus bus, float value)
        {
            int slot = (int)bus;
            value = Clean(value, Defaults[slot], 0f, 1f);
            if (Volumes[slot] == value) return;
            Volumes[slot] = value;
            PlayerPrefs.SetFloat(AudioKeys[slot], value);
            VolumeChanged?.Invoke(bus, value);
        }

        public static void SetSensitivity(float value)
        {
            value = Clean(value, 1f, MinimumSensitivity, MaximumSensitivity);
            if (Sensitivity == value) return;
            Sensitivity = value;
            PlayerPrefs.SetFloat(SensitivityKey, value);
        }

        public static void Save() => PlayerPrefs.Save();

        public static void SetDifficulty(DifficultyLevel value)
        {
            Difficulty = value == DifficultyLevel.Hard ? DifficultyLevel.Hard : DifficultyLevel.Normal;
            PlayerPrefs.SetInt("Blackout.Difficulty", (int)Difficulty);
        }

        private static float Clean(float value, float fallback, float min, float max)
            => float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
    }
}
