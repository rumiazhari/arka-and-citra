# Jakarta courtyard and lane study

The branch `environment/jakarta-urban-decay` starts at `70fa7cd85220acfc5b8f2d223d7fcc8e03a3f11a`. Run the settlement with `-- --kampung`. Press V for the eye-level camera. The new work is a visual scenario layered onto the existing fictional district. Names, dates, care categories and water marks are art direction for review. They make no statement about the story, occupants' fate, game clock or saved inventory.

## Design and sources

The settlement grows at its edges. On the way to the water court a seller has opened a second counter under the side eave. Across the main gang the Teras household brings deliveries up three shallow steps. The narrow Kost lane ends beside the laundry court. The workshop has set aside one end of its material bench for a generator. The occupied homes retain color, tended pots and serviceable shutters. Only particular neglected fabrics and surfaces deteriorate quickly. A missing roof tile exposes the backing plane, without creating a walkable hole.

Research leads consulted through indexed articles, abstracts and descriptions include the following. Measurements in this implementation are original choices for the game.

- [Budiarto on space use in Jakarta kampung](https://spacesyntax.net/symposia-archive/SSS4/fullpapers/79Budiartopaper.pdf) and [Kampong Cikini home-based enterprise research](https://az.itu.edu.tr/jfa/article/download/171/165/239) inform the side counter and shared circulation.
- [Universitas Indonesia urban research](https://frontiers.ui.ac.id/uarc/resources/) and [the story of Kampung Akuarium](https://rmitjournalism.shorthandstories.com/the-story-of-kampung-akuarium/index.html) informed the distinction between shared spaces, cooperative maintenance and private repairs.
- [Lines of Resilience and Interdependence](https://www.acsa-arch.org/proceedings/Annual%20Meeting%20Proceedings/ACSA.AM.104/ACSA.AM.104.87.pdf) and [Kampung Melayu flood resilience](https://knowledge.aidr.org.au/resources/ajem-oct-2017-understanding-community-led-resilience-the-jakarta-floods-experience/) informed the relationship between property lines, flood residues, raised storage and community resources.

All added mesh profiles, vertex colors, lettering layout and shader changes are original source in this repository. No external models, photos, decals, textures, fonts or licensed packs were imported. Existing project assets and Godot notices retain their existing terms.

## Integration map

All 32 original survey transforms, footprints, front doors, internal bays, roof access points, road polygons, channel endpoints and tree positions retain identity mapping. Added **occupied strips** are real colliders. For each row, add the rectangle below to the old shell when placing future plants, bins or branch pipes. Coordinates are metres in the original lot frame. X is measured from the left edge as viewed from the street. Depth is minus local Z. W is the current surveyed width. Transform with `lot.Point(x,0,-depth)`. The authoritative list is `infill` in PainterlyBenchmark.Gang.cs.

| Plot | Previous boundary | Added X | Depth interval | Top of outer framing |
|---|---|---|---|---|
| Warung | W | W to W + 0.57 | 0.69–5.86 | 2.32 |
| Teras | 0 | −0.83 to 0 | 2.67–4.77 | 2.53 |
| Teras stair and landing | 0 | −0.84 to 0 | 0.98–2.66 | 0.48 |
| Anggrek | W | W to W + 0.46 | 1.28–5.56 | 2.24 |
| Kost | W | W to W + 0.31 | 0.64–2.39 | 2.29 |
| Kebun | 0 | −0.28 to 0 | 1.24–2.86 | 2.46 |

Allow a further 0.31 m outboard and 0.08 m at each end for the overhead return and collector. Side utility galleries at Anggrek and Kebun extend 0.59 m from the original gable at depths 0.44–2.28. These are maintenance screens, without added playable rooms. Warung and Anggrek replace the former applied side shutters on those elevations. Keep the full frontage drain and removable bridge seats free. Reserve the last 0.45 m of depth toward the rear of each shell for coordination of future service connections. Keep refuse out of the three sampled walking routes. No new waste or drain node is registered by this layer.

Test routes run at world X near 5.71 between Z −1.5 and −8, near 5.63 between Z 2.35 and 8.95, and curve from X −12.58 toward −12.1 between Z 2.2 and 6.8. The old acute corner behind Kebun is too narrow for a guaranteed 0.8 m passage. The western spur ends before that pinch. Do not route through the taper. These checks protect a 0.8 m envelope at 65 stations per route and independently verify local navigation paths.

## Assets and progression

| Module | In-world assets and behavior |
|---|---|
| Gang | Raised lockups, timber joists, side hatch, jar profiles, iron grilles, external stair, zinc returns, storm leaders, screened upper platforms, metering, bundled cable loops and AC brackets |
| Fractures, Houses, Courts | Ragged cement losses, exposed reinforcement, split glazing behind retained bars, salvaged window slats, fasteners, reinforced jambs, curling boarding-house notice and a dropped edge on the old Kost porch |
| Patchwork, Roofscape | Lot-specific tile replacement batches, missing pans, different paving repairs and corrected path normals |
| Transport, Domestic | Exposed rear rim, split saddle, boarded hatchback, worn cushion binding and dust on upward surfaces |
| Cooperative | Parapet dish and receiver, street fixtures, failed lamp, isolated fuse housing, framed generator on a workbench, three low-side roof collectors and elevated seed trays connected visually to existing household infrastructure |
| Patina and settlement shader | Independent plot weathering on shared materials, sheltered wear, wet edges, salt residue, contamination tint, oxidized metal, interior dust and moisture-dependent roughness |

`--decay-day=0` retains pre-existing wear, repairs, vehicle placement and earlier settlement assets. Day 7 adds secured windows, collectors and electrical repairs. Day 30 adds growing trays, flood residue in the art fallback, a failed street fixture and interrupted repair work. Day 90 introduces broken glazing, local render loss and missing tiles on selected vacant homes. Day 365 exposes reinforcement and one loose board, drops the porch edge and matures the trays. Intermediate days use continuous logarithmic aging plus the discrete milestones. Default review age is 365, clamped to 0–365. The scene is rebuilt on launch. No simulation advances during the review.

`--wet --weather=overcast` changes sky and surface film. `--sun=sunset` uses the existing solar model. `--blackout` sets night and extinguishes mains pendants and bulb emission. Small independent task and battery lights remain. The night fill is an artistic approximation. Sun direction, exposure controller, PCSS and disabled bloom remain under the existing rendering pipeline.

### Adapter contract

Supply an implementation of `IExteriorReadings` via `PainterlyBenchmark.ExteriorReadings` before the scene enters the tree. The scene samples once per plot at the original door centre, local Z +0.35 m. Return false when the source is unavailable. A reading containing a non-finite value is rejected. Wetness and contamination are unitless 0–1. Depth is in metres above the threshold, bounded to 0–3 for shading. A zero depth suppresses the high-water band. For residual water lines the provider may supply the last high mark. Age zero suppresses additional apocalypse damage.

Without a provider, wetness uses the existing static Moisture field. After day 30 the art fixture supplies 0.58 m at Kost, 0.32 m at Melati, 0.49 m at Ujung and 0.24 m at Anggrek. These values are deliberately deterministic and do not represent a flood forecast. No new hydraulic calculation, runoff routing, water quality simulation or vegetation scattering runs. The adapter has no writeback. Only one sample is used across each lot. Future integration should resample after scenario changes if live updates are required.

## Review

Run the following in independent checkouts with Godot 4.8 stable .NET and the pinned SDK. Keep the output folders printed by each command. The comparison baseline is `e072cb4`, the requested base plus camera instrumentation only. To capture the baseline with the same procedure, copy just the review script into that checkout and pass `-BaseSweep`. No branch merge is required.

```powershell
pwsh -File scripts/verify-jakarta.ps1 -Godot $Godot
pwsh -File scripts/review-jakarta.ps1 -Godot $Godot -RequireRTX
pwsh -File scripts/review-jakarta.ps1 -Godot $Godot -Profile Mobile
pwsh -File scripts/review-jakarta.ps1 -Godot $Godot -Profile Software
```

For a single pose use `-- --kampung --world-review --jakarta-review --still --view=vacant --decay-day=90` and set ARKA_REVIEW_DIR to an existing writable directory. The script checks the rendered frames and adapter. Software profile selects Compatibility at low quality. Confirm llvmpipe in the log before identifying a run as software. Mobile profile selects desktop Mobile Vulkan for diagnostics. Android acceptance requires a real device. Verify silhouettes from the wider isometric view, watch the near cutaway at the service screens, walk through both eastern alleys, climb the Teras stair, and check for temporal shimmer on roof ribs, contacts and narrow bars.

For integration, review the diff against the pinned base in a separate worktree. Reconcile the survey above with later drainage and planting changes before accepting. Re-run both architecture review modes and the original ecology review. The interactive controls remain unchanged.

[Paired screenshots, validation results and limitations](qa/jakarta/README.md)
