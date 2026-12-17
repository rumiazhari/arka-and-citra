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
    if name=="Zinc":
        # Compare rusty pixels in the troughs and on the crests.
        phase=np.sin(2*np.pi*18*np.arange(height.shape[1])/height.shape[1])
        rust=paint[:,:,0]-paint[:,:,2]>56
        assert rust[:,phase<-.5].mean()>rust[:,phase>.5].mean()+.15,"Check zinc drainage"
    if name=="Clay":
        assert depth>36 and height.std()>48,"Weak roof tile relief"
        y,x=np.indices(height.shape)/height.shape[0]
        lap=(6*y-.033*np.sin(20*np.pi*x))%1
        pigment=paint[:,:,:3].mean(axis=2)
        assert pigment[(lap<.04)|(lap>.96)].mean()<.55*pigment[(lap>.15)&(lap<.85)].mean(),"Missing tile laps"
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
    def edges(frame):
        lum=frame.mean(axis=2)
        return np.maximum(np.abs(np.diff(lum,axis=1))[:-1,:],np.abs(np.diff(lum,axis=0))[:,:-1])

    for name in ("bata","aspal","konblok","pasar","seng","atap"):
        dry=capture(name)
        wet=capture(name+"-wet")
        assert wet.shape==dry.shape,name
        assert np.abs(dry-wet).mean()>3,(name,"Rain not visible")
        # Silhouettes should stay put even when albedo and the sky change.
        assert np.corrcoef(edges(dry).ravel(),edges(wet).ravel())[0,1]>.52,(name,"Camera mismatch")
        if name=="aspal":
            # Shaded road in the distance, left of the closest pedestrian.
            # A false depth edge used to fill this entire strip with black.
            h,w=dry.shape[:2]
            for frame in (dry,wet):
                strip=frame[round(.292*h):round(.349*h),round(.045*w):round(.162*w)]
                assert np.median(strip)>40,"Black band at grazing incidence"
        if name in ("aspal","konblok"):
            road=(wet-dry)[dry.shape[0]//2:,:,:].mean(axis=2)
            assert (road>12).mean()>.02 and (road<-12).mean()>.1,(name,"Check pooling and damp relief")
    diff=np.abs(capture("bata")-capture("bata-normal"))
    assert np.mean(diff[:,diff.shape[1]//2:,:]>10)>.02,"Brick proof does not show a change with POM"
    print('Verified six dry/wet camera pairs and the dry brick POM control')
