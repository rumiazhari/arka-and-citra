import sys, unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_evidence import validate_poses, validate_route, check_alignment, logs, EXPECTED, POCKETS

def poses():
    return [dict(view=v,x=float(i),z=float(i+1),y=2.5,eye=1.5,fx=.6,fy=0.,fz=-.8,fov=68.) for i,v in enumerate(EXPECTED)]
def summary():
    return dict(spawns=1,stops=len(EXPECTED),waypoints=42,steps=1100,distance=196.,closed_contacts=3,entries=3,exits=3,returned=True)

class EvidenceTests(unittest.TestCase):
    def test_immutable_order_and_population(self):
        p=poses()
        self.assertEqual(len(validate_poses(p)),len(EXPECTED))
        for bad in [p[:-1],p[::-1],[p[0]]*len(p)]:
            with self.assertRaises(ValueError): validate_poses(bad)
    def test_independent_pocket_sweeps(self):
        from tempfile import TemporaryDirectory
        import json
        ps=[p|dict(view=v) for p,v in zip(poses(),POCKETS)]
        rows=['KAV2_POSE '+json.dumps(p) for p in ps]
        with TemporaryDirectory() as t:
            f=Path(t)/'pocket.log'; counts=dict(spawns=3,approaches=3,returns=3)
            def setlog(c):f.write_text('\n'.join(rows+['KAV2_POCKETS '+json.dumps(c)]))
            setlog(counts);self.assertEqual(logs(f,True),(ps,counts))
            setlog(counts|dict(returns=2))
            with self.assertRaises(ValueError):logs(f,True)
            self.assertEqual(len(validate_poses(ps,POCKETS)),3)
            with self.assertRaises(ValueError):validate_poses(ps[::-1],POCKETS)
    def test_invalid_camera(self):
        for key,v in [('eye',.05),('eye',20.),('x',float('nan')),('fx',5.),('fov',120)]:
            p=poses();p[0][key]=v
            with self.assertRaises(ValueError):validate_poses(p)
    def test_no_teleports_and_closed_contact(self):
        validate_route(summary())
        for key,v in [('spawns',2),('steps',12),('returned',False),('distance',22.),('closed_contacts',0),('exits',2),('waypoints',20)]:
            with self.assertRaises(ValueError):validate_route(summary()|{key:v})
    def test_matching_lens_camera_and_walking_surface(self):
        check_alignment(poses(),poses())
        for key,delta in [('x',.05),('y',.05),('fz',.1),('eye',.05),('fov',1.)]:
            p=poses();p[2][key]+=delta
            with self.assertRaises(ValueError):check_alignment(poses(),p)
if __name__=='__main__': unittest.main()
