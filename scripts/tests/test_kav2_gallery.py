import json,sys,tempfile,unittest
from pathlib import Path
from PIL import Image
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from kav2_contact_review import release

class Review(unittest.TestCase):
    def test_only_real_present_images(self):
        with tempfile.TemporaryDirectory() as t:
            root=Path(t);src=root/'build';src.mkdir();out=root/'gallery'
            self.assertEqual(release(src,out),[])
            (src/'commit.txt').write_text('1234567890'*4)
            # A missing late-stage interior is not silently replaced by a baseline image.
            img=Image.new('RGB',(1056,672),'#978375');img.save(src/'kav2-ceruk-cuci.png')
            r=release(src,out);self.assertEqual([x['name'] for x in r],['cuci']);self.assertFalse((out/'dapur.jpg').exists())
            self.assertEqual(json.loads((out/'sumber.json').read_text())['images'],r)
    def test_bad_dimensions_and_fake_identity(self):
        with tempfile.TemporaryDirectory() as t:
            src=Path(t);(src/'commit.txt').write_text('not a real commit')
            with self.assertRaises(ValueError):release(src,src/'out')
            (src/'commit.txt').write_text('a'*40);Image.new('RGB',(10,20)).save(src/'kav2-ceruk-cuci.png')
            with self.assertRaises(ValueError):release(src,src/'out')
if __name__=='__main__':unittest.main()
