using System.IO;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Day18BuildAudit
{
    public static void Run()
    {
        Directory.CreateDirectory("Logs/Day18");
        BuildReport report = BuildReport.GetLatestReport();
        if (report == null) throw new System.InvalidOperationException("No build report available.");
        using var writer = new StreamWriter("Logs/Day18/PreviousBuildErrors.txt");
        writer.WriteLine($"{report.summary.result}, errors {report.summary.totalErrors}, warnings {report.summary.totalWarnings}");
        foreach (BuildStep step in report.steps)
            foreach (BuildStepMessage message in step.messages)
                if (message.type == LogType.Error || message.type == LogType.Exception || message.type == LogType.Assert)
                    writer.WriteLine(step.name + " / " + message.content);
    }
}
