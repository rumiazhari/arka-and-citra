import json,sys,tempfile,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_evidence import read_homes

class Sampling(unittest.TestCase):
    def setUp(self):
        self.t=tempfile.TemporaryDirectory();p=Path(self.t.name)
        self.file,self.geo=p/'homes.log',p/'geo.json'
        homes=[];register=[];lines=[]
        for rw in range(1,10):
            for floors in range(1,4):
                code=1000*rw+10*floors
                for delta in (3,6,2,1,0):
                    homes.append([code+delta,floors]);register.append([rw,1,int(delta!=6),1])
                lines.append(f'KAV2_HOME rw={rw} storeys={floors} key={code+2} segment={code} kitchen=ok return=ok')
        self.geo.write_text(json.dumps(dict(homes=homes,register=register)))
        self.summary=dict(rw=9,storeys=3,homes=27,contacts=27,opens=27,kitchens=27,returns=27,walked=173.)
        self.text='\n'.join(lines+['KAV2_HOMES '+json.dumps(self.summary)])
    def tearDown(self): self.t.cleanup()
    def test_real_median_census(self):
        self.file.write_text(self.text);self.assertEqual(self.summary,read_homes(self.file,self.geo)['summary'])
    def test_forbid_swapping_parcels_and_ignoring_failed_streets(self):
        for text in [self.text.replace('key=1012','key=1016'),self.text.replace('return=ok','return=no',1),self.text+'\nKAV2_HOME_FAILED rw=1',self.text.replace('"kitchens": 27','"kitchens": 26')]:
            with self.subTest(text=text[:23]):
                self.file.write_text(text)
                with self.assertRaises(ValueError):read_homes(self.file,self.geo)
if __name__=='__main__':unittest.main()
