"""Validate the exported Kali Anyar survey, including millimetre rounding."""
import json
from pathlib import Path
import numpy as np
import shapely as geo

data=json.loads((Path(__file__).resolve().parents[1]/'geography/kelurahan.json').read_text())
bank=data['bank']
east=data['east']
district=geo.Polygon([(east,0),(east,850)]+[(x,5*j) for j,x in reversed(list(enumerate(bank)))])
assert abs(district.area-478300)<1
homes=[geo.Polygon(np.reshape(h[3],(-1,2))) for h in data['homes']]
yards=[geo.Polygon(np.reshape(y,(-1,2))) for y in data['yards']]
assert geo.is_valid(homes+yards).all()
assert len(homes)==len(data['register'])
assert sorted(t for _,_,t,_ in data['homes'] if t>=14)==list(range(14,23))
roads=[geo.LineString(np.reshape(r[2],(-1,2))) for r in data['roads']]
# Use the original kerb lines first, without the extra 18 mm of mesh edging.
used=geo.union_all(homes+yards+[r.buffer(w/2,quad_segs=3) for r,(w,_,_) in zip(roads,data['roads'])])
gaps=geo.get_parts(district.difference(used))
largest=max(geo.area(gaps),default=0)
assert largest<.05, f'Unallocated plot of {largest:.3f} m²'
# No patch of land wider than a narrow joint may be left untreated.
assert not any(not gap.buffer(-.01).is_empty for gap in gaps if gap.area>.0003)
print(f'{len(homes)} bangunan, {len(yards)} pekarangan, celah terbesar {largest:.4f} m²')

walk=data['walk']
visited=set()
queue=[0]
while queue:
    i=queue.pop()
    if i in visited:continue
    visited.add(i)
    for j in walk[i][2:]:
        assert i in walk[j][2:] and walk[i][:2]!=walk[j][:2]
        if j not in visited:queue.append(j)
assert len(visited)==len(walk)
for z in [224,601]:
    x=np.interp(z,np.arange(len(bank))*5,bank)
    assert any(abs(y-z)<.01 and a<x-24 and any(walk[j][0]>x for j in exits)
               for a,y,*exits in walk)
print(f'{len(walk)} titik terhubung, {len(data["courts"])} gang buntu, 2 jembatan')
