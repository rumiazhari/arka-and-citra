"""Validate a pair of review-jakarta output trees and compare submission cost.

Run with Python 3 and Pillow. Input trees must use the same renderer, resolution,
lighting, view names and quality settings for the two district runs.
"""
import argparse
import re
from pathlib import Path
from statistics import median

from PIL import Image

VIEWS = "passage kost gang warung home roofs wires".split()
DAYS = (0, 7, 30, 90, 365)


def read(folder, expected, day=365, base=False):
    text = (folder / "run.txt").read_text(encoding="utf-8-sig")
    if "ERROR:" in text:
        raise ValueError(f"Engine error in {folder}")
    blackout = folder.name == "blackout"
    if not base and f"JAKARTA day={day} blackout={blackout}" not in text:
        raise ValueError(f"Wrong age or mains state in {folder}")
    device = next(line for line in text.splitlines() if "Using Device" in line)
    tier = next(line for line in text.splitlines() if line.startswith("P05 tier="))
    sun = next(line for line in text.splitlines() if line.startswith("P10 altitude="))
    names = [f"{view}-{camera}" for view in expected for camera in ("iso", "eye")]
    data = re.findall(r"^ART world-([\w-]+)\.jpg objects=(\d+) draws=(\d+) primitives=(\d+)", text, re.M)
    if [row[0] for row in data] != names:
        raise ValueError(f"Unexpected review sequence in {folder}")
    stats = {}
    sizes = set()
    for key, objects, draws, primitives in data:
        path = folder / f"world-{key}.jpg"
        if f"WORLD_CAPTURE {path.name}" not in text or min(int(draws), int(primitives)) < 1:
            raise ValueError(f"Missing camera or invalid counters for {path}")
        with Image.open(path) as frame:
            sizes.add(frame.size)
            histogram = frame.convert("L").histogram()
            if sum(bool(v) for v in histogram) < 32:
                raise ValueError(f"Check for a blank view in {path}")
            luma = sum(i * v for i, v in enumerate(histogram)) / sum(histogram)
        stats[key] = int(objects), int(draws), int(primitives), luma
    if len(sizes) != 1:
        raise ValueError(f"Changed resolution in {folder}")
    return (device, tier, sizes.pop(), sun), stats


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("before", type=Path)
    cli.add_argument("after", type=Path)
    args = cli.parse_args()
    settings, before = read(args.before / "district", VIEWS, base=True)
    other, after = read(args.after / "district", VIEWS)
    if settings != other:
        raise ValueError(f"Unmatched district settings {settings} and {other}")
    print(settings)
    print("View | Objects | Draw calls | Submitted primitives | JPEG luma")
    print("---|---:|---:|---:|---:")

    def pair(a, b):
        return " | ".join(f"{x:,} → {y:,}" if n < 3 else f"{x:.2f} → {y:.2f}"
                          for n, (x, y) in enumerate(zip(a, b)))

    for key, row in before.items():
        print(key, "|", pair(row, after[key]))
    print("Median |", pair(*(map(median, zip(*run.values())) for run in (before, after))))
    variants = [(f"day-{d}", "vacant", d) for d in DAYS]
    variants.extend((name, "gang", 365) for name in ("rain", "sunset", "blackout"))
    variants.append(("harvest", "tank", 365))
    print()
    for name, pose, day in variants:
        config, sample = read(args.after / name, [pose], day)
        if config[:3] != settings[:3]:
            raise ValueError(f"Inconsistent adapter, tier or dimensions at {name}")
        if name.startswith("day-") and config != settings:
            raise ValueError("Dates must use the same sunlight")
        print(name, config[3], "eye luma", round(sample[pose + "-eye"][3], 2))


if __name__ == "__main__":
    main()
