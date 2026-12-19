"""Reconcile a complete optional broad street-to-kitchen audit with the source registry."""
import argparse,collections,json,re,sys
from pathlib import Path
def parse(text,geo,rw):
    register=json.loads(geo.read_text())
    cohort={p[0]:(r[0],p[1]) for p,r in zip(register['homes'],register['register']) if r[2] and (not rw or r[0]==rw)}
    passed={};errors={};summary=None
    for line in text.splitlines():
        if line.startswith('KAV2_CENSUS '):
            if summary is not None:raise ValueError('multiple census summaries')
            summary=json.loads(line.split(' ',1)[1]);continue
        m=re.fullmatch(r'KAV2_HOME rw=(\d+) storeys=(\d+) key=(\d+) segment=(\d+) kitchen=ok return=ok',line)
        e=re.fullmatch(r'KAV2_HOME_FAILED rw=(\d+) storeys=(\d+) key=(\d+): (.+)',line)
        if not e and not m:continue
        if e:wr,f,k=map(int,e.groups()[:3]);value=e[4]
        else:wr,f,k,segment=map(int,m.groups());value=segment
        if k in passed or k in errors:raise ValueError(f'duplicate parcel report: {k}')
        if cohort.get(k)!=(wr,f):raise ValueError(f'unknown or incorrectly stratified parcel: {k}')
        (errors if e else passed)[k]=value
    complete=summary is not None and set(passed)|set(errors)==set(cohort)
    if summary is not None:
        if summary.get('rw')!=rw or summary.get('expected')!=len(cohort) or summary.get('checked_homes')!=len(passed)+len(errors) or summary.get('errors')!=len(errors) or summary.get('returns')!=len(passed):raise ValueError('log, registry and completion marker disagree')
    if complete and not errors and any(summary.get(k)!=len(passed) for k in ('contacts','opens','kitchens','returns')):raise ValueError('missing kitchen/door pass')
    return {'rw':rw,'registry_parcels':len(cohort),'returned_to_street':len(passed),'unvisited':len(cohort)-len(passed)-len(errors),
        'complete':complete,'failures':errors,'summary':summary}
if __name__=='__main__':
    a=argparse.ArgumentParser();a.add_argument('log',type=Path);a.add_argument('--rw',type=int,default=0,choices=range(10))
    a.add_argument('--geo',type=Path,default=Path(__file__).resolve().parents[1]/'geography/kelurahan.json')
    p=a.parse_args();r=parse(p.log.read_text(errors='replace'),p.geo,p.rw);print(json.dumps(r,indent=2))
    sys.exit(0 if r['complete'] and not r['failures'] else 1)
