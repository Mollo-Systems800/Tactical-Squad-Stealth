#!/usr/bin/env python3
"""Analyze committed D19 QA captures. Never certify the reference PC from a laptop run."""
import argparse
import csv
import hashlib
import json
import math
from pathlib import Path
from statistics import mean

PHASES = ("Patrol", "Cones", "Contact")
COUNTERS = {"mainThreadNs": ("Main Thread", "TimeNanoseconds"),
            "drawCalls": ("Draw Calls Count", "Count"),
            "allocatedBytes": ("GC Allocated In Frame", "Bytes")}
INTEGER = ("frame", "mainThreadNs", "drawCalls", "allocatedBytes", "gen0Collections", "focused",
           "activeGuards", "combatGuards", "activeSensors", "survivors")
TIMINGS = ("cpuFrameMs", "mainWorkMs", "renderWorkMs", "presentWaitMs", "gpuMs")


def percentile(values, fraction):
    ordered = sorted(values)
    if not ordered or not 0 < fraction <= 1:
        raise ValueError("Percentile requires samples and a fraction in (0, 1]")
    return ordered[max(0, math.ceil(fraction * len(ordered)) - 1)]


def statistics(values):
    return {"mean": mean(values), "p50": percentile(values, .5), "p95": percentile(values, .95),
            "p99": percentile(values, .99), "max": max(values)}


def sha256(path):
    digest = hashlib.sha256()
    with Path(path).open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def analyze(folder):
    folder = Path(folder)
    marker = folder / "report.json"
    if not marker.is_file():
        raise ValueError("No committed report.json: capture is running or interrupted")
    metadata = json.loads(marker.read_text(encoding="utf-8-sig"))
    if metadata.get("schema") != 1 or metadata.get("status") != "Completed" or metadata.get("origin") != "Automated":
        raise ValueError("Expected a completed schema-1 automated capture")
    if metadata.get("editor") or metadata.get("development") or metadata.get("width") != 1920 or metadata.get("height") != 1080:
        raise ValueError("Expected non-Development Player with actual 1920x1080 backbuffer")
    if not metadata.get("vSyncDisabled") or not metadata.get("frameRateUncapped") or metadata.get("difficulty") != "Normal":
        raise ValueError("Unexpected frame limiting or difficulty")
    phases = metadata.get("phases", [])
    requested_seconds = float(metadata.get("phaseSeconds", 20))
    if not math.isfinite(requested_seconds) or not 20 <= requested_seconds <= 120:
        raise ValueError("Invalid requested measurement window")
    if len(phases) != 3 or tuple(p.get("name") for p in phases) != PHASES:
        raise ValueError("Capture must contain exactly Patrol, Cones and Contact in order")
    grouped = {name: [] for name in PHASES}
    previous_phase, previous_frame, previous_elapsed, previous_stamp = -1, -1, 0, 0
    with (folder / "frames.csv").open(encoding="utf-8-sig", newline="") as source:
        for raw in csv.DictReader(source):
            name = raw.get("phase")
            if name not in grouped:
                raise ValueError("Unknown scenario")
            phase = PHASES.index(name)
            row = {key: int(raw[key]) for key in INTEGER}
            row.update((key, float(raw[key])) for key in ("elapsedSeconds", "frameMs"))
            if any(not math.isfinite(row[key]) or row[key] <= 0 for key in ("elapsedSeconds", "frameMs")):
                raise ValueError("Frame timing must be finite and positive")
            if phase < previous_phase or row["frame"] <= previous_frame:
                raise ValueError("Unordered or duplicate frames")
            if phase != previous_phase:
                previous_elapsed = 0
                previous_stamp = 0
            if row["elapsedSeconds"] <= previous_elapsed:
                raise ValueError("Scenario time must increase")
            if row["focused"] not in (0, 1) or any(row[key] < 0 for key in ("activeGuards", "combatGuards", "activeSensors", "survivors", "gen0Collections")):
                raise ValueError("Invalid census or focus")
            if any(row[key] < -1 for key in COUNTERS) or row["combatGuards"] > row["activeGuards"]:
                raise ValueError("Invalid counter or combat census")
            if grouped[name] and row["gen0Collections"] < grouped[name][-1]["gen0Collections"]:
                raise ValueError("Collection count cannot decrease within a scenario")
            if "timingStamp" in raw:
                stamp = int(raw["timingStamp"])
                if stamp < 0 or stamp > 0 and stamp <= previous_stamp:
                    raise ValueError("Duplicate or regressing asynchronous timing timestamp")
                row["timingStamp"] = stamp
                for key in TIMINGS:
                    value = float(raw[key])
                    if not math.isfinite(value) or value < -1:
                        raise ValueError("Invalid asynchronous frame timing")
                    row[key] = value
                if stamp > 0:
                    previous_stamp = stamp
            previous_phase, previous_frame, previous_elapsed = phase, row["frame"], row["elapsedSeconds"]
            grouped[name].append(row)
    units = dict(zip(metadata.get("counterNames", []), metadata.get("counterUnits", [])))
    measurements = []
    for phase in phases:
        name = phase["name"]
        rows = grouped[name]
        duration = float(phase["measuredSeconds"])
        load = float(phase["loadSeconds"])
        if not all(math.isfinite(v) and v > 0 for v in (duration, load)) or len(rows) != phase["frames"] or len(rows) < 60:
            raise ValueError("Missing frames or invalid duration/load for " + name)
        if phase.get("endReason") not in ("DurationReached", "MissionFinished"):
            raise ValueError("Incomplete scenario " + name)
        if name != "Contact" and (duration < requested_seconds - .1 or phase["endReason"] != "DurationReached"):
            raise ValueError("Patrol and Cones require their full requested window")
        if name == "Contact" and duration < 1:
            raise ValueError("Insufficient contact observation")
        total_seconds = sum(row["frameMs"] for row in rows) / 1000
        if abs(total_seconds - duration) > max(.25, duration * .1) or rows[-1]["elapsedSeconds"] > duration:
            raise ValueError("Frame times do not cover reported duration for " + name)
        if metadata.get("terminalIntervalIncluded") and abs(rows[-1]["elapsedSeconds"] - duration) > .00001:
            raise ValueError("Missing terminal measurement interval for " + name)
        frame_ms = statistics([row["frameMs"] for row in rows])
        result = {"name": name, "frames": len(rows), "seconds": duration, "loadSeconds": load,
                  "frameMs": frame_ms, "averageFps": 1000 / frame_ms["mean"],
                  "framesOver16_67ms": sum(row["frameMs"] > 1000 / 60 for row in rows),
                  "focusedFraction": mean(row["focused"] for row in rows),
                  "gen0Collections": rows[-1]["gen0Collections"] - rows[0]["gen0Collections"],
                  "activeGuardsMin": min(row["activeGuards"] for row in rows),
                  "activeSensorsMin": min(row["activeSensors"] for row in rows),
                  "survivorsMin": min(row["survivors"] for row in rows),
                  "combatGuardsMax": max(row["combatGuards"] for row in rows),
                  "endReason": phase["endReason"], "metrics": {}, "unavailable": []}
        timed = [row for row in rows if row.get("timingStamp", 0) > 0 and row.get("cpuFrameMs", -1) > 0]
        result["frameTiming"] = {"coverage": len(timed) / len(rows),
                                 "note": "Asynchronous native timings delivered during capture, not aligned to the current CSV frame."}
        for key in TIMINGS:
            values = [row[key] for row in timed if row[key] >= 0 and (key == "presentWaitMs" or row[key] > 0)]
            result["frameTiming"][key] = statistics(values) if values else None
        for key, (counter, expected_unit) in COUNTERS.items():
            values = [row[key] for row in rows]
            valid = units.get(counter) == expected_unit and all(v >= 0 for v in values)
            if key != "allocatedBytes":
                valid = valid and max(values) > 0
            result["metrics"][key] = statistics(values) if valid else None
            if not valid:
                result["unavailable"].append(key)
        stable = result["focusedFraction"] >= .95
        population = (result["activeGuardsMin"] == 10 and result["activeSensorsMin"] == 14 and result["survivorsMin"] == 3) if name != "Contact" else result["combatGuardsMax"] > 0
        draw = result["metrics"]["drawCalls"]
        result["localGates"] = {
            "focused": "PASS" if stable else "FAIL", "population": "PASS" if population else "FAIL",
            "p95Within60FpsBudget": "PASS" if frame_ms["p95"] <= 1000 / 60 else "FAIL",
            "drawCallsBelow1500": "PENDING" if draw is None else "PASS" if draw["max"] < 1500 else "FAIL",
            "loadBelow15Seconds": "PASS" if load < 15 else "FAIL"}
        measurements.append(result)
    return {"schema": 1, "runId": metadata["runId"], "hardware": {k: metadata.get(k) for k in ("gpu", "cpu", "systemMemoryMB", "graphicsApi")},
            "requestedPhaseSeconds": requested_seconds, "terminalIntervalIncluded": metadata.get("terminalIntervalIncluded", False),
            "scope": "Three controlled short scenarios in a separate instrumented Release Player; not full-mission certification",
            "referenceHardwareCertification": "PENDING", "cleanMachineCertification": "PENDING", "gcPauseUnder2ms": "PENDING",
            "note": "Gen0 counts do not measure GC pause duration. Whole-Player allocation counters do not attribute allocations to sensors. Missing counters remain null.",
            "sources": {"report.json": sha256(marker), "frames.csv": sha256(folder / "frames.csv")}, "scenarios": measurements}


def markdown(report):
    def safe(value):
        return str(value).replace("|", "/").replace("\n", " ")
    lines = ["# Medición del Player · QA", "", "Run: " + safe(report["runId"]), "",
             safe(report["hardware"].get("gpu")) + " · " + safe(report["hardware"].get("cpu")), "",
             "1920 × 1080, Normal, sin VSync ni límite de FPS. Build de QA instrumentada; no certifica el ZIP del Día 18 ni el hardware de referencia.", "",
             "| Escenario | Frames | FPS medios | Frame p95 / máximo (ms) | Draw calls máx. | Asignación máx. (B/frame) | Carga (s) | Foco |",
             "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |"]
    for s in report["scenarios"]:
        draw, alloc = s["metrics"]["drawCalls"], s["metrics"]["allocatedBytes"]
        lines.append(f"| {s['name']} | {s['frames']} | {s['averageFps']:.1f} | {s['frameMs']['p95']:.3f} / {s['frameMs']['max']:.3f} | {draw['max'] if draw else 'N/D'} | {alloc['max'] if alloc else 'N/D'} | {s['loadSeconds']:.3f} | {s['focusedFraction']:.1%} |")
    lines += ["", "Los frames se registran en buffers fijos; la exportación empieza después de terminar la captura. FPS medios = 1000 / media del tiempo de frame.", "",
              "Los contadores no disponibles permanecen null/N/D. El contador de asignación pertenece al Player completo. Gen0 no mide duración de pausas de GC ni prueba cero asignaciones en sensores.", "",
              "Frames por encima de 16,67 ms: " + ", ".join(s['name'] + "=" + str(s['framesOver16_67ms']) for s in report['scenarios']) + ".", "",
              "Pendientes: GTX 1060 / 16 GB, misión completa, máquina sin Unity, pausas de GC <2 ms y sesiones humanas. Revisar también foco, población y todos los gates de analysis.json; una media alta no garantiza 60 FPS estables.", ""]
    return "\n".join(lines)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path)
    args = parser.parse_args()
    try:
        report = analyze(args.capture)
        (args.capture / "analysis.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        (args.capture / "analysis.md").write_text(markdown(report), encoding="utf-8")
    except (ValueError, KeyError, TypeError, OSError) as error:
        parser.exit(2, f"Capture rejected: {error}\n")
    print(json.dumps(report, ensure_ascii=False, indent=2))
