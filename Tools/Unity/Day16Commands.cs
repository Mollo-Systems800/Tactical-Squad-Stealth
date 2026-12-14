using System;
using System.Collections.Generic;
using System.IO;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Day16Commands
{
    private const string Menu = "Assets/_Project/Scenes/01_MainMenu.unity";
    private const string Systems = "Assets/_Project/Scenes/10_M01_Systems.unity";

    public static void Apply()
    {
        InScene(Menu, scene => ConfigureScopes(scene));
        InScene(Systems, scene => ConfigureScopes(scene));
    }

    public static void Validate()
    {
        BlackoutProtocol.Editor.Day11Builder.Validate();
        BlackoutProtocol.Editor.Day12Builder.Validate();
        BlackoutProtocol.Editor.Day13Builder.Validate();
        BlackoutProtocol.Editor.Day14Builder.Validate();
        BlackoutProtocol.Editor.Day15Builder.Validate();
        InScene(Menu, scene => ValidateScopes(scene, 3));
        InScene(Systems, scene => ValidateScopes(scene, 6));
        Directory.CreateDirectory("Logs/Day16");
        File.WriteAllText("Logs/Day16/Validation.txt",
            "PASS: D1-D11 sandbox integration, D12 navigation assets, D13 mission, D14 art and bakes, D15 presentation, 9 configured modal input scopes.\n");
    }

    public static void Build()
    {
        Validate();
        Directory.CreateDirectory("Builds/Day16");
        Directory.CreateDirectory("Logs/Day16");
        var scenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.enabled) scenes.Add(scene.path);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            target = BuildTarget.StandaloneWindows64,
            locationPathName = "Builds/Day16/BlackoutProtocol.exe",
            options = BuildOptions.None
        });
        var summary = report.summary;
        File.WriteAllText("Logs/Day16/Build.txt",
            $"Windows x64 QA: {summary.result}\nBytes: {summary.totalSize}\nErrors: {summary.totalErrors}\nWarnings: {summary.totalWarnings}\nDuration: {summary.totalTime}\n");
        if (summary.result != BuildResult.Succeeded || summary.totalSize >= 1000000000)
            throw new InvalidOperationException("D16 Windows build failed its size or compilation gate.");
    }

    private static void InScene(string path, Action<Scene> action)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode first.");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))
                throw new InvalidOperationException("Save open scenes before applying QA fixes.");
        try { action(EditorSceneManager.OpenScene(path, OpenSceneMode.Single)); }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    private static void ConfigureScopes(Scene scene)
    {
        BlackoutProtocol.Editor.ModalScopeAuthoring.Configure(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save " + scene.path);
    }

    private static void ValidateScopes(Scene scene, int expected)
        => BlackoutProtocol.Editor.ModalScopeAuthoring.Validate(scene, expected);
}
