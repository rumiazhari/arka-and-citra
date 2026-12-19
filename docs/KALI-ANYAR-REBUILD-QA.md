# Kali Anyar | acceptance in the playable world

The 50 photographs guide construction, not texture redistribution or an exact survey.
Use the [original local survey](https://e-journal.trisakti.ac.id/index.php/kearifan/article/view/20981)
and [Kalianyar RW 07 field references](https://e-journal.trisakti.ac.id/index.php/kearifan/article/view/20983)
for the lane, drain, overhang, widening and bench (atlas 01–08). Local interiors 09, 10 and 13
anchor the household reading. Jembatan Besi, Glodok, Kampung Bandan and the other Jakarta
examples are analogues, not proof that an identical building or riverbank occupies this block.

## Evidence that can fail

The character starts at house 915266 **once**, tests a closed front, opens it with the
regular E action, enters/exits, then sweeps the settled 21-segment route to Pasar Sore
604423. It visits the market threshold, retraces all 21 segments, and checks the
original house again. Tests deliberately push against three closed doors (including
the repeat visit), verify the character remains outside, and use the actual character
radius, shell/fixture collision and streaming. No checkpoint teleport, spectator
camera, or asset preview is a substitute. This is a deterministic controller test, not
a human playtest of all homes.

The seven perspective frames are taken on that same continuous route with the avatar's
actual eye position, 68° lens, same humid/wet settings, resolution and fixed timestep.
The candidate is paired to the exact old build bc36f6b, with **only diagnostic code**
added to the temporary baseline. SHA, camera position/forwards/lens, walk totals, RGB
pixel digests, and mean per-channel absolute image difference are saved in
`comparison/kav2-evidence.json`. Differing frames prove a visual change, not a better
game. See full pixels in `comparison/compare-*.jpg` and `before/`, `after/` PNGs.
The old 44 district/interior evidence angles remain validated, with the 13,510-plan audit,
12 destinations, 30 sample interiors and five joined street visits checked separately.

| Player-eye station | Question for human review |
|---|---|
| rumah-dari-ambang | Can a viewer distinguish sitting/sleeping/storage, without a shelf inventory or a label? |
| kelokan-gang | Do the sheltered approach, widening and next bright turn read as one walkable path? |
| lapak-reparasi | Is this a work pocket with objects in reach and a dry path through? |
| fasad-dari-gang | Does the projecting upper floor have believable bearing, shade and street clearances? |
| gang-ke-pasar | Do frontages differ in silhouette as well as paint; is the turn towards the market legible? |
| ambang-pasar | Is there a usable entrance, counter or trade edge, rather than piled props? |
| pasar-dari-ambang | Does the spatial function still read from the threshold looking inside? |

Uncannily repeated objects, hidden doors, floating awnings, or clipped traders are bugs
even if the numerical checks pass. Review both the JPG pairs and raw PNGs. Teleporting to
a scenic alternate location may help diagnosis but is not a replacement route pass.

## Run

GitHub Actions runs `Kali Anyar playable rebuild evidence` for
`environment/kali-anyar-rebuild`. Local headless:
`Godot --headless -- --kelurahan --cek-kav2-route --wet --weather=humid --first-person`
after import/build with the pinned Godot .NET and .NET SDK. For all rendering use
`scripts/kav2_capture.sh <checkout> <output-dir> candidate` with `GODOT_EXE` set,
a working Vulkan software driver, Xvfb and `dotnet` in PATH. Do not confuse CI camera
output with generated concept images. The existence of source code, or a passed C#
build without the engine test, is not evidence that the new world is playable.

### Separate full-district sweep (not seven camera teleports)

`--cek-kav2-district` runs one closed loop from RW 01 through representative
roads in RW 02–09 and back, crossing both river bridges. The first nine anchors
are fixed street junctions closest to each occupied RW's median parcel-centre
coordinates; they are not hand-picked pretty corners. Dijkstra chooses graph edges
by walking length (without using the cut boundary of the playable map). Each edge
must then survive the real swept avatar/streamed fixtures. Geometry that looks like
a road on the graph but blocks the body causes a failure at the edge/coordinate
rather than silently detouring or teleporting. Neither loop implies every one of
the 10,721 junctions or every individual home was walked.

On unmodified world geometry at `bc36f6b`, Godot 4.8 .NET exercised 2,777.32 m,
525 graph edges, 511 unique junctions and 8,192 sweep calls, returning to its
starting position. Re-run on each candidate; baseline evidence alone is not a
claim that a later facade, awning, wash station or fixture is passable.

### Candidate-only checks

A new roof count by itself cannot pass this stage. The positive markers must
coexist in the exact candidate walk log: extended roofs actually inspected at
both LODs, working surfaces and street construction across 106 RTs, mounted
household clusters (including a treadle, a woven mat, a wardrobe divider and a
low stove), social uses and matching resident slots. A separate GPU script
samples six materials. Ten paired views plus the above checks demonstrate
that the right systems changed and can coexist. They are not aesthetic scores
or permission to merge.


### Three additional matched social pockets

These three eye-height views are **not** additional stops on the market walk.
At each documented real yard in the simulation, spawn at its street approach,
walk 28 cm towards the fixture using the playable body, capture the perspective
at the actual standing position, and walk back. Run the same coordinates, aim,
weather, virtual lens and resolution on the old and new build. The separate
`KAV2_POCKETS` log must contain three approaches and three returns.

| Frame | Useful reviewer question |
|---|---|
| halte-warung-rw01 | Does the counter and its sheltered service edge read from the public lane without blocking it? |
| teras-baca-rw07 | Is there somewhere identifiable to read together, rather than the same stool arrangement repeated in another yard? |
| ceruk-cuci | Can a player recognize where one would stand, set a basin down, and drain water? |

The 10 paired frames (7 from the continuous route, 3 independent pocket
approaches) and 44 candidate-only legacy angles total 64 images (48 PNGs and 16 JPEGs) across both
builds. Running `--cek-kav2-pocket` alone tests access, not visuals.

### Street to kitchen across nine RW

`--cek-kav2-homes` takes the median registered parcel key in each RW ×
one/two/three-storey cohort with resident families. All 27 cases are selected
before testing; a blocked door cannot be replaced with a better-looking house.
Each case starts on the nearest actual street centreline, sweeps to the front,
physically bumps the locked door, opens it with E, reaches the kitchen's
standing space and tests that the stove itself blocks the body. It walks the
same route back out, closes the home and regains the original street point.
There is one initial spawn **per test home**, no relocation between entering the
door, reaching the stove and returning. This validates a stratified sample;
it does not claim all 13,510 parcels were visited. A separate audit verifies all
13,510 generated plans, not their complete in-engine routes.

### Diagnostic headless cost (not FPS)

The first integrated build (`51e3674`) and the source-pinned control ran the same
197.63 m route three times, alternating the runs on the same Linux machine. Median
elapsed time was 12.86 s vs 11.87 s, and median peak RSS was 1,052,020 KiB vs
1,029,664 KiB. These small, shared-runner samples include launch and procedural
streaming, not GPU rendering or a Windows frame-rate benchmark. The extra work
appears tolerable for the headless route; live rendering and traversal on Windows
remain separate checks.

### Quick review archive

For quick review, the **kali-anyar-lihat-dulu** Actions artifact is much
smaller than the raw archive. Its individual JPGs are full-size encodings of
the actual Godot PNGs, accompanied by a comparison-free contact sheet and the
SHA-256 of each input. If a capture fails midway, only actually completed
views are included. Use the raw evidence archive for comparisons and tests;
gallery availability is not a successful build report.


### Eight more views inside occupied homes

The eight candidate-only `v2-*-dekat` images show a low kitchen, sewing
workspace, wardrobe divider and wash fixture, each in cutaway and from the
player's eye. For each image, CI matches the actual *parcel key and furniture
type* against an independent test walking from that home's threshold to the
standing pad and back. A nonempty PNG of another home cannot pass. These are
not paired baseline photographs. Including the 64 exterior/legacy images above,
a complete evidence archive contains 72 raw engine frames, plus indexes.
