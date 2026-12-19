"""Attach only the camera/sweep diagnostic to an untouched, pinned old checkout."""
import argparse, shutil, subprocess
from pathlib import Path
BASE='bc36f6b787e6f38d9d007c6f5307c577da57daed'
def attach(before,after):
    sha=subprocess.check_output(['git','-C',str(before),'rev-parse','HEAD'],text=True).strip()
    if sha!=BASE: raise ValueError('comparison baseline changed')
    src=before/'src/PainterlyBenchmark.Kelurahan.cs'
    hooks=[
     ('        if(args.Contains("--gambar-interior"))','        if(args.Contains("--cek-kav2-pocket") || args.Contains("--gambar-kav2-pocket")){V2ProofStart(args.Contains("--gambar-kav2-pocket"),true);return;}\n        if(args.Contains("--cek-kav2-route") || args.Contains("--gambar-kav2-route")){V2ProofStart(args.Contains("--gambar-kav2-route"));return;}\n        if(args.Contains("--gambar-interior"))'),
     ('        if(roomProof){CaptureRooms();return;}','        if(v2Route!=null){V2ProofTick();return;}\n        if(roomProof){CaptureRooms();return;}'),
     ('        if(materialProof || roomProof || (captureTown && worldShot>=12))return;','        if(v2Route!=null || materialProof || roomProof || (captureTown && worldShot>=12))return;')]
    s=src.read_text()
    for a,b in hooks:
        if s.count(a)!=1 or b not in (after/src.relative_to(before)).read_text(): raise ValueError('baseline/candidate hooks do not match')
        s=s.replace(a,b)
    dest=before/'src/PainterlyBenchmark.KAV2Proof.cs'
    if dest.exists():raise ValueError('instrument only a clean baseline')
    shutil.copyfile(after/dest.relative_to(before),dest)
    shutil.copyfile(after/'src/PainterlyBenchmark.KAV2PocketProof.cs',before/'src/PainterlyBenchmark.KAV2PocketProof.cs')
    src.write_text(s)
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('before',type=Path);p.add_argument('after',type=Path)
    a=p.parse_args();attach(a.before,a.after)
