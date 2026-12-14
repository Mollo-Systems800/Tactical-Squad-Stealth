using System;
using System.IO;
using System.Linq;
using BlackoutProtocol.Editor;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BlackoutProtocol.Editor
{
    public static class PlaytestBuildCommand
    {
        private const string OutputDirectory = "Builds/Playtest-DoorFix-20261214";
        private const string Version = "0.2.0-alpha.3";

        [Serializable]
        private sealed class Manifest
        {
            public string product = "Blackout Protocol";
            public string version = Version;
            public string unity;
            public string result;
            public string target;
            public string utc;
            public int scenes;
            public int errors;
            public int warnings;
            public long bytes;
        }

        [MenuItem("Tools/Blackout Protocol/Build/Playtest 0.2.0-alpha.3 (Door and HUD)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Unity must be idle and compiled before building.");

            CampaignBuilder.Validate();
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length != 53 || !scenes[0].EndsWith("00_Bootstrap.unity", StringComparison.Ordinal))
                throw new InvalidOperationException("Campaign build graph failed validation.");

            string executable = Path.Combine(OutputDirectory, "BlackoutProtocol.exe");
            if (File.Exists(executable))
                throw new InvalidOperationException("Refusing to overwrite an existing playtest build.");

            Directory.CreateDirectory(OutputDirectory);
            string previousVersion = PlayerSettings.bundleVersion;
            bool previousFrameTiming = PlayerSettings.enableFrameTimingStats;
            BuildReport report;
            try
            {
                PlayerSettings.bundleVersion = Version;
                PlayerSettings.enableFrameTimingStats = false;
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = executable,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                    extraScriptingDefines = Array.Empty<string>()
                });
            }
            finally
            {
                PlayerSettings.bundleVersion = previousVersion;
                PlayerSettings.enableFrameTimingStats = previousFrameTiming;
                AssetDatabase.SaveAssets();
            }

            var manifest = new Manifest
            {
                unity = Application.unityVersion,
                result = report.summary.result.ToString(),
                target = report.summary.platform.ToString(),
                utc = DateTime.UtcNow.ToString("O"),
                scenes = scenes.Length,
                errors = (int)report.summary.totalErrors,
                warnings = (int)report.summary.totalWarnings,
                bytes = (long)report.summary.totalSize
            };
            File.WriteAllText(Path.Combine(OutputDirectory, "BuildManifest.json"), JsonUtility.ToJson(manifest, true));

            string managed = Path.Combine(OutputDirectory, "BlackoutProtocol_Data", "Managed");
            if (report.summary.result != BuildResult.Succeeded || manifest.errors != 0 || !File.Exists(executable)
                || File.Exists(Path.Combine(managed, "Game.Diagnostics.dll"))
                || File.Exists(Path.Combine(managed, "Game.PlayModeTests.dll")))
                throw new InvalidOperationException("Playtest build failed a release gate. Inspect the Unity build report.");

            Debug.Log("PLAYTEST_BUILD_SUCCEEDED " + JsonUtility.ToJson(manifest));
        }
    }
}
