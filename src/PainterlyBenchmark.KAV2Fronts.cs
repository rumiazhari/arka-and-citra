using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private sealed record KAV2Front(Vector2 P,Vector2 S,Vector2 F,float W,float D,float X,float Z){
        public Vector2 At(float x,float z)=>P+x*S+z*F;
        public bool Touch(Vector2 p,float pad){
            var v=p-P;
            float x=Max(0,Abs(v.Dot(S))-W*.5f),z=Max(0,Abs(v.Dot(F))-D*.5f);
            return x*x+z*z < pad*pad;
        }
        // This differs from the conservative planning envelope: the gap
        // beside a barber's short stool or an empty refill rack stays open
        // right up to the visible edge. Coordinates match the authored models.
        private bool HitsBox(Vector2 p,float pad,float cx,float cz,float sx,float sz)
        {
            var v=p-P;float x=Max(0,Abs(v.Dot(S)-cx*W)-W*sx*.5f),
                z=Max(0,Abs(v.Dot(F)-(cz-.5f)*D)-D*sz*.5f);
            return x*x+z*z<pad*pad;
        }
        public bool HitsSolid(Vector2 p,float pad,int use)=>use switch{
            4=>HitsBox(p,pad,0,.48f,.56f,.55f)||HitsBox(p,pad,0,.26f,.88f,.49f),
            10=>HitsBox(p,pad,0,.22f,.89f,.37f)||HitsBox(p,pad,0,.42f,.93f,.67f),
            11=>HitsBox(p,pad,0,.47f,.91f,.78f),
            2=>HitsBox(p,pad,-.09f,.43f,.764f,.728f)||HitsBox(p,pad,.34f,.55f,.18f,.39f),
            7=>HitsBox(p,pad,0,.50f,.94f,.91f),
            _=>HitsBox(p,pad,0,.50f,.91f,.87f)
        };
        public bool Cuts(Vector2 a,Vector2 b,float clearance){
            if(KADensityDistance(P,a,b)>W+D+clearance)return false;
            if(Touch(a,clearance)||Touch(b,clearance))return true;
            Vector2 p=At(-W/2,-D/2),q=At(W/2,-D/2),r=At(W/2,D/2),s=At(-W/2,D/2);
            return KADensitySegments(p,q,a,b)<clearance || KADensitySegments(q,r,a,b)<clearance ||
                   KADensitySegments(r,s,a,b)<clearance || KADensitySegments(s,p,a,b)<clearance;
        }
    }
    // Null caches "neither flank usable". Entries depend on the immutable
    // street survey, not visible-neighbour order. Actual blocking only applies
    // while the fixture is modelled; door opens and body checks are separate.
    private readonly Dictionary<int,KAV2Front?> kav2FrontByParcel=new();
    private bool KAV2HitsFront(Persil h,Vector2 pos)
    {
        if(h.Shell==null||!h.Detail||h.Use<1||h.Use>=15)return false;
        if(kav2FrontByParcel.TryGetValue(h.Key,out var bay)&&bay!=null)return bay.HitsSolid(pos,Body,h.Use);
        return kav2NicheByParcel.TryGetValue(h.Key,out var shelf)&&shelf!=null&&shelf.Touch(pos,Body);
    }

    // Building fronts are static. Index each street segment just once rather
    // than walking the entire road network whenever a shop first streams in.
    // Pad by the greater of the full frontage margin and the road half-width.
    // This same broad-phase grid serves commercial bays AND inhabited porches.
    private readonly Dictionary<Vector2I,List<(Vector2 a,Vector2 b,float width)>> kav2StreetBuckets=new();
    private static readonly List<(Vector2 a,Vector2 b,float width)> kav2NoStreet=new();
    private List<(Vector2 a,Vector2 b,float width)> KAV2StreetEdges(Vector2 candidate)
    {
        if(kav2StreetBuckets.Count==0){
            foreach(var (a,b,width) in paths){
                float reach=Max(4f,width*.5f);
                var lo=BlockOf(new(Min(a.X,b.X)-reach,Min(a.Y,b.Y)-reach));
                var hi=BlockOf(new(Max(a.X,b.X)+reach,Max(a.Y,b.Y)+reach));
                for(int x=lo.X;x<=hi.X;x++)for(int z=lo.Y;z<=hi.Y;z++){
                    var key=new Vector2I(x,z);
                    if(!kav2StreetBuckets.TryGetValue(key,out var edges))kav2StreetBuckets.Add(key,edges=new());
                    edges.Add((a,b,width));
                }
            }
        }
        return kav2StreetBuckets.TryGetValue(BlockOf(candidate),out var found)?found:kav2NoStreet;
    }

    private KAV2Front? KAV2FitFront(Persil home,float primary,float span)
    {
        if(kav2FrontByParcel.TryGetValue(home.Key,out var cached))return cached;
        Vector2 f=home.Out,s=f.Orthogonal();
        float width=Min(span,(home.Use is 6 or 7 or 9)?1.78f:1.98f),maxDepth=Min(.64f,home.RoadWidth*.184f);
        var ns=KAV2NearParcels(home);
        foreach(float sign in new[]{Mathf.Sign(primary),-Mathf.Sign(primary)}){
            foreach(float squeeze in new[]{1f,.78f}){
                float w=width*squeeze,d=maxDepth*squeeze;
                float x=sign*(.85f+w*.5f),z=.048f+d/2;
                var b=new KAV2Front(home.Door+s*x+f*z,s,f,w,d,x,z);
                bool match=KAV2FitsCorridor(home,b,ns);
                if(match){kav2FrontByParcel[home.Key]=b;return b;}
            }
        }
        kav2FrontByParcel[home.Key]=null;return null;
    }

    private List<Persil> KAV2NearParcels(Persil home)
    {
        var zone=BlockOf(home.Door);var ns=new List<Persil>();
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
            if(blocks.TryGetValue(zone+new Vector2I(i,j),out var list))
                foreach(var h in list)if(h.Centre.DistanceSquaredTo(home.Door)<625)ns.Add(h);
        return ns;
    }
    private bool KAV2FitsCorridor(Persil home,KAV2Front b,List<Persil> ns)
    {
        bool match=true;
        // Every public centre-line is kept a real capsule width from
        // the working face. Unlike a rendering-only AABB this also
        // checks diagonal intersections at inside corners.
        foreach(var (a,e,_) in KAV2StreetEdges(b.P)){
            if(KADensityDistance(b.P,a,e)<b.W+b.D+Body+.14f && b.Cuts(a,e,Body+.13f)){match=false;break;}
        }
        if(match)for(int i=1;i<KALinksWalk.Length;i++)
            if(b.Cuts(KALinksWalk[i-1],KALinksWalk[i],Body+.085f)){match=false;break;}
        if(match)foreach(var old in kav2Courts.Values)
            if(b.Cuts(old.At(0,.30f),old.Seed.Toward,Body+.08f)){match=false;break;}
        if(match)foreach(var slot in kav2ActivitySlots)
            if(b.Touch(slot.P,Body+.08f)){match=false;break;}
        if(match)foreach(var h in ns){
            if(h==home)continue;
            if(b.Cuts(h.Door-h.Out*.07f,h.Door+h.Out*1.5f,Body+.13f)){match=false;break;}
            bool crosses=Geometry2D.IsPointInPolygon(b.P,h.V);
            for(int i=0;!crosses && i<h.V.Length;i++)crosses=b.Cuts(h.V[i],h.V[(i+1)%h.V.Length],.024f);
            if(crosses){match=false;break;}
        }
        return match;
    }

    // Test all fitted frontage parcels queried by real streaming so far. Every
    // solid must remain outside the door approach and reserved primary route.
    private void KAV2FrontCheck()
    {
        var plans=parcels.Where(h=>kav2FrontByParcel.TryGetValue(h.Key,out var b)&&b!=null).ToList();
        var groups=new int[15];int open=0;
        foreach(var h in plans){
            var b=kav2FrontByParcel[h.Key]!;
            if(h.Use<1 || h.Use>=groups.Length || !b.Touch(b.P,Body) ||
               b.Cuts(h.Door-h.Out*.11f,h.Door+h.Out*1.51f,Body+.06f))
                throw new InvalidOperationException($"KAV2 counter/bukaan persil {h.Key}");
            foreach(var (a,e,_) in KAV2StreetEdges(b.P))
                if(b.Cuts(a,e,Body+.11f))throw new InvalidOperationException($"KAV2 badan jalan persil {h.Key}");
            groups[h.Use]++;if(h.Shell!=null&&h.Detail){open++;if(!KAV2HitsFront(h,b.P))
                throw new InvalidOperationException($"KAV2 furnitur tidak padat {h.Key}");}
        }
        if(plans.Count<8 || groups.Count(i=>i>0)<4)
            throw new InvalidOperationException($"KAV2 cakupan toko belum cukup: {plans.Count}");
        GD.Print($"KAV2FRONTS terpasang={plans.Count} jenis={groups.Count(i=>i>0)} terlihat={open} " +
            $"pintu_jalan=ok RW={plans.Where(h=>h.RW>0).Select(h=>h.RW).Distinct().Count()}");
    }

    // Geometry local to a certified working bay, authored as functions with
    // different silhouettes and reach, not interchangeable kiosks or labels.
    private bool KAV2InstallFront(Persil h,float primary,float span,Joinery wood,Joinery iron,Joinery paint,Joinery cloth,out float actualX)
    {
        actualX=primary;
        var b=KAV2FitFront(h,primary,span);
        if(b==null)return false;
        actualX=b.X;
        if(KAV2BridgeCounter(h,b,wood,iron,paint,cloth))return true;
        float w=b.W,d=b.D,minZ=b.Z-d*.5f;
        float X(float x)=>b.X+w*x;
        float Z(float z)=>minZ+d*z;
        void Box(Joinery kit,float x,float y,float z,float ww,float hh,float dd,string color)=>
            kit.Plank(X(x),y,Z(z),w*ww,hh,d*dd,color);
        void Beam(Joinery kit,float x,float y,float z,float xx,float yy,float zz,float rad,string color,int edges=6)=>
            kit.Beam(new(X(x),y,Z(z)),new(X(xx),yy,Z(zz)),rad,color,edges);
        void Cup(float x,float y,float z,float radius,float ht,string col,bool cap){
            float r=Min(Min(w*.074f,d*.22f),radius);
            Spin(paint,new(X(x),y,Z(z)),col,(0,0),(r*.74f,0),(r,ht*.9f),(r,ht),(r*.91f,ht),(r*.70f,ht*.12f),(0,ht*.12f));
            if(cap)Spin(iron,new(X(x),y+ht,Z(z)),"#9c8260",(0,0),(r*1.035f,0),(r*1.02f,.02f),(0,.02f));
        }
        void Legs(float top,float slabWidth=.91f){
            foreach(int x in new[]{-1,1})foreach(int z in new[]{0,1})
                Box(wood,x*slabWidth*.44f,top/2,.19f+z*.63f,.042f,top,.084f,"#805f45");
            Box(wood,0,top+.025f,.50f,slabWidth,.05f,.87f,"#ae8c64");
        }
        void WallRack(){
            Box(wood,0,1.14f,.097f,.91f,.036f,.177f,"#8e7458");
            Box(wood,0,1.55f,.097f,.91f,.032f,.177f,"#8e7458");
            foreach(int s in new[]{-1,1})Box(wood,s*.43f,1.35f,.052f,.027f,.49f,.084f,"#735a43");
        }
        bool food=h.Use is 1 or 3 or 5 or 8 or 12 or 13 or 14;
        if(food){
            float top=h.Use==14?.72f:.87f;
            Legs(top);
            if(h.Use==13 || h.Use==3){
                // Lower kickboard, counter jar and offset hatch: the seller
                // has a clear opening, with compact stock below the rail.
                for(int i=0;i<6;i++)Box(paint,(i-2.5f)*.151f,top*.49f,.857f,.145f,top*.82f,.06f,
                    i%2==0?"#668671":"#728e79");
                for(int i=0;i<3;i++)Cup((i-1)*.267f,top+.055f,.51f,.084f,.179f+i*.017f,
                    i%2==0?"#c19b65":"#ad855c",true);
                WallRack();
                Beam(iron,-.47f,1.91f,.52f,.47f,1.91f,.52f,.012f,"#676d5c",4);
                for(int i=0;i<4;i++){
                    float x=-.38f+i*.145f;
                    Beam(iron,x,1.91f,.52f,x,1.815f,.52f,.007f,"#786a51",4);
                    for(int k=0;k<2+i%3;k++){
                        float y=1.79f-k*.099f;
                        Box(cloth,x,y,.53f,.100f,.102f,.019f,i%2==0?"#b97a54":"#8b985e");
                        Box(paint,x,y+.009f,.557f,.066f,.021f,.013f,"#e7d8a4");
                    }
                }
            }else if(h.Use==14){
                Box(wood,0,.236f,.50f,.90f,.049f,.70f,"#816442");
                KAV2PasarGoods(b,wood,paint,cloth,top);
            }else if(h.Use==5){
                Box(wood,0,.23f,.50f,.90f,.049f,.61f,"#816442");
                for(int i=0;i<3;i++){
                    float x=(i-1)*.286f;
                    Box(wood,x,top+.113f,.49f,.259f,.115f,.64f,"#a48152");
                    cloth.Plank(X(x),top+.187f,Z(.48f),w*.210f,.091f,d*.52f,i%2==0?"#b5a37a":"#c4b186");
                    Box(paint,x,top+.178f,.788f,.10f,.045f,.025f,"#d8c994");
                }
            }else{
                // A tiled hot counter with cookware on two rings and a lid rack.
                Box(paint,0,top+.09f,.44f,.80f,.084f,.61f,"#697f73");
                for(int i=0;i<2;i++){
                    float x=i==0?-.224f:.135f;
                    Cup(x,top+.134f,.45f,d*.177f,i==0?.18f:.11f,i==0?"#9a9c8a":"#777a6b",i==0);
                }
                Box(wood,.35f,top+.09f,.81f,.13f,.081f,.19f,"#a98659");
                Box(paint,.35f,top+.147f,.81f,.105f,.035f,.14f,"#d5c9a2");
            }
        }else if(h.Use is 2 or 6 or 11){
            // Water refill has returnable carboys; laundry a fold ledge;
            // motor wash a trough. No closed box of unrelated bottles.
            if(h.Use==11){
                Box(iron,0,.106f,.47f,.91f,.18f,.78f,"#697a73");
                for(int i=0;i<3;i++){
                    float x=(i-1)*.285f,r=Min(w*.110f,d*.25f);
                    Spin(paint,new(X(x),.197f,Z(.47f)),i==1?"#7f9d9e":"#6a8e95",
                        (0,0),(r,.046f),(r,.387f),(r*.6f,.468f),(r*.275f,.502f),(r*.269f,.558f),(0,.560f));
                    Box(paint,x,.748f,.462f,.06f,.027f,.084f,"#4b6980");
                }
            }else if(h.Use==6){
                Legs(.78f);
                for(int i=0;i<2;i++)for(int j=0;j<3;j++)
                    Box(cloth,-.16f+i*.39f,.852f+j*.046f,.51f,.28f-.014f*j,.044f,.64f-.05f*j,
                        i==0?j%2==0?"#73968f":"#9a9e86":j%2==0?"#9e7772":"#b69c7e");
                Beam(iron,-.45f,1.76f,.22f,.45f,1.76f,.22f,.013f,"#7b8274");
                for(int i=0;i<3;i++){
                    float x=-.28f+i*.26f;
                    Beam(iron,x,1.76f,.22f,x-.08f,1.65f,.22f,.007f,"#8d8c76",4);
                    Beam(iron,x-.08f,1.65f,.22f,x+.08f,1.65f,.22f,.007f,"#8d8c76",4);
                    Beam(iron,x+.08f,1.65f,.22f,x,1.73f,.22f,.007f,"#8d8c76",4);
                }
            }else{
                Box(paint,-.09f,.245f,.43f,.75f,.476f,.72f,"#919689");
                Box(paint,-.09f,.504f,.43f,.72f,.039f,.69f,"#718078");
                foreach(int j in new[]{-1,1}){
                    Box(paint,-.09f+j*.36f,.556f,.43f,.043f,.112f,.71f,"#a0a396");
                    Box(paint,-.09f,.558f,.43f+j*.34f,.70f,.112f,.047f,"#a0a396");
                }
                Beam(iron,-.33f,.49f,.12f,-.33f,1.03f,.12f,.022f,"#bec0af");
                Beam(iron,-.33f,1.03f,.12f,-.33f,1.03f,.51f,.021f,"#8e9484");
                Cup(.34f,.008f,.55f,.084f,.257f,"#7f8d9c",false);
            }
        }else if(h.Use==7){
            // The open treadle base is unmistakable in silhouette; folded
            // cloth sits beside the needle, not below a fake shop banner.
            foreach(int s in new[]{-1,1}){
                Box(iron,s*.36f,.37f,.47f,.035f,.71f,.61f,"#465a55");
                Box(iron,s*.36f,.077f,.47f,.13f,.077f,.77f,"#56665e");
            }
            Box(wood,0,.774f,.5f,.94f,.058f,.91f,"#ab885e");
            Box(iron,-.05f,.21f,.46f,.28f,.032f,.41f,"#5a6358");
            Box(iron,-.025f,.846f,.50f,.38f,.061f,.35f,"#465953");
            Box(iron,.085f,.959f,.50f,.112f,.205f,.30f,"#495950");
            Box(iron,-.035f,1.053f,.51f,.32f,.066f,.276f,"#53635a");
            Beam(iron,-.175f,1.045f,.51f,-.175f,.885f,.51f,.008f,"#8f998a",4);
            for(int j=0;j<3;j++)Box(cloth,.343f,.827f+j*.038f,.52f,.16f,.034f,.51f,
                j%2==0?"#a67c71":"#8d9779");
        }else if(h.Use==9){
            Legs(.79f);
            Box(wood,0,1.33f,.06f,.85f,.72f,.061f,"#937654");
            for(int i=0;i<5;i++){
                float x=(i-2)*.142f;Beam(iron,x,1.57f,.13f,x,1.30f-.053f*(i%2),.14f,.015f,"#929a8d");
                Box(iron,x,1.574f,.13f,.039f,.052f,.055f,"#a7ab9c");
            }
            Box(iron,.287f,.941f,.60f,.18f,.199f,.36f,"#56716b");
            Box(iron,.342f,1.051f,.60f,.056f,.064f,.333f,"#9fa598");
            Beam(iron,.26f,.93f,.51f,.45f,.93f,.51f,.015f,"#8b9486");
        }else if(h.Use==4){
            Box(wood,0,.34f,.48f,.56f,.097f,.55f,"#8e724f");
            foreach(int s in new[]{-1,1})Box(wood,s*.22f,.18f,.48f,.05f,.29f,.43f,"#7b6247");
            Box(wood,0,1.44f,.053f,.81f,.76f,.075f,"#776d59");
            Box(iron,0,1.45f,.112f,.75f,.67f,.032f,"#acb6a6");
            Box(wood,0,.97f,.26f,.88f,.048f,.49f,"#9c8059");
            Cup(.28f,.995f,.29f,.044f,.118f,"#7b9087",false);
        }else if(h.Use==10){
            // A shallow handset/receipt hatch, not a grocery stall.
            Box(wood,0,.55f,.22f,.89f,1.05f,.37f,"#8b7054");
            Box(paint,0,.60f,.421f,.78f,.72f,.027f,"#778d83");
            Box(wood,0,1.089f,.42f,.93f,.054f,.67f,"#b09164");
            Box(paint,.13f,1.148f,.42f,.19f,.067f,.27f,"#475953");
            WallRack();
        }
        // Slim counter hatches double as rain protection; the slab is above
        // head height and has no ground posts in open circulation.
        if(food && h.Key%3!=0){
            float lo=1.99f,hi=2.24f;
            var dye=new Color(h.Use==13||h.Use==3?"#789681":"#b6a278");
            for(int i=0;i<10;i++){
                float x=-.49f+i*.098f,x2=x+.098f;
                float d0=i%2==0?.018f:0,d1=i%2==0?0:.018f;
                iron.Shape.FlatQuad(new(X(x),hi+d0,Z(.11f)),new(X(x2),hi+d1,Z(.11f)),
                    new(X(x2),lo+d1,Z(1.11f)),new(X(x),lo+d0,Z(1.11f)),i%2==0?dye:dye.Darkened(.049f));
            }
            foreach(int s in new[]{-1,1})Beam(iron,s*.42f,1.76f,.09f,s*.42f,lo,1.04f,.014f,"#788272");
        }
        return true;
    }
}
