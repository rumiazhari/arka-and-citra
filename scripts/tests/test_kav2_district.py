import sys, unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_evidence import validate_district, DISTRICT_STOPS
def fixture():
    points=[(i+1,n,40*(i+1)) for i,n in enumerate(DISTRICT_STOPS)]
    return points,dict(spawns=1,rw=9,edges=520,unique_nodes=502,steps=7900,distance=2712.,bridges=2,returned=True)
class DistrictTests(unittest.TestCase):
    def test_full(self):validate_district(*fixture())
    def test_too_short_skipped_or_teleported(self):
        points,r=fixture()
        for k,v in [('spawns',2),('rw',8),('edges',100),('unique_nodes',19),('steps',42),('bridges',1),('returned',False)]:
            with self.assertRaises(ValueError):validate_district(points,r|{k:v})
        for bad in [points[:-1],points[::-1],points[:3]+points[2:]]:
            with self.assertRaises(ValueError):validate_district(bad,r)
if __name__=='__main__': unittest.main()
