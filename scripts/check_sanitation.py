"""Check both weather sweeps and summarize the Godot wall-clock observations."""
import argparse
import re
import statistics
from pathlib import Path


def inspect(root):
    path = root / "capture.txt"
    log = (path if path.exists() else root / "log").read_text(encoding="utf-8")
    if "ERROR:" in log or "Using Device" not in log:
        raise ValueError("Failed render or missing device identity")
    views = {}
    for state, eye, ms, draws, rss in re.findall(
            r"SAN (d\d+[-a-z]+) eye=(True|False) ms=([\d.]+) draws=(\d+) rss_mib=([\d.]+)", log):
        key = state + ("-eye" if eye == "True" else "-iso")
        if key in views:
            raise ValueError("Repeated view " + key)
        jpg = (root / ("world-" + key + ".jpg")).read_bytes()
        if not jpg.startswith(b"\xff\xd8") or not jpg.endswith(b"\xff\xd9"):
            raise ValueError("Invalid JPEG " + key)
        views[key] = float(ms), int(draws), float(rss)
        if min(views[key]) <= 0:
            raise ValueError("Invalid measurement " + key)
    states = {f"d{d:03}-{w}" for d in (0, 7, 30, 90, 365) for w in ("dry", "rain")}
    if set(views) != {s + "-" + m for s in states for m in ("eye", "iso")}:
        raise ValueError("Missing or unmatched camera views")
    samples = {}
    for state, kg, block, flood in re.findall(
            r"STATE (\S+) kg=([\d.]+) block=([\d.]+) flood_m=([\d.]+)", log):
        samples[state] = float(kg), float(block), float(flood)
    if samples.keys() != states or samples["d365-rain"][2] <= samples["d000-rain"][2]:
        raise ValueError("Missing samples or no storm progression at Jahit")
    print("| View | kg | Blockage | Flood m | Iso ms | Eye ms | Iso draws | Eye draws | Iso MiB | Eye MiB |")
    print("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |")
    for state in sorted(states):
        iso, eye = views[state + "-iso"], views[state + "-eye"]
        values = [*samples[state], *(x for pair in zip(iso, eye) for x in pair)]
        print("|", state, "|", " | ".join(map(str, values)), "|")
    for metric, group in zip(("ms", "draws", "MiB"), zip(*views.values())):
        print(f"\n{metric} min {min(group)}, median {statistics.median(group):.2f}, max {max(group)}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path, nargs="?",
                        default=Path(__file__).resolve().parents[1] / "docs/qa/sanitation")
    inspect(parser.parse_args().root)
