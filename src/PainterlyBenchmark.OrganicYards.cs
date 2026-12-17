using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private static readonly string[] BagColors=["#292925","#3b3832","#242729","#595349","#a09783","#a34b40","#577b8c","#b7a254","#64705a"];
    private readonly List<(Rect2 area,float y,string use)> organicYards=new();
    private int bagCount,marketCount,puddleCount,heapCount;
    // Bulging filled bags, with an irregular lower ring, shoulder, puckered
    // neck and tied top. Shared mesh batches avoid a rigid body per bag.
    private void FilledBag(Joinery bag,Vector3 p,float w,float h,int seed){
        var c=new Color(Pick(BagColors,seed));float phase=Fr(seed,1,9)*Mathf.Tau;
        float[] ys=[0,.13f,.47f,.74f,.93f,1.02f];
        float[] rs=[.29f,.47f,.52f,.43f,.22f,.065f];
        const int N=14;
        Vector3 V(int row,int j){
            float a=phase+Mathf.Tau*j/N;
            float r=w*rs[row]*(.83f+.30f*Fr(seed,row,j%N));
            return p+new Vector3(r*Cos(a)+.05f*w*Sin(row+seed),h*ys[row],r*.81f*Sin(a));
        }
        for(int k=0;k<ys.Length-1;k++)for(int j=0;j<N;j++){
            var tint=c.Lightened(.045f*Fr(seed,k,j)).Darkened(.10f*((j+k)%2));
            bag.Shape.Quad(V(k,j),V(k,j+1),V(k+1,j+1),V(k+1,j),tint);
        }
        var tip=p+Vector3.Up*(h*1.04f);
        bag.Beam(tip-Vector3.Right*w*.085f,tip+Vector3.Right*w*.11f,w*.047f,Pick(BagColors,seed),5);
        bagCount++;
    }
    private void BrokenCrate(Joinery wood,Vector3 p,float w,int seed){
        float d=w*.66f,h=w*.39f;
        for(int j=0;j<4;j++){
            wood.Plank(p.X-w*.5f+(j+.5f)*w/4,p.Y+.035f,p.Z,w/4-.009f,.07f,d,Pick(ScrapWood,seed+j));
            if(j==3 && seed%2==0)continue;
            foreach(float side in new[]{-1f,1f})
                wood.Plank(p.X-w*.5f+(j+.5f)*w/4,p.Y+h*.52f,p.Z+side*d/2,w/4-.014f,h,.04f,Pick(ScrapWood,seed+j));
        }
        foreach(float x in new[]{p.X-w/2,p.X+w/2}){
            for(int j=0;j<3;j++)wood.Plank(x,p.Y+.08f+j*h/3,p.Z,.045f,h/3-.015f,d,Pick(ScrapWood,seed+j));
        }
    }
    // Salvage is sorted into cribs, not a carpet of suspended bags.
    // Keep the original solid core and clear shoulder around each pocket.
    private void WasteHeap(Node3D parent,Rect2 r,float y,int seed,float height){
        var bags=new Joinery();var wood=new Joinery();var litter=new Joinery();
        var c=r.GetCenter();
        float w=r.Size.X*.68f,d=r.Size.Y*.68f,h=height*.48f;
        float back=c.Y>90?1f:-1f;
        int nx=w>1.5f?5:3,nz=d>1?4:3;
        float cell=Min(w/nx,d/nz*1.22f);
        for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
            int s=seed*19+i*nz+j;
            float x=c.X+w*((i+.5f)/nx-.5f);
            float z=c.Y+back*d*((j+.5f)/nz-.5f);
            float rise=h*(.69f+.28f*Fr(s,4,8)+.12f*j);
            FilledBag(bags,new(x,y+.016f,z),cell*.96f,rise,s);
            if(j==nz-1&&Fr(s,1,7)>.4f)
                FilledBag(bags,new(x,y+rise*.85f,z),cell*.84f,cell*.85f,s+9);
        }
        // Low reclaimed slats are held by corner stakes. Leave a ragged
        // opening on the working side, with the broken crate against it.
        foreach(float dx in new[]{-1f,1f}){
            float x=c.X+dx*w*.49f;
            foreach(float dz in new[]{-1f,1f})
                wood.Plank(x,y+h*.56f,c.Y+dz*d*.49f,.048f,h*1.12f,.048f,"#645039");
            for(int i=0;i<2+seed%2;i++)
                wood.Plank(x,y+h*(.14f+i*.29f),c.Y,.04f,h*.24f,d,Pick(ScrapWood,seed+i));
        }
        for(int i=0;i<2;i++)
            wood.Plank(c.X,y+h*(.19f+.38f*i),c.Y+back*d*.5f,w,h*.31f,.04f,Pick(ScrapWood,seed+i));
        float edge=c.Y-back*d*.6f;
        BrokenCrate(wood,new(c.X-w*.23f,y+.022f,edge),Min(.49f,d*.43f),seed);
        for(int i=0;i<4;i++)
            PlaceStaticScrap(litter,wood,new(c.X+w*(.07f+i*.09f),y+.026f,edge),seed+i,.15f);
        Place(bags,"#b5b1a2",parent,.24f,FinishKind.Paint);
        Place(wood,"#bda889",parent,.54f,FinishKind.Wood);
        Place(litter,"#c4beb0",parent,.28f,FinishKind.Paint);
        Solid(parent,new(c.X,y+h*.5f,c.Y),new(w,h,d));
        heapCount++;
    }
    private void AbandonedStall(Node3D parent,Rect2 r,float y,int seed){
        var wood=new Joinery();var goods=new Joinery();var fabric=new Joinery();
        var c=r.GetCenter();float w=r.Size.X-.10f,d=r.Size.Y-.10f;
        float benchW=w*.82f,benchD=d*.43f,z=c.Y+.12f;
        // The aisle is outside the reserved rectangle. Four rough posts
        // carry a sagging patchwork roof over a disused produce counter.
        foreach(float x in new[]{c.X-w/2+.06f,c.X+w/2-.06f})
            foreach(float zz in new[]{c.Y-d/2+.06f,c.Y+d/2-.06f}){
                wood.Beam(new(x,y,zz),new(x+.035f,y+2.08f+Fr(seed,(int)(x*13),1)*.29f,zz),.035f,"#8e7752",5);
                Solid(parent,new(x,y+1,zz),new(.095f,2,.095f));
            }
        wood.Plank(c.X,y+.78f,z,benchW,.09f,benchD,"#826746");
        foreach(float x in new[]{c.X-benchW*.44f,c.X+benchW*.44f})
            foreach(float zz in new[]{z-benchD*.4f,z+benchD*.4f})wood.Plank(x,y+.37f,zz,.08f,.74f,.08f,"#745d41");
        Solid(parent,new(c.X,y+.40f,z),new(benchW,.80f,benchD));
        for(int j=0;j<3;j++){
            float x=c.X-benchW*.29f+j*benchW*.29f;
            BrokenCrate(wood,new(x,y+.83f,z),Min(.37f,benchW*.26f),seed+j);
            // Collapsed produce and discarded green leaves.
            for(int k=0;k<7;k++){
                var p=new Vector3(x+(Fr(seed,j,k)-.5f)*.25f,y+.87f,z+(Fr(seed,k,j)-.5f)*.21f);
                goods.Beam(p,p+new Vector3(.06f,.025f,.045f),.032f,k%3==0?"#9d8052":"#526541",5);
            }
        }
        BrokenCrate(wood,new(c.X-w*.25f,y+.02f,c.Y-d*.23f),Min(.47f,w*.29f),seed+19);
        FilledBag(goods,new(c.X+w*.24f,y+.02f,c.Y-d*.24f),.36f,.31f,seed+3);
        // Lath and a different tarp on each side of the seam.
        Vector3 P(float u,float v)=>new(c.X+u,y+2.20f+.14f*(v/d)-.12f*Sin((u/w+.5f)*PI)*Sin((v/d+.5f)*PI),c.Y+v);
        for(int i=0;i<15;i++){
            float a=-w/2+w*i/15,b=-w/2+w*(i+1)/15;
            var col=new Color(Pick(i%4==0?ScrapMetal:ScrapCloth,seed+i/5));
            fabric.Shape.FlatQuad(P(a,-d/2),P(b,-d/2),P(b,0),P(a,0),col);
            if(i%7!=2)fabric.Shape.FlatQuad(P(a,0),P(b,0),P(b,d/2),P(a,d/2),col.Darkened(.1f));
        }
        wood.Beam(P(-w/2,0),P(w/2,0),.044f,"#836d4b");
        wood.Beam(P(-w/2,-d/2),P(-w/2,d/2),.033f,"#836d4b");
        wood.Beam(P(w/2,-d/2),P(w/2,d/2),.033f,"#836d4b");
        // Reused cloth tied to the back posts; leave the front aisle open.
        if(seed%2==0){
            float rear=c.Y-d/2+.06f;
            Vector3 Line(float t)=>new(c.X+(t-.5f)*(w-.12f),
                y+1.88f+.09f*t-.13f*Sin(t*PI),rear);
            string[] faded=["#686e5f","#7d695b","#52616a"];
            for(int j=0;j<8;j++)wood.Beam(Line(j/8f),Line((j+1)/8f),.008f,"#71614e",5);
            float offset=.04f+.13f*Fr(seed,2,14);
            for(int strip=0;strip<2;strip++){
                float start=offset+strip*.35f;
                float width=.20f+.08f*Fr(seed,strip,7);
                float drop=.48f+.24f*Fr(seed,strip,11);
                Color tint=new(Pick(faded,seed+strip));
                Vector3 Hem(float t){
                    var top=Line(start+t*width);
                    return top+new Vector3(.015f*t,-drop+.05f*t+.022f*Sin(t*2*PI),.06f+.022f*Sin(t*3*PI));
                }
                for(int j=0;j<5;j++){
                    float ta=j/5f,tb=(j+1)/5f;
                    var aTop=Line(start+ta*width); var bTop=Line(start+tb*width);
                    var ha=Hem(ta); var hb=Hem(tb);
                    var shade=tint.Darkened(.025f*(j%2));
                    fabric.Shape.FlatQuad(aTop,bTop,hb,ha,shade);
                    var back=Vector3.Back*.002f;
                    fabric.Shape.FlatQuad(ha+back,hb+back,bTop+back,aTop+back,shade.Darkened(.06f));
                }
            }
        }
        Place(wood,"#b9a587",parent,.55f,FinishKind.Wood);
        Place(goods,"#c1b7a1",parent,.34f,FinishKind.Paint);
        Place(fabric,"#d4c9b0",parent,.42f,FinishKind.Paint);
        marketCount++;
    }
    private List<(Rect2 area,float y)> YardReservations(IReadOnlyList<Rect2>? shoreApproaches=null){
        var result=new List<(Rect2,float)>();
        foreach(var p in District.Plots.Skip(32)){
            var m=RiverCatalogue.Modules.Single(q=>q.Id==p.Id);
            var f=p.Footprint;
            float a=f.Min(v=>v.X)-.36f,b=f.Max(v=>v.X)+m.RightReserve+.20f;
            float c=f.Min(v=>v.Y)-m.Rear-.40f,d=f.Max(v=>v.Y)+m.Front+.75f;
            result.Add((new Rect2(a,c,b-a,d-c),p.Ground));
        }
        foreach(var p in DenseSites)
            result.Add((new Rect2(p.X-.22f,p.Z-p.D-.30f,p.W+.44f,p.D+1.52f),p.Y));
        foreach(var f in District.Stairs){
            float y=f.Bottom[1];
            float half=Max(2f,f.Width/2+.85f);
            result.Add((new Rect2(f.Top[0]-half,f.Top[2]-.5f,2*half,7.45f),y));
        }
        foreach(float x in new[]{-25.16f,-4.65f,16.3f})
            result.Add((new Rect2(x-1.05f,27,2.1f,12),0));
        // Retain the old switchbacks, crossings and main frontage paths.
        result.Add((new Rect2(39.2f,40.2f,15.8f,7.4f),Mid));
        result.Add((new Rect2(39.2f,59.2f,15.8f,7.4f),Low));
        foreach(var b in District.Bridges)result.Add((new Rect2(b.X-b.Width/2-1.2f,73,b.Width+2.4f,27),Low));
        if(shoreApproaches is not null)
            foreach(var corridor in shoreApproaches)result.Add((corridor,Low));
        result.AddRange(AlleyFormReservations());
        return result;
    }
    // A dry work surface upstairs; close to the water the same work happens
    // on narrow raised bamboo planks. Decorative only, no change to systems.
    private System.Action DailyPockets(Node3D parent,List<(Rect2 area,float y)> reserve,
        System.Action<Rect2,float,string,System.Action<Rect2>> stage){
        var timber=new Joinery();var salvaged=new Joinery();
        string[] wash=["#aaa887","#5d817a","#ab6550","#6e7890","#b49760"];
        int laundry=0,pumps=0,sorting=0;
        void Furnish(Rect2 r,float y,int seed,int use){
            var c=r.GetCenter();
            float dir=c.Y>90?-1:1,w=r.Size.X-.12f,d=r.Size.Y-.12f;
            float lift=y==Low?.31f:y==Mid?.21f:.13f;
            Vector3 P(float u,float h,float v)=>new(c.X+w*u,y+lift+h,c.Y+d*dir*v);
            void Stick(Vector3 a,Vector3 b,float radius)=>timber.Beam(a,b,radius,"#91714b",6);
            // Salvaged brick supports under the higher, drier plinths.
            foreach(float u in new[]{-.39f,.39f}){
                if(y==Low){
                    foreach(float v in new[]{-.33f,.33f})Stick(P(u,-lift,v),P(u,-.05f,v),.05f);
                    Stick(P(u,-.08f,-.45f),P(u,-.08f,.45f),.044f);
                }else for(int i=0;i<4;i++){
                    var p=P(u,-lift*.5f-.02f,(i-1.5f)*.22f);
                    salvaged.Plank(p.X,p.Y,p.Z,.15f,lift-.04f,d*.22f-.01f,i%2==1?"#865746":"#946451");
                }
            }
            int n=(int)(d/.16f)+1;
            for(int i=0;i<n;i++){
                var p=P(.018f*(Fr(seed,1,i)-.5f),-.024f,(i+.5f)/n-.5f);
                timber.Plank(p.X,p.Y,p.Z,w*(.95f+.048f*Fr(seed,i,3)),.048f,d/n-.009f,Pick(ScrapWood,seed+i));
            }
            float rear=-.36f;
            if(use==0){
                // A bowed line between uneven uprights, broad sarongs with
                // a woven border, and a low washbasin beneath.
                laundry++;
                float top=1.58f+.27f*Fr(seed,1,4);
                Vector3 Line(float t)=>P((t-.5f)*.88f,top+.11f*t-.16f*Sin(PI*t),rear+.10f*t);
                foreach(float t in new[]{0f,1f})Stick(Line(t)-Vector3.Up*(top+.11f*t+lift),Line(t)+Vector3.Up*.08f,.032f);
                for(int i=0;i<12;i++)timber.Beam(Line(i/12f),Line((i+1)/12f),.009f,"#544634",4);
                int count=w>2.5f?3:2;
                for(int i=0;i<count;i++){
                    float drop=.57f+.49f*Fr(seed,i,2);
                    var col=new Color(Pick(wash,seed+i));
                    Vector3 Cloth(float t,float f)=>Line((i+.04f+t*.85f)/count)+
                        new Vector3(.025f*t,-f*(drop+.034f*t),dir*f*(.08f+.035f*Sin(PI*t*4)));
                    for(int j=0;j<7;j++){
                        float a=j/7f,b=(j+1)/7f;
                        void Fold(float v,float end,Color tint){
                            var left=Cloth(a,v);var right=Cloth(b,v);
                            var bl=Cloth(a,end);var br=Cloth(b,end);
                            salvaged.Shape.FlatQuad(left,right,br,bl,tint);
                            var off=Vector3.Forward*(.002f*dir);
                            salvaged.Shape.FlatQuad(bl+off,br+off,right+off,left+off,tint.Darkened(.06f));
                        }
                        Fold(0,.84f,col.Darkened(.06f*(j%2)));
                        Fold(.84f,.9f,col.Lightened(.32f));
                        Fold(.9f,1,col);
                    }
                }
            }else if(use==1){
                // Cast hand pump with long lever and discharge over a basin.
                pumps++;
                var foot=P(-.25f,0,-.18f);var head=foot+Vector3.Up*.89f;
                salvaged.Beam(foot,head,.086f,"#42665f",9);
                salvaged.Beam(foot,foot+Vector3.Up*.085f,.136f,"#384b48",9);
                var mouth=head+new Vector3(.37f*w,-.23f,.25f*d*dir);
                salvaged.Beam(head-Vector3.Up*.2f,mouth,.04f,"#4d7565",7);
                salvaged.Beam(mouth,mouth-Vector3.Up*.1f,.04f,"#4d7565",7);
                salvaged.Beam(head,head+new Vector3(.52f,.27f,0),.025f,"#5d5950",7);
            }else{
                // Scrap merchant's half-shelter. Keep the low side at the
                // back and leave the front open toward the through lane.
                sorting++;
                float high=1.54f+.44f*Fr(seed,2,5);
                Vector3 Roof(float t,float v)=>P((t-.5f)*.96f,high+v*.32f-.15f*Sin(t*PI)+.08f*t,-.43f+v*.72f);
                foreach(float t in new[]{0f,1f}){
                    var a=Roof(t,0);var b=Roof(t,1);
                    Stick(new(a.X,y,a.Z),a,.04f);Stick(a,b,.04f);
                    Stick(a-Vector3.Up*.46f,Roof(t,.57f),.029f);
                }
                Stick(Roof(0,0),Roof(1,0),.036f);
                for(int j=0;j<9;j++){
                    float a=j/9f,b=(j+1)/9f;
                    var col=new Color(Pick(wash,seed+j/7)).Darkened(.1f*(j%2));
                    salvaged.Shape.FlatQuad(Roof(a,0),Roof(b,0),Roof(b,1),Roof(a,1),col);
                    var down=Vector3.Down*.003f;
                    salvaged.Shape.FlatQuad(Roof(a,1)+down,Roof(b,1)+down,Roof(b,0)+down,Roof(a,0)+down,col.Darkened(.12f));
                }
                for(int i=0;i<4;i++)FilledBag(salvaged,P(-.27f+i*.175f,0,-.19f),Min(w*.18f,.43f),.42f+.29f*Fr(seed,3,i),seed+i);
            }
            if(use<2){
                var bottom=P(.12f,0,.07f);
                float radius=Min(.35f,Min(w,d)*.23f);
                var rim=bottom+Vector3.Up*.24f;
                salvaged.Beam(bottom,rim,radius,"#436b73",14);
                salvaged.Beam(rim,rim+Vector3.Up*.025f,radius+.023f,"#87a7a1",14);
                salvaged.Beam(rim+Vector3.Up*.025f,rim+Vector3.Up*.029f,radius*.91f,"#374e49",14);
            }else BrokenCrate(timber,P(.24f,0,.23f),Min(.54f,w*.32f),seed+1);
            // Single conservative core below the waist, no posts in the alley.
            Solid(parent,new(c.X,y+(lift+.25f)*.5f,c.Y),new(w*.95f,lift+.25f,d*.91f));
        }
        // Pack larger shared work areas first, then make use of smaller
        // remnants. Keep the full approaches and a bypass around every unit.
        var bands=new[]{(0f,28f,36.5f),(Mid,41.6f,46.5f),(Mid,49f,57f),(Low,60.5f,63.8f),(Low,66f,73.2f),(Low,94.4f,97.75f)};
        int ordinal=0;
        foreach(var (y,start,end) in bands){
            foreach(var (w,d) in new[]{(3.58f,2.1f),(2.32f,1.56f),(1.37f,1.19f)}){
                var candidates=new List<(Rect2 r,float rank)>();
                for(float x=-53;x+w<54;x+=.74f)for(float z=start;z+d<end;z+=.49f){
                    int key=(int)((x+60)*157+z*1261);
                    var r=new Rect2(x,z,w-.17f*Fr(key,3,1),d-.08f*Fr(key,4,2));
                    if(start>90&&Enumerable.Range(0,9).Any(i=>z<District.Bank(x+w*i/8,2)+1.15f))continue;
                    if(reserve.Any(v=>Abs(v.y-y)<.01f&&v.area.Intersects(r.Grow(.68f))))continue;
                    if(organicYards.Any(v=>Abs(v.y-y)<.01f&&v.area.Grow(1.04f).Intersects(r)))continue;
                    candidates.Add((r,Fr(key,2,6)));
                }
                foreach(var (r,_) in candidates.OrderByDescending(p=>p.rank)){
                    if(organicYards.Any(v=>Abs(v.y-y)<.01f&&v.area.Grow(1.04f).Intersects(r)))continue;
                    int seed=6250+ordinal++;
                    int use=(int)(Fr(seed,4,1)*3)%3;
                    stage(r,y,use==0?"wash":use==1?"pump":"sorting",at=>Furnish(at,y,seed,use));
                }
            }
        }
        // Complete these batches only when all deferred yards are settled.
        return ()=>{
            if(laundry+pumps+sorting>0){
                Place(timber,"#c9ae89",parent,.61f,FinishKind.Wood);
                Place(salvaged,"#d3c8b3",parent,.35f,FinishKind.Paint);
            }
            GD.Print($"YARD ACTIVITIES laundry={laundry} pumps={pumps} salvage={sorting}");
        };
    }

    private void PaintYardWear(Node3D parent){
        var earth=new Joinery();
        // Irregular ground scuffs unite the cribs and new work platforms;
        // this is surface wear only, never a new raised walking plane.
        foreach(var (r,y,_) in organicYards){
            int seed=(int)(r.Position.X*27+r.Position.Y*145);
            var c=r.GetCenter();var p=new Vector3(c.X,y+.033f,c.Y);
            var tint=new Color(y==Low?"#66533e":"#836850");
            Vector3 Edge(int i){
                float a=Mathf.Tau*(i%17)/17;
                float s=.84f+.23f*Fr(seed,i%17,7);
                return p+new Vector3(Cos(a)*(.51f*r.Size.X+.29f)*s,0,Sin(a)*(.5f*r.Size.Y+.25f)*s);
            }
            for(int i=0;i<17;i++)earth.Shape.FlatTri(p,Edge(i),Edge(i+1),tint);
        }
        Place(earth,"#ae9781",parent,.61f,FinishKind.Asphalt);
    }
    // Household forecourts sit on the boundary side of the far-bank gang.
    // The roof eaves and backdrop houses are independent of these small uses;
    // no new walls, fences, supports or collision across the walking plane.
    private void FarBankCourts(Node3D parent,List<(Rect2 area,float y)> reserve){
        var slab=new Joinery();var timber=new Joinery();var goods=new Joinery();var cloth=new Joinery();
        string[] pavers=["#8b8271","#b19d7c","#9b8d76","#817b6c","#866958","#9e795f"];
        string[] kit=["#507b7e","#a96046","#687552","#ae9260","#6c7891"];
        // Different families fill different-sized recesses, not kiosks on a grid.
        // 0 washing, 1 repair, 2 baskets/market prep, 3 household water storage.
        (float x,float w,int use)[] pads=[
            (-53.8f,3.3f,0),(-48.6f,2.55f,3),(-44.9f,3.4f,1),(-39.3f,3.3f,2),(-35.6f,2.30f,0),
            (-27.3f,3.7f,1),(-23.2f,2.65f,2),(-18.8f,3.08f,0),(-14.6f,2.85f,3),(-8.2f,3.5f,0),
            (-2.0f,3.14f,2),(3.2f,2.9f,1),(6.7f,2.92f,3),(16.55f,2.8f,0),(20.8f,3.63f,2),
            (25.6f,3.1f,1),(31.9f,3.48f,3),(37.8f,3.5f,0),(44.4f,3.42f,1),(51f,3.35f,2)
        ];
        int[] kinds=new int[4];
        for(int i=0;i<pads.Length;i++){
            var (cx,w,use)=pads[i];
            int seed=7139+i*73;
            float front=97.85f+.24f*Fr(seed,4,7),back=99.54f+.15f*Fr(seed,2,5);
            Rect2? chosen=null;
            foreach(float z in new[]{front,98.16f,98.40f}){
                foreach(float shift in new[]{0f,.35f,-.35f,.70f,-.70f,1.05f,-1.05f,1.40f,-1.40f}){
                    float x=cx-w*.5f+shift;
                    var r=new Rect2(x,z,w,back-z);
                    // Leave the entire z95.70..97.20 strip and the open
                    // bridge exits alone. Far-bank wall toes begin past z100.
                    if(x < -54.1f || r.End.X >54.1f || z<97.84f || r.End.Y>99.72f || r.Size.Y<1.12f)continue;
                    if(District.Bridges.Any(b=>Abs(r.GetCenter().X-b.X)<w*.5f+b.Width*.5f+1.70f))continue;
                    if(Enumerable.Range(0,9).Any(j=>z<District.Bank(x+w*j/8,2)+1.45f))continue;
                    if(reserve.Any(v=>Abs(v.y-Low)<.01f&&v.area.Intersects(r.Grow(.35f))))continue;
                    if(organicYards.Any(v=>Abs(v.y-Low)<.01f&&v.area.Intersects(r.Grow(.35f))))continue;
                    chosen=r;break;
                }
                if(chosen.HasValue)break;
            }
            if(chosen is not {} area)continue;
            organicYards.Add((area,Low,"forecourt"));
            kinds[use]++;
            var c=area.GetCenter();
            float d=area.Size.Y;
            Vector3 P(float u,float h,float v)=>new(c.X+w*u,Low+h,c.Y+d*v);
            // Thin old stone/mortar patches at the surfaces that see work.
            // Offset from the existing soil and toe patches, never level steps.
            int n=(int)Ceiling(w/.32f);
            for(int k=0;k<n;k++)for(int j=0;j<4;j++){
                if(Fr(seed,k,j)<.14f+.12f*(j==0?1:0))continue;
                float x=(k+.5f)/n-.5f,z=(j+.5f)/4-.5f;
                float a=.46f/n,b=.110f;
                float t=.030f+.011f*Fr(seed,j,k+11);
                var col=new Color(Pick(pavers,seed+k/2+j)).Darkened(.115f*Fr(seed,k,j+9));
                slab.Shape.FlatQuad(P(x-a,t,z-b+.05f*Fr(seed,k,1)),P(x+a,t,z-b),
                    P(x+a,t,z+b-.045f*Fr(seed,k,2)),P(x-a,t,z+b),col);
            }
            void Board(Joinery g,Vector3 p,float ww,float hh,float dd,string color)=>
                g.Plank(p.X,p.Y,p.Z,ww,hh,dd,color);
            void Stick(Vector3 a,Vector3 b,float radius,string shade="#7d6247")=>timber.Beam(a,b,radius,shade,6);
            void BoxBasket(Vector3 a,float rr,int j){
                // Tight woven rim with distinct feet; these are carried to the
                // market, not the broken crates used by the salvage piles.
                string tan=j%2==0?"#a6855b":"#8b6948";
                Spin(goods,a,tan,(rr*.72f,0),(rr,.27f),(rr*.97f,.285f),(rr*.9f,.27f),(rr*.69f,.035f));
                for(int k=0;k<5;k++){
                    float h=.055f+k*.044f;
                    const float gap=.009f;
                    Spin(goods,a,Pick(ScrapWood,seed+j+k),(rr*(.79f+h),h),(rr*(.80f+h),h+gap));
                }
                for(int k=0;k<9;k++){
                    float t=k*2.399f, dist=rr*.75f*Sqrt((k+.5f)/9);
                    var p=a+new Vector3(Cos(t)*dist,.24f+(k%4)*.022f,Sin(t)*dist);
                    goods.Beam(p,p+new Vector3(.018f,.052f,.028f),.051f+(k%3)*.009f,
                        k%4==2?"#a17f46":"#687147",6);
                }
            }
            if(use==0){
                float top=1.58f+.16f*Fr(seed,5,8);
                Vector3 Line(float t)=>P((t-.5f)*.80f,top+.08f*t-.13f*Sin(t*PI),.19f-.12f*t);
                foreach(float end in new[]{0f,1f}){
                    var a=Line(end);Stick(a-Vector3.Up*(top+.08f*end-.04f),a+Vector3.Up*.10f,.04f);
                    Stick(a-Vector3.Up*1.26f,a-Vector3.Up*.60f+Vector3.Forward*d*.24f,.025f);
                }
                for(int j=0;j<12;j++)timber.Beam(Line(j/12f),Line((j+1)/12f),.009f,"#605d45",4);
                int count=w>3.1f?3:2;
                for(int j=0;j<count;j++){
                    var hue=new Color(Pick(kit,seed+j));
                    float height=.58f+.35f*Fr(seed,j,8);
                    Vector3 Fold(float s,float t)=>Line((j+.09f+.84f*s)/count)
                        +new Vector3(.025f*s,-t*(height+.05f*Sin(s*4)+.044f*s),-.05f-t*(.06f+.043f*Sin(s*PI*5)));
                    for(int k=0;k<7;k++){
                        float a=k/7f,b=(k+1f)/7f;
                        for(int section=0;section<3;section++){
                            float t0=section==0?0:section==1?.80f:.89f;
                            float t1=section==0?.80f:section==1?.89f:1;
                            var q0=Fold(a,t0);var q1=Fold(b,t0);var q2=Fold(b,t1);var q3=Fold(a,t1);
                            var tint=section==1?hue.Lightened(.26f):hue.Darkened(.066f*(k%2));
                            cloth.Shape.FlatQuad(q0,q1,q2,q3,tint);
                            var delta=Vector3.Back*.002f;
                            cloth.Shape.FlatQuad(q3+delta,q2+delta,q1+delta,q0+delta,tint.Darkened(.08f));
                        }
                    }
                }
                var basin=P(-.20f,.044f,-.24f);
                Spin(goods,basin,"#638a8a",(.14f,0),(.234f,.16f),(.251f,.185f),(.23f,.19f),(.151f,.025f),(.01f,.025f));
                Spin(goods,P(.18f,.04f,-.21f),"#a77d53",(.12f,0),(.15f,.254f),(.14f,.264f),(.11f,.02f));
            }else if(use==1){
                float ww=w*.66f,dd=d*.41f;
                foreach(float s in new[]{-1f,1f})foreach(float v in new[]{-.11f,.19f}){
                    var a=P(s*.29f,.04f,v);
                    Stick(a,a+Vector3.Up*.71f,.046f);
                }
                for(int j=0;j<4;j++)
                    Board(timber,P(.015f,.74f,-.13f+j*.096f),ww,.10f,dd/4+.019f,Pick(ScrapWood,seed+j));
                // Black wheel and spoked inner rim turn the bench silhouette
                // into a recognisable bicycle repair corner from above.
                Vector3 Hub(float t,float rr)=>P(-.24f,.39f,.31f)+new Vector3(Cos(t)*rr,Sin(t)*rr,.028f*Cos(t));
                const int slices=22;
                for(int j=0;j<slices;j++){
                    float a=j*Mathf.Tau/slices,b=(j+1f)*Mathf.Tau/slices;
                    goods.Beam(Hub(a,.33f),Hub(b,.33f),.037f,"#413d36",6);
                    goods.Beam(Hub(a,.285f),Hub(b,.285f),.012f,"#aaa08b",5);
                    if(j%2==0)goods.Beam(Hub(a,.02f),Hub(a,.286f),.006f,"#847e71",4);
                }
                BrokenCrate(timber,P(.24f,.052f,-.19f),.38f,seed);
                for(int j=0;j<3;j++)
                    goods.Beam(P(.01f+j*.08f,.805f,-.05f),P(.035f+j*.08f,.808f,.123f),.018f,"#625c52",5);
            }else if(use==2){
                // Handcart parked side-on; baskets can be lifted off its deck.
                foreach(float s in new[]{-1f,1f}){
                    var x=P(-.13f,.43f,s*.193f);
                    Stick(x,P(.405f,.29f,s*.185f),.037f);
                    goods.Beam(P(-.15f,.25f,s*.195f),P(-.15f,.25f,s*.255f),.198f,"#4d493e",10);
                }
                for(int j=0;j<5;j++)
                    Board(timber,P(-.08f,.46f,-.20f+j*.10f),w*.59f,.074f,d*.102f-.006f,Pick(ScrapWood,seed+j));
                for(int j=0;j<3;j++)
                    BoxBasket(P(-.27f+j*.178f,.51f,-.055f+.065f*Sin(j*3)),Min(.225f,w*.075f),j);
            }else{
                // Refillable carried water with lids, tap and a low dipper.
                for(int j=0;j<3;j++){
                    var barrel=P(-.27f+j*.25f,.042f,.11f+.073f*Sin(j*4));
                    float h=.49f+.17f*Fr(seed,j,5),radius=Min(.219f,w*.078f);
                    string color=Pick(kit,seed+j);
                    Spin(goods,barrel,color,(.87f*radius,0),(radius,.14f),(radius,h*.79f),(.92f*radius,h),(.43f*radius,h+.032f),(0,h+.032f));
                    Spin(goods,barrel,"#827a61",(radius,.161f),(radius+.009f,.178f),(radius+.009f,.190f),(radius,.193f));
                    Spin(goods,barrel,"#565348",(.43f*radius,h+.032f),(.49f*radius,h+.050f),(0,h+.050f));
                }
                var jar=P(.12f,.048f,-.28f);
                Spin(goods,jar,"#8e9a86",(.12f,0),(.19f,.16f),(.19f,.177f),(.17f,.177f),(.11f,.029f));
                goods.Beam(jar+Vector3.Up*.153f,jar+new Vector3(.24f,.223f,.055f),.024f,"#9d633e",6);
            }
        }
        for(int i=0;i<kinds.Length;i++)if(kinds[i]==0)
            GD.Print("Far-bank household frontage type lacks a free reserved footprint: "+i);
        if(kinds.Sum()>0){
            Place(slab,"#b5a089",parent,.66f,FinishKind.Asphalt);
            Place(timber,"#bba686",parent,.56f,FinishKind.Wood);
            Place(goods,"#d1c4aa",parent,.36f,FinishKind.Paint);
            if(kinds[0]>0)Place(cloth,"#c7c1b3",parent,.47f,FinishKind.Paint);
        }
        GD.Print($"FAR BANK COURTS wash={kinds[0]} repair={kinds[1]} baskets={kinds[2]} water={kinds[3]} m2={organicYards.Where(p=>p.use=="forecourt").Sum(p=>p.area.Size.X*p.area.Size.Y):F2}");
    }
    private void OrganicYards(){
        var shoreApproaches=ShoreFarApproachYards();
        var reserve=YardReservations();
        var active=YardReservations(shoreApproaches);
        var parent=Group("OccupiedResidualSpaces",Vector3.Zero,districtRoot);
        var deferred=new List<(Rect2 area,float y,string use,System.Action<Rect2> build)>();
        void Stage(Rect2 r,float y,string use,System.Action<Rect2> build){
            // First use the baseline seed map only to mark *preferences*,
            // not to create obstructing geometry. Keep the contested mark
            // in that map until selection ends so later seeds don't cascade.
            organicYards.Add((r,y,use));
            if(Abs(y-Low)<.01f&&shoreApproaches.Any(c=>c.Intersects(r.Grow(.095f))))
                deferred.Add((r,y,use,build));
            else build(r);
        }
        var zones=new[]{(0f,28f,36.5f),(Mid,41.6f,57f),(Low,60.5f,73.2f),(Low,94.4f,99f)};
        for(int row=0;row<zones.Length;row++){
            var (y,minZ,maxZ)=zones[row];int placed=0;
            // Locate larger heaps first, where the same physical reservations
            // permit them. Keep a usable bypass around every heap.
            int large=0;
            for(float x=-52;x<52 && large<3;x+=1.7f)for(float z=minZ;z<maxZ && large<3;z+=1.2f){
                var r=new Rect2(x,z,2.45f,1.95f);
                if(r.End.Y>maxZ||r.End.X>54)continue;
                if(row==3 && (z<District.Bank(x,2)+1.05f||z<District.Bank(r.End.X,2)+1.05f))continue;
                if(reserve.Any(v=>Abs(v.y-y)<.01f&&v.area.Intersects(r.Grow(.55f))))continue;
                if(organicYards.Any(v=>Abs(v.y-y)<.01f&&v.area.Grow(1.1f).Intersects(r)))continue;
                int seed=2000+row*100+large;
                Stage(r,y,"heap",at=>WasteHeap(parent,at,y,seed,1.25f));
                large++;placed++;
            }
            var candidates=new List<(Rect2 r,float priority)>();
            for(float x=-53;x<53;x+=.91f)for(float z=minZ;z<maxZ;z+=.83f){
                int seed=(int)(x*19+z*71)+row*7000;
                float w=1.25f+.35f*Fr(seed,1,3),d=1.12f+.34f*Fr(seed,4,7);
                var r=new Rect2(x,z,w,d);
                var edge=r.End;
                if(edge.Y>maxZ||edge.X>54)continue;
                if(row==3 && (r.Position.Y<District.Bank(x,2)+.9f||r.Position.Y<District.Bank(edge.X,2)+.9f))continue;
                if(reserve.Any(v=>Abs(v.y-y)<.01f&&v.area.Intersects(r.Grow(.25f))))continue;
                // Bias toward edges of occupied areas rather than random
                // scatter; maximize spatial separation between clusters.
                candidates.Add((r,Fr(seed,5,7)));
            }
            foreach(var (r,_) in candidates.OrderByDescending(v=>v.priority)){
                if(placed>= (row==3?14:12))break;
                if(organicYards.Any(v=>Abs(v.y-y)<.01f&&v.area.Grow(.78f).Intersects(r)))continue;
                int seed=1000+row*100+placed;
                var kind=placed%3==0?"stall":"heap";
                Stage(r,y,kind,at=>{
                    if(kind=="stall")AbandonedStall(parent,at,y,seed);
                    else WasteHeap(parent,at,y,seed,.48f+.64f*Fr(seed,4,7));
                });
                placed++;
            }
        }
        var finishPockets=DailyPockets(parent,reserve,Stage);

        // Move only blocked work areas. Do not let one new door reshuffle
        // the entire set; no placement can interrupt the dry z95.7..97.2
        // through lane, spill into a bridge mouth or eat the new forecourts.
        foreach(var p in deferred)organicYards.Remove((p.area,p.y,p.use));
        int moved=0;
        foreach(var p in deferred){
            Rect2? best=null;float score=float.MaxValue;
            void TryReplace(Rect2 r){
                if(r.Position.X < -54 || r.End.X>54 || r.Position.Y<94.4f || r.End.Y>95.70f) return;
                if(District.Bridges.Any(b=>Abs(r.GetCenter().X-b.X)<r.Size.X*.5f+b.Width*.5f+1.75f))return;
                if(Enumerable.Range(0,9).Any(i=>r.Position.Y<District.Bank(r.Position.X+r.Size.X*i/8,2)+1.0f))return;
                if(active.Any(v=>Abs(v.y-p.y)<.01f&&v.area.Intersects(r.Grow(.12f))))return;
                if(organicYards.Any(v=>Abs(v.y-p.y)<.01f&&v.area.Intersects(r.Grow(.64f))))return;
                float d=r.GetCenter().DistanceSquaredTo(p.area.GetCenter());
                if(d<score){best=r;score=d;}
            }
            for(float x=-53;x<52;x+=.55f)
                for(float z=94.4f;z+p.area.Size.Y<=95.70f;z+=.27f)
                    TryReplace(new Rect2(new Vector2(x,z),p.area.Size));
            if(best is not {} destination){
                GD.Print($"FAR YARD NO SAFE RELOCATION {p.use} from {p.area.Position}");
                continue;
            }
            organicYards.Add((destination,p.y,p.use));
            p.build(destination);
            moved++;
        }
        if(shoreApproaches.Count>0)
            GD.Print($"FAR YARD APPROACHES kept={shoreApproaches.Count} displaced={deferred.Count} relocated={moved}");
        finishPockets();
        PaintYardWear(parent);
        FarBankCourts(parent,active);
        DirtyGround(parent);
    }
    private void DirtyGround(Node3D parent){
        var pockets=new Joinery();var puddles=new Joinery();
        // Look to the surveyed drains, not a repeating row along every lane.
        // Standing water sits nearest each channel; its muddy shoulders are
        // separate so a print is drawn on the exposed earth, not on the water.
        float[] lines=DrainLines();
        for(int level=0;level<3;level++)for(int n=0;n<lines.Length;n++){
            var mouth=FrontDrain(lines[n],level)[0];
            for(int k=0;k<3;k++){
                int seed=level*113+n*31+k*7;
                float x=mouth.X-(k+.73f)*.92f+.27f*(Fr(seed,k,2)-.5f);
                if(level==2&&!ClearBridge(x,1.5f))continue;
                float z=mouth.Z-.28f-.32f*Fr(seed,k,3);
                if(level==1&&Abs(x+4.92f)<1.4f&&Abs(z-48.22f)<1.5f)continue;
                float y=level*Mid;
                var pool=new Vector3(x,y+.016f,z);
                var shoulder=pool+new Vector3(-.11f,.003f,-.35f);
                void Patch(Joinery q,Vector3 c,float w,float d,string tone,int points){
                    for(int j=0;j<points;j++){
                        Vector3 Rim(int i){
                            float t=Mathf.Tau*(i%points)/points;
                            float scale=.79f+.23f*Fr(seed,i%points,9);
                            return c+new Vector3(Cos(t)*w*scale,0,Sin(t)*d*scale);
                        }
                        q.Shape.FlatTri(c,Rim(j),Rim(j+1),new Color(tone).Darkened(.09f*Fr(seed,j,5)));
                    }
                }
                Patch(puddles,pool,.25f+.26f*Fr(seed,k,4),.11f+.09f*Fr(seed,k,6),"#5a5040",13);
                Patch(pockets,shoulder,.29f+.19f*Fr(seed,k,7),.19f+.08f*Fr(seed,k,8),"#78634d",12);
                puddleCount++;
            }
        }
        if(pockets.Shape.Triangles>0){
            var mud=Authored(pockets.Shape,Vector3.Zero,"#78634d",parent,.70f,FinishKind.Concrete);
            mud.Name="SurveyedDrainMud";mud.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            GroundSurface(mud,GroundKind.Mud,"#6e5a47",.68f);
        }
        if(puddles.Shape.Triangles>0){
            var waterFilm=Authored(puddles.Shape,Vector3.Zero,"#665c50",parent,.30f,FinishKind.Paint);
            waterFilm.Name="SurveyedDrainStandingWater";
            waterFilm.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            waterFilm.MaterialOverride=new StandardMaterial3D{
                AlbedoColor=new Color("#4d493b"),Roughness=.21f,Metallic=.035f,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,VertexColorUseAsAlbedo=true};
        }
    }
    private void CheckOrganicYards(){
        var reserve=YardReservations(ShoreFarApproachYards());
        Expect(organicYards.Count>=20&&organicYards.All(p=>!reserve.Any(q=>Abs(p.y-q.y)<.01f&&q.area.Intersects(p.area))),"occupied pockets respect building and access reservations");
        Expect(organicYards.SelectMany((p,i)=>organicYards.Skip(i+1).Select(q=>(p,q))).All(v=>Abs(v.p.y-v.q.y)>.01f||!v.p.area.Intersects(v.q.area)),"yard structures non-overlapping");
        Expect(organicYards.Any(p=>p.area.Position.Y>90&&(p.use is "wash" or "pump" or "sorting")),"working yards on the far bank");
        Expect(organicYards.Where(p=>p.area.Position.Y>90).All(p=>District.Bridges.All(b=>Abs(p.area.GetCenter().X-b.X)>=p.area.Size.X*.5f+b.Width*.5f+1.2f)),"far bank keeps bridge exits clear");
        var courts=organicYards.Where(p=>p.use=="forecourt").ToArray();
        Expect(courts.Length>=8&&courts.All(p=>p.area.Position.Y>=97.84f&&p.area.End.Y<=99.72f),
            "household frontage clear of the far-bank through lane and rear boundary");
        Expect(heapCount>=12&&marketCount>=6,"volumetric waste and abandoned stalls");
        Expect(puddleCount>=3&&puddleCount<=DrainLines().Length*9,"standing water clustered at the surveyed drain heads");
        GD.Print($"ORGANIC heaps={heapCount} stalls={marketCount} bags={bagCount} puddles={puddleCount} yard_m2={organicYards.Sum(p=>p.area.Size.X*p.area.Size.Y):F2}");
    }
}
