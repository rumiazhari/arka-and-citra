"""Check the source maps and optionally the captures made with --gambar-material."""
import json
from pathlib import Path
import sys
import numpy as np
from PIL import Image

assets=Path(__file__).resolve().parents[1]/"assets/kali-ink"
specs=json.loads((assets/"surfaces.json").read_text())
for name,(width,depth,rough,metal) in specs.items():
    def channels(suffix):
        path=assets/f"{name}-{suffix}.webp"
        importer=path.with_suffix(".webp.import").read_text()
        for setting in ("mipmaps/generate=true","compress/normal_map=2","process/fix_alpha_border=false","compress/mode=0"):
            assert setting in importer,(name,setting)
        return np.asarray(Image.open(path),dtype=np.float32)
    paint=channels("paint")
    relief=channels("relief")
    assert paint.shape==relief.shape and paint.shape[2]==4,name
    assert np.all(paint.std(axis=(0,1))>1) and np.all(relief.std(axis=(0,1))>.25),name
    assert width>0 and depth>0 and 0<rough<=1 and 0<=metal<=1,name
    height=paint[:,:,3]
    for axis in (0,1):
        slope=np.roll(height,1,axis)-np.roll(height,-1,axis)
        normal=relief[:,:,1-axis]
        assert np.corrcoef(slope.flatten(),normal.flatten())[0,1]>.60,(name,axis)
    if name in ("Brick","Concrete","Paver","Asphalt"):
        low=height<np.percentile(height,15)
        assert relief[low,2].mean()<relief[~low,2].mean(),name
print(f'{len(specs)} valid map pairs')
if len(sys.argv)>1:
    def capture(name):
        frame=np.asarray(Image.open(Path(sys.argv[1])/f"{name}.png"),dtype=np.float32)[:,:,:3]
        assert frame.std()>10,name
        return frame
    for name in ("aspal","konblok","pasar","seng","atap"):
        capture(name)
    diff=np.abs(capture("bata")-capture("bata-normal"))
    assert np.mean(diff[:,diff.shape[1]//2:,:]>10)>.02,"Brick proof does not show a change with POM"
    print('Captured both brick variants and all five district views')
