# Act I · The descent to the kali

[Plot manifest](../geography/act1.json) · [Elevation plan](qa/riverbank/elevations.svg) · [Camera pairs and measurements](qa/riverbank/README.md) · [Regression record](qa/riverbank/regression.txt)

Launch with `-- --kampung` or press F3 from the clinic. Use V to switch views. From the original gang, follow the through-road south side to the gaps beside TambalBan, Lurik or Jambu. The three passages open onto the ridge. Cut between houses to the first rail, descend to the middle row and choose another gap to reach the second rail. The long lane below follows the water. The steel-braced footbridge is east of centre and the narrower service deck is to the west. Both reach the far path.

![Levels, original names, entrances, stairs, ramps and bridges](qa/riverbank/elevations.svg)

## Setting and scale

The bend, occupied low banks and facing neighbourhoods draw on [Contested riverscapes in Jakarta](https://www.hlrn.org/img/violation/Contestedriverscapes.pdf) on Kampung Pulo and Bukit Duri, and the field study [Lines of Resilience and Interdependence in Kampung Melayu](https://www.acsa-arch.org/proceedings/Annual%20Meeting%20Proceedings/ACSA.AM.104/ACSA.AM.104.87.pdf) on the Ciliwung floodplain. [Kampung Pulo environmental planning](https://www.sciencepubco.com/index.php/IJET/article/download/12621/5024/27914) informed the contrast between engineered and exposed margins. These places have changed through flooding and clearance. The plan imagines a smaller secondary waterway and compresses the distances and relief for navigation. All dimensions are game design choices.

The gross development estimate is **8,400 m²**. It counts the original nominal envelope (56 × 52 m, X −28…28, Z −25…27) and the 112 × 49 m extension (X −56…56, Z 27…76). This includes circulation, small yards and retaining structures. It excludes the variable bank apron, river, far shore and background. It is a planning estimate, not a parcel area survey.

| Zone | World Y | Height above bank | Sites and connections |
|---|---:|---:|---|
| Upper access | 0 | 5.6 m | 32 original sites with existing local relief, RB-01…08, five stairways and east ramp |
| Middle | −2.8 | 2.8 m | RB-09…18, four stairways and east ramp |
| Lower | −5.6 | 0 | RB-19…28, river walk, two bridges and far-bank path |
| Water | −7 | −1.4 m | 176 m projected length, bank spacing 10.55…15.28 m before toes and sediment |

The 250-person capacity is a spatial allowance. The original survey contributes 108 places (four per domestic plot, eight in each boarding house, none assigned to dedicated public or commercial sites). New plots allow five each except RB-14 with seven. No residents, story conditions, resource systems or simulation ticks were added.

The [approved GDD](https://docs.google.com/document/d/1exCpFVqm7g145u9L_8_4uqsqX_JsX_E4ihoFe9z9tJ0/edit) leaves the exact route towards the highlands open. The existing west and east vehicle portals remain closed on Jalan, with space reserved for the future L300 departure. The far-bank coordinate is a future pedestrian connection behind the main bridge. Neither bridge is a vehicle route. The far path ends at a guard, with no map transition or new event.

## Integration for Codex B

`geography/act1.json` version 1 is the shared survey embedded in the .NET assembly as `Act1Survey`. No editor-side file access is needed in the exported game. Load it through `PainterlyBenchmark.District` or `Act1Survey.Load()`. Consume by stable ID. The first 32 records mirror the original named survey, which still constructs the production homes. The remaining 28 records drive the review blocks, planting and collision. Preserve order and ID when replacing a block. Edit survey inputs in [act1_survey.py](../scripts/act1_survey.py), regenerate both files, then review the manifest diff before committing. Never hand-adjust a production root to compensate for a stale survey.

| Field | Convention |
|---|---|
| `polygon` | Metres, world [X,Z], east right and plan north −Z. Start at local origin on the front, then +X along the front, then −Z into the property, then back to the rear of the origin. No repeated endpoint. |
| `ground`, `yaw` | World footing Y and Godot degrees about +Y. Use the first vertex at `ground` for the root. The outward normal is local +Z. |
| `entrance` | World [X,Y,Z] centre of the front sill. Seven new sills sit 0.30 m above the pad. Retain the two-step stoop with its smooth collision or supply equivalent support. |
| `floors`, `function`, `capacity` | Existing floor count or allowed maximum on new sites, program brief and capacity estimate. No new named households. |
| `access`, `exits` | Plot access key refers to a named lane and approximate Z in the top-level access index. Bent original streets follow the existing mesh. Use the baked map for actual routing. Exit anchors are XYZ. |
| `stairs`, `ramps` | Stair endpoints are centreline XYZ plus clear nominal width. Ramp polylines give both runs in descent order. Round each return via the landing 0.7 m east of its two inner points. |
| `banks`, `bridges` | Each sample is [X, near Z, far Z] at 1 m intervals. Crossings specify centre X and width, with 0.87 m of deck anchorage past the centreline bank on either end. |

```cs
var plot = District.Plots.Single(p => p.Id == "ACT1-RB-21");
var origin = plot.Footprint[0];
var root = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(plot.Yaw)),
    new Vector3(origin.X, plot.Ground, origin.Y));
Vector3 localSill = root.AffineInverse() * plot.Door;
Vector3 approach = plot.Door + plot.Front * .39f;
float pad = SiteElevation(origin.X, origin.Y);
float bankZ = District.Bank(origin.X); // pass 2 for the opposite bank
```

Call `SiteElevation` after catchment construction. It interpolates the original grid and returns the terrace datum or water surface south of it. It excludes elevated decks, steps, ramps and buildings. For foot placement on those structures query physical support, or use the surveyed endpoints. Bank queries clamp at the ends of the reach.

The temporary closed massing is isolated in `Act1River/ReviewEnvelopes` and [ReviewBlocks.cs](../src/PainterlyBenchmark.ReviewBlocks.cs). Replace the corresponding `ReviewBlock` call before the navigation bake, including its solid footprint and stoop, and register the production floors for cutaways. Do not leave an invisible solid inside a new house. Review cutaways hide whole envelopes on the eye ray. New plots currently support exterior approaches only. Retain the original room and story IDs. Keep pots, pipes and utilities outside door swings and leave the inter-plot gangs clear. The nominal gaps between row sites are 1.35–1.85 m before yaw and trim.

## Construction and scope

* Solid terrace masses meet at Z 41 and 60 with masonry faces, caps, piers and guard collision. Nine 1.8–2 m public stairs each have two eight-riser runs (175 mm rise, 310 mm going) and a 1.04 m rest. Smooth sloped colliders follow the tread centres. Each east switchback has two 11 m runs dropping 1.4 m each. This is a walkable game route with a 12.7% grade, without any claim of compliance with accessible design standards.
* The river uses shared bank samples, shallow sediment shelves, soil cuts, missing masonry courses, old water lines, small refuse catches, outlets and a dedicated animated opaque water shader. Four stepped frontage drains connect to bank pipes. The original 62 descents and their existing accounting are preserved. The visible eastern canal continues from `Canal(22)` to X 82 outside the playable boundary. New runs and river flow are visual only.
* Existing plant meshes are instanced by species and 18 m tiles. Pots follow entrance fronts. Grasses, vines, moss, bamboo and banana groups follow damp joints and the banks with bridge setbacks. The opposite neighbourhood and city are scenic geometry. Distant towers have a 125 m visibility limit and no shadows. The original story area keeps its existing art, save and character code.

### Transform ledger against 8133de1

* **No existing surveyed plot changed position, rotation, level or footprint.** Both vehicle gates stay in place. The south perimeter is split around X −25.16, −4.65 and 16.30 with 2 m openings. The former southern backdrop support slab at Z 49 gives way to the continuous stepped ground.
* Eleven nonplayable background strips in `NeighbouringRT` translate by (0, −5.6, +87) m without rotation or scaling. Original front starts are (26,35), (53,30), (−28,32), (−9,36), (12,33) and the six generated starts (−66,31/42/53) and (−9,38/49/60), given as X,Z. They stand behind the far bank. The distant silhouette is compositional geometry and can overlap beyond the guarded limit.
* One backdrop shade tree moves from (9,0,35) to (8.08,0,32) to clear the ridge row. No interior, household, furniture, actor, narrative or shared architectural shader edits.

## Reproduction

Run from the repository root using the pinned .NET SDK, Godot 4.8 stable .NET and PowerShell. Set `$g` to the Godot executable.

```powershell
python scripts/act1_survey.py --check
python scripts/act1_map.py --check
pwsh -File scripts/verify-jakarta.ps1 -Godot $g
```

Omit `--check` on the Python commands to regenerate the contract and drawing. The Jakarta script calls the complete standard verifier including the population suite before the five dated variants. [RiverTests.cs](../src/PainterlyBenchmark.RiverTests.cs) runs inside P03. The tests compare core transforms, intersect polygons, sample foundations, trace eye and sill rays, request paths from the original spawn, sweep a 0.265 m radius × 1.72 m capsule both ways, probe guards and check water continuity and downhill junctions. These are targeted checks. Free camera motion at every angle, detailed interiors for the new lots and native device performance still require separate review.
