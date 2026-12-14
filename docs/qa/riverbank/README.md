# Act I · Camera review

[Integration guide](../../ACT1-RIVERBANK.md) · [Map](elevations.svg) · [Measurements](capture.txt) · [Headless tests](regression.txt)

The same walker coordinate is used for both images of each pair. The eye view faces the subject under review. The isometric view keeps the normal compass orientation and uses a wider framing at the river. Select an image to inspect the original capture.

| Stop | Isometric | First person |
|---|---|---|
| Towpath and city | [![Towpath and city, iso](world-bend-iso.jpg)](world-bend-iso.jpg) | [![Towpath and city, eye](world-bend-eye.jpg)](world-bend-eye.jpg) |
| Upper stair head | [![Upper stair head, iso](world-ridge-iso.jpg)](world-ridge-iso.jpg) | [![Upper stair head, eye](world-ridge-eye.jpg)](world-ridge-eye.jpg) |
| Intermediate landing | [![Intermediate landing, iso](world-landing-iso.jpg)](world-landing-iso.jpg) | [![Intermediate landing, eye](world-landing-eye.jpg)](world-landing-eye.jpg) |
| East return | [![East return, iso](world-switchback-iso.jpg)](world-switchback-iso.jpg) | [![East return, eye](world-switchback-eye.jpg)](world-switchback-eye.jpg) |
| Middle lane | [![Middle lane, iso](world-terrace-iso.jpg)](world-terrace-iso.jpg) | [![Middle lane, eye](world-terrace-eye.jpg)](world-terrace-eye.jpg) |
| Lower flight | [![Lower flight, iso](world-stairs-iso.jpg)](world-stairs-iso.jpg) | [![Lower flight, eye](world-stairs-eye.jpg)](world-stairs-eye.jpg) |
| RB-21 raised entrance | [![RB-21 raised entrance, iso](world-threshold-iso.jpg)](world-threshold-iso.jpg) | [![RB-21 raised entrance, eye](world-threshold-eye.jpg)](world-threshold-eye.jpg) |
| Service deck | [![Service deck, iso](world-service-iso.jpg)](world-service-iso.jpg) | [![Service deck, eye](world-service-eye.jpg)](world-service-eye.jpg) |
| Main bridge and banks | [![Main bridge and banks, iso](world-crossing-iso.jpg)](world-crossing-iso.jpg) | [![Main bridge and banks, eye](world-crossing-eye.jpg)](world-crossing-eye.jpg) |
| Facing the kampung | [![Facing the kampung, iso](world-skyline-iso.jpg)](world-skyline-iso.jpg) | [![Facing the kampung, eye](world-skyline-eye.jpg)](world-skyline-eye.jpg) |

## How to repeat the sweep

From a built and imported checkout, point `$g` to Godot 4.8 .NET and start a new capture directory.

```powershell
$env:ARKA_REVIEW_DIR = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()))).FullName
& $g --rendering-method gl_compatibility --audio-driver Dummy --resolution 800x450 --fixed-fps 60 -- --kampung --world-review --river-review --weather=overcast --still --quality=low 2>&1 | Tee-Object -FilePath (Join-Path $env:ARKA_REVIEW_DIR 'log')
python scripts/check_riverbank.py $env:ARKA_REVIEW_DIR
```

Add `--view=crossing` after the separator for a single pair or `--benchmark` for 120 intervals after a 30-frame warm-up. The checker expects the full sweep. Without an argument it checks this archive.

## Measurement conditions and limitations

These captures use game code at `1f850b3` on a Linux VM reporting AMD EPYC 9V74 (three visible CPUs, cgroup quota equivalent to two CPUs). Godot 4.8 stable .NET selected **OpenGL 4.5 Compatibility on Mesa 25.0.7 llvmpipe**, LLVM 19.1.7, 256 bits. This is software rendering. The driver could not set V-Sync. Screen-space AA and subsurface scattering were unavailable. No RTX, Forward+ performance, Android device or Mobile Vulkan validation was performed. The headless mobile-budget regression exercises the quality cap only.

Day zero, overcast, still, Low, 800 × 450. The fixed simulation step does not imply 60 rendered frames per second. Each sample measures elapsed wall time over four intervals starting on frame three, excluding the JPEG save. Draws come from the last frame, memory from process working set. These short samples describe the capture workload. They cannot establish a hardware frame budget. In particular the landing and return look back through much of the existing district and submit many distant objects. The geometry is temporary on the 28 new sites. Measure again after fitting production houses.

The baseline and updated standard checks plus the five scenario results are in [regression.txt](regression.txt). The older ecology, sanitation and Jakarta Python archive validators also passed on their respective existing fixtures. Those archived observations are separate from this run.

## Capture statistics

| Projection | Metric | Min | Median | Max | Most expensive stop |
|---|---|---:|---:|---:|---|
| Isometric | Wall ms | 250.36 | 386.28 | 748.08 | ridge |
| Isometric | Draws | 140 | 181.50 | 1804 | ridge |
| Isometric | RSS MiB | 982.3 | 1032.50 | 1050 | skyline |
| First person | Wall ms | 422.64 | 940.18 | 3142.24 | landing |
| First person | Draws | 113 | 2137.00 | 12475 | landing |
| First person | RSS MiB | 985.5 | 1040.35 | 1050 | skyline |

## Headless repeatability

The full verification at `1f850b3` passed. The day-seven log included a Jolt job-capacity warning during traversal. In seven additional standalone day-seven launches the second process aborted before reporting the first traversal assertion. Godot reported leaked unsafe references and a fatal `!rc_owner` check in the .NET instance binding callback. The first and all five subsequent launches completed successfully. The cause of that abort is unconfirmed.

During review we found a separate timing risk in the fixed-step runner. It could consume the 2,400-frame limit while polling for the navigation server's initial iteration. The test now yields for 2 ms when waiting for the region or map, as it already did while waiting for the first closest-point query. The log records the first ready physics frame. This affects only `--p03-test` and leaves normal play, captures, the frame limit and assertions unchanged.

The complete standard suite and the five Jakarta variants passed again with the revised wait. See the [final section of the test record](regression.txt) for navigation readiness and results.
