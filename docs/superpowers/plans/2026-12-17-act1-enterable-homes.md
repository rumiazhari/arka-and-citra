# Arka & Citra · Act I: playable riverbank homes

Baseline: exterior source dd920e7; rendered proof f363232. Finish the far-bank exterior pass and re-run the existing full verification before integrating interior source. Use the existing private feature branch; never merge or push main. AEROMI only runs temporary verify/capture checkouts.

## 1. Inventory as an implementation contract
- Keep all 32 core-story entrances and quest beats unchanged. Existing old RB building use and existing 8 open access flags stay stable when authoring.
- Record stable ID, zone, use (home, mixed home/shop, communal wet facility, store, pump, shelter/storage), floors intended for player access, door used, and linked MCK/private wet bay. Buildings past the world boundary are scenery, not playable dwellings.
- 16 RB homes to open: 02, 05, 06, 09, 10, 12, 13, 14, 15, 19, 20, 21, 22, 26, 27, 28. RB25 is MCK, and RB03/18/23 are utility/trade. Review all 33 DI infills, including 22 unsigned domestic candidates; classify explicitly rather than putting beds into shops.
- Inventory all 54 shore annexes by stable Kali IDs. 15 are plausible family footprints, 22 are compact, 17 require remassing or demonstrable dedicated annex use with a parent. A pier flag is not an exemption. Storage lofts are not walkable rooms unless they pass headroom, stair and guard checks.
- Fail coverage if any playable dwelling lacks a working player-accessible furnished room, any room lacks an exit/route, or any proposed household MCK link points to an unreachable facility. Use expected ID sets, not a dynamic count compared with itself.

## 2. Prove three pilots then roll out
- Shore pilot Kali-1-20, then Kali-2-37 on other bank, and a deliberately tiny bay as remass/utility trial. Use one generated layout and exact transform for shell, towpath/guard opening, landing and test targets. Cut only the protected opening. No channel-facing access as sole door. Keep climbing/headroom checks geometric.
- RB pilot RB06 single floor, RB09 stair and upper landing, and narrow RB10 or RB19. Keep surveyed toe, threshold, parcel and grade. Build inside footprint, preserve the S09 escape corridor. Keep rear enclosure non-enterable unless explicitly designed. Don't treat cosmetic doorway as open unless the capsule crosses.
- Factory: separate room shell, solid furnishings, cutaway hides only render nodes, explicit door registration with current E interaction. Keep actual protagonist/capsule dimensions (1.68 m figure, capsule .53 x 1.72 m); prefer approximately .95–1.05m clear doors, 2.05m headroom, 1m clear aisles, 1.15–1.25m turns; mechanically verify. Use real mattress size around .85–.95 by 1.9–2m, low table/fold counter, and paths to each fixture. V toggles camera without changing collision.
- RB25: use surveyed entrance near principal bridge; common wash area, two private squat WC stalls, offset mandi bay with bak/gayung, ventilation and maintained privacy. Test approach from both bridges. Actual shared practice reference: Ellisa et al., Kampung Cikini, doi:10.1080/13639811.2023.2170085. Body-scale sanity reference: https://repository.ubaya.ac.id/3260/. No unsupported claim of capacity or of sanitation discharge.

## 3. Tests and honest evidence
- First add targeted red tests: walk capsule exterior → threshold → fixtures → exit, opening and closing both directions, collision when closed, exit routes under both camera modes, and fail on unsafe guards/width/risers. P03 all existing routes and both bridges must stay green. Check that landings and new mesh don't add a ramp or facade blocker. Do not relax P03 to make new interiors pass.
- Build controlled reusable fixtures before placing them at scale. Link verified QA data to exact candidate SHA. Roll out per inventory zone only after pilots pass. Budget drawcalls, collision objects and headroom; do not model details through blanket density-only scattering.
- Capture actual Godot PNG/JPGs for domestic room, common/sleeping split, narrow/large and MCK, together with in-game walk evidence. No atlas drawing presented as real play. Do not claim 100% access before the ID manifest is verified.
