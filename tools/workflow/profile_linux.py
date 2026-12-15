#!/usr/bin/env python3
"""Sample host pressure around one command. Do not record command lines or logs."""
import argparse
import json
import os
import subprocess
import time
from datetime import datetime, timezone
from pathlib import Path


def counters():
    # Exclude guest fields, already counted in user/nice.
    readings = {}
    for line in Path("/proc/stat").read_text().splitlines():
        if line.startswith("cpu"):
            name, *ticks = line.split()
            readings[name] = list(map(int, ticks[:8]))
    return readings


def sample(previous, current):
    busy = {}
    for cpu, values in current.items():
        delta = [max(0, v - old) for v, old in zip(values, previous.get(cpu, values))]
        total = max(1, sum(delta))
        busy[cpu] = round((sum(delta) - delta[3] - delta[4]) * 100 / total, 2)
        if cpu == "cpu":
            wait = round(delta[4] * 100 / total, 2)
    mem = {line.split()[0].rstrip(":"): int(line.split()[1])
           for line in Path("/proc/meminfo").read_text().splitlines()}
    swap = {line.split()[0]: int(line.split()[1])
            for line in Path("/proc/vmstat").read_text().splitlines() if line.startswith("pswp")}
    return dict(utc=datetime.now(timezone.utc).isoformat(), busy_pct=busy, iowait_pct=wait,
                available_mib=mem["MemAvailable"] // 1024,
                swap_used_mib=(mem["SwapTotal"] - mem["SwapFree"]) // 1024, **swap)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("command", nargs=argparse.REMAINDER)
    args = parser.parse_args()
    if not args.command:
        parser.error("supply a command to measure")
    previous = counters()
    with args.output.open("x") as stream:
        baseline = sample(previous, previous)
        del baseline["busy_pct"], baseline["iowait_pct"]
        baseline.update(allowed=sorted(os.sched_getaffinity(0)), page_bytes=os.sysconf("SC_PAGE_SIZE"))
        print(json.dumps(baseline), file=stream, flush=True)
        start = time.monotonic()
        with subprocess.Popen(args.command) as task:
            while task.poll() is None:
                try:
                    task.wait(timeout=1)
                except subprocess.TimeoutExpired:
                    pass
                current = counters()
                data = sample(previous, current)
                data["elapsed_s"] = round(time.monotonic() - start, 3)
                print(json.dumps(data), file=stream, flush=True)
                previous = current
            return task.returncode


if __name__ == "__main__":
    raise SystemExit(main())
