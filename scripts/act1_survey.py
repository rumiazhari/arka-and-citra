"""Publish the shared survey, including an audit copy of the immutable core."""
from pathlib import Path
import math, json, re, sys
ROOT = Path(__file__).resolve().parents[1]
SURVEY = ROOT / "geography/act1.json"
plots = []
def lot(name,x,z,yaw,w,d,f,entry,use,beds,route,y=0,step=0):
    t=math.radians(yaw)
    def point(u,v):
        return [round(x+u*math.cos(t)+v*math.sin(t),5),round(z-u*math.sin(t)+v*math.cos(t),5)]
    ex,ez=point(entry,0)
    plots.append(dict(id=name,polygon=[point(0,0),point(w,0),point(w,-d),point(0,-d)],
        yaw=yaw,ground=y,entrance=[ex,y+step,ez],floors=f,function=use,capacity=beds,access=route))

uses=dict(Mushola="prayer hall",PosRonda="watch post",Warung="food stall",Apotek="pharmacy",
          Bengkel="workshop",TambalBan="tire repair",TukangKayu="carpentry",Jahit="tailor home",
          Kios="shop house",Kost="boarding",KosTimur="boarding")
source=(ROOT/"src/PainterlyBenchmark.Kampung.cs").read_text()
for name,line in re.findall(r'Site\("(\w+)",(.*)\);',source):
    parts=line.split(',')
    x,z,r,w,d=map(lambda a:float(a.rstrip('f')),parts[:5])
    shop=name in 'Warung Bengkel TukangKayu PosRonda Mushola TambalBan Kios'.split()
    entry=w*(.5 if shop else .63 if int(parts[-1])%3==1 else .39)
    use=uses.get(name,'home')
    lot(name,x,z,r,w,d,int(parts[5]),entry,use,0 if use in list(uses.values())[:7] else 8 if use=='boarding' else 4,
        'Jalan' if z>10 else 'gang-utara' if z< -10 else 'gang-tengah')
assert len(plots)==32
rows=[
    (-43,[9,8,10,8,9,10,8,9],37,0,'ridge'),
    (-49,[8,7,9,8,8,7,9,8,7,8],56,-2.8,'terrace'),
    (-48,[7,8,8,9,8,8,7,8,8,7],74,-5.6,'towpath')]
for x,widths,z,y,route in rows:
    for col,w in enumerate(widths):
        k=len(plots)-31
        face=z+[0,.35,-.35,.15,-.12][k%5]
        lot(f'ACT1-RB-{k:02}',x,face,[0,1,-2,0,2][k%5],w,
            round(face-(z-6.25)+.18*(k%3),3),[2,1,2,3,2][k%5],w*(.31 if k%2 else .64),
            {3:'shop house',10:'laundry home',14:'boarding',21:'repair home',25:'food stall home'}.get(k,'home'),
            7 if k==14 else 5,route,y,.30 if k%4==1 else 0)
        x+=w+[1.65,1.35,1.85][k%3]
stairs=[dict(id=f'S{i+1:02}',top=[x,y,z],bottom=[x,round(y-2.8,2),z+6],width=1.8 if i%3 else 2)
        for i,(x,y,z) in enumerate([(x,0,41) for x in [-46,-26,-5,15,34]]+
                                   [(x,-2.8,60) for x in [-39,-13,8,31]])]
banks=[]
for x in range(-88,89):
    z=79+1.35*math.sin(x*.105)+.85*math.cos(x*.207)+.21*math.sin(x*.71)
    banks.append([x,round(z,3),round(z+13+1.8*math.cos(x*.13)+.65*math.sin(x*.33),3)])
data=dict(version=1,units="metres",datum=-5.6,plots=plots,stairs=stairs,
    ramps=[[[41,y,z],[52,y-1.4,z],[52,y-1.4,z+3],[41,round(y-2.8,2),z+3]]
           for y,z in [(0,42.5),(-2.8,61.5)]],
    banks=banks,waterY=-7,bridges=[dict(id='principal',x=13,width=2.6),dict(id='service',x=-31,width=1.6)],
    exits={'westPortal':[-28,0,8.3],'eastPortal':[28,0,14],'farBank':[13,-5.6,99]},
    access={'Jalan':14,'gang-utara':-15,'gang-tengah':.4,'ridge':39,'terrace':58,'towpath':75.9})
payload=json.dumps(data,indent=2)+'\n'
if '--check' in sys.argv:
    assert SURVEY.read_text()==payload
else:
    SURVEY.write_text(payload)
print(len(plots),sum(l['capacity'] for l in plots))
