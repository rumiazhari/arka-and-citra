# Jakarta kampung water and refuse

Built from `70fa7cd85220acfc5b8f2d223d7fcc8e03a3f11a` on `environment/jakarta-sanitation-physics`. This is a fictional failure scenario for the existing game world. No address, character, illness, social status or story outcome is inferred from the environmental zones.

## Scene review

All pairs look at the same drain beside Jahit. The bridge serves the doorway on the left. A greywater elbow, inlet bars, a damaged bin and a post constrain the accumulating pile. Compare the open channel, the trapped packaging and the storm footprint. Some standing water can persist between storms. Click a frame for the full JPEG.

| Day | Dry, overhead | Rain, overhead | Dry, first person | Rain, first person |
| --- | --- | --- | --- | --- |
| 0 | ![Day 0 dry iso](qa/sanitation/world-d000-dry-iso.jpg) | ![Day 0 rain iso](qa/sanitation/world-d000-rain-iso.jpg) | ![Day 0 dry eye](qa/sanitation/world-d000-dry-eye.jpg) | ![Day 0 rain eye](qa/sanitation/world-d000-rain-eye.jpg) |
| 7 | ![Day 7 dry iso](qa/sanitation/world-d007-dry-iso.jpg) | ![Day 7 rain iso](qa/sanitation/world-d007-rain-iso.jpg) | ![Day 7 dry eye](qa/sanitation/world-d007-dry-eye.jpg) | ![Day 7 rain eye](qa/sanitation/world-d007-rain-eye.jpg) |
| 30 | ![Day 30 dry iso](qa/sanitation/world-d030-dry-iso.jpg) | ![Day 30 rain iso](qa/sanitation/world-d030-rain-iso.jpg) | ![Day 30 dry eye](qa/sanitation/world-d030-dry-eye.jpg) | ![Day 30 rain eye](qa/sanitation/world-d030-rain-eye.jpg) |
| 90 | ![Day 90 dry iso](qa/sanitation/world-d090-dry-iso.jpg) | ![Day 90 rain iso](qa/sanitation/world-d090-rain-iso.jpg) | ![Day 90 dry eye](qa/sanitation/world-d090-dry-eye.jpg) | ![Day 90 rain eye](qa/sanitation/world-d090-rain-eye.jpg) |
| 365 | ![Day 365 dry iso](qa/sanitation/world-d365-dry-iso.jpg) | ![Day 365 rain iso](qa/sanitation/world-d365-rain-iso.jpg) | ![Day 365 dry eye](qa/sanitation/world-d365-dry-eye.jpg) | ![Day 365 rain eye](qa/sanitation/world-d365-rain-eye.jpg) |

## Field references and interpretation

- [DKI Jakarta environmental agency, 2025 groundwater monitoring, figure 6.4 and chapter 8](https://lingkunganhidup.jakarta.go.id/uploads/images/galery/publikasi_data_20260224021514.pdf) describes limited greywater treatment among respondents near monitoring sites and discusses communal septic facilities. Household washing and food preparation therefore feed the open drains here. WC drainage stays separate.
- [Paramita and Ningrum (2020), Cililitan household survey, Jurnal Presipitasi 17(3), 307–315](https://ejournal.undip.ac.id/index.php/presipitasi/article/download/33840/pdf) reports direct discharge of cooking and washing water into drains and septic maintenance gaps. Its survey proportions are local evidence and were not used as citywide inputs.
- [Kedoya Selatan communal tank design, West Jakarta](https://ejournal.uika-bogor.ac.id/index.php/komposit/article/download/7203/3795/20678) and [Cilincing sanitation design study](https://eudl.eu/pdf/10.4108/eai.23-11-2022.2341575) inform the screened shared facility and accessible tank covers. The geometry is illustrative and does not specify a real treatment installation.
- [World Bank, Indonesia Marine Debris Hotspot Rapid Assessment](https://documents1.worldbank.org/curated/en/983771527663689822/pdf/Indonesia-Marine-Debris-Hotspot-Rapid-Assessment-Synthesis-Report.pdf) links sediment and solid waste with blocked waterways and flooding. [Jakarta Urgent Flood Mitigation Project](https://documents1.worldbank.org/curated/en/153081567169469254/pdf/Indonesia-Jakarta-Urgent-Flood-Mitigation-Project.pdf) describes reduced capacity after long gaps in maintenance. Here a single blocked screen can cause local ponding before the district outlet fills.

## Model and assumptions

`src/Sanitation.cs` is engine-independent C#. Each call to `Step` integrates one hour. Defaults are design assumptions for comparing states, with no calibration, CFD, sewer design or public health predictions.

1. Thirty-one plot channels still feed the 31 laterals from the existing survey. Each frontage has a 0.26 m effective hydraulic width, a 68 mm storage depth and a 0.0022 bed slope. A vertical drop connects the low end to a lateral. Both sides of Jalan add five grated runs per side, each falling 0.0018 to the next junction. The shared collector follows Jalan east at 0.008 and terminates at the canal. The canal is an open boundary.
2. Catchment area is plot width × (depth + 1 m), or road length × 2.12 m per side. Rainfall in mm × area / 1000 gives m³. The surface retains up to 1 mm from an 18% share. In a dry hour film loses up to 0.002 m³ and each metre of channel loses up to 0.00025 m³. Household greywater is 0.31 m³ per day times activity. Shops use a 1.45 multiplier. The street has no domestic input.
3. Channel capacity is 4 m³/h × √(slope / 0.0022) × (1 − blockage)². Blockage combines trapped solids, 22% of remaining organic mass and fines relative to 9 kg, capped at 0.93 to leave a bypass. Outflow cannot exceed available storage above the sill or free pipe volume. Laterals hold 4 m³ and transfer up to 3.9 m³/h. Each collector node holds 16 m³ and passes up to 14 m³/h reduced by suspended mass. Nodes route west to east in the same step. Excess over the 1.48 m wide equivalent pond at 0.14 m depth exits to an off-map overflow ledger.
4. Active sites consume up to 0.23 kg/day times activity from 46 kg household or 72 kg commercial stock. The split is 42% biodegradable, 53% persistent and 5% fine sediment. Organic matter decays exponentially at 0.022/day. Wind and runoff move light material to local and downstream roadside screens. The hourly mobilized fraction is min(0.8, 0.012 + 0.004 × absolute normalized wind + 0.013 × rainfall in mm). A share of that fraction, up to 21%, moves to the roadside inlet. Flow during rain remobilizes a fraction into the collector. Persistent waste leaves through cleaning or the outlet. Four sites receive daily 88% removal. Pipa, Ujung and Biru start with 7 kg charged to stock once and generate no new waste or greywater. All other occupied sites are neglected. These choices are editable in `DistrictWater`.
5. Every preset replays from the same initial state, with a 12 mm hour every 120 hours starting at hour 72, then a matched final hour of 0 or 55 mm. Day 0 includes this first observation hour. Dry means no current rainfall. Stagnation requires six hours with more than 2 litres stored and less than 1 litre/hour passing. Contamination scales with organic and fine solids, still time and depth. Deterioration integrates blockage, ponding and damp exposure. Both are unitless visual inputs.
6. Water balance subtracts film, channel, lateral and main storage plus evaporation, export and overflow from inputs. Waste balance subtracts standing and suspended mass, removal, decay and export from material issued. Objects visualize aggregate mass. A mesh never contributes new mass to an inventory.

## Geometry and runtime budget

- `Selokan.cs` and `RoadWater.cs` under the PainterlyBenchmark prefix build segmented masonry, exposed breaks, partial covers, plank crossings, bars, drop pits, covered laterals and inspection risers. Low outlets represent kitchen or laundry flow, with a second leak as deterioration rises. A small screened MCK beside the existing water point has a wash tank, squat pan, separate below-grade tank, vent and twin access lids.
- `Refuse.cs` authors 20 original forms. They are tied sacks, bags, sachets, noodle packets, bottles, cups, takeaway boxes, cartons, rags, diapers, sandals, fruit peel, leaves, decomposed organic matter, broken brick, tile, tires, stool remains, damaged electric fans and pails. Broken bins at Jahit and Ujung and a two-wheel collection cart at Bengkel use separate static colliders. Ujung retains bulky discarded items beside its collection point.
- Placement uses a repeatable five-column pile at the low end, shorter rows in restricted space, per-slot stacking, partial burial and compression under increased blockage. Selected fragments raft in ponded water. Large collection infrastructure stays solid. Small objects, thin grates and water do not modify the navigation mesh. Refuse shares cached geometry by type in 22 m MultiMesh cells. Batch buffers grow by powers of two and reuse their allocated capacity. Empty batches hide until needed. A single rain node toggles with the weather. Water sheet nodes retain their identities and replace only their private triangulations. The per-plot limit falls from 72 to 39 on Mobile, with draw range reduced from 52 to 39 m and one rain batch reduced from 7,200 to 1,200 streaks.
- `assets/selokan.gdshader` handles only the water layer. The existing settlement material receives the same rainfall and wind signals as before. Flexible wrappers use UV2 and the existing breeze path. Cloth and foliage keep their original response. Only existing loose items within 12 m receive approximate lift and drag, retaining sleep and nudge support. No new rigid body per fragment.

## Integration for the architecture and time owners

The [base integration notes](ENVIRONMENT-INTEGRATED.md) explicitly exclude P15. No standalone P15 branch was present in the remote branch list during this pass. The available Breeze, Rain, navigation and rigid-body systems are the integration points. Keep the new partials and UIDs together. Initialize after the lot survey, frontage drains, road and collector, before navigation baking. The only new shader file is local to this feature.

Use these methods on the active kampung `PainterlyBenchmark` on the scene thread.

| Call | Contract |
| --- | --- |
| `SurfaceAt(Vector3 worldPoint)` | Returns an `Exposure` for the closest frontage or street segment. Sample at the wall foot. Wetness, Contamination and Deterioration are 0–1. FloodMetres is in metres. Stagnant is boolean. Influence fades between 0.62 and 2.2 m in 3D. |
| `AdvanceEnvironment(int hours, double rainMmPerHour)` | Advance 1–8760 whole hours under constant nonnegative rain. Refresh state visuals once per call. |
| `ServiceDrain(string lotId, double fraction = 1)` | Remove a fraction from 0 to 1 of stored local solids and credit collection. Water drains on the next step. IDs are survey IDs or Jalan segment IDs such as `Jalan-3-1`. |

Use one clock owner. Automatic advancement is off by default. `--hours-per-minute=N` accepts 0–60 and advances in physics time with the current rainfall held constant. `--day=N` accepts 0–365. Returning to the scene reconstructs the requested preset. No save fields, character, narrative, building footprints or interior IDs changed.

### Integration order

Keep the drainage and site setup together when adapting the survey. `FrontDrain` appends two ordered edges per bridge. `Outfall` creates the ordered collector. `UtilitiesBelow` uses those ties to construct drop connections and the road slots, then `DistrictWater` maps cells to collector indices. Do not reorder the bridge array independently of its edges. Preserve the centres of the Jalan bends or re-evaluate the road junction lookups. Run both traversal configurations after any lot or door change. Use the public interface to drive material changes in the architecture branch without writing into the simulation arrays.

## Reproduction

Use Godot 4.8 stable .NET and .NET SDK 10.0.404. With the console executable assigned to `$g`, run from the checkout root in PowerShell.

```powershell
dotnet build
pwsh -File scripts/verify.ps1 -Godot $g
& $g --headless --fixed-fps 60 --quit-after 2400 -- --p03-test --mobile-budget --day=365 --wet
$env:ARKA_REVIEW_DIR = (New-Item -ItemType Directory ("sanitation-" + [guid]::NewGuid())).FullName
& $g --rendering-method gl_compatibility --audio-driver Dummy --resolution 640x360 --fixed-fps 60 -- --kampung --world-review --sanitation-review --weather=overcast --still --quality=low *> "$env:ARKA_REVIEW_DIR/log"
python scripts/check_sanitation.py $env:ARKA_REVIEW_DIR
```

The checker without arguments verifies the committed captures. Omit the renderer override for project-default Forward+. Use `--pilot` with the sanitation review for only day 90. The complete sweep uses one fixed location to make debris and ponding comparable.

## Results

[Baseline](qa/sanitation/baseline.txt), [final verification](qa/sanitation/regression.txt) and [mobile budget](qa/sanitation/mobile-budget.txt) all passed their respective checks. Full verification includes build, editor import, P00, P01, P02, P02B, ARTINT, P03 and P03B. Day-365 storm residuals were −1.28 × 10⁻⁸ m³ and −8.97 × 10⁻¹⁰ kg. Replay, bounded storage, connectivity, reduced conveyance, monotonic obstruction under continuous neglect, recovery, finite waste, runoff, drying and collection-point collision passed. Navigation retained 60/60 destinations, 57/57 room approaches, 192/192 fixture approaches and 32/32 frontage sweeps and live crossings. The storm stress test produced 1,828 refuse instances in 93 batches, or 1,040 in 93 batches with the Mobile budget.

[Renderer observations](qa/sanitation/capture.txt) were collected in Linux on three AMD EPYC 9V74 virtual CPUs using Mesa 25.0.7 llvmpipe, LLVM 19.1.7 256-bit, OpenGL 4.5 Compatibility, 640 × 360 low quality. Each time averages four wall-clock intervals after three warm-up ticks before JPEG readback. Draws are whole-frame renderer counts. MiB are process working set, not VRAM. The kg, blockage fraction and flood columns measure Jahit alone.

| View | kg | Blockage | Flood m | Iso ms | Eye ms | Iso draws | Eye draws | Iso MiB | Eye MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| d000-dry | 0.01 | 0.0 | 0.0 | 548.38 | 1396.26 | 1563 | 13692 | 940.0 | 963.3 |
| d000-rain | 0.008 | 0.0 | 0.0 | 413.65 | 1138.07 | 1206 | 12923 | 965.9 | 973.6 |
| d007-dry | 1.53 | 0.081 | 0.0 | 463.24 | 1027.73 | 1262 | 12797 | 974.4 | 974.5 |
| d007-rain | 1.33 | 0.084 | 0.0 | 457.54 | 1018.51 | 1265 | 12797 | 974.6 | 974.5 |
| d030-dry | 5.783 | 0.423 | 0.0 | 476.33 | 1047.73 | 1311 | 12917 | 977.5 | 978.0 |
| d030-rain | 5.374 | 0.403 | 0.14 | 452.04 | 1020.66 | 1314 | 12914 | 978.5 | 987.7 |
| d090-dry | 14.676 | 0.93 | 0.01 | 469.8 | 1096.63 | 1323 | 12941 | 987.7 | 987.7 |
| d090-rain | 14.64 | 0.93 | 0.14 | 503.6 | 1085.26 | 1330 | 12951 | 987.7 | 990.3 |
| d365-dry | 24.243 | 0.93 | 0.01 | 546.19 | 1137.91 | 1325 | 12941 | 991.1 | 991.1 |
| d365-rain | 24.201 | 0.93 | 0.14 | 504.48 | 1102.33 | 1330 | 12948 | 991.1 | 992.4 |

ms min 413.65, median 783.44, max 1396.26

draws min 1206, median 7180.00, max 13692

MiB min 940.0, median 978.25, max 992.4

All 20 images were captured from gameplay code at `9b86ee0`. The [earlier sweep](qa/sanitation/before-pooling.txt) at `0c4fe14` reported 904.0 to 1078.7 MiB. The pooled run rose from 940.0 to 992.4 MiB. The starting values differ, so these observations do not establish long-session memory stability. The time measurements are well below real-time performance on this CPU renderer. V-sync control, screen-space antialiasing and subsurface scattering were unavailable. Neither run measured RTX hardware, Forward+ or Mobile Vulkan. The separate headless Mobile check exercises object limits and traversal only.

## Limitations

- The model uses one-hour storage and conveyance, without a two-dimensional terrain flow solver, tides, river backwater, groundwater, pump operation or dynamic septic treatment. The shallow roadside sections are visualized at road grade. Buried pipe routing uses simplified straight runs and does not resolve utility conflicts. Tank geometry and inspection access are illustrative.
- The rendered water footprint is an approximate strip with irregular margins. Ledger depth is the equivalent depth above bank capacity. Nearby sheets can meet abruptly and water or small debris may intersect paving, covers and props. Doors remain accessible. The model does not simulate indoor inundation, swimming, infection or health effects.
- Pile height, compaction, colors and the visible fraction of floating debris are art approximations. Small items may overlap. No individual waste object persists across time steps. The main collection structures remain after cleaning. Deposition targets inlets and collection points, with no automatic discovery of arbitrary new fences or buildings.
- The matched sweep covers one alley. Other facilities are covered by geometry and navigation checks with no equivalent full weather sweep. Verify draw cost, wind and water shading on the intended GPUs before increasing the density or enabling an accelerated clock in routine play.
