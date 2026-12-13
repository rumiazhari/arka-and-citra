"""Generate periodic scalar fields for P04. Requires NumPy and Pillow.
R: pigment density, G: microheight, B: roughness variation. Linear data.
"""
from pathlib import Path
import numpy as np
from PIL import Image

out = Path(__file__).resolve().parents[1]/'assets'/'surfaces'
out.mkdir(exist_ok=True)
rng = np.random.default_rng(401)
size = 1024
v,u = np.mgrid[:size,:size].astype('float32')/size
def field(nx,ny):
    a = rng.random((ny,nx),dtype=np.float32)
    # Wrapped cubic reconstruction for continuous boundaries.
    img = Image.fromarray(np.tile(a,(3,3)))
    return np.asarray(img.resize((size,size),Image.Resampling.BICUBIC,
                                  box=(nx,ny,2*nx,2*ny)))-.5

def wave(q):
    return np.sin(q*2*np.pi)

def save(name,c,h,r):
    data=np.stack([c,h,r],axis=2)
    img=Image.fromarray(np.clip(128+data*195,0,255).astype('uint8'))
    img.save(out/(name+'.webp'),quality=92,method=5)

cloud=field(6,7)
run=field(84,6)
sand=field(370,370)
pits=np.maximum(0,sand-.29)
flake=field(25,28)+.4*cloud+.19*sand
save('Limewash',.58*cloud+.29*flake+.32*run,.36*flake-.72*pits,.46*run+.25*cloud)
save('Brick',field(17,40)*.65+run*.31,.5*field(94,79)-pits,flake*.56)
save('Concrete',cloud*.38+field(48,32)*.36-pits,sand*.27-1.6*pits,cloud*.7)
vein=np.exp(-abs(wave(u+2*v+cloud*.48+flake*.07))*26)
save('Ceramic',cloud*.3-.28*vein,.085*flake,run*.24+vein*.35)
save('Clay',field(12,28)*.6+run*.42,.27*run+.22*sand,cloud*.6+pits)
rib=wave(18*u)
save('Zinc',run*.6+field(9,2)*.39,.36*rib+.08*sand,run*.68)
stone=field(288,297)
save('Asphalt',stone*.68+pits*.85+cloud*.28,stone*.68-.5*pits,cloud*.36+stone*.46)
grain=wave(u*36+.47*field(7,4)+.24*wave(v))
save('Wood',.23*grain+run*.57,.14*grain+.4*run,run*.45)
save('Glass',.12*run+.1*cloud,.034*cloud,.6*run+.3*cloud)
weave=wave(164*u)*wave(164*v)
save('Fabric',.19*weave+.38*cloud,.34*weave,cloud*.58)
ribs=np.maximum(0,wave(v*18+abs(u-.5)*12))**9
save('Leaf',cloud*.5+ribs*.18,.36*ribs+.18*cloud,cloud*.45)
save('Iron',flake*.61,.28*flake-pits,run*.52+flake*.28)
