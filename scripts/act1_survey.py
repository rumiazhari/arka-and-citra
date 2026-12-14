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
from act1_fit import modules,row_positions
# Capacity and use are reconciled to the architectural catalogue, not added twice.
for p in plots:
    n=p['id']
    p['capacity']=10 if n in ('Kost','KosTimur') else 2 if n in ('Warung','Kios','Apotek') else 1 if n in ('Bengkel','TambalBan','TukangKayu') else 0 if n in ('Mushola','PosRonda') else 4
mods=modules()
for i,(items,y,route) in enumerate([(mods[:8],0,'ridge'),(mods[8:18],-2.8,'terrace'),(mods[18:],-5.6,'towpath')]):
    xs,z=row_positions(items,i)
    for x,p in zip(xs,items):
        lot(f'ACT1-RB-{p["n"]:02}',x,z,0,p['w'],p['d'],p['f'],p['j'],
            {'F':'home','R':'boarding','S':'shop house','W':'water service','V':'service'}[p['use']],p['beds'],route,y,p['r']*.16)
assert sum(p['capacity'] for p in plots)==250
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
