"""Check station/crowd wiring; live clearance and motions are exercised by Godot."""
from pathlib import Path

p = Path(__file__).resolve().parents[1] / "src/PainterlyBenchmark.KotaWalk.cs"
s = p.read_text()
assert "TryKAV2Station" in s, "No assigned activity mechanic"
assert "RoomForPerson(slot.P)" in s, "Activity must respect current walkable floor"
assert "KAV2StationReserved(slot)" in s, "Two residents must not share a station"
assert "CanWalk(at)" in s, "Crowd route candidate must not cross valid walls"
assert "CheckKAV2Crowd" in s, "Provide an in-engine station coverage test"
print("KAV2 crowd hooks present; this check is not route evidence")
