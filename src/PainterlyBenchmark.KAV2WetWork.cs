using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Rectangles share the building's orthogonal axes, but not always their
    // longer side. Distance between *edges*, not between their centres.
    private static float V2WetGap(Vector2 at,Vector2 facing,float width,float depth,Space other){
        var u=facing.Orthogonal();var v=other.C-at;
        float ox=Abs(u.Dot(other.U))*other.W*.5f+Abs(u.Dot(other.D))*other.L*.5f;
        float oz=Abs(facing.Dot(other.U))*other.W*.5f+Abs(facing.Dot(other.D))*other.L*.5f;
        float x=Max(0,Abs(v.Dot(u))-width*.5f-ox),z=Max(0,Abs(v.Dot(facing))-depth*.5f-oz);
        return Sqrt(x*x+z*z);
    }
    private static bool V2SharedWashMat(HousePlan p,Space b,int f){
        if(b.Kind!="Tamu" || V2Program(p.Home,f)!=V2Dwelling.School)return false;
        return p.Levels[f].Any(s=>s.Kind=="Cuci" && V2WetGap(b.C,b.D,b.W,b.L,s)<.48f);
    }

    // Soft double-sided cotton looped over a rod, with a hem woven across its
    // folds. The front and back ends differ in length instead of a floating slab.
    private static void V2OverRail(KitRoom k,float x,float y,float z,float w,float h,string body,string stripe){
        var cloth=k.Part(KACloth).Shape;var tint=new Color(body);var ink=new Color(stripe);
        const int n=12;
        float xf(int i)=>x+w*(i/(float)n-.5f);
        float wave(int i)=>.009f*Cos(i*Mathf.Pi*.64f)+.003f*Sin(i);
        Vector3 P(int i,float t,bool back){
            float curl=wave(i)*(.35f+.65f*t);float sag=.014f*Sin(i*Mathf.Pi/n);
            return new(xf(i),y+(back?.008f:0)-t*h*(back?.64f:1)+sag*t,z+(back?.013f:-.028f)+curl-t*.012f);
        }
        for(int j=0;j<n;j++){
            foreach(bool rear in new[]{false,true}){
                foreach(var (a,b,c) in new[]{(0f,.80f,tint),(.8f,.84f,ink),(.84f,.895f,tint),(.895f,.92f,ink),(.92f,1f,tint)}){
                    var p0=P(j,a,rear);var p1=P(j+1,a,rear);var p2=P(j+1,b,rear);var p3=P(j,b,rear);
                    if(rear)cloth.FlatQuad(p1,p0,p3,p2,c);else cloth.FlatQuad(p0,p1,p2,p3,c);
                }
            }
            cloth.FlatQuad(P(j,0,true),P(j+1,0,true),P(j+1,0,false),P(j,0,false),tint);
        }
    }

    private static void V2Hamper(KitRoom k,float x,float z,float y,float w,float d,float h,string rim){
        // Open woven basket under the basin. Rim, feet, vertical strips and
        // alternating horizontal reed ribbons create a genuinely hollow body.
        var j=k.Part(KACloth);const int n=12;
        Vector3 P(int i,float t){
            float a=Mathf.Tau*i/n,s=.74f+.26f*t;return new(x+Cos(a)*w*.5f*s,y+t*h,z+Sin(a)*d*.5f*s);
        }
        Color flax=new("#9d855e"),dark=new("#736342");
        for(int i=0;i<n;i++){
            int b=i+1;j.Shape.Tri(new(x,y+.004f,z),P(i,0),P(b,0),dark);
            j.Beam(P(i,0),P(i,1),.0065f,"#98815a",4);
            j.Beam(P(i,1),P(b,1),.010f,rim,5);
            for(int r=0;r<6;r++){
                float a=.06f+r*.148f,c=a+.093f;
                j.Shape.FlatQuad(P(i,a),P(b,a),P(b,c),P(i,c),(i+r)%3==0?flax.Darkened(.12f):flax);
            }
        }
        // Two short bails above the opening, each actually joined to the rim.
        foreach(int end in new[]{0,n/2}){
            Vector3 a=P(end-1,1),b=P(end+1,1),m=(a+b)*.5f+Vector3.Up*.033f;
            j.Beam(a,m,.007f,rim,4);j.Beam(m,b,.007f,rim,4);
        }
    }
    private static void V2WashStorage(KitRoom k,float w,float d,string wood,string dye){
        float wide=Min(w*.95f,1.03f),deep=Min(d*.83f,.54f),z=-d*.02f;
        float span=wide*.54f,depth=deep*.69f;
        k.Box(0,.086f,z,span,.026f,depth,wood);
        // The two masonry legs of the basin bracket this protected storage.
        V2Hamper(k,0,z,.102f,span*.88f,depth*.87f,.19f,"#77694d");
        float bar=Min(w*.85f,.91f),pz=d*.39f,h=1.67f;
        foreach(float x in new[]{-bar*.48f,bar*.48f}){
            k.Box(x,h,pz+.026f,.035f,.075f,.047f,wood);
            k.Rod(new(x,h,pz+.02f),new(x,h,pz-.037f),.009f,V2Steel);
        }
        k.Rod(new(-bar*.50f,h,pz-.037f),new(bar*.50f,h,pz-.037f),.012f,V2Steel);
        if(bar>.44f){
            V2OverRail(k,-bar*.18f,h+.014f,pz-.037f,bar*.50f,.39f,"#778776","#d5c5a1");
            V2OverRail(k,bar*.286f,h+.014f,pz-.037f,bar*.27f,.29f,"#c9b99d",dye);
        }else V2OverRail(k,0,h+.014f,pz-.037f,bar*.68f,.31f,"#80968a","#d9c8a5");
    }
    private static void V2Cup(KitRoom k,float x,float y,float z,float r,string body){
        var j=k.Part(KATile);float h=r*1.92f;
        Spin(j,new(x,y,z),body,(0,0),(r*.75f,0),(r*.90f,h*.23f),(r,h*.98f),
            (r*.98f,h),(r*.84f,h),(r*.72f,h*.13f),(0,h*.13f));
        // Exterior C handle joins the mug at its upper and lower sides.
        Vector3 A(int i){float a=Mathf.Pi*i/8;return new(x+r*.87f+r*.62f*Sin(a),y+h*.52f+h*.278f*Cos(a),z);}
        for(int i=0;i<8;i++)j.Beam(A(i),A(i+1),r*.105f,body,5);
    }
    private static void V2KitchenTools(KitRoom k,float w,float d,bool low,string wood,string dye){
        float sw=w*.388f,bx=w*.251f,bw=w*(w>=1.11f?.329f:.398f),back=d*.438f,top=low?.515f:.835f;
        // A short lower shelf wipes/dries cups on the wash side only. No
        // cloth above an active burner and no part beyond the counter's rim.
        float y=top+.43f,dep=Min(.135f,d*.25f),z=back-dep*.60f,span=bw*.88f;
        k.Box(bx,y,z,span,.020f,dep,wood);
        foreach(int i in new[]{-1,1})
            k.Rod(new(bx+i*span*.33f,y-.07f,back-.006f),new(bx+i*span*.33f,y-.012f,z-dep*.30f),.008f,V2Steel);
        float r=Min(.036f,Min(span*.112f,dep*.32f)),yy=y+.012f;
        V2Cup(k,bx-span*.245f,yy,z,r,"#d4cead");
        if(span>.206f)V2Cup(k,bx+span*.145f,yy,z,r,dye);
        float sx=-w*.279f,sy=low?1.40f:1.66f;
        // A ladle and rice paddle hang from hooks immediately under the
        // shallow spice shelf, against the backsplash, not across the hob.
        float tz=back-Min(.064f,d*.103f),ax=sx+sw*.24f;
        k.Rod(new(ax-.012f,sy-.019f,tz+.012f),new(ax,sy-.048f,tz),.006f,V2Steel);
        k.Rod(new(ax,sy-.051f,tz),new(ax,sy-.229f,tz-.011f),.007f,V2Steel);
        float bowl=Min(.048f,sw*.116f);
        Spin(k.Part(KAMetal),new(ax,sy-.24f,tz-.03f),"#76847c",(0,0),(bowl*.70f,.007f),(bowl,.027f),
            (bowl*.89f,.031f),(bowl*.53f,.015f),(0,.010f));
        float px=sx-sw*.13f;
        k.Rod(new(px,sy-.023f,tz),new(px,sy-.17f,tz),.0085f,KAReed,FinishKind.Wood);
        k.Rod(new(px,sy-.172f,tz),new(px+.003f,sy-.226f,tz),.021f,KAReed,FinishKind.Wood);
    }
    private static void V2WashMat(KitRoom k,float w,float d,string wood,string dye){
        // When a dry table cannot be kept clear of a wet corner on a tiny
        // registered plot, this family zone becomes a folding/sorting bench.
        // Do not put open schoolbooks or a lamp within splash distance.
        float x=-w*.10f,z=d*.16f,sw=w*.70f,sd=d*.48f,top=.40f;
        k.Box(0,.016f,0,w*.95f,.029f,d*.93f,"#85886c",KACloth);
        foreach(int s in new[]{-1,1})k.Box(x+s*sw*.425f,.194f,z,.038f,.36f,sd*.85f,wood);
        for(int i=0;i<6;i++)k.Box(x,top,z+sd*((i+.5f)/6f-.5f),sw,.034f,sd*.145f,wood);
        for(int i=0;i<3;i++)V2Pad(k,x-sw*.19f,top+.02f+i*.047f,z,sw*(.43f-.026f*i),sd*.79f,.041f,i==1?"#cfbaa1":dye);
        V2Hamper(k,x+sw*.22f,z,.045f,sw*.34f,sd*.77f,.194f,"#8f7650");
    }
    private static void V2CheckDailyStorage(HousePlan plan,Space b,Node3D fixture){
        string piece=fixture.GetMeta("kav2_piece").AsString();
        if(piece!="bak-cuci" && piece!="dapur-rendah" && piece!="dapur-berdiri")return;
        var verts=fixture.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Mesh!=null)
            .SelectMany(n=>n.Mesh!.GetFaces()).Distinct().ToArray();
        float w=b.W-.08f,d=b.L-.08f;
        if(piece=="bak-cuci"){
            // Distinct sheet vertices in the middle of the hanging towel, not
            // the soap shelf, support brackets, rail at 1.67m or fixture tags.
            var folds=verts.Where(p=>p.Y>1.38f && p.Y<1.63f).ToArray();
            float wide=Min(w*.95f,1.03f),deep=Min(d*.83f,.54f);
            // exclude straight masonry supports. Require both curved halves
            // of the wicker container between its tall feet, below the sink.
            var basket=verts.Where(p=>p.Y>.13f && p.Y<.285f && Abs(p.X)<wide*.245f && Abs(p.Z+d*.02f)<deep*.34f).ToArray();
            if(folds.Length<20 || folds.Max(p=>p.X)-folds.Min(p=>p.X)<.12f ||
                folds.Max(p=>p.Z)-folds.Min(p=>p.Z)<.021f ||
                basket.Length<45 || basket.Max(p=>p.X)-basket.Min(p=>p.X)<wide*.27f)
                throw new InvalidOperationException($"Missing actual wash cloth/basket: {plan.Home.Key} {folds.Length}/{basket.Length}");
            var mat=plan.Levels[0].First(x=>x.Kind=="Tamu");
            float gap=V2WetGap(b.C,b.D,b.W,b.L,mat);
            bool dryStudy=V2Program(plan.Home,0)==V2Dwelling.School&&!V2SharedWashMat(plan,mat,0);
            if(dryStudy && gap<.479f)throw new InvalidOperationException("Unprotected indoor study books at wash trough");
            GD.Print(FormattableString.Invariant($"KAV2_DAILY_WASH id={plan.Home.Key} cloth_vertices={folds.Length} basket_vertices={basket.Length} family_gap_m={gap:F2} wet_sort={V2SharedWashMat(plan,mat,0)}"));
        }else{
            float top=piece=="dapur-rendah"?.515f:.835f,rack=top+.43f;
            float bw=w*(w>=1.11f?.329f:.398f),span=bw*.88f,dep=Min(.135f,d*.25f);
            float r=Min(.036f,Min(span*.112f,dep*.32f));var from=new Vector2(w*.251f-span*.245f,d*.438f-dep*.60f);
            float rim=rack+.012f+r*1.92f;
            var ring=verts.Where(p=>Abs(p.Y-rim)<.001f && new Vector2(p.X,p.Z).DistanceTo(from)<r*1.025f).ToArray();
            // Need an outer *and an inset* rim at distinct radii and a hollow
            // centre, not the former solid jar or the knife-edge of the shelf.
            int outer=ring.Count(p=>new Vector2(p.X,p.Z).DistanceTo(from)>.95f*r),inner=ring.Count(p=>new Vector2(p.X,p.Z).DistanceTo(from)<.88f*r);
            if(outer<12 || inner<12)throw new InvalidOperationException($"Unbuilt enamel cup at {plan.Home.Key} {outer}/{inner}");
            GD.Print(FormattableString.Invariant($"KAV2_DAILY_COOK id={plan.Home.Key} cup_inner={inner} cup_outer={outer} wet_side=ok"));
        }
    }
}
