import json,sys,tempfile,unittest
from pathlib import Path
from PIL import Image,ImageDraw
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_quick import run,POCKETS,AISLES
class Quick(unittest.TestCase):
    def setUp(self):
        self.t=tempfile.TemporaryDirectory();self.root=Path(self.t.name)
        (self.root/'commit.txt').write_text('a'*40);(self.root/'godot-version.txt').write_text('4.8.stable-mono')
        def poses(names):
            return ['KAV2_POSE '+json.dumps(dict(view=n,x=float(i),y=1.55,z=0,eye=1.55,fx=0,fy=0,fz=-1,fov=68)) for i,n in enumerate(names)]
        pocket='\n'.join(poses(POCKETS)+['KAV2_POCKETS '+json.dumps(dict(spawns=3,approaches=3,returns=3))])
        for f in ['pockets.log','render-pockets.log']:(self.root/f).write_text(pocket)
        aisle=poses(AISLES)+['KAV2_AISLE '+json.dumps(dict(view=n,id=k,focus=focus,depth=d,camera_x=i,camera_z=0)) for i,(n,k,focus,d) in enumerate(zip(AISLES,[915266,604423],['Dapur','Lapak'],[1.78,2.22]))]+['KAV2_AISLES actual_entrances=2 walked_inside=2 returns=2']
        for f in ['aisles.log','render-aisles.log']:(self.root/f).write_text('\n'.join(aisle))
        for i,n in enumerate((*POCKETS,*AISLES)):
            im=Image.new('RGB',(1056,672),(0,0,0));ImageDraw.Draw(im).rectangle((0,0,300+i*30,672),fill=(255,255,255))
            im.save(self.root/f'kav2-{n}.png')
    def tearDown(self):self.t.cleanup()
    def test_candidate_receipt_protects_source_and_actual_images(self):
        r=run(self.root);self.assertIn('not full QA',r['status'])
        self.assertEqual(len(run(self.root,True,self.root/'mini')['png_sha256']),5)
        (self.root/'commit.txt').write_text('b'*40)
        with self.assertRaisesRegex(ValueError,'changed'):run(self.root,True)
    def test_quick_batch_refuses_blank_or_missing_frame(self):
        f=self.root/f'kav2-{POCKETS[0]}.png';Image.new('RGB',(1056,672)).save(f)
        with self.assertRaisesRegex(ValueError,'flat'):run(self.root)
if __name__=='__main__':unittest.main()
