#!/usr/bin/env python3
"""Analyze committed local D17 records. Automated attempts never count as human evidence."""
import argparse
import csv
import json
from collections import defaultdict
from pathlib import Path
from statistics import mean


def one_row(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    if len(rows) != 1:
        raise ValueError(f"Expected exactly one record in {path.name}")
    return rows[0]


def analyze(directory, sessions=(), revision=None, qualitative=None):
    errors, attempts, seen = [], [], set()
    paths = sorted(Path(directory).rglob("*.started.csv"))
    # A copied summary remains analyzable if its started marker was omitted during export.
    paths += sorted(Path(directory).rglob("*.summary.csv"))
    for path in paths:
        try:
            identity = one_row(path)
            attempt = identity["attempt"]
            if attempt in seen:
                continue
            seen.add(attempt)
            if identity["origin"] != "Human" or identity["difficulty"] != "Normal":
                continue
            if sessions and identity["session"] not in sessions:
                continue
            if revision and identity["revision"] != revision:
                continue
            if identity["schema"] != "1":
                raise ValueError(f"Unsupported schema in {path.name}")
            summary_path = path.with_name(attempt + ".summary.csv")
            row = one_row(summary_path) if summary_path.exists() else dict(identity, outcome="Interrupted", success="0")
            if any(row[key] != identity[key] for key in ("attempt", "session", "participant", "difficulty", "origin", "tuning", "revision")):
                raise ValueError(f"Identity mismatch for {attempt}")
            row["committed"] = summary_path.exists()
            row["fairness"] = None
            feedback = path.with_name(attempt + ".feedback.csv")
            if feedback.exists():
                rating = one_row(feedback)
                value = int(rating["fairness"])
                if rating["attempt"] != attempt or not 1 <= value <= 5:
                    raise ValueError(f"Invalid fairness rating for {attempt}")
                row["fairness"] = value
            if row["committed"]:
                for key in ("elapsed_s", "wall_s"):
                    value = float(row[key])
                    if not 0 <= value < float("inf"):
                        raise ValueError(f"Invalid {key} for {attempt}")
                if row["success"] not in ("0", "1") or not 0 <= int(row["first_entry"]) <= 3 or int(row["dropped"]) < 0:
                    raise ValueError(f"Invalid metrics for {attempt}")
                if row["success"] == "1" and (row["outcome"] != "Extracted" or int(row["primaries"]) != 2 or int(row["extracted"]) < 1):
                    raise ValueError(f"Inconsistent completion for {attempt}")
                if not path.with_name(attempt + ".events.csv").exists():
                    raise ValueError(f"Missing committed route log for {attempt}")
            attempts.append(row)
        except (ValueError, KeyError, OSError, csv.Error) as error:
            errors.append(str(error))

    participants = sorted({row["participant"] for row in attempts})
    session_ids = sorted({row["session"] for row in attempts})
    completed = [row for row in attempts if row["committed"]]
    durations = [float(row["elapsed_s"]) for row in completed]
    successes = [row for row in attempts if row["success"] == "1"]
    ratings, routes = defaultdict(list), defaultdict(set)
    for row in attempts:
        if row["fairness"] is not None:
            ratings[row["participant"]].append(row["fairness"])
        if row["committed"] and int(row["dropped"]) == 0 and int(row["first_entry"]) > 0:
            routes[row["participant"]].add(int(row["first_entry"]))
    fair_mean = mean(mean(values) for values in ratings.values()) if ratings else None
    completion = len(successes) / len(attempts) if attempts else None
    duration = mean(durations) if durations else None
    notes, blockers = {}, []
    if qualitative:
        try:
            with Path(qualitative).open(encoding="utf-8-sig", newline="") as stream:
                for row in csv.DictReader(stream):
                    if row["attempt"] not in {attempt["attempt"] for attempt in attempts}:
                        continue
                    if row["blocker"] not in ("0", "1"):
                        raise ValueError("Qualitative blocker must be 0 or 1")
                    if row["attempt"] in notes:
                        raise ValueError("Duplicate qualitative attempt " + row["attempt"])
                    notes[row["attempt"]] = row
                    if row["blocker"] == "1":
                        blockers.append(row["attempt"])
        except (ValueError, KeyError, OSError, csv.Error) as error:
            errors.append(str(error))
    gates = {
        "sessions_3_to_5": 3 <= len(session_ids) <= 5,
        "participants_at_least_3": len(participants) >= 3,
        "two_entry_routes_per_participant": bool(participants) and all(len(routes[p]) >= 2 for p in participants),
        "normal_completion_at_least_50_percent": completion is not None and completion >= 0.5,
        "mean_simulation_duration_8_to_15_minutes": duration is not None and 480 <= duration <= 900,
        "fairness_at_least_4_of_5": fair_mean is not None and fair_mean >= 4,
        "all_participants_rated": bool(participants) and all(p in ratings for p in participants),
        "single_balance_revision": len({(row["revision"], row["tuning"]) for row in attempts}) == 1,
        "all_attempts_committed": bool(attempts) and len(completed) == len(attempts),
        "no_dropped_route_events": bool(completed) and all(int(row["dropped"]) == 0 for row in completed),
        "qualitative_coverage": bool(attempts) and all(row["attempt"] in notes for row in attempts),
        "zero_reported_blockers": bool(notes) and not blockers,
        "valid_csv": not errors,
    }
    missing_evidence = not all(gates[key] for key in (
        "sessions_3_to_5", "participants_at_least_3", "all_participants_rated", "single_balance_revision",
        "all_attempts_committed", "qualitative_coverage"))
    status = "INVALID" if errors else "PENDING" if missing_evidence else "GO" if all(gates.values()) else "NO_GO"
    return {
        "status": status, "scope": "Human / Normal", "attempts": len(attempts), "sessions": len(session_ids),
        "participants": len(participants), "completion_rate": completion, "mean_elapsed_s": duration,
        "mean_success_elapsed_s": mean(float(row["elapsed_s"]) for row in successes) if successes else None,
        "fairness_participant_mean": fair_mean, "rated_participants": len(ratings),
        "entry_routes": {p: sorted(routes[p]) for p in participants}, "blocker_attempts": blockers,
        "gates": gates, "errors": errors,
        "performance_reference": "Separate GTX 1060 / 16 GB / 1080p measurement required; CSV does not certify 60 FPS.",
    }


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--session", action="append", default=[])
    parser.add_argument("--revision")
    parser.add_argument("--qualitative", type=Path)
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    report = analyze(args.directory, args.session, args.revision, args.qualitative)
    rendered = json.dumps(report, indent=2, ensure_ascii=False) + "\n"
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(rendered, encoding="utf-8")
    print(rendered, end="")
    raise SystemExit(0 if report["status"] == "GO" else 2 if report["status"] == "PENDING" else 1)
