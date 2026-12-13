"""Offline pattern for Kulsum. Input CC0 MakeHuman hm08 and two age targets."""
import os, sys, numpy as np
from math import *
from collections import defaultdict
v=[]
groups=defaultdict(list)
for line in open(sys.argv[1]):
    if line.startswith('v '): v.append(list(map(float,line.split()[1:])))
    if line.startswith('g '): g=line.split()[1]
    if line.startswith('f '): groups[g].append([int(t.split('/')[0])-1 for t in line.split()[1:]])
v=np.array(v)
for path,factor in zip(sys.argv[2:],(.56,.44)):
    t=np.loadtxt(path)
    v[t[:,0].astype(int)]+=factor*t[:,1:]
def points(g): return v[np.unique(groups[g])]
v[:,1]-=points('body')[:,1].min()
v/=points('body')[:,1].max()
from scipy.interpolate import CubicSpline
from scipy.spatial.transform import Rotation
from PIL import Image,ImageFilter
import random
random.seed(17)
rng=random.uniform
portrait=np.asarray(Image.open("assets/population/group0.webp").crop((0,0,237,237)).convert("RGB").filter(ImageFilter.GaussianBlur(1.4)))/255
verts=[]; tris=[]
def col(c):
    return np.array(list(bytes.fromhex(c)))/255 if isinstance(c,str) else np.array(c)
def add(p,c,bone):
    if type(bone)!=tuple: bone=(bone,0,0)
    i,j,t=bone
    verts.append([*p,*np.clip(col(c),0,1),i,j,min(1,max(0,t))])
    return len(verts)-1
def quad(a,b,c,d):
    tris.extend([(a,c,b),(a,d,c)])
def grid(rows,cols,fn,loop=True):
    start=len(verts)
    for r in range(rows):
        for k in range(cols):
            add(*fn(r/(rows-1),k/(cols if loop else cols-1)))
            if r and (k or loop):
                a=start+r*cols+(k-1)%cols
                b=start+r*cols+k
                quad(a-cols,b-cols,b,a)
def lock(path,width,c,bone,flat=1,n=8,steps=12):
    curve=CubicSpline(np.linspace(0,1,len(path)),path)
    tang=curve(.5,1)
    ref=np.eye(3)[np.argmin(abs(tang))]
    def ring(t,u):
        d=curve(t,1); d/=np.linalg.norm(d)
        a=np.cross(ref,d); a/=np.linalg.norm(a)
        b=np.cross(d,a)
        radius=width(t) if callable(width) else width
        return curve(t)+radius*(a*cos(tau*u)+flat*b*sin(tau*u)),col(c)*(.94+.06*sin(3*tau*u)),bone
    grid(steps,n,ring)
def oval(center,size,c,bone):
    def fn(t,u):
        a=pi*(t-.5)
        return np.array(center)+size*np.array([cos(a)*sin(tau*u),sin(a),cos(a)*cos(tau*u)]),c,bone
    grid(10,20,fn)
# Shift the skull onto the spine and adjust cheek breadth, eye sockets and nasal bridge.
def gauss(x,y,a,b,w,h): return exp(-((x-a)/w)**2-((y-b)/h)**2)
skin=col('ae684a')
def head(p):
    x,y,z=p
    a=abs(x)
    m=min(1,max(0,(y-.835)/.044))
    cheek=gauss(a,y,.028,.917,.013,.015)
    x*=1+.044*m+.072*cheek
    z+=.003*cheek-.0023*gauss(a,y,0,.928,.01,.018)+.0015*gauss(a,y,0,.894,.018,.012)
    neck=min(1,max(0,(.855-y)/.026))
    if y<.862:
        x=np.clip(x,-.032,.032)
    return [x*(1-.22*neck),y,(z-.022-.012*m)*(1-.35*neck)]
def tint(p):
    x,y,z=p
    a=abs(x)
    # Only sample local pigments on existing sculpted features, never the background.
    if z<.059 or a>.043 or y<.872: return skin
    uv=(int(118+x*1820),int(99+(.935-y)*1660))
    c=portrait[min(235,max(1,uv[1])),min(235,max(1,uv[0]))]
    mix=.49*min(1,(z-.059)/.025,(.043-a)/.012)
    lip=gauss(a,y,.005,.893,.011,.004)
    mouth=gauss(a,y,.005,.894,.011,.001)
    nostril=gauss(a,y,.006,.909,.003,.002)
    crease=gauss(a,y,.016-.45*(y-.896),.901,.0018,.01)
    pigment=skin*(1-mix)+c*mix
    pigment=pigment*(1-lip)+col("8b4038")*lip
    return pigment*(1-.46*mouth-.43*nostril-.11*crease-.19*gauss(a,y,.018,.931,.014,.005))
def extract(group,keep,fn):
    indices={}
    for face in groups[group]:
        if not keep(v[face].mean(0)): continue
        for i in face:
            if i not in indices: indices[i]=add(*fn(v[i]))
        ids=[indices[i] for i in face]
        for i in range(2,len(ids)): tris.append((ids[0],ids[i],ids[i-1]))
extract('body',lambda p:p[1]>.805 and (p[1]>.861 or abs(p[0])<.034),lambda p:(head(p),tint(p),(1,2,(p[1]-.831)/.042)))
head_count=len(verts)
# Find the visible face from the sculpt itself so brows and creases follow its relief.
# Barycentric depth over the outermost triangle excludes internal eye socket loops.
origin,b,c=np.array(verts)[np.array(tris),:3].transpose(1,0,2)
b-=origin
c-=origin
det=b[:,0]*c[:,1]-b[:,1]*c[:,0]
def relief(x,y):
    dx=x-origin[:,0]
    dy=y-origin[:,1]
    with np.errstate(divide="ignore",invalid="ignore"):
        u=(dx*c[:,1]-dy*c[:,0])/det
        w=(dy*b[:,0]-dx*b[:,1])/det
        mask=(u>=0)&(w>=0)&(u+w<=1)
    z=origin[mask,2]+u[mask]*b[mask,2]+w[mask]*c[mask,2]
    return [x,y,max(z)+.00055]
oval([0,.893,.048],[.018,.005,.009],'33181d',2)
for s in [-1,1]:
    def arc(knots,c,r):
        path=CubicSpline(np.arange(len(knots)),knots)
        lock([relief(s*x,y) for x,y in path(np.linspace(0,len(knots)-1,16))],
             lambda t:r*(.14+.86*sin(t*pi)**.62),c,2,.68,7,22)
    arc([(.006,.944),(.014,.946),(.023,.946+s*.001),(.033,.943)],'36221d',.0022)
    # Eyeballs follow the anatomical socket centres.
    x=s*.0193
    oval([x,.9354,.0479],[.0096,.009,.0094],'b69378',2)
    oval([x,.935,.0568],[.00365,.0038,.0011],'37211a',2)
    oval([x,.935,.0577],[.0021,.0023,.00055],'140f12',2)
    oval([x-.001,.9364,.0581],[.00065]*3,'f4d6a7',2)
    # Rotate the original connected hand and forearm loops into the new bind pose.
    base=3 if s<0 else 9
    rot=Rotation.align_vectors([[0,-1,0]],[[s*.069,-.072,.087]])[0]
    def palm(p):
        q=rot.apply(p-[s*.2627,.6209,.1177])+[s*.146,.475,.001]
        return q,skin,(base+4,base+5,(.492-q[1])/.033)
    extract('body',lambda p:s*p[0]>.213 and p[1]<.682,palm)
# Scalp, low knot, swept asymmetric sections and loose temple wisps.
oval([-.011,.983,.028],[.019,.016,.017],'281d1b',2)
oval([0,.959,-.006],[.050,.049,.051],'271e20',2)
oval([-.009,.908,-.051],[.037,.036,.035],'241b1b',2)
for s in [-1,1]:
    for i in range(70):
        t=i/69
        c=random.choice(['322224','231b1c','20191c','41302b','312629','4b3831'])
        path=[(-.012,.979+.024*t,.051-.039*t),
              (s*.027,.977+.026*t+.005*s,.047-.036*t),
              (s*(.047+.005*t),.95+.038*t,.031-.046*t),
              (s*(.051-.012*t),.932+.03*t,-.005-.035*t),
              (s*.032,.915+.016*t,-.045),(-.008,.905,-.067)]
        path=np.array(path)+np.random.default_rng(i+100*s+120).normal(0,.0018,(6,3))
        lock(path,lambda u:.0008+.0039*sin(pi*u)**.45,c,2,.68,6,18)
    for i in range(12):
        a=rng(.045,.056)
        lock([(s*.034,.98,.04),(s*a,.948,.039),(s*(a+.004),.92,.029),(s*(a-.003),rng(.876,.911),.012)],lambda t:.00084*(1-t)+.00017,'392725',2,.7,5)
# Garment patterns. Coordinates are fractions of standing height.
rust=col('884830'); denim=col('394949'); edge='c08b58'
def torso(t,u):
    y=.464+.371*t
    a=tau*u
    w=np.interp(t,[0,.19,.41,.66,.83,.925,1],[.133,.121,.102,.115,.119,.127,.044])
    d=np.interp(t,[0,.3,.5,.71,.9,1],[.093,.086,.083,.098,.065,.044])
    fold=.002*sin(12*a+4*t)+.001*sin(21*a-5*t)+.003*sin(43*t+6*cos(a)+2*sin(a)+5*sin(a*3))*exp(-((t-.34)/.23)**2)
    x=(w+fold)*sin(a)
    z=(d+fold)*cos(a)+.013*exp(-((t-.71)/.145)**2)
    y+=.008*sin(3*a+1)*(1-t)**3
    front=min(u,1-u)
    cut=.028+.063*max(0,(t-.58)/.42)
    c=rust*(1+fold*15+.05*sin(a*5))
    if front<cut: c=col('42605a')*(.93+.07*cos(a*25))
    if abs(front-cut)<.009:c=col('603427')
    weight=(0,1,(y-.51)/.145)
    if y<.513 and cos(a)>0:
        weight=(0,3 if x<0 else 9,min(1,(.513-y)/.056)*min(1,cos(a)*2))
    return [x,y,z],c,weight
grid(46,100,torso)
def neckline(t,u):
    a=u*tau
    r=.051-.013*t
    return [r*sin(a),.823+.026*t-.007*cos(a),r*cos(a)-.002],col('364b43')*(.94+.06*sin(30*a)),1
grid(8,80,neckline)
for s in [-1,1]:
    base=3 if s<0 else 9
    def limb(t,u):
        y=.533+.283*t
        a=tau*u
        x=s*np.interp(t,[0,.4,.82,1],[.146,.141,.119,.097])
        w=np.interp(t,[0,.13,.42,.76,.9,1],[.031,.034,.042,.047,.042,.006])
        f=.002*sin(a*7+t*4)+.003*sin(45*t+3*cos(a)+s+3*sin(2*a+t))*exp(-((t-.28)/.3)**2)
        return [x+(w+f)*sin(a),y,(w*1.08+f)*cos(a)],rust*(1+f*26) if t>.13 else col('66382b'),(base+4,base+3,(y-.57)/.09)
    grid(36,32,limb)
    def leg(t,u):
        a=tau*u
        y=.051+.482*t
        w=np.interp(t,[0,.18,.48,.78,1],[.032,.039,.045,.054,.044])
        f=.0016*sin(9*a+5*t)+.003*sin(64*t+4*sin(a)+s+3*sin(2*a+4*t))*(.23+.82*exp(-((t-.46)/.12)**2)+.64*exp(-((t-.08)/.09)**2))
        weight=(base+1,base,(y-.22)/.115) if y<.44 else (base,0,(y-.443)/.097)
        return [s*(.061-.012*t)+(w+f)*sin(a),y,(1.19*w+f)*cos(a)+.005*sin(pi*t)],denim*(1+f*23),weight
    grid(47,32,leg)
    # Binding, turned collar and repaired pockets follow the actual jacket surface.
    def seam(t,u,off=.002):
        p,c,b=torso(t,s*u)
        return [p[0],p[1],p[2]+off]
    for j in range(2):
        lock([seam(t,.029+j*.008+.063*max(0,(t-.58)/.42)) for t in np.linspace(.39,1,25)],.001 if j else .002,edge if j else '502d21',1,n=5,steps=38)
    def panel(t,u):
        return seam(.32+.155*t,.058+.092*u,.003),col('73402c')*(.88+.22*t), (0,1,.56+.44*t)
    grid(13,16,panel,False)
    for j in range(9):
        lock([seam(.464,u,.005) for u in [.06+j*.01,.066+j*.01]],.0007,'dbb47d',1,n=4,steps=2)
    lock([(s*.006,.805,.062),(s*.032,.826,.045),(s*.043,.839,.006),(s*.031,.843,-.027),(0,.844,-.038)],.009,'653524',1,.67,10,22)
    # Worn turn-down collar, running stitch and one mismatched reinforcement.
    def lapel(t,u):
        angle=.034+.058*t+u*(.008+.055*t)
        return seam(.625+.362*t,angle,.008+.005*sin(pi*u)),col('723927')*(1+.27*u),1
    grid(20,7,lapel,False)
    if s<0:
        def patch(t,u):
            return seam(.089+.14*t+.014*u,.078+.082*u,.002),col('606457')*(1+.15*sin(u*15)),(0,3,max(0,.12-t))
        grid(10,9,patch,False)
        for j in range(7):
            lock([patch(.92,u)[0] for u in [j/7,j/7+.09]],.0009,'e8bd7a',0,n=4,steps=2)
    # Shoe last, rubber welt, wrapped canvas upper and crossed lacing.
    def shoe(t,u):
        a=tau*u
        w=np.interp(t,[0,.15,.4,.64,1],[.035,.037,.036,.032,.026])
        toe=np.interp(t,[0,.22,.45,.8,1],[.112,.114,.107,.038,.021])
        return [s*.061+w*sin(a),.078*t,(toe if cos(a)>0 else .042)*cos(a)],col('242223' if t<.19 else 'ad9069' if t<.24 else '534133'),base+2
    grid(15,32,shoe)
    for i in range(4):
        lock([(s*.061+x,.058-i*.004,.044+i*.009+.005*cos(x*90)) for x in [-.017,0,.017]],.0018,'b69872',base+2,n=6,steps=5)
# Export typed arrays for Godot's native ArrayMesh packer.
vtx=np.asarray(verts,dtype='<f4')
idx=np.asarray(tris,dtype='<i4')
normal=np.zeros_like(vtx[:,:3])
a,b,c=vtx[idx,:3].transpose(1,0,2)
cross=np.cross(c-a,b-a)
for k in range(3): np.add.at(normal,idx[:,k],cross)
normal/=np.maximum(1e-12,np.linalg.norm(normal,axis=1,keepdims=True))
# Bind-space pigment coordinates stay fixed when the actor turns or bends.
uv=vtx[:,:2].copy()
uv[head_count:,0]+=vtx[head_count:,2]*.47
face_mask=np.zeros(len(vtx))
face_mask[:head_count]=np.clip((vtx[:head_count,2]-.022)/.017,0,1)
with open(os.environ["KULSUM_RAW"],'wb') as out:
    for data in (vtx[:,:3]*1.68,normal,np.c_[vtx[:,3:6],face_mask],np.c_[vtx[:,6:8],np.zeros((len(vtx),2))].astype('<i4'),np.c_[1-vtx[:,8],vtx[:,8],np.zeros((len(vtx),2))],idx,uv):
        if data.dtype.kind=='f':data=data.astype('<f4')
        out.write(data.nbytes.to_bytes(4,'little'));out.write(data.tobytes())
print(len(vtx),len(idx))
