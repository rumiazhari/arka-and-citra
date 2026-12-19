"""Validate actual engine evidence, cross-check poses/route, pair baseline vs candidate.
Metrics quantify differences only; they cannot judge if the art improved.
"""
import argparse, hashlib, json, math, re
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageStat

EXPECTED=('rumah-dari-ambang','kelokan-gang','lapak-reparasi','fasad-dari-gang',
          'gang-ke-pasar','ambang-pasar','pasar-dari-ambang')
def require(ok,msg):
    if not ok: raise ValueError(msg)
def validate_poses(poses):
    require(tuple(p.get('view') for p in poses)==EXPECTED,'missing/extra/reordered named viewpoints')
    for p in poses:
        require(all(isinstance(p[k],(float,int)) and math.isfinite(p[k]) for k in ('x','y','z','eye','fx','fy','fz','fov')),f'bad number: {p}')
        require(1.1<=p['eye']<=1.90 and 67.99<=p['fov']<=68.01,f'not player camera: {p}')
        require(abs(sum(p[a]**2 for a in ('fx','fy','fz'))-1)<.001,f'not unit forwards: {p}')
    return poses
def validate_route(r):
    require(r['spawns']==1 and r['steps']>=950 and 175<r['distance']<245, f'incomplete player sweep: {r}')
    require(r['waypoints']==42 and r['returned'] is True and r['stops']==len(EXPECTED), f'not a continuous return: {r}')
    require(r['closed_contacts']==r['entries']==r['exits']==3,f'bad door negative controls: {r}')
def check_alignment(a,b):
    validate_poses(a);validate_poses(b)
    for p,q in zip(a,b):
        require(all(abs(p[k]-q[k])<=tol for k,tol in [('x',.015),('z',.015),('y',.025),('eye',.015),
                ('fx',.004),('fy',.004),('fz',.004),('fov',.02)]),f"pose drift: {p['view']}")
def logs(path):
    parsed=path.read_text(encoding='utf-8',errors='replace').splitlines()
    require(not any(any(t in line for t in ('SCRIPT ERROR:','SHADER ERROR:','Unhandled exception','ERROR:')) for line in parsed),f'engine errors: {path}')
    p=validate_poses([json.loads(line[10:]) for line in parsed if line.startswith('KAV2_POSE ')])
    routes=[json.loads(line[11:]) for line in parsed if line.startswith('KAV2_ROUTE ')]
    require(len(routes)==1,'missing/duplicate completed route')
    validate_route(routes[0]);return p,routes[0]
def read_run(folder):
    poses,route=logs(folder/'render-route.log')
    p2,r2=logs(folder/'route.log');check_alignment(p2,poses)
    require(r2==route,'render traversed a different route')
    files={};digests=set()
    for v in EXPECTED:
        f=folder/f'kav2-{v}.png'
        with Image.open(f) as src:
            require(src.format=='PNG' and src.size==(1056,672),f'bad frame {v}')
            im=src.convert('RGB')
        require(max(ImageStat.Stat(im).stddev)>5,f'blank {v}')
        h=hashlib.sha256(im.tobytes()).hexdigest()
        require(h not in digests,f'duplicate pixels {v}');digests.add(h);files[v]=h
    return dict(source_sha=(folder/'commit.txt').read_text().strip(),poses=poses,route=route,frames=files)
def validate_signals(text):
    def one(name):
        rows=[l[len(name)+1:] for l in text.splitlines() if l.startswith(name+' ')]
        require(len(rows)==1,f'missing or repeated {name}')
        return dict(re.findall(r'([\w-]+)=([^\s]+)',rows[0]))
    def nz(d,*keys):
        require(all(float(d.get(k,0))>0 for k in keys),f'empty domains: {keys}')
    streets=one('KAV2STREETS');nz(streets,'covers','inlets','source_mouths','recasts','triangles','batches')
    require(int(streets['alleys'])==1356 and int(streets['rt'])==106 and int(streets['aprons'])>=106 and float(streets['length_m'])>=48000 and float(streets['min_dry'])>=.82,'incomplete road construction')
    mass=one('KAV2_MASSING');families=('polos','teritis','angin','anjung_seng','anjung_papan','loggia');nz(mass,*families)
    require(sum(int(mass[k]) for k in families)==int(mass['persil'])==13510 and int(mass['mesh_teruji'])>=10,'facade cohort or mesh audit incomplete')
    social=one('KAV2SOCIAL');nz(social,'baru','kios','duduk','cuci','kerja','baca','slot')
    require(int(social['ruang_aktif'])>=48,'insufficient activity pockets')
    room=one('KAV2_ROOM_MESH');nz(room,'dapur-rendah','lemari-sekat','mesin-jahit','tikar-keluarga')
    crowd=one('KAV2_CROWD');nz(crowd,'pemakaian_uji')
    require(int(crowd['stasiun'])==int(social['slot']),'resident slots differ from social spaces')
    require('KAV2_MATERIAL mesh_channels=3 ground_height=ok wind_uv=ok' in text.splitlines(),'candidate shader channels not checked')
    return {'streets':streets,'massing':mass,'social':social,'interior':room,'residents':crowd}
DISTRICT_STOPS=(6205,5429,5731,5935,4892,5409,6184,6031,374,228,329,478,6188)
def validate_district(points,r):
    require(tuple(p[0] for p in points)==tuple(range(1,len(DISTRICT_STOPS)+1)), 'district leg missing/reordered')
    require(tuple(p[1] for p in points)==DISTRICT_STOPS,'district anchor changed')
    require(all(a[2]<b[2] for a,b in zip(points,points[1:])) and points[-1][2]==r['edges'],'bad checkpoint edges')
    require(r['spawns']==1 and r['rw']==9 and r['bridges']==2 and r['returned'] is True, f'incomplete RW/bridge circuit: {r}')
    require(r['edges']>=500 and 480<=r['unique_nodes']<=r['edges'] and r['steps']>=7600 and 2600<r['distance']<3000,f'incomplete 2.7km circuit: {r}')
def read_district(file):
    s=file.read_text(encoding='utf-8',errors='replace').splitlines()
    require(not any('ERROR:' in line or 'Unhandled exception' in line for line in s),'district engine error')
    matches=[re.fullmatch(r'KAV2_WARD_STOP leg=(\d+) junction=(\d+) edges=(\d+)',l) for l in s if l.startswith('KAV2_WARD_STOP ')]
    require(all(matches),'malformed RW log')
    points=[tuple(map(int,m.groups())) for m in matches]
    end=[json.loads(l[len('KAV2_DISTRICT '):]) for l in s if l.startswith('KAV2_DISTRICT ')]
    require(len(end)==1,'missing district summary')
    validate_district(points,end[0]);return end[0]
def inspect_legacy(folder):
    rooms=('petak','bantaran-1','bantaran-2','warung','warung-atas','musala','puskesmas','petak-belajar','bantaran-makan','puskesmas-daftar','petak-belajar-dekat','bantaran-makan-dekat','warung-dagang-dekat','puskesmas-daftar-dekat')
    names=[f'kelurahan-{i:02}.jpg' for i in range(16)]+[f'{n}-{v}.png' for n in rooms for v in ('iso','fp')]
    files={}
    for name in names:
        with Image.open(folder/name) as src:
            require(src.size==(1056,672) and src.format==('PNG' if name.endswith('.png') else 'JPEG'),f'bad legacy frame {name}')
            im=src.convert('RGB')
        require(max(ImageStat.Stat(im).stddev)>3,f'blank legacy frame {name}')
        digest=hashlib.sha256(im.tobytes()).hexdigest()
        require(digest not in files.values(),f'duplicate legacy frame {name}')
        files[name]=digest
    return files
def generate(before,after,out):
    out.mkdir(exist_ok=True,parents=True); rb=read_run(before);ra=read_run(after)
    require(rb['source_sha']!=ra['source_sha'],'baseline and candidate are same source')
    require(all(len(r['source_sha'])==40 and all(c in '0123456789abcdef' for c in r['source_sha']) for r in (rb,ra)),'missing commit identity')
    check_alignment(rb['poses'],ra['poses']);ra['legacy_frames']=inspect_legacy(after);ra['district']=read_district(after/'district.log')
    ra['features']=validate_signals((after/'walk.log').read_text())
    diffs={}; pairs=[]
    for v in EXPECTED:
        ims=[]
        for folder in [before,after]:
            with Image.open(folder/f'kav2-{v}.png') as src: ims.append(src.convert('RGB'))
        delta=ImageChops.difference(*ims)
        diffs[v]={'mean_abs_rgb':round(sum(ImageStat.Stat(delta).mean)/3.,3)}
        sheet=Image.new('RGB',(1056,382),'#182a2a');draw=ImageDraw.Draw(sheet)
        for i,(label,im) in enumerate(zip(('BASELINE','REBUILD'),ims)):
            sheet.paste(im.resize((528,336),Image.Resampling.LANCZOS),(i*528,40))
            draw.text((i*528+14,14),f'{label}   {v}',fill='white')
        sheet.save(out/f'compare-{v}.jpg',quality=93)
        pairs.append(sheet.resize((594,214),Image.Resampling.LANCZOS))
    thumb=Image.new('RGB',(1188,856),'#182a2a')
    for i,im in enumerate(pairs):thumb.paste(im,(i%2*594,i//2*214))
    thumb.save(out/'index.jpg',quality=92)
    require(any(d['mean_abs_rgb']>.4 for d in diffs.values()),'all fixed views effectively unchanged')
    (out/'kav2-evidence.json').write_text(json.dumps({'baseline':rb,'candidate':ra,'differences':diffs},indent=2)+'\n')
if __name__=='__main__':
    a=argparse.ArgumentParser();a.add_argument('before',type=Path);a.add_argument('after',type=Path);a.add_argument('out',type=Path)
    n=a.parse_args();generate(n.before,n.after,n.out)
