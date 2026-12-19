using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private enum KADensityKind { Produce, Sit, Repair, Wash, Read }
    private sealed record KADensitySeed(Vector2 P,Vector2 Toward,float Radius,KADensityKind Kind);
    // Indices in geography/kelurahan.json at c67dcb0. The live polygon/road,
    // parcel and route predicates below fail closed if survey geometry changes.
    private static readonly Dictionary<int,KADensitySeed> KADensitySites=new(){
        [7302]=new(new(-58.766f,475.837f),new(-59.265f,478.383f),1.51f,KADensityKind.Produce), // Pasar Sore receiving side
        [7249]=new(new(-50.234f,496.442f),new(-49.941f,491.403f),.67f,KADensityKind.Produce),
        [15392]=new(new(-112.425f,533.301f),new(-108.719f,532.808f),1.34f,KADensityKind.Sit), // Gang Pasar mouth
        [15391]=new(new(-112.105f,530.706f),new(-109.052f,530.30f),.68f,KADensityKind.Produce),
        [15382]=new(new(-117.405f,534.849f),new(-114.908f,534.414f),1.22f,KADensityKind.Wash),
        [15259]=new(new(-109.714f,503.517f),new(-106.47f,504.343f),.95f,KADensityKind.Repair), // house to market walk
        [15319]=new(new(-106.439f,492.036f),new(-103.378f,492.908f),.78f,KADensityKind.Sit),
        [15113]=new(new(-104.609f,476.96f),new(-103.71f,473.971f),1.21f,KADensityKind.Repair),
        [7341]=new(new(-72.978f,478.992f),new(-70.909f,478.759f),.86f,KADensityKind.Produce),
        [8351]=new(new(-147.276f,310.755f),new(-147.589f,307.609f),1.11f,KADensityKind.Sit), // Balai Warga
        [8678]=new(new(-138.832f,304.016f),new(-138.59f,306.816f),.85f,KADensityKind.Read),
        [10035]=new(new(267.839f,357.162f),new(267.202f,361.128f),1.18f,KADensityKind.Sit), // Kelurahan
        [9803]=new(new(274.425f,346.662f),new(282.152f,346.246f),1.04f,KADensityKind.Sit),
        [13762]=new(new(-197.664f,215.895f),new(-195.139f,216.144f),1.24f,KADensityKind.Wash), // Musala
        [4869]=new(new(131.037f,714.158f),new(131.986f,712.105f),1.01f,KADensityKind.Read), // Sekolah
        [3700]=new(new(-33.839f,711.185f),new(-35.77f,711.958f),1.02f,KADensityKind.Read), // Rumah Baca
        [13599]=new(new(-327.049f,221.759f),new(-328.928f,220.552f),.66f,KADensityKind.Sit), // Jembatan utara
        [1761]=new(new(-343.239f,607.231f),new(-344.265f,608.977f),.66f,KADensityKind.Wash),
        [394]=new(new(-388.214f,607.16f),new(-386.601f,608.892f),1.01f,KADensityKind.Repair), // Seberang kali
        [376]=new(new(-378.661f,607.053f),new(-376.141f,606.206f),.85f,KADensityKind.Wash),
    };
    private readonly record struct KADensityFoot(Vector2 P,Vector2 S,Vector2 F,float W,float L);
    private readonly List<KADensityFoot> KADensityFurnishings=new();
    private int KADensityBuilt;
    private static float KADensityDistance(Vector2 p,Vector2 a,Vector2 b)=>
        Geometry2D.GetClosestPointToSegment(p,a,b).DistanceTo(p);
    private static float KADensitySegments(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
    {
        if(Geometry2D.SegmentIntersectsSegment(a,b,c,d).VariantType!=Variant.Type.Nil)return 0;
        return Min(Min(KADensityDistance(a,c,d),KADensityDistance(b,c,d)),
                   Min(KADensityDistance(c,a,b),KADensityDistance(d,a,b)));
    }
    // Static surfaces are checked by every pedestrian. A yard-wide scan for
    // each substep makes density grow directly into frame time. Each oriented
    // fixture reserves the few 24 m bins its *swept* bounds actually meet.
    private readonly Dictionary<Vector2I,List<KADensityFoot>> kav2FootBins=new();
    private int kav2IndexedFootCount;
    private bool KADensityClear(Vector2 pos)
    {
        while(kav2IndexedFootCount<KADensityFurnishings.Count){
            var o=KADensityFurnishings[kav2IndexedFootCount++];
            Vector2 half=o.S.Abs()*o.W+o.F.Abs()*o.L+new Vector2(Body+.008f,Body+.008f);
            var lo=BlockOf(o.P-half);var hi=BlockOf(o.P+half);
            for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++){
                var k=new Vector2I(x,y);if(!kav2FootBins.TryGetValue(k,out var e))kav2FootBins.Add(k,e=new());
                e.Add(o);
            }
        }
        if(!kav2FootBins.TryGetValue(BlockOf(pos),out var bin))return true;
        foreach(var o in bin){
            var d=pos-o.P;
            float x=Max(0,Abs(d.Dot(o.S))-o.W),z=Max(0,Abs(d.Dot(o.F))-o.L);
            if(x*x+z*z<Body*Body)return false;
        }
        return true;
    }
    private bool KADensityYard(int id,Vector2[] yard)
    {
        if(KAV2RegisterBridgeWork(id,yard)){if(KADensitySites.ContainsKey(id))KADensityBuilt++;return true;}
        bool original=KADensitySites.TryGetValue(id,out var q);
        if(!original && !KAV2SocialSites.TryGetValue(id,out q))return false;
        if(q==null)return false;
        var p=q.P;float radius=q.Radius;
        if(!Geometry2D.IsPointInPolygon(p,yard)||RimDistance(yard,p)<radius+.035f)return false;
        // Roads are buffered by half-width, navigation and doors by the player
        // radius. Allow an extra margin for terrain seams and floor rendering.
        foreach(var (a,b,width) in paths)
            if(KADensityDistance(p,a,b)<radius+width*.5f+.065f)return false;
        for(int i=0;i<junctions.Count;i++){
            var j=junctions[i];foreach(int to in j.Next)if(to>i &&
                KADensityDistance(p,j.Point,junctions[to].Point)<radius+.48f)return false;
        }
        for(int i=1;i<KALinksWalk.Length;i++)
            if(KADensityDistance(p,KALinksWalk[i-1],KALinksWalk[i])<radius+.48f)return false;
        foreach(var h in parcels){
            if(h.Centre.DistanceSquaredTo(p)>784)continue;
            if(Geometry2D.IsPointInPolygon(p,h.V) ||
                KADensityDistance(p,h.Door,h.Door+h.Out*1.5f)<radius+Body+.065f)return false;
            for(int i=0;i<h.V.Length;i++){
                var a=h.V[i];var b=h.V[(i+1)%h.V.Length];
                if(KADensityDistance(p,a,b)<radius+.045f ||
                    KADensitySegments(p,q.Toward,a,b)<Body+.09f)return false;
            }
        }
        // Narrow original pockets keep the compact legacy kit. Larger pads are
        // re-authored as usable recesses; original landmark count stays a distinct metric.
        if(q.Radius>=.94f) KAV2RegisterCourt(id,q);
        else KADensityPlace(id,q);
        if(original)KADensityBuilt++;
        return true;
    }

    private void KADensityPlace(int id,KADensitySeed q)
    {
        var f=q.P.DirectionTo(q.Toward);var side=f.Orthogonal();float r=q.Radius;
        // Props live in the BACK half of their pad. The open approach faces
        // the road, with brick and stone continuing across the front apron.
        var root=Group($"KADensity_{q.Kind}_{id}",GroundAt(q.P,.050f));
        root.RotateY(Atan2(f.X,f.Y));root.Scale=new(r,1,r);
        var wood=new Joinery();var iron=new Joinery();var enamel=new Joinery();var clay=new Joinery();var foliage=new Joinery();
        var textile=new Joinery();var concrete=new Sculpt();
        void Block(float x,float z,float w,float l)
        {
            KADensityFurnishings.Add(new(q.P+r*(side*x+f*z),side,f,r*w*.5f,r*l*.5f));
        }
        void Bed(float x,float z,float w,float l,string a,string b)
        {
            for(int j=0;j<4;j++)for(int i=0;i<3;i++){
                float t=x+w*((i+.5f)/3-.5f)+(j%2==0?.013f:-.013f),s=z+l*((j+.5f)/4-.5f);
                float dx=w/6-.010f,dz=l/8-.011f;
                Vector3 P(float u,float v)=>GroundAt(q.P+r*(side*u+f*v),.066f);
                concrete.FlatQuad(P(t-dx,s-dz),P(t+dx,s-dz),P(t+dx,s+dz),P(t-dx,s+dz),
                                  new((i+j+id)%4==0?a:b));
            }
        }
        void Legs(float x,float z,float w,float l,float h,string c)
        {
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
                wood.Plank(x+a*w*.43f,h*.5f,z+b*l*.41f,.078f,h,.083f,c);
        }
        void Bench(float x,float z,float w){
            Legs(x,z,w,.31f,.408f,"#75533a");
            for(int i=0;i<3;i++)wood.Plank(x,.441f,z+(i-1)*.092f,w,.064f,.081f,i==1?"#b37f4d":"#8a6447");
            foreach(int b in new[]{-1,1})wood.Plank(x+b*w*.42f,.62f,z-.18f,.067f,.43f,.063f,"#725239");
            wood.Plank(x,.78f,z-.184f,w,.135f,.057f,"#957055");Block(x,z,w,.43f);
        }
        void Pot(float x,float z,string tint)
        {
            Spin(clay,new(x,0,z),tint,(.104f,0),(.156f,.255f),(.163f,.28f),(.143f,.30f),(0,.294f));
            for(int i=0;i<11;i++){
                float a=i*2.399f;var t=new Vector3(x,.28f,z);
                foliage.Shape.Leaf(t,t+new Vector3(.19f*Cos(a),.25f+.016f*i,.17f*Sin(a)),.072f,new(i%3==0?"#89944b":"#4e6c44"));
            }
            Block(x,z,.32f,.32f);
        }
        void Bowl(float x,float y,float z,float w,string c)=>
            Spin(enamel,new(x,y,z),c,(w*.47f,0),(w*.62f,.09f),(w*.69f,.20f),
                 (w*.66f,.212f),(w*.59f,.205f),(w*.48f,.028f),(0,.025f));
        void Crate(float x,float y,float z,float w,float l,float height)
        {
            wood.Plank(x,y+.045f,z,w,.09f,l,"#9e7954");
            foreach(int a in new[]{-1,1}){
                wood.Plank(x+a*(w-.035f)*.5f,y+height*.58f,z,.035f,height*.84f,l,"#b09162");
                foreach(int i in new[]{0,1})wood.Plank(x,y+height*(.35f+.39f*i),z+a*(l-.04f)*.5f,w,.056f,.036f,"#94734f");
            }
        }
        Bed(0,.33f,1.20f,.62f,"#a6916f","#908575");
        switch(q.Kind){
        case KADensityKind.Produce:
            Legs(-.065f,-.25f,1.12f,.52f,.69f,"#75513c");
            wood.Plank(-.065f,.718f,-.25f,1.16f,.056f,.54f,"#b59768");Block(-.065f,-.25f,1.16f,.54f);
            for(int c=0;c<3;c++){
                float x=-.44f+c*.37f;
                Crate(x,.747f,-.25f,.33f,.43f,.123f);
                for(int i=0;i<9;i++){
                    var v=new Vector3(x+(i%3-1)*.085f,.845f+.019f*(i%2),-.25f+(i/3-1)*.106f);
                    enamel.Beam(v,v+Vector3.Up*.062f,.053f,c==0?"#a84a30":c==1?"#84904c":"#cd983a",7);
                }
            }
            Crate(.50f,0,.28f,.39f,.40f,.24f);Block(.50f,.28f,.39f,.40f);
            if(r>1.35f){
                foreach(int c in new[]{-1,1}){
                    float x=c*.59f;
                    wood.Beam(new(x,0,-.49f),new(x,2.40f,-.49f),.037f,"#91764f",6);Block(x,-.49f,.09f,.09f);
                    wood.Beam(new(x,2.40f,-.49f),new(x-.044f,2.18f,.33f),.026f,"#786444",6);
                }
                for(int i=0;i<10;i++){
                    float x=i*.119f-.595f;float y=2.39f- .105f*Sin(i*PI/10);
                    float t=2.39f-.105f*Sin((i+1)*PI/10);
                    textile.Shape.FlatQuad(new(x,y,-.50f),new(x+.119f,t,-.50f),new(x+.119f,t-.19f,.37f),new(x,y-.19f,.37f),
                        new(i%4==0?"#d59e5a":"#b58448"));
                }
            }
            break;
        case KADensityKind.Sit:
            Bench(-.04f,-.27f,1.27f);Pot(.57f,.17f,"#895b45");
            break;
        case KADensityKind.Read:
            Bench(-.13f,-.31f,1.08f);
            wood.Plank(.48f,.44f,-.12f,.34f,.88f,.40f,"#78876d");Block(.48f,-.12f,.36f,.43f);
            for(int i=0;i<5;i++)enamel.Plank(.37f+i*.048f,.51f+((i*3)%4)*.031f,.094f,.039f,.18f,.066f,
                                             i%3==0?"#bd694f":i%3==1?"#d5c38d":"#507d80");
            Pot(-.58f,.30f,"#a7714c");break;
        case KADensityKind.Wash:
            wood.Plank(0,.267f,-.34f,.91f,.53f,.50f,"#a68b6c");
            Bowl(-.18f,.526f,-.32f,.265f,"#8daa9f");
            iron.Beam(new(.13f,.53f,-.45f),new(.13f,.972f,-.45f),.026f,"#626b68",7);
            iron.Beam(new(.13f,.972f,-.45f),new(.13f,.972f,-.30f),.026f,"#626b68",7);
            iron.Beam(new(.13f,.972f,-.30f),new(.13f,.924f,-.30f),.025f,"#969087",7);
            Block(0,-.34f,.91f,.50f);
            Bowl(.50f,0,.21f,.265f,"#a86248");Block(.50f,.21f,.36f,.36f);
            for(int i=0;i<5;i++)iron.Plank(-.42f+i*.083f,.016f,.42f,.035f,.026f,.285f,"#575f56");
            break;
        case KADensityKind.Repair:
            Legs(-.08f,-.27f,1.18f,.54f,.67f,"#655344");
            wood.Plank(-.08f,.699f,-.27f,1.23f,.056f,.59f,"#957350");Block(-.08f,-.27f,1.23f,.59f);
            foreach(float t in new[]{-.35f,-.17f,.19f}){
                iron.Beam(new(t,.741f,-.41f),new(t+.087f,.741f,-.18f),.022f,"#656563",5);
                iron.Beam(new(t+.041f,.742f,-.24f),new(t+.138f,.741f,-.22f),.028f,"#858580",5);
            }
            for(int i=0;i<14;i++){
                float a=i*Tau/14,b=(i+1)*Tau/14;
                Vector3 R(float t)=>new(.49f+.238f*Cos(t),.258f+.238f*Sin(t),.29f);
                iron.Beam(R(a),R(b),.026f,"#46463e",6);
                if(i%2==0)iron.Beam(R(a),new(.49f,.258f,.29f),.006f,"#928a77",4);
            }
            Block(.49f,.29f,.52f,.18f);break;
        }
        if(concrete.Triangles>0)Authored(concrete,Vector3.Zero,"#d6c9ae",world,.65f,FinishKind.Paver);
        Place(wood,"#cbb79a",root,.63f,FinishKind.Wood);
        Place(iron,"#bab9ab",root,.59f,FinishKind.Iron);
        Place(enamel,"#e5dfc1",root,.52f,FinishKind.Paint);
        Place(clay,"#cb9a71",root,.61f,FinishKind.Clay);
        Place(foliage,"#c7cc90",root,.45f,FinishKind.Leaf);
        Place(textile,"#e3d4a7",root,.52f,FinishKind.Fabric);
    }
}

