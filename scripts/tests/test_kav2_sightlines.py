import sys
import unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from kav2_sightlines import identify, lot, nearest, read_lots

def box(k,x,z,w,l):
    return lot(k,1,0,((x,z),(x+w,z),(x+w,z+l),(x,z+l)))

class SurveySightTests(unittest.TestCase):
    def test_nearer_wins_ignores_behind_and_limit(self):
        near,far,behind=box(5,-1,-5,2,1),box(9,-1,-10,2,1),box(2,-2,3,4,1)
        self.assertEqual(nearest(0,0,0,-1,[behind,far,near],11),(4.,5,2))
        self.assertIsNone(nearest(0,0,0,-1,[near],3.99))
    def test_oblique_and_left_right(self):
        p=dict(x=0,z=0,fx=0,fz=-1,fov=60)
        edges=identify([box(13,-5,-5,3,1),box(17,2,-5,3,1)],p)
        for h in edges:
            if h['parcel']==13:self.assertLess(h['screen_max'],0)
            else:self.assertGreater(h['screen_min'],0)
        self.assertEqual({h['parcel'] for h in edges},{13,17})
    def test_real_old_frames_hit_certified_parcels(self):
        ls=read_lots(Path(__file__).resolve().parents[2]/"geography"/"kelurahan.json")
        for (x,z,fx,fz),expect in [
            ((-106.961,527.072,-.98899686,.040895715),[(431565,2),(901977,2)]),
            ((-104.74,497.757,-.28463322,-.9584316),[(364393,7)]),
        ]:
            h=identify(ls,dict(x=x,z=z,fx=fx,fz=fz,fov=68))
            major={(g['parcel'],g['edge']) for g in h if g['fraction']>.16}
            self.assertTrue(set(expect)<=major,(expect,major))
    def test_bad_camera_rejected(self):
        with self.assertRaises(ValueError):identify([],dict(x=0,z=0,fx=0,fz=0,fov=60))

if __name__=='__main__': unittest.main()
