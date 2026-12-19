import json,sys,tempfile,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_services import check,ROLES
class ServiceRoles(unittest.TestCase):
    def setUp(self):
        self.t=tempfile.TemporaryDirectory();p=Path(self.t.name);self.geo=p/'geo';self.log=p/'log'
        m=dict(homes=[],register=[]);self.report=[]
        # Include an occupied residential parcel: it must never qualify as a service role.
        m['homes'].append([99,2,0]);m['register'].append([1,3,1])
        for u in range(1,23):
            k=1000+u;w=(u-1)%9+1
            m['homes'].append([k,1,u]);m['register'].append([w,2,0])
            bay='Usaha' if u<14 else {14:'Lapak',16:'Sajadah',17:'Kelas',19:'Daftar',21:'Obat',22:'Buku'}.get(u,'Loket')
            self.report.append(dict(key=k,use=u,rw=w,role=ROLES[u],bay=bay,returned=True,path_points=3,approach=2))
        self.geo.write_text(json.dumps(m))
    def tearDown(self):self.t.cleanup()
    def audit(self):
        summary=dict(uses=22,wards=list(range(1,10)),expected=22,visited=22,contacts=22,opens=22,service_pads=22,returns=22,errors=0)
        self.log.write_text('\n'.join('KAV2_SERVICE '+json.dumps(x) for x in self.report)+'\nKAV2_SERVICES '+json.dumps(summary))
        return check(self.log,self.geo)
    def test_full_coverage(self):self.assertEqual(len(self.audit()['cases']),22)
    def test_generic_kitchen_cannot_certify_prayer(self):
        self.report[15]['bay']='Dapur'
        with self.assertRaisesRegex(ValueError,'wrong use'):self.audit()
    def test_mislabel_and_duplicate_get_rejected(self):
        self.report[0]['role']='RUMAH'
        with self.assertRaisesRegex(ValueError,'wrong use'):self.audit()
        self.report[0]['role']=ROLES[1];self.report.append(self.report[1])
        with self.assertRaisesRegex(ValueError,'wrong use'):self.audit()
    def test_occupied_home_cannot_substitute_for_shop(self):
        self.report[0]['key']=99
        with self.assertRaisesRegex(ValueError,'wrong use'):self.audit()
if __name__=='__main__':unittest.main()
