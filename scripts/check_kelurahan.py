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
assert all(len(h[3]) in (8,12,16) for h in data['homes'])
assert len(data['courts'])==100
assert len(homes)==len(data['register'])==13510
assert len({h[0] for h in data['homes']})==len(homes)
assert {rw for rw,rt,k,n in data['register'] if k}==set(range(1,10))
assert len({(rw,rt) for rw,rt,k,n in data['register'] if k})==106
assert np.sum(data['register'],axis=0)[2:].tolist()==[10408,31317]
indices,others=geo.STRtree(homes).query(homes,predicate="intersects")
assert (indices==others).all(), "Intersecting terraces"
for n in (4,6,8):
    rings=np.array([h[3] for h in data['homes'] if len(h[3])==2*n]).reshape(-1,n,2)
    edges=np.roll(rings,-1,axis=1)-rings
    assert len(edges) and np.all(np.linalg.norm(edges,axis=-1)>.2)
    unit=edges/np.linalg.norm(edges,axis=-1,keepdims=True)
    assert abs(np.sum(unit*np.roll(unit,1,axis=1),axis=-1)).max()<.0001
    print(f"{len(edges)} tapak dengan {n} sudut siku-siku")
assert sorted(t for _,_,t,_ in data['homes'] if t>=14)==list(range(14,23))
roads=[geo.LineString(np.reshape(r[2],(-1,2))) for r in data['roads']]
kerbs=geo.union_all([r.buffer(w/2,quad_segs=3) for r,(w,_,_) in zip(roads,data['roads'])])
assert not geo.intersects(kerbs.buffer(-.002),homes).any(), "House on a road"
# Use the original kerb lines first, without the extra 18 mm of mesh edging.
used=geo.union_all(homes+yards+[kerbs])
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
