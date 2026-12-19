#!/usr/bin/env bash
# Must follow initial import/build of the candidate. Optional, not a correctness
# or speed gate for the main game. Official Godot renderer needed; no mock photos.
set -euo pipefail
project="$(realpath "$1")"; out="$(mkdir -p "$2" && realpath "$2")"; export ARKA_REVIEW_DIR="$out"
cd "$project"; git rev-parse HEAD > "$out/commit.txt"
for q in low high; do
  timeout 200s xvfb-run -a -s '-screen 0 960x640x24' "$GODOT_EXE" --path . --rendering-method forward_plus --rendering-driver vulkan --audio-driver Dummy --resolution 704x448 --disable-vsync --fixed-fps 30 -- --kelurahan --still --weather=humid --first-person "--quality=$q" --gambar-relief-kav2 2>&1 | tee "$out/build-$q.log"
  grep -q 'KAV2_RELIEF .* game_cameras=3 material_switches=12 frames=12' "$out/build-$q.log"
done
/usr/bin/python3 scripts/kav2_score_relief.py "$out"
