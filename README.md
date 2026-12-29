# Arka and Citra
**Arka and Citra** is abbreviated **AnC** throughout this project.

Narrative-driven family survival RPG, with painterly 2.5D presentation in a fully 3D world.

## Episode 1 · prototipe

Tekan **F4** dari klinik atau jalankan `-- --episode1`. [Cara main, isi, dan yang masih usulan](docs/EPISODE1.md) (berisi bocoran cerita).

## Act I · Kelurahan Kali Anyar

Kampung utama kini memakai denah baru seluas 47,83 ha. Buka dengan **F3** dari klinik atau jalankan `-- --kelurahan`. Tekan **M** untuk peta, **E** untuk pintu, **V** untuk kamera dan **Tab** untuk berpindah lokasi.

[Peta](assets/kali-anyar.png) · [Panduan dan riset Jakarta](docs/KALI-ANYAR.md) · [Material PBR dan cuplikan close-up](docs/KALI-ANYAR-MATERIAL.md) · [Interior dan galeri 3D](docs/KALI-ANYAR-INTERIORS.md)

[Rombakan kelurahan: fitur, kontrol dan bukti Godot](docs/KALI-ANYAR-REBUILD.md)

[Desain ulang kampung padat: bangunan, jalan, lalu lintas, warga dan udara](docs/KALI-ANYAR-KUMUH.md)

[Kampung bertingkat: sisipan, selasar, jembatan dan tangga](docs/KALI-ANYAR-TINGKAT.md)

[Barang yang bisa disentuh dan warga yang memakainya](docs/KALI-ANYAR-BARANG.md): **F** ambil/taruh, **klik** atau **G** lempar/dorong, **R** duduk

[Lalu lintas gang: urusan, parkir, menghindar dan insiden](docs/KALI-ANYAR-LALIN.md)

[Warga: tubuh, wajah, hijab dan kain prosedural](docs/KALI-ANYAR-WARGA.md) · [Ruang dalam 13.510 bangunan dan penghuninya](docs/KALI-ANYAR-RUANG-DALAM.md) · [Muka gang: papan, poster, lampu, jemuran](docs/KALI-ANYAR-LUAR.md)

[Tembok raksasa: cincin tertutup, pintu air, dan gerbang](docs/KALI-ANYAR-TEMBOK.md): tekan **T**

The milestone notes below describe earlier builds. Use `-- --kampung --kampung-lama` for the previous settlement.

## P00
Godot 4.8 stable .NET, SDK 10.0.404, C#, Forward+, Windows x64. Open project.godot with the .NET editor. Validate using `pwsh -File scripts/verify.ps1 -Godot <console-executable>`. GitHub Actions validates compilation, imports and smoke tests. See [foundation](docs/FOUNDATION.md) and [agent contract](AGENTS.md). Bootstrap scene is a technical placeholder, not the P01 visual prototype.

## P01
Run the project normally for the painterly benchmark. R toggles roof, D opens the dialogue layout, mouse wheel zooms. See [P01 benchmark and evidence](docs/P01.md).

## P02
The artistic environment is now the default benchmark. See [P02 implementation and actual GPU evidence](docs/P02.md).

## P02-B
See [presentation, controls and visual QA](docs/P02-B.md).

## P02 integrated
See [integration notes and actual GPU captures](docs/P02-INTEGRATED.md).

## P03 — Act I kampung
Press **F3** from the clinic to explore the [opening settlement](docs/P03.md). Press F3 again to return. Launch directly with `-- --kampung`. Move with WASD relative to the screen, or use arrows along world axes. Scroll to zoom. Stairways, wall cutaways and roof visibility respond to movement.

## P04 — Integrated kampung

See [surface generation, rig integration, hardware comparisons and remaining issues](docs/P04.md).

## P05 — Forward+ lighting

See [profiles, AEROMI measurements, screenshots and gameplay recording](docs/P05.md).

## First-person exploration
Press **V** in the kampung to switch between isometric and first-person cameras. Mouse look, WASD/arrows to move, Esc releases the pointer, left-click recaptures. Launch directly with -- --kampung --first-person. The clinic benchmark remains unchanged.

## P06–P10 integration
[Enter the kampung and review the world changes](docs/P06-P10.md). Launch with `-- --kampung --first-person --sun=day --weather=humid`. Press V to switch views, E for a nearby sliding door, R for a sliding window and F to nudge a loose container.

## Kampung interiors

See the [household plans, traversal checks and review frames](docs/INTERIORS.md). In the kampung use **V** to switch cameras and **E** to slide a nearby privacy door. Run `scripts/review-world.ps1 -Godot <console-executable> -Interiors` in PowerShell for the paired interior views.

## P11, P12 and P17

[Terrain, planting, district plan and matched camera evidence](docs/ECOLOGY.md). Run the settlement with `-- --kampung`. Use `python scripts/check_ecology.py` to compare the recorded captures.

## Integrated environment

See [environment integration and RTX review](docs/ENVIRONMENT-INTEGRATED.md).

## Jakarta sanitation and infrastructure failure

[Simulation, maintenance interface, references and 20 review frames](docs/SANITATION.md). Launch with `-- --kampung --day=90 --wet` for the neglected storm scenario. Omit `--wet` for dry weather. Add `--hours-per-minute=6` to advance six model hours per real minute.

## Integrated Jakarta Urban Apocalypse

See [coupled environment and actual RTX review](docs/JAKARTA-INTEGRATED.md).

## Act I riverbank

Follow the three south-side passages from Jalan to the terraces and river. See the [district guide and architecture handoff](docs/ACT1-RIVERBANK.md), [60-plot survey](geography/act1.json), [elevation map](docs/qa/riverbank/elevations.svg) and [paired camera review](docs/qa/riverbank/README.md).

## Act I riverside production district

See [integration, navigation and RTX validation](docs/ACT1-RIVERBANK-INTEGRATED.md).

## Act I dense art experiment

See [infill catalogue and RTX QA](docs/ACT1-DENSE-ART.md).

## AnC · Act I from the slope to the kali

Enter the kampung with **F3** or launch with `-- --kampung`. Walk south from Jalan. Follow the tiled landings down toward the water. The smaller western bridge carries a water main. The wider crossing leads toward the washing court. Press **E** beside a sliding door and **V** to change cameras.

[Entrance map](docs/qa/anc/entrances.svg) · [Live plot inventory](docs/qa/anc/act1-inventory.csv) · [District notes](docs/ACT1-ANC.md)
