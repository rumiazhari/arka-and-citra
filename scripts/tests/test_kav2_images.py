import sys, tempfile, unittest
from pathlib import Path
from PIL import Image
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_evidence import inspect_legacy
class OriginalEvidenceTests(unittest.TestCase):
    def test_missing_legacy_views(self):
        with tempfile.TemporaryDirectory() as d:
            with self.assertRaises(FileNotFoundError):
                inspect_legacy(Path(d))
    def test_single_colour_cannot_be_evidence(self):
        with tempfile.TemporaryDirectory() as d:
            Image.new('RGB',(1056,672),'#557788').save(Path(d)/'kelurahan-00.jpg')
            with self.assertRaisesRegex(ValueError,'blank'):
                inspect_legacy(Path(d))
if __name__=='__main__':unittest.main()
