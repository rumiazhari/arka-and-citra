"""Bake shallow, street-facing court aprons from the *fictional* registered lots.

The road buffer already reserves walking space. Extend pavement into an actual
adjacent yard, not into houses. All units metres. Re-run with survey changes:
python scripts/build_ka_streetworks.py && python scripts/check_ka_streetworks.py
Source observations: Kalianyar RW07 atlas 03 (covered drain),05 (passing
pocket),06/08 (shaded edges); analogy 27–34 (warung/courtyard work edge).
"""
import json, hashlib, math
from collections import defaultdict,Counter
from pathlib import Path
import shapely as s
import numpy as np
ROOT=Path(__file__).resolve().parents[1]; path=ROOT/'geography/kelurahan.json'
d=json.loads(path.read_text()); seed=hashlib.sha256(path.read_bytes()).hexdigest()
def coords(v):return list(zip(v[::2],v[1::2]))
roads=[s.LineString(coords(v)) for _,_,v in d['roads']]
road_ids=[j for j,r in enumerate(d['roads']) if not r[1]]
rtree=s.STRtree([roads[j] for j in road_ids]); yards=[s.Polygon(coords(v)) for v in d['yards']]
home_ids=[j for j,r in enumerate(d['register']) if r[0]>0 and r[3]>0]
htree=s.STRtree([s.Polygon(coords(d['homes'][j][3])) for j in home_ids])
def frame(r,x):
    ln=roads[r];a=np.asarray(ln.interpolate(max(0,x-.18)).coords[0]);b=np.asarray(ln.interpolate(min(ln.length,x+.18)).coords[0])
    return (b-a)/np.linalg.norm(b-a)
candidates=defaultdict(list)
for yi,y in enumerate(yards):
    if y.area<.91:continue
    anchor=y.representative_point()
    nearest=rtree.query(y,predicate='dwithin',distance=2.0)
    if not len(nearest):continue
    home=home_ids[int(htree.nearest(anchor))];rw,rt=d['register'][home][:2]
    sides=[(abs(roads[r].distance(y)-d['roads'][r][0]/2),r) for r in (road_ids[int(x)] for x in nearest)]
    for contact,r in sorted(sides)[:3]:
        if contact>.043:continue
        road=roads[r]; w=d['roads'][r][0]; station=road.project(anchor)
        if station<.18 or station>road.length-.18:continue
        foot=np.asarray(road.interpolate(station).coords[0]);along=frame(r,station)
        normal=np.array([along[1],-along[0]])
        if np.dot(normal,np.asarray(anchor.coords[0])-foot)<0:normal=-normal
        # Off-centre wing retreats on one side; this is not a symmetrical patio
        # stamp. Polygon clipping below follows the site's actual boundary.
        lip=foot+(w/2-.045)*normal
        width=1.95+.20*((yi*7+r)%13);depth=1.28+.16*((yi*5+r)%10)
        def P(x,z):return lip+along*x+normal*z
        apron=s.Polygon([P(-.57*width,0),P(.43*width,0),P(.31*width,depth*.70),
                        P(.04*width,depth),P(-.42*width,depth*.77)])
        g=y.intersection(apron)
        parts=[q for q in s.get_parts(g) if q.geom_type=='Polygon' and len(q.interiors)==0 and q.area>.58 and abs(q.distance(road)-w/2)<.051]
        if not parts:continue
        g=max(parts,key=lambda q:q.area)
        if g.area>15.8:continue
        flat=[round(z,4) for xy in g.exterior.coords[:-1] for z in xy]
        # Remove quantised slivers (would be shown as upside-down triangles).
        gg=s.Polygon(coords(flat))
        if not gg.is_valid or gg.area<=.58 or gg.symmetric_difference(g).area>.003:continue
        huse=d['homes'][home][2]
        style=1 if huse in (1,3,5,6,7,8,11,12,13,14) else (yi*7+r)%3
        candidates[(rw,rt)].append((min(4,g.area)-.3*contact,yi,r,home,rw,rt,style,flat,anchor))
        break
pairs={(a,b) for a,b,*_ in d['register'] if a}
missing=pairs-set(candidates); assert not missing,('RT with no geometrically contiguous yard',missing)
aprons=[]
for pair,items in sorted(candidates.items()):
    selected=[]
    for row in sorted(items,key=lambda v:(-v[0],v[1])):
        if all(row[-1].distance(o[-1])>15 for o in selected):selected.append(row)
        if len(selected)==2:break
    aprons.extend(list(row[1:-1]) for row in selected)
# True tap/receiving sites are registered in-game at runtime too. These anchors
# give us baked continuity tests against the baseline. Not every yard is wet.
wash=[]
for x,z in [(-117.405,534.849),(-197.664,215.895),(-343.239,607.231),(-378.661,607.053)]:
 p=s.Point(x,z);r=road_ids[int(rtree.nearest(p))];st=roads[r].project(p)
 t=frame(r,st);n=np.array([t[1],-t[0]]);sg=1 if np.dot(n,np.asarray(p.coords[0])-np.asarray(roads[r].interpolate(st).coords[0]))>=0 else -1
 wash.append([r,round(st,4),sg])
spec={'version':1,'surveySha256':seed,'aprons':aprons,'washInlets':wash}
out=ROOT/'geography/kali-anyar-streetworks.json'
out.write_text(json.dumps(spec,separators=(',',':'))+'\n')
print(f'baked {len(aprons)} aprons / {len(pairs)} RT; {out.stat().st_size} bytes')
