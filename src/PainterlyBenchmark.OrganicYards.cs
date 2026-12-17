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
    private void WasteHeap(Node3D parent,Rect2 r,float y,int seed,float height){
        var bags=new Joinery();var wood=new Joinery();var litter=new Joinery();
        var c=r.GetCenter();
        // Elliptical footprint with increasing thickness toward the centre.
        int pieces=System.Math.Max(90,(int)(r.Size.X*r.Size.Y*53));
        for(int j=0;j<pieces;j++){
            float a=Fr(seed,j,2)*Mathf.Tau,t=Sqrt(Fr(seed,j,3));
            float w=.25f+.22f*Fr(seed,j,5);
            float x=c.X+(r.Size.X-w)*.5f*t*Cos(a),z=c.Y+(r.Size.Y-w)*.5f*t*Sin(a);
            float baseY=y+.025f+height*.62f*(1-t*t)*Fr(seed,j,7);
            if(j%9==0)BrokenCrate(wood,new(x,baseY,z),Min(.52f,w*1.35f),seed+j);
            else if(j%4==0)PlaceStaticScrap(litter,wood,new(x,baseY,z),seed+j,w*.85f);
            else FilledBag(bags,new(x,baseY,z),w,.22f+height*.28f*Fr(seed,j,1),seed+j);
        }
        // Several supporting bags fill the core; the collision is smaller than
        // the outer debris scatter, and cannot extend beyond the reserved yard.
        for(int j=0;j<12;j++){
            float a=Mathf.Tau*j/12;
            FilledBag(bags,new(c.X+Cos(a)*r.Size.X*.16f,y+.025f,c.Y+Sin(a)*r.Size.Y*.16f),
                Min(.55f,r.Size.X*.38f),height*.48f,seed+j+40);
        }
        Place(bags,"#b5b1a2",parent,.24f,FinishKind.Paint);
        Place(wood,"#bda889",parent,.54f,FinishKind.Wood);
        Place(litter,"#c4beb0",parent,.28f,FinishKind.Paint);
        Solid(parent,new(c.X,y+height*.24f,c.Y),new(r.Size.X*.68f,height*.48f,r.Size.Y*.68f));
        heapCount++;
    }
    private void AbandonedStall(Node3D parent,Rect2 r,float y,int seed){
        var wood=new Joinery();var tin=new Joinery();var goods=new Joinery();var fabric=new Joinery();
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
    private List<(Rect2 area,float y)> YardReservations(){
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
            result.Add((new Rect2(f.Bottom[0]-f.Width/2-.85f,f.Top[2]-.4f,f.Width+1.70f,7.35f),y));
        }
        foreach(float x in new[]{-25.16f,-4.65f,16.3f})
            result.Add((new Rect2(x-1.05f,27,2.1f,12),0));
        // Retain the old switchbacks, crossings and main frontage paths.
        result.Add((new Rect2(39.2f,40.2f,15.8f,7.4f),Mid));
        result.Add((new Rect2(39.2f,59.2f,15.8f,7.4f),Low));
        foreach(var b in District.Bridges)result.Add((new Rect2(b.X-b.Width/2-1.2f,73,b.Width+2.4f,27),Low));
        return result;
    }
    private void OrganicYards(){
        var reserve=YardReservations();
        var parent=Group("OccupiedResidualSpaces",Vector3.Zero,districtRoot);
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
                organicYards.Add((r,y,"heap"));
                WasteHeap(parent,r,y,2000+row*100+large,1.25f);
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
                organicYards.Add((r,y,kind));
                if(kind=="stall")AbandonedStall(parent,r,y,seed);
                else WasteHeap(parent,r,y,seed,.48f+.64f*Fr(seed,4,7));
                placed++;
            }
        }
        DirtyGround(parent);
    }
    private void DirtyGround(Node3D parent){
        var soil=new Joinery();var puddles=new Joinery();
        // Dark irregular mud and water film along the formerly clean walkways.
        for(int row=0;row<3;row++){
            float y=row*Mid;
            float[] lanes=row==0?[38.8f,39.6f]:row==1?[47.7f,58.7f]:[64.7f,75.3f];
            foreach(float z in lanes)for(int k=0;k<59;k++){
                int seed=row*1000+k;
                float x=-53+k*1.82f;
                if(District.Stairs.Any(s=>Abs(s.Top[0]-x)<s.Width/2+.55f && (Abs(s.Top[2]-z)<1.6f||Abs(s.Bottom[2]-z)<1.6f)))continue;
                if(row==2&&!ClearBridge(x,1.4f))continue;
                var p=new Vector3(x,y+.046f,z+.25f*(Fr(seed,3,5)-.5f));
                float a=.58f+1.02f*Fr(seed,2,9),b=.23f+.36f*Fr(seed,4,8);
                void Patch(Joinery q,float w,float d,float lift,string color){
                    var tint=new Color(color);var c=p+Vector3.Up*lift;
                    for(int j=0;j<13;j++){
                        Vector3 V(int i){float t=Mathf.Tau*(i%13)/13;
                            float scale=.78f+.25f*Fr(seed,i%13,9);
                            return c+new Vector3(Cos(t)*w*scale,0,Sin(t)*d*scale);}
                        q.Shape.FlatTri(c,V(j),V(j+1),tint);
                    }
                }
                Patch(soil,a,b,0,k%3==0?"#544635":"#69533d");
                if(k%3!=1){Patch(puddles,a*.69f,b*.70f,.009f,k%4==0?"#3c3c30":"#302f24");puddleCount++;}
            }
        }
        Place(soil,"#9c8468",parent,.65f,FinishKind.Asphalt);
        var mesh=Authored(puddles.Shape,Vector3.Zero,"#645d48",parent,.20f,FinishKind.Paint);
        mesh.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color("#3d382c"),Roughness=.27f,Metallic=.07f,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,VertexColorUseAsAlbedo=true};
    }
    private void CheckOrganicYards(){
        var reserve=YardReservations();
        Expect(organicYards.Count>=20&&organicYards.All(p=>!reserve.Any(q=>Abs(p.y-q.y)<.01f&&q.area.Intersects(p.area))),"occupied pockets respect building and access reservations");
        Expect(organicYards.SelectMany((p,i)=>organicYards.Skip(i+1).Select(q=>(p,q))).All(v=>Abs(v.p.y-v.q.y)>.01f||!v.p.area.Intersects(v.q.area)),"yard structures non-overlapping");
        Expect(heapCount>=12&&marketCount>=6&&puddleCount>=100,"volumetric waste, abandoned stalls and standing water coverage");
        GD.Print($"ORGANIC heaps={heapCount} stalls={marketCount} bags={bagCount} puddles={puddleCount} yard_m2={organicYards.Sum(p=>p.area.Size.X*p.area.Size.Y):F2}");
    }
}
