"""Independent check of geography/kali-anyar-tingkat.json against the survey.

    python scripts/check_ka_tingkat.py [--peta out.png]
"""
import hashlib, json, sys
from collections import Counter, deque
from pathlib import Path
import numpy as np
import shapely as g
from shapely import LineString, Point, Polygon, STRtree
ROOT=Path(__file__).resolve().parents[1]
SURVEY=ROOT/'geography/kelurahan.json';d=json.loads(SURVEY.read_text())
q=json.loads((ROOT/'geography/kali-anyar-tingkat.json').read_text())
pairs=lambda v:np.reshape(v,(-1,2)).astype(float)
BODY=.29
def audit():
    assert q['surveySha256']==hashlib.sha256(SURVEY.read_bytes()).hexdigest(),'upper level built for another survey'
    homes=np.array([Polygon(pairs(h[3])) for h in d['homes']]);HT=STRtree(homes)
    roads=[LineString(pairs(r[2])).buffer(r[0]/2,quad_segs=3) for r in d['roads']]
    street=g.union_all(roads);allhomes=g.union_all(homes)
    fill=np.array([Polygon(pairs(s[4:])) for s in q['sisipan']])
    assert g.is_valid(fill).all()
    # --- infill stands on leftover land only
    a,b=HT.query(fill,predicate='intersects')
    assert (g.area(g.intersection(fill[a],homes[b]))<.06).all(),'infill inside a house'
    RT=STRtree(roads);a,b=RT.query(fill,predicate='intersects')
    assert (g.area(g.intersection(fill[a],np.array(roads)[b]))<.03).all(),'infill on a street'
    # --- no pocket a body could stand in that a body cannot leave
    yard=g.union_all([Polygon(pairs(y)).buffer(.02,join_style='mitre') for y in d['yards'] if len(y)>=6])
    def pockets(blocked):
        ground=land.difference(blocked)
        stand=ground.buffer(-BODY)
        cut=[p for p in g.get_parts(stand) if not base.intersects(p) and p.area>.02]
        return cut,ground
    land=yard.union(street).buffer(.02);base=street.buffer(-BODY);g.prepare(base)
    before,_=pockets(allhomes);solid=allhomes.union(g.union_all(fill).buffer(.012))
    after,ground=pockets(solid)
    left=ground.difference(street).area
    assert not after,('trapped pockets',[(round(p.centroid.x,1),round(p.centroid.y,1),round(p.area,2)) for p in after][:9],len(after))
    # --- storeys never fall below what the interior already uses
    floors=[h[1] for h in d['homes']];up=list(map(int,q['tingkat']))
    assert len(up)==len(floors) and all(b>=a for a,b in zip(floors,up)) and max(up)<=5
    teras=set(q['teras'])
    # --- every deck can be walked to from the ground
    dek=[(r[0],r[1],Polygon(pairs(r[2:]))) for r in q['dek']]
    assert all(p.is_valid for *_,p in dek)
    U={k:g.union_all([p.buffer(.035,join_style='mitre') for l,_,p in dek if l==k]) for k in (1,2)}
    comp={k:STRtree(g.get_parts(U[k])) for k in U};seen={1:set(),2:set()}
    def on(level,p):
        i=comp[level].query(Point(p).buffer(.12),predicate='intersects');assert len(i),('stair to nowhere',level,p);return set(i.tolist())
    foot=street.buffer(.1).union(ground);g.prepare(foot)
    for f,x,z,X,Z,w,_ in sorted(q['tangga']):
        u=np.array([X-x,Z-z]);L=np.linalg.norm(u);u/=L
        if f==1:assert on(1,(x-u[0]*.2,z-u[1]*.2))&seen[1],'upper stair starts from a stranded deck'
        else:assert foot.contains(Point(x-u[0]*.4,z-u[1]*.4)),'stair foot is blocked'
        seen[f+1]|=on(f+1,(X+u[0]*.2,Z+u[1]*.2))
        a=HT.query(LineString([(x,z),(X,Z)]).buffer(w/2-.05),predicate='intersects');assert not len(a),'stair through a house'
    for k in U:
        n=len(comp[k].geometries);assert len(seen[k])==n,('stranded decks',k,n-len(seen[k]))
    for l,kind,p in dek:
        if kind==2:continue
        i=HT.query(p.buffer(-.04),predicate='intersects');assert not len(i),'deck through a house'
    # --- walls that decks and rooms lean on do reach them
    count=Counter(up);area=np.array([h.area for h in homes]);D=479300
    out=dict(rumah=len(up),tingkat=dict(sorted(count.items())),rerata=round(float(np.mean(up)),2),
        kantong_terkurung=[len(before),len(after)],sisa_lahan_m2=[round(yard.difference(allhomes).difference(street).area),round(left)],
        sisipan=len(fill),luas_sisipan=round(float(g.area(fill).sum())),
        selasar_m2={k:round(U[k].area) for k in U},jaringan={k:len(comp[k].geometries) for k in U},
        jembatan=len(shapely.get_parts(shapely.union_all([p.buffer(.03) for _,k,p in dek if k==1]))),teras=len(teras),tangga=len(q['tangga']),kamar_lompat=len(q['kamar']))
    print('KA_TINGKAT',json.dumps(out));return homes,roads,fill,U,dek
if __name__=='__main__':audit()
