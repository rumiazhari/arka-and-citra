import tempfile,sys,unittest
from pathlib import Path
from unittest.mock import patch
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from instrument_kav2_baseline import attach,BASE
A='        if(args.Contains("--gambar-interior"))'
B='        if(roomProof){CaptureRooms();return;}'
C='        if(materialProof || roomProof || (captureTown && worldShot>=12))return;'
DISPATCH=[
'        if(args.Contains("--cek-kav2-pocket") || args.Contains("--gambar-kav2-pocket")){V2ProofStart(args.Contains("--gambar-kav2-pocket"),true);return;}',
'        if(args.Contains("--cek-kav2-route") || args.Contains("--gambar-kav2-route")){V2ProofStart(args.Contains("--gambar-kav2-route"));return;}',
'        if(v2Route!=null){V2ProofTick();return;}',
'        if(v2Route!=null || materialProof || roomProof || (captureTown && worldShot>=12))return;'
]
class BaselineHooks(unittest.TestCase):
    def test_new_neighbour_modes_are_not_backported(self):
        for duplicate in (False,True):
            with tempfile.TemporaryDirectory() as t:
                before=Path(t)/'before';after=Path(t)/'after'
                for side in [before,after]: (side/'src').mkdir(parents=True)
                source='src/PainterlyBenchmark.Kelurahan.cs'
                (before/source).write_text('\n'.join([A,B,C]))
                lines=[DISPATCH[0],'        if(newCandidateFeature)NewCandidateFeature();',*DISPATCH[1:]]
                if duplicate:lines.append(DISPATCH[0])
                (after/source).write_text('\n'.join(lines))
                for kind in ['Proof','PocketProof']:(after/f'src/PainterlyBenchmark.KAV2{kind}.cs').write_text('// diagnostic')
                with patch('instrument_kav2_baseline.subprocess.check_output',return_value=BASE):
                    if duplicate:
                        with self.assertRaisesRegex(ValueError,'duplicated'):attach(before,after)
                    else:
                        attach(before,after);result=(before/source).read_text()
                        self.assertNotIn('NewCandidateFeature',result)
                        for d in DISPATCH:self.assertIn(d,result)
if __name__=='__main__':unittest.main()
