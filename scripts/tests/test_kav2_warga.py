import json,sys,tempfile,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_warga_review import verify
class LiveWorld(unittest.TestCase):
    def setUp(self):
        self.t=tempfile.TemporaryDirectory();self.path=Path(self.t.name)/'walk.log'
        self.rows=[dict(place=s,phase=i,t=t,live=12,frustum_only=2,moving_in_frustum=int(i==2),local_moved=3 if i==2 else 0,
                        natural_yard_workers=0,eye=[x,1.53,4],file=f'warga-{s}-{i}.png')
            for x,s in enumerate(['beras-utara','bilas-selatan']) for i,t in [(1,1.01),(2,2.45)]]
    def tearDown(self):self.t.cleanup()
    def check(self):
        self.path.write_text('\n'.join('KAV2_WARGA_FRAME '+json.dumps(r) for r in self.rows)+'\nKAV2_WARGA stops=2 phases=4 normal_physics=on')
        return verify(self.path)
    def test_no_worker_is_an_allowed_honest_result(self):
        self.assertEqual(self.check()['beras-utara']['natural_workers_on_specific_yard'],0)
    def test_static_actors_or_a_different_camera_fail(self):
        self.rows[1]['eye'][0]=.3
        with self.assertRaisesRegex(ValueError,'camera moved'):self.check()
        self.rows[1]['eye'][0]=0;self.rows[1]['local_moved']=0;self.rows[1]['moving_in_frustum']=0
        with self.assertRaisesRegex(ValueError,'physics'):self.check()
if __name__=='__main__': unittest.main()
