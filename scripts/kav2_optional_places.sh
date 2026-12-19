#!/usr/bin/env bash
# Original A/B remains finished and its PNGs immutable. These are additional checked camera poses.
set -euo pipefail
before="$(realpath "$1")"; after="$(realpath "$2")"; result="$(mkdir -p "$3" && realpath "$3")"
/usr/bin/python3 "$after/scripts/instrument_kav2_places.py" "$before" "$after"
(cd "$before" && dotnet build --nologo --no-restore)
for rev in before after; do
  if [[ "$rev" == before ]]; then src="$before";else src="$after";fi
  export ARKA_REVIEW_DIR="$result/$rev";mkdir -p "$ARKA_REVIEW_DIR";git -C "$src" rev-parse HEAD > "$ARKA_REVIEW_DIR/commit.txt"
  for mode in rw07 bank; do
    if [[ "$mode" == rw07 ]]; then phase=--gambar-kav2-rw07;else phase=--gambar-tepi-v2;fi
    timeout 5m xvfb-run -a -s '-screen 0 1280x720x24' "$GODOT_EXE" --path "$src" --rendering-method forward_plus --rendering-driver vulkan --audio-driver Dummy --resolution 1056x672 --disable-vsync --fixed-fps 30 --quit-after 130 -- --kelurahan --still --quality=low --wet --weather=humid --first-person "$phase" 2>&1 | tee "$ARKA_REVIEW_DIR/$mode.log"
  done
done
/usr/bin/python3 "$after/scripts/check_kav2_place_pairs.py" "$result/before" "$result/after" "$result/sanding"
