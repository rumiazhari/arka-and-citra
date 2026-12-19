#!/usr/bin/env bash
# Off the fast CI lane. One Godot process at a time; do not change code/build during a census.
set -euo pipefail
if [[ $# -lt 2 ]]; then echo "usage: $0 <directory> <RW> [RW ...]"; exit 2; fi
out="$(mkdir -p "$1" && realpath "$1")"; shift
: "${GODOT_EXE:?set GODOT_EXE to the project-matched Godot .NET executable}"
git rev-parse HEAD > "$out/source-sha.txt"
sha256sum geography/kelurahan.json src/PainterlyBenchmark.KAV2HomeWalk.cs > "$out/inputs.sha256"
"$GODOT_EXE" --version > "$out/godot-version.txt"
status=0
for rw in "$@"; do
  [[ "$rw" =~ ^[1-9]$ ]] || { echo "Expected a single RW number 1–9"; exit 2; }
  log="$out/rw-$rw.log"
  if [[ -e "$log" ]]; then echo "Existing file would overwrite evidence: $log"; exit 2; fi
  if ! timeout 90m "$GODOT_EXE" --headless --path . --fixed-fps 60 --quit-after 1700 -- \
     --kelurahan --cek-kav2-sensus "--kav2-rw=$rw" --wet --weather=humid --quality=low --first-person > "$log" 2>&1; then
    if ! grep -q '^KAV2_CENSUS ' "$log"; then echo "No completed census RW $rw, stopping"; exit 1; fi
    status=1
  fi
  if ! python3 scripts/check_kav2_census.py "$log" --rw "$rw" > "$out/rw-$rw.json"; then status=1; fi
  grep '^KAV2_CENSUS ' "$log" || { echo "No complete census in RW $rw"; exit 1; }
done
exit "$status"
