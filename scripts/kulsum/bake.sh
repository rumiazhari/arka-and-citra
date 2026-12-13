#!/bin/bash
# Offline Linux authoring. Run at project root with GODOT set to the pinned editor.
set -eu
dir=$(mktemp -d)
export KULSUM_RAW="$dir/study.raw"
url=https://raw.githubusercontent.com/makehumancommunity/makehuman/master/makehuman/data
curl -fsSL "$url/3dobjs/base.obj" -o "$dir/base"
for age in young old; do
    curl -fsSL "$url/targets/macrodetails/asian-female-$age.target" -o "$dir/$age"
done
(cd "$dir"; sha256sum -c <<'SUMS'
8e761e6624b8f54536409135d1636da63b32486a90d4897f84e121d144f6fb4c  base
095fe79694fa19e1fe98d93009ec116199bd524e081c640351a10eccf2cca1eb  young
1a90cb281df640df55fbce3acd6588f27b28affeb96a7f693f6f038aefc204d8  old
SUMS
)
python3 scripts/kulsum/pattern.py "$dir/base" "$dir/young" "$dir/old"
"${GODOT:?}" --headless -s scripts/kulsum/pack.gd
