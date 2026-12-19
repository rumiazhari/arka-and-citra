"""Bake staggered, walkable shoulders along actual market/civic street frontages.
Each section is authored in the original right of way (not through parcels).
Real facade width, parcel use, corner gaps, structural shoulders, central lane
and storefront door notches are encoded in metres. No terrain imagery needed.
"""
import re,json,math,hashlib
import numpy as np
import shapely as s
from pathlib import Path
from collections import defaultdict,Counter
root=Path(__file__).resolve().parents[1]; district=root/'geography/kelurahan.json';D=json.loads(district.read_bytes())
def pts(v):return np.array(v).reshape((-1,2))
def xy(point):return np.array(point.coords[0])
L=[s.LineString(pts(row[2])) for row in D['roads']]; T=s.STRtree(L)
sur=[l.buffer(r[0]/2+.009,quad_segs=3) for l,r in zip(L,D['roads'])]
def fr(r,t):
    l=L[r];v=xy(l.interpolate(min(l.length,t+.20)))-xy(l.interpolate(max(0,t-.20)));return v/np.linalg.norm(v)
hero=s.LineString([(float(x),float(z)) for x,z in re.findall(r'new\(\s*(-?[\d.]+)f,\s*(-?[\d.]+)f\)',
    (root/'src/PainterlyBenchmark.KALinks.cs').read_text().split('];')[0])])
hubs=[s.Point(pts(h[3])[:2].mean(axis=0)) for h in D['homes'] if h[2]>=14]
focus=s.STRtree(hubs)
housePoly=[s.Polygon(pts(h[3])) for h in D['homes']];houseTree=s.STRtree(housePoly)
# Existing parked carts/motorcycles are active collisions, not decorative pixels.
# Mirror StreetTrade's static admission and fitted collision envelope; never use
# a shuttered or obstructed roadside stand as the official crossing into a deck.
doorpts=[]; fronts=[]
for h in D['homes']:
    pts0=pts(h[3]);edge=pts0[1]-pts0[0];wid=np.linalg.norm(edge);axis=edge/wid;n=np.array([axis[1],-axis[0]])
    pt=pts0[:2].mean(axis=0);doorpts.append(s.Point(pt));fronts.append((pt,axis,n,wid))
doorTree=s.STRtree(doorpts);fitted=[]
for i,(h,(door,axis,n,wid)) in enumerate(zip(D['homes'],fronts)):
    key,_,use=h[:3]
    if not (wid>4.55 and (key%4!=0 or use>0)):continue
    probe=s.Point(door+n*.35)
    roadWidth=max([D['roads'][ri][0] for ri in T.query(probe,predicate='dwithin',distance=8)
                  if L[ri].distance(probe)<D['roads'][ri][0]/2] or [1])
    if roadWidth<4.2:continue
    sign=1 if key%2==0 else -1
    cx=(-sign if use>0 else 1)*(wid*.5-1.06);pos=door+n*.74-axis*cx
    accept=True
    for j in doorTree.query(s.Point(pos),predicate='dwithin',distance=math.sqrt(5)+.002):
        other,_,on,_=fronts[j];d=other+on*.21-pos
        if abs(np.dot(d,n))<.8 and abs(np.dot(d,axis))<1.26:accept=False;break
    if accept:
        fitted.append(s.Polygon([pos+axis*xx+n*zz for xx,zz in [(-1.04,-.55),(1.04,-.55),(1.04,.55),(-1.04,.55)]]))
fixtureTree=s.STRtree(fitted)
all_rows=[]
# Some real roads meet side walls of a house entered from a gang. These
# frontages cannot be classified from door coordinates alone. Their modest
# receiving edge follows the side wall; never label it as a shop entrance.
frontages=[]
for hi,h in enumerate(D['homes']):
    poly=pts(h[3]);frontages.append((hi,0,poly[:2]))
    for ei in range(1,len(poly)):
        side=np.array([poly[ei],poly[(ei+1)%len(poly)]])
        if hero.distance(s.Point(side.mean(axis=0)))<=9:
            frontages.append((hi,ei,side))
for hi,ei,p in frontages:
 h=D['homes'][hi];direct=p[1]-p[0];span=np.linalg.norm(direct);u=direct/span;out=np.array([u[1],-u[0]])
 door=np.mean(p[:2],axis=0);dk=s.Point(door);heroic=hero.distance(dk)<13
 civic=len(focus.query(dk,predicate='dwithin',distance=17))>0
 # Other neighbourhood business frontages are a sparer secondary layer:
 # only real, reasonably broad commercial fronts, not every empty facade.
 if not heroic and not civic and not (h[2] in (1,3,5,9,12,13) and span>4.1):continue
 if span<2.15:continue
 for ri in T.query(dk,predicate='dwithin',distance=7.4):
    r=int(ri);w,asp,_=D['roads'][r];line=L[r]
    if w<3.15 or not asp:continue
    st=line.project(dk);A=xy(line.interpolate(st));v=fr(r,st)
    offset=float(np.linalg.norm(door-A)); n=np.array([v[1],-v[0]])
    sg=1 if np.dot(door-A,n)>=0 else -1;n*=sg
    if offset<w/2-.12 or offset>w/2+(2.05 if ei else 1.07) or np.dot(-n,out)<.78 or abs(np.dot(u,v))<.80:continue
    # Stop before the junction mouth. The turn from the alley must continue
    # into the main road, without laying a raised mass over the side street.
    half=min(4.45 if ei else 3.72,max(1.12,span*.41))
    if st<half+.2 or st+half+.2>line.length:continue
    kind=2 if h[2] in (5,9,12,14) else 1 if h[2] in (1,3,6,8,13,18,20,22) else 0
    if ei:kind=3
    if not heroic and not civic and (h[0]//19)%3:continue
    reach=min(w*.5-1.26, (.52+.095*(span-2))*(1.27 if kind>=1 else 1))
    reach=min(1.34,max(.39,reach))
    # Lead and tail are deliberately different according to shop front and bay
    # orientation. Mouth at the real door becomes a dropped curb, not a stoop.
    flip=(1 if (sg>0)==(h[0]%2==0) else -1)
    stock=(.46 if kind==2 else .63 if kind==1 else .56)
    stations=[(-half,.015,.06),(-half*.77,stock,.68),(-half*.40,.90,1),
              (-min(.66,half*.32),.79,.83),(-min(.42,half*.19),.60,.12),
              (min(.40,half*.18),.65,.12),(min(.72,half*.36),.92,.82),
              (half*.57,1,1),(half*.88,.79,.58),(half,.035,.05)]
    if flip<0:stations=[(-t,z,h0) for t,z,h0 in reversed(stations)]
    # Candidate cross-sections have to admit an actual 0.63 m player between
    # the pavement and adjacent wall. Keep the original .54 coverage probe:
    # widening the dropped door, rather than testing a tip near the asphalt,
    # makes a real cart/person landing. Where this cannot fit, retain the lane.
    accepted_shape=None
    for widen,inset in [(1,0),(1.27,0),(1.48,0),(1.62,.10),(1.6,.19),(1.9,.24)]:
      rows=[];cap=w*.5-1.225-inset
      if cap<.24:continue
      spread=min(cap,reach*widen)
      for v0,d,h0 in stations:
        if .08<h0<.16:d=1.0
        t=st+v0;centre=xy(line.interpolate(t));q=fr(r,t);n0=sg*np.array([q[1],-q[0]])
        outer=centre+n0*(w/2-.023-inset);inner=centre+n0*(w/2-.023-inset-d*spread)
        rows.append([*[round(float(k),4) for k in outer],*[round(float(k),4) for k in inner],h0])
      poly=s.Polygon([row[:2] for row in rows]+[row[2:4] for row in rows[::-1]])
      if not poly.is_valid or poly.area<.60 or poly.difference(sur[r]).area>.003 or poly.distance(line)<1.19:continue
      if poly.distance(hero)<.43:continue
      if any(rid!=r and sur[rid].intersection(poly).area>.045 for rid in T.query(poly,predicate='dwithin',distance=7)):continue
      low=next((z for z in rows if .08<z[4]<.16),None);high=next((z for z in rows if z[4]>.90),None)
      if low is None or high is None:continue
      leads=[];runs=[]
      for rr in [low,high]:
        out0,inn0=np.array(rr[:2]),np.array(rr[2:4]);v=out0-inn0
        lead=inn0-v/np.linalg.norm(v)*.50;target=inn0+.54*v
        leads.append(lead);runs.append(s.LineString([lead,target]))
      runs.append(s.LineString(leads))
      # No sweep through any building, not even the neighbouring corner return.
      guards=s.unary_union(runs).buffer(.315,quad_segs=5)
      if len(houseTree.query(guards,predicate='intersects')):continue
      if len(fixtureTree.query(s.unary_union(runs).buffer(.034,quad_segs=3),predicate='intersects')):continue
      accepted_shape=rows,poly;break
    if accepted_shape is None:continue
    rows,poly=accepted_shape
    all_rows.append((int(heroic),int(civic),poly.area,hi,r,sg,round(st,3),kind,rows,poly,ei));break
# One longitudinal construction per frontage. Keep a clean taper between kits.
accepted=[]; grouped=defaultdict(list)
for row in sorted(all_rows,key=lambda x:(-x[0],-x[1],-x[2],x[3])):
    h,c,_,hi,r,sg,st,kind,rows,poly,ei=row
    if any(poly.distance(other)<.17 for at,other in grouped[(r,sg)] if abs(at-st)<15):continue
    accepted.append([hi,r,sg,st,kind,rows,ei]);grouped[(r,sg)].append((st,poly))
# For reproducible source review, geometry rows store the source stations and
# two rails. Runtime rebuilds the bevel, top, drop kerb, and walking height.
out=root/'geography/kali-anyar-shoulders.json';out.write_text(json.dumps({'version':1,'surveySha256':hashlib.sha256(district.read_bytes()).hexdigest(),'sections':sorted(accepted)},separators=(',',':'))+'\n')
def hits(a,r,lo,hi):return sum(1 for x in a if x[1]==r and lo<=x[3]<=hi)
print('KAV2_SHOULDER_SURVEY sections',len(accepted),'by_kind',Counter(row[4] for row in accepted),'gang',hits(accepted,8,616,667),'pasar',hits(accepted,14,176,226))
