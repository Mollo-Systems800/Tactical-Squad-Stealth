using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class Day17Commands
{
    public static void Apply() => BlackoutProtocol.Editor.Day17Builder.Generate();
    public static void Validate() => BlackoutProtocol.Editor.Day17Builder.Validate();
    public static void Build()
    {
        Validate();
        Directory.CreateDirectory("Builds/Day17"); Directory.CreateDirectory("Logs/Day17");
        var scenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes) if (scene.enabled) scenes.Add(scene.path);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes.ToArray(), locationPathName = "Builds/Day17/BlackoutProtocol.exe",
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
        });
        var summary = report.summary;
        File.WriteAllText("Logs/Day17/Build.txt", $"Windows x64 D17: {summary.result}\nBytes: {summary.totalSize}\nErrors: {summary.totalErrors}\nWarnings: {summary.totalWarnings}\nDuration: {summary.totalTime}\n");
        if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0 || summary.totalSize >= 1000000000)
            throw new InvalidOperationException("D17 failed the Windows build gate.");
    }
}
