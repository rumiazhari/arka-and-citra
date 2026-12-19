"""Independent coverage, geometry and provenance checks for playable street works (Shapely >= 2.0)."""
import json, hashlib, math
from pathlib import Path
from collections import Counter
import shapely as s
ROOT=Path(__file__).resolve().parents[1]
survey=ROOT/'geography/kelurahan.json'
data=json.loads(survey.read_text())
spec=json.loads((ROOT/'geography/kali-anyar-streetworks.json').read_text())
assert spec['version']==1 and hashlib.sha256(survey.read_bytes()).hexdigest()==spec['surveySha256']
def ring(v): return list(zip(v[::2],v[1::2]))
roads=[s.LineString(ring(v)) for _,_,v in data['roads']]
homes=[s.Polygon(ring(h[3])) for h in data['homes']]
bt=s.STRtree(homes)
yards=[s.Polygon(ring(v)) for v in data['yards']]
seen=set();pairs=set();areas=Counter(); total=0
approach={v[0]:v[1:] for v in spec['approaches']}
foci={v[0]:(v[1],s.Polygon(ring(v[2]))) for v in spec['foci']}
assert len(approach)==len(spec['aprons'])
assert len([r for r,g in foci.values() if r.startswith('rute-')])>=5
assert len([r for r,g in foci.values() if r.startswith('fasilitas-')])>=7
for p in spec['aprons']:
    yi,r,house,rw,rt,profile=p[:6]; assert yi not in seen;seen.add(yi)
    b=data['register'][house];assert (rw,rt)==tuple(b[:2]) and rw in range(10)
    if rw:pairs.add((rw,rt))
    else:assert yi in foci and foci[yi][0].startswith('jembatan-'), ('RW0 is a separately labelled crossing',yi)
    centre=yards[yi].representative_point()
    nearest=int(bt.nearest(centre))
    assert abs(centre.distance(homes[house])-centre.distance(homes[nearest]))<.001,('not the nearest real parcel',yi)
    areas[profile]+=1
    geom=s.Polygon(ring(p[6]))
    assert geom.is_valid and geom.area>.40 and geom.area<16 and geom.difference(yards[yi]).area<.006, (yi,geom.area)
    rh=bt.query(geom); assert all(geom.intersection(homes[h]).area<.001 for h in rh), yi
    w,asp,_=data['roads'][r];assert not asp or yi in foci
    a=approach[yi];q=s.Point(*a[:2]);c=s.Point(*a[2:]); assert q.distance(roads[r])<.001
    assert geom.covers(c.buffer(.30,quad_segs=6))
    sweep=s.LineString([q,c]).buffer(.314,quad_segs=5)
    road=roads[r].buffer(w/2+.018,quad_segs=3)
    assert sweep.difference(geom.union(road)).area<.0006, ('false frontage',yi)
    if yi in foci:
        tag,wing=foci[yi]
        assert wing.is_valid and wing.area>.14 and wing.difference(road).area<.001
        assert geom.distance(wing)<.051 and wing.distance(roads[r])>w*.5-.62,(tag,yi)
    # Do not pave a floating island or cover the longitudinal walking spine.
    assert abs(geom.distance(roads[r])-w/2)<.06,(yi,w,geom.distance(roads[r]))
    assert geom.distance(roads[r])>.42
    total+=geom.area
assert len(pairs)==106,(len(pairs),'RT distribution')
assert set(areas)=={0,1,2} and min(areas.values())>=8
assert len(seen)>=len(pairs)
segs={r for r,z,d in spec['washInlets']}
assert len(segs)>=3
for r,along,side in spec['washInlets']:
    assert 0<=r<len(roads) and data['roads'][r][1]==0 and 0<=along<=roads[r].length and side in (-1,1)
print(f'KAV2_STREETS_SURVEY aprons={len(seen)} area_m2={total:.1f} rt={len(pairs)} rw={len({v[0] for v in pairs})} finishes={dict(areas)} washInlets={len(spec["washInlets"])} heroFaces={len(foci)} body_sweeps={len(approach)}.')
