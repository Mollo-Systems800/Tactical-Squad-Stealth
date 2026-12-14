using BlackoutProtocol.Editor;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class CampaignCommands
{
    public static void Generate() => CampaignBuilder.Generate();
    public static void Validate() => CampaignBuilder.Validate();
    public static void RefreshPresentation() => CampaignBuilder.RefreshPresentation();

    [Serializable]
    private sealed class Manifest
    {
        public string label="v0.2.0-campaign-alpha1", unity, utc, result, target, version;
        public int errors,warnings,buildOptions,sceneCount;
        public long bytes;
        public string note="Ten-level playable blockout campaign. Original M01 retained. Human difficulty balancing and reference-hardware performance certification pending.";
    }

    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new InvalidOperationException("Editor must be stopped and compiled.");
        CampaignBuilder.Validate();
        var scenes=new List<string>();
        foreach(var scene in EditorBuildSettings.scenes) if(scene.enabled) scenes.Add(scene.path);
        if(scenes.Count!=53 || !scenes[0].EndsWith("00_Bootstrap.unity",StringComparison.Ordinal)) throw new InvalidOperationException("Invalid campaign build graph.");
        Directory.CreateDirectory("Builds/Campaign"); Directory.CreateDirectory("Logs/Campaign");
        string marker="Builds/Campaign/BuildManifest.json";
        if(File.Exists(marker)) File.Delete(marker);
        string previousVersion=PlayerSettings.bundleVersion;
        bool previousTiming=PlayerSettings.enableFrameTimingStats;
        BuildReport report;
        try
        {
            PlayerSettings.bundleVersion="0.2.0-alpha.1"; PlayerSettings.enableFrameTimingStats=false;
            report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes.ToArray(), locationPathName="Builds/Campaign/BlackoutProtocol.exe",
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.None,extraScriptingDefines=Array.Empty<string>()
            });
        }
        finally { PlayerSettings.bundleVersion=previousVersion; PlayerSettings.enableFrameTimingStats=previousTiming; AssetDatabase.SaveAssets(); }
        var manifest=new Manifest
        {
            unity=Application.unityVersion,utc=DateTime.UtcNow.ToString("O"),result=report.summary.result.ToString(),
            target=report.summary.platform.ToString(),version="0.2.0-alpha.1",errors=(int)report.summary.totalErrors,
            warnings=(int)report.summary.totalWarnings,buildOptions=(int)report.summary.options,sceneCount=scenes.Count,bytes=(long)report.summary.totalSize
        };
        string json=JsonUtility.ToJson(manifest,true); File.WriteAllText("Logs/Campaign/Build.json",json);
        using(var writer=new StreamWriter("Logs/Campaign/BuildMessages.txt"))
            foreach(var step in report.steps) foreach(var message in step.messages)
                if(message.type==LogType.Warning || message.type==LogType.Error || message.type==LogType.Exception) writer.WriteLine(step.name+" / "+message.content);
        if(report.summary.result!=BuildResult.Succeeded || manifest.errors!=0 || manifest.bytes>=1000000000
            || File.Exists("Builds/Campaign/BlackoutProtocol_Data/Managed/Game.Diagnostics.dll")
            || File.Exists("Builds/Campaign/BlackoutProtocol_Data/Managed/Game.PlayModeTests.dll"))
            throw new InvalidOperationException("Campaign build failed its release gates; inspect Logs/Campaign.");
        File.WriteAllText(marker,json);
    }
}
