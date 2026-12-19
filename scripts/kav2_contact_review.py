"""Small same-source gallery for reviewers; never use for pass/fail or make missing frames up."""
import argparse, hashlib, json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps

# Order runs from public street, sheltered threshold to real interiors.
PICKS=(
 ('kelokan-gang', 'kav2-kelokan-gang.png','Bentuk gang di mata pemain'),
 ('fasad', 'kav2-fasad-dari-gang.png','Fasad, bayangan dan lantai atas'),
 ('halte', 'kav2-halte-warung-rw01.png','Ambang kios RW 01'),
 ('teras', 'kav2-teras-baca-rw07.png','Teras baca RW 07'),
 ('cuci', 'kav2-ceruk-cuci.png','Ceruk cuci dan jalan lewat'),
 ('pasar', 'kav2-ambang-pasar.png','Masuk ke Pasar Sore'),
 ('rumah-dari-dalam', 'kav2-rumah-sesudah-tiga-langkah.png','Sesudah masuk rumah di gang'),
 ('pasar-dari-dalam', 'kav2-lorong-pasar-dalam.png','Di lorong Pasar Sore'),
 ('dapur', 'v2-dapur-dekat-fp.png','Berdiri di ruang masak'),
 ('jahit', 'v2-jahit-dekat-fp.png','Ruang kerja penjahit'),
 ('lemari', 'v2-lemari-dekat-iso.png','Lemari sebagai penyekat'),
 ('area-cuci', 'v2-cuci-dekat-fp.png','Pijakan dan ruang cuci di rumah'),
)
def release(in_dir,out):
    out.mkdir(parents=True,exist_ok=True)
    sha_path=in_dir/'commit.txt'
    if not sha_path.is_file():return []
    sha=sha_path.read_text().strip()
    if len(sha)!=40 or any(c not in '0123456789abcdef' for c in sha):raise ValueError('no valid candidate commit')
    rows=[]
    for stem,file,desc in PICKS:
        path=in_dir/file
        if not path.is_file():continue
        with Image.open(path) as im:
            im.load()
            if im.format!='PNG' or im.size!=(1056,672):raise ValueError(f'invalid engine frame {file}')
            rgb=im.convert('RGB')
        jpg=out/(stem+'.jpg');rgb.save(jpg,quality=91,optimize=True,progressive=True,subsampling=0)
        rows.append(dict(name=stem,source=file,description=desc,sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
    if not rows:return []
    cols=2 if len(rows)>1 else 1; w,h=464,320
    sheet=Image.new('RGB',(cols*w,72+h*((len(rows)+cols-1)//cols)+33),'#182527');d=ImageDraw.Draw(sheet)
    try:
        path='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
        head,sub,small=(ImageFont.truetype(path,k) for k in (24,16,13))
    except OSError:head=sub=small=ImageFont.load_default()
    d.text((16,9),'Kali Anyar | Arka & Citra',font=head,fill='#ffffff')
    d.text((16,42),f'Godot   /   {sha[:12]}   /   {len(rows)} sudut pengambilan',font=sub,fill='#a0d6bb')
    for i,row in enumerate(rows):
        x=i%cols*w+8;y=i//cols*h+73
        with Image.open(out/(row['name']+'.jpg')) as im:
            thumb=ImageOps.contain(im,(w-16,281),Image.Resampling.LANCZOS)
            sheet.paste(thumb,(x+(w-16-thumb.width)//2,y))
        d.text((x+2,y+288),row['description'],font=sub,fill='white')
    d.text((16,sheet.height-28),'Gambar build yang tersedia; bukan sertifikat kelulusan tes.',font=small,fill='#b0bec1')
    sheet.save(out/'lihat-dulu.jpg',quality=91,optimize=True)
    (out/'sumber.json').write_text(json.dumps(dict(commit=sha,images=rows),indent=2)+'\n')
    return rows
if __name__=='__main__':
    a=argparse.ArgumentParser();a.add_argument('folder',type=Path);a.add_argument('out',type=Path);o=a.parse_args()
    print('Captured reviewer frames:',len(release(o.folder,o.out)))
