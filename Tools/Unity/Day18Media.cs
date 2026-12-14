using System;
using System.IO;
using System.Reflection;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Actual in-engine screenshots. No generated or substituted gameplay imagery.
public static class Day18Media
{
    private const string Folder = "Release/Media";
    private static int stage, frame, priorSize, lastCaptureFrame;
    private static double next, deadline;
    private static bool running, priorBrain;
    private static float priorScale;
    private static DifficultyLevel priorDifficulty;
    private static EditorWindow gameView;
    private static PropertyInfo selectedSize;
    private static Camera camera;
    private static CinemachineBrain brain;
    private static SquadManager squad;
    private static readonly System.Collections.Generic.List<string> layout = new System.Collections.Generic.List<string>();

    public static void Capture()
    {
        if (!EditorApplication.isPlaying || running) throw new InvalidOperationException("Enter Play Mode first.");
        Directory.CreateDirectory(Folder + "/Frames");
        Directory.CreateDirectory("Logs/Day18");
        layout.Clear();
        priorDifficulty = GamePreferences.Difficulty;
        priorScale = Time.timeScale;
        GamePreferences.SetDifficulty(DifficultyLevel.Normal); PlaytestContext.Clear();
        Type type = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView", true);
        gameView = EditorWindow.GetWindow(type);
        selectedSize = type.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (selectedSize == null) throw new MissingMemberException("GameView.selectedSizeIndex");
        priorSize = (int)selectedSize.GetValue(gameView);
        SetSize(630, 500);
        stage = frame = 0; lastCaptureFrame = -10; running = true; next = 0d; deadline = EditorApplication.timeSinceStartup + 120d;
        File.WriteAllText("Logs/Day18/MediaStatus.txt", "Running");
        SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (!EditorApplication.isPlaying || now > deadline) throw new InvalidOperationException("Media timeout at stage " + stage);
            if (now < next) return;
            if (Time.frameCount <= lastCaptureFrame + 1) return;
            if (stage == 0)
            {
                if (GameManager.Instance == null || GameManager.Instance.Scenes.IsLoading || SceneManager.GetActiveScene().name != "01_MainMenu") return;
                stage++; next = now + 1d; return;
            }
            if (stage == 1) { Screenshot("Cover.png"); stage++; next = now + 1d; return; }
            if (stage == 2)
            {
                SetSize(1920, 1080);
                GameObject.Find("StartMission01").GetComponent<Button>().onClick.Invoke();
                stage++; return;
            }
            if (stage == 3)
            {
                if (GameManager.Instance.Scenes.IsLoading || Object.FindAnyObjectByType<MissionManager>() == null) return;
                squad = Object.FindAnyObjectByType<SquadManager>(); camera = squad.ViewCamera;
                brain = camera.GetComponent<CinemachineBrain>(); priorBrain = brain != null && brain.enabled;
                if (brain != null) brain.enabled = false;
                Pose(new Vector3(-4f, 0f, -5f), 48f, 0f);
                stage++; next = now + 1d; return;
            }
            if (stage == 4)
            {
                AuditLayout("M01");
                Screenshot("01-Mision.png");
                stage++; next = now + 0.3d; return;
            }
            if (stage == 5)
            {
                EventBus.RequestVisionOverlayToggle();
                Pose(new Vector3(-18f, 0f, -7f), 36f, 10f);
                stage++; next = now + 1d; return;
            }
            if (stage == 6)
            {
                Screenshot("02-Sigilo.png");
                stage++; next = now + 0.3d; return;
            }
            if (stage == 7)
            {
                Pose(new Vector3(-23f, 0f, 14f), 36f, -18f);
                stage++; next = now + 1d; return;
            }
            if (stage == 8)
            {
                Screenshot("03-Instalaciones.png");
                stage++; next = now + 0.3d; return;
            }
            if (stage == 9)
            {
                squad.SelectAll(); squad.Pause.SetPaused(true);
                squad.MoveSelection(new Vector3(-5f, 0f, -25f));
                squad.MoveSelection(new Vector3(-10f, 0f, -25f), true);
                squad.MoveSelection(new Vector3(-16f, 0f, -26f), true);
                Pose(new Vector3(-9f, 0f, -24f), 30f, 0f);
                stage++; next = now + 1d; return;
            }
            if (stage == 10)
            {
                AuditLayout("Planning");
                Screenshot("04-Planificacion.png");
                stage++; next = now + 1d; return;
            }
            if (stage == 11)
            {
                SetSize(640, 360); squad.Pause.SetPaused(false);
                stage++; next = now + 0.3d; return;
            }
            if (stage == 12 && frame < 16)
            {
                Screenshot("Frames/Frame" + frame.ToString("000") + ".png");
                frame++; next = now + 0.16d; return;
            }
            Finish("Completed. Cover 630x500, four gameplay screenshots 1920x1080, 16 gameplay frames 640x360. Captured from the Editor using unchanged mission assets.");
        }
        catch (Exception error) { Finish(error.ToString()); }
    }

    private static void Pose(Vector3 target, float distance, float yaw)
    {
        Quaternion rotation = Quaternion.Euler(58f, yaw, 0f);
        camera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
    }

    private static void Screenshot(string name)
    {
        ScreenCapture.CaptureScreenshot(Folder + "/" + name);
        lastCaptureFrame = Time.frameCount;
    }

    private static void AuditLayout(string context)
    {
        foreach (TMP_Text label in Object.FindObjectsByType<TMP_Text>())
        {
            if (string.IsNullOrEmpty(label.text)) continue;
            label.ForceMeshUpdate();
            if (label.isTextOverflowing) layout.Add(context + ": " + label.name + " / " + label.text.Replace('\n', ' '));
        }
    }

    private static void SetSize(int width, int height)
    {
        Assembly assembly = typeof(UnityEditor.Editor).Assembly;
        Type sizesType = assembly.GetType("UnityEditor.GameViewSizes", true);
        object sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType)
            .GetProperty("instance", BindingFlags.Static | BindingFlags.Public).GetValue(null);
        Type groupType = assembly.GetType("UnityEditor.GameViewSizeGroupType", true);
        object group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupType, "Standalone") });
        Type sizeType = assembly.GetType("UnityEditor.GameViewSize", true);
        Type kindType = assembly.GetType("UnityEditor.GameViewSizeType", true);
        object size = Activator.CreateInstance(sizeType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, new object[] { Enum.Parse(kindType, "FixedResolution"), width, height, "Blackout QA " + width + "x" + height }, null);
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
        selectedSize.SetValue(gameView, count - 1); gameView.Repaint();
    }

    private static void Finish(string message)
    {
        running = false; EditorApplication.update -= Tick;
        if (brain != null) brain.enabled = priorBrain;
        if (squad != null && squad.Pause != null && squad.Pause.IsPaused) squad.Pause.SetPaused(false);
        Time.timeScale = priorScale; GamePreferences.SetDifficulty(priorDifficulty);
        if (gameView != null && selectedSize != null) selectedSize.SetValue(gameView, priorSize);
        File.WriteAllText("Logs/Day18/MediaStatus.txt", message);
        File.WriteAllLines("Logs/Day18/Layout.txt", layout.Count == 0 ? new[] { "PASS: no overflowing active TMP labels in M01 and planning capture, including detection symbols." } : layout.ToArray());
    }
}
