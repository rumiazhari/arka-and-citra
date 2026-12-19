#!/usr/bin/env bash
# Supplementary, separately dated observation of normal play. Never edits/bakes NPC transforms.
set -euo pipefail
project="$(realpath "$1")"; out="$(mkdir -p "$2" && realpath "$2")"; export ARKA_REVIEW_DIR="$out"
cd "$project"
git rev-parse HEAD > "$out/commit.txt"
"$GODOT_EXE" --version > "$out/godot-version.txt"
flags=(--kelurahan --wet --weather=humid --quality=low --first-person)
timeout 5m "$GODOT_EXE" --headless --fixed-fps 30 --path . --quit-after 15 -- "${flags[@]}" --cek-kav2-bridge-work 2>&1 | tee "$out/bridge.log"
grep -q '^KAV2BRIDGES sambung=2 toko=2 sungai=lintas_hidup' "$out/bridge.log"
timeout 8m xvfb-run -a -s '-screen 0 1280x720x24' "$GODOT_EXE" --path . --rendering-method forward_plus --rendering-driver vulkan --audio-driver Dummy --resolution 1056x672 --disable-vsync --fixed-fps 30 --quit-after 210 -- "${flags[@]}" --gambar-kav2-warga 2>&1 | tee "$out/warga.log"
/usr/bin/python3 scripts/check_kav2_warga_review.py "$out/warga.log" --images "$out" | tee "$out/bukti.json"
