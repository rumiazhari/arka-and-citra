# Kampung interiors

The interior pass starts at `world/p06-p10` commit `a89e282b9cadcf4610dcbc6a1115ec5967cd6641`. Enter the settlement with F3 or `-- --kampung`. Switch views with **V**. Approach a privacy door head-on and press **E**. The leaf slides along the public face. The threshold must be clear before closing. A walker against the closed panel can reopen it from either side.

## Walk the plans

The survey retains 32 plots and 60 reachable storey or roof destinations. The 26 residential and mixed-use plots have 49 domestic storeys, 31 bedrooms and 26 ground-floor wet rooms. The other six buildings retain their public or commercial uses.

| Walkthrough | Spatial decisions |
| --- | --- |
| Serambi and DapurBarat | Enter a compact shared sitting room. The kitchen runs down the left wall behind a short screen. The bedroom and WC have separate doors off the common room. DapurBarat previously had a 44 cm overlap between the two bays. Its bed now scales down to preserve a side aisle. |
| Paviliun, Pagar and Jambu | Wider single houses leave a washing recess between the rear rooms. A return screen breaks the sightline from the entrance. |
| Kulsum and Kebun | The stair stays on the left. A timber screen separates the ruang tamu from family and service space. The dapur and WC share the rear wall. On the upper floor turn right at the landing, then return along the rail. The dak has a washing trough beside the drying area. |
| Jahit, Apotek, Atelier and Kios | Sewing, dispensing and other work stay near the lane. Kios retains its shop counter, with a service area behind a screen and the bed upstairs. |
| Kost and KosTimur | Shared washing and cooking downstairs, individual sleeping bays, desks and storage upstairs. Access to the next flight stays outside each bedroom. |
| Pojok, Kenanga and Tiga | Bunks fit two sleepers in the uppermost family room without taking space from the stair return. The intermediate bedroom retains the wider family bed where space permits. |

Household size, business use and joinery budget are design assumptions inferred from the lot names, dimensions, roof types and storey counts. They do not assign characters, wealth or story events. The surrounding skyline strips remain shells.

## Construction and integration

The partial class files below share the `src/PainterlyBenchmark.` prefix.

- `Plans.cs` sizes bays in lot coordinates. Local negative Z goes into the house from the lane. The common passage along a stair is at least 1.14 m wide before rail thickness. The low area under the first flight becomes a cupboard. A terminal rail protects the drop at the front of the stair opening.
- `Domestic.cs` and `Households.cs` use a low masonry base, timber slats, woven tikar, a work surface or bench, and sleeping furniture sized to the floor plan. Ceiling boards and battens meet the 2.83 m partition datum and disappear with the level above. Ceiling members stop at the stair void.
- `Rooms.cs` uses 80 mm dry partitions and 100 mm wet partitions with framed openings, high jalusi and sliding leaves. The cutaway tests the line from the walker towards the isometric camera. Low skirting and a closed-door marker preserve the collision footprint. First-person restores the full screens.
- `Services.cs` and `Belongings.cs` place counters, inset sinks, taps, wash troughs and local work lights. Inside each WC the squat pan has ribbed footrests, a raised hood and a recessed bowl next to the bak mandi. The shared lane slab stays intact. A 60 mm sill slopes down 36 mm onto the wet tray. Smaller homes share the wet area for washing.
- One existing tree anchor was moved behind Kebun. Its trunk occupied the sink approach below the stair landing. The tree generator, plot envelope, facade, actors and atmospheric systems are unchanged.

## Verification and review

Use the pinned .NET 10.0.404 SDK and Godot 4.8 stable .NET. From the checkout root in PowerShell, set `$g` to the console executable and run the following commands.

```powershell
dotnet build
pwsh -File scripts/verify.ps1 -Godot $g
& $g --headless --fixed-fps 60 --quit-after 2400 -- --p03-test
pwsh -File scripts/review-world.ps1 -Godot $g -Interiors
```

The focused P03 command is included in verification. The last command needs a display, repeats verification and saves ten paired views under a temporary directory. The original world review remains available without the switch.

| P03 test | Coverage on the current survey |
| --- | --- |
| Navigation from spawn | 60/60 floor and roof destinations, 57/57 bay approaches, up from 41 |
| Room use | 192/192 fixture, seating, work and family positions checked by path endpoint and capsule occupancy |
| Circulation | 49/49 domestic lane or balcony entries, 23/23 upper return aisles, 57/57 doorway and bedside sweeps |
| Stair safety | 28/28 flights with 43 headroom samples per flight and both turning pads. The test uses an 84 cm wide, 2 m high volume. All 18 terminal guards block motion. |
| Doors and visibility | All 57 openings checked across physics ticks for sweep protection, closed collision, release from inside, cutaway and reopening |
| Controller | Existing Kulsum ascent, descent and terrace traversal plus 32/32 inbound and outbound crossings through 16 representative rooms with a camera switch inside |

These frames come from the playable scene at `5bb19bc` using Godot OpenGL Compatibility, Mesa llvmpipe, Low, 768 × 432 and `-- --kampung --still --interior-review --quality=low`.

| Serambi cutaway | Serambi WC |
| --- | --- |
| ![Low wall outlines preserve the room boundaries](qa/interiors/world-wash-iso.jpg) | ![Pan, water reservoir and floor drain](qa/interiors/world-wash-eye.jpg) |
| **Kulsum reception** | **Melati side kitchen** |
| ![Timber screen beside the sitting room](qa/interiors/world-tamu-eye.jpg) | ![Inset sink, worktop and hob](qa/interiors/world-dapur-eye.jpg) |
| **Kenanga upstairs** | **Kulsum roof** |
| ![Bunks and ladder in the top bedroom](qa/interiors/world-bunks-eye.jpg) | ![Roof washing trough and drying line](qa/interiors/world-cuci-eye.jpg) |

## Remaining limitations

- The navigation mesh is baked with doors open. Sliding a leaf updates physical collision on the next physics tick. Agent paths are not rebaked. The tests cover the player and static approaches, without simulating crowds.
- Low-profile tiles, mats and small fittings use the supporting floor or furniture collider. Taps, drains, cupboards and the bunk ladder are visual fixtures. Water and appliance operation are outside this pass.
- Interior corners and stair returns can still read dark in Compatibility. Some exterior cables, foliage and adjacent roofs remain visible across isometric views. The target Windows Forward+ renderer, full-resolution shadows, sustained frame time and packaged walkthrough still need hardware review.
