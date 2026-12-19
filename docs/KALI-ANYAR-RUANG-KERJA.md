# Kali Anyar: dari gang ke ruang kerja

The source images are evidence of *how space is used*, not a palette of poverty or a set of textures to copy. The environment, meshes, materials, parcel IDs and characters in the game are original. The synthetic survey is not a database of real addresses or occupants.

| Observation | What changes in play |
|---|---|
| A widening, one continuous wall-side bench and a shared shaded rack in [Kalianyar RW07, Hartanti et al., fig. 3](https://e-journal.trisakti.ac.id/index.php/kearifan/article/download/20983/12744#page=6) (atlas #05–08). | A public pocket opens onto the gang, but the actual footpath continues. A bench has a tile seat one can see under a seated resident, not a floating chair dropped in the middle. The central approach and the secondary activity space are separate. |
| Floors over drains and side-wall storage in [Kalianyar RW07, Prabowo et al., fig. 2](https://e-journal.trisakti.ac.id/index.php/kearifan/article/download/20981/12743#page=4) (#01–04). | A wash recess groups tap, hollow basin, waste elbow and grate; its source has a localized waterline and runoff. Neighbouring aprons do not all become wet. Hanging cloth is pinned at the rail and free at the hem. |
| A home stall in [Jembatan Besi](https://hypeabis.id/kilasfoto/detail/2233) and open shelves in [Taman Sari](https://awazo.com/article/general_store_in_taman_sari.html) (#27–28), **analogues**, not Kalianyar survey points. | Full-width streets support sellers’ work tables, hanging sachets, rice samples or pots; tight doorways use utensil pegs, flat stock or a folded ledge instead. The view can suggest what the family does even without the sign. No item is scaled down to masquerade as a shop that fits. |
| Work is concentrated along a lip or a corner in [Glodok](https://awazo.com/article/local_people_hanging_out_in_th.html) (#33–34); wash/timber details in [Bukit Duri](https://www.insideindonesia.org/archive/articles/down-by-the-riverside-kali-ciliwung) (#43). | A second, low side bay can contain a returnable bottle crate, wheel or basin. The mouth is always free, materials change where hands and water actually touch, and each recess faces its surveyed street. |

## What is and isn't simulated

* Public courts: 45 new placements, five in each of the nine game RWs; twelve of the original twenty landmark spaces are large enough for the same usable reconstruction. Eight particularly small original spaces keep their compact baselines. The overlay does not alter real-world boundaries, quest logic, controls or ownership.
* There are five work/visit functions: stall, bench, washing, repair and reading. They share a consistent circulation model, not a single repeated mesh. Social slots have an **approach point** in the clear and a **render point**, which can be on top of a bench. Pin-height references the actual resident rig. Smaller children can sit with dangling feet.
* At a working tap the water leaves the actual spout, terminates in the basin and causes a ripple there. At an inactive tap the valve sits crosswise and the basin remains still. This is visual animation, not a water-supply, sales, inventory or fluid-dynamics simulation.
* Business parcels choose a full frontage only where a working table fits; a genuinely narrow frontage uses a shallow, wall-hugging arrangement. In both cases doors, the central lane, neighbouring doors and authored approaches take precedence over furnishing. Not every wall is filled.
* Reference photos are linked, never embedded or redistributed as game textures or meshes. Variations do not reproduce someone's personal objects, image, sign, or private floor plan.

## Verification

1. Build/import the .NET project as in the repository instructions. Start with `--kelurahan --cek-kelurahan --first-person --wet --quality=low`. Read `KAV2SOCIAL`, `KAV2FRONTS`, `KAV2NICHES`, `KAV2BENCHES` and the existing `KELURAHAN` report. Frontage numbers in this ordinary smoke test **only** count parcels reached by that run.
2. With the same Shapely + NumPy environment as the original survey validator, run `python scripts/check_kav2_social.py` to verify polygon, road, entry and graph clearances from the packaged layout.
3. Run `python scripts/check_kav2_public_walk.py --godot /path/to/Godot --outdir /tmp/public-proofs` to cover every built public pocket in eight fresh-process batches. This is real player-body sweeps to the station and back; it isn't an AI-generated screenshot or a count of declared sites.
4. The measured seat test independently skins the real resident lower-body vertices and checks the rear contact patch against the seat top. It does not force adults and children to the same hip height. The ordinary 12-stop smoke does not independently certify every private house or every lane in the district.
