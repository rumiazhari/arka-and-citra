# Water, gardens and the eastern field edge

This pass starts from `e9da6ae37a8708c3d20a2d705bbd532c194f38fe`. The village keeps its 32 surveyed plots, playable boundary, architecture, characters and save format. The geography is an invented Java setting informed by household garden research. It does not model a surveyed watershed.

## Walking review

Start with `-- --kampung` and use **V** to change cameras. Follow the lane toward the garden passage, then compare the busier southern bend and the narrow eastern passage. The first pilot showed a fruit tree through the paving. Moving that tree onto the verge opened the sightline and left space for a young banana. Review the paired frames below. The full [base](qa/ecology/before) and [revised](qa/ecology/after) sets also include lane and bank.

| Camera | Base | Revised |
| --- | --- | --- |
| Garden at eye level | ![Original garden](qa/ecology/before/world-garden-eye.jpg) | ![Revised garden](qa/ecology/after/world-garden-eye.jpg) |
| Garden from above | ![Original paving](qa/ecology/before/world-garden-iso.jpg) | ![Revised paving](qa/ecology/after/world-garden-iso.jpg) |
| Jalan at eye level | ![Original bend](qa/ecology/before/world-bend-eye.jpg) | ![Revised bend](qa/ecology/after/world-bend-eye.jpg) |
| Jalan from above | ![Original verge](qa/ecology/before/world-bend-iso.jpg) | ![Revised verge](qa/ecology/after/world-bend-iso.jpg) |

## Landscape construction

The new files are partials of `PainterlyBenchmark`. Keep the calls in their survey order. The lots and carriageway must exist before computing ground heights, and the access bridges and projected service courts must exist before planting.

- **Catchment.cs** uses a half-metre triangulation over 62 × 54 m. The NW to SE grade, eastern rill, spoil bank, western rise and small irregularities fade out around the rotated foundations, approaches, path centrelines, asphalt and perimeter. Collision uses the same diagonal as the height sampler. The rendered earth sits 9 mm below the walking surface to separate it from paving. Surface pigment blends gravel, worn soil, turf and damp earth. The road remains on its established bench, with loose shoulder stone and short sections of masonry at the eastern toe.
- **Lanes.cs** pitches each open frontage channel 2.2 mm per metre toward its lower catchment end. Slotted inlets connect to conceptual buried laterals, then a collector dropping 8 mm per metre eastward under Jalan. **Outfall.cs** joins every tie and road bend to a canal falling 9 mm per metre southward. Only the surface works, mouths and water are rendered. This is a gravity layout. Pipe diameters, hydraulic capacity, infiltration and dynamic flood routing remain unmodelled.
- **Pekarangan.cs** uses seed 1217 for surveyed tree pits, free pockets and groundcover colonies. Shelter is estimated from offsets toward the light. Moisture uses relative elevation, texture variation and proximity to the road shoulders. Maintenance is represented by excluding paths, setbacks and service areas. Seeded size and rotation represent establishment stages. Leaf cuts, palm pinnae, lobed papaya crowns, mango branches and jointed bamboo distinguish the plants. All meshes are original. The existing shader reads flex weights from UV2, leaving roots anchored. The 14 m MultiMesh cells switch tree detail at 42 m and end at 86 m. Small plants end at 42 m. Solid trunks have box colliders. Groundcover has none.
- The resulting survey has 889 placements across 138 cell, species and detail batches. These include 16 bananas, 10 coconuts, 9 mangoes, 8 papayas, 14 bamboo stands, 64 shrubs, 561 grass clumps, 11 vines and 196 moss patches. Rice rows and ditch reeds use separate static geometry.

The planting palette draws on [Java pekarangan research](https://www.canr.msu.edu/csus/uploads/458/49239/PEKARANGAN_JAVA-INDONESIA_PAPER.pdf) for common fruit crops, [UN University on home garden structure](https://archive.unu.edu/unupress/food/8F073e/8F073E08.htm) for site and household influences, and [West Java agroforestry](https://gerrymarten.com/traditional-agriculture-in-southeast-asia/06-traditional-agroforestry-west-java.pdf) for mixed productive and ornamental planting. The counts, clearances and moisture thresholds are game design choices.

## Expansion plan

Positive X is east and positive Z is south. Jalan links the west ridge to the low eastern fields.

| Sector | Later settlement pattern | Limit implemented here |
| --- | --- | --- |
| West ridge | A neighbourhood clustered around the road bend, with fruit yards behind short branching lanes | Existing skyline and higher garden ground |
| North gardens | Smaller household plots along footpaths, shared growing space at the heads of lanes | Existing district edge and planting |
| South | A second residential district along the bus corridor with shops on the high side and gardens draining toward Jalan | Existing road, shoulders and drains |
| East | Preserve the irrigation corridor and foot track. Reserve the bridge approach for access to agricultural plots before any further houses | A 40 m canal reach, culverts, road crossing, windbreaks and four bunded fields |

![Eastern crossing](qa/ecology/edge/world-outfall-iso.jpg)
![Canal from bridge](qa/ecology/edge/world-outfall-eye.jpg)

The eastern study strip is scenery beyond the closed portal. Its track, bridge and fields have no playable navigation or walkable collision. The end of the terrain remains visible from the survey camera. A later expansion needs continuous ground and portals, flood levels, a safe walkway and new navigation tests before opening that route.

## Integration and verification

Use the branch as a unit on the specified architecture base. Retain both existing review modes and the environment calls in `Kampung.cs`, `KampungTests.cs` and `Lanes.cs`. No project settings, shared shader edits, imported plant packs, save migration or new dependencies are required. Recheck the plot masks, road alignment and plant clearance if the survey moves.

Run the pinned Godot 4.8 stable .NET and SDK 10.0.404 from the checkout root. In PowerShell set `$g` to the Godot console executable. Use a fresh output directory per revision.

```powershell
dotnet build
pwsh -File scripts/verify.ps1 -Godot $g
$env:ARKA_REVIEW_DIR = (New-Item -ItemType Directory ("eco-" + [guid]::NewGuid())).FullName
& $g --rendering-method gl_compatibility --audio-driver Dummy --resolution 640x360 --fixed-fps 60 -- --kampung --world-review --ecology --still --quality=low *> "$env:ARKA_REVIEW_DIR/log"
python scripts/check_ecology.py
```

Append `--edge` to the game arguments for the separate crossing study. For a fresh comparison pass the two output folders to the Python script in base, revised order. The base capture used an isolated archive of the starting commit with only the ecology camera harness from WorldReview.cs added before compilation and editor import. Use the same executable and display for both. The check requires all eight JPEGs, positive timing and draw samples, matching renderer identification, at most 270 extra draws per view and at most 25% growth in the median view time. These are regression alerts for matched runs, not hardware targets.

Both base and final verification passed compilation with zero warnings and errors, editor import, P00, P01, P02, P02B, ARTINT, P03 and P03B. The final run covered 60/60 floor and terrace destinations, 57/57 interior approaches, 192/192 fixture approaches, 32/32 frontage capsule sweeps and live crossings, 57/57 door guard, release and reopen checks, stair ascent and descent, first-person envelopes and isometric cutaways. The new tests recorded −0.33 to +0.61 m of elevation, maximum sampled axis slope 0.529, level pads at 121 samples per building, 62 downhill channel and lateral segments, collector and canal continuity, repeatable placement, bounded batches and 57/57 physical trunk hits.

## Frame samples

Godot 4.8 stable .NET, Linux VM with three AMD EPYC 9V74 vCPUs, OpenGL 4.5 Compatibility on Mesa 25.0.7 llvmpipe (LLVM 19.1.7, 256 bits). These are software-rendered 640 × 360 low-quality stills. V-sync control, SSIL, screen-space AA and subsurface scattering were unavailable. Forward+, RTX hardware and Android Mobile remain unverified. Use the target renderer on a device for lighting, wind, battery, LOD and frame pacing sign-off.

Each time is the mean wall-clock interval in milliseconds over four frames following two warm-up ticks. The fixed simulation rate does not measure GPU throughput. Each draw count is one rendering-server sample. The runs were sequential. The short sample, software renderer and VM load limit interpretation.

| Site and camera | Base ms | Revised ms | Base draws | Revised draws |
| --- | ---: | ---: | ---: | ---: |
| garden-iso | 1400.85 | 1468.28 | 6004 | 6085 |
| garden-eye | 1035.86 | 1084.60 | 4841 | 4864 |
| lane-iso | 1089.18 | 1283.09 | 4720 | 4786 |
| lane-eye | 1654.56 | 1964.48 | 6607 | 6636 |
| bend-iso | 483.28 | 490.30 | 2158 | 2163 |
| bend-eye | 2149.13 | 2693.03 | 12137 | 12172 |
| bank-iso | 554.75 | 683.46 | 1947 | 1951 |
| bank-eye | 585.32 | 657.16 | 3439 | 3439 |

The median of the eight view means increased from 1062.52 to 1183.84 ms (+11.4%). All eight views were slower in these samples. The largest increase was 543.90 ms at the first-person bend. The isometric garden added the most draws (+81). These numbers pass the coarse comparison thresholds, but the captures are far below real-time performance. Profile the bend and vegetation shadow cost on target hardware before expanding the planted area. The bank view also shows how little planting fits between the buildings. Wind-blown leaf tips and individual window sightlines still need on-device inspection. The tests establish route and trunk clearance, not exhaustive leaf clearance.
