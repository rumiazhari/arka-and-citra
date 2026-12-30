using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Four-wheelers at their catalogue size. A body is one curved skin: plan,
// belt line, bonnet and roof are curves, wheel arches and windows are holes,
// so the cabin, its benches and whoever sits there are seen from the street.
//   angkot, pikap  Suzuki Carry 1.5: 3.72 x 1.58 x 1.83 m, wheelbase 1.97, turning circle 4.2 m
//   minibus        Toyota Avanza:    4.12 x 1.63 x 1.70 m, wheelbase 2.66
public partial class PainterlyBenchmark
{
    private sealed class Kursi(Vector3 di,float yaw){public readonly Vector3 Di=di;public readonly float Yaw=yaw;public Figure? F;public Passer? P;public float U=1;public int Gerak;}
    private sealed partial class Kendaraan{
        public Node3D? Rangka,PintuKiri;public readonly List<Kursi> Bangku=new();public Vector3 PintuTamu;public float Lantai,BukaKiri;
        public Node3D? LampuRem,LampuMundur;public Node3D?[] LampuSein=new Node3D?[2];
    }
    private StandardMaterial3D? mbKaca;private readonly Dictionary<string,StandardMaterial3D> mbLampu=new();
    private StandardMaterial3D MbNyala(string warna){if(!mbLampu.TryGetValue(warna,out var m))mbLampu[warna]=m=new(){AlbedoColor=new(warna),EmissionEnabled=true,Emission=new(warna),EmissionEnergyMultiplier=1.9f};return m;}
    private MeshInstance3D MbPasang(Joinery j,Node3D parent,Material mat,float jauh=45){
        using var mesh=j.Shape.Finish();var m=new MeshInstance3D{Mesh=mesh,MaterialOverride=mat,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=jauh};parent.AddChild(m);return m;
    }
    private sealed record MbGaris((float Z,float Y)[] T){
        public float Di(float z){if(z<=T[0].Z)return T[0].Y;for(int i=1;i<T.Length;i++)if(z<=T[i].Z){float u=(z-T[i-1].Z)/(T[i].Z-T[i-1].Z);return Mathf.Lerp(T[i-1].Y,T[i].Y,u);}return T[^1].Y;}
    }

    private Kendaraan Mobil(Roda jenis,int id){
        bool carry=jenis!=Roda.Minibus,pikap=jenis==Roda.Pikap,angkot=jenis==Roda.Angkot;
        var root=Group(jenis.ToString()+id,Vector3.Zero);var rangka=Group("Rangka",Vector3.Zero,root);
        var body=new Joinery();var dark=new Joinery();var trim=new Joinery();var kaca=new Joinery();var kain=new Joinery();var krom=new Joinery();
        string dye=angkot?(id%2==0?"#2f7fb8":"#b3261d"):pikap?"#2a3038":Pilih(["#b9b8b2","#33363b","#7a1d1d","#8f9a9c"],id,531);var c=new Color(dye);var gelap=new Color("#1b1b1c");
        float hw=carry?.79f:.815f,z0=carry?-1.92f:-2.07f,z1=carry?1.80f:2.05f,rr=.285f,zf=carry?1.10f:1.30f,zr=carry?-.87f:-1.355f,ambang=carry?.33f:.27f,atap=carry?1.80f:1.66f;
        float cowl=carry?1.50f:1.02f,kabinBelakang=pikap?.02f:z0+.03f,sudut=carry?.17f:.27f;
        var sabuk=new MbGaris(carry?[(z0,1.03f),(1.50f,1.03f),(1.66f,.98f),(1.76f,.90f),(1.80f,.82f)]:[(z0,1.02f),(-1.4f,1.00f),(1.02f,.97f),(1.45f,.93f),(1.80f,.86f),(1.98f,.77f),(2.05f,.68f)]);
        float Lebar(float z){float a=Max(0,z-(z1-sudut))/sudut,b=Max(0,(z0+sudut*.7f)-z)/(sudut*.7f);float u=Min(1,Max(a,b));return hw-sudut*(1-Sqrt(Max(0,1-u*u)));}
        float Bawah(float z){float y=ambang;foreach(float w in new[]{zf,zr}){float d=z-w,r=rr+.075f;if(Abs(d)<r)y=Max(y,rr+Sqrt(r*r-d*d));}return y;}
        // Fuller at mid height, tucked in at the sill.
        float Isi(float t)=>.945f+.055f*Sin(PI*Min(1,.12f+t*.62f)/1.0f)*1.0f+(t>.72f?-.012f*(t-.72f)/.28f:0);
        Vector3 Kulit(float z,float t,int s,float luar=0){float lo=Bawah(z),hi=sabuk.Di(z);return new(s*(Lebar(z)*Isi((Mathf.Lerp(lo,hi,t)-ambang)/(hi-ambang))+luar),Mathf.Lerp(lo,hi,t),z);}
        var potong=new SortedSet<float>();void Bagi(float a,float b,float langkah){int n=Math.Max(1,(int)Round((b-a)/langkah));for(int i=0;i<=n;i++)potong.Add(MathF.Round(a+(b-a)*i/n,3));}
        foreach(float w in new[]{zf,zr})for(int i=0;i<=10;i++)potong.Add(MathF.Round(w-(rr+.075f)*Cos(PI*i/10),3));
        Bagi(z0,z1,.16f);for(int i=1;i<5;i++){potong.Add(MathF.Round(z1-sudut*(1-Sin(PI/2*i/5)),3));potong.Add(MathF.Round(z0+sudut*.7f*(1-Sin(PI/2*i/5)),3));}
        // doors: [rear edge, front edge]; the driver sits on the right (-x)
        float d0=carry?.14f:-.40f,d1=carry?1.36f:.88f,g0=-.80f,g1=.02f;foreach(float z in new[]{d0,d1,g0,g1,kabinBelakang})potong.Add(z);
        var zs=potong.Where(z=>z>=z0&&z<=z1).ToArray();
        bool Lubang(float z,int s)=>z>d0&&z<d1||angkot&&s>0&&z>g0&&z<g1;
        void Sisi(Joinery j,int s,Func<float,bool> pakai,float luar,Color w,Color dalam){
            for(int i=1;i<zs.Length;i++){float a=zs[i-1],b=zs[i];if(b-a<.002f||!pakai((a+b)*.5f))continue;
                for(int k=0;k<6;k++){float t=k/6f,u=(k+1)/6f;j.Shape.Quad(Kulit(a,t,s,luar),Kulit(b,t,s,luar),Kulit(b,u,s,luar),Kulit(a,u,s,luar),k==0&&jenis!=Roda.Minibus?w.Darkened(.18f):w);}
                if(a<d1+.3f)j.Shape.FlatQuad(Kulit(a,0,s,luar-.05f),Kulit(b,0,s,luar-.05f),Kulit(b,1,s,luar-.05f),Kulit(a,1,s,luar-.05f),dalam);} // door cards inside
        }
        float kulitBelakang=pikap?kabinBelakang:z0;
        foreach(int s in new[]{-1,1}){
            Sisi(body,s,z=>z>kulitBelakang&&!Lubang(z,s),0,c,new("#4a4843"));
            // arches: a dark barrel inside each wheel opening
            foreach(float w in new[]{zf,zr}){if(pikap&&w==zr)continue;for(int i=0;i<10;i++){Vector3 A(float a,float x)=>new(s*x,rr+(rr+.072f)*Sin(a),w-(rr+.072f)*Cos(a));float p=PI*i/10,q=PI*(i+1)/10;if(A(p,1).Y<ambang||A(q,1).Y<ambang)continue;dark.Shape.FlatQuad(A(p,hw*.96f),A(q,hw*.96f),A(q,hw-.27f),A(p,hw-.27f),gelap);}}
        }
        // Bonnet, nose and tail caps.
        for(int i=1;i<zs.Length;i++){float a=zs[i-1],b=zs[i];if((a+b)*.5f<cowl)continue;for(int k=0;k<8;k++){Vector3 H(float z,int m){float u=m/4f-1;var q=Kulit(z,1,1);return new(q.X*u,q.Y+.035f*(1-u*u),z);}body.Shape.Quad(H(a,k),H(b,k),H(b,k+1),H(a,k+1),c);}}
        void Tutup(float z,int arah,float naik){for(int k=0;k<6;k++)for(int m=0;m<8;m++){Vector3 P(int r,int e){float u=e/4f-1,t=r/6f;var q=Kulit(z,t,1);return new(q.X*u,q.Y+(r==6?.035f*(1-u*u):0),z+arah*(naik*(1-u*u)*Sin(PI*(.18f+.82f*t))));}body.Shape.Quad(P(k,m),P(k,m+1),P(k+1,m+1),P(k+1,m),c);}}
        Tutup(z1,1,carry?.03f:.05f);if(!pikap)Tutup(z0,-1,.02f);
        // Greenhouse: pillars lean in and back, panes sit between them.
        float ay=atap-.05f,x1=hw*.985f,x2=hw*(carry?.90f:.80f);float rz0=pikap?.06f:carry?z0+.10f:-1.80f,rz1=carry?1.08f:.30f;
        Vector3 G(float zb,float zt,float t,int s,float luar=0){float z=Mathf.Lerp(zb,zt,t);float w=Min(Mathf.Lerp(x1,x2,t),Lebar(Min(z,cowl))*Mathf.Lerp(.985f,x2/hw,t));return new(s*(w+luar),Mathf.Lerp(sabuk.Di(zb),ay,t),z);}
        // (bottom z, top z, what follows: 0 pillar, 1 pane, 2 open)
        (float B,float T,int I)[] tiang=jenis switch{
            Roda.Angkot=>[(z0+.02f,rz0,0),(z0+.14f,rz0+.10f,1),(-.86f,-.86f,0),(-.80f,-.80f,1),(.02f,.02f,0),(.14f,.14f,0),(.20f,.20f,1),(1.36f,1.02f,0),(cowl,rz1,9)],
            Roda.Pikap=>[(kabinBelakang,rz0,0),(.14f,.14f,0),(.20f,.20f,1),(1.36f,1.02f,0),(cowl,rz1,9)],
            _=>[(z0+.05f,rz0,0),(-1.86f,-1.68f,1),(-1.42f,-1.38f,0),(-1.35f,-1.31f,1),(-.52f,-.52f,0),(-.40f,-.40f,0),(-.34f,-.34f,1),(.80f,.18f,0),(cowl,rz1,9)]};
        foreach(int s in new[]{-1,1})for(int i=0;i+1<tiang.Length;i++){
            var a=tiang[i];var b=tiang[i+1];float mid=(a.B+b.B)*.5f;bool pintuDepan=mid>d0&&mid<d1&&a.I==1,geser=angkot&&s>0&&mid>g0&&mid<g1;
            var c0=G(a.B,a.T,0,s);var c1=G(b.B,b.T,0,s);var c2=G(b.B,b.T,1,s);var c3=G(a.B,a.T,1,s);
            if(geser)continue;
            if(a.I==0){body.Shape.Quad(c0,c1,c2,c3,c);body.Shape.FlatQuad(G(a.B,a.T,0,s,-.03f),G(b.B,b.T,0,s,-.03f),G(b.B,b.T,1,s,-.03f),G(a.B,a.T,1,s,-.03f),new("#5a5750"));continue;}
            // slim body frame round the pane; the driver's window is wound down
            Vector3 L(float u,float t)=>c0.Lerp(c1,u).Lerp(c3.Lerp(c2,u),t);const float e=.045f;
            foreach(var (u0,u1,t0,t1) in new[]{(0f,1f,0f,e),(0f,1f,1-e*1.6f,1f)})body.Shape.Quad(L(u0,t0),L(u1,t0),L(u1,t1),L(u0,t1),c);
            foreach(var t in new[]{e,1-e*1.6f})dark.Beam(L(.01f,t),L(.99f,t),.008f,"#141414",4);foreach(var u in new[]{.005f,.995f})dark.Beam(L(u,e),L(u,1-e*1.6f),.010f,"#141414",4);
            float turun=pintuDepan?.36f:angkot?.98f:.98f;kaca.Shape.FlatQuad(L(.01f,e),L(.99f,e),L(.99f,turun),L(.01f,turun),Colors.White);
            if(angkot&&!pintuDepan)dark.Beam(L(.5f,e),L(.5f,1-e*1.6f),.010f,"#20201f",4); // sliding halves
        }
        // Roof: crowned, with a rolled edge and a gutter.
        {int n=12,m=8;float r0=rz0-.02f,r1=rz1+.02f;Vector3 A(int i,int k){float z=Mathf.Lerp(r0,r1,i/(float)n),u=k/4f-1,uj=Min(1,Min(i,n-i)/2f);float w=x2+.004f;return new(w*u,ay+(atap-ay)*(.25f+.75f*uj)*Pow(Max(0,1-Pow(Abs(u),3.2f)),.55f),z);}
            for(int i=0;i<n;i++)for(int k=0;k<m;k++){body.Shape.Quad(A(i,k),A(i+1,k),A(i+1,k+1),A(i,k+1),angkot?c.Lightened(.10f):c);}
            dark.Shape.FlatQuad(new(-x2,ay-.012f,r0),new(x2,ay-.012f,r0),new(x2,ay-.012f,r1),new(-x2,ay-.012f,r1),new("#b5ad9c")); // headlining
            if(carry)foreach(int s in new[]{-1,1})body.Beam(new(s*(x2+.012f),ay+.004f,r0),new(s*(x2+.012f),ay+.004f,r1),.012f,dye,4);}
        void Kacamuka(float zb,float yb,float zt,float yt,float wb,float wt,float cembung){
            const int n=6;Vector3 P(int k,float t){float u=k/(n/2f)-1;return new(u*Mathf.Lerp(wb,wt,t),Mathf.Lerp(yb,yt,t),Mathf.Lerp(zb,zt,t)+cembung*(1-u*u));}
            for(int k=0;k<n;k++)kaca.Shape.Quad(P(k,.04f),P(k+1,.04f),P(k+1,.95f),P(k,.95f),Colors.White);
            for(int k=0;k<n;k++){dark.Beam(P(k,.03f),P(k+1,.03f),.012f,"#141414",4);dark.Beam(P(k,.96f),P(k+1,.96f),.012f,"#141414",4);body.Shape.Quad(P(k,.96f),P(k+1,.96f),P(k+1,1.03f),P(k,1.03f),c);}
        }
        Kacamuka(cowl+.01f,sabuk.Di(cowl)+.03f,rz1,ay,x1*.965f,x2*.975f,carry?.05f:.07f);
        foreach(int s in new[]{-1,1}){var a=new Vector3(s*.10f-.18f,sabuk.Di(cowl)+.055f,cowl+.065f);dark.Beam(a,a+new Vector3(-.34f,.16f,-.10f*(carry?.9f:1.6f)),.007f,"#111111",4);} // wipers at rest
        if(pikap){ // back wall with its little pane
            foreach(var (y0,y1) in new[]{(ambang,1.12f),(1.56f,ay)})body.Shape.FlatQuad(new(-x1*.97f,y0,kabinBelakang),new(x1*.97f,y0,kabinBelakang),new(y1>1.2f?x2:x1*.97f,y1,kabinBelakang+(y1>1.2f?.04f:0)),new(-(y1>1.2f?x2:x1*.97f),y1,kabinBelakang+(y1>1.2f?.04f:0)),c);
            foreach(int s in new[]{-1,1})body.Shape.FlatQuad(new(s*.52f,1.12f,kabinBelakang),new(s*x1*.97f,1.12f,kabinBelakang),new(s*x2,1.56f,kabinBelakang+.03f),new(s*.52f,1.56f,kabinBelakang+.03f),c);kaca.Shape.FlatQuad(new(-.52f,1.12f,kabinBelakang),new(.52f,1.12f,kabinBelakang),new(.52f,1.56f,kabinBelakang+.03f),new(-.52f,1.56f,kabinBelakang+.03f),Colors.White);
        }else Kacamuka(z0-.005f,carry?1.09f:1.08f,rz0-.03f,ay-.02f,x1*.86f,x2*.92f,-.03f);
        // Floor, chassis and seats.
        float lantai=carry?.46f:.36f,kursi=carry?.52f:.02f,dudukan=carry?.66f:.58f;
        dark.Plank(0,lantai-.04f,(kulitBelakang+cowl)*.5f,hw*1.86f,.05f,cowl-kulitBelakang-.06f,"#4d4a45");dark.Plank(0,ambang+.02f,0,hw*.9f,.12f,z1-z0-.5f,"#191919");
        dark.Plank(0,sabuk.Di(cowl)-.10f,cowl-.16f,hw*1.84f,.17f,.30f,"#2b2a29");dark.Plank(-.36f,sabuk.Di(cowl)+.02f,cowl-.22f,.30f,.08f,.14f,"#1a1a1a"); // dashboard, dials
        void Jok(float x,float y,float z,float w,string warna){kain.Plank(x,y-.07f,z+.04f,w,.13f,.46f,warna);kain.Plank(x,y+.24f,z-.22f,w,.52f,.11f,warna);kain.Plank(x,y+.58f,z-.23f,w*.5f,.15f,.09f,warna);dark.Plank(x,(y-.14f+lantai)*.5f,z+.02f,w*.8f,Max(.04f,y-.14f-lantai),.38f,"#232220");}
        string jok=angkot?"#7b2f2b":pikap?"#4b4a47":"#8d8371";Jok(-.36f,dudukan,kursi,.46f,jok);Jok(.36f,dudukan,kursi,.46f,jok);
        if(!carry){Jok(-.36f,dudukan+.02f,-.86f,.48f,jok);Jok(.36f,dudukan+.02f,-.86f,.48f,jok);Jok(0,dudukan+.05f,-1.52f,1.0f,jok);}
        if(angkot){foreach(int s in new[]{-1,1}){float a=-1.72f,b=s>0?-.86f:-.02f;kain.Plank(s*.52f,.80f,(a+b)*.5f,.38f,.11f,b-a,jok);kain.Plank(s*.715f,1.02f,(a+b)*.5f,.05f,.26f,b-a,jok);dark.Plank(s*.56f,.61f,(a+b)*.5f,.24f,.28f,b-a-.04f,"#33312e");}
            krom.Beam(new(-.02f,ay-.09f,-1.7f),new(-.02f,ay-.09f,.0f),.014f,"#c2c0b8",6); // grab rail
            dark.Plank(.70f,ambang+.02f,(g0+g1)*.5f,.26f,.05f,g1-g0-.04f,"#3a3937"); // step
            // The sliding door rides open along the flank, as it always does.
            Sisi(body,1,z=>z>-1.62f&&z<-.80f,.045f,c,new("#4a4843"));for(int i=0;i<1;i++){var p=G(-1.62f,-1.62f,0,1,.045f);var q=G(-.80f,-.80f,0,1,.045f);var r=G(-.80f,-.80f,1,1,.045f);var t=G(-1.62f,-1.62f,1,1,.045f);foreach(var (a,b) in new[]{(p,t),(q,r),(t,r)})body.Beam(a,b,.022f,dye,4);kaca.Shape.FlatQuad(p,q,r,t,Colors.White);}
            krom.Plank(.845f,.80f,-.86f,.03f,.03f,.14f,"#2a2a2a");krom.Beam(new(.80f,.93f,-1.75f),new(.80f,.93f,.02f),.010f,"#5d5b56",4);}
        if(pikap){ // load bed
            dark.Plank(0,.70f,(z0+kabinBelakang)*.5f,hw*1.96f,.06f,kabinBelakang-z0-.04f,"#35332f");foreach(int s in new[]{-1,1}){body.Plank(s*(hw-.02f),.90f,(z0+kabinBelakang)*.5f-.01f,.035f,.36f,kabinBelakang-z0-.08f,dye);for(int i=0;i<4;i++)body.Plank(s*(hw+.002f),.90f,z0+.25f+i*.46f,.022f,.34f,.05f,dye);dark.Plank(s*(hw-.10f),.60f,zr,.22f,.03f,.74f,"#1a1a1a");foreach(int e in new[]{-1,1})dark.Plank(s*(hw-.10f),.50f,zr+e*.38f,.22f,.20f,.02f,"#1a1a1a");}
            body.Plank(0,.90f,z0+.02f,hw*1.96f,.36f,.035f,dye);dark.Plank(0,.52f,(z0+kabinBelakang)*.5f,.62f,.14f,kabinBelakang-z0,"#1f1e1d");
            for(int i=0;i<7;i++){float x=-.46f+.46f*(i%3),z=-1.42f+.50f*(i/3);trim.Plank(x,.95f+.09f*(i%2),z,.42f,.40f+.12f*(i%2),.46f,Pilih(["#a98452","#c7b995","#35659a","#8b5a36","#d5cfbd"],id*9+i,532));}}
        // Seams, handles, rubbing strip, sills.
        foreach(int s in new[]{-1,1}){
            foreach(float z in jenis==Roda.Minibus?new[]{d0,d1,-1.42f}:pikap?[d0,d1]:s<0?[d0,d1]:[d0,d1])for(int k=0;k<6;k++)dark.Beam(Kulit(z,k/6f,s,.002f),Kulit(z,(k+1)/6f,s,.002f),.0055f,"#111111",4);
            krom.Plank(s*(hw+.012f),sabuk.Di(d0)-.12f,d0+.13f,.028f,.028f,.13f,carry?"#1f1f1f":"#c9c7bf");if(!carry)krom.Plank(s*(hw+.012f),sabuk.Di(-1.2f)-.12f,-1.22f,.028f,.028f,.13f,"#c9c7bf");
            for(int i=1;i<zs.Length;i++){float a=zs[i-1],b=zs[i],mz=(a+b)*.5f;if(mz<kulitBelakang||mz>z1-.05f||Bawah(mz)>.62f||angkot&&s>0&&mz>-1.62f&&mz<g1)continue;Vector3 Y(float z,float y){float t=(y-Bawah(z))/(sabuk.Di(z)-Bawah(z));return Kulit(z,Mathf.Clamp(t,0,1),s,.007f);}if(carry||mz<1.7f)dark.Shape.FlatQuad(Y(a,.60f),Y(b,.60f),Y(b,.655f),Y(a,.655f),new(carry?"#202022":dye));}
            var kaki=new Vector3(s*(hw+.005f),sabuk.Di(d1)+.05f,d1-.02f);dark.Beam(kaki,kaki+new Vector3(s*.10f,.03f,.02f),.012f,"#161616",5);dark.Plank(s*(hw+.155f),kaki.Y+.05f,d1,.15f,carry?.20f:.13f,.06f,carry?"#1b1b1b":dye);krom.Plank(s*(hw+.155f),kaki.Y+.05f,d1-.032f,.12f,carry?.17f:.10f,.006f,"#9fb0b5");
        }
        // Face and tail: bumpers, grille, lamps, plates.
        void Bemper(float z,int arah,string warna){for(int k=0;k<10;k++){Vector3 P(int m,float y,float maju){float u=m/5f-1;return new(u*(hw-.015f),y,z+arah*(maju-.17f*Pow(Abs(u),4)));}foreach(var (y0,y1,m0,m1) in new[]{(ambang-.02f,.37f,.045f,.075f),(.37f,.47f,.075f,.08f),(.47f,.52f,.08f,.03f)})dark.Shape.Quad(P(k,y0,m0),P(k+1,y0,m0),P(k+1,y1,m1),P(k,y1,m1),new(warna));}}
        Bemper(z1,1,carry?"#2b2b2c":dye);Bemper(z0,-1,carry?"#2b2b2c":dye);
        float my=carry?.70f:.585f,mz1=z1+(carry?.036f:.045f);
        dark.Plank(0,carry?.70f:.57f,mz1,carry?.72f:.80f,carry?.13f:.10f,.018f,"#141415");for(int i=0;i<3;i++)krom.Plank(0,(carry?.66f:.54f)+i*.03f,mz1+.011f,carry?.70f:.78f,.008f,.008f,"#9d9b94");krom.Plank(0,carry?.70f:.58f,mz1+.016f,.11f,.06f,.008f,"#d2d0c8");
        foreach(int s in new[]{-1,1}){
            float lx=s*(carry?.545f:.50f),lz=z1+(carry?.012f:-.004f);krom.Plank(lx,my,lz,.29f,carry?.17f:.16f,.05f,"#4c4d4e");krom.Plank(lx,my,lz+.024f,.25f,.13f,.012f,"#f3f1e4");krom.Plank(lx-s*.03f,my,lz+.031f,.09f,.09f,.006f,"#ffffff");trim.Plank(s*(hw-(carry?.075f:.105f)),my,z1-(carry?.055f:.10f),.07f,.13f,.09f,"#d98a22");
            float ty=pikap?.62f:carry?.86f:.88f;trim.Plank(s*(hw-(carry?.13f:.10f)),ty,z0+(pikap?-.01f:carry?.0f:.02f),carry?.13f:.16f,carry?.26f:.32f,.05f,"#7d1510");
        }
        BodyOf(rangka,(body,dye,FinishKind.Paint,.28f),(dark,"#1c1c1c",FinishKind.Rubber,.4f),(trim,"#c0b9a6",FinishKind.Paint,.3f),(kain,jok,FinishKind.Fabric,.3f),(krom,"#b9b7ae",FinishKind.Iron,.25f));
        mbKaca??=new StandardMaterial3D{AlbedoColor=new(.30f,.40f,.42f,.20f),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,CullMode=BaseMaterial3D.CullModeEnum.Disabled,Roughness=.08f,Metallic=.0f,MetallicSpecular=.8f};
        MbPasang(kaca,rangka,mbKaca);
        string plat=$"B {6200+(id*379+17)%800} K{(char)('A'+id%26)}{(char)('A'+id*7%26)}";
        foreach(int s in new[]{-1,1}){float z=s>0?z1+.085f:z0-.085f;var p=new Joinery();p.Plank(0,0,0,.40f,.125f,.012f,angkot?"#d9b22c":"#1b1b1b");var papan=Group("Pelat",new(0,s>0?.40f:pikap||carry?.40f:.60f,s<0&&!carry?z0-.03f:z),rangka);papan.Rotation=new(0,s>0?0:PI,0);BodyOf(papan,(p,"#d9d6c8",FinishKind.Paint,.2f));
            papan.AddChild(new Label3D{Text=plat,Position=new(0,0,.009f),PixelSize=.0014f,FontSize=56,OutlineSize=0,Modulate=new(angkot?"#17140c":"#f2f0e6"),VisibilityRangeEnd=14});}
        if(angkot){var route=Group("Trayek",new(0,1.90f,.86f),rangka);var papanT=new Joinery();papanT.Plank(0,.0f,-.03f,1.12f,.19f,.035f,"#f1ecd8");foreach(int q in new[]{-1,1})papanT.Plank(q*.4f,-.10f,-.03f,.03f,.09f,.03f,"#2a2a2a");BodyOf(route,(papanT,"#f1ecd8",FinishKind.Paint,.2f));route.AddChild(new Label3D{Text="KALI ANYAR – PASAR",PixelSize=.0021f,FontSize=48,OutlineSize=0,Modulate=new("#1a1a1a"),Position=new(0,0,-.008f),VisibilityRangeEnd=28});}
        // Lamps that work: brake, reverse, indicators front and rear.
        Node3D Lampu(string warna,params Vector3[] di){var j=new Joinery();foreach(var p in di)j.Plank(p.X,p.Y,p.Z,.105f,.085f,.012f,warna);var m=MbPasang(j,rangka,MbNyala(warna));m.Visible=false;return m;}
        float zl=z0+(pikap?-.04f:carry?-.03f:-.012f),yl=pikap?.62f:carry?.92f:.96f,xl=hw-(carry?.13f:.10f);
        var rem=Lampu("#ff2a18",new Vector3(-xl,yl,zl),new Vector3(xl,yl,zl));var mundur=Lampu("#fff4da",new Vector3(xl,yl-.17f,zl));
        Node3D Sein(int s)=>Lampu("#ff9a1c",new Vector3(s*xl,yl-.09f,zl),new Vector3(s*(hw-.10f),my,z1+(carry?.0f:-.07f)));
        // Steering wheel, hinged front doors, front wheels on pivots.
        var kemudi=Group("Kemudi",new(-.36f,dudukan+.42f,kursi+.40f),root);kemudi.RotationDegrees=new(-28,0,0);var ring=new Joinery();
        for(int i=0;i<16;i++)ring.Beam(new(.17f*Cos(i*Tau/16),.17f*Sin(i*Tau/16),0),new(.17f*Cos((i+1)*Tau/16),.17f*Sin((i+1)*Tau/16),0),.013f,"#171615",5);
        ring.Beam(new(-.17f,0,0),new(.17f,0,0),.011f,"#171615",4);ring.Beam(new(0,0,0),new(0,-.12f,.16f),.018f,"#22201e",5);BodyOf(kemudi,(ring,"#171615",FinishKind.Rubber,.3f));
        Node3D Daun(int s){
            var engsel=Kulit(d1,.5f,s);var g=Group("Pintu",new(engsel.X,0,d1),rangka);var daun=new Joinery();var karet=new Joinery();
            Sisi(daun,s,z=>z>d0&&z<d1,.001f,c,new("#54514a"));var h=tiang.First(q=>q.B>d0&&q.I==1);var n=tiang[Array.FindIndex(tiang,q=>q==h)+1];
            karet.Plank(s*(hw-.07f),sabuk.Di(d0)-.28f,(d0+d1)*.5f-.1f,.03f,.05f,.34f,"#1d1d1d"); // arm rest
            foreach(var j in new[]{daun,karet}){} // built in car space, hung from the hinge
            var isi=Group("Daun",new(-engsel.X,0,-d1),g);BodyOf(isi,(daun,dye,FinishKind.Paint,.28f),(karet,"#1d1d1d",FinishKind.Rubber,.3f));return g;}
        var pintu=Daun(-1);var pintuKiri=Daun(1);
        float jejak=hw-.105f;var poros=new[]{Group("Poros",new(-jejak,0,zf),root),Group("Poros",new(jejak,0,zf),root)};
        var sopir=Pengendara(root,Awakan(id*4,27+id*7%32,false),id%2==0?Busana.Biasa:Busana.Koko,kursi,dudukan-.04f);
        var wheels=new[]{Wheel(poros[0],new(0,rr,0),rr,.17f,false),Wheel(poros[1],new(0,rr,0),rr,.17f,false),Wheel(root,new(-jejak,rr,zr),rr,.17f,false),Wheel(root,new(jejak,rr,zr),rr,.17f,false)};
        var v=new Kendaraan(jenis,root,wheels,[sopir],3.7f,3.4f+1.4f*Acak(id,533),rr){Setengah=hw+.01f,Moncong=z1+.08f-zf,Buntut=zr-z0+.07f,Zf=zf,Zr=zr,Kemudi=kemudi,Pintu=pintu,PintuKiri=pintuKiri,Rangka=rangka,Poros=poros,Lantai=lantai,Paket=pikap?Paket(root,new(.20f,1.22f,-1.62f),0):null,
            LampuRem=rem,LampuMundur=mundur,LampuSein=[Sein(1),Sein(-1)],Pegang=[new(-.15f,.06f,0),new(.15f,.06f,0)],Pijakan=[new(-.44f,lantai,kursi+.60f),new(-.26f,lantai,kursi+.60f)],Sadel=[new(-.36f,dudukan,kursi)]};
        if(angkot){v.PintuTamu=new(1.22f,0,(g0+g1)*.5f);foreach(float z in new[]{-1.50f,-1.02f})v.Bangku.Add(new(new(.55f,.855f,z),-PI/2));foreach(float z in new[]{-1.56f,-1.10f,-.64f,-.18f})v.Bangku.Add(new(new(-.55f,.855f,z),PI/2));}
        else if(!carry){v.PintuTamu=new(1.24f,0,-.9f);v.Bangku.Add(new(new(.36f,dudukan+.02f,-.84f),0));if(id%2==1)v.Bangku.Add(new(new(-.36f,dudukan+.02f,-.84f),0));}
        for(int i=0;i<v.Bangku.Count;i++){var k=v.Bangku[i];if(angkot&&(id+i)%6==5)continue;MbIsi(v,k,id*8+i);}
        return v;
    }
    // Somebody already on their way when the vehicle comes by.
    private void MbIsi(Kendaraan v,Kursi k,int benih){
        var p=WargaLuar(64000+benih,q=>q.Umur>=13&&q.Umur<72);var f=Figure.Create(p,Kit.Everyday,Condition.Well,p.Age<17?Busana.Seragam:Busana.Biasa);f.CollisionLayer=f.CollisionMask=0;v.Root.AddChild(f);k.F=f;k.P=null;k.U=1;k.Gerak=0;LlDudukTamu(v,k,0);
    }
}
