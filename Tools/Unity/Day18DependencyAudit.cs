using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

public static class Day18DependencyAudit
{
    public static void PrepareCleanup()
    {
        var paths = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("", new[] { "Assets/_Project" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!AssetDatabase.IsValidFolder(path)) paths.Add(path);
        }
        foreach (string dependency in AssetDatabase.GetDependencies(paths.ToArray(), true))
            if (dependency.StartsWith("Packages/com.unity.ai.inference/", StringComparison.Ordinal)
                || dependency.StartsWith("Packages/com.unity.ai.assistant/", StringComparison.Ordinal)
                || dependency.StartsWith("Packages/com.unity.dt.app-ui/", StringComparison.Ordinal))
                throw new InvalidOperationException("Project depends on AI package content: " + dependency);
        Directory.CreateDirectory("Logs/Day18/DependencyBackup");
        foreach (string path in new[] { "Packages/manifest.json", "Packages/packages-lock.json", "ProjectSettings/EditorBuildSettings.asset" })
        {
            string backup = "Logs/Day18/DependencyBackup/" + Path.GetFileName(path);
            if (!File.Exists(backup)) File.Copy(path, backup);
        }
        EditorBuildSettings.RemoveConfigObject("com.unity.dt.app-ui");
        EditorBuildSettings.scenes = EditorBuildSettings.scenes;
        AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/Day18/DependencyAudit.txt", "PASS: " + paths.Count
            + " project assets inspected. No dependency on AI Assistant, Inference or App UI. Removed their unused build configuration. Backups preserved.\n");
    }
}
