#!/usr/bin/env python3
"""Which surveyed *walls* sit in the middle of a Godot player-eye view?

This is a 2-D plan diagnostic, not a renderer. It ignores terrain, rooflines,
thickness, furniture, people, ray height and pitched camera projection. Widths
are fractions of horizontally sampled rays at nominal eye height, never a
recognition score or image-space segmentation. Inspect the actual PNG as well.
"""
import argparse
import json
import math
from collections import defaultdict
from dataclasses import dataclass
from pathlib import Path

@dataclass(frozen=True)
class Lot:
    key: int
    floors: int
    use: int
    points: tuple
    bounds: tuple

def lot(key, floors, use, points):
    xy = tuple(points)
    xs, zs = zip(*xy)
    return Lot(key, floors, use, xy, (min(xs), min(zs), max(xs), max(zs)))

def read_lots(path):
    homes = json.loads(Path(path).read_text(encoding="utf8"))["homes"]
    return [lot(key, floors, use, zip(vals[::2], vals[1::2]))
            for key, floors, use, vals in homes]

def cross(x, y, u, v):
    return x * v - y * u

def in_range(h, x, z, distance):
    a, b, c, d = h.bounds
    return max(0, a-x, x-c)**2 + max(0, b-z, z-d)**2 < distance**2

def nearest(x, z, dx, dz, homes, limit):
    # key/edge break ties at coincident party boundaries, independent of
    # input iteration order. Interior/behind-camera intersections are rejected.
    best = (limit, math.inf, math.inf)
    for home in homes:
        v = home.points
        for edge, (a, b) in enumerate(v):
            c, d = v[(edge+1) % len(v)]
            ex, ez = c-a, d-b
            det = cross(dx, dz, ex, ez)
            if abs(det) < 1.e-10:
                continue
            offx, offz = a-x, b-z
            t = cross(offx, offz, ex, ez) / det
            k = cross(offx, offz, dx, dz) / det
            if .10 < t < limit and 0 <= k <= 1:
                best = min(best, (t, home.key, edge))
    return None if best[1] == math.inf else best

def identify(lots, pose, samples=161, aspect=16/9, distance=65):
    if samples < 3 or samples % 2 != 1 or not (0 < aspect < 10 and distance > .1):
        raise ValueError("use an odd number of rays (at least 3), valid aspect and range")
    x,z,fx,fz,fov = (float(pose[k]) for k in ("x", "z", "fx", "fz", "fov"))
    if not all(map(math.isfinite, (x,z,fx,fz,fov,aspect,distance))) or not (
            0 < fov < 179 and math.hypot(fx,fz) > .0001):
        raise ValueError("finite camera pose, horizontal direction and vertical FOV required")
    near = [h for h in lots if in_range(h,x,z,distance)]
    alpha = math.atan2(fz,fx)
    ht = aspect * math.tan(math.radians(fov)/2)
    rays = defaultdict(list)
    for idx in range(samples):
        screen = 2*(idx+.5)/samples - 1
        angle = alpha + math.atan(screen*ht)
        hit = nearest(x,z,math.cos(angle),math.sin(angle),near,distance)
        if hit is not None:
            t,k,e = hit
            rays[(k,e)].append((screen, t))
    ordered = sorted(rays.items(), key=lambda kv:(-len(kv[1]),kv[0]))
    return [dict(parcel=k, edge=e, rays=len(hits), fraction=round(len(hits)/samples,4),
                 screen_min=round(min(v[0] for v in hits),3),
                 screen_max=round(max(v[0] for v in hits),3),
                 nearest_m=round(min(v[1] for v in hits),2))
            for (k,e),hits in ordered]

def read_poses(path):
    with Path(path).open(encoding="utf8") as fh:
        for line in fh:
            if line.startswith("KAV2_POSE "):
                yield json.loads(line.partition(" ")[2])

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument("log",help="original same-build route/render log containing KAV2_POSE lines")
    ap.add_argument("--map",default=Path(__file__).resolve().parents[1]/"geography"/"kelurahan.json",type=Path)
    ap.add_argument("--view",action="append",default=[],help="repeat to restrict to specific captured views")
    ap.add_argument("--rays",type=int,default=161)
    ap.add_argument("--aspect",type=float,default=16/9)
    ap.add_argument("--range",dest="distance",type=float,default=65)
    args=ap.parse_args()
    poses=[p for p in read_poses(args.log) if not args.view or p["view"] in args.view]
    missing=set(args.view)-{p["view"] for p in poses}
    if not poses or missing:ap.error("no pose for: "+(", ".join(sorted(missing)) or "this log"))
    lots=read_lots(args.map)
    print(json.dumps([{"view":p["view"],"method":"2d-survey-rays-not-pixels",
                       "walls":identify(lots,p,args.rays,args.aspect,args.distance)}
                      for p in poses],ensure_ascii=False,indent=2))

if __name__=="__main__": main()
