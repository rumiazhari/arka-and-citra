from pathlib import Path
import sys,tempfile,unittest
from PIL import Image, ImageDraw
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_evidence import inspect_furnishings,ROOM_FEATURES
class Fixtures(unittest.TestCase):
    def test_cameras_must_match_visited_parcel_and_actual_image(self):
        with tempfile.TemporaryDirectory() as t:
            root=Path(t);capture=[];trace=['KAV2_ROOM_VISITS samples=4 returned=4 wash=ok']
            for i,(name,piece) in enumerate(ROOM_FEATURES.items(),1):
                trace.append(f'KAV2_ROOM_VISIT {name} id={i} piece={piece} bay=use path=8 return=ok')
                for j,mode in enumerate(['iso','fp']):
                    frame=f'{name}-{mode}'
                    capture.extend([f'KAV2_ROOM_CAMERA {frame} id={i} piece={piece}',f'KOTA_ROOM {frame}'])
                    im=Image.new('RGB',(1056,672),'#234412')
                    ImageDraw.Draw(im).rectangle((10,10,i*101+j*14,490),fill='white');im.save(root/(frame+'.png'))
            p=root/'render-furnished.log';s='\n'.join(capture)
            (root/'furnished-visits.log').write_text('\n'.join(trace));p.write_text(s)
            self.assertEqual(len(inspect_furnishings(root)),4)
            p.write_text(s.replace('fp id=2','fp id=34'));
            with self.assertRaisesRegex(ValueError,'wrong visual'):inspect_furnishings(root)
            p.write_text(s);(root/'v2-cuci-dekat-fp.png').write_bytes((root/'v2-cuci-dekat-iso.png').read_bytes())
            with self.assertRaisesRegex(ValueError,'repeated'):inspect_furnishings(root)
if __name__=='__main__':unittest.main()
