"""Validate optional extended civic pockets against the *actual* packaged survey.

Run with the same Shapely 2 + NumPy dependencies as check_kelurahan.py.
This is isolated geometry validation; --cek-kelurahan exercises actual runtime.
"""
from collections import Counter
from pathlib import Path
import json, re
import numpy as np
import shapely as g

ROOT = Path(__file__).resolve().parents[1]
SITES = ROOT / "src/PainterlyBenchmark.KAV2SocialSites.cs"
assert SITES.exists(), "Kali Anyar has no ward-wide pocket plan"
src = SITES.read_text()
f = r"(-?[\d.]+)f"
seed = r"\[(\d+)\]=new\(new\("+f+","+f+r"\),new\("+f+","+f+r"\),"+f+r",KADensityKind\.(\w+)\), // RW (\d+)"
rows = [(int(k),g.Point(float(x),float(y)),g.Point(float(u),float(v)),float(r),kind,int(rw)) for k,x,y,u,v,r,kind,rw in re.findall(seed,src)]
assert len(rows)==len({q[0] for q in rows})>=36, "missing district-wide pockets"
wards=Counter(q[-1] for q in rows)
assert set(wards)==set(range(1,10)) and min(wards.values())>=4
assert {q[-2] for q in rows}=={"Wash","Produce","Sit","Repair","Read"}
data=json.loads((ROOT/"geography/kelurahan.json").read_text())
L=g.LineString
houses=[g.Polygon(np.reshape(h[3],(-1,2))) for h in data['homes']]
house_tree=g.STRtree(houses)
roads=[];width=[]
for w,_,points in data['roads']:
    v=np.reshape(points,(-1,2))
    for a,b in zip(v,v[1:]):
        if np.linalg.norm(b-a)>.02:roads.append(L([a,b]));width.append(w)
road_tree=g.STRtree(roads)
walk=[L([row[:2],data['walk'][j][:2]]) for i,row in enumerate(data['walk']) for j in row[2:] if j>i]
walk_tree=g.STRtree(walk)
links=(ROOT/'src/PainterlyBenchmark.KALinks.cs').read_text().split('];')[0]
gold=L([(float(x),float(y)) for x,y in re.findall(r'new\(\s*'+f+r',\s*'+f+r'\)',links)])
for k,p,t,r,kind,rw in rows:
    assert .85<=r<=1.72 and 1<p.distance(t)<8,(k,"size/approach")
    yard=g.Polygon(np.reshape(data['yards'][k],(-1,2)))
    assert yard.contains(p) and p.distance(yard.boundary)>=r+.035,(k,"yard")
    approach=L([p,t]);assert p.distance(gold)>r+.48,(k,"joined player route")
    ids=road_tree.query(p.buffer(15))
    assert min(t.distance(roads[i]) for i in ids)<.012,(k,"approach disconnected")
    assert all(p.distance(roads[i])>r+width[i]*.5+.064 for i in ids),(k,"road buffer")
    assert all(p.distance(walk[i])>r+.48 for i in walk_tree.query(p.buffer(9))),(k,"NPC route")
    for i in house_tree.query(approach.buffer(5)):
        h=houses[i];a,b=np.array(h.exterior.coords[:2]);side=b-a;side/=np.linalg.norm(side)
        door=(a+b)*.5;normal=np.array([side[1],-side[0]])
        assert p.distance(h)>r+.045 and approach.distance(h)>.38,(k,"wall")
        assert p.distance(L([door,door+normal*1.5]))>r+.355,(k,"door")
print(f"KAV2 social survey: {len(rows)} checked pockets across {len(wards)} wards; clear yards, roads, doors, walker graph and approach")
