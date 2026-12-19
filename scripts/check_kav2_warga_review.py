"""Verify supplementary real-time crowd observations; pixels alone cannot prove an NPC moved."""
import argparse,json,hashlib
from pathlib import Path
from PIL import Image,ImageChops
PLACES=('beras-utara','bilas-selatan')
def verify(log,images=None):
    rows={};digest=set();end=0;changes={}
    for line in log.read_text(errors='replace').splitlines():
        if line=='KAV2_WARGA stops=2 phases=4 normal_physics=on':end+=1
        if any(x in line for x in ('SCRIPT ERROR:','^ERROR:','SHADER ERROR:')) or line.startswith('ERROR:'):raise ValueError(line)
        if not line.startswith('KAV2_WARGA_FRAME '):continue
        r=json.loads(line.split(' ',1)[1]);key=(r['place'],r['phase']);name=f'warga-{key[0]}-{key[1]}.png'
        if key in rows or key[0] not in PLACES or key[1] not in [1,2] or name!=r['file']:raise ValueError(f'unexpected frame {key}')
        if len(r['eye'])!=3 or not 0<=r['frustum_only']<=r['live']<=54 or not 0<=r['moving_in_frustum']<=min(r['frustum_only'],r['local_moved']) or not 0<=r['natural_yard_workers']<=r['live']:raise ValueError('invalid crowd counters')
        if r['t']<(.9 if key[1]==1 else 2.4) or r['live']<1 or (key[1]==2 and r['local_moved']<1):raise ValueError('ordinary physics did not advance')
        if images is not None:
            with Image.open(images/name) as raw:
                if raw.format!='PNG' or raw.size!=(1056,672):raise ValueError(name)
                pix=raw.convert('RGB');h=hashlib.sha256(pix.tobytes()).digest()
                if h in digest:raise ValueError('duplicate raw rendered pixels')
                digest.add(h)
        rows[key]=r
    if end!=1 or len(rows)!=4:raise ValueError('missing observations')
    for place in PLACES:
        a,b=(rows[place,p] for p in [1,2])
        if max(abs(x-y) for x,y in zip(a['eye'],b['eye']))>.01 or b['t']-a['t']<1.3:raise ValueError('camera moved or period too short')
        if images is not None:
            with Image.open(images/a['file']) as l,Image.open(images/b['file']) as r:
                box=ImageChops.difference(l.convert('RGB'),r.convert('RGB')).getbbox()
                if box is None:raise ValueError('no visual change during real gameplay')
        changes[place]=dict(seconds=b['t']-a['t'],physical_movers=b['local_moved'],movers_within_frustum=b['moving_in_frustum'],
            natural_workers_on_specific_yard=b['natural_yard_workers'])
    return changes
if __name__=='__main__':
    a=argparse.ArgumentParser();a.add_argument('log',type=Path);a.add_argument('--images',type=Path)
    args=a.parse_args();print(json.dumps(verify(args.log,args.images),indent=2))
