"""Validate visited semantic service areas, independently from the set selected at runtime."""
import argparse,json,sys
from pathlib import Path
ROLES=("RUMAH","WARTEG","CUCI MOTOR","KOPI • ES","PANGKAS","TOKO BERAS","LAUNDRY","JAHIT","MIE AYAM","BENGKEL","PULSA","AIR ISI ULANG","KUE BASAH","WARUNG","PASAR SORE","KANTOR KELURAHAN","MUSALA","SD NEGERI","POS RW","PUSKESMAS","BALAI WARGA","APOTEK","RUMAH BACA")
def check(log,geo,full=False,preference=0):
    m=json.loads(geo.read_text());allrows=[(h[0],h[2],r[0],r[2]) for h,r in zip(m['homes'],m['register'])]
    if full:expect=[(k,u,w) for k,u,w,f in allrows if not f and (preference==0 or preference==w)]
    else:
        expect=[]
        for use in range(1,23):
            candidates=sorted((k,u,w) for k,u,w,f in allrows if u==use and (use>=14 or w==(use-1)%9+1))
            expect.append(candidates[len(candidates)//2])
    need={k:(u,w) for k,u,w in expect};result={};summary=None
    for line in log.read_text(errors='replace').splitlines():
        if line.startswith('KAV2_SERVICE_FAILED ') or 'ERROR:' in line:raise ValueError(line)
        if line.startswith('KAV2_SERVICES '):
            if summary is not None:raise ValueError('duplicate summary')
            summary=json.loads(line.split(' ',1)[1]);continue
        if not line.startswith('KAV2_SERVICE '):continue
        r=json.loads(line.split(' ',1)[1]);k=r['key'];u=r['use']
        kind=('Dapur' if u==0 else 'Usaha' if u<14 else {14:'Lapak',16:'Sajadah',17:'Kelas',19:'Daftar',21:'Obat',22:'Buku'}.get(u,'Loket'))
        if k in result or need.get(k)!=(u,r['rw']) or r['bay']!=kind or not r['returned'] or r['role']!=ROLES[u] or r['path_points']<2 or r['approach']<1:raise ValueError(f'wrong use, household or route: {k}')
        result[k]=r
    if set(result)!=set(need) or not summary:raise ValueError('incomplete service sample')
    if summary['errors'] or any(summary[k]!=len(need) for k in ('expected','visited','contacts','opens','service_pads','returns')):raise ValueError('bad service sweep summary')
    if set(summary['wards'])!={w for _,_,w in expect} or summary['uses']!=len({u for _,u,_ in expect}):raise ValueError('wrong civic/ward coverage')
    return dict(summary=summary,cases=result)
if __name__=='__main__':
    a=argparse.ArgumentParser();a.add_argument('log',type=Path);a.add_argument('--full',action='store_true');a.add_argument('--rw',type=int,default=0)
    a.add_argument('--geo',type=Path,default=Path(__file__).resolve().parents[1]/'geography/kelurahan.json');ns=a.parse_args()
    print(json.dumps(check(ns.log,ns.geo,ns.full,ns.rw),indent=2))
