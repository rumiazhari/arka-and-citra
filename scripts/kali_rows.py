"""Orthogonal terraces. The local X axis is always the original kerb."""
import math
import random
import shapely as geo
from shapely.geometry.polygon import orient
from shapely import Polygon,Point

def segments(points):
    return zip(points,points[1:]+points[:1])

def frame(a,b):
    length=math.dist(a,b)
    u,v=(b[0]-a[0])/length,(b[1]-a[1])/length
    def local(point):
        x,y=point[0]-a[0],point[1]-a[1]
        return x*u+y*v,y*u-x*v
    def world(x,z):
        return a[0]+x*u-z*v,a[1]+x*v+z*u
    return length,local,world

def obstacles(lines,local):
    return [(local(a),local(b)) for a,b in lines]

def cast(a,b,lo,hi):
    # Projection of the part of segment a-b within a closed strip.
    x,y=a
    X,Y=b
    if x>X:x,y,X,Y=X,Y,x,y
    if x>hi or X<lo:return None
    if X!=x:
        slope=(Y-y)/(X-x)
        if x<lo:y+=(lo-x)*slope
        if X>hi:Y-=(X-hi)*slope
    return min(y,Y),max(y,Y)

def frontage(length,lines,depth):
    spans=[(.014,length-.014)]
    for (x,z),(X,Z) in lines:
        pair=cast((z,x),(Z,X),.00001,depth)
        if not pair:continue
        lo,hi=pair[0]-.012,pair[1]+.012
        out=[]
        for a,b in spans:
            if hi<=a or lo>=b:out.append((a,b))
            else:
                if lo-a>=3.15:out.append((a,lo))
                if b-hi>=3.15:out.append((hi,b))
        spans=out
    return spans

def reach(lines,l,r,start):
    limit=13
    for a,b in lines:
        hit=cast(a,b,l+.00001,r-.00001)
        if hit and hit[1]>start+.00001:limit=min(limit,hit[0]-.015)
    return limit

def row_block(p,rng):
    rim=list(orient(p,sign=1).exterior.coords)[:-1]
    boundary=list(segments(rim))
    for hole in p.interiors:boundary.extend(segments(list(hole.coords)[:-1]))
    built=[]
    # Long rows take priority. Reserve the far side for doors on the
    # opposite street. Shorter frontages then fill the corners.
    for a,b in sorted(segments(rim),key=lambda pair:-math.dist(*pair)):
        w,local,world=frame(a,b)
        if w<3.18:continue
        lines=obstacles(boundary+[e for block in built for e in segments(block)],local)
        for l,r in frontage(w,lines,3.28):
            if r-l<3.15:continue
            n=max(1,min(int((r-l)/3.16),round((r-l)/rng.uniform(3.70,4.55))))
            widths=[rng.uniform(.88,1.12) for _ in range(n)]
            step=(r-l- .012*(n-1))/sum(widths)
            for size in widths:
                end=l+step*size
                depth=reach(lines,l,end,0)
                if depth>=3.20:
                    d=depth if depth<7.35 else min(rng.uniform(5.5,8.4),depth*.49)
                    pts=[world(l,0),world(end,0),world(end,d),world(l,d)]
                    if p.buffer(.00001).covers(Polygon(pts)):built.append(pts)
                l=end+.012
    # Expand a full-width core first, then one rectangular rear wing
    # into the remaining depth. Wings never narrow the street entrance.
    for i,points in enumerate(built):
        w,local,world=frame(*points[:2])
        lines=obstacles(boundary+[e for j,block in enumerate(built) if j!=i for e in segments(block)],local)
        d=max(local(points[2])[1],min(10.8,reach(lines,0,w,0)))
        options=[(w*d,0,w,d,d)]
        for left,right in [(0,w*.63),(w*.37,w),(w*.23,w*.77)]:
            if right-left<2.16:continue
            tall=min(11.4,reach(lines,left,right,0))
            core=min(d,tall-1.68)
            if core<3.25:continue
            gain=(right-left)*(tall-core)
            # A modest side court at occasional corners, even on a deep
            # rectangular lot. Keep usable bedrooms in the main rectangle.
            score=w*core+gain
            if w>=4.25 and d>=6.9 and rng.random()<.14:score+=w*1.05
            options.append((score,left,right,core,tall))
        _,l,r,d,h=max(options)
        shape=[(0,0),(w,0),(w,d)]
        if h>d:
            if r<w:shape.append((r,d))
            else:shape.pop()
            shape.extend([(r,h),(l,h)])
            if l>0:shape.extend([(l,d),(0,d)])
        else:shape.append((0,d))
        built[i]=[world(x,y) for x,y in shape]
    return built


def yards(p,plots):
    # Snap only for the boolean operation. Split long, narrow courts at
    # regular intervals so the renderer can furnish each pocket separately.
    land=geo.set_precision(p,.00001)
    rest=geo.difference(land,geo.union_all([Polygon(v) for v in plots]),grid_size=.00001)
    def cut(piece):
        if piece.geom_type!='Polygon' or piece.area<.0001:return
        x,y,X,Y=piece.bounds
        if max(X-x,Y-y)>8 or piece.interiors:
            boxes=([geo.box(x-1,y-1,(x+X)/2,Y+1),geo.box((x+X)/2,y-1,X+1,Y+1)] if X-x>Y-y else
                   [geo.box(x-1,y-1,X+1,(y+Y)/2),geo.box(x-1,(y+Y)/2,X+1,Y+1)])
            for box in boxes:
                for child in geo.get_parts(geo.intersection(piece,box,grid_size=.00001)):yield from cut(child)
        else:yield piece
    for g in geo.get_parts(rest):yield from cut(g)

def row_houses(frontages,roads,tree,bank,pos):
    rng=random.Random(972)
    blocks=[row_block(p,rng) for p in frontages]
    # Retain the survey's building count. Combining the deeper pairs of
    # co-linear neighbours yields broad family houses and civic frontages.
    excess=sum(map(len,blocks))-13510
    pairs=[]
    for k,row in enumerate(blocks):
        for i,(a,b) in enumerate(zip(row,row[1:])):
            if len(a)!=4 or len(b)!=4 or abs(math.dist(a[1],b[0])-.012)>.00001:continue
            depth=min(math.dist(a[1],a[2]),math.dist(b[1],b[2]))
            pairs.append((depth+rng.uniform(0,2),k,i))
    for _,k,i in sorted(pairs,reverse=True):
        if not excess:break
        a,b=blocks[k][i:i+2]
        if not a or not b or len(a)!=4 or len(b)!=4 or math.dist(a[0],b[1])>10.6:continue
        w,local,world=frame(a[0],b[1])
        if abs(local(a[1])[1])>.00001:continue
        z,Z=local(a[2])[1],local(b[2])[1]
        depth=min(z,Z)
        if abs(z-Z)>1.4:
            seam=local(b[0] if Z>z else a[1])[0]
            profile=[(w,Z),(seam,Z),(seam,z),(0,z)]
        elif depth>6.45 and rng.random()<.54:
            profile=[(w,depth-1.7),(.78*w,depth-1.7),(.78*w,depth),
                     (.22*w,depth),(.22*w,depth-1.7),(0,depth-1.7)]
        else:profile=[(w,depth),(0,depth)]
        blocks[k][i]=[a[0],b[1]]+[world(x,y) for x,y in profile]
        blocks[k][i+1]=None
        excess-=1
    assert excess==0
    # Later cross-streets can leave rounded end caps in an earlier block.
    # Set back the whole facade at that kerb, never bevel its corners.
    caps=geo.STRtree([line.buffer(w/2,quad_segs=3) for line,w,_ in roads])
    homes=[];gardens=[]
    keys=rng.sample(range(1,1000000),13510)
    for p,row in zip(frontages,blocks):
        row=[v for v in row if v]
        for v in row:
            shell=Polygon(v)
            _,local,world=frame(*v[:2])
            for j in caps.query(shell.buffer(-.00002),predicate='intersects'):
                overlap=shell.intersection(caps.geometries[j])
                shift=max(local(pt)[1] for pt in geo.get_coordinates(overlap))+.003
                assert shift<.55
                v[:2]=[world(local(q)[0],shift) for q in v[:2]]
        gardens.extend(yards(p,row))
        for v in row:
            w,local,_=frame(*v[:2])
            depth=min(local(a)[1] for a in v[2:])
            pt=Point((v[0][0]+v[1][0])/2,(v[0][1]+v[1][1])/2)
            _,_,asp=roads[tree.nearest(pt)]
            storeys=rng.choices([1,2,3],[18,51,31] if asp else [43,48,9])[0]
            if 0<pt.x-bank(pt.y)<90 and storeys==1 and rng.random()<.63:storeys=2
            if min(w,depth)<3.45 or max(w,depth)<4.5 or (len(v)>4 and depth<4.5):storeys=1
            market=pt.distance(Point(pos(.62,477)))<36
            use=rng.randrange(1,14) if rng.random()<(.91 if market else .55 if asp else .08) else 0
            homes.append([keys.pop(),storeys,use,[round(x,5) for point in v for x in point]])
    return homes,gardens
