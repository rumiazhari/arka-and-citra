import json,sys,tempfile,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_census import parse
class Census(unittest.TestCase):
    def setUp(self):
        self.t=tempfile.TemporaryDirectory();self.geo=Path(self.t.name)/'geo.json'
        self.geo.write_text(json.dumps(dict(homes=[[122,1],[131,2],[153,1],[175,3]],register=[[7,1,1],[7,2,2],[7,1,0],[8,1,1]])))
        self.one='KAV2_HOME rw=7 storeys=1 key=122 segment=23 kitchen=ok return=ok'
        self.two='KAV2_HOME rw=7 storeys=2 key=131 segment=23 kitchen=ok return=ok'
        self.tail='KAV2_CENSUS '+json.dumps(dict(rw=7,expected=2,checked_homes=2,errors=0,returns=2,contacts=2,opens=2,kitchens=2))
    def tearDown(self):self.t.cleanup()
    def test_all_or_partial_is_explicit(self):
        self.assertTrue(parse('\n'.join([self.one,self.two,self.tail]),self.geo,7)['complete'])
        self.assertEqual(parse(self.one,self.geo,7)['unvisited'],1)
        self.assertFalse(parse(self.one,self.geo,7)['complete'])
    def test_no_unregistered_or_double_counts(self):
        with self.assertRaisesRegex(ValueError,'duplicate'):parse(self.one+'\n'+self.one,self.geo,7)
        with self.assertRaisesRegex(ValueError,'unknown'):parse(self.one.replace('key=122','key=153'),self.geo,7)
    def test_failure_is_not_a_return(self):
        s=self.one+'\nKAV2_HOME_FAILED rw=7 storeys=2 key=131: fixture blocked'
        r=parse(s,self.geo,7);self.assertEqual(len(r['failures']),1);self.assertFalse(r['complete'])
        with self.assertRaisesRegex(ValueError,'disagree'):parse(s+'\n'+self.tail,self.geo,7)
if __name__=='__main__':unittest.main()
