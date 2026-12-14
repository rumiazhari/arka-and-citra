"""Compare matched Godot --ecology runs. Use timings.txt or raw logs."""
import argparse
import re
from pathlib import Path
from statistics import median

DEFAULT = Path(__file__).resolve().parents[1] / "docs/qa/ecology"


def read(folder):
    source = folder / "timings.txt"
    log = (source if source.exists() else folder / "log").read_text(encoding="utf-8")
    if "ERROR:" in log:
        raise ValueError(f"Godot errors in {folder}")
    device = next(line for line in log.splitlines() if "Using Device" in line)
    rows = {}
    for site, eye, ms, draws in re.findall(r"ECO_MS (\w+) eye=(True|False) ([\d.]+) draws=(\d+)", log):
        key = site + ("-eye" if eye == "True" else "-iso")
        image = folder / f"world-{key}.jpg"
        if key in rows or not image.read_bytes().startswith(b"\xff\xd8") or min(float(ms), int(draws)) <= 0:
            raise ValueError(f"Invalid sample {key}")
        rows[key] = float(ms), int(draws)
    if set(rows) != {f"{s}-{m}" for s in ("garden", "lane", "bend", "bank") for m in ("iso", "eye")}:
        raise ValueError(f"Incomplete sweep in {folder}")
    return device, rows


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    for name in ("before", "after"):
        cli.add_argument(name, type=Path, nargs="?", default=DEFAULT / name)
    args = cli.parse_args()
    device, before = read(args.before)
    other, after = read(args.after)
    if device != other:
        raise SystemExit("Renderer mismatch")
    print(device)
    failures = []
    for key, (ms, draws) in before.items():
        now, calls = after[key]
        print(f"| {key} | {ms:.2f} | {now:.2f} | {draws} | {calls} |")
        if calls > draws + 270:
            failures.append(key)
    base, result = (median(ms for ms, _ in run.values()) for run in (before, after))
    print(f"Median of view means {base:.2f} -> {result:.2f} ms")
    if result > base * 1.25 or failures:
        raise SystemExit(f"Review timing or draw budget. Over-budget views {failures}")


if __name__ == "__main__":
    main()
