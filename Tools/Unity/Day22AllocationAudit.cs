using System;
using System.Collections.Generic;
using System.IO;
using UnityEditorInternal;

// Offline allocation ancestry; no changes to the recorded Player or its gameplay state.
public static class Day22AllocationAudit
{
    public static void ReadBaseline() => Read("Logs/Day21/ProfileCaptures/20261123T052307864-1ba99f6f", "BaselineAllocationPaths.json");

    public static void ReadLatest()
    {
        string[] folders = Directory.GetDirectories("Logs/Day22/ProfileCaptures");
        Array.Sort(folders, StringComparer.Ordinal);
        for (int i = folders.Length - 1; i >= 0; i--)
        {
            string commit = Path.Combine(folders[i], "report.json");
            if (!File.Exists(commit)) continue;
            var report = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(commit));
            if ((string)report["status"] != "Completed" || (bool?)report["profileCapture"] != true) continue;
            Read(folders[i], "AllocationPaths.json");
            return;
        }
        throw new InvalidOperationException("No completed D22 capture.");
    }

    private static void Read(string folder, string output)
    {
        string[] files = Directory.GetFiles(folder, "Contact-*.raw");
        Array.Sort(files, StringComparer.Ordinal);
        var rows = new List<object>();
        foreach (string source in files)
        {
            if (!ProfilerDriver.LoadProfile(Path.GetFullPath(source), false)) throw new IOException(source);
            for (int frame = ProfilerDriver.firstFrameIndex; frame <= ProfilerDriver.lastFrameIndex; frame++)
            {
                using var view = ProfilerDriver.GetRawFrameDataView(frame, 0);
                if (!view.valid || view.threadName != "Main Thread") continue;
                var identity = new Guid("a6304651-4841-453f-b08e-e5550f7941bb");
                if (view.GetFrameMetaDataCount(identity, 0) != 1) continue;
                var metadata = view.GetFrameMetaData<int>(identity, 0);
                if (metadata.Length != 3 || metadata[0] != 1 || metadata[1] != 2)
                    throw new InvalidDataException("Invalid Contact frame identity.");
                for (int sample = 0; sample < view.sampleCount; sample++)
                {
                    if (view.GetSampleName(sample) != "Blackout.Guard.Tick") continue;
                    int end = sample + view.GetSampleChildrenCountRecursive(sample);
                    for (int child = sample + 1; child <= end; child++)
                    {
                        if (view.GetSampleName(child) != "GC.Alloc") continue;
                        long bytes = view.GetSampleMetadataCount(child) > 0 ? view.GetSampleMetadataAsLong(child, 0) : 0;
                        var path = new List<string> { "Blackout.Guard.Tick" };
                        for (int parent = sample + 1; parent < child; parent++)
                            if (parent + view.GetSampleChildrenCountRecursive(parent) >= child) path.Add(view.GetSampleName(parent));
                        rows.Add(new { file = Path.GetFileName(source), rawFrame = frame, engineFrame = metadata[2], bytes, path = path.ToArray() });
                    }
                }
            }
        }
        if (files.Length == 0) throw new InvalidOperationException("Missing Contact trace.");
        Directory.CreateDirectory("Logs/Day22");
        File.WriteAllText("Logs/Day22/" + output, Newtonsoft.Json.JsonConvert.SerializeObject(rows, Newtonsoft.Json.Formatting.Indented));
    }
}
