"""Bake private wet-edge workspaces from the actual adjacent registered parcels; no imaginary lots."""
from pathlib import Path
from collections import Counter
import hashlib,json
import numpy as np
import shapely as sh
ROOT=Path(__file__).resolve().parents[1];p=ROOT/'geography/kelurahan.json'
d=json.loads(p.read_text());bank=d['bank'];ts=np.arange(len(bank))*5.
polys=[sh.Polygon(list(zip(row[3][::2],row[3][1::2]))) for row in d['homes']]
index=sh.STRtree(polys)
def k(z):return float(np.interp(z,ts,bank))
def point(side,z):return sh.Point(k(z)+(-25 if side==1 else 0),z)
# +1=west (bank on left, projects east into water), -1=east (projects west).
def station(side,z):
 q=point(side,z);nearest=int(index.nearest(q));return nearest,q.distance(polys[nearest])
def raw_runs(side):
 last=-1;start=None;zz=list(np.arange(.3,849.7,.20))
 for n,z in enumerate(zz):
  i,gap=station(side,z)
  if min(abs(z-224),abs(z-601))<=2.98 or gap>7.2:i=-1
  if i!=last:
   if last>=0:yield last,start,z
   last,start=i,z
 if last>=0:yield last,start,zz[-1]
def kind(i):
 key,floors,use,_=d['homes'][i];rw,rt,fam,pop=d['register'][i]
 if use in (5,11,13):return 'gudang'
 if key==547145 or use in (2,6):return 'jemur'
 if use in (7,9,10):return 'kerja'
 if use in (1,3,8,12):return 'dapur'
 if use==4:return 'teras'
 # Orient domestic annexes to actual existing front/side/back. Exposed gaps
 # and planted/stony slope form longer runs, rather than alternating per hut.
 q=polys[i];cy=q.centroid.y;di=abs(q.centroid.x-k(cy));west=q.centroid.x<k(cy)-16
 sector=int(cy//38)
 if ((sector*7+(4 if west else 13))%11)<(4 if west else 2) and floors<3:return 'talud'
 if (pop+key//7)%11==2:return 'kebun'
 if floors>=2 and fam>1 and key%4<2:return 'jemur'
 if (fam+pop)%5==0:return 'kerja'
 if key%7==1:return 'kebun'
 return 'teras'
rows=[]
for side in (1,-1):
 for i,z0,z1 in raw_runs(side):
  key,floors,use,_=d['homes'][i]
  c=kind(i);partner=0
  # Parcel 254811 itself faces the protected crossing centre. Its nearest
  # upstream existing bay can receive its goods without building on the bridge.
  if side==1 and key==578346 and z1>218 and z0<222:
   c='gudang';partner=254811
  rim=.11+(key%29)*.013 if c not in ('talud','kebun') else .075
  if partner!=0:rim=.105  # a compact shared receiving rack, no side-wall thickness introduced
  z0=round(z0+rim,3);z1=round(z1-rim,3)
  if z1-z0<(1.35 if c in ('talud','kebun') else 1.62):continue
  # Station cuts mark change of the actually nearest real household, not an
  # arbitrary 5 m quantization. No changes are made to cadastral geometry.
  mid=(z0+z1)/2;q=point(side,mid); width=z1-z0
  depth=min(3.08,max(.51,.44+(width*.17)+(floors-1)*.21+
      {'gudang':.71,'jemur':.53,'kerja':.49,'dapur':.41,'teras':.20,'kebun':.12,'talud':.54}[c]))
  crest={'gudang':.12,'jemur':-.03,'kerja':.08,'dapur':.11,'teras':-.09,'kebun':-.37,'talud':-.40}[c]+(key%9-4)*.016
  # Dry commodities carry their weight on masonry; exposed edge zones step down.
  roof=c in ('gudang','kerja','dapur') or (c=='teras' and floors>1 and width>3.3 and key%3!=1)
  if width<2.36 and c!='gudang':roof=False
  rz=1.96+(key%27)*.017+ min(.48,(floors-1)*.17) if roof else 0.
  rows.append([key,side,z0,z1,c,round(depth,3),round(crest,3),round(rz,3),partner])
result={'version':1,'surveySha256':hashlib.sha256(p.read_bytes()).hexdigest(),'private':rows}
out=ROOT/'geography/kali-anyar-bankrooms.json';out.write_text(json.dumps(result,separators=(',',':'))+'\n')
print(len(rows),dict(Counter(v[4] for v in rows)),'metres',round(sum(v[3]-v[2] for v in rows)), 'bridge:',[v for v in rows if v[0] in [254811,547145] or v[-1]==254811])
