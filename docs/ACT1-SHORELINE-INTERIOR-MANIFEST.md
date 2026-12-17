# Act I shoreline interior ownership manifest (read-only planning)

Source: `src/PainterlyBenchmark.RiverInformal.cs` and `geography/act1.json` at private GitHub commit `1afc31b50de44b843d574ef5b8b5007a45419051`. No production changes. Dimensions are **gross rendered ground-level envelope in metres**, not certified inner clearances. Angles use the project's pre-mirroring ShoreBay yaw. Existing geometry and proposed horizontal footprints were solved from the same survey and fixed slot X extents. A check sampled 65,016 points around all rotated outer-envelope edges and found a minimum 2.10 m beyond either bridge edge and 1.32 m clear to the centerline; no projected slot overlap. No doors, routes, washrooms, lofts, or playable interiors are verified by this document.

## Ownership and scope
- **54 actual enclosed houses**, not 42: 15 Family, 22 Compact, 17 Compact/remass. The 12 attached wash piers (marked `deck`) remain exterior attachments, not a second unit; their owner is the row's existing `Kali-*` ID. Zero detached annexes are required or designated. Each residence has no parent; no bed count/cast/census changes. Optional fallback annex status needs a live engineering blocker and named adjacent owner, not a convenient way to remove a tiny house from scope.
- Family means a shared living/work zone plus a distinct sleeping nook (screen where the corridor permits), not multiple certified rooms. Compact means one dry room with 0.85–0.95 × 1.90–2.00 m bed/tikar and compact table along one edge; central aisle clear. Geometric fit screen: either envelope ≥1.97×2.16 m for a longitudinal bed or ≥2.78×1.91 m for a transverse bed. Remassing adds ≥55 mm margin to one of those two alternatives without stealing an adjacent bay, bridge reserve or centerline buffer. `Kali-2-40` is classified compact conservatively.
- First-person eye ≈1.56 m; actual Kulsum capsule 0.53 m wide, 1.72 m tall. Fit-outs must prove threshold clearance ≥0.92 m, circulation ideally ≥1.0 m and safe landing/headroom; the geometry-screen numbers do not substitute for live capsule sweeps. Original low eaves and the 23 decorative roof additions require separate headroom validation. No playable lofts assumed.
- `N` = near-bank towpath → MCK; `P` = far towpath → principal bridge at x=13 → near towpath → MCK; `S` = far towpath → service bridge at x=−31 → near towpath → MCK. All route to existing **ACT1-RB-25 MCK Bersama** (x=12.47, z=73.4; currently closed, proposed open). Approximate one-way geometry (rear stoop, towpath sampled by survey, crossing, local approach), not a navmesh/path proof. Far-west travel is 69–87 m; once proven, consider an additional far/west shared unit without cannibalizing a home if one wet facility proves implausible. A wash deck is for laundering/hanging, not a substitute for a private WC/bath. Size references: [human measurement sample](https://repository.ubaya.ac.id/3260/) and [Cikini communal MCK research](https://doi.org/10.1080/13639811.2023.2170085).
- First live pilots after exterior pass: `Kali-1-20` (4.33×3.21, protected stoop) and `Kali-2-37` (2.71×2.50, protected rear approach + separately tested wash deck); `Kali-1-19` demonstrates that a shallow apparent blocker can retain a home through remassing. All 54 require actual bidirectional checks to bed/table, door both ways, and a verified shared or private WC/bath destination. River center and bridges remain protected. No persistent local game copies, no project development or publishing in this step.

| ID | Residence | Current → proposed floor | Wash deck owner | Midpoint door x / sill vs towpath (m) | MCK via / approx. distance | Reason |
|---|---|---|---|---|---|---|
| Kali-1-01 | Family | 3.12×3.90 | — | -51.82 / +0.34 | N / ~71 m | Large room; bed nook and separate bench |
| Kali-1-02 | Compact • remass | 2.34×2.10 → 2.32×2.24 @ 10° | self | -48.77 / +0.16 | N / ~68 m | Add 14 cm depth and retain the wash deck |
| Kali-1-03 | Family | 4.00×3.64 | — | -44.74 / +0.61 | N / ~65 m | Wide family room with rear seating |
| Kali-1-04 | Compact | 2.34×2.20 | — | -40.73 / -0.15 | N / ~60 m | Short depth; single bed with pull-down table |
| Kali-1-05 | Compact • remass | 1.90×2.50 → 2.05×2.52 @ -8° | — | -37.79 / +0.18 | N / ~57 m | Reduce yaw 3° to allow bed and side aisle |
| Kali-1-06 | Compact | 1.99×2.20 | — | -35.43 / +0.57 | N / ~55 m | Straight compact room; table folds clear of doorway |
| Kali-1-07 | Compact • remass | 2.45×1.94 → 2.40×2.24 @ 10° | — | -26.73 / -0.04 | N / ~46 m | Extend room 30 cm; bed stays full length |
| Kali-1-08 | Compact | 3.71×2.00 | — | -22.88 / +0.60 | N / ~42 m | Wide/shallow; place bed across width and wall desk |
| Kali-1-09 | Compact • remass | 2.75×1.78 → 2.87×1.99 @ -6° | self | -18.80 / +0.34 | N / ~37 m | Reduce yaw 3° and deepen; transverse bed, keep wash deck |
| Kali-1-10 | Compact | 2.37×2.45 | — | -15.65 / +0.45 | N / ~34 m | Bed along side, compact chest/bench |
| Kali-1-11 | Family | 3.84×3.90 | — | -12.07 / +0.02 | N / ~31 m | Depth for common room and sleeping zone; fit screen only after sweep |
| Kali-1-12 | Compact • remass | 1.95×2.60 → 2.06×2.59 @ -4° | — | -8.59 / +0.31 | N / ~27 m | Reduce yaw 2° to preserve clear bedside aisle |
| Kali-1-13 | Compact | 2.68×2.40 | — | -5.30 / +0.65 | N / ~23 m | Compact; place bed parallel to long side |
| Kali-1-14 | Compact • remass | 1.92×2.00 → 2.04×2.24 @ -5° | — | -2.38 / +0.45 | N / ~21 m | Deepen and straighten 3°; keep sightline at lane |
| Kali-1-15 | Family | 4.36×4.22 | — | 1.46 / +0.22 | N / ~16 m | Largest near reach; separate beds/seating zones |
| Kali-1-16 | Compact | 2.14×3.85 | — | 5.04 / +0.54 | N / ~13 m | Long rather than wide; keep one-wall furniture |
| Kali-1-17 | Compact • remass | 2.29×1.81 → 2.26×2.24 @ 4° | self | 8.09 / -0.08 | N / ~10 m | Compact home beside bridge; deepen behind wash deck |
| Kali-1-18 | Compact | 3.08×2.80 | — | 18.50 / +0.26 | N / ~12 m | Compact longitudinal plan with high storage |
| Kali-1-19 | Compact • remass | 2.31×1.52 → 2.24×2.24 @ 6° | self | 21.49 / -0.21 | N / ~15 m | Remass deeper, retain existing pier; wet annex only if access fails engineering |
| Kali-1-20 | Family | 4.33×3.21 | — | 25.42 / +0.35 | N / ~19 m | First pilot: family and work zones in same envelope |
| Kali-1-21 | Compact | 2.17×2.40 | — | 29.05 / +0.58 | N / ~22 m | Compact household with wall rack at dry side |
| Kali-1-22 | Compact • remass | 2.66×1.84 → 2.56×2.24 @ 13° | self | 32.05 / +0.30 | N / ~25 m | Deepen by 40 cm, keep wash deck and turn area |
| Kali-1-23 | Family | 3.58×3.65 | — | 36.15 / +0.02 | N / ~29 m | Family room with screened sleeping zone |
| Kali-1-24 | Compact | 2.11×2.88 | — | 39.81 / +0.59 | N / ~34 m | Two functions along longer axis; shallow table |
| Kali-1-25 | Family | 4.06×4.52 | — | 43.91 / +0.42 | N / ~38 m | Broad/deep bay; family common room and bedside zone |
| Kali-1-26 | Compact | 3.21×2.35 | self | 48.43 / -0.12 | N / ~42 m | Retain wash deck; house still offers independent lodging |
| Kali-1-27 | Compact | 2.98×3.10 | — | 52.35 / +0.26 | N / ~46 m | Deeper compact room; shared sanitation first |
| Kali-2-28 | Compact • remass | 2.04×2.05 → 2.05×2.24 @ -11° | — | -52.81 / +0.46 | S / ~87 m | Deepen 19 cm and reduce yaw 1°; retain home |
| Kali-2-29 | Family | 3.85×4.21 | — | -48.69 / +0.18 | S / ~83 m | Broad/deep family room near far-west towpath |
| Kali-2-30 | Compact | 2.27×3.70 | — | -44.51 / +0.65 | S / ~79 m | Long narrow layout with bed at far end |
| Kali-2-31 | Compact • remass | 2.47×1.92 → 2.44×2.24 @ -6° | self | -41.81 / -0.08 | S / ~76 m | Deepen 32 cm; preserve occupied home and wash deck |
| Kali-2-32 | Family | 2.90×3.90 | — | -38.49 / +0.20 | S / ~72 m | Wide shallow screen divides bed/common space |
| Kali-2-33 | Compact • remass | 2.21×1.76 → 2.19×2.24 @ 2° | — | -35.15 / +0.49 | S / ~69 m | Deepen 48 cm; keep support braces and clear aisle |
| Kali-2-34 | Compact | 3.10×2.24 | — | -26.01 / +0.41 | P / ~62 m | Short wide plan; side bed and fold-down table |
| Kali-2-35 | Compact • remass | 2.18×1.76 → 2.14×2.24 @ 5° | — | -22.83 / +0.06 | P / ~59 m | Deepen roughly 48 cm before treating as inhabitable |
| Kali-2-36 | Compact | 2.99×2.69 | — | -19.94 / +0.54 | P / ~55 m | Enough width/depth for compact household |
| Kali-2-37 | Compact | 2.71×2.50 | self | -16.38 / -0.05 | P / ~52 m | Opposite pilot: pivot dry floor toward rear entrance, water deck later |
| Kali-2-38 | Family | 4.48×3.50 | — | -12.10 / +0.34 | P / ~47 m | Wide family room, stacked storage above |
| Kali-2-39 | Compact • remass | 2.14×2.08 → 2.10×2.24 @ -12° | — | -8.28 / +0.58 | P / ~44 m | Deepen 16 cm; leave loft storage only |
| Kali-2-40 | Compact | 2.55×3.28 | — | -5.06 / +0.18 | P / ~40 m | At family threshold; conservatively use the long compact plan |
| Kali-2-41 | Compact | 2.88×2.27 | self | -1.49 / +0.51 | P / ~37 m | Broad compact room with attached deck |
| Kali-2-42 | Compact | 2.42×3.25 | — | 2.32 / +0.02 | P / ~33 m | Deep compact room; avoid furniture in return path |
| Kali-2-43 | Family | 2.84×4.16 | — | 5.52 / +0.56 | P / ~29 m | Deeper family bay; never use loft as exit |
| Kali-2-44 | Compact • remass | 2.16×1.55 → 2.15×2.24 @ 1° | — | 8.37 / +0.23 | P / ~26 m | Deepen 69 cm; keep home unless protected stoop fails |
| Kali-2-45 | Compact • remass | 2.13×1.84 → 2.10×2.24 @ -5° | self | 17.61 / +0.02 | P / ~26 m | Deepen and reduce yaw 1°; keep wash deck |
| Kali-2-46 | Family | 4.08×3.44 | — | 21.30 / +0.56 | P / ~29 m | Wide family bay allows privacy screen beside table |
| Kali-2-47 | Compact | 3.08×2.77 | — | 25.80 / +0.32 | P / ~34 m | Wide compact home; keep roof loft as dry storage |
| Kali-2-48 | Compact | 2.62×2.47 | — | 29.23 / -0.09 | P / ~38 m | Balanced width/depth; shallow cupboard against end wall |
| Kali-2-49 | Compact | 3.57×2.53 | — | 32.65 / +0.47 | P / ~40 m | Transverse bed or screened corner; keep passage clear |
| Kali-2-50 | Compact • remass | 2.32×1.91 → 2.26×2.24 @ -11° | self | 36.10 / +0.24 | P / ~44 m | Deepen 33 cm; retain wash deck |
| Kali-2-51 | Family | 3.40×4.12 | — | 39.86 / +0.55 | P / ~48 m | Deep and wide enough for family room/zoned sleeping |
| Kali-2-52 | Family | 3.13×4.60 | — | 44.28 / +0.12 | P / ~53 m | Long family room; room fixture clearance before optional loft |
| Kali-2-53 | Family | 2.57×3.87 | — | 48.05 / +0.46 | P / ~56 m | Deep narrow family unit; avoid bulky cabinets |
| Kali-2-54 | Compact | 3.64×2.56 | self | 51.48 / +0.04 | P / ~59 m | Wide compact room; independent sleeping plus wash deck |

## Engineering guardrails
1. Start from the exact render-verified exterior commit; carry stable home keys rather than deriving new identities from loop order. Reuse one layout computation for doors and geometry, then plan rail intervals before producing meshes. Leave bank rail untouched if the corresponding guarded stoop cannot be constructed.
2. These remass candidates keep the original horizontal slot and the same centerline clearance criterion (≥1.32 m from either bank's geometry, ≥2.64 m clear total at center). Set only the target bay under documented need; rerun clearance outer-envelope, walls, landings, approach and bridge checks on every rotated footprint. Avoid paving or flattening the elevations globally.
3. Fixture and wet-route audit per dwelling: measure headroom, clear thresholds and stair widths, require real reachable dry furniture and bathroom approach in both cameras. Label unfinished roles honestly on a per-ID matrix; shared access stays pending until the MCK itself has real floor, furnishings, privacy, door collision, and reachable fixtures.
