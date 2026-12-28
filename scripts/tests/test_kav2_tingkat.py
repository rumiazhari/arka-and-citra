"""The derived upper kampung must stay consistent with the ground survey."""
import sys, unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import check_ka_tingkat


class UpperKampung(unittest.TestCase):
    def test_no_trapped_ground_and_every_deck_reached(self):
        check_ka_tingkat.audit()


if __name__=='__main__':unittest.main()
