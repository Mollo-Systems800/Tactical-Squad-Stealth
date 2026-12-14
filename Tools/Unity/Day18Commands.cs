using System;
using System.Collections.Generic;
using System.IO;
using BlackoutProtocol.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Release tooling stays outside Assets and does not ship in the Player.
public static class Day18Commands
{
    private const string Root = "Assets/_Project/";
    public const string Output = "Builds/Day18/BlackoutProtocol.exe";
    private const string Logs = "Logs/Day18";

    [Serializable]
    private sealed class ReleaseBuild
    {
        public string label, version, unity, utc, target, result, scriptingBackend, executable;
        public int buildOptions, errors, warnings, sceneCount;
        public long bytes;
        public double seconds;
        public string[] scenes;
    }

    public static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play Mode and finish compilation before release validation.");
        BlackoutProtocol.Editor.Day11Builder.Validate();
        BlackoutProtocol.Editor.Day12Builder.Validate();
        BlackoutProtocol.Editor.Day13Builder.Validate();
        BlackoutProtocol.Editor.Day14Builder.Validate();
        BlackoutProtocol.Editor.Day15Builder.Validate();
        BlackoutProtocol.Editor.Day17Builder.Validate();
        var scenes = Scenes();
        if (scenes.Length != 8 || scenes[0] != Root + "Scenes/00_Bootstrap.unity")
            throw new InvalidOperationException("Release must start at Bootstrap and contain the eight configured scenes.");
        foreach (string name in new[] { "MainMenu", "Mission01" })
        {
            var set = AssetDatabase.LoadAssetAtPath<SceneSet>(Root + "Settings/" + name + ".asset");
            int expectedCount = name == "MainMenu" ? 1 : 5;
            var expectedMode = name == "MainMenu" ? UnityEngine.SceneManagement.LoadSceneMode.Single : UnityEngine.SceneManagement.LoadSceneMode.Additive;
            if (set == null || set.Count != expectedCount || set.LoadMode != expectedMode)
                throw new InvalidOperationException("Invalid release scene set " + name);
            var unique = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < set.Count; i++)
                if (Array.IndexOf(scenes, set[i]) < 0 || !unique.Add(set[i]))
                    throw new InvalidOperationException("Scene set has a duplicate or disabled build scene: " + set[i]);
        }
        // CanStreamedLevelBeLoaded is a runtime check and returns false here in Edit Mode.
        EditorBuildSettings.RemoveConfigObject("com.unity.dt.app-ui");
        EditorBuildSettings.scenes = EditorBuildSettings.scenes;
        Directory.CreateDirectory(Logs);
        File.WriteAllText(Logs + "/Validation.txt", "PASS: accumulated D1-D17 validators, Normal/Hard profiles, modal gates, baked mission, eight scenes and Bootstrap entry. Sandbox retained as existing optional training destination. Human KPI and clean-machine gates are tracked separately.\n");
    }

    public static void Build()
    {
        Validate();
        string drive = Path.GetPathRoot(Path.GetFullPath(Output));
        if (new DriveInfo(drive).AvailableFreeSpace < 3L * 1024 * 1024 * 1024)
            throw new IOException("Release build needs at least 3 GiB of free workspace disk space to avoid Unity's low-disk dialog.");
        Directory.CreateDirectory(Path.GetDirectoryName(Output));
        string committedManifest = Path.Combine(Path.GetDirectoryName(Output), "BuildManifest.json");
        // A failed rebuild must not leave an earlier success marker next to partially replaced files.
        if (File.Exists(committedManifest)) File.Delete(committedManifest);
        string[] scenes = Scenes();
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        BuildSummary summary = report.summary;
        var manifest = new ReleaseBuild
        {
            label = "v0.1-MVP-rc1", version = PlayerSettings.bundleVersion,
            unity = Application.unityVersion, utc = DateTime.UtcNow.ToString("O"),
            target = summary.platform.ToString(), result = summary.result.ToString(),
            scriptingBackend = PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone).ToString(),
            executable = Output, buildOptions = (int)summary.options,
            errors = (int)summary.totalErrors, warnings = (int)summary.totalWarnings,
            bytes = (long)summary.totalSize, seconds = summary.totalTime.TotalSeconds,
            sceneCount = scenes.Length, scenes = scenes
        };
        string json = JsonUtility.ToJson(manifest, true);
        File.WriteAllText(Logs + "/Build.json", json);
        File.WriteAllText(Logs + "/Build.txt", $"Windows x64 Release: {summary.result}\nBytes: {summary.totalSize}\nErrors: {summary.totalErrors}\nWarnings: {summary.totalWarnings}\nOptions: {summary.options}\nDuration: {summary.totalTime}\n");
        BuildOptions forbidden = BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.ConnectWithProfiler
            | BuildOptions.EnableDeepProfilingSupport | BuildOptions.AutoRunPlayer;
        if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0 || summary.totalSize >= 1000000000
            || (summary.options & forbidden) != 0)
            throw new InvalidOperationException("Release failed compilation, size or non-development build gates. See Logs/Day18/Build.json.");
        File.WriteAllText(committedManifest, json);
    }

    private static string[] Scenes()
    {
        var scenes = new List<string>(8);
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.enabled) scenes.Add(scene.path);
        return scenes.ToArray();
    }
}
