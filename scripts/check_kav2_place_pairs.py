"""Verify four extra, equally framed comparisons: a 1.28m undercroft and river stretches from two real decks."""
import argparse,hashlib,json,re
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageStat
from check_kav2_evidence import validate_poses,check_alignment,require
from instrument_kav2_baseline import BASE
UNDER=('rw07-bawah-teritis','rw07-balik-dari-simpang');BANK=('utara-alur','selatan-jemur')
def raw_lines(path):
    a=path.read_text(errors='replace').splitlines()
    require(not any('ERROR:' in l or 'Exception:' in l for l in a),f'engine failure in {path}')
    return a
def marker(lines,symbol):
    return [json.loads(l.split(' ',1)[1]) for l in lines if l.startswith(symbol+' ')]
def read(folder):
    h=(folder/'commit.txt').read_text().strip();require(bool(re.fullmatch('[0-9a-f]{40}',h)),'unknown build SHA')
    u=raw_lines(folder/'rw07.log');b=raw_lines(folder/'bank.log')
    pts=validate_poses(marker(u,'KAV2_POSE'),UNDER);bp=validate_poses(marker(b,'KAV2_BANK_POSE'),BANK)
    r=marker(u,'KAV2_RW07');cuts=marker(u,'KAV2_RW07_POTONG')
    require(len(r)==1 and len(cuts)==1,'no complete alley traverse and sections')
    r,c=r[0],cuts[0]
    require(r['one_spawn'] and r['returned'] and r['stops']==2 and r['steps']>=100 and 19<r['distance']<22,'incomplete alley walk')
    require(c['road']==362 and c['rw']==7 and c['rt']==12 and c['walls']==[732725,547794] and c['walked_shoulders']==2,'wrong alley or lost shoulder space')
    require(1.25<c['measured_width_m']<1.30 and 0<=c['min_sky_m']<=c['measured_width_m']+.01 and len(c['cuts'])==6,'bad survey/section')
    require(b.count('KAV2_BANK_CAMERAS reachable=2 rendered=2 matched_optics=true')==1 and all(p['walked']>=60 and 17<p['dist']<21 for p in bp),'unwalked river cameras')
    names=(*UNDER,*('tepi-'+s for s in BANK));files={};pix=set()
    for n in names:
        f=folder/f'kav2-{n}.png'
        with Image.open(f) as raw:
            require(raw.format=='PNG' and raw.size==(1056,672),'bad raw field image')
            im=raw.convert('RGB');s=hashlib.sha256(im.tobytes()).hexdigest()
            require(max(ImageStat.Stat(im).stddev)>6 and s not in pix,'duplicate or empty field photo');pix.add(s)
        files[n]=hashlib.sha256(f.read_bytes()).hexdigest()
    return dict(commit=h,under=pts,bank=bp,section=c,traverse=r,files=files)
def compare(old,new,out):
    a,b=read(old),read(new);require(a['commit']==BASE and a['commit']!=b['commit'],'unverified baseline/candidate')
    check_alignment(a['under'],b['under'],UNDER);check_alignment(a['bank'],b['bank'],BANK)
    out.mkdir(parents=True,exist_ok=True);(out/'bukti.json').write_text(json.dumps(dict(before=a,after=b),indent=2)+'\n')
    sheet=Image.new('RGB',(1280,4*429+50),'#192628');d=ImageDraw.Draw(sheet)
    try:f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',19)
    except OSError:f=ImageFont.load_default()
    d.text((10,10),'Kiri: sebelum '+a['commit'][:8]+'      |      Kanan: kandidat '+b['commit'][:8]+'      |      Kamera Godot dan jalur sama',font=f,fill='white')
    for i,n in enumerate(a['files']):
        y=48+i*429;d.text((12,y),n,font=f,fill='#a3dcc8')
        for j,folder in enumerate([old,new]):
            with Image.open(folder/f'kav2-{n}.png') as im:
                thumb=im.convert('RGB');thumb.thumbnail((636,397),Image.Resampling.LANCZOS);sheet.paste(thumb,(j*640,y+25))
    sheet.save(out/'gang-dan-alur.jpg',quality=90,optimize=True)
    return a,b
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('before',type=Path);p.add_argument('after',type=Path);p.add_argument('out',type=Path);q=p.parse_args();compare(q.before,q.after,q.out)
