"""Independent measurements for real wall-backed structures and street turnouts.
Requires Shapely >=2.1 and NumPy. No Godot/private env/Internet dependencies.
"""
import hashlib,json,re
from pathlib import Path
from collections import Counter
import numpy as np
import shapely as s
root=Path(__file__).resolve().parents[1]
district=root/'geography/kelurahan.json';aprfile=root/'geography/kali-anyar-streetworks.json'
D=json.loads(district.read_text());A=json.loads(aprfile.read_text())
E=json.loads((root/'geography/kali-anyar-thresholds.json').read_text())
W=json.loads((root/'geography/kali-anyar-shoulders.json').read_text())
assert E['surveySha256']==W['surveySha256']==hashlib.sha256(district.read_bytes()).hexdigest()
assert E['apronSha256']==hashlib.sha256(aprfile.read_bytes()).hexdigest()
def pairs(a):return np.asarray(a).reshape((-1,2))
Y=[s.Polygon(pairs(v)) for v in D['yards']]
H=[s.Polygon(pairs(v[3])) for v in D['homes']]
R=[s.LineString(pairs(r[2])) for r in D['roads']]
RD=[r.buffer(b[0]/2+.011,quad_segs=3) for r,b in zip(R,D['roads'])]
roads=s.STRtree(RD);houses=s.STRtree(H)
A0={e[0]:e for e in A['aprons']};routes={a[0]:s.LineString(pairs(a[1:])) for a in A['approaches']}
profile=Counter();rws=set();solids=[];kinds=Counter();surfaces=[];active={8:{-1:0,1:0},14:{-1:0,1:0}};minimum=1e6
for yi,house,ei,kind,bx,bz,ax,az,nx,nz,l,d,wx in E['edges']:
    back=np.array([bx,bz]);side=np.array([ax,az]);normal=np.array([nx,nz]);inside=routes[yi].coords[-1]
    assert abs(np.linalg.norm(side)-1)<.0002 and abs(np.dot(side,normal))<.0003
    def P(x,z):return back+side*x+normal*z
    box=s.Polygon([P(-l/2,0),P(l/2,0),P(l/2,d),P(-l/2,d)])
    assert len(roads.query(box,predicate='dwithin',distance=.109))==0
    assert len(houses.query(box,predicate='intersects'))==0
    assert box.difference(Y[yi]).area<.001 and H[house].distance(box)<.233,(yi,'detached')
    assert routes[yi].distance(box)>=.451
    path=s.LineString([inside,P(wx,d+.365)]).buffer(.306,quad_segs=4)
    assert path.intersection(box).area<.0005
    assert path.difference(Y[yi].union(RD[A0[yi][1]]).buffer(.004,quad_segs=2)).area<.0005
    assert not len(houses.query(path,predicate='intersects'))
    if kind!='bangku':
        access=s.LineString([P(wx,d+.365),P(wx,d*.36)]).buffer(.307,quad_segs=5)
        assert not len(houses.query(access,predicate='intersects')),(yi,'backing wall strikes player')
    solids.append(box);profile[kind]+=1;rws.add(A0[yi][3])
assert len(solids)>=60 and set(range(1,10)).issubset(rws) and len(profile)==3
sidx=s.STRtree(solids)
assert all(not any(i!=j and p.intersection(solids[j]).area>.001 for j in sidx.query(p)) for i,p in enumerate(solids))
hero=s.LineString([(float(x),float(z))for x,z in re.findall(r'new\(\s*(-?[\d.]+)f,\s*(-?[\d.]+)f\)',(root/'src/PainterlyBenchmark.KALinks.cs').read_text().split('];')[0])])
for hi,ri,sg,st,kind,rows,ei in W['sections']:
    src=pairs(D['homes'][hi][3]);m=s.Point((src[ei]+src[(ei+1)%len(src)])*.5)
    assert R[ri].distance(m)<D['roads'][ri][0]/2+2.06
    assert abs(R[ri].project(m)-st)<.0015
    assert np.isfinite(rows).all() and len(rows)>=5 and all(0<=p[4]<=1 for p in rows)
    box=s.Polygon([r[:2] for r in rows]+[r[2:4] for r in rows[::-1]])
    assert box.is_valid and box.area>.55 and box.difference(RD[ri]).area<.005
    assert box.distance(hero)>.424
    core=box.distance(R[ri]);minimum=min(minimum,core);assert core>1.185,(hi,ri,core)
    assert not len(houses.query(box,predicate='intersects'))
    if ri==8 and 616<=st<=667 or ri==14 and 176<=st<=226:active[ri][sg]+=1
    low=next(z for z in rows if .08<z[4]<.16);high=next(z for z in rows if z[4]>.9)
    leads=[];runs=[]
    for z in (low,high):
        outer,inner=np.array(z[:2]),np.array(z[2:4])
        u=outer-inner;lead=inner-u/np.linalg.norm(u)*.5
        leads.append(lead);runs.append(s.LineString([lead,inner+u*.54]))
    runs.append(s.LineString(leads))
    assert not len(houses.query(s.unary_union(runs).buffer(.311,quad_segs=5),predicate='intersects')),('body clips house',hi,ri)
    kinds[kind]+=1;surfaces.append(box)
assert min(sum(signs.values()) for signs in active.values())>=8
assert all(all(n>0 for n in signs.values()) for signs in active.values()),active
idx=s.STRtree(surfaces)
assert all(not any(i!=j and p.intersection(surfaces[j]).area>.018 for j in idx.query(p)) for i,p in enumerate(surfaces))
print('KAV2_EDGE_SURVEY_OK','built',dict(profile),'article_figs=3,5,6,8','RW',len(rws-{0}))
print('KAV2_SHOULDER_CHECK_OK','sections',len(surfaces),'area_m2',round(sum(p.area for p in surfaces),1),
      'center_clear_min_m',round(minimum,2),'proof_8_14_sides',active,'public_profiles',dict(kinds))
