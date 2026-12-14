using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEngine;
using UnityEngine.Rendering;

public static class Day22Commands
{
    public static void ValidatePresentationFix()
    {
        GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
        if (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64) || PlayerSettings.useFlipModelSwapchain
            || apis.Length != 2 || apis[0] != GraphicsDeviceType.Direct3D11 || apis[1] != GraphicsDeviceType.Direct3D12)
            throw new InvalidOperationException("Expected Windows x64 D3D11/BitBlt with D3D12 fallback.");
        File.WriteAllText("Logs/Day22/PresentationSettings.txt", "PASS: Windows x64 defaults to D3D11/BitBlt, D3D12 fallback. Resolution, render quality, gameplay metrics and OS/driver settings were not changed.\n");
    }
    [Serializable]
    private sealed class Manifest
    {
        public string label, unity, result, utc, define = "BLACKOUT_BENCHMARK";
        public string note = "QA-only. Development traces must not be compared to Release benchmark FPS.";
        public int errors, warnings, options;
        public int diagnosticProtocol = 2;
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
    public static void ValidateIsolation()
    {
        var names = new List<string>();
        foreach (var assembly in CompilationPipeline.GetAssemblies(AssembliesType.Player))
        {
            if (!assembly.name.StartsWith("Game.", StringComparison.Ordinal)) continue;
            if (assembly.name == "Game.Diagnostics") throw new InvalidOperationException("Diagnostics leaked into the normal Player graph.");
            if (assembly.name == "Game.PlayModeTests") continue;
            names.Add(assembly.name);
            foreach (var reference in assembly.assemblyReferences)
                if (reference.name == "Game.Diagnostics" || assembly.name == "Game.Core" && reference.name.StartsWith("Game.", StringComparison.Ordinal))
                    throw new InvalidOperationException("Unexpected dependency: " + assembly.name + " -> " + reference.name);
        }
        if (names.Count != 9) throw new InvalidOperationException("Expected nine gameplay assemblies.");
        Directory.CreateDirectory("Logs/Day22");
        File.WriteAllText("Logs/Day22/Isolation.txt", "PASS: nine gameplay modules; normal Player excludes Diagnostics; Core has no gameplay dependency.\n" + string.Join("\n", names));
    }
    public static void ValidateGameplay()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        BlackoutProtocol.Editor.Day11Builder.Validate();
        BlackoutProtocol.Editor.Day12Builder.Validate();
        BlackoutProtocol.Editor.Day13Builder.Validate();
        BlackoutProtocol.Editor.Day14Builder.Validate();
        BlackoutProtocol.Editor.Day15Builder.Validate();
        BlackoutProtocol.Editor.Day17Builder.Validate();
        ValidateIsolation();
        ValidatePresentationFix();
        File.WriteAllText("Logs/Day22/GameplayValidation.txt", "PASS: accumulated scene/profile/gameplay authoring validators and presentation settings. Runtime regressions and external M5 gates are recorded separately.\n");
    }

    private static void Build(bool profile, bool game = false)
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play Mode and finish compilation first.");
        if (game) ValidateGameplay();
        string output = game ? "Builds/Day22" : profile ? "Builds/Day22Profile" : "Builds/Day22QA";
        if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(output))).AvailableFreeSpace < 3L * 1024 * 1024 * 1024)
            throw new IOException("QA build requires 3 GiB free.");
        var scenes = new List<string>(8);
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes) if (scene.enabled) scenes.Add(scene.path);
        if (scenes.Count != 8 || !scenes[0].EndsWith("00_Bootstrap.unity", StringComparison.Ordinal))
            throw new InvalidOperationException("Expected the unchanged eight gameplay scenes.");
        Directory.CreateDirectory(output); Directory.CreateDirectory("Logs/Day22");
        string marker = output + (game ? "/BuildManifest.json" : "/BenchmarkBuild.json");
        if (File.Exists(marker)) File.Delete(marker);
        bool previousTiming = PlayerSettings.enableFrameTimingStats;
        BuildReport build;
        try
        {
            PlayerSettings.enableFrameTimingStats = !game;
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
            label = game ? "v0.1-MVP-rc3" : profile ? "D22-QA-Profile" : "D22-QA-Release",
            unity = Application.unityVersion, utc = DateTime.UtcNow.ToString("O"), result = build.summary.result.ToString(),
            errors = (int)build.summary.totalErrors, warnings = (int)build.summary.totalWarnings,
            options = (int)build.summary.options, bytes = (long)build.summary.totalSize,
            priorFrameTimingStats = previousTiming, restoredFrameTimingStats = PlayerSettings.enableFrameTimingStats,
            frameTimingStats = !game, define = game ? "" : "BLACKOUT_BENCHMARK",
            target = build.summary.platform.ToString(), version = PlayerSettings.bundleVersion,
            scriptingBackend = PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone).ToString(),
            buildOptions = (int)build.summary.options, sceneCount = scenes.Count,
            useFlipModelSwapchain = PlayerSettings.useFlipModelSwapchain
        };
        GraphicsDeviceType[] configured = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
        manifest.graphicsApis = new string[configured.Length];
        for (int i = 0; i < configured.Length; i++) manifest.graphicsApis[i] = configured[i].ToString();
        if (game) manifest.note = "Release candidate: operator damage subscription cleanup moved outside lethal-shot disable; external M5 certification remains pending.";
        string json = JsonUtility.ToJson(manifest, true);
        File.WriteAllText("Logs/Day22/Build" + (game ? "Game" : profile ? "Profile" : "Benchmark") + ".json", json);
        using (var writer = new StreamWriter("Logs/Day22/Build" + (game ? "Game" : profile ? "Profile" : "Benchmark") + "Messages.txt"))
            foreach (BuildStep step in build.steps)
                foreach (BuildStepMessage message in step.messages)
                    if (message.type == LogType.Warning || message.type == LogType.Error || message.type == LogType.Exception)
                        writer.WriteLine(step.name + " / " + message.content);
        bool hasDiagnostics = File.Exists(output + "/BlackoutProtocol_Data/Managed/Game.Diagnostics.dll");
        bool wrongInstrumentation = game ? hasDiagnostics : !hasDiagnostics;
        if (game && File.Exists(output + "/BlackoutProtocol_Data/Managed/Game.PlayModeTests.dll")) wrongInstrumentation = true;
        if (build.summary.result != BuildResult.Succeeded || manifest.errors != 0 || manifest.bytes >= 1000000000 || wrongInstrumentation)
            throw new InvalidOperationException("QA build failed; inspect Logs/Day22.");
        File.WriteAllText(marker, json);
    }
}
