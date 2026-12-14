using System;
using System.IO;
using System.Reflection;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Editor-only visual QA, kept outside Assets. All recorded attempts are Automated.
public static class Day17Preview
{
    private static int stage;
    private static double next, deadline;
    private static bool running;
    private static readonly System.Collections.Generic.List<string> Layout = new System.Collections.Generic.List<string>();
    public static void Capture()
    {
        if (!EditorApplication.isPlaying || running) throw new InvalidOperationException("Enter Play Mode first.");
        Directory.CreateDirectory("Logs/Day17"); Layout.Clear(); stage = 0; running = true;
        deadline = EditorApplication.timeSinceStartup + 90d; next = 0d;
        SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
        EditorApplication.update += Tick;
    }
    private static void Tick()
    {
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (!EditorApplication.isPlaying || now > deadline) throw new InvalidOperationException("Preview timed out at stage " + stage);
            if (now < next) return;
            if (stage == 0)
            {
                if (GameManager.Instance == null || GameManager.Instance.Scenes.IsLoading || SceneManager.GetActiveScene().name != "01_MainMenu") return;
                stage++; next = now + 1d; return;
            }
            if (stage == 1) { Screenshot("Menu"); stage++; next = now + 1d; return; }
            if (stage == 2) { Click("MenuControls"); stage++; next = now + 1d; return; }
            if (stage == 3) { Screenshot("Controls"); stage++; next = now + 1d; return; }
            if (stage == 4)
            {
                Click("CloseControls");
                PlaytestContext.Begin("AUTO_VISUAL", PlaytestOrigin.Automated, Path.GetFullPath("Logs/Day17/AutomatedRuns"));
                GameManager.Instance.Scenes.TryLoad(AssetDatabase.LoadAssetAtPath<SceneSet>("Assets/_Project/Settings/Mission01.asset"));
                stage++; return;
            }
            if (stage == 5)
            {
                if (GameManager.Instance.Scenes.IsLoading || Object.FindAnyObjectByType<MissionManager>() == null) return;
                typeof(MissionTutorial).GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(Object.FindAnyObjectByType<MissionTutorial>(), new object[] { 0 });
                stage++; next = now + 1d; return;
            }
            if (stage == 6) { Screenshot("Tutorial"); stage++; next = now + 1d; return; }
            if (stage == 7) { Object.FindAnyObjectByType<MissionManager>().Abort(); stage++; next = now + 1d; return; }
            if (stage == 8) { Screenshot("Results"); stage++; next = now + 1d; return; }
            Finish("Completed");
        }
        catch (Exception error) { Finish(error.ToString()); }
    }
    private static void Screenshot(string name)
    {
        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>())
        {
            if (!text.gameObject.activeInHierarchy || string.IsNullOrEmpty(text.text)) continue;
            text.ForceMeshUpdate();
            if (text.isTextOverflowing) Layout.Add(name + ": overflowing label " + text.name + " / " + text.text.Replace('\n', ' '));
        }
        ScreenCapture.CaptureScreenshot("Logs/Day17/" + name + ".png");
    }
    private static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    private static void Finish(string result)
    {
        running = false; EditorApplication.update -= Tick;
        File.WriteAllText("Logs/Day17/PreviewStatus.txt", result);
        File.WriteAllLines("Logs/Day17/Layout.txt", Layout.Count > 0 ? Layout : new System.Collections.Generic.List<string> { "No active TMP text overflow detected in menu, controls, tutorial and results." });
    }
}
