#!/usr/bin/env bash
# Eight additive images inside two real storefronts, AFTER the ordinary route validation.
set -euo pipefail
project="$(realpath "$1")"; out="$(mkdir -p "$2" && realpath "$2")"; export ARKA_REVIEW_DIR="$out"
cd "$project"; git rev-parse HEAD > "$out/commit.txt"
flags=(--kelurahan --wet --quality=low --first-person)
timeout 5m "$GODOT_EXE" --headless --fixed-fps 30 --path . --quit-after 90 -- "${flags[@]}" --cek-toko-v2 2>&1 | tee "$out/shop-walk.log"
grep -Fq 'KAV2_DAY_STORE_WALK sites=2 stations=8 real_stairs=1 returned=2' "$out/shop-walk.log"
timeout 8m xvfb-run -a -s '-screen 0 1280x720x24' "$GODOT_EXE" --path . --rendering-method forward_plus --rendering-driver vulkan --audio-driver Dummy --resolution 1056x672 --disable-vsync --fixed-fps 30 --quit-after 180 -- "${flags[@]}" --still --gambar-toko-v2 2>&1 | tee "$out/shop-render.log"
/usr/bin/python3 - "$out" <<'PY'
import hashlib,sys
from pathlib import Path
from PIL import Image
folder=Path(sys.argv[1]);images=set()
log=(folder/'shop-render.log').read_text()
assert not any(line.startswith(('SHADER ERROR:', 'SCRIPT ERROR:', 'ERROR:')) for line in log.splitlines()),'runtime render error'
expected={f'v2-toko-{role}-dekat-{v}.png' for role in ('timbang','gudang','mesin','terima') for v in ('fp','iso')}
got={p.name for p in folder.glob('v2-toko-*.png')}
assert got==expected, (got,expected)
for name in sorted(got):
    with Image.open(folder/name) as raw:
        assert raw.format=='PNG' and raw.size==(1056,672), name
        im=raw.convert('RGB');sign=hashlib.sha256(im.tobytes()).hexdigest()
        assert max(hi-lo for lo,hi in im.getextrema())>20 and sign not in images,name
        images.add(sign)
print('KAV2_DAY_STORE_IMAGES',len(images),'real, distinct, two angles per station')
PY
