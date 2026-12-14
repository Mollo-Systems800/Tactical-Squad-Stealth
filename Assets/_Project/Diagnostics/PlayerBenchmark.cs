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
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;

namespace BlackoutProtocol.Diagnostics
{
    // This entire assembly is excluded unless BuildPlayer receives BLACKOUT_BENCHMARK.
    // No gameplay assets or prefabs reference it. Sampling only writes into fixed buffers.
    [DefaultExecutionOrder(10000)]
    public sealed class PlayerBenchmark : MonoBehaviour
    {
        private const int PhaseCapacity = 32768, PhaseCount = 3, ProfileChunkFrames = 1200;
        // Protocol shared with Tools/Unity/Day21ReadProfile.cs: [version, phase, engine frame].
        private static readonly Guid FrameIdentity = new Guid("a6304651-4841-453f-b08e-e5550f7941bb");
        private static readonly ProfilerMarker SampleMarker = new ProfilerMarker("Blackout.Benchmark.Sample");
        private static readonly string[] PhaseNames = { "Patrol", "Cones", "Contact" };
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private struct Frame
        {
            public int Phase, Number, Focus, Guards, Combat, Sensors, Survivors, Gen0;
            public double Elapsed, Milliseconds;
            public long MainThreadNs, DrawCalls, AllocatedBytes;
            public ulong TimingStamp;
            public double CpuFrameMs, MainWorkMs, RenderWorkMs, PresentWaitMs, GpuMs;
        }

        [Serializable]
        private sealed class PhaseReport
        {
            public string name, endReason;
            public int frames;
            public double loadSeconds, measuredSeconds;
            public int profiledFrames;
        }

        [Serializable]
        private sealed class Report
        {
            public int schema = 1, width, height, systemMemoryMB, graphicsMemoryMB;
            public string runId, utc, status, error, unity, version, gpu, cpu, os, graphicsApi;
            public string origin = "Automated", mode = "Release with BLACKOUT_BENCHMARK only", difficulty = "Normal";
            public string[] counterNames, counterUnits;
            public bool development, editor, vSyncDisabled, frameRateUncapped;
            public bool profileCapture, frameTimingEnabled;
            public bool terminalIntervalIncluded = true;
            public int requestedFrameRate, profileFrameLimit;
            public int profileChunkFrames = ProfileChunkFrames;
            public double phaseSeconds;
            public string frameIdentityGuid, frameInterval = "frameMs is the start-to-start interval ending at engine frame; native timing fields remain asynchronous.";
            public PhaseReport[] phases;
        }

        [SerializeField] private SceneSet missionSet, menuSet;
        private readonly Frame[] frames = new Frame[PhaseCapacity * PhaseCount];
        private readonly PhaseReport[] reports = new PhaseReport[PhaseCount];
        private readonly ProfilerRecorder[] counters = new ProfilerRecorder[3];
        private readonly string[] counterNames = { "Main Thread", "Draw Calls Count", "GC Allocated In Frame" };
        private readonly string[] counterUnits = new string[3];
        private GuardController[] guards;
        private VisionSensor[] sensors;
        private SquadManager squad;
        private MissionManager mission;
        private Camera view;
        private Report report;
        private string folder;
        private int stage, phase, totalFrames, phaseFrames, lastFrame, priorRate, priorSync;
        private bool finished, initialized, priorBackground;
        private DifficultyLevel priorDifficulty;
        private double deadline, next, loadStart, captureStart;
        private readonly FrameTiming[] timings = new FrameTiming[1];
        private ulong previousTimingStamp;
        private bool profileCapture, profiling;
        private readonly int[] identity = new int[3];
        private int requestedFrameRate = -1, profileFrameLimit = 180;
        private int profilePart, profilePartFrames;
        private bool rotateProfile;
        private double phaseSeconds = 20d;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartRequestedCapture()
        {
            if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-blackout-benchmark") < 0) return;
            var owner = new GameObject("Automated Player Benchmark");
            DontDestroyOnLoad(owner);
            owner.AddComponent<PlayerBenchmark>();
        }

        private void Awake()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                profileCapture = Array.IndexOf(args, "-blackout-profile") >= 0;
                if (profileCapture && !Debug.isDebugBuild)
                    throw new ArgumentException("-blackout-profile requires the separate Development profiling build.");
                phaseSeconds = ReadOption(args, "-blackout-phase-seconds", 20, 20, 120);
                int requested = ReadOption(args, "-blackout-frame-rate", 0, 0, 60);
                if (requested != 0 && requested != 60) throw new ArgumentException("Frame rate must be 0 (uncapped) or 60.");
                requestedFrameRate = requested == 0 ? -1 : requested;
                profileFrameLimit = ReadOption(args, "-blackout-profile-frames", 180, 30, 8192);
                if (!profileCapture && Array.IndexOf(args, "-blackout-profile-frames") >= 0)
                    throw new ArgumentException("Profile frame budget requires -blackout-profile.");
                int output = Array.IndexOf(args, "-blackout-benchmark-output");
                string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "BenchmarkResults"));
                if (output >= 0)
                {
                    if (output + 1 == args.Length || args[output + 1].StartsWith("-", StringComparison.Ordinal))
                        throw new ArgumentException("-blackout-benchmark-output requires a folder.");
                    root = Path.GetFullPath(args[output + 1]);
                }
                string id = DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff", Invariant) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                folder = Path.Combine(root, id);
                Directory.CreateDirectory(folder);
                priorDifficulty = GamePreferences.Difficulty;
                priorRate = Application.targetFrameRate; priorSync = QualitySettings.vSyncCount;
                priorBackground = Application.runInBackground;
                initialized = true;
                Application.runInBackground = true;
                report = new Report
                {
                    runId = id, utc = DateTime.UtcNow.ToString("O"), status = "Running", error = "",
                    unity = Application.unityVersion, version = Application.version,
                    gpu = SystemInfo.graphicsDeviceName, cpu = SystemInfo.processorType, os = SystemInfo.operatingSystem,
                    graphicsApi = SystemInfo.graphicsDeviceType.ToString(), systemMemoryMB = SystemInfo.systemMemorySize,
                    graphicsMemoryMB = SystemInfo.graphicsMemorySize, development = Debug.isDebugBuild, editor = Application.isEditor,
                    counterNames = counterNames, counterUnits = counterUnits, phases = reports
                };
                report.profileCapture = profileCapture;
                report.phaseSeconds = phaseSeconds; report.requestedFrameRate = requestedFrameRate;
                report.profileFrameLimit = profileFrameLimit; report.frameIdentityGuid = FrameIdentity.ToString();
                report.frameTimingEnabled = FrameTimingManager.IsFeatureEnabled();
                if (profileCapture) report.mode = "Development profiling (not comparable to Release frame rates)";
                for (int i = 0; i < PhaseCount; i++) reports[i] = new PhaseReport { name = PhaseNames[i], endReason = "NotStarted" };
                // Watchdog includes splash/menu/load/warm-up and all three phases.
                deadline = Time.realtimeSinceStartupAsDouble + 180d + 2d * (phaseSeconds - 20d);
                next = Time.realtimeSinceStartupAsDouble + 5d;
                File.WriteAllText(Path.Combine(folder, "Running.txt"), "Automated QA only; report.json is the completion marker.\n");
            }
            catch (Exception exception) { Finish("Failed", exception.Message); }
        }

        private void Update()
        {
            if (finished) return;
            try { Advance(); }
            catch (Exception exception) { Finish("Failed", exception.ToString()); }
        }

        private void Advance()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now > deadline) { Finish("Failed", "Watchdog expired at stage " + stage); return; }
            if (stage == 4)
            {
                if (rotateProfile) SetProfileFile();
                else StopProfile();
                stage = 3;
            }
            GameManager game = GameManager.Instance;
            if (stage == 5)
            {
                // Flush the final measured frame before closing its binary stream or unloading the scene.
                StopProfile(); DisposeCounters();
                if (++phase == PhaseCount) { Finish("Completed", ""); return; }
                loadStart = now;
                if (game == null || !game.Scenes.TryReload(missionSet, menuSet))
                    throw new InvalidOperationException("Scenario reload rejected.");
                stage = 1; return;
            }
            if (stage == 0)
            {
                if (now < next || game == null || game.Scenes.IsLoading || SceneManager.GetActiveScene().name != "01_MainMenu") return;
                foreach (SceneSet set in Resources.FindObjectsOfTypeAll<SceneSet>())
                {
                    if (set.name == "Mission01") missionSet = set;
                    if (set.name == "MainMenu") menuSet = set;
                }
                // Bootstrap's menu set can already have been unloaded here; MissionHud retains it once M01 loads.
                if (missionSet == null) throw new InvalidOperationException("Menu must retain the Mission01 SceneSet.");
                GamePreferences.SetDifficulty(DifficultyLevel.Normal);
                // Practice avoids recorder I/O affecting performance and cannot count as Human.
                PlaytestContext.Clear();
                loadStart = now;
                if (!game.Scenes.TryLoad(missionSet)) throw new InvalidOperationException("Mission transition rejected.");
                stage = 1; return;
            }
            if (stage == 1)
            {
                if (game == null || game.Scenes.IsLoading) return;
                mission = FindAnyObjectByType<MissionManager>(); squad = FindAnyObjectByType<SquadManager>();
                if (mission == null || squad == null) throw new InvalidOperationException("Loaded mission has no squad or objectives.");
                if (menuSet == null)
                    foreach (SceneSet set in Resources.FindObjectsOfTypeAll<SceneSet>())
                        if (set.name == "MainMenu") { menuSet = set; break; }
                if (menuSet == null) throw new InvalidOperationException("Mission HUD must retain the MainMenu SceneSet for reload.");
                reports[phase].loadSeconds = now - loadStart;
                if (Screen.width != 1920 || Screen.height != 1080) throw new InvalidOperationException("Capture requires actual 1920x1080 backbuffer.");
                report.width = Screen.width; report.height = Screen.height;
                Application.targetFrameRate = requestedFrameRate; QualitySettings.vSyncCount = 0;
                report.vSyncDisabled = QualitySettings.vSyncCount == 0;
                report.frameRateUncapped = Application.targetFrameRate == -1;
                view = squad.ViewCamera;
                var brain = view.GetComponent<CinemachineBrain>();
                if (brain != null) brain.enabled = false;
                foreach (SquadInputController input in FindObjectsByType<SquadInputController>()) input.enabled = false;
                guards = FindObjectsByType<GuardController>();
                sensors = FindObjectsByType<VisionSensor>();
                if (guards.Length != 10 || sensors.Length != 14 || squad.Count != 3)
                    throw new InvalidOperationException("Benchmark requires the unchanged M01 population: 10 guards, 14 sensors, 3 operators.");
                if (phase == 1 || phase == 2) EventBus.RequestVisionOverlayToggle();
                if (phase == 2) PrepareContact();
                SetCamera();
                StartCounters();
                next = now + (phase == 2 ? 0.25d : 5d);
                stage = 2; return;
            }
            if (stage == 2)
            {
                if (mission.IsFinished) throw new InvalidOperationException("Mission ended before capture could start.");
                // Warm up continuously in the foreground; do not begin a window while the tester is switching apps.
                if (!Application.isFocused) { next = now + (phase == 2 ? 0.25d : 5d); return; }
                if (now < next || phase == 2 && mission.PeakAlert < AlertLevel.Combat) return;
                captureStart = now; phaseFrames = 0; lastFrame = Time.frameCount; previousTimingStamp = 0;
                profilePart = 0;
                if (profileCapture) StartProfile();
                stage = 3; return;
            }
            if (stage == 3)
            {
                using var measurement = SampleMarker.Auto();
                if (Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                double elapsed = now - captureStart;
                if (Time.timeScale != 1f) throw new InvalidOperationException("Simulation clock changed during measurement.");
                if (phaseFrames == PhaseCapacity) throw new InvalidOperationException("Fixed frame buffer full; capture was not overwritten.");
                int living = 0, combat = 0, sensing = 0, surviving = 0;
                for (int i = 0; i < guards.Length; i++)
                    if (guards[i] != null && guards[i].isActiveAndEnabled && !guards[i].IsNeutralized)
                    { living++; if (guards[i].State == GuardState.Combat) combat++; }
                for (int i = 0; i < sensors.Length; i++) if (sensors[i] != null && sensors[i].isActiveAndEnabled) sensing++;
                for (int i = 0; i < squad.Count; i++) if (squad[i].CanReceiveOrders) surviving++;
                Frame sample = new Frame
                {
                    Phase = phase, Number = Time.frameCount, Elapsed = elapsed, Milliseconds = Time.unscaledDeltaTime * 1000d,
                    MainThreadNs = Read(0), DrawCalls = Read(1), AllocatedBytes = Read(2), Gen0 = GC.CollectionCount(0),
                    Focus = Application.isFocused ? 1 : 0, Guards = living, Combat = combat, Sensors = sensing, Survivors = surviving,
                    CpuFrameMs = -1d, MainWorkMs = -1d, RenderWorkMs = -1d, PresentWaitMs = -1d, GpuMs = -1d
                };
                if (report.frameTimingEnabled) FrameTimingManager.CaptureFrameTimings();
                if (report.frameTimingEnabled && FrameTimingManager.GetLatestTimings(1, timings) == 1 && timings[0].frameStartTimestamp != 0
                    && timings[0].frameStartTimestamp != previousTimingStamp)
                {
                    FrameTiming timing = timings[0];
                    previousTimingStamp = sample.TimingStamp = timing.frameStartTimestamp;
                    sample.CpuFrameMs = timing.cpuFrameTime;
                    sample.MainWorkMs = timing.cpuMainThreadFrameTime;
                    sample.RenderWorkMs = timing.cpuRenderThreadFrameTime;
                    sample.PresentWaitMs = timing.cpuMainThreadPresentWaitTime;
                    sample.GpuMs = timing.gpuFrameTime;
                }
                frames[totalFrames++] = sample;
                phaseFrames++;
                if (profiling)
                {
                    identity[0] = 1; identity[1] = phase; identity[2] = Time.frameCount;
                    Profiler.EmitFrameMetaData(FrameIdentity, 0, identity);
                    // Stop on the following Update so this frame's metadata and samples are flushed.
                    reports[phase].profiledFrames++;
                    if (++profilePartFrames >= ProfileChunkFrames || reports[phase].profiledFrames >= profileFrameLimit)
                    {
                        rotateProfile = reports[phase].profiledFrames < profileFrameLimit;
                        stage = 4;
                    }
                }
                SetCamera();
                // Include the interval crossing the deadline or mission end, including any terminal hitch.
                if (mission.IsFinished || elapsed >= (phase == 2 ? 4d : phaseSeconds))
                {
                    reports[phase].frames = phaseFrames;
                    reports[phase].measuredSeconds = elapsed;
                    reports[phase].endReason = mission.IsFinished ? "MissionFinished" : "DurationReached";
                    stage = 5;
                }
            }
        }

        private static int ReadOption(string[] args, string name, int fallback, int minimum, int maximum)
        {
            int index = Array.IndexOf(args, name);
            if (index < 0) return fallback;
            if (Array.LastIndexOf(args, name) != index || index + 1 == args.Length
                || !int.TryParse(args[index + 1], NumberStyles.None, Invariant, out int value)
                || value < minimum || value > maximum)
                throw new ArgumentException(name + " requires one integer in [" + minimum + ", " + maximum + "].");
            return value;
        }

        private void SetCamera()
        {
            // Same repeatable three views on every run; all gameplay clocks remain unchanged.
            Vector3 target = phase == 2 ? new Vector3(30f, 0f, 3f) : new Vector3(-2f, 0f, -5f);
            float distance = phase == 2 ? 30f : 52f;
            Quaternion rotation = Quaternion.Euler(58f, 0f, 0f);
            view.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
        }

        private void PrepareContact()
        {
            GuardController sentry = null;
            for (int i = 0; i < guards.Length; i++) if (guards[i].name == "E_Control_Sentry") { sentry = guards[i]; break; }
            if (sentry == null) throw new InvalidOperationException("Contact sentry missing.");
            for (int i = 0; i < squad.Count; i++)
            {
                Operator op = squad[i];
                Vector3 desired = sentry.transform.position + sentry.transform.forward * (1.15f + i * 1.2f)
                    + sentry.transform.right * (i == 1 ? 0.9f : i == 2 ? -0.9f : 0f);
                var filter = new NavMeshQueryFilter { agentTypeID = op.Agent.agentTypeID, areaMask = op.Agent.areaMask };
                if (!NavMesh.SamplePosition(desired, out NavMeshHit hit, 1f, filter) || !op.Agent.Warp(hit.position))
                    throw new InvalidOperationException("Contact placement failed on baked Operator NavMesh.");
                if (op.FireAtWill) op.ToggleFireRule();
            }
            Physics.SyncTransforms();
        }

        private void StartCounters()
        {
            ProfilerCategory[] categories = { ProfilerCategory.Internal, ProfilerCategory.Render, ProfilerCategory.Memory };
            for (int i = 0; i < counters.Length; i++)
            {
                counters[i] = ProfilerRecorder.StartNew(categories[i], counterNames[i], 1);
                counterUnits[i] = counters[i].Valid ? counters[i].UnitType.ToString() : "Unavailable";
            }
        }

        private long Read(int index) => counters[index].Valid && counters[index].Count > 0 ? counters[index].LastValue : -1;
        private void StartProfile()
        {
            // Bounded binary CPU trace; no Deep Profiling and no network connection.
            SetProfileFile();
            Profiler.enableBinaryLog = true;
            Profiler.enableAllocationCallstacks = false;
            Profiler.enabled = true;
            profiling = true;
        }
        private void SetProfileFile()
        {
            // Each chunk fits the Editor's 2000-frame import history, with headroom for boundary frames.
            // logFile supports rotation while enabled; do not toggle profiling or recreate its render resources.
            Profiler.logFile = Path.Combine(folder, PhaseNames[phase] + "-" + (profilePart++).ToString("D3", Invariant) + ".raw");
            profilePartFrames = 0;
        }
        private void StopProfile()
        {
            if (!profiling) return;
            profiling = false;
            Profiler.enabled = false;
            Profiler.logFile = string.Empty;
            Profiler.enableBinaryLog = false;
        }
        private void DisposeCounters()
        {
            for (int i = 0; i < counters.Length; i++) { counters[i].Dispose(); counters[i] = default; }
        }

        private void Finish(string status, string error, bool quit = true)
        {
            if (finished) return;
            finished = true;
            StopProfile();
            DisposeCounters();
            if (initialized)
            {
                GamePreferences.SetDifficulty(priorDifficulty);
                Application.targetFrameRate = priorRate; QualitySettings.vSyncCount = priorSync;
                Application.runInBackground = priorBackground;
            }
            try
            {
                if (report != null)
                {
                    report.status = status; report.error = error;
                    string csv = Path.Combine(folder, "frames.csv");
                    using (var writer = new StreamWriter(csv + ".tmp", false, new System.Text.UTF8Encoding(false)))
                    {
                        writer.WriteLine("phase,frame,elapsedSeconds,frameMs,mainThreadNs,drawCalls,allocatedBytes,gen0Collections,focused,activeGuards,combatGuards,activeSensors,survivors,timingStamp,cpuFrameMs,mainWorkMs,renderWorkMs,presentWaitMs,gpuMs");
                        for (int i = 0; i < totalFrames; i++)
                        {
                            Frame f = frames[i];
                            writer.WriteLine(string.Format(Invariant, "{0},{1},{2:R},{3:R},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14:R},{15:R},{16:R},{17:R},{18:R}",
                                PhaseNames[f.Phase], f.Number, f.Elapsed, f.Milliseconds, f.MainThreadNs, f.DrawCalls,
                                f.AllocatedBytes, f.Gen0, f.Focus, f.Guards, f.Combat, f.Sensors, f.Survivors,
                                f.TimingStamp, f.CpuFrameMs, f.MainWorkMs, f.RenderWorkMs, f.PresentWaitMs, f.GpuMs));
                        }
                    }
                    File.Move(csv + ".tmp", csv);
                    string commit = Path.Combine(folder, "report.json");
                    File.WriteAllText(commit + ".tmp", JsonUtility.ToJson(report, true));
                    File.Move(commit + ".tmp", commit);
                }
                Debug.Log("Blackout benchmark: " + status + "; " + totalFrames + " frames. " + error);
            }
            catch (Exception exception) { status = "Failed"; Debug.LogException(exception); }
            if (quit) Application.Quit(status == "Completed" ? 0 : 2);
        }

        private void OnApplicationQuit() { if (!finished) Finish("Interrupted", "Player closed before all scenarios completed.", false); }
        private void OnDestroy() => DisposeCounters();
    }
}
