using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // References: 01–08 Kalianyar RW07, in particular vertical galvanized
    // infill on timber joists (#04), shade/deep threshold (#01/#08).
    // Design families, not a claim to represent a particular real household.
    private enum KAFrontKind { Plain, LeanTo, VentEave, ZincBay, TimberBay, ScreenLoggia }
    private readonly record struct KAFront(KAFrontKind Kind,float Left,float Right,float Reach,float Rise,int Side,int Tone);
    private readonly Dictionary<int,KAFront> kaFrontCache=new();
    private static readonly string[] KAFrontTin=["#929b97","#6e828b","#63787b","#8e9284","#818d98"];
    private static readonly string[] KAFrontWood=["#876949","#755b48","#896c55","#756455"];
    private static readonly string[] KAFrontTrim=["#728679","#6d8079","#927e63","#697b81"];

    // Distance to any other parcel wall in the whole projected width, not
    // just at one centre point. In local x a segment can enter the band at
    // either end; clip there before taking its minimum projected depth.
    // The most distant parcel corner in this survey is <15 m from its centre.
    private float KAV2FrontClear(Persil home, float left, float right)
    {
        const float limit=3.3f;
        var front=home.Door;var axis=home.V[0].DirectionTo(home.V[1]);var outward=home.Out;
        var block=BlockOf(front);float nearest=limit;
        for(int di=-1;di<=1;di++) for(int dj=-1;dj<=1;dj++){
            if(!blocks.TryGetValue(block+new Vector2I(di,dj),out var near))continue;
            foreach(var other in near){
                if(other==home || other.Centre.DistanceSquaredTo(front)>400)continue;
                var vs=other.V;var a=vs[^1]-front;
                for(int i=0;i<vs.Length;i++){
                    var b=vs[i]-front;
                    float x0=a.Dot(axis),x1=b.Dot(axis),dx=x1-x0;
                    float z0=a.Dot(outward),z1=b.Dot(outward);
                    a=b;
                    if(Max(x0,x1)<left || Min(x0,x1)>right || Max(z0,z1)<=.001f || Min(z0,z1)>=nearest)continue;
                    float t0=0,t1=1;
                    if(Abs(dx)>.0001f){
                        float u=(left-x0)/dx,v=(right-x0)/dx;
                        t0=Max(t0,Min(u,v));t1=Min(t1,Max(u,v));
                        if(t1<t0)continue;
                    }
                    float from=z0+(z1-z0)*t0,to=z0+(z1-z0)*t1;
                    if(Max(from,to)<=.001f)continue;
                    nearest=Min(nearest,Max(0,Min(from,to)));
                    if(nearest<=.001f)return 0;
                }
            }
        }
        return nearest;
    }

    // Cached by parcel, *not* by LOD or the stream's transient RoadWidth:
    // roofs cannot change shape on entering a block or crossing its LOD seam.
    private KAFront KAV2FrontFor(Persil h)
    {
        if(kaFrontCache.TryGetValue(h.Key,out var cached))return cached;
        int seed=h.Key,side=(seed/13)%2==0?1:-1,tone=(seed/37+h.RW)%5;
        float w=h.Width,rise=2.79f+(seed%8)*.067f;
        KAFrontKind kind=KAFrontKind.Plain;
        float left=0,right=0,reach=0;
        if(h.Use<14 && h.Selasar==0 && w>=2.68f && seed%11!=10){
            int phase=(seed/7+h.RT+2*h.RW)%8;
            kind=h.Tingkat==1
                ? (phase<5?KAFrontKind.LeanTo:KAFrontKind.VentEave)
                : (phase<4?KAFrontKind.ZincBay:phase<6?KAFrontKind.TimberBay:KAFrontKind.ScreenLoggia);
            float fraction=kind switch {
                KAFrontKind.LeanTo=>h.Use>0?.77f:.55f,
                KAFrontKind.VentEave=>.66f,
                KAFrontKind.ZincBay=>.76f,
                KAFrontKind.TimberBay=>.59f,
                _=>.83f
            };
            float width=Min(kind==KAFrontKind.LeanTo?5.2f:4.4f,Max(1.58f,w*fraction));
            float bias=side*Min((w-width)*.44f,.81f);
            left=bias-width*.5f;right=bias+width*.5f;
            float clearance=KAV2FrontClear(h,left-.065f,right+.065f);
            float wanted=kind switch {
                KAFrontKind.LeanTo=>.84f,KAFrontKind.VentEave=>.52f,
                KAFrontKind.ZincBay=>.97f,KAFrontKind.TimberBay=>.79f,_=>.66f
            };
            // Even if the opposite home also projects, at least 52% of
            // the sky slot remains. Nothing new touches the walking plane.
            reach=Min(wanted+.075f*tone*.25f,Max(0,(clearance-.20f)*.24f));
            if(reach<.19f){kind=KAFrontKind.Plain;left=right=reach=0;}
        }
        var front=new KAFront(kind,left,right,reach,rise,side,tone);
        return kaFrontCache[seed]=front;
    }

    // Shift roof ridges instead of changing footprints or floorplan. The
    // ridge is still inside the span, exactly zero rise at either eave.
    private static float KAV2PeakFraction(Persil h)
        =>h.Use>=14?.5f:(((h.Key/31+h.RT)%5) switch {0=>.34f,1=>.42f,2=>.50f,3=>.58f,_=>.66f});
    private static void KAV2BuildFront(KAFront q, Func<float,float,float,Vector3> p,bool detail,
        Joinery solid,Joinery wood,Joinery metal,Joinery frame)
    {
        if(q.Kind==KAFrontKind.Plain)return;
        float l=q.Left,r=q.Right,d=q.Reach,rise=q.Rise,w=r-l;
        var sheet=KAFrontTin[q.Tone];var timber=KAFrontWood[q.Tone%4];var trim=KAFrontTrim[q.Tone%4];
        bool upstairs=q.Kind is KAFrontKind.ZincBay or KAFrontKind.TimberBay or KAFrontKind.ScreenLoggia;
        Color C(string str)=>new(str);
        void Face(Joinery j,float a,float b,float y0,float y1,float depth,Color col){
            j.Shape.FlatQuad(p(a,y0,depth),p(b,y0,depth),p(b,y1,depth),p(a,y1,depth),col);
        }
        void Side(Joinery j,float x,float y0,float y1,float near,float far,Color col){
            j.Shape.FlatQuad(p(x,y0,near),p(x,y0,far),p(x,y1,far),p(x,y1,near),col);
        }
        void RoofLine(float y,float fall,string pigment,float reach){
            float back=-.012f,bottom=y-fall;
            metal.Shape.FlatQuad(p(l,y,back),p(r,y,back),p(r,bottom,reach),p(l,bottom,reach),C(pigment));
            const float gauge=.052f;
            Face(metal,l,r,bottom-gauge,bottom,reach,C(pigment).Darkened(.18f));
            // Faceted underside and folded end lips preserve the same solid
            // profile at a distance, particularly when seen from a side lane.
            metal.Shape.FlatQuad(p(r,y-gauge,back),p(l,y-gauge,back),p(l,bottom-gauge,reach),p(r,bottom-gauge,reach),C(pigment).Darkened(.27f));
            foreach(float x in new[]{l,r})metal.Shape.FlatQuad(p(x,y,back),p(x,bottom,reach),p(x,bottom-gauge,reach),p(x,y-gauge,back),C(pigment).Darkened(.14f));
            if(!detail)return;
            // Joined sheets with a folded drip edge. Seams follow water flow.
            int sheets=Math.Clamp((int)Round(w/.65f),2,7);
            for(int i=1;i<sheets;i++){
                float x=l+w*i/sheets;
                metal.Shape.FlatQuad(p(x,y+.012f,back),p(x+.025f,y+.012f,back),
                    p(x+.025f,bottom+.012f,reach),p(x,bottom+.012f,reach),C(pigment).Lightened(.13f));
            }
        }
        void Supports(float slab,float diagonalBottom){
            if(!detail)return;
            // No full-height street columns: corbels start above the door
            // transom and bear against the rear masonry, under the joists.
            int count=w>3.0f?3:2;
            for(int i=0;i<count;i++){
                float x=Mathf.Lerp(l+.13f,r-.13f,(float)i/(count-1));
                wood.Beam(p(x,slab,0),p(x,slab,d-.015f),.063f,timber,4);
                wood.Beam(p(x,diagonalBottom,.022f),p(x,slab-.043f,d*.83f),.043f,timber,4);
            }
            wood.Beam(p(l+.015f,slab-.051f,d-.043f),p(r-.015f,slab-.051f,d-.043f),.046f,"#594b40",4);
        }
        if(!upstairs){
            if(q.Kind==KAFrontKind.LeanTo){
                // Correctly proportioned cantilevered return over a doorway;
                // anchor below main eave, pitch away from the dry interior.
                float y=rise-.015f;
                RoofLine(y,.17f,sheet,d);
                Supports(y-.216f,Max(2.36f,y-.44f));
            }else{
                // A raised masonry eyebrow with visibly pierced transom.
                float sill=rise-.32f,cap=rise+.22f;
                Face(solid,l,r,sill,sill+.085f,d*.49f,C("#a79576"));
                Face(solid,l,r,cap-.072f,cap,d*.49f,C("#c9bda5"));
                Side(solid,l,sill,cap,0,d*.49f,C("#877d68"));
                Side(solid,r,sill,cap,0,d*.49f,C("#978972"));
                if(detail){
                    int slots=Math.Clamp((int)(w/.3f),4,13);
                    for(int i=0;i<=slots;i++){
                        float x=Mathf.Lerp(l+.036f,r-.036f,(float)i/slots);
                        Face(solid,x-.036f,x+.036f,sill+.08f,cap-.07f,d*.49f,C("#a99a83"));
                    }
                }else Face(solid,l,r,sill+.08f,cap-.07f,d*.45f,C("#766c5d"));
                RoofLine(cap+.04f,.066f,"#8f8c7c",d);
            }
            return;
        }
        float baseY=rise+.055f,high=rise*2-.11f;
        var sideCol=C(q.Kind==KAFrontKind.ZincBay?sheet:timber);
        // Joisted soffit and narrow edge band are visible at eye level.
        wood.Shape.FlatQuad(p(l,baseY,0),p(r,baseY,0),p(r,baseY,d),p(l,baseY,d),C(timber).Darkened(.18f));
        Face(wood,l,r,baseY-.12f,baseY,d,C(timber));
        Supports(baseY-.154f,Max(2.39f,rise-.43f));
        float lip=Min(d+.053f,d*1.10f);
        if(q.Kind==KAFrontKind.ScreenLoggia){
            // Open air at upper half, opaque knee-wall and shaded returns.
            foreach(float x in new[]{l+.055f,r-.055f}){
                frame.Beam(p(x,baseY,d-.051f),p(x,high,d-.051f),.053f,trim,4);
            }
            Face(solid,l,r,baseY,baseY+.58f,d,C("#b5a98c"));
            Side(solid,l,baseY,baseY+.58f,0,d,sideCol);
            Side(solid,r,baseY,baseY+.58f,0,d,sideCol);
            Face(wood,l,r,baseY+.92f,baseY+1.00f,d,C(timber));
            if(detail){
                int count=Math.Clamp((int)(w/.34f),4,12);
                for(int i=0;i<=count;i++){
                    float x=Mathf.Lerp(l+.06f,r-.06f,(float)i/count);
                    frame.Beam(p(x,baseY+.55f,d-.012f),p(x,baseY+.93f,d-.012f),.025f,trim,4);
                }
            }
            RoofLine(high+.065f,.085f,sheet,lip);
            return;
        }
        bool zinc=q.Kind==KAFrontKind.ZincBay;
        var skin=zinc?metal:wood;
        // A real window void in the front skin, with four wrapped reveals.
        // Do not paste a painted window over an uninterrupted sheet facade.
        float hole=Min(w*.51f,1.52f),centre=(l+r)*.5f+q.Side*.05f*w;
        float wl=centre-hole*.5f,wr=centre+hole*.5f,sillY=baseY+.87f,lintel=high-.42f;
        void Strip(float a,float b,float y0,float y1){
            if(b-a<.005f || y1-y0<.005f)return;
            if(!detail){Face(skin,a,b,y0,y1,d,sideCol);return;}
            int panels=Math.Clamp((int)Round((b-a)/(zinc?.16f:.23f)),1,20);
            for(int i=0;i<panels;i++){
                float s=a+(b-a)*i/panels,e=a+(b-a)*(i+1)/panels;
                if(zinc){
                    float fold=s+(e-s)*.28f;
                    skin.Shape.FlatQuad(p(s,y0,d),p(fold,y0,d+.015f),p(fold,y1,d+.015f),p(s,y1,d),
                        sideCol.Lightened(i%5==0?.065f:.018f));
                    skin.Shape.FlatQuad(p(fold,y0,d+.015f),p(e,y0,d),p(e,y1,d),p(fold,y1,d),
                        sideCol.Darkened(i%4==0?.11f:.034f));
                }else{
                    Face(skin,s,e-.008f,y0,y1,d,sideCol.Darkened((i%3)*.06f));
                }
            }
        }
        Strip(l,wl,baseY,high);Strip(wr,r,baseY,high);
        Strip(wl,wr,baseY,sillY);Strip(wl,wr,lintel,high);
        Side(skin,l,baseY,high,0,d,sideCol.Darkened(.09f));
        Side(skin,r,baseY,high,0,d,sideCol.Darkened(.16f));
        float back=d-.086f;
        Side(wood,wl,sillY,lintel,back,d+.025f,C(timber));
        Side(wood,wr,sillY,lintel,back,d+.025f,C(timber));
        wood.Shape.FlatQuad(p(wl,sillY,back),p(wr,sillY,back),p(wr,sillY,d+.036f),p(wl,sillY,d+.036f),C("#b59e7f"));
        wood.Shape.FlatQuad(p(wl,lintel,back),p(wr,lintel,back),p(wr,lintel,d+.021f),p(wl,lintel,d+.021f),C("#615440"));
        Face(frame,wl,wr,sillY+.015f,lintel-.015f,back-.018f,C("#374844"));
        if(detail){
            float mid=centre+(q.Side*.11f*hole);
            Face(wood,mid-.027f,mid+.027f,sillY,lintel,d+.006f,C(timber));
            for(int j=0;j<4;j++){
                float y=lintel-.12f-j*.12f;
                var a=q.Side==1?wl:mid;var b=q.Side==1?mid:wr;
                wood.Shape.FlatQuad(p(a,y,d),p(b,y,d),p(b,y+.064f,back+.026f),p(a,y+.064f,back+.026f),C(timber));
            }
            Face(wood,wl-.044f,wr+.044f,sillY-.045f,sillY+.013f,d+.025f,C(timber));
        }
        RoofLine(high+.07f,.095f,sheet,lip);
    }
    // Production meshes are sampled at both LODs; independent assertions
    // inspect their real vertices rather than trusting the plan's counters.
    private void KAV2CheckMassing()
    {
        var counts=new int[6];var done=new bool[6];int meshTests=0;
        foreach(var h in parcels){
            var q=KAV2FrontFor(h);int f=(int)q.Kind;
            counts[f]++;
            if(f==0)continue;
            if(!float.IsFinite(q.Reach) || q.Left>=q.Right || q.Left<-.5f*h.Width || q.Right>.5f*h.Width ||
               q.Reach<.19f || q.Reach>1.1f || q.Rise<2.79f || q.Rise>3.27f ||
               ((f>=3)!=(h.Tingkat>1)))
                throw new InvalidOperationException($"KAV2: amplop persil {h.Key} tidak muat");
            if(done[f])continue;
            foreach(bool detail in new[]{false,true}){
                var trial=new Joinery();
                KAV2BuildFront(q,(x,y,z)=>new Vector3(x,y,z),detail,trial,trial,trial,trial);
                int triangles=trial.Shape.Triangles;
                if(triangles<6 || triangles>1200)
                    throw new InvalidOperationException($"KAV2: budget segitiga {q.Kind} {triangles}");
                using var mesh=trial.Shape.Finish();
                var a=mesh.GetAabb();
                if(a.Position.Y<2.26f || a.End.Z>q.Reach+.10f || a.Position.X<q.Left-.07f ||
                    a.End.X>q.Right+.07f || a.Size.X<(q.Right-q.Left)*.96f || a.Size.Z<q.Reach*.88f ||
                    a.End.Y>q.Rise*(h.Tingkat==1?1:2)+.38f)
                    throw new InvalidOperationException($"KAV2: geometri {q.Kind} tidak sejalan dengan clearance {a}");
                meshTests++;
            }
            done[f]=true;
        }
        for(int i=1;i<6;i++)if(counts[i]<12 || !done[i])
            throw new InvalidOperationException($"KAV2: tipe fasad {i} tidak hadir di kelurahan");
        KAV2CheckPartyWalls();
        KAV2CheckRoofWings();
        KAV2CheckHatches();
        KAV2CheckLaneBays();
        KAV2CheckBankLandmarks();
        GD.Print($"KAV2_MASSING persil={parcels.Count} polos={counts[0]} teritis={counts[1]} angin={counts[2]} anjung_seng={counts[3]} anjung_papan={counts[4]} loggia={counts[5]} mesh_teruji={meshTests}");
    }
}
