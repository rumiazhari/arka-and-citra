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
samples six materials. Seven pixel deltas plus the above checks demonstrate
that the right systems changed and can coexist. They are not aesthetic scores
or permission to merge.
