"""Bake shallow, street-facing court aprons from the *fictional* registered lots.

The road buffer already reserves walking space. Extend pavement into an actual
adjacent yard, not into houses. All units metres. Re-run with survey changes:
python scripts/build_ka_streetworks.py && python scripts/check_ka_streetworks.py
Source observations: Kalianyar RW07 atlas 03 (covered drain),05 (passing
pocket),06/08 (shaded edges); analogy 27–34 (warung/courtyard work edge).
"""
import json, hashlib, re, os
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
home_ids=list(range(len(d['homes']))) # include true unregistered west-bank homes; never borrow a distant eastern RT
htree=s.STRtree([s.Polygon(coords(d['homes'][j][3])) for j in home_ids])
def frame(r,x):
    ln=roads[r];a=np.asarray(ln.interpolate(max(0,x-.18)).coords[0]);b=np.asarray(ln.interpolate(min(ln.length,x+.18)).coords[0])
    return (b-a)/np.linalg.norm(b-a)
# Visual and navigable anchors separate from the even two-per-RT layer.
# Base geometry remains the original surveyed parcels, not copied coordinates from a photo.
hero=s.LineString([(float(x),float(z)) for x,z in re.findall(r'new\(\s*(-?[\d.]+)f,\s*(-?[\d.]+)f\)',
    (ROOT/'src/PainterlyBenchmark.KALinks.cs').read_text().split('];')[0])])
hubs={'rute-'+str(i):hero.interpolate(i/8,normalized=True) for i in range(9)}
for h in d['homes']:
    if 14<=h[2]<=22:
        q=np.array(coords(h[3])[:2]);fac=q.mean(axis=0)
        hubs['fasilitas-'+str(h[2])]=s.Point(*fac)
# Include actual edge walks on either side of BOTH bridgeheads. They sit far
# from the market route, so an even grid alone makes these scenes look generic.
for zz in (224,601):
    j=int(zz//5); bx=d['bank'][j]+(d['bank'][j+1]-d['bank'][j])*(zz/5-j)
    for off,k in [(-28,'barat'),(3,'timur')]:hubs['jembatan-'+str(zz)+'-'+k]=s.Point(bx+off,zz)
alltree=s.STRtree(roads)
candidates=defaultdict(list);hub_candidates=defaultdict(list); entries={};wings={}
pavement={}
# Dedicated furnished social rooms have authored seating/wash colliders. Never
# stamp a second passing pocket over their furniture, even when a bare polygon
# geometry test passes. Select other real yards so both types stay playable.
def reserved(path):
    return set(map(int,re.findall(r'\[(\d+)\]\s*=\s*new\(new\(',path.read_text()))) if path.is_file() else set()
social=Path(os.getenv('KA_SOCIAL_SURVEY',ROOT/'src/PainterlyBenchmark.KAV2SocialSites.cs'))
claimed=reserved(ROOT/'src/PainterlyBenchmark.KADensity.cs')|reserved(social)|{861} # goods transfer at the northern crossing
for yi,y in enumerate(yards):
    if y.area<.91 or yi in claimed:continue
    anchor=y.representative_point()
    close_hubs=[name for name,hp in hubs.items() if hp.distance(y)<=15.5]
    if close_hubs:
        potential={int(i) for i in alltree.query(y,predicate='dwithin',distance=7.0)}
    else:
        potential={road_ids[int(i)] for i in rtree.query(y,predicate='dwithin',distance=2.0)}
    if not potential:continue
    home=home_ids[int(htree.nearest(anchor))];rw,rt=d['register'][home][:2]
    sides=[(abs(roads[r].distance(y)-d['roads'][r][0]/2),r) for r in potential]
    assigned=False
    for contact,r in sorted(sides)[:4]:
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
        centre=s.Point(s.maximum_inscribed_circle(gg,tolerance=.045).coords[0])
        base=road.interpolate(road.project(centre))
        if r not in pavement:pavement[r]=road.buffer(w/2+.016,quad_segs=3)
        # A 0.63 m swept disk must reach a standing point inside the widened court
        # in a straight approach. A pavement that touches only at a point fails.
        sweep=s.LineString([base,centre]).buffer(.315,quad_segs=5)
        if sweep.difference(gg.union(pavement[r])).area>.0004:continue
        if not gg.covers(centre.buffer(.302,quad_segs=6)):continue
        entry=[round(k,4) for pt in [base,centre] for k in pt.coords[0]]
        entries[(yi,r)]=entry
        huse=d['homes'][home][2]
        style=1 if huse in (1,3,5,6,7,8,11,12,13,14) else (yi*7+r)%3
        candidate=(min(4,g.area)-.3*contact,yi,r,home,rw,rt,style,flat,anchor)
        if rw>0 and not d['roads'][r][1] and not assigned:
            candidates[(rw,rt)].append(candidate);assigned=True
        if close_hubs:
            for tag in close_hubs:hub_candidates[tag].append(candidate)
            # Construct a tapered receiving apron *inside* the existing hard road
            # shoulder, connected to the clipped yard frontage. Never covers the
            # lane centre. A worn heel or grate can face this pocket in the build.
            contactline=gg.boundary.intersection(road.buffer(w/2+.036,quad_segs=3))
            if not contactline.is_empty:
                mid=contactline.centroid
                station2=road.project(mid); foot2=np.asarray(road.interpolate(station2).coords[0])
                v=frame(r,station2); n2=np.array([v[1],-v[0]])
                if np.dot(n2,np.asarray(anchor.coords[0])-foot2)<0:n2=-n2
                span=min(1.61,max(.44,.40*contactline.length));reach=min(.58,max(.24,w*.145))
                def Q(x,z):return foot2+v*x+n2*(w/2+z)
                # clip the small bridge between the two surfaces to the actual
                # road buffer. This never pretends a narrow unused strip is a yard.
                fan=s.Polygon([Q(-span,.015),Q(span*.83,.015),Q(span*.57,-reach*.65),Q(-span*.63,-reach)])
                fan=fan.intersection(pavement[r])
                if fan.geom_type=='Polygon' and fan.area>.16 and gg.distance(fan)<.051:
                    wings[(yi,r)]=[round(c,4) for p2 in fan.exterior.coords[:-1] for c in p2]
        if assigned and not close_hubs:break
pairs={(a,b) for a,b,*_ in d['register'] if a}
missing=pairs-set(candidates); assert not missing,('RT with no geometrically contiguous yard',missing)
aprons=[]
for pair,items in sorted(candidates.items()):
    selected=[]
    for row in sorted(items,key=lambda v:(-v[0],v[1])):
        if all(row[-1].distance(o[-1])>15 for o in selected):selected.append(row)
        if len(selected)==2:break
    aprons.extend(list(row[1:-1]) for row in selected)
used={a[0] for a in aprons}; foci=[]
for tag,point in hubs.items():
    ranked=sorted(hub_candidates[tag],key=lambda a:(point.distance(a[-1])-.23*a[0],a[1],a[2]))
    for row in ranked:
        yi,r=row[1:3]
        if yi in used or (yi,r) not in wings:continue
        if tag.startswith('rute-') and hero.distance(row[-1])>6.5:continue
        aprons.append(list(row[1:-1]));used.add(yi);foci.append([yi,tag,wings[(yi,r)]])
        break
# A few genuinely roomy roadside shoulders along the main spine, selected by
# original yard size, not repeating objects every N metres. Several of the
# larger civic/market corners can support a real seat or workboard later.
for tag in ('rute-0','rute-2','rute-4','rute-6','rute-8'):
    hp=hubs[tag]; candidates2=hub_candidates[tag]
    for rank in range(2):
        def score(a):
            key=a[1]; pp=a[-1]
            proximity=hp.distance(pp)
            wallscore=min(20,yards[key].area)
            return proximity-.58*wallscore-.34*a[0],a[1]
        for row in sorted(candidates2,key=score):
            yi,r=row[1:3]
            if yi in used or (yi,r) not in wings or yards[yi].area<6.8 or hero.distance(row[-1])>11.0:continue
            # Pose points must be distinctive; do not add adjacent splits of a
            # single frontage receiving apron at a sharp bend in the road.
            if any(yards[j].representative_point().distance(row[-1])<4.1 for j,_,_ in foci):continue
            aprons.append(list(row[1:-1]));used.add(yi);foci.append([yi,'tepi-'+tag+'-'+str(rank),wings[(yi,r)]])
            break
assert len([g for g in foci if g[1].startswith('rute-')])>=5, foci
assert len([g for g in foci if g[1].startswith('fasilitas-')])>=7, foci
# True tap/receiving sites are registered in-game at runtime too. These anchors
# give us baked continuity tests against the baseline. Not every yard is wet.
wash=[]
for x,z in [(-117.405,534.849),(-197.664,215.895),(-343.239,607.231),(-378.661,607.053)]:
 p=s.Point(x,z);r=road_ids[int(rtree.nearest(p))];st=roads[r].project(p)
 t=frame(r,st);n=np.array([t[1],-t[0]]);sg=1 if np.dot(n,np.asarray(p.coords[0])-np.asarray(roads[r].interpolate(st).coords[0]))>=0 else -1
 wash.append([r,round(st,4),sg])
spec={'version':1,'surveySha256':seed,'aprons':aprons,'washInlets':wash,'approaches':[[x[0],*entries[tuple(x[:2])]] for x in aprons],'foci':foci}
out=ROOT/'geography/kali-anyar-streetworks.json'
out.write_text(json.dumps(spec,separators=(',',':'))+'\n')
print(f'baked {len(aprons)} aprons / {len(pairs)} RT; {out.stat().st_size} bytes')
