import sys,unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from check_kav2_evidence import validate_signals
GOOD="""KAV2STREETS alleys=1356 length_m=48723 covers=1000 inlets=1508 source_mouths=3 recasts=8 aprons=212 rt=106 min_dry=0.84 triangles=100 batches=10
KAV2_MASSING persil=13510 polos=1282 teritis=5138 angin=3096 anjung_seng=2034 anjung_papan=951 loggia=1009 mesh_teruji=10
KAV2SOCIAL baru=108 ruang_aktif=128 kios=27 duduk=34 cuci=28 kerja=22 baca=17 slot=250
KAV2_ROOM_MESH dapur-rendah=3 lemari-sekat=9 mesin-jahit=3 tikar-keluarga=12
KAV2_CROWD stasiun=250 pemakaian_uji=7
KAV2_MATERIAL mesh_channels=3 ground_height=ok wind_uv=ok"""
class Markers(unittest.TestCase):
    def test_all_domains(self): validate_signals(GOOD)
    def test_missing_domain_duplicate_or_zero(self):
        for text in [GOOD.replace('KAV2STREETS','NO'),GOOD.replace('slot=250','slot=0'),GOOD.replace('tikar-keluarga=12','tikar-keluarga=0'),GOOD+'\n'+GOOD.splitlines()[0],GOOD.replace('stasiun=250','stasiun=251'),GOOD.replace('aprons=212','aprons=106'),GOOD.replace('inlets=1508','inlets=80'),GOOD.replace('persil=13510','persil=2100'),GOOD.replace('wind_uv=ok','wind_uv=missing')]:
            with self.assertRaises(ValueError): validate_signals(text)
if __name__=='__main__':unittest.main()
