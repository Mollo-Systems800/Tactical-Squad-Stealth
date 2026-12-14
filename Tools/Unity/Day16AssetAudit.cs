using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Day16AssetAudit
{
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before auditing saved assets.");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))
                throw new InvalidOperationException("Save open scenes before auditing saved assets.");

        var checkedGuids = new Dictionary<string, bool>();
        var failures = new List<string>();
        var pattern = new Regex(@"guid:\s*([0-9a-f]{32})");
        int assets = 0, scenes = 0, objects = 0;
        foreach (string path in AssetDatabase.GetAllAssetPaths())
        {
            if (!path.StartsWith("Assets/_Project/", StringComparison.Ordinal)) continue;
            string extension = Path.GetExtension(path);
            if (extension != ".prefab" && extension != ".unity" && extension != ".asset"
                && extension != ".mat" && extension != ".controller" && extension != ".anim") continue;
            using var reader = File.OpenText(path);
            if (reader.ReadLine() != "%YAML 1.1") continue;
            assets++;
            foreach (Match match in pattern.Matches(reader.ReadToEnd()))
            {
                string guid = match.Groups[1].Value;
                if (guid.StartsWith("0000000000000000", StringComparison.Ordinal)) continue;
                if (!checkedGuids.TryGetValue(guid, out bool valid))
                {
                    valid = !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid));
                    checkedGuids.Add(guid, valid);
                }
                if (!valid) failures.Add("Unresolved GUID " + guid + " in " + path);
            }
        }

        try
        {
            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                if (!buildScene.enabled) continue;
                Scene scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
                scenes++;
                foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                {
                    objects++;
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject) != 0)
                        failures.Add("Missing script in " + buildScene.path + " on " + item.name);
                }
            }
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }

        Directory.CreateDirectory("Logs/Day16");
        var report = new List<string>
        {
            $"{assets} serialized project assets, {checkedGuids.Count} external GUIDs, {scenes} build scenes, {objects} scene objects.",
            "Missing references or scripts: " + failures.Count
        };
        report.AddRange(failures);
        File.WriteAllLines("Logs/Day16/AssetAudit.txt", report);
        if (failures.Count > 0) throw new InvalidOperationException("Inspect Logs/Day16/AssetAudit.txt.");
    }
}
