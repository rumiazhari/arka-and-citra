"""Bake original tileable comic materials. NumPy, Pillow and SciPy.
Each set has two lossless RGBA textures. RGB pigment is sRGB, all other
channels are data. Alpha stores height in paint and roughness in relief.
"""
import json
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, distance_transform_edt

out=Path(__file__).resolve().parents[1]/'assets'/'kali-ink'
out.mkdir(exist_ok=True)
# metres per repeat, relief (mm), dry roughness, exposed metal fraction
spec={
    'Paint':(.8,2,.49,0), 'Limewash':(1.68,23,.83,0),
    'Brick':(1.68,26,.86,0), 'Concrete':(2.3,24,.81,0),
    'Ceramic':(1.2,7,.38,0), 'Clay':(1.8,43,.74,0),
    'Zinc':(1.62,34,.34,.81), 'Asphalt':(2.4,32,.83,0),
    'Wood':(1.4,7,.79,0), 'Glass':(1.5,.55,.14,0),
    'Fabric':(.95,5,.46,0), 'Leaf':(.36,1.8,.57,0),
    'Iron':(.72,2,.37,.84), 'Paver':(1.8,29,.79,0),
    'Soil':(.92,17,.94,0), 'Water':(2.8,25,.21,0), 'Rubber':(.55,3,.89,0)
}
def sat(a):return np.clip(a,0,1)
def ramp(a,b,t):
    r=sat((t-a)/(b-a))
    return r*r*(3-2*r)
def wave(x):return np.sin(x*2*np.pi)
def noise(nx,ny=None):
    ny=ny or nx
    r=rng.random((ny,nx),dtype=np.float32)
    return np.asarray(Image.fromarray(np.tile(r,(3,3))).resize((N,N),Image.Resampling.BICUBIC,
                      box=(nx,ny,nx*2,ny*2)))-.5
def blur(a,s):return gaussian_filter(a,s,mode='wrap')
def fissures(count,brick=False):
    # Branching pen strokes. Draw across opposite edges before computing
    # the distance to the cut, so grout and bevels wrap together.
    img=Image.new('L',(N,N))
    pen=ImageDraw.Draw(img)
    def limb(x,y,theta,n,width):
        for i in range(n):
            theta+=rng.uniform(-.7,.7)
            length=rng.uniform(.006,.034)*N
            a,b=x+np.cos(theta)*length,y+np.sin(theta)*length
            w=max(1,round(width*(1-i/n)*N/640))
            for u in (-N,0,N):
                for v in (-N,0,N):
                    pen.line((u+x,v+y,u+a,v+b),255,w)
            if width>1.8 and rng.random()<.16:
                limb(a,b,theta+rng.choice([-1,1]),rng.integers(3,10),1.3)
            x,y=a,b
    for _ in range(count):
        limb(*rng.uniform(0,N,2),rng.uniform(0,6.28),rng.integers(14,39),rng.uniform(2.6,5))
    if brick:
        # Split through a few bricks, following the bed joints at each turn.
        for width,points in [
            (4,[(.31,.23),(.33,.28),(.385,.30),(.39,.33),(.365,.37),(.429,.415),
                (.402,.442),(.43,.485),(.426,.503),(.482,.507),(.49,.55),
                (.53,.576),(.506,.62),(.546,.644),(.57,.714)]),
            (2,[(.429,.415),(.473,.40),(.48,.375),(.527,.36),(.534,.327)]),
            (2,[(.426,.503),(.358,.515),(.344,.58),(.312,.595),(.306,.61)]),
            (1,[(.506,.62),(.46,.618),(.426,.664),(.428,.716)])]:
            pen.line([(round(a*N),round(b*N)) for a,b in points],255,width,joint="curve")
    pad=18
    d=distance_transform_edt(np.pad(np.asarray(img)==0,pad,mode='wrap'))[pad:-pad,pad:-pad]
    return d.astype('float32')*640/N

def pen_marks(ao,cut):
    # Small bundles of tapered strokes. Choose their roots near a recess,
    # then let the nib run a short way out onto the bevel.
    shade=np.maximum(ramp(.025,.22,blur(1-ao,3.4)),ramp(.03,.26,blur(cut,5)))
    weight=shade**2
    roots=rng.choice(N*N,size=round(560*weight.mean()**.36),p=(weight/weight.sum()).ravel())
    size=3*N
    page=Image.new('L',(size,size))
    pen=ImageDraw.Draw(page)
    for root in roots:
        j,i=divmod(int(root),N)
        angle=-.91+rng.uniform(-.35,.34)
        dx,dy=np.cos(angle),np.sin(angle)
        spacing=rng.uniform(3.2,6.4)
        length=rng.uniform(7,20)
        for k in range(rng.integers(2,6)):
            shift=(k-1.5)*spacing
            a=i-dy*shift+rng.uniform(-2,2)
            b=j+dx*shift+rng.uniform(-2,2)
            l=length*rng.uniform(.56,1.18)
            w=rng.uniform(.43,1.12)
            bend=rng.uniform(-1,1)
            alpha=int(rng.integers(152,250))
            points=[(-.48,0),(-.17,w),(.5,bend),(-.13,-w)]
            for u in (-N,0,N):
                for v in (-N,0,N):
                    if not (-24<a+u<N+24 and -24<b+v<N+24):continue
                    pen.polygon([(3*(a+u+dx*t*l-dy*r),3*(b+v+dy*t*l+dx*r)) for t,r in points],alpha)
    marks=np.asarray(page.resize((N,N),Image.Resampling.LANCZOS))/255
    return marks*(.16+.84*ramp(.01,.45,blur(shade,3.5)))

def bake(name,scale,mm,rough,metal):
    cloud=noise(5);paint=noise(14,19);grit=noise(N//3)
    dust=noise(77);grain=noise(N)
    fleck=ramp(.23,.47,grit+.46*dust+.2*grain)
    chip=ramp(.24,.38,paint+.29*dust+.21*grit+.33*cloud)
    warm=paint*.14+cloud*.23
    h=.73+.032*dust+.018*grit
    r=rough+.10*cloud+.09*dust
    tone=.93+.14*cloud+.11*paint+.068*grit
    ink=np.zeros_like(x);accent=0
    if name in ('Brick','Limewash','Paver','Ceramic'):
        # Rounded corners, chipped arrises, alternating courses.
        cols,rows={'Brick':(7,18),'Limewash':(7,18),'Paver':(8,16),'Ceramic':(5,5)}[name]
        irregular=.12 if name=='Ceramic' else 1
        v=rows*(y+irregular*(.004*cloud+.003*paint+.0018*dust+.001*grit))
        u=cols*(x+irregular*(.005*cloud+.004*paint+.002*dust+.001*grit))
        if name!='Ceramic':u+=.5*(np.floor(v)%2)
        table=rng.uniform(-1,1,(rows,cols)).astype('float32')
        tile=table[np.floor(v).astype(int)%rows,np.floor(u).astype(int)%cols]
        a=(.5-abs(u%1-.5))*scale/cols
        b=(.5-abs(v%1-.5))*scale/rows
        radius=.012 if name!='Ceramic' else .005
        edge=radius-np.hypot(np.maximum(0,radius-a),np.maximum(0,radius-b))
        edge-=irregular*(.004*chip+.003*fleck)
        face=ramp(.001,radius,edge)
        seam=1-ramp(.001,.005,edge)
        h=.16+.52*face+.064*tile+.06*dust+.04*grit-.065*fleck
        ink=.95*seam+.51*(1-face)
        accent=.17*ramp(.006,.011,edge)*(1-ramp(.012,.019,np.minimum(a,b)))
        tone=.92+.13*tile+.09*paint+.14*grit
        if name!="Limewash":warm+=tile*.35
        if name=='Paver':
            h+=.13*face-.088*chip
            tone-=.13*chip
        if name=='Limewash':
            loss=ramp(.27,.34,.64*cloud+.56*paint+.2*dust+.14*grit)
            h=h*.76*loss+(.86+.09*dust+.07*grit)*(1-loss)
            ink=ink*loss+.89*4*loss*(1-loss)
            accent*=loss
            tone=tone*(1-.28*loss)
            warm+=1.7*loss
        r+=.13*seam
    if name in ('Concrete','Brick','Limewash','Paver','Asphalt','Ceramic'):
        d=fissures({'Asphalt':7,'Concrete':5,'Ceramic':1}.get(name,3),name=='Brick')
        cut=1-ramp(0,3.6,d)
        if name=='Asphalt':
            h+=.19*grit+.12*grain-.29*fleck+.076*paint
            tone+=.27*grit+.13*grain+.23*fleck-.13*chip
            ink+=.35*ramp(.31,.46,-grit+.22*grain)
            r-=.21*chip
        elif name=='Concrete':
            h+=.068*grit-.31*chip-.16*fleck
            ink+=.47*4*chip*(1-chip)+.36*fleck
            tone-=.28*chip
        ink=np.maximum(ink,1-ramp(.23,1.74,d))
        h-=.57*cut
        accent+=.21*ramp(1,2.2,d)*(1-ramp(2.4,4,d))
    elif name in ('Zinc','Iron','Paint','Rubber'):
        rust=ramp(.22,.38,paint+.46*noise(36,5)+.33*grit)
        run=noise(120,6)
        if name=='Zinc':
            # V runs downslope. Moisture collects along two sheet laps
            # and travels in selected troughs, breaking up at the lower hem.
            rib=wave(18*x)
            valley=ramp(.22,.91,-rib)
            seam=1-ramp(.006,.043,abs((2*x-.25+.5)%1-.5))
            hem=1-ramp(.002,.034,np.minimum(y,1-y))
            runoff=.75*noise(18,3)+.42*noise(54,6)+.21*run+.12*grit
            rust=ramp(.32,.58,.44*valley+.46*seam+.38*hem+runoff+.08*dust)
            rust*=sat(valley+seam+hem)
            h=.53+.38*rib+.04*run-.085*rust+.04*seam
            tone+=.14*rib+.13*run
            ink+=.68*ramp(.92,1,-rib)+.76*seam**3+.68*hem**4+.39*rust*(1-rust)*4
        else:
            h+=.08*run-.22*rust
            tone+=.17*run
            ink+=.64*rust*(1-rust)*4+.22*fleck
        if metal:
            warm+=1.88*rust
            r+=.5*rust
            tone-=.23*rust
    elif name=='Clay':
        u=x*10+.025*dust
        roll=wave(u)
        course=(y*6+.02*paint-.033*roll)%1
        lap=1-ramp(.008,.072,np.minimum(course,1-course))
        tile=rng.uniform(-1,1,(6,10))[np.floor(y*6+.02*paint-.033*roll).astype(int)%6,
                                         np.floor(u+.25).astype(int)%10]
        h=.255+.206*roll+.47*course-.084*lap+.024*tile
        tone+=.15*roll+.09*course+.10*tile
        ink+=.94*ramp(.79,.995,-roll)+.98*lap
        accent=.2*ramp(.89,1,roll)+.22*ramp(.88,.94,course)*(1-lap)
    elif name=='Wood':
        grainline=.5+.5*wave(27*x+1.7*noise(7,3)+.82*noise(18,4)+.12*grit)
        split=ramp(.28,.44,noise(119,7)+.13*grit)
        h-=.18*grainline+.38*split
        tone-=.23*grainline
        ink+=.41*ramp(.88,.99,grainline)+.76*split
        warm+=.22
    elif name=='Glass':
        streak=noise(120,6)
        h+=.18*streak
        tone+=.12*streak+.21*ramp(.8,.89,wave(3*x-2*y))
        r+=.27*chip
    elif name=='Fabric':
        fold=wave(6*x+noise(5,3)*.54)
        h+=.19*fold+.041*wave(89*x)*wave(90*y)
        ink+=.77*ramp(.965,1,wave(2*x))+.45*ramp(.96,1,-fold)
        tone+=.11*fold
        r-=.13*fold
    elif name=='Leaf':
        vein=ramp(.79,.99,wave(11*y+abs(x-.5)*9))
        h+=.22*vein
        ink+=.42*vein
    elif name=='Soil':
        h+=.21*dust+.2*grit-.28*chip
        ink+=.52*chip+.31*fleck
    elif name=='Water':
        swell=wave(y*16+.82*noise(7,12))
        h=.48+.19*swell+.25*paint+.22*noise(27,53)
        ink+=.52*ramp(.93,1,swell)*chip
        tone+=.14*swell

    h=sat(h)
    basin=np.maximum(0,blur(h,N*.012)-h)
    ao=sat(1-1.24*basin-.29*sat(.78-h))
    if name in ('Brick','Paver','Limewash','Asphalt','Concrete','Ceramic'):
        ink=sat(ink+.88*pen_marks(ao,cut))
    elif name in ('Clay','Zinc'):
        ink=sat(ink)
    else:
        strokes=ramp(.68,.98,wave(61*x+43*y+.84*paint+.15*dust))
        cross=ramp(.71,.97,wave(39*x-69*y+.56*paint+.18*dust))
        shadow=sat(.17-1.6*cloud-.75*paint+basin*3)
        if name in ("Water","Glass","Iron"):shadow*=.45
        ink=sat(ink+.78*shadow*strokes+.76*shadow**2*cross)
    tone+=accent+.052*np.sign(paint+.2*grit)+.03*np.sign(dust)
    rgb=np.stack((tone+.19*warm,tone-.13*warm,tone-.27*warm),axis=2)
    rgb=sat(rgb)*(1-ink[...,None])+np.array([.052,.042,.067])*ink[...,None]
    # Height is positive outwards, V increases down the stored image.
    z=blur(h,.68)
    slopes=[(np.roll(z,1,i)-np.roll(z,-1,i))*(N/scale)*mm*.0005 for i in (1,0)]
    factor=.5/np.sqrt(1+slopes[0]**2+slopes[1]**2)
    relief=np.stack((.5+factor*slopes[0],.5+factor*slopes[1],ao,sat(r)),axis=2)
    for suffix,data in [('paint',np.dstack((rgb,h))),('relief',relief)]:
        tex=Image.fromarray(np.rint(sat(data)*255).astype('uint8'))
        tex.save(out/f'{name}-{suffix}.webp',lossless=True,method=3,exact=True)

for i,(name,params) in enumerate(spec.items()):
    N=640 if name in ('Clay','Zinc','Brick','Limewash','Concrete','Asphalt','Paver') else 320
    rng=np.random.default_rng(2411+i)
    y,x=np.mgrid[:N,:N].astype('float32')/N
    bake(name,*params)
    print(name,flush=True)
(out/'surfaces.json').write_text(json.dumps(spec,indent=2)+'\n')
