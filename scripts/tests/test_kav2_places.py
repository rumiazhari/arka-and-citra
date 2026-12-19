import json,tempfile,sys,unittest
from pathlib import Path
from unittest.mock import patch
from PIL import Image,ImageDraw
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from instrument_kav2_places import SPECS,attach,BASE
from check_kav2_place_pairs import read,BANK,UNDER
class Places(unittest.TestCase):
    def test_only_two_diagnostic_sources_attached(self):
        with tempfile.TemporaryDirectory() as d:
            ro=Path(d)/'ro';cand=Path(d)/'cand';anchor='        if(args.Contains("--gambar-interior"))'
            for path in (ro,cand):(path/'src').mkdir(parents=True)
            (ro/'src/PainterlyBenchmark.KAV2Proof.cs').write_text('camera')
            file='src/PainterlyBenchmark.Kelurahan.cs';(ro/file).write_text(anchor);(cand/file).write_text('\n'.join(x[1] for x in SPECS))
            for name,_ in SPECS:(cand/'src'/name).write_text(name)
            (cand/'src/NOT-BASELINE-ART.cs').write_text('candidate-only')
            with patch('instrument_kav2_places.subprocess.check_output',return_value=BASE):attach(ro,cand)
            self.assertFalse((ro/'src/NOT-BASELINE-ART.cs').exists());self.assertIn('V2RW07Start',(ro/file).read_text())
    def test_unwalked_bank_or_missing_frames_not_evidence(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder=Path(tmp);(folder/'commit.txt').write_text(BASE)
            def pose(n):return dict(view=n,x=1.,y=1.4,z=2.,eye=1.55,fov=68.,fx=0.,fy=0.,fz=1.)
            u=['KAV2_POSE '+json.dumps(pose(n)) for n in UNDER]
            u.append('KAV2_RW07 '+json.dumps(dict(one_spawn=True,returned=True,stops=2,steps=132,distance=20.0)))
            u.append('KAV2_RW07_POTONG '+json.dumps(dict(road=362,rw=7,rt=12,walls=[732725,547794],walked_shoulders=2,measured_width_m=1.278,min_sky_m=.78,cuts=list(range(6)))))
            (folder/'rw07.log').write_text('\n'.join(u))
            b=['KAV2_BANK_POSE '+json.dumps(dict(pose(n),walked=71,dist=18.5)) for n in BANK]
            b.append('KAV2_BANK_CAMERAS reachable=2 rendered=2 matched_optics=true')
            (folder/'bank.log').write_text('\n'.join(b))
            for i,n in enumerate((*UNDER,*('tepi-'+s for s in BANK))):
                im=Image.new('RGB',(1056,672));ImageDraw.Draw(im).rectangle((0,0,100+i*20,630),fill='white');im.save(folder/f'kav2-{n}.png')
            self.assertEqual(len(read(folder)['files']),4)
            (folder/'bank.log').write_text('\n'.join(b).replace('"walked": 71','"walked": 2'))
            with self.assertRaisesRegex(ValueError,'unwalked'):read(folder)
if __name__=='__main__':unittest.main()
