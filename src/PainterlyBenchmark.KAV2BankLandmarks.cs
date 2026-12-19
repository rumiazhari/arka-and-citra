using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // The cadastral survey fixes these existing businesses on the first plots
    // beside the 224 m and 601 m west bridge mouths. The architecture is a
    // fictional working interpretation, not a copy of a specific real shop.
    private static bool KAV2RiceGallery(Persil h,KAV2LaneBay q)=>
        h.Key==254811 && h.Use==5 && h.Floors==2 && q.Active && q.Edge==3;
    private readonly record struct KAV2RiceOpening(float L,float R,float Sill,float Head,float Depth);
    private static KAV2RiceOpening KAV2RiceOpeningFor(KAV2LaneBay q,float top)
    {
        // Within the lower canopy's already certified plan outline.
        return new(Max(q.EL+.10f,-q.Half+.16f),Min(q.ER-.10f,q.Half-.16f),
            top*.5f+.36f,top-.36f,Min(.66f,q.Z-.085f));
    }
    private static void KAV2BankSideBand(Persil h,KAV2LaneBay q,float foot,float top,Action<float,float,float,float> rect)
    {
        if(!KAV2RiceGallery(h,q)){KAV2SideBand(q,foot,top,rect);return;}
        var b=KAV2RiceOpeningFor(q,top);
        KAV2SideBand(q,foot,b.Sill,rect);rect(-q.Half,b.L,b.Sill,b.Head);
        rect(b.R,q.Half,b.Sill,b.Head);rect(-q.Half,q.Half,b.Head,top);
    }
    private static void KAV2BuildRiceGallery(Persil h,KAV2LaneBay q,float baseY,float top,bool detail,
        Joinery frame,Joinery sheet,Joinery inner)
    {
        if(!KAV2RiceGallery(h,q))return;
        var o=KAV2RiceOpeningFor(q,top-baseY);
        Vector3 P(float x,float y,float z){var a=q.At(x,z);return new(a.X,baseY+y,a.Y);}
        void Q(Joinery j,Vector3 a,Vector3 b,Vector3 c,Vector3 e,string col)=>j.Shape.FlatQuad(a,b,c,e,new Color(col));
        void Face(Joinery j,float l,float r,float y,float t,float z,string col)=>Q(j,P(l,y,z),P(r,y,z),P(r,t,z),P(l,t,z),col);
        void Side(Joinery j,float x,float y,float t,float d,float e,string col)=>Q(j,P(x,y,d),P(x,y,e),P(x,t,e),P(x,t,d),col);
        float l=o.L,r=o.R,b=o.Sill,t=o.Head,d=o.Depth,width=r-l;
        // A dry, raised timber store behind the bridge-side vent. Deep reveal,
        // lower lapped panels and operable upper louvers advertise storage;
        // actual doorway and slabs remain in the building, never the walkway.
        const string teak="#8b6747",board="#ab8961",lip="#a38a64";
        Face(frame,l,r,b,t,-.17f,"#4f4a3b");
        foreach(float x in new[]{l,r})Side(frame,x,b,t,-.17f,d,x==l?teak:board);
        Q(frame,P(l,b,-.17f),P(r,b,-.17f),P(r,b,d),P(l,b,d),board);
        Q(frame,P(l,t,-.17f),P(r,t,-.17f),P(r,t,d),P(l,t,d),teak);
        Face(frame,l,r,b-.10f,b+.065f,d,teak);
        Face(frame,l,r,t-.14f,t+.045f,d,teak);
        int bays=3;
        for(int k=0;k<bays;k++){
            float a=l+width*k/bays,e=l+width*(k+1)/bays,m=(a+e)*.5f;
            Face(frame,a+.019f,e-.019f,b+.06f,b+.45f,d-.024f,k%2==0?"#b39a72":"#9d825c");
            Face(frame,a-.034f,a+.034f,b,t,d+.014f,teak);
            if(k==1){
                // A woven lifting blind rests slightly folded above its sill,
                // open enough to show the covered stack *inside* this store.
                float h0=t-.48f;
                Face(frame,a+.035f,e-.035f,h0,t-.143f,d-.035f,"#9e8c5e");
                if(detail){
                    for(int j=0;j<4;j++)Face(frame,a+.042f,e-.042f,h0+.03f+j*.071f,h0+.044f+j*.071f,d-.027f,lip);
                    for(int j=0;j<2;j++){
                        float c=m+(j-.5f)*width*.115f;
                        float rad=Min(.198f,width*.087f);
                        // Closed bag stack, supported at floor level inside
                        // the cabinets, distinct from stock at the public stall.
                        for(int a0=0;a0<=j;a0++)inner.Beam(P(c-rad*.48f,b+.125f+a0*.129f,.105f),
                            P(c+rad*.48f,b+.125f+a0*.129f,.105f),rad*.71f,"#baaa86",7);
                    }
                }
            }else{
                int slats=detail?6:4;
                for(int j=0;j<slats;j++){
                    float y=b+.50f+(t-.20f-b-.5f)*j/slats;
                    Q(frame,P(a+.034f,y,d+.012f),P(e-.036f,y,d+.012f),
                        P(e-.036f,y+.100f,d-.100f),P(a+.034f,y+.100f,d-.100f),j%2==0?lip:board);
                }
            }
        }
        Face(frame,r-.024f,r+.026f,b,t,d+.014f,teak);
        const float fall=.18f;
        Q(sheet,P(l-.045f,t+.14f,-.018f),P(r+.045f,t+.14f,-.018f),
            P(r+.045f,t+.14f-fall,d+.059f),P(l-.045f,t+.14f-fall,d+.059f),"#7d9284");
        Face(sheet,l-.045f,r+.045f,t-.105f,t+.14f-fall,d+.059f,"#6f8374");
        foreach(float x in new[]{l+.12f,(l+r)/2,r-.12f})
            frame.Beam(P(x,b-.58f,.03f),P(x,b-.104f,d-.025f),.054f,"#6d5942",5);
    }

    private readonly record struct KAV2DryingVent(KAV2Wing W,float L,float R,float A,float B,float Rail)
    {
        public bool Present=>R>L+1 && B>A+.8f;
        public Vector2 At(float x,float z)=>W.At(x,z);
        public float Top(float x)=>Rail+.17f-.29f*(x-L)/(R-L);
        public Vector2[] Ring(float l,float r,float a,float b)=>[At(l,a),At(r,a),At(r,b),At(l,b)];
        // Disjoint surface strips completely cover the real core roof apart
        // from the opening under the new monitor. No hidden roof through it.
        public IEnumerable<Vector2[]> Tiles(){
            float l=-W.Width*.5f,r=W.Width*.5f;
            return [Ring(l,r,0,A),Ring(l,r,B,W.Core),Ring(l,L,A,B),Ring(R,r,A,B)];
        }
    }
    private static KAV2DryingVent KAV2LandingVent(Persil h,KAV2RoofSpine s)
    {
        if(h.Key!=547145 || h.Use!=6 || h.Floors!=1 || !s.Wing.Active)return default;
        var w=s.Wing;float l=-w.Width/2+.285f,r=w.Width/2-.37f,a=.32f,b=Min(w.Core-.33f,2.71f);
        float highest=0;
        foreach(var (x,z) in new[]{(l,a),(r,a),(r,b),(l,b)})highest=Max(highest,s.CoreY(w.At(x,z)));
        // A gable ridge can cross in the middle rather than at a roof corner.
        float off=s.Offset(w.At(0,a)),fine=s.Offset(w.At(0,b));
        if(off*fine<0)highest=Max(highest,s.CoreY(w.At(0,Mathf.Lerp(a,b,off/(off-fine)))));
        return new(w,l,r,a,b,highest+.98f);
    }
    private static void KAV2BuildDryingMonitor(KAV2DryingVent v,KAV2RoofSpine sp,float top,
        bool detail,Joinery metal,Joinery trim)
    {
        if(!v.Present)return;
        Vector3 P(float x,float y,float z){var p=v.At(x,z);return new(p.X,top+y,p.Y);}
        void Q(Joinery j,Vector3 a,Vector3 b,Vector3 c,Vector3 d,string tint)=>j.Shape.FlatQuad(a,b,c,d,new(tint));
        float l=v.L,r=v.R,a=v.A,b=v.B;
        const string girder="#5b706a",sheet="#8fa4a0",inset="#647a76";
        void PanelLine(float x,float z,float nx,float nz){
            var p=v.At(x,z);var n=v.At(nx,nz);
            float y=sp.CoreY(p),yy=sp.CoreY(n),t=v.Top(x),tt=v.Top(nx);
            Q(metal,P(x,y,z),P(nx,yy,nz),P(nx,yy+.16f,nz),P(x,y+.16f,z),inset);
            Q(trim,P(x,t-.10f,z),P(nx,tt-.10f,nz),P(nx,tt,nz),P(x,t,z),girder);
        }
        void Line(float x,float z,float nx,float nz){
            float s=sp.Offset(v.At(x,z)),t=sp.Offset(v.At(nx,nz));
            if(s*t<0){
                float f=s/(s-t);float xx=Mathf.Lerp(x,nx,f),zz=Mathf.Lerp(z,nz,f);
                PanelLine(x,z,xx,zz);PanelLine(xx,zz,nx,nz);
            }else PanelLine(x,z,nx,nz);
            int count=detail?Math.Clamp((int)Ceiling(v.At(x,z).DistanceTo(v.At(nx,nz))/.48f),2,8):3;
            for(int k=0;k<count;k++){
                float f=(float)k/count,xx=Mathf.Lerp(x,nx,f),zz=Mathf.Lerp(z,nz,f);
                float roof=sp.CoreY(v.At(xx,zz));
                trim.Beam(P(xx,roof,zz),P(xx,v.Top(xx),zz),.043f,girder,4);
            }
        }
        Line(l,a,r,a);Line(r,a,r,b);Line(r,b,l,b);Line(l,b,l,a);
        // Deep parallel louvers on the high, water-facing side. Open slits
        // between them admit diffuse light, instead of a coloured rectangle.
        float side=v.Top(l);
        for(int k=0;k<4;k++){
            float y=side-.21f-k*.155f;
            Q(metal,P(l+.046f,y,a),P(l+.046f,y,b),P(l-.033f,y-.085f,b),P(l-.033f,y-.085f,a),k%2==0?sheet:"#96a9a5");
        }
        // On the other three faces a breathable screen, no extra habitable
        // storey invented. Fibrous slats anchored at both rails.
        foreach(float z in new[]{a,b})for(int i=1;i<8;i++){
            float x=Mathf.Lerp(l,r,(float)i/8),bottom=sp.CoreY(v.At(x,z))+.13f;
            Q(trim,P(x-.041f,bottom,z),P(x+.041f,bottom,z),P(x+.041f,v.Top(x)-.09f,z),P(x-.041f,v.Top(x)-.09f,z),inset);
        }
        float roofL=l-.135f,roofR=r+.13f,roofA=a-.11f,roofB=b+.11f;
        int pans=detail?8:4;
        for(int j=0;j<pans;j++){
            float z=Mathf.Lerp(roofA,roofB,(float)j/pans),n=Mathf.Lerp(roofA,roofB,(float)(j+1)/pans);
            Q(metal,P(roofL,v.Top(roofL)+.032f,z),P(roofR,v.Top(roofR)+.032f,z),
                P(roofR,v.Top(roofR)+.032f,n),P(roofL,v.Top(roofL)+.032f,n),j==2?"#b5c5bb":j%2==0?sheet:"#889c98");
            if(detail && j>0)metal.Beam(P(roofL,v.Top(roofL)+.045f,z),P(roofR,v.Top(roofR)+.045f,z),.016f,sheet,5);
        }
        foreach(float x in new[]{roofL,roofR})
            Q(metal,P(x,v.Top(x)-.033f,roofA),P(x,v.Top(x)-.033f,roofB),P(x,v.Top(x)+.032f,roofB),P(x,v.Top(x)+.032f,roofA),sheet);
    }

    private static float KAV2Area2(Vector2[] v){
        float area=0;for(int i=1;i<v.Length-1;i++)area+=(v[i]-v[0]).Cross(v[i+1]-v[0]);return Abs(area*.5f);
    }
    private void KAV2CheckBankLandmarks()
    {
        var rice=parcels.Find(h=>h.Key==254811)!;var laundry=parcels.Find(h=>h.Key==547145)!;
        var q=KAV2SideBaysFor(rice)[3];var wetSide=KAV2SideBaysFor(laundry)[5];
        if(!KAV2RiceGallery(rice,q) || !wetSide.Active || rice.Door.DistanceTo(new(Kali(224)-25,224))>13 ||
            laundry.Door.DistanceTo(new(Kali(601)-25,601))>13)
            throw new InvalidOperationException("KAV2 toko tepi salah persil/penyeberangan");
        float roof=2*(2.79f+(rice.Key%8)*.067f),area=0;
        var b=KAV2RiceOpeningFor(q,roof);
        KAV2BankSideBand(rice,q,-.22f,roof,(l,r,y,t)=>area+=(r-l)*(t-y));
        float missing=(b.R-b.L)*(b.Head-b.Sill),err=Abs(area-(q.Half*2*(roof+.22f)-(q.R-q.L)*(q.Head-q.Sill)-missing));
        if(err>.0002f || b.Depth<.24f || missing<3.0f)throw new InvalidOperationException("KAV2 lubang loteng toko beras tidak benar");
        var s=KAV2RoofOf(laundry);var v=KAV2LandingVent(laundry,s);
        float cut=(v.R-v.L)*(v.B-v.A),tiles=0;
        if(!v.Present || cut<3.2f)throw new InvalidOperationException("KAV2 bubung cuci tak terbuka");
        foreach(var ring in v.Tiles())tiles+=KAV2Area2(ring);
        if(Abs(tiles+cut-KAV2Area2(s.Wing.CoreRing()))>.008f)
            throw new InvalidOperationException("KAV2 genteng menimpa lubang ventilasi");
        Vector2 center=v.At((v.L+v.R)*.5f,(v.A+v.B)*.5f);
        int shapes=0;
        foreach(bool high in new[]{false,true}){
            var frame=new Joinery();KAV2BuildRiceGallery(rice,q,0,roof,high,frame,frame,frame);
            using var mesh=frame.Shape.Finish();var box=mesh.GetAabb();
            if(box.Position.Y<roof*.5f-.25f || box.End.Y>roof || box.Size.Y<2f)
                throw new InvalidOperationException("KAV2 tinggi galeri beras salah");
            var monitor=new Joinery();KAV2BuildDryingMonitor(v,s,0,high,monitor,monitor);
            using var roofMesh=monitor.Shape.Finish();var ventBox=roofMesh.GetAabb();
            if(ventBox.End.Y<s.CoreY(center)+.86f || ventBox.Size.Y<.95f)
                throw new InvalidOperationException("KAV2 loteng kering tidak terangkat dari atap");
            shapes+=2;
        }
        // Independent check against *actual* post-build roof triangles, not
        // just the plan's dimensions. The old roof may not still span the hole.
        var surface=new Joinery();var vent=new Joinery();var wall=new Joinery();
        KotaRoof(laundry,s,surface,vent,wall,0,"#8f8e82","#b0ac93");
        using var shell=surface.Shape.Finish();using var arr=shell.SurfaceGetArrays(0);
        var vertex=arr[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
        for(int i=0;i<vertex.Length;i+=3){
            var a=new Vector2(vertex[i].X,vertex[i].Z);var e=new Vector2(vertex[i+1].X,vertex[i+1].Z);
            var c=new Vector2(vertex[i+2].X,vertex[i+2].Z);
            if(Abs((e-a).Cross(c-a))<.0001f)continue;
            float u=(e-a).Cross(center-a),w0=(c-e).Cross(center-e),v0=(a-c).Cross(center-c);
            if((u>=0 && w0>=0 && v0>=0)||(u<=0 && w0<=0 && v0<=0))throw new InvalidOperationException("KAV2 lembar lama masih menutup bubung cuci");
        }
        GD.Print(FormattableString.Invariant($"KAV2_JEMBATAN gudang_beras={rice.Key} pengering={laundry.Key} bukaan_atas_m2={missing:F2} bukaan_atap_m2={cut:F2} bentuk_teruji={shapes} rute_lama=tetap"));
    }
}
