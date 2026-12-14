using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditorInternal;
using UnityEngine;

// Offline only. The int[] protocol is owned by PlayerBenchmark; do not infer identity from raw indices.
public static class Day21ReadProfile
{
    private static readonly Guid Identity = new Guid("a6304651-4841-453f-b08e-e5550f7941bb");
    [Serializable] private sealed class Commit
    {
        public string status = "", frameIdentityGuid = "";
        public bool profileCapture = false;
    }

    public static void ReadLatest() => ReadLatestFrom("Logs/Day21/ProfileCaptures", "Logs/Day21");
    public static void ReadDay22() => ReadLatestFrom("Logs/Day22/ProfileCaptures", "Logs/Day22");

    private static void ReadLatestFrom(string root, string output)
    {
        string selected = null;
        foreach (string directory in Directory.GetDirectories(root))
        {
            string commit = Path.Combine(directory, "report.json");
            if (!File.Exists(commit)) continue;
            var report = JsonUtility.FromJson<Commit>(File.ReadAllText(commit));
            if (report.status != "Completed" || !report.profileCapture || report.frameIdentityGuid != Identity.ToString()) continue;
            if (selected == null || StringComparer.Ordinal.Compare(directory, selected) > 0) selected = directory;
        }
        if (selected == null) throw new InvalidOperationException("No completed D21 trace with frame identity.");
        string marker = Path.Combine(selected, "ProfileExport.txt");
        if (File.Exists(marker)) File.Delete(marker);
        string[] phases = { "Patrol", "Cones", "Contact" };
        for (int phase = 0; phase < phases.Length; phase++) Read(selected, phases[phase], phase);
        File.WriteAllText(marker, Identity.ToString());
        File.WriteAllText(Path.Combine(output, "ProfileRead.txt"), "PASS: exact metadata identities exported from " + selected + "\n");
    }

    private static void Read(string folder, string phaseName, int phase)
    {
        string[] paths = Directory.GetFiles(folder, phaseName + "-*.raw");
        Array.Sort(paths, StringComparer.Ordinal);
        if (paths.Length == 0) throw new FileNotFoundException("Missing chunked trace for " + phaseName);
        string output = Path.Combine(folder, phaseName + "ProfileFrames.csv");
        int count = 0, previous = -1;
        var outliers = new List<object>();
        using (var writer = new StreamWriter(output + ".tmp"))
        {
            writer.WriteLine("phase,engineFrame,rawFrame,mainFrameMs,mainGcMs,mainAllocatedBytes,benchmarkAllocatedBytes,visionAllocatedBytes,detectionAllocatedBytes,lightingAllocatedBytes,guardAllocatedBytes,mainPresentWaitMs,mainRenderWaitMs,targetFrameWaitMs,visionMs,guardMs,benchmarkMs,traceChunk");
            foreach (string path in paths)
            {
                if (!ProfilerDriver.LoadProfile(Path.GetFullPath(path), false)) throw new IOException("Could not load " + path);
                for (int frame = ProfilerDriver.firstFrameIndex; frame <= ProfilerDriver.lastFrameIndex; frame++)
                {
                    using var view = ProfilerDriver.GetRawFrameDataView(frame, 0);
                    if (!view.valid || view.threadName != "Main Thread") continue;
                    int entries = view.GetFrameMetaDataCount(Identity, 0);
                    if (entries == 0) continue; // profiler startup/shutdown, outside the emitted measurement window
                    if (entries != 1) throw new InvalidDataException("Ambiguous identity in raw frame " + frame);
                    var metadata = view.GetFrameMetaData<int>(Identity, 0); // borrowed storage, owned by view
                    if (metadata.Length != 3 || metadata[0] != 1 || metadata[1] != phase || metadata[2] <= previous)
                        throw new InvalidDataException("Invalid or unordered frame identity.");
                    int engine = previous = metadata[2];
                    if (view.frameTimeMs > 1000d / 30d)
                        outliers.Add(ReadOutlier(phaseName, engine, frame, Path.GetFileName(path), view.frameTimeMs));
                    double gc = 0d, present = 0d, renderWait = 0d, targetWait = 0d, vision = 0d, guard = 0d, benchmark = 0d;
                    long bytes = 0, ownBytes = 0, visionBytes = 0, detectionBytes = 0, lightingBytes = 0, guardBytes = 0;
                    int gcEnd = -1;
                    for (int sample = 0; sample < view.sampleCount; sample++)
                    {
                        string name = view.GetSampleName(sample);
                        if (string.IsNullOrEmpty(name)) continue;
                        double ms = view.GetSampleTimeMs(sample);
                        int end = sample + view.GetSampleChildrenCountRecursive(sample);
                        if (name == "GC.Alloc" && view.GetSampleMetadataCount(sample) > 0) bytes += view.GetSampleMetadataAsLong(sample, 0);
                        bool collection = name.StartsWith("GC.", StringComparison.Ordinal) && name != "GC.Alloc" || name.Contains("GarbageCollector");
                        if (collection && sample > gcEnd) { gc += ms; gcEnd = end; }
                        if (name == "DXGI.WaitOnSwapChain") present += ms;
                        if (name == "Gfx.WaitForPresentOnGfxThread") renderWait += ms;
                        if (name == "WaitForTargetFPS") targetWait += ms;
                        if (name == "Blackout.Vision.Sample") vision += ms;
                        if (name == "Blackout.Guard.Tick") guard += ms;
                        if (name == "Blackout.Benchmark.Sample") benchmark += ms;
                        if (name != "Blackout.Benchmark.Sample" && name != "Blackout.Vision.Sample"
                            && name != "Blackout.Detection.Advance" && name != "Blackout.Lighting.Sample" && name != "Blackout.Guard.Tick") continue;
                        long descendants = 0;
                        for (int child = sample + 1; child <= end; child++)
                            if (view.GetSampleName(child) == "GC.Alloc" && view.GetSampleMetadataCount(child) > 0)
                                descendants += view.GetSampleMetadataAsLong(child, 0);
                        if (name == "Blackout.Benchmark.Sample") ownBytes += descendants;
                        if (name == "Blackout.Vision.Sample") visionBytes += descendants;
                        if (name == "Blackout.Detection.Advance") detectionBytes += descendants;
                        if (name == "Blackout.Lighting.Sample") lightingBytes += descendants;
                        if (name == "Blackout.Guard.Tick") guardBytes += descendants;
                    }
                    writer.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "{0},{1},{2},{3:R},{4:R},{5},{6},{7},{8},{9},{10},{11:R},{12:R},{13:R},{14:R},{15:R},{16:R},{17}",
                        phaseName, engine, frame, view.frameTimeMs, gc, bytes, ownBytes, visionBytes, detectionBytes, lightingBytes,
                        guardBytes, present, renderWait, targetWait, vision, guard, benchmark, Path.GetFileName(path)));
                    count++;
                }
            }
        }
        if (count < 30) throw new InvalidDataException("Fewer than 30 frames with exact identity in " + phaseName);
        // A separate completion marker prevents partial exports being consumed by the Python analyzer.
        if (File.Exists(output)) File.Delete(output);
        File.Move(output + ".tmp", output);
        string details = Path.Combine(folder, phaseName + "CpuOutliers.json");
        File.WriteAllText(details + ".tmp", Newtonsoft.Json.JsonConvert.SerializeObject(outliers, Newtonsoft.Json.Formatting.Indented));
        if (File.Exists(details)) File.Delete(details);
        File.Move(details + ".tmp", details);
    }

    private static object ReadOutlier(string phase, int engine, int frame, string chunk, double frameMs)
    {
        var samples = new List<(string thread, string name, double inclusive, double self)>();
        for (int thread = 0; thread < 32; thread++)
        {
            using var view = ProfilerDriver.GetRawFrameDataView(frame, thread);
            if (!view.valid) break;
            if (view.threadName != "Main Thread" && view.threadName != "Render Thread") continue;
            for (int sample = 0; sample < view.sampleCount; sample++)
            {
                double ms = view.GetSampleTimeMs(sample);
                if (ms <= 1d) continue;
                double children = 0d;
                int end = sample + view.GetSampleChildrenCountRecursive(sample);
                for (int child = sample + 1; child <= end; child += view.GetSampleChildrenCountRecursive(child) + 1)
                    children += view.GetSampleTimeMs(child);
                double self = Math.Max(0d, ms - children);
                if (self > 1d) samples.Add((view.threadName, view.GetSampleName(sample), ms, self));
            }
        }
        samples.Sort((a, b) => b.self.CompareTo(a.self));
        var top = new List<object>();
        for (int i = 0; i < Math.Min(samples.Count, 20); i++)
            top.Add(new { thread = samples[i].thread, name = samples[i].name, inclusiveMs = samples[i].inclusive, selfMs = samples[i].self });
        return new { phase, engineFrame = engine, rawFrame = frame, traceChunk = chunk, mainFrameMs = frameMs,
            note = "Largest self samples >1ms. Inclusive parents overlap; threads must not be added into frame time. Uninstrumented gaps are not assigned to a subsystem.", samples = top };
    }
}
