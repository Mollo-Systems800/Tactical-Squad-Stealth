using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEngine;
using UnityEngine.Rendering;

// QA-only builds. The public rc2 candidate and its release manifest are never overwritten.
public static class Day21Commands
{
    public static void BuildProfile() => Build(true);
    public static void BuildBenchmark() => Build(false);

    public static void ValidateIsolation()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Wait for Edit Mode and compilation to finish.");
        var names = new List<string>();
        foreach (var assembly in CompilationPipeline.GetAssemblies(AssembliesType.Player))
        {
            if (!assembly.name.StartsWith("Game.", StringComparison.Ordinal)) continue;
            if (assembly.name == "Game.Diagnostics") throw new InvalidOperationException("Diagnostics leaked into the normal Player graph.");
            // Unity includes the optional PlayMode test assembly in this graph, but excludes it from normal builds.
            if (assembly.name == "Game.PlayModeTests") continue;
            names.Add(assembly.name);
            foreach (var reference in assembly.assemblyReferences)
                if (reference.name == "Game.Diagnostics" || assembly.name == "Game.Core" && reference.name.StartsWith("Game.", StringComparison.Ordinal))
                    throw new InvalidOperationException("Unexpected gameplay dependency: " + assembly.name + " -> " + reference.name);
        }
        if (names.Count != 9) throw new InvalidOperationException("Expected nine normal gameplay assemblies: " + string.Join(", ", names));
        Directory.CreateDirectory("Logs/Day21");
        File.WriteAllText("Logs/Day21/Isolation.txt", "PASS: nine normal gameplay assemblies; no Diagnostics or Core-to-gameplay dependency.\n" + string.Join("\n", names));
    }

    private static void Build(bool profile)
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play Mode and finish compilation first.");
        var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
        if (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64) || PlayerSettings.useFlipModelSwapchain
            || apis.Length != 2 || apis[0] != GraphicsDeviceType.Direct3D11 || apis[1] != GraphicsDeviceType.Direct3D12)
            throw new InvalidOperationException("Expected the accepted D20 D3D11/BitBlt configuration.");
        string output = profile ? "Builds/Day21Profile" : "Builds/Day21QA";
        if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(output))).AvailableFreeSpace < 4L * 1024 * 1024 * 1024)
            throw new IOException("QA build and bounded traces require 4 GiB free.");
        var scenes = new List<string>(8);
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes) if (scene.enabled) scenes.Add(scene.path);
        if (scenes.Count != 8 || !scenes[0].EndsWith("00_Bootstrap.unity", StringComparison.Ordinal))
            throw new InvalidOperationException("Expected the unchanged eight scenes with Bootstrap first.");
        Directory.CreateDirectory(output); Directory.CreateDirectory("Logs/Day21");
        string marker = output + "/BenchmarkBuild.json";
        if (File.Exists(marker)) File.Delete(marker);
        bool previousTiming = PlayerSettings.enableFrameTimingStats;
        BuildReport build;
        try
        {
            PlayerSettings.enableFrameTimingStats = true;
            build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(), locationPathName = output + "/BlackoutProtocol.exe",
                target = BuildTarget.StandaloneWindows64, extraScriptingDefines = new[] { "BLACKOUT_BENCHMARK" },
                options = profile ? BuildOptions.Development : BuildOptions.None
            });
        }
        finally { PlayerSettings.enableFrameTimingStats = previousTiming; AssetDatabase.SaveAssets(); }
        var manifest = new
        {
            label = profile ? "D21-QA-Profile" : "D21-QA-Release", diagnosticProtocol = 2,
            unity = Application.unityVersion, utc = DateTime.UtcNow.ToString("O"), result = build.summary.result.ToString(),
            errors = (int)build.summary.totalErrors, warnings = (int)build.summary.totalWarnings,
            options = (int)build.summary.options, bytes = (long)build.summary.totalSize, define = "BLACKOUT_BENCHMARK",
            frameTimingStats = true, priorFrameTimingStats = previousTiming,
            restoredFrameTimingStats = PlayerSettings.enableFrameTimingStats,
            graphicsApis = new[] { apis[0].ToString(), apis[1].ToString() }, useFlipModelSwapchain = false,
            note = "QA only. Frame identity metadata is available in Development traces. Never distribute this as the public release."
        };
        string json = Newtonsoft.Json.JsonConvert.SerializeObject(manifest, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText("Logs/Day21/Build" + (profile ? "Profile" : "Benchmark") + ".json", json);
        using (var writer = new StreamWriter("Logs/Day21/Build" + (profile ? "Profile" : "Benchmark") + "Messages.txt"))
            foreach (BuildStep step in build.steps)
                foreach (BuildStepMessage message in step.messages)
                    if (message.type == LogType.Warning || message.type == LogType.Error || message.type == LogType.Exception)
                        writer.WriteLine(step.name + " / " + message.content);
        if (build.summary.result != BuildResult.Succeeded || manifest.errors != 0 || manifest.bytes >= 1000000000
            || !File.Exists(output + "/BlackoutProtocol_Data/Managed/Game.Diagnostics.dll"))
            throw new InvalidOperationException("QA build failed; inspect Logs/Day21.");
        File.WriteAllText(marker, json);
    }
}
