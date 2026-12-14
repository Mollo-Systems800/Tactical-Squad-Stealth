using System;
using System.Globalization;
using System.IO;
using BlackoutProtocol.AI;
using BlackoutProtocol.Core;
using BlackoutProtocol.Mission;
using BlackoutProtocol.Squad;
using BlackoutProtocol.Stealth;
using Unity.Cinemachine;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Invoked by Pipeline in Play Mode. This harness is outside Assets and never ships in a Player.
public static class Day17Profile
{
    private const string Folder = "Logs/Day17";
    private const int FrameCapacity = 180;
    private static readonly string[] Scenarios = { "Infiltration", "Cones", "Contact" };
    private static readonly double[] Times = new double[FrameCapacity];
    private static readonly long[] Draws = new long[FrameCapacity];
    private static readonly long[] Allocated = new long[FrameCapacity];
    private static ProfilerRecorder draws, allocations;
    private static Camera view;
    private static CinemachineBrain brain;
    private static RenderTexture target;
    private static SquadManager squad;
    private static MissionManager mission;
    private static VisionSensor[] sensors;
    private static GuardController[] guards;
    private static bool priorProfiler, priorBinary, priorStacks, priorBrain;
    private static int stage, scenario, frame, lastFrame, priorFrameRate, priorSync;
    private static double deadline, next, captureStart, loadStart;
    private static string priorLog;
    private static RenderTexture priorTarget;
    private static bool running;
    private static bool contactOnly;
    private static DifficultyLevel priorDifficulty;

    public static void Capture() => StartCapture(false);
    public static void CaptureContact() => StartCapture(true);

    private static void StartCapture(bool onlyContact)
    {
        if (!EditorApplication.isPlaying || running)
            throw new InvalidOperationException("Start Play Mode and finish any existing capture first.");
        Directory.CreateDirectory(Folder);
        priorDifficulty = GamePreferences.Difficulty;
        GamePreferences.SetDifficulty(DifficultyLevel.Normal);
        priorProfiler = Profiler.enabled;
        priorBinary = Profiler.enableBinaryLog;
        priorStacks = Profiler.enableAllocationCallstacks;
        priorLog = Profiler.logFile;
        priorFrameRate = Application.targetFrameRate;
        priorSync = QualitySettings.vSyncCount;
        draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        allocations = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        contactOnly = onlyContact;
        stage = frame = 0;
        scenario = onlyContact ? 2 : 0;
        deadline = EditorApplication.timeSinceStartup + 120d;
        running = true;
        File.WriteAllText(Folder + "/ProfileStatus.txt", "Running");
        SceneManager.LoadSceneAsync("00_Bootstrap", LoadSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) Finish("Interrupted by Play Mode exit.");
    }

    private static void Tick()
    {
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (!EditorApplication.isPlaying || now >= deadline)
                throw new InvalidOperationException("Profiling timed out at stage " + stage);
            if (stage == 0)
            {
                if (GameManager.Instance == null || GameManager.Instance.Scenes.IsLoading
                    || SceneManager.GetActiveScene().name != "01_MainMenu") return;
                loadStart = now;
                PlaytestContext.Begin("AUTO_PROFILE", PlaytestOrigin.Automated, Path.GetFullPath(Folder + "/AutomatedRuns"));
                GameManager.Instance.Scenes.TryLoad(AssetDatabase.LoadAssetAtPath<SceneSet>("Assets/_Project/Settings/Mission01.asset"));
                stage = 1;
                return;
            }
            if (stage == 1)
            {
                if (GameManager.Instance.Scenes.IsLoading) return;
                mission = Object.FindAnyObjectByType<MissionManager>();
                squad = Object.FindAnyObjectByType<SquadManager>();
                if (mission == null || squad == null) return;
                File.WriteAllText(Folder + "/Load.txt", (now - loadStart).ToString("F3", CultureInfo.InvariantCulture) + " seconds, MainMenu to complete M01 in Editor.");
                sensors = Object.FindObjectsByType<VisionSensor>();
                guards = Object.FindObjectsByType<GuardController>();
                view = squad.ViewCamera;
                brain = view.GetComponent<CinemachineBrain>();
                priorBrain = brain != null && brain.enabled;
                if (brain != null) brain.enabled = false;
                priorTarget = view.targetTexture;
                target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                target.Create();
                view.targetTexture = target;
                Quaternion rotation = Quaternion.Euler(58f, 0f, 0f);
                view.transform.SetPositionAndRotation(new Vector3(-2f, 0f, -5f) - rotation * Vector3.forward * 52f, rotation);
                Application.targetFrameRate = -1;
                QualitySettings.vSyncCount = 0;
                if (contactOnly)
                {
                    EventBus.RequestVisionOverlayToggle();
                    PrepareContact();
                }
                next = now + (contactOnly ? 0.25d : 3d);
                stage = 2;
                return;
            }
            if (now < next) return;
            if (stage == 2)
            {
                if (scenario == 2 && mission.PeakAlert < AlertLevel.Combat) return;
                BeginCapture(now);
                stage = 3;
                return;
            }
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            Times[frame] = Time.unscaledDeltaTime * 1000d;
            Draws[frame] = draws.Valid && draws.LastValue > 0 ? draws.LastValue : UnityStats.drawCalls;
            Allocated[frame] = allocations.Valid ? allocations.LastValue : -1;
            frame++;
            if (frame < FrameCapacity && !mission.IsFinished) return;

            Profiler.enabled = false;
            Profiler.logFile = string.Empty;
            SaveScenario(now);
            if (++scenario == Scenarios.Length || mission.IsFinished)
            {
                Finish("Completed");
                return;
            }
            if (scenario == 1) EventBus.RequestVisionOverlayToggle();
            else
            {
                PrepareContact();
            }
            next = now + (scenario == 1 ? 2d : 0.25d);
            stage = 2;
        }
        catch (Exception exception) { Finish(exception.ToString()); }
    }

    private static void PrepareContact()
    {
        GuardController sentry = null;
        foreach (GuardController guard in guards)
            if (guard.name == "E_Control_Sentry") { sentry = guard; break; }
        if (sentry == null) throw new InvalidOperationException("Missing E_Control_Sentry.");
        for (int i = 0; i < squad.Count; i++)
        {
            Operator op = squad[i];
            Vector3 desired = sentry.transform.position + sentry.transform.forward * (1.15f + i * 1.2f)
                + sentry.transform.right * (i == 1 ? 0.9f : i == 2 ? -0.9f : 0f);
            var filter = new NavMeshQueryFilter { agentTypeID = op.Agent.agentTypeID, areaMask = op.Agent.areaMask };
            if (!NavMesh.SamplePosition(desired, out NavMeshHit hit, 1f, filter) || !op.Agent.Warp(hit.position))
                throw new InvalidOperationException("Sentry contact position is outside the Operator NavMesh.");
            if (op.FireAtWill) op.ToggleFireRule();
        }
        Quaternion rotation = Quaternion.Euler(58f, 0f, 0f);
        view.transform.SetPositionAndRotation(new Vector3(30f, 0f, 3f) - rotation * Vector3.forward * 30f, rotation);
        Physics.SyncTransforms();
    }

    private static void BeginCapture(double now)
    {
        frame = 0;
        lastFrame = Time.frameCount;
        captureStart = now;
        Profiler.logFile = Path.GetFullPath(Folder + "/" + Scenarios[scenario] + ".raw");
        Profiler.enableBinaryLog = true;
        Profiler.enableAllocationCallstacks = true;
        Profiler.enabled = true;
    }

    private static void SaveScenario(double now)
    {
        int activeSensors = 0, activeGuards = 0, combatGuards = 0, survivors = 0;
        foreach (VisionSensor sensor in sensors) if (sensor != null && sensor.isActiveAndEnabled) activeSensors++;
        foreach (GuardController guard in guards)
        {
            if (guard == null || !guard.isActiveAndEnabled || guard.IsNeutralized) continue;
            activeGuards++;
            if (guard.State == GuardState.Combat) combatGuards++;
        }
        for (int i = 0; i < squad.Count; i++) if (squad[i].CanReceiveOrders) survivors++;
        Array.Sort(Times, 0, frame);
        Array.Sort(Draws, 0, frame);
        Array.Sort(Allocated, 0, frame);
        File.WriteAllLines(Folder + "/" + Scenarios[scenario] + ".txt", new[]
        {
            SystemInfo.graphicsDeviceName + "; " + SystemInfo.processorType + "; RAM " + SystemInfo.systemMemorySize + " MB",
            "Unity Editor " + Application.unityVersion + ", 1920x1080 camera target; counters include Editor rendering.",
            $"{frame} frames in {now - captureStart:F3}s; active camera count {Camera.allCamerasCount}.",
            $"End census: {activeGuards} guards, {combatGuards} in Combat, {activeSensors} sensors, {survivors} operators; peak alert {(int)mission.PeakAlert}.",
            $"Frame median {Times[frame / 2]:F3}ms; p95 {Times[Math.Min(frame - 1, (int)(frame * 0.95))]:F3}ms; max {Times[frame - 1]:F3}ms.",
            $"Draw calls median {Draws[frame / 2]}; max {Draws[frame - 1]}.",
            $"Whole Editor GC allocated per frame median {Allocated[frame / 2]}B; max {Allocated[frame - 1]}B."
        });
    }

    private static void Finish(string status)
    {
        if (!running) return;
        running = false;
        GamePreferences.SetDifficulty(priorDifficulty);
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        Profiler.enabled = false;
        Profiler.logFile = priorLog;
        Profiler.enableBinaryLog = priorBinary;
        Profiler.enableAllocationCallstacks = priorStacks;
        Profiler.enabled = priorProfiler;
        draws.Dispose();
        allocations.Dispose();
        if (view != null) view.targetTexture = priorTarget;
        if (brain != null) brain.enabled = priorBrain;
        if (target != null) { target.Release(); Object.Destroy(target); }
        Application.targetFrameRate = priorFrameRate;
        QualitySettings.vSyncCount = priorSync;
        File.WriteAllText(Folder + "/ProfileStatus.txt", status);
    }
}
