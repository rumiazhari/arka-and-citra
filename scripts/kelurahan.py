"""Compile a fictional 47.83 ha Ciliwung neighbourhood. Python 3.12, shapely 2.2, scipy 1.18."""
import json,random,math
from pathlib import Path
import numpy as np
from scipy.interpolate import PchipInterpolator
from shapely import distance,Polygon,LineString,Point,MultiPoint,voronoi_polygons,union_all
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
roads=[];lanes=[];links=[];courts=[]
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
line([(east-.85,0),(east-.85,Z)],1.7,False)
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
def branch(seg,w,blind=False):
    # A cutter ends at the kerb. Continue the pedestrian route to the
    # centre of the older street, without paving across its carriageway.
    for end in ([0] if blind else [0,-1]):
        tip=Point(seg.coords[end])
        distances=distance(tip,[a for a,w0,_ in roads])
        hits=np.where(distances<np.array([w0 for a,w0,_ in roads])*.5+.08)[0]
        if not len(hits):continue  # outer edge of the district
        parent=roads[hits[distances[hits].argmin()]]
        contact=nearest_points(tip,parent[0])[1]
        links.append(LineString([tip,np.array(contact.coords[0])*1.015-np.array(tip.coords[0])*.015]))
    street(seg,w,w>=3.15)

def lots(p):
    # Frontage Voronoi cells tile the entire block, including wedge ends.
    # Occasional short access to back rooms. Stop well before the
    # opposite frontage, so the end of the lane has an occupied wall.
    if p.area>335 and R.random()<.36:
        a,b,c=map(np.array,list(p.minimum_rotated_rectangle.exterior.coords)[:3])
        cross=min([b-a,c-b],key=np.linalg.norm)
        normal=cross/np.linalg.norm(cross)
        along=np.array([-normal[1],normal[0]])
        mid=np.array(p.centroid.coords[0])+along*U(-4,4)
        ray=LineString([mid-100*normal,mid,mid+normal*2+along*U(-3,3)])
        alley=p.intersection(ray)
        if alley.geom_type=='LineString' and alley.length>7 and p.boundary.distance(Point(alley.coords[-1]))>3:
            width=U(1.08,1.75)
            carved=p.difference(alley.buffer(width*.5,quad_segs=3))
            if carved.geom_type=='Polygon' and carved.area>p.area*.84:
                branch(alley,width,True)
                courts.append(len(roads)-1)
                p=carved
    L=p.exterior.length
    n=max(2,round(L/U(6.35,9.65)))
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
        # Neighbouring blocks acquired their own axes. Avoid bisecting
        # every large block lengthways, which produced parallel strips.
        if (D<27 and L>48) or (D<37 and j>2) or R.random()<.44:axis,side=side,axis
        shift=U(-.21,.21)*abs(side@(u+v))
        m=mid+side*shift
        angle=U(-.48,.48)
        # A staggered junction or a short diagonal at a party wall.
        turn=U(-.26,.26)*min(L,64)
        reach=U(1.4,6.3)
        offset=U(-1,1)*min(8,D*.23)
        stations=sorted([-1300, *[t for t in range(-240,241,R.randint(10,23))
                                   if abs(t-turn)>reach+4], turn-reach,turn+reach,1300])
        q=LineString([m+t*axis+side*(t*angle+U(-2,2)+(offset if t>turn else 0))
                      for t in stations])
        cuts=[s for s in getattr(p.intersection(q),'geoms',[p.intersection(q)]) if s.geom_type=='LineString']
        if not cuts:continue
        seg=max(cuts,key=lambda s:s.length)
        w=U(3.2,4.55) if p.area>8600 and R.random()<.7 else U(1.12,2.38)
        buffered=seg.buffer(w/2,quad_segs=3)
        sub=list(parts(p.difference(buffered)))
        if len(sub)<2 or max(s.area for s in sub)>.88*p.area:continue
        branch(seg,w)
        for r in sub:divide(r,depth+1)
        return
    lots(p)
for p in parts(blocks):divide(p)
def flat(points):return [round(float(k),3) for pt in points for k in pt]
tree=STRtree([s for s,w,a in roads])
homes=[]
for q,seed in parcels:
    poly=orient(q.simplify(.002),sign=1)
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
    # Houses near the river favour a second storey above flood marks.
    if x(pt.y)<pt.x<x(pt.y)+90 and q.area>17 and storeys==1 and R.random()<.63:storeys=2
    market=pt.distance(Point(pos(.62,477)))<36
    shop=R.randrange(1,14) if edges[e].length>2.9 and R.random()<(.91 if market else .55 if asp else .08) else 0
    homes.append([ix,storeys,shop,flat(coords)])
# Anchor civic sites on larger plots with public frontage.
anchors=[(.62,477),(.91,362),(.25,223),(.75,702),(.34,597),(.69,115),(.26,349),(.96,480),(.45,714)]
sites=[]
for k,(_,_,use,coords) in enumerate(homes):
    if not 0<use<14:continue
    vertices=np.reshape(coords,(-1,2))
    if Polygon(vertices).area<=47:continue
    frontage=Point(np.mean(vertices[:2],axis=0))
    sites.append((k,roads[tree.nearest(frontage)][1]))
for i,(s,z) in enumerate(anchors):
    p=Point(pos(s,z))
    k=min((k for k,w in sites if w>=(5 if i==0 else 3.15) and homes[k][2]<14),
          key=lambda k:p.distance(Point(homes[k][3][:2])))
    homes[k][2]=i+14; homes[k][1]=2
market_door=np.mean(np.reshape(next(h[3][:4] for h in homes if h[2]==14),(-1,2)),axis=0)
market_court=min(courts,key=lambda i:math.dist(roads[i][0].coords[0],market_door))
data=dict(marketCourt=market_court,courts=courts,east=east,bank=west.round(3).tolist(),roads=[[round(w,4),int(a),flat(s.coords)] for s,w,a in roads],homes=homes,
          yards=[flat(list(p.exterior.coords)[:-1]) for p in gardens if p.area>.0001])
print('courts',len(courts))
print('ha',district.area/10000,'buildings',len(homes),'shops',sum(h[2]>0 for h in homes),'roads',len(roads),'km',sum(s.length for s,w,a in roads)/1000,'asphalt',sum(s.length for s,w,a in roads if a)/1000,'yards',len(data['yards']),sum(p.area for p in gardens),flush=True)

# Split the street centre lines wherever two routes meet. Snap endpoints
# to the same millimetre after noding, including both pedestrian bridges.
from shapely import set_precision, get_parts
from collections import defaultdict
bridges=[LineString([(x(z)-26.6,z),(x(z)+1.38,z)]) for z in (224,601)]
lines=[a for a,_,_ in roads]+links+bridges
network=union_all([set_precision(l,.001) for l in lines],grid_size=.001)
adj=defaultdict(set)
for chain in get_parts(network):
    for a,b in zip(chain.coords,chain.coords[1:]):
        if a!=b:
            adj[a].add(b)
            adj[b].add(a)
# Discard centimetre-long noding spurs at projected kerb links.
for a in list(adj):
    if len(adj[a])==1 and math.dist(a,next(iter(adj[a])))<.12:
        adj[next(iter(adj[a]))].remove(a)
        del adj[a]
pending=[next(iter(adj))]
seen=set()
while pending:
    a=pending.pop()
    if a in seen:continue
    seen.add(a)
    pending.extend(adj[a]-seen)
print("connected",len(seen),len(adj))
assert seen==set(adj), "A street is disconnected from the pedestrian network"
ids={a:i for i,a in enumerate(sorted(seen))}
data['walk']=[[round(a[0],3),round(a[1],3),*sorted(ids[b] for b in adj[a])] for a in ids]

# 9 RW and 106 RT. Assign fictional households, including upstairs tenants.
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
for points in data['yards']:
    if len(points)>=6:d.polygon(poly(points),fill='#748250')
for i,n,k,p in homes:
    d.polygon(poly(p),fill='#b05d35' if k else ['','#bda58b','#998474','#79675a'][n])
u,v=screen(*roads[market_court][0].coords[0])
d.ellipse((u-16,v-16,u+16,v+16),fill='#3d566a',outline='white',width=2)
d.text((u,v),'12',fill='white',anchor='mm',font_size=18)
for z,label in [(224,"10"),(601,"11")]:
    u,v=screen(x(z)-12,z)
    d.ellipse((u-16,v-16,u+16,v+16),fill='#3d566a',outline='white',width=2)
    d.text((u,v),label,fill='white',anchor='mm',font_size=18)
for i,n,k,p in homes:
    if k>=14:
        u,v=screen((p[0]+p[2])/2,(p[1]+p[3])/2)
        d.ellipse((u-17,v-17,u+17,v+17),fill='#204945',outline='white',width=2)
        d.text((u,v),str(k-13),fill='white',anchor='mm',font_size=21)
im.save(root/'assets/kali-anyar.png')
