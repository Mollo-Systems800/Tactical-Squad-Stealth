using System;
using System.IO;
using BlackoutProtocol.UI;
using BlackoutProtocol.Squad;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Day18UiRepair
{
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before repairing saved UI.");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes before UI repair.");
        int changed = 0, worldHuds = 0;
        try
        {
            foreach (string path in new[] { "Assets/_Project/Scenes/02_Sandbox_Dev.unity", "Assets/_Project/Scenes/10_M01_Systems.unity", "Assets/_Project/Scenes/13_M01_Gameplay.unity" })
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (GameObject root in scene.GetRootGameObjects())
                foreach (DetectionIndicator indicator in root.GetComponentsInChildren<DetectionIndicator>(true))
                {
                    TMP_Text symbol = indicator.GetComponentInChildren<TMP_Text>(true);
                    if (symbol == null || symbol.name != "Symbol") throw new InvalidOperationException("Missing detection symbol.");
                    symbol.fontSize = 30f;
                    symbol.ForceMeshUpdate(true);
                    if (PrefabUtility.IsPartOfPrefabInstance(symbol)) PrefabUtility.RecordPrefabInstancePropertyModifications(symbol);
                    EditorUtility.SetDirty(symbol);
                    changed++;
                }
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                    {
                        if (canvas.name != "OperatorWorldHud" || canvas.GetComponentInParent<Operator>(true) == null) continue;
                        ((RectTransform)canvas.transform).anchoredPosition3D = Vector3.up * 3.6f;
                        EditorUtility.SetDirty(canvas.transform);
                        if (PrefabUtility.IsPartOfPrefabInstance(canvas.transform)) PrefabUtility.RecordPrefabInstancePropertyModifications(canvas.transform);
                        worldHuds++;
                    }
                    foreach (MissionTutorial tutorial in root.GetComponentsInChildren<MissionTutorial>(true))
                    {
                        var rect = (RectTransform)tutorial.transform;
                        rect.anchorMin = new Vector2(0.27f, 0.29f); rect.anchorMax = new Vector2(0.73f, 0.39f);
                        rect.offsetMin = rect.offsetMax = Vector2.zero;
                        EditorUtility.SetDirty(rect);
                    }
                    foreach (SquadHud hud in root.GetComponentsInChildren<SquadHud>(true))
                    {
                        var fields = new SerializedObject(hud);
                        if (fields.FindProperty("columnStatus").objectReferenceValue is TMP_Text status)
                        {
                            status.rectTransform.anchorMin = new Vector2(0.82f, 0.145f);
                            status.rectTransform.anchorMax = new Vector2(0.98f, 0.185f);
                            status.rectTransform.offsetMin = status.rectTransform.offsetMax = Vector2.zero;
                            EditorUtility.SetDirty(status.rectTransform);
                        }
                    }
                }
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save UI repair " + path);
            }
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        Directory.CreateDirectory("Logs/Day18");
        if (worldHuds != 6) throw new InvalidOperationException("Expected six operator world HUDs across sandbox and M01, found " + worldHuds);
        File.WriteAllText("Logs/Day18/UiRepair.txt", "Detection symbol sizing repaired in " + changed + " saved indicators; " + worldHuds + " operator world HUDs moved, including inactive additive roots. Tutorial moved below planning banner; column status moved above bottom buttons.\n");
    }
}
