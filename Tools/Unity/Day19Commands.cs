using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEngine;

// Builds a separate diagnostic Player. Does not change scripting defines in project settings.
public static class Day19Commands
{
    public static void CopySupportFiles()
    {
        File.Copy("Tools/Start-Benchmark.cmd", "Builds/Day19QA/Start-Benchmark.cmd", true);
        File.Copy("Docs/Day19Benchmark.md", "Builds/Day19QA/README-Benchmark.md", true);
        File.Copy("Release/Kit/THIRD_PARTY_NOTICES.md", "Builds/Day19QA/THIRD_PARTY_NOTICES.md", true);
        const string source = "Release/Kit/LICENSES";
        foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            string destination = Path.Combine("Builds/Day19QA/LICENSES", Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy(file, destination, true);
        }
    }
    public static void ValidateIsolation()
    {
        Directory.CreateDirectory("Logs/Day19");
        var names = new List<string>();
        foreach (var assembly in CompilationPipeline.GetAssemblies(AssembliesType.Player))
        {
            if (assembly.name == "Game.Diagnostics")
                throw new InvalidOperationException("QA-only diagnostics must not be part of the normal Player graph.");
            if (assembly.name.StartsWith("Game.", StringComparison.Ordinal)) names.Add(assembly.name);
        }
        if (names.Count == 0) throw new InvalidOperationException("Player graph was empty.");
        names.Sort(StringComparer.Ordinal);
        File.WriteAllText("Logs/Day19/Isolation.txt", "PASS: BLACKOUT_BENCHMARK is absent from persistent Player defines; Game.Diagnostics is excluded from normal Player compilation.\n" + string.Join("\n", names));
    }
    public static void AuditLastBuild()
    {
        BuildReport build = BuildReport.GetLatestReport();
        if (build == null) throw new InvalidOperationException("No latest build report.");
        Directory.CreateDirectory("Logs/Day19");
        using var writer = new StreamWriter("Logs/Day19/BuildMessages.txt");
        foreach (BuildStep step in build.steps)
            foreach (BuildStepMessage message in step.messages)
                if (message.type == LogType.Warning || message.type == LogType.Error || message.type == LogType.Exception)
                    writer.WriteLine(step.name + " / " + message.content);
    }
    [Serializable]
    private sealed class Manifest
    {
        public string label = "D19-QA-benchmark", unity, result, utc;
        public string define = "BLACKOUT_BENCHMARK";
        public string note = "Instrumented QA Player, not the published D18 ZIP; no Development or auto-profiler flags.";
        public int errors, warnings, options;
        public long bytes;
    }

    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play Mode and finish compilation first.");
        string output = "Builds/Day19QA/BlackoutProtocol.exe";
        if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(output))).AvailableFreeSpace < 3L * 1024 * 1024 * 1024)
            throw new IOException("QA build requires 3 GiB free to avoid the Unity low-disk dialog.");
        var scenes = new List<string>(8);
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes) if (scene.enabled) scenes.Add(scene.path);
        if (scenes.Count != 8 || !scenes[0].EndsWith("00_Bootstrap.unity", StringComparison.Ordinal))
            throw new InvalidOperationException("Expected the unchanged eight D18 scenes and Bootstrap entry.");
        Directory.CreateDirectory("Builds/Day19QA"); Directory.CreateDirectory("Logs/Day19");
        string marker = "Builds/Day19QA/BenchmarkBuild.json";
        if (File.Exists(marker)) File.Delete(marker);
        BuildReport build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes.ToArray(), locationPathName = output, target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None, extraScriptingDefines = new[] { "BLACKOUT_BENCHMARK" }
        });
        var report = new Manifest
        {
            unity = Application.unityVersion, utc = DateTime.UtcNow.ToString("O"), result = build.summary.result.ToString(),
            errors = (int)build.summary.totalErrors, warnings = (int)build.summary.totalWarnings,
            options = (int)build.summary.options, bytes = (long)build.summary.totalSize
        };
        string json = JsonUtility.ToJson(report, true);
        File.WriteAllText("Logs/Day19/Build.json", json);
        AuditLastBuild();
        if (build.summary.result != BuildResult.Succeeded || report.errors != 0 || report.options != 0
            || report.bytes >= 1000000000 || !File.Exists("Builds/Day19QA/BlackoutProtocol_Data/Managed/Game.Diagnostics.dll"))
            throw new InvalidOperationException("QA build failed or diagnostics assembly was not included; see Logs/Day19/Build.json.");
        CopySupportFiles();
        File.WriteAllText(marker, json);
    }
}
