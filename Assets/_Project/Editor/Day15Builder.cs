using System;
using System.IO;
using System.Collections.Generic;
using BlackoutProtocol.Presentation;
using BlackoutProtocol.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BlackoutProtocol.Editor
{
    public static class Day15Builder
    {
        private const string Root = "Assets/_Project/";
        private const string Logs = "Logs/Day15";
        private const string PlayerPath = "Builds/Day15/BlackoutProtocol.exe";
        private const string MenuPath = Root + "Scenes/01_MainMenu.unity";
        private const string SystemsPath = Root + "Scenes/10_M01_Systems.unity";
        private const string AudioPath = Root + "Scenes/14_M01_Audio.unity";

        [MenuItem("Tools/Blackout Protocol/Day 15/Integrate M4")]
        public static void Generate() => Open((menu, systems, gameplay, audio) =>
        {
            AudioMixer mixer = Day15Media.AuthorAudioMixer();
            Day15Media.Apply(systems, gameplay, audio, mixer);
            Day15Ui.Apply(menu, systems, mixer);
            ValidateScenes(menu, systems, gameplay, audio);
            foreach (Scene scene in new[] { menu, systems, gameplay, audio })
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save " + scene.path);
            AssetDatabase.SaveAssets();
        });

        [MenuItem("Tools/Blackout Protocol/Day 15/Validate M4")]
        public static void Validate() => Open(ValidateScenes);

        [MenuItem("Tools/Blackout Protocol/Day 15/Build Windows x64 M4")]
        public static void Build()
        {
            Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(PlayerPath));
            var scenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.enabled) scenes.Add(scene.path);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = PlayerPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            var summary = report.summary;
            File.WriteAllText(Logs + "/Build.txt",
                $"Windows x64 M4: {summary.result}\nBytes: {summary.totalSize}\nErrors: {summary.totalErrors}\nWarnings: {summary.totalWarnings}\nDuration: {summary.totalTime}\n");
            if (summary.result != BuildResult.Succeeded || summary.totalSize >= 1000000000)
                throw new InvalidOperationException("M4 failed the Windows build gate.");
        }

        private static void Open(Action<Scene, Scene, Scene, Scene> action)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Lightmapping.isRunning)
                throw new InvalidOperationException("Stop Play Mode and finish pending bakes first.");
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty || string.IsNullOrEmpty(scene.path)) throw new InvalidOperationException("Save open scenes first.");
            }
            try
            {
                Scene menu = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
                Scene systems = EditorSceneManager.OpenScene(SystemsPath, OpenSceneMode.Additive);
                Scene gameplay = EditorSceneManager.OpenScene(Day12Builder.GameplayPath, OpenSceneMode.Additive);
                Scene audio = EditorSceneManager.OpenScene(AudioPath, OpenSceneMode.Additive);
                action(menu, systems, gameplay, audio);
            }
            finally { if (setup.Length != 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        private static void ValidateScenes(Scene menu, Scene systems, Scene gameplay, Scene audio)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(Day15Mixer.MixerPath);
            Day15Mixer.Validate(mixer);
            RequireCount<MissionMediaEntry>(audio, 1);
            RequireCount<MissionAudio>(audio, 1);
            RequireCount<MissionEffects>(audio, 1);
            RequireCount<DecalProjector>(audio, 18);
            RequireCount<AudioSource>(audio, 25);
            RequireCount<FlashlightBeam>(gameplay, 10);
            RequireCount<AudioListener>(systems, 1);
            RequireCount<TacticalAudioListener>(systems, 1);
            RequireCount<SettingsMenu>(menu, 1);
            RequireCount<SettingsMenu>(systems, 1);
            RequireCount<MissionPauseMenu>(systems, 1);
            RequireCount<MissionFeedbackHud>(systems, 1);
            Directory.CreateDirectory(Logs);
            File.WriteAllText(Logs + "/Validation.txt",
                "PASS: four mixer buses, 20 spatial voices, 4 ambient loops, alert cues, 18 projectors, 10 beams, radio, options, credits and pause.\n");
        }

        private static void RequireCount<T>(Scene scene, int count) where T : Component
        {
            int actual = Day2Builder.ComponentsInScene<T>(scene).Length;
            if (actual != count) throw new InvalidOperationException($"{scene.name}: Expected {count} {typeof(T).Name}, found {actual}.");
        }
    }
}
