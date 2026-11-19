#!/usr/bin/env python3
"""Summarize local session timings or time one command, without copying its content."""

import argparse
from datetime import datetime, timezone
import json
from pathlib import Path
import re
import subprocess
import time


TOOL_TYPES = {"CommandExecution", "Extension", "McpToolCall", "ImageView", "FileChange"}


def timestamp(value):
    if isinstance(value, (int, float)):
        return value / 1000 if value > 100_000_000_000 else value
    return datetime.fromisoformat(value.replace("Z", "+00:00")).timestamp()


def iso(value):
    return datetime.fromtimestamp(value, timezone.utc).isoformat()


def union_seconds(intervals):
    merged = []
    for start, end in sorted(intervals):
        if end <= start:
            continue
        if merged and start <= merged[-1][1]:
            merged[-1][1] = max(merged[-1][1], end)
        else:
            merged.append([start, end])
    return sum(end - start for start, end in merged)


def category(item):
    if item["type"] != "CommandExecution":
        return item["type"]
    command = item.get("command", "")
    command = " ".join(command) if isinstance(command, list) else str(command)
    # Export fixed labels only: never commands, arguments, output, or message text.
    for pattern, label in [
        (r"\bunity\s+test\b", "Unity tests"),
        (r"\bunity\s+build\b", "Unity build"),
        (r"\bunity\s+open\b", "Editor open"),
        (r"\bunity\s+(command|status)\b", "Editor command/status"),
        (r"-executeMethod|-batchmode", "Direct Unity batch"),
    ]:
        if re.search(pattern, command):
            return label
    return "Other command"


def analyse(args):
    starts, ends, spans = {}, {}, {}
    malformed = 0
    with args.session.open(encoding="utf-8") as source:
        for line in source:
            try:
                row = json.loads(line)
            except json.JSONDecodeError:
                malformed += 1  # A live session may have an incomplete final line.
                continue
            if row.get("type") != "event_msg":
                continue
            payload = row.get("payload", {})
            kind = payload.get("type")
            turn_id = payload.get("turn_id")
            if kind == "task_started":
                starts[turn_id] = timestamp(row["timestamp"])
            elif kind == "task_complete":
                ends[turn_id] = timestamp(row["timestamp"])
                starts.setdefault(turn_id, timestamp(payload["started_at"]))
            elif kind == "item_completed":
                item = payload.get("item", {})
                if item.get("type") not in TOOL_TYPES | {"ContextCompaction"}:
                    continue
                start = payload["started_at_ms"] / 1000
                end = payload["completed_at_ms"] / 1000
                key = item["id"]
                previous = spans.get(key)
                if previous is None or end - start > previous["end"] - previous["start"]:
                    spans[key] = {"start": start, "end": end,
                                  "category": category(item), "kind": item["type"]}

    since = timestamp(args.since) if args.since else float("-inf")
    until = timestamp(args.until) if args.until else float("inf")
    turns = []
    for turn_id, end in sorted(ends.items(), key=lambda pair: starts[pair[0]]):
        start = starts[turn_id]
        if not since <= start < until or end < start:
            continue
        observed = [dict(span, start=max(start, span["start"]), end=min(end, span["end"]))
                    for span in spans.values() if span["start"] < end and span["end"] > start]
        tools = [(span["start"], span["end"]) for span in observed if span["kind"] in TOOL_TYPES]
        all_intervals = [(span["start"], span["end"]) for span in observed]
        active = union_seconds(tools)
        covered = union_seconds(all_intervals)
        elapsed = end - start
        turns.append({
            "start_utc": iso(start), "end_utc": iso(end),
            "elapsed_s": round(elapsed, 3),
            "recorded_tool_active_s": round(active, 3),
            "context_only_s": round(covered - active, 3),
            "unattributed_s": round(max(0, elapsed - covered), 3),
            "observed_operations": len(observed),
            "slow_spans": [{"start_utc": iso(span["start"]),
                            "end_utc": iso(span["end"]),
                            "elapsed_s": round(span["end"] - span["start"], 3),
                            "category": span["category"]}
                           for span in sorted(observed, key=lambda span: span["end"] - span["start"],
                                              reverse=True)[:10]],
        })
    report = {"schema_version": 1, "generated_utc": iso(time.time()),
              "method": "Observed completed tool intervals; overlaps counted once. "
                        "Unattributed time is not a measurement of model inference. "
                        "Background tools may overlap agent work. Item timings can omit overhead.",
              "malformed_lines": malformed, "turns": turns}
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2))
    if not turns:
        raise SystemExit("No completed turns found; check the range and local log schema.")


def run(args):
    command = args.command[1:] if args.command[:1] == ["--"] else args.command
    if not command:
        raise SystemExit("Provide a command after --.")
    if not re.fullmatch(r"[A-Za-z0-9_.-]{1,60}", args.phase):
        raise SystemExit("Phase must be a short label using letters, digits, dots, _ or -.")
    args.events.parent.mkdir(parents=True, exist_ok=True)
    started = time.monotonic()
    started_utc = iso(time.time())

    def record(event):
        with args.events.open("a", encoding="utf-8") as stream:
            stream.write(json.dumps(event) + "\n")

    record({"phase": args.phase, "event": "start", "time_utc": started_utc})
    result = 127
    try:
        result = subprocess.run(command, check=False).returncode
    except KeyboardInterrupt:
        result = 130
    except OSError:
        # Avoid echoing a command/path that might contain private arguments.
        print("Could not start measured command.")
    finally:
        event = {"phase": args.phase, "event": "end", "time_utc": iso(time.time()),
                 "started_utc": started_utc, "elapsed_s": round(time.monotonic() - started, 3),
                 "exit_code": result}
        record(event)
        print(json.dumps(event))
    raise SystemExit(result if result >= 0 else 128 - result)


def mark(args):
    """Record an activity boundary, not a claim about CPU/inference usage."""
    for value in (args.phase, args.reason):
        if value and not re.fullmatch(r"[A-Za-z0-9_.-]{1,80}", value):
            raise SystemExit("Use short, non-sensitive labels (letters, digits, dots, _ or -).")
    event = {"phase": args.phase, "event": args.event, "time_utc": iso(time.time())}
    if args.reason:
        event["reason"] = args.reason
    args.events.parent.mkdir(parents=True, exist_ok=True)
    with args.events.open("a", encoding="utf-8") as stream:
        stream.write(json.dumps(event) + "\n")
    print(json.dumps(event))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="mode", required=True)
    analysis = commands.add_parser("analyse", help="Read one explicitly selected local session JSONL.")
    analysis.add_argument("session", type=Path)
    analysis.add_argument("--since", help="Inclusive UTC ISO timestamp of turn start.")
    analysis.add_argument("--until", help="Exclusive UTC ISO timestamp of turn start.")
    analysis.add_argument("--output", type=Path)
    analysis.set_defaults(action=analyse)
    measured = commands.add_parser("run", help="Time a foreground command without logging its argv/output.")
    measured.add_argument("--phase", required=True)
    measured.add_argument("--events", type=Path, default=Path("Artifacts/Diagnostics/feedback-timing.jsonl"))
    measured.add_argument("command", nargs=argparse.REMAINDER)
    measured.set_defaults(action=run)
    marker = commands.add_parser("mark", help="Record a phase boundary or retry/milestone label.")
    marker.add_argument("--phase", required=True)
    marker.add_argument("--event", choices=("start", "end", "retry", "milestone"), default="start")
    marker.add_argument("--reason", default="")
    marker.add_argument("--events", type=Path, default=Path("Artifacts/Diagnostics/feedback-timing.jsonl"))
    marker.set_defaults(action=mark)
    args = parser.parse_args()
    args.action(args)


if __name__ == "__main__":
    main()
