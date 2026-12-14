using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class Day20Commands
{
    [Serializable] private sealed class RenderingState
    {
        public bool automatic, flip;
        public string[] apis;
    }
    public static void ApplyPresentationFix()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        Directory.CreateDirectory("Logs/Day20");
        const string backup = "Logs/Day20/RenderingBefore.json";
        if (!File.Exists(backup))
        {
            GraphicsDeviceType[] previous = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            var names = new string[previous.Length];
            for (int i = 0; i < names.Length; i++) names[i] = previous[i].ToString();
            File.WriteAllText(backup, JsonUtility.ToJson(new RenderingState
            {
                automatic = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64),
                flip = PlayerSettings.useFlipModelSwapchain, apis = names
            }, true));
            File.Copy("ProjectSettings/ProjectSettings.asset", "Logs/Day20/RenderingBefore.asset", true);
        }
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12 });
        PlayerSettings.useFlipModelSwapchain = false;
        AssetDatabase.SaveAssets();
        ValidatePresentationFix();
    }
    public static void RestorePresentationSettings()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        RenderingState prior = JsonUtility.FromJson<RenderingState>(File.ReadAllText("Logs/Day20/RenderingBefore.json"));
        if (prior.apis == null || prior.apis.Length == 0) throw new InvalidOperationException("Invalid rendering backup.");
        var apis = new GraphicsDeviceType[prior.apis.Length];
        for (int i = 0; i < apis.Length; i++) apis[i] = (GraphicsDeviceType)Enum.Parse(typeof(GraphicsDeviceType), prior.apis[i]);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, apis);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, prior.automatic);
        PlayerSettings.useFlipModelSwapchain = prior.flip;
        AssetDatabase.SaveAssets();
    }
    public static void ValidatePresentationFix()
    {
        GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
        if (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64) || PlayerSettings.useFlipModelSwapchain
            || apis.Length != 2 || apis[0] != GraphicsDeviceType.Direct3D11 || apis[1] != GraphicsDeviceType.Direct3D12)
            throw new InvalidOperationException("Expected Windows x64 D3D11/BitBlt with D3D12 fallback.");
        File.WriteAllText("Logs/Day20/PresentationSettings.txt", "PASS: Windows x64 defaults to D3D11/BitBlt, D3D12 fallback. Resolution, render quality, gameplay metrics and OS/driver settings were not changed.\n");
    }
    [Serializable]
    private sealed class Manifest
    {
        public string label, unity, result, utc, define = "BLACKOUT_BENCHMARK";
        public string note = "QA-only. Development traces must not be compared to Release benchmark FPS.";
        public int errors, warnings, options;
        public long bytes;
        public bool frameTimingStats = true;
        public bool priorFrameTimingStats, restoredFrameTimingStats;
        public string target, version, scriptingBackend;
        public int buildOptions, sceneCount;
        public string[] graphicsApis;
        public bool useFlipModelSwapchain;
    }
    public static void BuildProfile() => Build(true);
    public static void BuildBenchmark() => Build(false);
    public static void BuildGame() => Build(false, true);
    public static void ValidateGameplay()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        BlackoutProtocol.Editor.Day11Builder.Validate();
        BlackoutProtocol.Editor.Day12Builder.Validate();
        BlackoutProtocol.Editor.Day13Builder.Validate();
        BlackoutProtocol.Editor.Day14Builder.Validate();
        BlackoutProtocol.Editor.Day15Builder.Validate();
        BlackoutProtocol.Editor.Day17Builder.Validate();
        ValidatePresentationFix();
        File.WriteAllText("Logs/Day20/GameplayValidation.txt", "PASS: accumulated scene/profile/gameplay authoring validators and presentation settings. Runtime regressions and external M5 gates are recorded separately.\n");
    }

    private static void Build(bool profile, bool game = false)
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play Mode and finish compilation first.");
        if (game) ValidateGameplay();
        string output = game ? "Builds/Day20" : profile ? "Builds/Day20Profile" : "Builds/Day20QA";
        if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(output))).AvailableFreeSpace < 3L * 1024 * 1024 * 1024)
            throw new IOException("QA build requires 3 GiB free.");
        var scenes = new List<string>(8);
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes) if (scene.enabled) scenes.Add(scene.path);
        if (scenes.Count != 8 || !scenes[0].EndsWith("00_Bootstrap.unity", StringComparison.Ordinal))
            throw new InvalidOperationException("Expected the unchanged eight gameplay scenes.");
        Directory.CreateDirectory(output); Directory.CreateDirectory("Logs/Day20");
        string marker = output + (game ? "/BuildManifest.json" : "/BenchmarkBuild.json");
        if (File.Exists(marker)) File.Delete(marker);
        bool previousTiming = PlayerSettings.enableFrameTimingStats;
        BuildReport build;
        try
        {
            PlayerSettings.enableFrameTimingStats = !game || previousTiming;
            build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(), locationPathName = output + "/BlackoutProtocol.exe",
                target = BuildTarget.StandaloneWindows64, extraScriptingDefines = game ? Array.Empty<string>() : new[] { "BLACKOUT_BENCHMARK" },
                options = profile ? BuildOptions.Development : BuildOptions.None
            });
        }
        finally { PlayerSettings.enableFrameTimingStats = previousTiming; AssetDatabase.SaveAssets(); }
        var manifest = new Manifest
        {
            label = game ? "v0.1-MVP-rc2" : profile ? "D20-QA-Profile" : "D20-QA-Release",
            unity = Application.unityVersion, utc = DateTime.UtcNow.ToString("O"), result = build.summary.result.ToString(),
            errors = (int)build.summary.totalErrors, warnings = (int)build.summary.totalWarnings,
            options = (int)build.summary.options, bytes = (long)build.summary.totalSize,
            priorFrameTimingStats = previousTiming, restoredFrameTimingStats = PlayerSettings.enableFrameTimingStats,
            frameTimingStats = !game || previousTiming, define = game ? "" : "BLACKOUT_BENCHMARK",
            target = build.summary.platform.ToString(), version = PlayerSettings.bundleVersion,
            scriptingBackend = PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone).ToString(),
            buildOptions = (int)build.summary.options, sceneCount = scenes.Count,
            useFlipModelSwapchain = PlayerSettings.useFlipModelSwapchain
        };
        GraphicsDeviceType[] configured = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
        manifest.graphicsApis = new string[configured.Length];
        for (int i = 0; i < configured.Length; i++) manifest.graphicsApis[i] = configured[i].ToString();
        if (game) manifest.note = "Release candidate: locally measured Windows presentation compatibility fix; external M5 certification remains pending.";
        string json = JsonUtility.ToJson(manifest, true);
        File.WriteAllText("Logs/Day20/Build" + (game ? "Game" : profile ? "Profile" : "Benchmark") + ".json", json);
        using (var writer = new StreamWriter("Logs/Day20/Build" + (game ? "Game" : profile ? "Profile" : "Benchmark") + "Messages.txt"))
            foreach (BuildStep step in build.steps)
                foreach (BuildStepMessage message in step.messages)
                    if (message.type == LogType.Warning || message.type == LogType.Error || message.type == LogType.Exception)
                        writer.WriteLine(step.name + " / " + message.content);
        bool hasDiagnostics = File.Exists(output + "/BlackoutProtocol_Data/Managed/Game.Diagnostics.dll");
        bool wrongInstrumentation = game ? hasDiagnostics : !hasDiagnostics;
        if (build.summary.result != BuildResult.Succeeded || manifest.errors != 0 || manifest.bytes >= 1000000000 || wrongInstrumentation)
            throw new InvalidOperationException("QA build failed; inspect Logs/Day20.");
        File.WriteAllText(marker, json);
    }
}
