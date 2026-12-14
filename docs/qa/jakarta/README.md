# Jakarta art review

[Implementation, plot deltas, source references and reproduction commands](../../JAKARTA.md)

## Capture conditions

The district sweep compares camera-only commit `e072cb4` against the scene at `d0714ab`. The former is the integrated base with only the review poses added. Both runs used Godot 4.8 stable .NET on Linux, Mesa llvmpipe OpenGL Compatibility, low quality, 480 × 270, fixed simulation step and still wind. These are engine JPEGs with no paintover. GitHub Actions and the pre-existing RTX screenshots in [environment-integrated](../environment-integrated) are separate evidence. This branch has **no new hardware acceptance**.

Each camera folder includes selected engine log lines, including the adapter, settings, counters and file names. Compatibility lacks Forward+ screen-space AA and subsurface scattering. The X display does not provide the requested vsync setting. Earlier pilot runs encountered X11 shared-memory and pointer-grab errors. They are excluded. A display without MIT-SHM and a capture-only mouse mode guard allowed clean final sweeps.

## District

The two columns use the same player position and camera in each pair.

| View | Integrated | Revised |
|---|---|---|
| Warung service path · eye | ![Before](before/district/world-passage-eye.jpg) | ![After](after/district/world-passage-eye.jpg) |
| Warung service path · iso | ![Before](before/district/world-passage-iso.jpg) | ![After](after/district/world-passage-iso.jpg) |
| Kost spur · eye | ![Before](before/district/world-kost-eye.jpg) | ![After](after/district/world-kost-eye.jpg) |
| Kost spur · iso | ![Before](before/district/world-kost-iso.jpg) | ![After](after/district/world-kost-iso.jpg) |
| Main lane · eye | ![Before](before/district/world-gang-eye.jpg) | ![After](after/district/world-gang-eye.jpg) |
| Main lane · iso | ![Before](before/district/world-gang-iso.jpg) | ![After](after/district/world-gang-iso.jpg) |
| District roofs · eye | ![Before](before/district/world-roofs-eye.jpg) | ![After](after/district/world-roofs-eye.jpg) |
| District roofs · iso | ![Before](before/district/world-roofs-iso.jpg) | ![After](after/district/world-roofs-iso.jpg) |
| Overhead services · eye | ![Before](before/district/world-wires-eye.jpg) | ![After](after/district/world-wires-eye.jpg) |
| Overhead services · iso | ![Before](before/district/world-wires-iso.jpg) | ![After](after/district/world-wires-iso.jpg) |
| Shop counter · eye | ![Before](before/district/world-warung-eye.jpg) | ![After](after/district/world-warung-eye.jpg) |
| Shop counter · iso | ![Before](before/district/world-warung-iso.jpg) | ![After](after/district/world-warung-iso.jpg) |
| Kulsum · eye | ![Before](before/district/world-home-eye.jpg) | ![After](after/district/world-home-eye.jpg) |
| Kulsum · iso | ![Before](before/district/world-home-iso.jpg) | ![After](after/district/world-home-iso.jpg) |

## Kost, one camera over time

The opening plot already has a used finish on day zero. A first plank appears on day seven. The next board and water mark follow on day 30. The grille remains in place across broken glazing on day 90. The penultimate plank drops from one end and the paper tabs tear by day 365. The door remains open throughout. These are scenario presets with no claim about the household's fate.

| Day | Street | Cutaway |
|---|---|---|
| 0 | ![Eye](after/day-0/world-vacant-eye.jpg) | ![Iso](after/day-0/world-vacant-iso.jpg) |
| 7 | ![Eye](after/day-7/world-vacant-eye.jpg) | ![Iso](after/day-7/world-vacant-iso.jpg) |
| 30 | ![Eye](after/day-30/world-vacant-eye.jpg) | ![Iso](after/day-30/world-vacant-iso.jpg) |
| 90 | ![Eye](after/day-90/world-vacant-eye.jpg) | ![Iso](after/day-90/world-vacant-iso.jpg) |
| 365 | ![Eye](after/day-365/world-vacant-eye.jpg) | ![Iso](after/day-365/world-vacant-iso.jpg) |

## Weather and electrical failure

The rain study uses a wetted surface film and overcast lighting. There are no added precipitation particles. The same gang pose appears in each row.

| Condition | Street | Overhead |
|---|---|---|
| Humid daylight | ![Daylight](after/district/world-gang-eye.jpg) | ![Daylight](after/district/world-gang-iso.jpg) |
| Wet overcast | ![Wet](after/rain/world-gang-eye.jpg) | ![Wet](after/rain/world-gang-iso.jpg) |
| Sunset | ![Sunset](after/sunset/world-gang-eye.jpg) | ![Sunset](after/sunset/world-gang-iso.jpg) |
| Blackout | ![Blackout](after/blackout/world-gang-eye.jpg) | ![Blackout](after/blackout/world-gang-iso.jpg) |

### Roof collection

![Collector and raised seed tray](after/harvest/world-tank-eye.jpg)
![Service route](after/harvest/world-tank-iso.jpg)

## Findings

- Early Kost infill crossed the Kebun corner. Shorter returns leave a usable spur. The western pinch beyond it remains unsuitable as a through-route.
- In the first alley pilot, the north–south pavers read as black strips with bright joints. Their swapped axes had inverted the generated normals. Correcting winding restored surface light. The longitudinal grain on the side hatches also replaced a strong crosshatch visible at arm's length.
- Surface aging alone changed too little of the boarding-house silhouette. The second pass makes repair and subsequent failure visible at eye level. The initial lodging notice was cut off in the close view, so the entire date sequence was reframed.
- The additional screens shade the small service lanes. The Kost spur and the main gang during blackout still lose detail at the darkest values. Repeated hutches, the blocky underside of the retained drying porch, saturated red roof fields, high-contrast wires and bright horizontal tiles remain visible. Assess them at target resolution with PCSS, adaptation and temporal motion before accepting the art.
- No structural collapse of an occupied building is simulated. The roof loss is local. The added hatch, utility boxes, disconnected lamp, generator and filter are visual assets. The playable route, interior interactions and navigation continue to use the existing gameplay systems.

## Validation and cost

See the [filtered regression log](regression.txt), [scenario runs including the failed attempt](scenarios.txt) and [paired counters](cost.md). Run `python scripts/check_jakarta.py docs/qa/jakarta/before docs/qa/jakarta/after` with Pillow to verify the set.

Across 14 paired district frames the median submitted draw count rises from 6,220.5 to 6,323.5 (+1.66%). Median submitted primitives rise from 8,873,922.5 to 8,943,219.5 (+0.78%). The roof isometric view rises from 14,337 to 14,629 draws. These counters include rendered passes and are specific to the adapter. The fixed simulation step cannot establish real FPS, frame latency or Android thermal behavior.

One cloud mobile-budget headless invocation stopped before its first assertion with a Godot .NET reference-binding fatal diagnostic during shutdown. Three independent reruns of the same command passed. The original cause is unresolved. The software screenshot suite and the headless budget flag do not measure phone performance.

Windows x64 [export and packaged smoke test](https://github.com/rumiazhari/arka-and-citra/actions/runs/49238309789) passed on `1a7f2d5`, which includes all runtime changes. Subsequent review files belong under the ignored QA directory. Keep this branch independent until integration review.

### Mobile Vulkan software diagnostic

Godot 4.8 Forward Mobile on **llvmpipe**, Vulkan 1.4.305, Linux, 480 × 270. Requested High was capped at Medium. Both frames were saved and the process exited successfully. See the [filtered renderer log](mobile/run.txt). This engine path warned that subsurface scattering on the existing population materials requires Forward+. No character edits were made.

| Service path, eye level | Cutaway |
|---|---|
| ![Mobile software eye](mobile/world-passage-eye.jpg) | ![Mobile software iso](mobile/world-passage-iso.jpg) |

The gable, hatch and corrected pavers remain readable. The Mobile image has flatter shaded timber and conspicuous highlights on narrow bars. The overhead court has a broad area of flat color. Check those on-device with camera motion before acceptance. Renderer counters cannot be compared directly across APIs.

The final [PowerShell matrix](matrix.txt) passed in a single invocation of `scripts/verify-jakarta.ps1`, including the regular suite and five separate settlement processes. The 46 Compatibility frames form the comparison set. These two additional Mobile frames are a separate diagnostic.
