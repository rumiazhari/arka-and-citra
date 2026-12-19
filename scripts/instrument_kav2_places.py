"""Add ONLY supplementary walk/camera probes to the already validated reference checkout."""
import argparse,shutil,subprocess
from pathlib import Path
from instrument_kav2_baseline import BASE
SPECS=(
    ('PainterlyBenchmark.KAV2RW07Proof.cs','if(args.Contains("--cek-kav2-rw07") || args.Contains("--gambar-kav2-rw07")){V2RW07Start(args.Contains("--gambar-kav2-rw07"));return;}'),
    ('PainterlyBenchmark.KAV2BankPhoto.cs','if(args.Contains("--gambar-tepi-v2")||args.Contains("--cek-kamera-tepi-v2")){KAV2BankPhotoStart(args.Contains("--gambar-tepi-v2"));return;}'),
)
def attach(before,after):
    if subprocess.check_output(['git','-C',str(before),'rev-parse','HEAD'],text=True).strip()!=BASE:raise ValueError('supplemental baseline SHA changed')
    controller='src/PainterlyBenchmark.Kelurahan.cs'
    b=before/controller;a=after/controller;s=b.read_text();c=a.read_text()
    anchor='        if(args.Contains("--gambar-interior"))'
    if s.count(anchor)!=1 or not (before/'src/PainterlyBenchmark.KAV2Proof.cs').is_file():raise ValueError('supplemental probes must follow original matched baseline checks, not replace them')
    for name,line in SPECS:
        if sum(x.strip()==line for x in c.splitlines())!=1 or (before/'src'/name).exists():raise ValueError('unexpected candidate probe or unclean original checkout: '+name)
        if not (after/'src'/name).is_file():raise ValueError('missing camera source')
    for name,line in SPECS:
        shutil.copyfile(after/'src'/name,before/'src'/name)
        s=s.replace(anchor,'        '+line+'\n'+anchor,1)
    b.write_text(s)
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('before',type=Path);p.add_argument('after',type=Path);a=p.parse_args();attach(a.before,a.after)
