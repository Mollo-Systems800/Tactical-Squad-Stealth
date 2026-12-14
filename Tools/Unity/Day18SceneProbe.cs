using System.IO;
using BlackoutProtocol.Core;
using UnityEditor;
using UnityEngine;

public static class Day18SceneProbe
{
    public static void Run()
    {
        using var writer = new StreamWriter("Logs/Day18/SceneProbe.txt");
        foreach (string name in new[] { "MainMenu", "Mission01" })
        {
            var set = AssetDatabase.LoadAssetAtPath<SceneSet>("Assets/_Project/Settings/" + name + ".asset");
            if (set == null) { writer.WriteLine(name + " asset could not be loaded"); continue; }
            bool valid = set.Validate(out string error);
            writer.WriteLine(name + " count " + set.Count + " mode " + set.LoadMode + " valid " + valid + " error " + error);
            for (int i = 0; i < set.Count; i++) writer.WriteLine(set[i] + " streamable " + Application.CanStreamedLevelBeLoaded(set[i]));
        }
        EditorBuildSettings.RemoveConfigObject("com.unity.dt.app-ui");
        EditorBuildSettings.scenes = EditorBuildSettings.scenes;
        AssetDatabase.SaveAssets();
    }
}
