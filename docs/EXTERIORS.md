# Architectural Refinement B

The exterior pass starts at `world/p06-p10` revision `a89e282`. It keeps the surveyed plot transforms, room layouts, camera modes, rendering settings and story intact. All dimensions are metres in each building's local frame. Positive Z faces the lane. The roof group follows storey cutaways. Jamb, vent, canopy and balcony batches follow their wall group. The static collision boundaries remain present during cutaways.

## Paired field views

These are 640 × 360 captures from Godot 4.8 .NET on Mesa llvmpipe, OpenGL Compatibility, Low, humid daylight and frozen wind. Both sets use the same camera script. The first set applies only the survey viewpoints to the base scene. The second uses exterior code at `658345e`. Each linked folder contains the corresponding isometric frames and an adapter log.

| Location | [Before](qa/exteriors/before/) | [After](qa/exteriors/after/) |
| --- | --- | --- |
| Kulsum entrance and balcony | ![Earlier entrance](qa/exteriors/before/world-jamb-eye.jpg) | ![Recesses and corbels](qa/exteriors/after/world-jamb-eye.jpg) |
| Warung | ![Obscured board](qa/exteriors/before/world-awning-eye.jpg) | ![Board above drip edge](qa/exteriors/after/world-awning-eye.jpg) |
| Wash court | ![Earlier service wall](qa/exteriors/before/world-court-eye.jpg) | ![Hatch, tiled return and upper repair](qa/exteriors/after/world-court-eye.jpg) |
| Dak | ![Low rim](qa/exteriors/before/world-parapet-eye.jpg) | ![Coping and guard rail](qa/exteriors/after/world-parapet-eye.jpg) |
| Rooftop survey | ![Former shelter](qa/exteriors/before/world-eaves-eye.jpg) | ![Stair cover, drainage and utility support](qa/exteriors/after/world-eaves-eye.jpg) |
| Eastern approach | ![Thin facades](qa/exteriors/before/world-strip-eye.jpg) | ![Street gallery and shutters](qa/exteriors/after/world-strip-eye.jpg) |

The first four eye views are pedestrian or terrace viewpoints. The two remaining stops use elevated and beyond-gate survey positions. The diagnostic camera teleports between stops. The physics tests below check traversal independently.

## Defect and verification register

| Observed issue | Change in playable settlement | Regression coverage |
| --- | --- | --- |
| The original path queries could succeed even when an obstacle stood in front of a door. Mangga, Mushola, Apotek and Kios failed the first capsule checks. | Shifted planting pits, motorcycles and parked cars. Moved planters away from the new parking positions. Split the drain lips around removable crossing covers. | Capsule sweeps over 1.38 m at 32 entrances. A shop may use a path 52 cm to either side of centre. Live collision boxes for seven street vehicles. The 711-position compact-car path still checks road width around parked cars. |
| Side trim at Mushola, Teras and Jambu occupied adjoining plots. Kost's drying porch crossed Kebun and its wash-court edge overran Jalan. | Suppressed shared-side trim, reduced facing rear projections, moved the porch along the passage and shortened the return. | 107 recorded plan projections against the other core plots. The separating-axis test permits a 1 cm seam. Nine wash courts also checked against asphalt. |
| Repeated surface vents and unsupported canopies looked flat at eye level. The awning obscured the warung board. | Added through-roster infill with varied webs, deeper reveals, frame stops, separate fabrics and folded sheets, fascia brackets, balcony corbels and rail returns. | Jamb, lintel, aperture and window probes across 55 facades. The vents retain a continuous collision band above head height. |
| Exposed under-roof gaps, low parapets, unsupported sheets and rooftop equipment crowding | Added fascia boards, rafter tails, ridge joints, lined roof transitions, rainwater leaders and gutter hangers. Added coping, rooftop stair shelters, tank plinths and rack feet. Narrowed the rain shelter over Kulsum's array. | Fall and hanger spacing for 42 gutter runs, downpipe storey transforms, stair collision clearance at five terraces and post separation from the solar rack. |
| Wash-court walls and the exposed party-wall extension read as blank planes. | Supported the corrugated lean-tos, added tiled wash returns, a service hatch, repaired render and staggered exposed brickwork. | Matched court views, wall and threshold physics checks. |
| Earlier wire checks used straight endpoints against the main shell. | Adjusted the crossarms by the Jahit frontage and braced offset pole connections. | 615 sagging cable segments checked against balcony envelopes with a 7 cm allowance. Stem clearance from plots and roads checked independently. |
| District hardware floated off the wall and projecting floors had no depth. | Recessed the 35 road-facing properties in their original strips. Framed openings follow splayed lot edges. Added folding shutters, load-bearing returns, awning knees, gallery slabs and closed roof steps. | 41 strip polygons remain separate from the core and road. Paired eastern approach images. |

## Reproduce on Windows

Use the pinned .NET SDK, Godot 4.8 stable .NET and a clean checkout of the exterior branch. The script runs the project verification suite before capturing. Omit the RTX switch to allow a different hardware adapter.

```powershell
git switch arch/exteriors-refinement
git pull --ff-only origin arch/exteriors-refinement
git lfs pull
$g = (Get-Command Godot_v4.8-stable_mono_win64_console.exe).Source
pwsh -File scripts/review-world.ps1 -Godot $g -Exteriors -AllWeather -RequireRTX
& $g -- --kampung --first-person --quality=high --sun=day --weather=humid
```

The script writes a revision file and five sets of twelve JPEGs to the temporary directory it prints. Run the following instead for a single software-compatible comparison on a configured Mesa display.

```powershell
$env:ARKA_REVIEW_DIR = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid()))).FullName
& $g --rendering-method gl_compatibility --audio-driver Dummy --resolution 640x360 --fixed-fps 60 -- --kampung --still --world-review --exteriors --quality=low
```

## Remaining review

- **Pending hardware validation.** Inspect high-quality Forward+ lighting, cutaway shadows, distant grille shimmer, fine wire aliasing, roof seams, performance and the packaged game. Software images show clipped highlights, dark awning undersides and a conspicuous horizon beyond the district. Compatibility lacks the Forward+ normal pass and SSIL.
- Walk both directions through the four corrected frontages. Toggle V inside each one. Check roof reappearance, the stair flight and terrace exits. Walk beside vehicles, through service gaps and around the utility court.
- Drain slopes and supports are geometric approximations. Water flow, structural loads and handrail strength are unsimulated. Fine trim, gutter lips and upper canopies generally use the existing shell collision. The walkable ground plane remains continuous beneath drain covers. The checks do not certify every triangle or every parkable vehicle trajectory.
- Peripheral strips remain exterior shells. Rear service shutters are closed architectural details. The door and window controls for the existing playable rooms remain in place.

## Parallel development

The [standalone regressions](qa/exteriors/regression.txt) use the exterior branch and its original 41 room approaches. The tree near Kebun uses the planting position from the interior branch. The exterior pass also moves planting pits away from threshold crossings on angled lots.

A separate [integration rehearsal](qa/exteriors/combined-dry-run.txt) used the conflict-free tree calculated by `git merge-tree --write-tree 658345e bb8a3e2`. The temporary copy compiled and imported, then ran the settlement test with both sets of changes. It passed 191 fixture approaches, 49 domestic entries, 57 room approaches and 32 live crossings. This applies only to those revisions. No merge commit was created and the interior branch remains independent.
