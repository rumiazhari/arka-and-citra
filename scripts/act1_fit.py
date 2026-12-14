from pathlib import Path
import re,math
root=Path(__file__).resolve().parents[1]
catalog=root/'src/RiverCatalogue.cs'
def modules():
    lines=catalog.read_text()
    result=[]
    for m in re.finditer(r'new\((\d+),"([^"]+)",([ATBC]),([FRSWV]),(\d+),(\d+),(\d+),(\d+),(\d+),(\d+),',lines):
        n,title,zone,use,beds,w,d,f,r,j=m.groups()
        n,beds,w,d,f,r,j=map(int,(n,beds,w,d,f,r,j))
        result.append(dict(n=n,title=title,zone=zone,use=use,beds=beds,w=w/100,d=d/100,f=f,r=r,j=j/100,side=1.35 if n in (2,12,22) else .15))
    assert len(result)==28
    return result
def row_positions(items,row):
    # Keep public access lanes, exact catalogue widths, depth and storeys.
    z=[37,57,73.4][row]
    lo,hi=-53, (53 if row==0 else 39)
    gaps=[[-25.16,-4.65,16.3],[-46,-26,-5,15,34],[-39,-13,8,31]][row]
    blocked=[(v-1.42,v+1.42) for v in gaps]
    if row==0: blocked +=[(7.1,9.1)] # existing shade tree
    targets=[-43,-49,-48][row]
    oldw=[[9,8,10,8,9,10,8,9],[8,7,9,8,8,7,9,8,7,8],[7,8,8,9,8,8,7,8,8,7]][row]
    old=[]
    for k,w in enumerate(oldw):
        old.append(targets+w/2)
        targets+=w+[1.65,1.35,1.85][k%3]
    states={int(lo*10):(0,[])}
    for i,p in enumerate(items):
        candidates={}
        for x10 in range(int(lo*10),int(hi*10)+1):
            x=x10/10
            end=x+p['w']+p['side']
            if end>hi:continue
            # avoid entire access lines, not only stairs on the rear edge
            if (row!=1 or z-p["d"]<47.85) and any(x-.20<b and end+.20>a for a,b in blocked):continue
            prior=[(v[0],v[1]) for k,v in states.items() if k<=x10]
            if not prior:continue
            cost,positions=min(prior,key=lambda v:v[0])
            key=math.ceil((end+.95)*10)
            v=(cost+(x+p['w']/2-old[i])**2,positions+[x])
            if key not in candidates or v[0]<candidates[key][0]:candidates[key]=v
        states=candidates
        if not states:raise ValueError(f'no layout row={row} item={p["n"]}')
    return min(states.values(),key=lambda v:v[0])[1],z
if __name__=='__main__':
    for i,items in enumerate([modules()[:8],modules()[8:18],modules()[18:]]):
        print(i,row_positions(items,i))
