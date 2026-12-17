"""Compile a fictional 47.83 ha Ciliwung neighbourhood. Python 3.12, shapely 2.2, scipy 1.18."""
import json,random,math
from pathlib import Path
import numpy as np
from scipy.interpolate import PchipInterpolator
from shapely import Polygon,LineString,Point,MultiPoint,voronoi_polygons,union_all
from shapely.geometry.polygon import orient
from shapely.ops import nearest_points
from shapely.strtree import STRtree
R=random.Random(1251)
U=R.uniform
root=Path(__file__).resolve().parents[1]
Z=850
bank=PchipInterpolator([0,75,148,229,313,380,453,535,608,705,773,850],[-260,-206,-212,-334,-305,-239,-252,-363,-349,-238,-222,-262])
zz=np.arange(0,Z+1,5)
west=bank(zz)
east=(478300+np.trapezoid(west,zz))/Z
def x(z):return float(np.interp(z,zz,west))
def pos(s,z):return (x(z)*(1-s)+east*s,z)
district=Polygon([(east,0),(east,Z)]+list(zip(west[::-1],zz[::-1])))
fringe=Polygon([(x(z)-25,z) for z in zz]+[(x(z)-75,z) for z in reversed(zz)])
roads=[];lanes=[]
def street(line,w,asphalt):
    if line.length<.5:return
    roads.append((line,w,asphalt))
    lanes.append(line.buffer(w/2,quad_segs=3))
def line(v,w,asp=True):street(LineString(v),w,asp)
def longway(stations,w,asp=True):
    fn=PchipInterpolator(*zip(*stations))
    line([pos(fn(z),z) for z in zz],w,asp)
line([(x(z)+1.38,z) for z in zz],2.85,False)
line([(x(z)-26.6,z) for z in zz],3.3,False)
line([(x(z)-74,z) for z in zz],2.4,False)
for z in [1,Z-1]:line([(x(z)-75,z),(x(z)-25,z)],2,False)
longway([(0,.989),(210,.979),(490,.99),(630,.967),(850,.99)],13)
longway([(0,.66),(90,.63),(225,.74),(335,.695),(411,.59),(543,.71),(680,.69),(850,.5)],6.4)
longway([(0,.28),(146,.36),(287,.248),(350,.28),(420,.25),(540,.39),(620,.35),(718,.145),(850,.22)],4.5)
for z in [2,848]:line([pos(0,z),pos(1,z)],5)
# Market streets bend around older settlements. Continuations stagger at junctions.
for z,w in [(112,4.9),(224,3.6),(353,5.3),(477,6.1),(601,3.8),(715,5.5)]:
    points=[pos(0,z)]
    for i in range(1,15):
        points.append(pos(i/14,z+32*math.sin(i*.39+z)*i/14+U(-8,8)))
    line(points,w)
for z in [224,601]:
    line([(x(z)-75,z),(x(z)-25,z)],3.4)
blocks=district.union(fringe).difference(union_all(lanes))
parcels=[]; gardens=[]
def parts(p):
    if p.is_empty:return
    if p.geom_type=='Polygon':yield p
    elif hasattr(p,'geoms'):
        for q in p.geoms:yield from parts(q)
def lots(p):
    # Frontage Voronoi cells tile the entire block, including wedge ends.
    p=p.simplify(.065)
    L=p.exterior.length
    n=max(2,round(L/U(5.7,8.4)))
    seeds=[p.exterior.interpolate((i+U(.27,.73))*L/n) for i in range(n)]
    cells=voronoi_polygons(MultiPoint(seeds),extend_to=p.envelope,ordered=True)
    for cell,seed in zip(cells.geoms,seeds):
        for q in parts(p.intersection(cell)):
            if q.area<6 or q.minimum_rotated_rectangle.area>2.6*q.area or q.distance(seed)>.04:
                gardens.append(q);continue
            parcels.append((q,seed))
def divide(p,depth=0):
    if p.area<32:gardens.append(p);return
    rec=list(p.minimum_rotated_rectangle.exterior.coords)
    a,b,c=map(np.array,rec[:3])
    u=b-a;v=c-b
    if np.linalg.norm(u)<np.linalg.norm(v):u,v=v,u
    L,D=map(np.linalg.norm,(u,v))
    if depth>12 or (D<U(15,24) and L<U(47,102)) or p.area<265:
        lots(p);return
    mid=np.array(p.centroid.coords[0])
    for j in range(8):
        axis=u/L;side=v/D
        if D<27 and L>48 or D<37 and j>2:axis,side=side,axis
        shift=U(-.145,.145)*(D if axis is not side and abs(axis@(u/L))>.9 else L)
        m=mid+side*shift
        angle=U(-.23,.23)
        q=LineString([m+t*axis+side*(t*angle+U(-2.7,2.7)) for t in [-1300,*range(-300,301,R.randint(13,29)),1300]])
        cuts=[s for s in getattr(p.intersection(q),'geoms',[p.intersection(q)]) if s.geom_type=='LineString']
        if not cuts:continue
        seg=max(cuts,key=lambda s:s.length)
        w=U(2.95,4.25) if p.area>7500 else U(1.24,2.34)
        buffered=seg.buffer(w/2,quad_segs=3)
        sub=list(parts(p.difference(buffered)))
        if len(sub)<2 or max(s.area for s in sub)>.88*p.area:continue
        street(seg,w,w>=3.15)
        for r in sub:divide(r,depth+1)
        return
    lots(p)
for p in parts(blocks):divide(p)
def flat(points):return [round(float(k),3) for pt in points for k in pt]
tree=STRtree([s for s,w,a in roads])
homes=[]
for q,seed in parcels:
    poly=orient(q.simplify(.045),sign=1)
    coords=list(poly.exterior.coords)
    if not poly.is_valid or len(coords)<4:gardens.append(q);continue
    edges=[LineString([a,b]) for a,b in zip(coords,coords[1:])]
    e=min(range(len(edges)),key=lambda i:edges[i].distance(seed)-min(4,edges[i].length)*.16)
    coords=coords[e:-1]+coords[:e]
    pt=edges[e].interpolate(.5,normalized=True)
    line0,w,asp=roads[tree.nearest(pt)]
    ix=round(U(0,999999))
    storeys=R.choices([1,2,3],[18,51,31] if asp else [43,48,9])[0]
    if q.area<14:storeys=1
    shop=R.randrange(1,14) if edges[e].length>2.9 and R.random()<(.58 if asp else .085) else 0
    homes.append([ix,storeys,shop,flat(coords)])
# Anchor civic sites on larger plots with public frontage.
anchors=[(.62,477),(.91,362),(.25,223),(.75,702),(.34,597),(.69,115),(.26,349),(.96,480),(.45,714)]
for i,(s,z) in enumerate(anchors):
    p=Point(pos(s,z))
    k=min((k for k,h in enumerate(homes) if 0<h[2]<14 and Polygon(np.reshape(h[3],(-1,2))).area>47),key=lambda k:p.distance(Point(homes[k][3][:2])))
    homes[k][2]=i+14; homes[k][1]=2
data=dict(east=east,bank=west.round(3).tolist(),roads=[[round(w,2),int(a),flat(s.coords)] for s,w,a in roads],homes=homes,
          yards=[flat(list(p.simplify(.05).exterior.coords)[:-1]) for p in gardens if p.area>.12])
(root/'geography/kelurahan.json').write_text(json.dumps(data,separators=(',',':')))
print('ha',district.area/10000,'buildings',len(homes),'shops',sum(h[2]>0 for h in homes),'roads',len(roads),'km',sum(s.length for s,w,a in roads)/1000,'asphalt',sum(s.length for s,w,a in roads if a)/1000,'yards',len(data['yards']),sum(p.area for p in gardens),flush=True)

# 9 RW and 106 RT. Assign households to actual plots, including second
# tenancies upstairs. This is invented game data, without real addresses.
from collections import Counter
east_homes=[]
register=[]
for i,(key,n,t,p) in enumerate(homes):
    cx,cz=np.mean(np.reshape(p,(-1,2)),axis=0)
    s=(cx-x(cz))/(east-x(cz))
    rw=min(9,int(cz/95)+1) if s>=0 else 0
    rt=1+min(10 if rw in [1,9] else 11,int(max(0,s)*(11 if rw in [1,9] else 12)))
    register.append([rw,rt,0,0])
    if rw and not t:east_homes.append(i)
tenants=R.sample([i for i in east_homes if homes[i][1]>=2],10408-len(east_homes))
for i in east_homes+tenants:
    register[i][2]+=1
    register[i][3]+=1
for i in R.choices(east_homes+tenants,k=31317-10408):register[i][3]+=1
assert len(set((rw,rt) for rw,rt,k,w in register if rw and k))==106
data['register']=register
(root/'geography/kelurahan.json').write_text(json.dumps(data,separators=(',',':')))
from PIL import Image,ImageDraw
im=Image.new('RGB',(1720,1800),'#eae0c5')
d=ImageDraw.Draw(im)
def screen(x,z):return round(2*(x+480)),round(2*(z+25))
def poly(points):return [screen(*p) for p in zip(points[::2],points[1::2])]
d.polygon([screen(x(z),z) for z in zz]+[screen(x(z)-25,z) for z in reversed(zz)],'#468989')
for w,k,points in data['roads']:
    d.line(poly(points),fill='#494844' if k else '#c4b79d',width=max(1,round(w*2)),joint='curve')
for z in [224,601]:d.line([screen(x(z)-26,z),screen(x(z)+1,z)],fill='#97602f',width=7)
for i,n,k,p in homes:
    d.polygon(poly(p),fill='#b05d35' if k else ['','#bda58b','#998474','#79675a'][n])
for i,n,k,p in homes:
    if k>=14:
        u,v=screen((p[0]+p[2])/2,(p[1]+p[3])/2)
        d.ellipse((u-17,v-17,u+17,v+17),fill='#204945',outline='white',width=2)
        d.text((u,v),str(k-13),fill='white',anchor='mm',font_size=21)
im.save(root/'assets/kali-anyar.png')
