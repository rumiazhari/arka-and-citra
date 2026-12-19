"""Reconcile all experimental street→kitchen→street runs, never turn a retry into a primary pass."""
import argparse,json,re
from pathlib import Path
from check_kav2_census import parse
PASS=re.compile(r'^KAV2_HOME rw=(\d+) storeys=(\d+) key=(\d+) segment=(\d+) kitchen=ok return=ok$')
FAIL=re.compile(r'^KAV2_HOME_FAILED rw=(\d+) storeys=(\d+) key=(\d+): (.+)$')
APP=re.compile(r'^KAV2_HOME_APPROACH id=(\d+) street_segment=(\d+) route_points=(\d+) direct=(True|False) face_street=(True|False)$')
def report(geo,primary,replays,scope=range(1,10)):
    data=json.loads(geo.read_text());reg={h[0]:(r[0],h[1]) for h,r in zip(data['homes'],data['register']) if r[2] and r[0] in scope}
    wards={};strict=set();issues={};restored={};meters=0
    for f in primary:
        txt=f.read_text(errors='replace');lines=[x for x in txt.splitlines() if x.startswith('KAV2_CENSUS ')]
        if len(lines)!=1:raise ValueError(f'{f}: missing or multiple native summaries')
        ward=json.loads(lines[0].split(' ',1)[1])['rw']
        if ward not in scope or ward in wards:raise ValueError(f'unexpected/duplicate primary ward: {ward}')
        result=parse(txt,geo,ward)
        if not result['complete']:raise ValueError(f'incomplete primary coverage: RW{ward}')
        ids={int(m.group(3)) for line in txt.splitlines() if (m:=PASS.fullmatch(line))}
        if strict.intersection(ids):raise ValueError('duplicate primary keys')
        strict.update(ids);issues.update({int(k):v for k,v in result['failures'].items()})
        wards[ward]=dict(primary_pass=len(ids),initial_fail=len(result['failures']),registry=result['registry_parcels'])
        meters+=result['summary']['walked']
    if set(wards)!=set(scope) or set(reg)!=strict|set(issues):raise ValueError('primary scope does not cover unique registered parcels')
    for f in replays:
        lines=f.read_text(errors='replace').splitlines();passrows={};approaches={};failrows={};summ=[]
        for line in lines:
            if m:=PASS.fullmatch(line):target=passrows;k=int(m[3]);v=(int(m[1]),int(m[2]),int(m[4]))
            elif m:=FAIL.fullmatch(line):target=failrows;k=int(m[3]);v=(int(m[1]),int(m[2]),m[4])
            elif m:=APP.fullmatch(line):target=approaches;k=int(m[1]);v=dict(segment=int(m[2]),points=int(m[3]),direct=m[4]=='True',facing=m[5]=='True')
            else:
                if line.startswith('KAV2_CENSUS '):summ.append(json.loads(line.split(' ',1)[1]))
                continue
            if k in target:raise ValueError(f'duplicate targeted evidence: {k}')
            target[k]=v
        if len(summ)!=1 or set(passrows)&set(failrows) or set(approaches)!=set(passrows):raise ValueError(f'{f}: malformed targeted evidence')
        s=summ[0];tried=set(passrows)|set(failrows)
        if tried-set(issues) or tried&set(restored):raise ValueError('targeted run relabels a primary pass or a previously resolved parcel')
        if s['rw']!=0 or s['expected']!=len(tried) or s['checked_homes']!=len(tried) or s['errors']!=len(failrows) or s['returns']!=len(passrows):raise ValueError('targeted IDs or outcomes disagree with marker')
        if not all(len(passrows)<=s[x]<=len(tried) for x in ['contacts','opens','kitchens']):raise ValueError('targeted run missing actual use/contact')
        for k,v in (passrows|failrows).items():
            if v[:2]!=reg[k]:raise ValueError(f'incorrect replay identity: {k}')
        for k,v in passrows.items():
            a=approaches[k]
            if a['segment']!=v[2] or a['points']<1 or a['direct']!=(a['points']==1):raise ValueError(f'wrong replay geometry: {k}')
            restored[k]=dict(rw=v[0],storeys=v[1],initial_error=issues[k],**a)
        meters+=s['walked']
    unresolved={k:v for k,v in issues.items() if k not in restored}
    return dict(registered_parcels=len(reg),primary_pass=len(strict),initial_straight_path_failures=len(issues),
        recovered_via_physical_replay=len(restored),unique_completed=len(strict)+len(restored),unresolved=unresolved,
        coverage_complete=not unresolved,logged_successful_segment_metres=round(meters,2),wards=wards,replays=restored)
if __name__=='__main__':
    a=argparse.ArgumentParser();a.add_argument('--geo',type=Path,default=Path(__file__).resolve().parents[1]/'geography/kelurahan.json')
    a.add_argument('--primary',nargs='+',type=Path,required=True);a.add_argument('--replay',nargs='*',type=Path,default=[])
    a.add_argument('--source',required=True,help='pinned Git SHA copied from the census input record')
    args=a.parse_args()
    if not re.fullmatch(r'[0-9a-f]{40}',args.source):a.error('full commit SHA required')
    result=report(args.geo,args.primary,args.replay);result['source_revision']=args.source
    print(json.dumps(result,indent=2,sort_keys=True))
    raise SystemExit(0 if result['coverage_complete'] else 1)
