#!/usr/bin/env bash
# Run against a clean checkout; official Godot .NET and dotnet SDK in PATH.
set -euo pipefail
project="$(realpath "$1")"; out="$(mkdir -p "$2" && realpath "$2")"; tier="$3"
export ARKA_REVIEW_DIR="$out"
cd "$project"
case "$tier" in candidate|candidate-quick|candidate-rest|baseline) ;; *) echo "Unknown proof tier: $tier";exit 2;; esac
if [[ "$tier" == candidate-rest ]]; then
    # Reuse on same runner and clone, never an earlier source.
    test "$(cat "$out/commit.txt")" = "$(git rev-parse HEAD)"
    /usr/bin/python3 scripts/check_kav2_quick.py "$out" --verify
else
    git rev-parse HEAD > "$out/commit.txt"
    "$GODOT_EXE" --version > "$out/godot-version.txt"
    "$GODOT_EXE" --headless --path . --editor --import > "$out/import.log" 2>&1
    dotnet build --nologo 2>&1 | tee "$out/build.log"
fi
flags=(--kelurahan --still --wet --weather=humid --quality=low --first-person)
render() {
    timeout 12m xvfb-run -a -s '-screen 0 1280x720x24' "$GODOT_EXE" --path . --rendering-method forward_plus --rendering-driver vulkan --audio-driver Dummy --resolution 1056x672 --disable-vsync --fixed-fps 30 -- "${flags[@]}" "$1" 2>&1 | tee "$2"
}
if [[ "$tier" != candidate-quick ]]; then
    timeout 12m "$GODOT_EXE" --headless --path . --quit-after 5 -- "${flags[@]}" --cek-kav2-route 2>&1 | tee "$out/route.log"
    grep -q '^KAV2_ROUTE ' "$out/route.log"
    render --gambar-kav2-route "$out/render-route.log"
fi
if [[ "$tier" != candidate-rest ]]; then
    timeout 8m "$GODOT_EXE" --headless --path . --quit-after 5 -- "${flags[@]}" --cek-kav2-pocket 2>&1 | tee "$out/pockets.log"
    grep -q '^KAV2_POCKETS ' "$out/pockets.log"
    render --gambar-kav2-pocket "$out/render-pockets.log"
    if [[ "$tier" != baseline ]]; then
        timeout 8m "$GODOT_EXE" --headless --path . --quit-after 5 -- "${flags[@]}" --cek-kav2-aisles 2>&1 | tee "$out/aisles.log"
        grep -Fq 'KAV2_AISLES actual_entrances=2 walked_inside=2 returns=2' "$out/aisles.log"
        render --gambar-kav2-aisles "$out/render-aisles.log"
    fi
fi
if [[ "$tier" == candidate-quick ]]; then
    /usr/bin/python3 scripts/check_kav2_quick.py "$out"
    exit 0
fi
if [[ "$tier" == candidate || "$tier" == candidate-rest ]]; then
    /usr/bin/python3 scripts/check_ka_streetworks.py 2>&1 | tee "$out/street-survey.log"
    timeout 60s xvfb-run -a -s '-screen 0 1280x720x24' "$GODOT_EXE" --path . --rendering-method gl_compatibility --audio-driver Dummy --script res://scripts/check_kav2_material.gd 2>&1 | tee "$out/material-pixels.log"
    grep -Fq 'KAV2_MATERIAL independent GPU pixels: 6 finish checks passed' "$out/material-pixels.log"
    timeout 15m "$GODOT_EXE" --headless --fixed-fps 60 --quit-after 1500 --path . -- "${flags[@]}" --cek-kav2-district 2>&1 | tee "$out/district.log"
    grep -q '^KAV2_DISTRICT ' "$out/district.log"
    timeout 12m "$GODOT_EXE" --headless --fixed-fps 60 --quit-after 100 --path . -- "${flags[@]}" --cek-kav2-homes 2>&1 | tee "$out/homes.log"
    grep -q '^KAV2_HOMES ' "$out/homes.log"
    timeout 16m "$GODOT_EXE" --headless --path . --quit-after 2 -- --kelurahan --audit-interiors 2>&1 | tee "$out/audit.log"
    grep -Fq 'PLANS parcels=13510 errors=0' "$out/audit.log"
    timeout 12m "$GODOT_EXE" --headless --path . --quit-after 3 -- "${flags[@]}" --cek-kelurahan --cek-finish-kav2 2>&1 | tee "$out/walk.log"
    grep -q '^KAV2_MATERIAL live_geometry ' "$out/walk.log"
    grep -Fq 'STREET_ROOM sampel=5 kembali=ok' "$out/walk.log"
    grep -Fq 'KALINKS rute_rumah_pasar=terbuka pintu=2' "$out/walk.log"
    grep -Fq 'KELURAHAN lokasi=12 gang_pasar=terbuka' "$out/walk.log"
    grep -Eq '^INTERIOR sampel=30 tangga=26 pintu=[1-9][0-9]* kembali=ok' "$out/walk.log"
    timeout 12m "$GODOT_EXE" --headless --path . --quit-after 5 -- "${flags[@]}" --cek-interior-v2 2>&1 | tee "$out/furnished-visits.log"
    grep -Fq 'KAV2_ROOM_VISITS samples=4 returned=4 wash=ok' "$out/furnished-visits.log"
    render --gambar-interior-v2 "$out/render-furnished.log"
    render --gambar-kelurahan "$out/render-kelurahan.log"
    render --gambar-interior "$out/render-interior.log"
    grep -q '^KA_DETAIL ' "$out/render-interior.log"
fi
if grep -nE 'SHADER ERROR:|SCRIPT ERROR:|^ERROR:|Unhandled exception' "$out"/*.log; then exit 1; fi
