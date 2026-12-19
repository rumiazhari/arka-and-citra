import json,sys,tempfile,unittest
from pathlib import Path
from PIL import Image,ImageDraw
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_evidence import AISLES,inspect_aisles
class WalkedCamera(unittest.TestCase):
    def test_eye_must_stand_where_gate_was_tested(self):
        with tempfile.TemporaryDirectory() as t:
            root=Path(t);lines=[]
            for i,(nm,key,dep,focus) in enumerate(zip(AISLES,[915266,604423],[1.78,2.22],['Dapur','Lapak'])):
                a=dict(view=nm,id=key,depth=dep,focus=focus,camera_x=1.5,camera_z=2.5,target_x=3.,target_z=1.)
                p=dict(view=nm,x=1.5,y=1.5624,z=2.5,eye=1.5624,fx=.6,fy=0.,fz=-.8,fov=68)
                lines.extend(['KAV2_AISLE '+json.dumps(a),'KAV2_POSE '+json.dumps(p)])
                im=Image.new('RGB',(1056,672),'#333333');ImageDraw.Draw(im).rectangle((5,5,350+i*100,370),fill='white')
                im.save(root/('kav2-'+nm+'.png'))
            lines.append('KAV2_AISLES actual_entrances=2 walked_inside=2 returns=2');content='\n'.join(lines)
            (root/'aisles.log').write_text(content);render=root/'render-aisles.log';render.write_text(content)
            self.assertEqual(len(inspect_aisles(root)['poses']),2)
            render.write_text(content.replace('"x": 1.5','"x": 3.1'))
            with self.assertRaisesRegex(ValueError,'moved away'):inspect_aisles(root)
            render.write_text(content.replace('walked_inside=2','walked_inside=1'))
            with self.assertRaisesRegex(ValueError,'walked|step'):inspect_aisles(root)
