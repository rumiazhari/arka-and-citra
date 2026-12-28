"""Close every trapped void in Kali Anyar and lay out the upper kampung.

The ground survey (geography/kelurahan.json) is never edited. This pass
derives four things from it, all in metres and all fictional:

  tingkat  storeys that the outside of each house really shows
  sisipan  infill rooms on leftover land that no street or court uses
  dek      walkable galleries, bridges and roof terraces (two levels)
  tangga   stairs; every deck component must reach the ground by one

    python scripts/build_ka_tingkat.py && python scripts/check_ka_tingkat.py
"""
import hashlib, json, math, random, re, sys
from collections import Counter, defaultdict
from pathlib import Path
import numpy as np
import shapely as g
from shapely import LineString, Point, Polygon, STRtree

ROOT=Path(__file__).resolve().parents[1]
SURVEY=ROOT/'geography/kelurahan.json'
H={1:3.2,2:6.25}            # deck height above local grade
GW=.88                      # gallery width
RUN=2.75                    # plan length of one flight: 49 degrees, as steep as they come
R=random.Random(20261228)
d=json.loads(SURVEY.read_text())
pairs=lambda v:np.reshape(v,(-1,2)).astype(float)
homes=[Polygon(pairs(h[3])) for h in d['homes']]
HT=STRtree(homes)
roads=[(LineString(pairs(r[2])),r[0],r[1]) for r in d['roads']]
corridor=[l.buffer(w/2,quad_segs=3) for l,w,_ in roads]
RT=STRtree(corridor)
bank=np.array(d['bank'])
kali=lambda z:float(np.interp(z,np.arange(len(bank))*5,bank))
PROTECT={254811,547145,915266,604423,*(h[0] for h in d['homes'] if h[2]>=14)}
fixed=[i for i,h in enumerate(d['homes']) if h[0] in PROTECT]
SOLID=g.union_all([homes[i] for i in fixed]).buffer(.5);g.prepare(SOLID)
shrunk=g.buffer(np.array(homes),-.03);g.prepare(shrunk)

# ---- land already spoken for ------------------------------------------------
def seeds(name):
    text=(ROOT/'src'/name).read_text()
    return [tuple(map(float,m)) for m in re.findall(
        r'\]\s*=\s*new\(new\((-?[\d.]+)f,\s*(-?[\d.]+)f\),\s*new\((-?[\d.]+)f,\s*(-?[\d.]+)f\),\s*(-?[\d.]+)f',text)]
claimed=[]
for x,z,X,Z,r in seeds('PainterlyBenchmark.KADensity.cs')+seeds('PainterlyBenchmark.KAV2SocialSites.cs'):
    claimed+=[Point(x,z).buffer(r+.16),LineString([(x,z),(X,Z)]).buffer(.52)]
works=json.loads((ROOT/'geography/kali-anyar-streetworks.json').read_text())
claimed+=[Polygon(pairs(a[6])).buffer(.08) for a in works['aprons']]
claimed+=[LineString(pairs(a[1:])).buffer(.42) for a in works['approaches']]
for row in json.loads((ROOT/'geography/kali-anyar-shoulders.json').read_text())['sections']:
    ring=[(a[0],a[1]) for a in row[5]]+[(a[2],a[3]) for a in reversed(row[5])]
    if len(ring)>=4:claimed.append(Polygon(ring).buffer(0).buffer(.05))
for h in d['homes']:
    v=pairs(h[3]);a,b=v[0],v[1];m=(a+b)/2;u=(b-a)/np.linalg.norm(b-a);n=np.array([u[1],-u[0]])
    claimed.append(LineString([m,m+n*1.3]).buffer(.62,cap_style='flat'))
CT=STRtree(claimed)
def near(tree,items,shape,r=0):
    return [items[i] for i in tree.query(shape,predicate='dwithin',distance=r)]

voids=[]
for p in g.get_parts(g.union_all([Polygon(pairs(y)).buffer(.02,join_style='mitre') for y in d['yards'] if len(y)>=6])):
    q=p.difference(g.union_all(near(HT,homes,p,.05)))
    voids+=[k for k in g.get_parts(q) if k.geom_type=='Polygon' and k.area>.003]
VT=STRtree(voids)

# ---- upper level ------------------------------------------------------------
class Lane:
    def __init__(s,i):
        s.i=i;s.line,s.w,s.asphalt=roads[i];s.L=s.line.length;s.memo={}
    def at(s,t):
        t=round(min(max(t,0),s.L),2)
        if t not in s.memo:s.memo[t]=s.look(t)
        return s.memo[t]
    def look(s,t):
        a=s.line.interpolate(max(0,t-.25));b=s.line.interpolate(min(s.L,t+.25))
        u=np.array([b.x-a.x,b.y-a.y]);u/=np.linalg.norm(u);p=s.line.interpolate(t)
        return np.array([p.x,p.y]),u,np.array([u[1],-u[0]])
    def strip(s,t0,t1,x0,x1):
        cuts=sorted({t0,t1,*(s.line.project(Point(c)) for c in s.line.coords)})
        ts=[t for t in cuts if t0<=t<=t1]
        out=[]
        for a,b in zip(ts,ts[1:]):
            n=max(1,math.ceil((b-a)/3.2));out+=[a+(b-a)*k/n for k in range(n)]
        out.append(ts[-1]);ts=[t for k,t in enumerate(out) if not k or t-out[k-1]>.05]
        if len(ts)<2:ts=[t0,t1]
        E=[]
        for t in ts:
            p,u,n=s.at(t);E.append((p+n*x0,p+n*x1))
        return [Polygon([E[k][0],E[k][1],E[k+1][1],E[k+1][0]]) for k in range(len(E)-1)],[(a+b)/2 for a,b in E]
def rect(a,b,w):
    a,b=np.array(a,float),np.array(b,float);u=(b-a)/np.linalg.norm(b-a);n=np.array([u[1],-u[0]])*w/2
    return Polygon([a-n,b-n,b+n,a+n])

lanes=[Lane(i) for i in range(len(roads))]
banned={0,1,2,3,4,5,6}
dek=[]      # level,kind,polygon
paths=[]    # level,polyline
tangga=[]   # from,low,high,width,pocket
gallery={}  # road -> (side,t0,t1)
def clear(shape,pad=.0):
    return not SOLID.intersects(shape) and not np.any(g.intersects(shrunk[HT.query(shape)],shape))
def add(level,kind,polys,line=None):
    ok=[p for p in polys if p.is_valid and p.area>.05]
    for p in ok:dek.append((level,kind,p))
    if line is not None and len(line)>1:paths.append((level,line))
def edge_ok(x,z):return x>kali(z)+9 and x<d['east']-16 and 7<z<843

order=[i for i in range(len(roads)) if i not in banned and not roads[i][2] and roads[i][0].length>11]
R.shuffle(order)
total=bridges=0
for i in order:
    if R.random()>.66:continue
    l=lanes[i]
    mid=l.at(l.L/2)[0]
    if not edge_ok(*mid) or not edge_ok(*l.at(0)[0]) or not edge_ok(*l.at(l.L)[0]):continue
    s=R.choice((-1,1));length=min(l.L,R.uniform(26,58))
    # start from a mouth, so the gallery is met from a street
    t0,t1=(0,length) if R.random()<.5 else (l.L-length,l.L)
    lo,hi=l.w/2-min(GW,l.w-.18),l.w/2-.01
    parts=[];swap=None
    if t1-t0>17 and l.w>1.35 and R.random()<(.55 if l.w<1.86 else .16):
        # The gallery changes sides half way: whoever built it had the wall
        # to hang it on only on that side. The change-over is a bridge.
        swap=t0+(t1-t0)*R.uniform(.36,.64)
        parts=[(0,*l.strip(t0,swap+.5,s*lo,s*hi)),(0,*l.strip(swap-.5,t1,-s*lo,-s*hi)),
               (1,l.strip(swap-.5,swap+.5,-hi,hi)[0],[l.at(swap)[0]+l.at(swap)[2]*k*(lo+hi)/2 for k in (s,-s)])]
    else:
        parts=[(0,*l.strip(t0,t1,s*lo,s*hi))]
        t=t0+R.uniform(5,12)
        while t<t1-3 and l.w>1.35:           # planks to the upper door opposite
            a,_,n=l.at(t)
            parts.append((1,l.strip(t-.46,t+.46,-s*hi,s*lo+s*.03)[0],[a+n*s*(lo+hi)/2,a-n*s*(hi-.3)]));t+=R.uniform(9,17)
    if not all(p.is_valid and clear(p) for q in parts for p in q[1]):continue
    gallery[i]=(s,t0,t1,-s if swap else s,swap)
    for kind,polys,line in parts:add(1,kind,polys,line);bridges+=kind
    total+=length

# Mouths of raised lanes on every street, then bridges and linking galleries.
mouths=defaultdict(list)
for i,(s0,t0,t1,s1,swap) in gallery.items():
    l=lanes[i]
    for t,end,s in ((t0,0,s0),(t1,l.L,s1)):
        if abs(t-end)>.01:continue
        p,u,n=l.at(t);c=p+n*s*(l.w/2-min(GW,l.w-.18)/2)
        for j in RT.query(Point(p),predicate='dwithin',distance=.35):
            if j==i or j in banned:continue
            b=lanes[j];st=b.line.project(Point(c));q,bu,bn=b.at(st)
            side=1 if np.dot(c-q,bn)>0 else -1
            if abs(np.linalg.norm(c-q)-b.w/2)<.75:mouths[j].append((st,side,c,i))
            break
for j,ms in mouths.items():
    b=lanes[j];ms.sort(key=lambda m:m[0])
    for a in range(len(ms)):
        for c in range(a+1,len(ms)):
            A,B=ms[a],ms[c];gap=B[0]-A[0]
            if A[3]==B[3] or gap>24:continue
            if A[1]!=B[1]:
                if gap>b.w*.9+2.5 or b.w>7:continue
                q=rect(A[2],B[2],.96)
                if clear(q):add(1,1,[q],[A[2],B[2]]);bridges+=1
            elif gap>1.2 and b.w>=1.5 and (not b.asphalt or b.w<=3.4 or A[1]>0):
                s=A[1];polys,line=b.strip(max(0,A[0]-.5),min(b.L,B[0]+.5),s*(b.w/2-min(GW,b.w-.18)),s*(b.w/2-.01))
                if all(p.is_valid and clear(p) for p in polys):add(1,0,polys,line)
                break
print('selasar m',round(total),'jembatan',bridges,flush=True)

# ---- flights ----------------------------------------------------------------
def deck_union(level):
    return g.union_all([p.buffer(.035,join_style='mitre') for k,_,p in dek if k==level])
doors=[]
for h in d['homes']:
    v=pairs(h[3]);doors.append(Point(*((v[0]+v[1])/2)))
DT=STRtree(doors)
used=[]
BASE_T=STRtree([p for _,_,p in dek])
def flight_ok(low,high,w,road,pocket):
    q=rect(low,high,w);u=(high-low)/np.linalg.norm(high-low)
    foot=rect(low-u*1.0,low+u*.02,w)          # standing room at the first step
    if not clear(q) or not clear(foot):return False
    body=rect(low,low+u*RUN*.72,w)
    if any(doors[k].distance(body)<(.95 if not pocket else 1.15) for k in DT.query(body,predicate='dwithin',distance=1.2)):return False
    if any(k!=road and corridor[k].intersects(rect(low-u*.4,high,w).buffer(-.02)) for k in RT.query(q)):return False
    fat=q.buffer(.3)
    if any(o.intersects(fat) for o in used):return False
    if near(CT,claimed,body.buffer(.02),0) and pocket:
        if any(c.intersection(body).area>.03 for c in near(CT,claimed,body)):return False
    # headroom: no other deck over the first two thirds
    if len(BASE_T.query(body.buffer(.12),predicate='intersects')):return False
    if pocket:
        land=g.union_all(near(VT,voids,q,.05)+[corridor[road]])
        if q.union(foot).difference(land.buffer(.04)).area>.02:return False
    return True
def flights_for(comp):
    found=[];cand=[];box=g.box(*comp.bounds).buffer(3);g.prepare(comp);fat=comp.buffer(.03);g.prepare(fat)
    for j,ms in mouths.items():                       # down along the wider street
        b=lanes[j]
        if b.w<2.4:continue
        for st,side,c,i in ms:
            if comp.distance(Point(c))>.4:continue
            for way in (1,-1):cand.append((j,st+way*.52,way,side,side*(b.w/2-.44),False,c))
    for i,(s0,t0,t1,s1,swap) in gallery.items():      # or beside the gallery, in a pocket
        l=lanes[i]
        if not box.intersects(l.line) or comp.distance(l.line)>l.w:continue
        t=t0+.6
        while t<t1-.6:
            s=s0 if swap is None or t<swap else s1
            for way in (1,-1):cand.append((i,t,way,s,s*(l.w/2+.44),True,None))
            t+=.45
    R.shuffle(cand);cand.sort(key=lambda c:c[5])
    for j,t,way,side,off,pocket,c in cand:
        b=lanes[j];t2=t+way*RUN
        if not(.9<t<b.L-.9 and .9<t2<b.L-.9):continue
        p,_,n=b.at(t);q,_,m=b.at(t2);high=p+n*off;low=q+m*off
        low=high+(low-high)/np.linalg.norm(low-high)*RUN
        if comp.distance(Point(high))>1.15 or any(math.dist(high,o)<17 for o in found):continue
        if not edge_ok(*low) or not flight_ok(low,high,.84,j,pocket):continue
        u=(high-low)/RUN;land=rect(high-u*.02,high+u*.98,.86)
        if not clear(land) or not fat.intersects(land):continue
        if c is not None:
            link=rect(high+u*.5,c,.9) if math.dist(high+u*.5,c)>.15 else None
            if link is not None and clear(link):add(1,3,[link])
        tangga.append((0,low,high,.84,pocket));used.append(rect(low,high,.84));add(1,3,[land]);found.append(high)
        if len(found)>=(2 if comp.area<90 else 3 if comp.area<200 else 5):break
    return found
keep=[]
comps=[c for c in g.get_parts(deck_union(1))]
for c in comps:
    if flights_for(c):keep.append(c.buffer(.05))
reach=g.union_all(keep);g.prepare(reach)
before=len(dek)
dek=[q for q in dek if reach.intersects(q[2])]
paths=[p for p in paths if reach.intersects(LineString(p[1]))]
gallery={i:v for i,v in gallery.items() if any(reach.contains(Point(p)) for p in [lanes[i].strip(v[1],v[2],v[0]*(lanes[i].w/2-min(GW,lanes[i].w-.18)),v[0]*(lanes[i].w/2-.01))[1][1]])}
print('komponen',len(comps),'terjangkau',len(keep),'tangga',len(tangga),'dek',before,'->',len(dek),flush=True)

# ---- second gallery: opposite side of a wide lane, reached from the first ----
upper=0
for i,(s,t0,t1,_,swap) in gallery.items():
    l=lanes[i]
    if l.w<1.86 or t1-t0<15 or swap:continue
    a=t0+R.uniform(1.6,3);b=min(t1-1.6,a+RUN*2+2.4+R.uniform(5,20))
    if b-a<RUN+6:continue
    wide=min(.84,l.w/2-.06);off=-s*(l.w/2-wide/2-.02);both=b-a>RUN*2+7
    p,_,n=l.at(a+1);q,_,m=l.at(a+1+RUN)
    low=p+n*off;high=q+m*off;high=low+(high-low)/np.linalg.norm(high-low)*RUN
    p1=rect(low,high,wide)
    land,_=l.strip(a,a+1.02,-(l.w/2-.02),l.w/2-.02)
    top0=a+1+RUN-.02;top1=b-1-RUN+.02 if both else b
    if top1-top0<2.5:continue
    run,line=l.strip(top0,top1,-s*(l.w/2-wide-.02),-s*(l.w/2-.01))
    items=[p1,*land,*run]
    flights=[(1,low,high)]
    if both:
        p,_,n=l.at(b-1);q,_,m=l.at(b-1-RUN);lo=p+n*off;hi=q+m*off;hi=lo+(hi-lo)/np.linalg.norm(hi-lo)*RUN
        land2,_=l.strip(b-1.02,b,-(l.w/2-.02),l.w/2-.02);items+=[rect(lo,hi,wide),*land2];flights.append((1,lo,hi));land=land+land2
    if not all(k.is_valid and clear(k) for k in items):continue
    whole=g.union_all(items).buffer(.1)
    if any(q.intersects(whole) for q in used):continue
    steps=g.union_all([rect(f[1],f[2],wide-.1) for f in flights])
    under=[n for n,(k,_,p) in enumerate(dek) if k==1 and p.intersects(steps)]
    if any(dek[n][1]!=1 for n in under):continue
    for n in reversed(under):del dek[n]                 # a stair replaces the plank
    add(1,3,land);add(2,0,run,line)
    for f in flights:tangga.append((*f,wide,False));used.append(rect(f[1],f[2],wide))
    upper+=top1-top0
print('selasar tingkat 3 m',round(upper),flush=True)

# ---- a body must fit all the way, and nothing hangs without a way up --------
def tread(level):
    mouth=[]
    for f,a,b,w,_ in tangga:
        u=(b-a)/np.linalg.norm(b-a)
        if f==level:mouth.append(rect(a-u*.05,a+u*.62,w))
        if f+1==level:mouth.append(rect(b-u*.62,b+u*.05,w))
    return g.union_all([deck_union(level),*[m.buffer(.036,join_style='mitre') for m in mouth]])
patched=0
for level in (1,2):
    ends=[Point(b+(b-a)/RUN*.45) for f,a,b,w,_ in tangga if f==level-1]
    for wave in range(7):
        parts=[c for c in g.get_parts(tread(level).buffer(-.30)) if c.area>.004]
        T=STRtree(parts);good=set(T.query(ends,predicate='dwithin',distance=.2)[1].tolist())
        reach=g.union_all([parts[k] for k in good]);added=0
        for k,c in enumerate(parts):
            if k in good:continue
            a,b=map(np.array,g.shortest_line(c,reach).coords);gap=np.linalg.norm(b-a)
            if gap>.95 or gap<1e-6:continue
            u=(b-a)/gap
            q=rect(a-u*.34,b+u*.34,.94)
            hits=[homes[n] for n in HT.query(q,predicate='intersects')]
            if hits:q=q.difference(g.union_all(hits).buffer(.02,join_style='mitre'))
            if q.geom_type!='Polygon' or q.interiors or q.area<.2 or SOLID.intersects(q):continue
            if any(o.buffer(-.03).intersects(q) for o in used):continue
            dek.append((level,3,q.simplify(.01)));added+=1
        patched+=added
        if not added:break
    reach=reach.buffer(.06);g.prepare(reach)
    dek=[q for q in dek if q[0]!=level or reach.intersects(q[2])]
    tangga=[t for t in tangga if t[0]!=level or reach.contains(Point(t[1]-(t[2]-t[1])/RUN*.45))]
    paths=[q for q in paths if q[0]!=level or reach.contains(Point((np.array(q[1][0])+np.array(q[1][1]))/2))]
print('leher diperlebar',patched,'dek',len(dek),'tangga',len(tangga),flush=True)

# ---- what stands beside a deck ----------------------------------------------
U1,U2=deck_union(1),deck_union(2)
S12=g.union_all([rect(a,b,w) for f,a,b,w,_ in tangga if f==1])
def noise(x,z):return .5+.25*math.sin(x*.041+1.3*math.sin(z*.023))+.25*math.sin(z*.057+x*.019)
want=[h[1] for h in d['homes']]
for i,h in enumerate(d['homes']):
    v=pairs(h[3]);w=np.linalg.norm(v[1]-v[0]);x,z=v.mean(axis=0)
    if h[0] in PROTECT or w<2.7 or homes[i].area<10.5:continue
    k=noise(x,z);r=random.Random(h[0]*7+3).random()
    grow=(1 if r<.30+.42*k else 0)+(1 if r<.05+.17*k else 0)
    want[i]=min(want[i]+grow,4 if w<4.4 else 5)
near1=set(HT.query(U1,predicate='dwithin',distance=.42).tolist())|set(HT.query(g.union_all([rect(a,b,w) for f,a,b,w,_ in tangga]),predicate='dwithin',distance=.42).tolist())
near2=set(HT.query(U2.union(S12),predicate='dwithin',distance=.42).tolist())
teras=[];eaves=U1.buffer(.06);g.prepare(eaves);g.prepare(U1)
for i in sorted(near1-near2):
    h=d['homes'][i];v=pairs(h[3])
    front=LineString(v[:2])
    if h[1]!=1 or h[2] or h[0]%8>2 or h[0] in PROTECT or homes[i].area<12 or len(v)!=4:continue
    if front.intersection(eaves).length<front.length*.8:continue
    if random.Random(h[0]).random()<.75:teras.append(i)
for i in near1:want[i]=max(want[i],2)
for i in near2:want[i]=max(want[i],3)
for i in teras:
    want[i]=1;v=pairs(d['homes'][i][3]);u=(v[1]-v[0])/np.linalg.norm(v[1]-v[0]);n=np.array([u[1],-u[0]])
    room=homes[i].buffer(-.07,join_style='mitre').union(Polygon([v[0]+u*.07-n*.1,v[1]-u*.07-n*.1,v[1]-u*.07+n*.09,v[0]+u*.07+n*.09]))
    dek.append((1,2,room if room.geom_type=='Polygon' else homes[i]))
U1=deck_union(1)

# ---- rooms that jump the lane -----------------------------------------------
kamar=[];taken=g.union_all([U1,U2,*used]).buffer(.7);g.prepare(taken)
for i in order:
    l=lanes[i]
    if l.w>2.42:continue
    t=R.uniform(3,16)
    while t<l.L-5:
        span=R.uniform(2.3,4.4);p,u,n=l.at(t);q,_,m=l.at(t+span)
        body=Polygon([p-n*l.w/2,q-m*l.w/2,q+m*l.w/2,p+n*l.w/2])
        flank=[Point(*(l.at(t+span*f)[0]+l.at(t+span*f)[2]*s*(l.w/2+.3))) for f in (.08,.5,.92) for s in (-1,1)]
        sides=[HT.query(k,predicate='intersects') for k in flank]
        hit=all(len(k) for k in sides) and not any(d['homes'][int(k[0])][0] in PROTECT for k in sides)
        if hit and body.is_valid and clear(body) and not taken.intersects(body) and edge_ok(*p) and R.random()<.62:
            for k in sides:want[int(k[0])]=max(want[int(k[0])],2)
            tall=2 if min(want[int(k[0])] for k in sides)>=3 and R.random()<.4 else 1
            kamar.append([*p,*q,l.w/2,tall,R.randrange(10**6)]);t+=span+R.uniform(9,30)
        else:t+=2.1
for i in teras:want[i]=1
print('teras',len(teras),'kamar lompat',len(kamar),'tingkat',sorted(Counter(want).items()),flush=True)

# ---- infill ------------------------------------------------------------------
stairs=[rect(a-(b-a)/RUN*1.1,b,w+.06) for f,a,b,w,_ in tangga if f==0]
ST=STRtree(stairs)
sisipan=[];open_area=0;sealed=0;trapped=0
def split(p):
    x,z,X,Z=p.bounds
    box=p.minimum_rotated_rectangle
    if box.geom_type!='Polygon':return
    c=np.array(box.exterior.coords);a,b=c[1]-c[0],c[2]-c[1]
    if np.linalg.norm(a)<np.linalg.norm(b):a,b=b,a
    if np.linalg.norm(a)<6.2 and len(p.interiors)==0:yield p;return
    m=c[:4].mean(axis=0)+a*R.uniform(-.14,.14);u=a/np.linalg.norm(a);v=b/max(1e-6,np.linalg.norm(b))
    half=Polygon([m-v*90,m+v*90,m+v*90+u*90,m-v*90+u*90])
    for side in (p.intersection(half),p.difference(half)):
        for q in g.get_parts(side):
            if q.geom_type=='Polygon' and q.area>.002:yield from split(q)
for v in voids:
    kb=[corridor[i] for i in RT.query(v,predicate='dwithin',distance=2)]
    street=g.union_all(kb) if kb else Polygon()
    contact=street.buffer(.05).intersection(v.boundary).length
    # A broad frontage keeps a stoop in front of the new wall.
    verge=.16 if contact<3 else .42 if contact<7 else .7
    spoken=near(CT,claimed,v)+near(ST,stairs,v)
    hold=g.union_all([street.buffer(verge,quad_segs=3),*spoken])
    rest=v.difference(hold);left=v.difference(rest)
    # Ground which kept no way out joins the room beside it.
    for q in g.get_parts(left):
        if q.geom_type=='Polygon' and q.distance(street)>.06:rest=rest.union(q);trapped+=1
    # So does ground a body can stand on but not squeeze out of.
    left=v.difference(rest)
    if not left.is_empty and left.area>.25:
        way=street.buffer(-.29)
        for q in g.get_parts(left.union(street).buffer(.02).buffer(-.29)):
            if q.area>0 and not q.intersects(way):rest=rest.union(q.buffer(.36).intersection(v));trapped+=1
    rest=rest.buffer(0)
    for q in g.get_parts(rest):
        if q.geom_type!='Polygon' or q.area<.004:continue
        for piece in split(q):
            piece=piece.simplify(.012)
            if piece.geom_type!='Polygon' or not piece.is_valid or piece.area<.004:continue
            piece=g.set_precision(piece,.001)
            for part in g.get_parts(piece):
                if part.geom_type!='Polygon' or part.area<.004 or part.interiors:continue
                r=R.random();a=part.area
                lv=1 if a<2.2 or r<.44 else 2 if r<.84 or a<5 else 3
                tall={1:R.uniform(2.4,2.94),2:R.uniform(5.5,6.05),3:R.uniform(8.7,9.3)}[lv]
                if a<1.2:tall=R.uniform(2.5,2.94)
                if U1.intersects(part):tall=min(tall,2.9)      # a landing rests on it
                elif U2.intersects(part):tall=min(tall,5.9)
                kind=R.choices((0,1,2,3),(34,26,28,12))[0]    # seng, triplek, bata, plester
                ring=g.geometry.polygon.orient(part,1).exterior.coords[:-1]
                sisipan.append([R.randrange(10**6),round(tall,2),kind,round(R.uniform(0,6.283),2),
                                *[round(float(k),3) for pt in ring for k in pt]]);sealed+=a
    open_area+=v.area
# Slits shared by two voids only show once everything is standing.
bulk=g.union_all([*homes,*[Polygon(pairs(q[4:])).buffer(.012) for q in sisipan]])
street=g.union_all(corridor);way=street.buffer(-.29);g.prepare(way)
ground=g.union_all([street,*voids]).buffer(.02).difference(bulk)
for q in g.get_parts(ground.buffer(-.29)):
    if q.area<=0 or way.intersects(q):continue
    trapped+=1
    for part in g.get_parts(q.buffer(.36).intersection(ground).difference(street.buffer(.04))):
        if part.geom_type=='Polygon' and part.area>.01 and not part.interiors:
            part=g.geometry.polygon.orient(part.simplify(.01),1)
            sisipan.append([R.randrange(10**6),2.6,3,0,*[round(float(k),3) for pt in part.exterior.coords[:-1] for k in pt]])
print('sisa lahan m2',round(open_area),'dibangun',round(sealed),'potong',len(sisipan),'kantong ditutup',trapped,flush=True)

# ---- edges a walker may not cross -------------------------------------------
IT=[Polygon(pairs(s[4:])) for s in sisipan];ITT=STRtree(IT)
def rims(level):
    mouth=[]
    for f,a,b,w,_ in tangga:
        u=(b-a)/np.linalg.norm(b-a)
        if f==level:mouth.append(rect(a-u*.05,a+u*.62,w))
        if f+1==level:mouth.append(rect(b-u*.62,b+u*.05,w))
    out=[]
    union=g.union_all([deck_union(level),*[m.buffer(.036,join_style='mitre') for m in mouth]]).simplify(.02)
    stub=g.union_all(mouth) if mouth else Polygon()
    g.prepare(stub)
    for part in g.get_parts(union):
        part=g.geometry.polygon.orient(part,1)
        for ring in [part.exterior,*part.interiors]:
            c=np.array(ring.coords)
            for a,b in zip(c,c[1:]):
                L=np.linalg.norm(b-a)
                if L<.012:continue
                n=np.array([(b-a)[1],-(b-a)[0]])/L;m=(a+b)/2;o=Point(m+n*.16)
                wall=any(want[k]>level for k in HT.query(o,predicate='intersects')) or \
                     any(sisipan[k][1]>H[level]+1.6 for k in ITT.query(o,predicate='intersects'))
                inside=stub.contains(Point(m-n*.05))
                out.append([*[round(float(k),3) for k in (*a,*b)],2 if inside else 1 if wall else 0])
    return out
tepi={str(k):rims(k) for k in (1,2)}
flat=lambda p:[round(float(k),3) for q in g.geometry.polygon.orient(p,1).exterior.coords[:-1] for k in q]
data=dict(version=1,surveySha256=hashlib.sha256(SURVEY.read_bytes()).hexdigest(),tinggi=[H[1],H[2]],
    tingkat=''.join(map(str,want)),teras=[d['homes'][i][0] for i in teras],sisipan=sisipan,
    dek=[[l,k,*flat(p)] for l,k,p in dek],tepi=tepi,
    tangga=[[f,*[round(float(k),3) for k in (*a,*b)],round(w,3),int(p)] for f,a,b,w,p in tangga],
    jalur=[[l,*[round(float(k),3) for q in v for k in q]] for l,v in paths],
    kamar=[[*[round(float(k),3) for k in q[:5]],*q[5:]] for q in kamar])
(ROOT/'geography/kali-anyar-tingkat.json').write_text(json.dumps(data,separators=(',',':')))
print('KB',(ROOT/'geography/kali-anyar-tingkat.json').stat().st_size//1024)

# ---- atlas: only pixels that still show leftover ground or bare lane --------
from PIL import Image, ImageDraw
atlas=ROOT/'assets/kali-anyar.png';im=Image.open(atlas).convert('RGB');px=np.array(im).astype(int)
def mask(shapes,wide=0):
    m=Image.new('L',im.size,0);w=ImageDraw.Draw(m)
    for q in shapes:w.polygon([((x+480)*2,(z+25)*2) for x,z in q.exterior.coords],fill=255)
    return np.array(m)>0
same=lambda c:(px==np.array(c)).all(axis=2)
yard,lane=same((0x74,0x82,0x50)),same((0xc4,0xb7,0x9d))
fill=mask([Polygon(pairs(q[4:])) for q in sisipan])
px[fill&yard]=(150,122,98)
px[mask([p for l,k,p in dek if l==1 and k!=2])&lane]=(214,120,44)
Image.fromarray(px.astype('uint8')).save(atlas,optimize=True)
