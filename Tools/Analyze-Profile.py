#!/usr/bin/env python3
"""Join D21 CPU traces by emitted engine-frame identity, never by raw index or native timing latency."""
import argparse
import csv
import hashlib
import json
import math
import re
from pathlib import Path

IDENTITY = "a6304651-4841-453f-b08e-e5550f7941bb"
PHASES = ("Patrol", "Cones", "Contact")
FLOATS = ("mainFrameMs", "mainGcMs", "mainPresentWaitMs", "mainRenderWaitMs",
          "targetFrameWaitMs", "visionMs", "guardMs", "benchmarkMs")
BYTES = ("mainAllocatedBytes", "benchmarkAllocatedBytes", "visionAllocatedBytes",
         "detectionAllocatedBytes", "lightingAllocatedBytes", "guardAllocatedBytes")


def digest(path):
    result = hashlib.sha256()
    with Path(path).open("rb") as file:
        for block in iter(lambda: file.read(1024 * 1024), b""): result.update(block)
    return result.hexdigest()


def stats(values):
    values = sorted(values)
    return {"mean": sum(values) / len(values), "p95": values[math.ceil(.95 * len(values)) - 1],
            "p99": values[math.ceil(.99 * len(values)) - 1], "max": values[-1]}


def analyze(folder):
    folder = Path(folder)
    report = json.loads((folder / "report.json").read_text(encoding="utf-8-sig"))
    if (report.get("schema") != 1 or report.get("status") != "Completed" or report.get("origin") != "Automated"
            or not report.get("development") or report.get("editor") or not report.get("profileCapture")
            or report.get("frameIdentityGuid") != IDENTITY):
        raise ValueError("Expected a completed Development automated capture with exact identity metadata")
    if (report.get("width"), report.get("height"), report.get("difficulty")) != (1920, 1080, "Normal"):
        raise ValueError("Expected actual 1080p Normal capture")
    if (folder / "ProfileExport.txt").read_text().strip() != IDENTITY:
        raise ValueError("Missing committed offline export")
    phases = report.get("phases", [])
    if tuple(p.get("name") for p in phases) != PHASES:
        raise ValueError("Expected all three phases in order")
    rows = {name: {} for name in PHASES}
    previous_frame = -1
    previous_phase = 0
    with (folder / "frames.csv").open(encoding="utf-8-sig", newline="") as source:
        for row in csv.DictReader(source):
            name, number = row["phase"], int(row["frame"])
            phase = PHASES.index(name)
            ms, elapsed = float(row["frameMs"]), float(row["elapsedSeconds"])
            if phase < previous_phase or number <= previous_frame or not all(math.isfinite(v) and v > 0 for v in (ms, elapsed)):
                raise ValueError("Invalid, unordered or duplicate measurement frame")
            if rows[name] and elapsed <= next(reversed(rows[name].values()))["elapsedSeconds"]:
                raise ValueError("Non-increasing elapsed time")
            rows[name][number] = dict(frame=number, frameMs=ms, elapsedSeconds=elapsed,
                                      focused=int(row["focused"]), gen0Collections=int(row["gen0Collections"]),
                                      guards=int(row["activeGuards"]), sensors=int(row["activeSensors"]),
                                      combat=int(row["combatGuards"]), survivors=int(row["survivors"]))
            census = rows[name][number]
            if census["focused"] not in (0, 1) or any(census[key] < 0 for key in ("gen0Collections", "guards", "sensors", "combat", "survivors")) or census["combat"] > census["guards"]:
                raise ValueError("Invalid census or focus")
            previous_frame, previous_phase = number, phase
    sources = [folder / "report.json", folder / "frames.csv", folder / "ProfileExport.txt"]
    scenarios = []
    for phase in phases:
        name = phase["name"]
        measured = rows[name]
        if len(measured) != phase["frames"] or len(measured) < 60:
            raise ValueError("Missing measurement frames")
        values = list(measured.values())
        duration = float(phase["measuredSeconds"])
        requested = float(report.get("phaseSeconds", 20))
        if not math.isfinite(duration) or duration <= 0 or abs(sum(r["frameMs"] for r in values) / 1000 - duration) > max(.25, duration * .1):
            raise ValueError("Inconsistent measurement duration")
        if report.get("terminalIntervalIncluded") and abs(values[-1]["elapsedSeconds"] - duration) > .00001:
            raise ValueError("Missing terminal measurement interval")
        if name != "Contact" and (phase["endReason"] != "DurationReached" or duration < requested - .1):
            raise ValueError("Incomplete non-contact window")
        if name == "Contact" and (duration < 1 or phase["endReason"] not in ("DurationReached", "MissionFinished")):
            raise ValueError("Incomplete contact window")
        exported = folder / (name + "ProfileFrames.csv")
        sources.append(exported)
        details = folder / (name + "CpuOutliers.json")
        if details.is_file(): sources.append(details)
        trace = {}
        chunks = set()
        previous = -1
        with exported.open(encoding="utf-8-sig", newline="") as source:
            for row in csv.DictReader(source):
                number = int(row["engineFrame"])
                if row["phase"] != name or number <= previous or number not in measured:
                    raise ValueError("Trace identity is duplicate, wrong-phase, unordered or absent from CSV")
                data = {key: float(row[key]) for key in FLOATS}
                data.update({key: int(row[key]) for key in BYTES})
                if any(not math.isfinite(v) or v < 0 for v in data.values()):
                    raise ValueError("Invalid CPU trace values")
                data.update(engineFrame=number, rawFrame=int(row["rawFrame"]))
                if report.get("profileChunkFrames"):
                    chunk = row.get("traceChunk", "")
                    if not re.fullmatch(re.escape(name) + r"-\d{3}\.raw", chunk) or not (folder / chunk).is_file():
                        raise ValueError("Missing or unsafe trace chunk")
                    data["traceChunk"] = chunk
                    chunks.add(chunk)
                # The measured delta ends at this Update. Keep both CPU neighbours explicit;
                # do not pretend asynchronous GPU/FrameTiming samples have this identity.
                trace[number] = data
                previous = number
        expected = int(phase["profiledFrames"])
        if expected < 30 or len(trace) != expected:
            raise ValueError("Insufficient exact identity coverage")
        sources.extend(folder / chunk for chunk in sorted(chunks))
        outliers = []
        for number, row in measured.items():
            if row["frameMs"] <= 1000 / 30:
                continue
            outliers.append(dict(row, cpuContext=[trace[n] for n in (number - 1, number, number + 1) if n in trace]))
        scenarios.append(dict(name=name, frames=len(measured), seconds=duration,
                              frameMs=stats([r["frameMs"] for r in values]),
                              focusedFraction=sum(r["focused"] for r in values) / len(values),
                              populationValid=all(r["guards"] == 10 and r["sensors"] == 14 and r["survivors"] == 3 for r in values) if name != "Contact" else values[0]["guards"] == 10 and values[0]["sensors"] == 14 and values[0]["survivors"] == 3 and max(r["combat"] for r in values) > 0,
                              exactTraceFrames=len(trace), expectedProfileFrames=expected,
                              identityCoverage=len(trace) / expected,
                              framesOver33_33ms=len(outliers), outliers=outliers,
                              gcFramesOver2ms=sum(r["mainGcMs"] > 2 for r in trace.values()),
                              traceMetrics={key: stats([r[key] for r in trace.values()]) for key in FLOATS},
                              traceAllocationBytes={key: sum(r[key] for r in trace.values()) for key in BYTES}))
    return dict(schema=1, runId=report["runId"], mode="Development CPU diagnosis only",
                observationConditionsValid=all(s["focusedFraction"] == 1 and s["populationValid"] for s in scenarios),
                terminalIntervalIncluded=report.get("terminalIntervalIncluded", False),
                requestedFrameRate=report.get("requestedFrameRate"), scenarios=scenarios,
                note="All emitted trace frames retained, including startup. CPU identities are exact; frameMs is the interval ending at that Update. Neighbour contexts are shown explicitly. Native timings remain asynchronous. Parent allocation trees overlap and must not be summed. This does not certify Release FPS or reference hardware.",
                sourceSHA256={p.name: digest(p) for p in sources})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    args = parser.parse_args()
    result = analyze(args.folder)
    destination = args.folder / "profile-analysis.json"
    temporary = destination.with_suffix(".json.tmp")
    temporary.write_text(json.dumps(result, indent=2, ensure_ascii=False), encoding="utf-8")
    temporary.replace(destination)
    print(destination)


if __name__ == "__main__":
    main()
