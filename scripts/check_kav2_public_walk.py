"""Run real Godot near-view streaming and walk every public court roundtrip.

Usage: python scripts/check_kav2_public_walk.py --godot /path/to/Godot --outdir /tmp/kav2-proof
Requires the project's imported, restored, built Mono/.NET project.
"""
from argparse import ArgumentParser
from pathlib import Path
import re,subprocess
p=ArgumentParser(description=__doc__);p.add_argument('--godot',required=True);p.add_argument('--outdir',type=Path,required=True)
p.add_argument('--shards',type=int,default=8,choices=range(6,17))
p.add_argument('--timeout',type=int,default=180)
a=p.parse_args()
root=Path(__file__).resolve().parents[1]
a.outdir.mkdir(exist_ok=True,parents=True); seen=set();measured=0;targets=set()
for i in range(1,a.shards+1):
    file=a.outdir/f'public-{i:02d}.log'
    cmd=[a.godot,'--headless','--log-file',str(file.resolve()),'--path',str(root),'--',
         '--kelurahan','--cek-kelurahan','--first-person','--wet','--quality=low',f'--cek-kav2-public={i}/{a.shards}']
    run=subprocess.run(cmd,timeout=a.timeout,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True)
    m=re.search(r'^KAV2WALK pecahan=(\d+)/(\d+) total=(\d+) yard=([\d,]+) titik=(\d+) pulang=ok$',run.stdout,re.M)
    if run.returncode or not m or 'KELURAHAN lokasi=12 gang_pasar=terbuka' not in run.stdout:
        raise RuntimeError(f'Godot shard {i} failed: {file}\n{run.stdout[-900:]}')
    si,n,total,ids,num=m.groups(); listids=list(map(int,ids.split(',')));targets.add(int(total))
    if int(si)!=i or int(n)!=a.shards or seen.intersection(listids) or len(listids)!=len(set(listids)):
        raise RuntimeError(f'duplicate or out-of-order court census: {file}')
    seen.update(listids);measured+=int(num);print(m.group(0),flush=True)
if targets!={len(seen)} or len(seen)<48 or measured<len(seen):
    raise RuntimeError(f'Incomplete walks: {len(seen)} of {targets}; {measured} slots')
print(f'KAV2PUBLIC kunjungan={len(seen)} titik={measured} pulang={len(seen)}')
