using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditorInternal;
using UnityEngine;

// Offline analysis only: inclusive and self time are kept separate, and threads are never added into frame time.
public static class Day20ReadProfile
{
    [Serializable] private sealed class Commit { public string status = ""; public bool profileCapture = false; }
    [Serializable] private sealed class Marker
    {
        public string name, thread;
        public int samples, allocationSamples;
        public long allocationBytes;
        public double inclusiveMs, selfMs, maxFrameMs, frameMs;
    }
    [Serializable] private sealed class Scenario
    {
        public string name;
        public int frames, allocations, gcFramesOver2ms;
        public long allocationBytes;
        public double maxGcMs;
        public Marker[] markers;
    }
    [Serializable] private sealed class Analysis
    {
        public string capture, note = "Development Player CPU trace, first five frames skipped. Inclusive parent/child times overlap; self time subtracts immediate children. These timings do not certify Release FPS.";
        public Scenario[] scenarios;
    }

    public static void ReadLatest()
    {
        string root = "Logs/Day20/ProfileCaptures";
        string selected = null;
        foreach (string directory in Directory.GetDirectories(root))
        {
            string commit = Path.Combine(directory, "report.json");
            if (!File.Exists(commit)) continue;
            Commit report = JsonUtility.FromJson<Commit>(File.ReadAllText(commit));
            if (report.status != "Completed" || !report.profileCapture) continue;
            if (selected == null || StringComparer.Ordinal.Compare(directory, selected) > 0) selected = directory;
        }
        if (selected == null) throw new InvalidOperationException("No completed Development CPU capture.");
        var analysis = new Analysis { capture = selected, scenarios = new Scenario[3] };
        var scenarios = new[] { "Patrol", "Cones", "Contact" };
        for (int i = 0; i < scenarios.Length; i++) analysis.scenarios[i] = Read(selected, scenarios[i]);
        // JsonUtility omits nested types from dynamically compiled Pipeline assemblies.
        File.WriteAllText("Logs/Day20/ProfileAnalysis.json", Newtonsoft.Json.JsonConvert.SerializeObject(analysis, Newtonsoft.Json.Formatting.Indented));
    }

    private static Scenario Read(string directory, string scenario)
    {
        string source = Path.GetFullPath(Path.Combine(directory, scenario + ".raw"));
        if (!File.Exists(source)) throw new FileNotFoundException("Missing bounded CPU trace", source);
        if (!ProfilerDriver.LoadProfile(source, false)) throw new InvalidOperationException("Could not load " + source);
        var markers = new Dictionary<string, Marker>(StringComparer.Ordinal);
        var result = new Scenario { name = scenario };
        var lines = new List<string> { "frame,mainFrameMs,mainGcMs,mainAllocatedBytes" };
        for (int frame = ProfilerDriver.firstFrameIndex + 5; frame <= ProfilerDriver.lastFrameIndex; frame++)
        {
            using var main = ProfilerDriver.GetRawFrameDataView(frame, 0);
            if (!main.valid || main.threadName != "Main Thread") continue;
            result.frames++;
            double mainFrameMs = main.sampleCount > 0 ? main.GetSampleTimeMs(0) : 0d, gcMs = 0d;
            long frameBytes = 0;
            int gcEnd = -1;
            foreach (Marker marker in markers.Values) marker.frameMs = 0d;
            for (int thread = 0; thread < 32; thread++)
            {
                using var view = ProfilerDriver.GetRawFrameDataView(frame, thread);
                if (!view.valid) break;
                string threadName = view.threadName;
                if (threadName != "Main Thread" && threadName != "Render Thread") continue;
                for (int sample = 0; sample < view.sampleCount; sample++)
                {
                    string name = view.GetSampleName(sample);
                    if (string.IsNullOrEmpty(name)) continue;
                    string key = threadName + "|" + name;
                    if (!markers.TryGetValue(key, out Marker marker))
                    { marker = new Marker { name = name, thread = threadName }; markers.Add(key, marker); }
                    double ms = view.GetSampleTimeMs(sample), childrenMs = 0d;
                    int end = sample + view.GetSampleChildrenCountRecursive(sample);
                    for (int child = sample + 1; child <= end;)
                    {
                        childrenMs += view.GetSampleTimeMs(child);
                        child += view.GetSampleChildrenCountRecursive(child) + 1;
                    }
                    marker.samples++; marker.inclusiveMs += ms;
                    marker.selfMs += Math.Max(0d, ms - childrenMs); marker.frameMs += ms;
                    if (threadName != "Main Thread") continue;
                    if (name == "GC.Alloc")
                    {
                        long bytes = view.GetSampleMetadataCount(sample) > 0 ? view.GetSampleMetadataAsLong(sample, 0) : 0;
                        result.allocations++; result.allocationBytes += bytes; frameBytes += bytes;
                    }
                    bool gc = name.StartsWith("GC.", StringComparison.Ordinal) && name != "GC.Alloc" || name.Contains("GarbageCollector");
                    if (gc && sample > gcEnd) { gcMs += ms; gcEnd = end; }
                    if (!name.StartsWith("Blackout.", StringComparison.Ordinal)) continue;
                    for (int child = sample + 1; child <= end; child++)
                        if (view.GetSampleName(child) == "GC.Alloc")
                        {
                            marker.allocationSamples++;
                            if (view.GetSampleMetadataCount(child) > 0) marker.allocationBytes += view.GetSampleMetadataAsLong(child, 0);
                        }
                }
            }
            foreach (Marker marker in markers.Values) marker.maxFrameMs = Math.Max(marker.maxFrameMs, marker.frameMs);
            result.maxGcMs = Math.Max(result.maxGcMs, gcMs);
            if (gcMs > 2d) result.gcFramesOver2ms++;
            lines.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1:R},{2:R},{3}", frame, mainFrameMs, gcMs, frameBytes));
        }
        if (result.frames < 30) throw new InvalidOperationException("Insufficient main-thread trace frames in " + scenario);
        var ordered = new List<Marker>(markers.Values);
        ordered.Sort((a, b) => b.selfMs.CompareTo(a.selfMs));
        result.markers = ordered.ToArray();
        File.WriteAllLines("Logs/Day20/" + scenario + "ProfileFrames.csv", lines);
        return result;
    }
}
