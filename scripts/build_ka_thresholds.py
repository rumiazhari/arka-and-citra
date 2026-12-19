"""Fit useful built-in street edges into real setback polygons, not occupied alleys.
Input is fictional kelurahan GIS. Coordinates in metres. No photos are textures.
Usage: python scripts/build_ka_thresholds.py then scripts/check_ka_thresholds.py.
Shapely >=2.1, NumPy. Read the source guide under docs before moving a style.
"""
import hashlib,json,math
from pathlib import Path
from collections import Counter
import numpy as np
import shapely as s
ROOT=Path(__file__).resolve().parents[1];district=ROOT/'geography/kelurahan.json'
ff=ROOT/'geography/kali-anyar-streetworks.json';D=json.loads(district.read_bytes());A=json.loads(ff.read_bytes())
def arr(v): return np.asarray(v).reshape((-1,2))
Y=[s.Polygon(arr(v))for v in D['yards']];H=[s.Polygon(arr(row[3])) for row in D['homes']]; houses=s.STRtree(H)
R=[s.LineString(arr(r[2])) for r in D['roads']];rpad=[ls.buffer(row[0]/2,quad_segs=4) for ls,row in zip(R,D['roads'])];lanes=s.STRtree(rpad)
# Keep all existing doors usable incl. an open front panel + normal player radius.
doors=[]; flines=[]
for row in D['homes']:
    p=arr(row[3]);e=p[1]-p[0];e=e/np.linalg.norm(e);n=np.array([e[1],-e[0]])
    door=np.mean(p[:2],axis=0);doors.append(s.LineString([door-n*.14,door+n*1.57]))
    flines.append(s.LineString([p[0]+n*.38,p[1]+n*.38]))
dTree=s.STRtree(doors)
walk=[];nodes=D['walk']
for i,(x,z,*edges) in enumerate(nodes):
    for j in edges:
        if j>i:walk.append(s.LineString([(x,z),nodes[j][:2]]))
gTree=s.STRtree(walk)
apr={a[0]:a for a in A['aprons']}; approach={v[0]:s.LineString(arr(v[1:])) for v in A['approaches']}
nearTown=s.STRtree([v for v in approach.values()])
wings={x[0]:x[1] for x in A['foci']};out=[]
for yi,rec in apr.items():
    _,r,hi,rw,rt,finish,flat=rec; y=Y[yi];target=approach[yi];rp=R[r];w,asphalt,_=D['roads'][r]
    if y.area<2.15:continue
    centre=target.coords[-1]
    best=None
    for h in houses.query(y,predicate='dwithin',distance=.43):
        p=arr(D['homes'][h][3]); sidehouse=s.Point(H[h].representative_point().coords[0]);use=D['homes'][h][2]
        for ei,(a,b) in enumerate(zip(p,np.roll(p,-1,axis=0))):
            ln=flines[h] if ei==0 else s.LineString([a,b])
            if y.distance(ln)>.47:continue
            k=b-a; length=np.linalg.norm(k);t=k/length;n=np.array([t[1],-t[0]])
            if np.dot(n,np.array(sidehouse.coords[0])-(a+b)/2)>0:n=-n
            # First edge is the entrance: front shelf not within the clear
            # 1.57 m entrance sweep, street vendors' fixtures or door mouth.
            # A parcel's side wall is preferred if the pavement is close.
            # Small foreground cul-de-sacs need finer along-wall sampling: a 15 cm
            # shift can decide whether the capsule clears a utility panel.
            pinched=yi in (15316,10806,6144,858,7090)
            for m in np.linspace(.09,.91,24 if pinched else 8 if yi in wings else 6):
                forms=[('bangku',2.12,.48),('ambang',1.44,.65),('papan',1.23,.64)]
                if yi in wings:forms += [('bangku',1.52,.42),('ambang',1.08,.62),('papan',1.00,.62)]
                forms=[(*v,None) for v in forms]
                if pinched:
                    # A slight masonry reveal or a board spanning a sheltered
                    # drain can fit where a larger connected forecourt cannot.
                    # Physical position is changed, NOT the 0.309m sweep.
                    fs=[('ambang',1.00,.48),('papan',1.05,.48),('ambang',.91,.47),('papan',.95,.47)]
                    for nx in [.145,.17,.195,.215]:forms += [(*v,nx) for v in fs]
                for kind,l,dep,manual_gap in forms:
                    if kind=='bangku' and w>5 and not yi in wings:continue
                    if kind=='papan' and not (yi in wings or rp.distance(sidehouse)<6.5):continue
                    anchor=a+k*m
                    if length*.5<l*.54:continue
                    near=manual_gap if manual_gap is not None else ((.10 if kind=='bangku' else .13) if ei else .20)
                    # P is the back centre. Extending toward a HOME (rather than
                    # outward) fails the yard inclusion checker below.
                    back=anchor+n*near
                    poly=s.Polygon([back-t*l/2,back+t*l/2,back+t*l/2+n*dep,back-t*l/2+n*dep])
                    if not y.buffer(.0005,quad_segs=2).covers(poly) or not H[h].distance(poly)<.23:continue
                    if poly.distance(target)<.46 or poly.distance(s.Point(centre))<.58:continue
                    if len(gTree.query(poly,predicate='dwithin',distance=.51)) or len(dTree.query(poly,predicate='dwithin',distance=.53)):continue
                    if len(lanes.query(poly,predicate='dwithin',distance=.135)):continue
                    if len(nearTown.query(poly,predicate='dwithin',distance=.455)):continue
                    # Keep a usable edge BELOW 3.9 m from the interior of the
                    # apron; not a distant shelf at the back of a big garden.
                    d=poly.distance(s.Point(centre))
                    if d>3.90:continue
                    ok_x=None; field=y.union(rpad[r]).buffer(.004,quad_segs=2)
                    for walk_x in [0,-l*.21,l*.21,-l*.32,l*.32]:
                        stand=back+t*walk_x+n*(dep+.365)
                        access=s.LineString([centre,stand]).buffer(.307,quad_segs=4)
                        if access.difference(field).area>.0003:continue
                        if len(houses.query(access,predicate='intersects')) or access.intersection(poly).area>.0003:continue
                        if kind!='bangku':
                            # The backing wall is solid. Front half of shallow
                            # utility toes and broader landings must actually
                            # admit the full player capsule, not a point probe.
                            top=back+t*walk_x+n*(dep*.36)
                            onto=s.LineString([stand,top]).buffer(.309,quad_segs=5)
                            if len(houses.query(onto,predicate='intersects')):continue
                        ok_x=walk_x;break
                    if ok_x is None:continue
                    # The grade is copied exactly from the district (max 2.3%
                    # cross-bank profile). Do not invent an abrupt escarpment.
                    def grade(v):
                        idx=min(169,max(0,int(v[1]/5)))
                        off=D['bank'][idx]+(D['bank'][idx+1]-D['bank'][idx])*min(1,max(0,v[1]/5-idx))
                        return -5.6+max(0,min(5.6,(v[0]-off-9)*.023))
                    slope=abs(grade(back+n*dep)-grade(back))/dep

                    # Prefer wall-backed seats along shaded, non-commercial narrow
                    # domestic streets; utility timber runs by service fronts; low
                    # slip-resistant steps & landings on open/market frontages.
                    homeish=use==0 or use in (2,4,10);service=use in (1,3,5,7,8,11,12,14)
                    score={'bangku':1.8 if homeish and w<2.9 else .2,
                           'papan':2.0 if service and w<3.5 else .05,
                           'ambang':1.52 if asphalt or use>=14 or slope>.018 else .38}[kind]
                    score+=.18*l+.58*(not ei)+.25*(y.area>7)-.12*d-.31*abs(m-.5)
                    if best is None or score>best[0]:
                        best=(score,[yi,int(h),ei,kind,*[round(float(c),5) for v in [back,t,n] for c in v],l,dep,round(ok_x,4)])
    if best:out.append(best[1])
spec={'version':1,'surveySha256':hashlib.sha256(district.read_bytes()).hexdigest(),'apronSha256':hashlib.sha256(ff.read_bytes()).hexdigest(),'edges':out}
f=ROOT/'geography/kali-anyar-thresholds.json';f.write_text(json.dumps(spec,separators=(',',':'))+'\n')
print('KAV2_EDGE_SURVEY',len(out),Counter(v[3] for v in out),'focus',sum(v[0] in wings for v in out),'rw',len({apr[v[0]][3] for v in out}))
