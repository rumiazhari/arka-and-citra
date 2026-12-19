"""Independent planar checks: owners, navigable corridor, protected bridge deck and source anchor."""
from pathlib import Path
from collections import Counter
import json,hashlib
import shapely as sh
import numpy as np
root=Path(__file__).resolve().parents[1];p=root/'geography/kelurahan.json'
d=json.loads(p.read_text());bo=json.loads((root/'geography/kali-anyar-bankrooms.json').read_text())
assert hashlib.sha256(p.read_bytes()).hexdigest()==bo['surveySha256']
q=bo['private'];bank=d['bank'];sts=np.arange(len(bank))*5.
def P(z,side,depth=0):return (float(np.interp(z,sts,bank))+(0 if side==-1 else -25)+side*depth,z)
houses=[sh.Polygon(list(zip(h[3][::2],h[3][1::2]))) for h in d['homes']]
idx=sh.STRtree(houses);ids={h[0]:i for i,h in enumerate(d['homes'])}
seen=set();limits=Counter();starts={-1:[],1:[]};hist=Counter()
for key,side,z0,z1,use,dep,crest,top,partner in q:
 assert key not in seen and side in (-1,1);seen.add(key)
 assert .4<dep<=3.11 and -1<crest<.4 and (top==0 or top>1.8)
 for f in [.02,.25,.50,.75,.98]:
  z=z0+f*(z1-z0);pt=sh.Point(P(z,side));i=int(idx.nearest(pt));h=houses[ids[key]]
  assert abs(pt.distance(h)-pt.distance(houses[i]))<.095,(key,z,pt.distance(h),pt.distance(houses[i]))
  assert pt.distance(h)<7.6 and (z>226.94 or z<221.06) and (z>603.94 or z<598.06)
 if partner:
  assert key==578346 and partner==254811 and use=='gudang' and side==1 and z1<222
  assert sh.Point(P((z0+z1)/2,side)).distance(houses[ids[partner]])<=6.4
 if key==547145:assert use=='jemur' and z1<=598.04 and side==1
 starts[side].append((z0,z1,dep));hist[use]+=1;limits[side]+=z1-z0
assert len(q)>=250 and len(hist)==7 and all(v>=5 for v in hist.values())
assert sum(r[-1]==254811 for r in q)==sum(r[0]==547145 for r in q)==1
for side,runs in starts.items():
 assert 500<limits[side]<810
 assert all(hi<lo2-.012 for (_,hi,_),(lo2,_,_) in zip(runs,runs[1:]))
# Use actual horizon and compare metre-by-metre along the shared 25m cadastral
# channel. Geometry extends beyond the depth parameter only at a projecting eave.
free=min(25-sum(max([dep+.23 for lo,hi,dep in r if lo<=z<=hi]+[0]) for r in starts.values()) for z in np.arange(0,850,.25))
assert free>18.0
print('KAV2_BANK_GIS',len(q),'private frontage parcels',dict(hist),'length',round(sum(limits.values()),1),'min clear channel',round(free,2),'m; actual owner-nearest throughout; both bridge exclusion bands clear')
