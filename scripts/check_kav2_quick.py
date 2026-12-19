"""A narrowly labelled five-view receipt, not a full build pass or a baseline comparison."""
import argparse,hashlib,json,re,shutil
from pathlib import Path
from PIL import Image,ImageStat
from check_kav2_evidence import logs,check_alignment,inspect_aisles,POCKETS,AISLES,require
from kav2_contact_review import release
def receipt(folder):
    sha=(folder/'commit.txt').read_text().strip()
    require(bool(re.fullmatch('[0-9a-f]{40}',sha)),'candidate source identity')
    pp,ps=logs(folder/'pockets.log',True);rp,rs=logs(folder/'render-pockets.log',True)
    check_alignment(pp,rp,POCKETS);require(ps==rs,'pocket walk/render mismatch')
    ais=inspect_aisles(folder)
    frames={};digests=set()
    for name in (*POCKETS,*AISLES):
        f=folder/f'kav2-{name}.png'
        with Image.open(f) as raw:
            require(raw.format=='PNG' and raw.size==(1056,672),f'not game PNG: {name}')
            im=raw.convert('RGB');h=hashlib.sha256(im.tobytes()).hexdigest()
            require(h not in digests and max(ImageStat.Stat(im).stddev)>6,f'duplicate/flat fast frame: {name}');digests.add(h)
        frames[name]=hashlib.sha256(f.read_bytes()).hexdigest()
    return dict(status='candidate-only: 5 walked viewpoints, not full QA or baseline A/B',source=sha,engine=(folder/'godot-version.txt').read_text().strip(),
        pockets=ps,entered_interiors=[r['id'] for r in ais['approaches']],png_sha256=frames)
def run(folder,verify=False,gallery=None):
    r=receipt(folder);p=folder/'quick-receipt.json'
    if verify:require(p.is_file() and json.loads(p.read_text())==r,'five-view files/pose/engine/source changed since quick proof')
    else:p.write_text(json.dumps(r,indent=2)+'\n')
    if gallery is not None:
        rows=release(folder,gallery)
        require(len(rows)==5,'unexpected pre-release gallery contents')
        shutil.copyfile(p,gallery/p.name)
        (gallery/'STATUS.txt').write_text('PRATINJAU 5 GAMBAR DARI BUILD KANDIDAT. Belum perbandingan dengan build lama; belum hasil seluruh pengujian.\n')
    return r
if __name__=='__main__':
    a=argparse.ArgumentParser();a.add_argument('folder',type=Path);a.add_argument('--verify',action='store_true');a.add_argument('--gallery',type=Path)
    opts=a.parse_args();print(json.dumps(run(opts.folder,opts.verify,opts.gallery),indent=2))
