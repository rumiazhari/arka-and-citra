import json,sys,tempfile,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from report_kav2_residential import report
class Broad(unittest.TestCase):
    def setUp(self):
        self.t=tempfile.TemporaryDirectory();self.p=Path(self.t.name)
        self.geo=self.p/'g';self.geo.write_text(json.dumps(dict(homes=[[42,1],[47,2]],register=[[1,1,1],[1,2,1]])))
        self.base=self.p/'base';self.replay=self.p/'retry'
        self.p0='KAV2_HOME rw=1 storeys=1 key=42 segment=0 kitchen=ok return=ok'
        self.p1='KAV2_HOME rw=1 storeys=2 key=47 segment=1 kitchen=ok return=ok'
        self.f='KAV2_HOME_FAILED rw=1 storeys=2 key=47: street to porch'
        self.a='KAV2_HOME_APPROACH id=47 street_segment=1 route_points=3 direct=False face_street=False'
        def s(w,n,err,done):return 'KAV2_CENSUS '+json.dumps(dict(rw=w,expected=n,checked_homes=n,errors=err,returns=done,contacts=done,opens=done,kitchens=done,walked=7.5))
        self.base.write_text('\n'.join([self.p0,self.f,s(1,2,1,1)]));self.replay.write_text('\n'.join([self.a,self.p1,s(0,1,0,1)]))
    def tearDown(self):self.t.cleanup()
    def test_strict_and_verified_replay_are_different_measures(self):
        x=report(self.geo,[self.base],[self.replay],[1]);self.assertEqual((x['primary_pass'],x['recovered_via_physical_replay'],x['unique_completed']),(1,1,2))
        self.assertTrue(x['coverage_complete']);self.assertEqual(x['replays'][47]['points'],3)
    def test_no_fake_reconciliation(self):
        self.assertFalse(report(self.geo,[self.base],[],[1])['coverage_complete'])
        with self.assertRaisesRegex(ValueError,'relabels'):report(self.geo,[self.base],[self.replay,self.replay],[1])
        self.replay.write_text(self.replay.read_text().replace('street_segment=1','street_segment=0'))
        with self.assertRaisesRegex(ValueError,'geometry'):report(self.geo,[self.base],[self.replay],[1])
if __name__=='__main__':unittest.main()
