"""Order-of-magnitude checks for the ring wall. Inputs marked (asumsi) are design choices."""
import json, math
from pathlib import Path
d = json.loads((Path(__file__).resolve().parents[1] / 'geography/kelurahan.json').read_text())
S, KALI, BEBAS = 7.5, 25.0, 1.8              # setback, channel width, freeboard to the bank (m)
bank, east = d['bank'], d['east']
luas = sum(((east + S) - (b - 75 - S)) * 5 for b in bank[:-1]) + 2 * S * (east - bank[0] + 75 + 2 * S)
C = 0.9                                      # runoff coefficient (asumsi)
simpan = KALI * (850 + 2 * S) * BEBAS
hujan = simpan / (C * luas)
print(f'luas cincin {luas/1e4:.1f} ha; tampungan kali {simpan:.0f} m3; hujan penuh {hujan*1000:.0f} mm')
i = 0.100 / 6                                # 100 mm in 6 h (asumsi)
print(f'pompa untuk 100 mm/6 jam: {C*i*luas/3600:.1f} m3/s')
v, bersih = 0.8, 0.70                        # approach speed (asumsi), open share of the gate
for B in (0, .4, .6, .8, .9):
    h = v*v/19.62 * (1/(bersih*(1-B)) - 1)**2
    print(f'sumbatan {B:.0%}: muka air hulu naik {h:.2f} m')
k = 1 + math.sqrt(BEBAS*19.62/v**2)
print(f'kali meluap saat sumbatan {1-1/(bersih*k):.0%}')
