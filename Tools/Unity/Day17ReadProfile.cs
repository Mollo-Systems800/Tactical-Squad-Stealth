using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditorInternal;

public static class Day17ReadProfile
{
    private sealed class Measurement
    {
        public int Samples, Allocations;
        public long Bytes;
        public double TotalMs, MaxSampleMs, MaxFrameMs, FrameMs;
    }

    public static void Read()
    {
        foreach (string scenario in new[] { "Infiltration", "Cones", "Contact" }) ReadScenario(scenario);
    }

    public static void ReadContact() => ReadScenario("Contact");

    private static void ReadScenario(string scenario)
    {
        string folder = "Logs/Day17/";
        string source = Path.GetFullPath(folder + scenario + ".raw");
        if (!File.Exists(source)) throw new FileNotFoundException("Capture the scenario first.", source);
        var markers = new Dictionary<string, Measurement>();
        foreach (string name in new[]
        {
            "Blackout.Vision.Sample", "Blackout.Vision.Overlay", "Blackout.Detection.Advance",
            "Blackout.Lighting.Sample", "Blackout.Hearing.Receive", "Blackout.Guard.Tick",
            "Blackout.Playtest.Tick", "Blackout.Mission.Update", "Blackout.Presentation.Feedback", "Blackout.Presentation.ExpireEffects"
        }) markers.Add(name, new Measurement());

        var allocationPaths = new SortedDictionary<string, (int Count, long Bytes)>();
        var gcMarkers = new SortedDictionary<string, (int Count, double MaxMs)>();
        var callstack = new List<ulong>();
        int frames = 0, gcFramesOverBudget = 0;
        double gcMaxFrameMs = 0d;
        ProfilerDriver.LoadProfile(source, false);
        for (int frame = ProfilerDriver.firstFrameIndex + 5; frame <= ProfilerDriver.lastFrameIndex; frame++)
        {
            using var view = ProfilerDriver.GetRawFrameDataView(frame, 0);
            if (!view.valid || view.threadName != "Main Thread") continue;
            frames++;
            double gcFrameMs = 0d;
            int gcEnd = -1;
            foreach (Measurement marker in markers.Values) marker.FrameMs = 0d;
            for (int sample = 0; sample < view.sampleCount; sample++)
            {
                string name = view.GetSampleName(sample);
                double milliseconds = view.GetSampleTimeMs(sample);
                int end = sample + view.GetSampleChildrenCountRecursive(sample);
                bool collection = name.StartsWith("GC.", StringComparison.Ordinal) && name != "GC.Alloc"
                    || name.Contains("GarbageCollector");
                if (collection)
                {
                    gcMarkers.TryGetValue(name, out var gc);
                    gcMarkers[name] = (gc.Count + 1, Math.Max(gc.MaxMs, milliseconds));
                    if (sample > gcEnd) { gcFrameMs += milliseconds; gcEnd = end; }
                }
                if (!markers.TryGetValue(name, out Measurement marker)) continue;
                marker.Samples++;
                marker.TotalMs += milliseconds;
                marker.FrameMs += milliseconds;
                marker.MaxSampleMs = Math.Max(marker.MaxSampleMs, milliseconds);
                for (int child = sample + 1; child <= end; child++)
                {
                    if (view.GetSampleName(child) != "GC.Alloc") continue;
                    long bytes = view.GetSampleMetadataCount(child) > 0 ? view.GetSampleMetadataAsLong(child, 0) : 0;
                    marker.Allocations++;
                    marker.Bytes += bytes;
                    string path = name;
                    for (int parent = sample + 1; parent < child; parent++)
                        if (parent + view.GetSampleChildrenCountRecursive(parent) >= child)
                            path += " > " + view.GetSampleName(parent);
                    callstack.Clear();
                    view.GetSampleCallstack(child, callstack);
                    foreach (ulong address in callstack)
                    {
                        string method = view.ResolveMethodInfo(address).methodName;
                        if (!string.IsNullOrEmpty(method)) path += " > " + method;
                    }
                    allocationPaths.TryGetValue(path, out var allocation);
                    allocationPaths[path] = (allocation.Count + 1, allocation.Bytes + bytes);
                }
            }
            foreach (Measurement marker in markers.Values)
                marker.MaxFrameMs = Math.Max(marker.MaxFrameMs, marker.FrameMs);
            gcMaxFrameMs = Math.Max(gcMaxFrameMs, gcFrameMs);
            if (gcFrameMs > 2d) gcFramesOverBudget++;
        }

        var lines = new List<string>
        {
            "Scenario " + scenario + "; " + frames + " main-thread frames, first five captured frames skipped.",
            string.Format(CultureInfo.InvariantCulture, "GC collection maximum per frame {0:F6}ms; frames over 2ms {1}.", gcMaxFrameMs, gcFramesOverBudget)
        };
        foreach (var pair in markers)
        {
            Measurement m = pair.Value;
            lines.Add(string.Format(CultureInfo.InvariantCulture,
                "{0}: {1} samples; mean/sample {2:F6}ms; mean/frame {3:F6}ms; max/sample {4:F6}ms; max/frame {5:F6}ms; {6} GC.Alloc descendants, {7}B.",
                pair.Key, m.Samples, m.Samples > 0 ? m.TotalMs / m.Samples : 0d,
                frames > 0 ? m.TotalMs / frames : 0d, m.MaxSampleMs, m.MaxFrameMs, m.Allocations, m.Bytes));
        }
        foreach (var pair in gcMarkers)
            lines.Add(string.Format(CultureInfo.InvariantCulture, "GC marker {0}: {1} samples; max {2:F6}ms.", pair.Key, pair.Value.Count, pair.Value.MaxMs));
        foreach (var pair in allocationPaths)
            lines.Add($"Allocation path {pair.Key}: {pair.Value.Count} samples, {pair.Value.Bytes}B.");
        File.WriteAllLines(folder + scenario + "CpuGc.txt", lines);
    }
}
