# AnC · Act I kampung

![Entrance map](qa/anc/entrances.svg)

## A walk through the neighbourhood

Start at Jalan and head downhill. The upper row has a welding shop, grocery and small homes. Look for the two-tone posts beside the slopes. A strip of old tiles picks out the lip of each descent. The middle terrace includes a barber, a tailor and neighbourhood kiosks. On the lower level, walk past the laundry and the water refill counter toward the river.

The western service crossing has a strapped water main, a flood staff and a sign asking riders to dismount. The eastern crossing has a roof over the approach. Both approaches remain connected to the opposite bank. Follow the far lane to the washing court. Return by either crossing.

## What the register counts

The [live inventory](qa/anc/act1-inventory.csv) records 147 sites. The original district contributes 32. Its coordinates come from the established survey. The other 115 use the realised thresholds or slider positions in metres. Numbers on the map match the last two digits of each ID. A dot marks a doorway or closed frontage. The map omits individual interior partitions.

| Group | Sites | Accessible main interiors |
| --- | ---: | ---: |
| River plots | 28 | 25 |
| Infill residences | 22 | 22 |
| Infill businesses | 11 | 11 |
| Near bank | 27 | 27 |
| Far bank | 27 | 27 |
| Extension total | 115 | 112 |

Three original utility structures remain secured. RB-03 stores carts, RB-18 houses isolated pumping equipment and RB-23 has a failed shutter over a disused boat store. There is no additional playable level in the storage lofts. Service volumes and shuttered side bays, including the adjacent DI-23 unit, do not count as separate accessible rooms. DI-21 has a connected bamboo kitchen. Compact rooms use multipurpose work surfaces and the district includes shared washing facilities.

The domestic arrangements use sewing supplies, tea sets, parcel wrapping, notebooks, refill jars and meal preparation to distinguish households. They establish environmental detail without assigning new story characters. Sinks, merchandise, gauges and utility pipes are scenery. The visual clock advances material wear across the extension. A local water reading is required for a simulated flood mark. The original hydraulic network does not supply independent cells to every new address.

## Reproduce the survey

Use Godot 4.8 stable .NET and the pinned SDK. Run the commands from the repository root with the console executable in the PowerShell variable `$Godot`.

```powershell
pwsh -File scripts/verify.ps1 -Godot $Godot
$env:ARKA_REVIEW_DIR = (Resolve-Path docs/qa/anc).Path
& $Godot --headless --fixed-fps 60 --quit-after 2400 -- --p03-test --anc-inventory
python scripts/map_act1.py
```

The kampung smoke test exercises the new slider sweep, closure, reopening, capsule clearance, camera cutaways, routes to beds or service stations and work surfaces, and the return trip to the lane. It checks the original 57 bedroom and washroom approaches, both crossings, the exposure field and the extension weathering clock. It does not prove clearance at every arbitrary point.
