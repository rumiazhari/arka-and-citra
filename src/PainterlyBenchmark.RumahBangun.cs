using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// The shell of a visited building: floors, two-tone painted walls, tiled wet
// rooms, doors, curtains, ceiling, lamps and what hangs on the walls.
public partial class PainterlyBenchmark
{
    private readonly record struct Gaya(string Atas,string Bawah,float Batas,Bh Bahan,float Ubin,string Lantai,Bh Alas,float Kotak,string Kusen);
    private static readonly (string atas,string bawah)[] catRumah=[
        ("#9ad2c2","#2f8577"),("#a4cde8","#3a72ab"),("#f0b0a4","#bb4f56"),("#d5dc8c","#7a963a"),("#f4d47a","#b9772a"),("#ecd3a2","#8d5230"),
        ("#cdb3de","#79559a"),("#f2b384","#b85528"),("#e9e2cd","#4a8f95"),("#a9d8a0","#3d8150"),("#f3c3cf","#a8476f"),("#e8dcc0","#9b3f33")];
    private static readonly string[] keramik=["#bba985","#b8674a","#97a79c","#b9ae96","#9c4c40","#b3936a","#839a9f","#bf9473"];
    private static Gaya GayaRuang(HousePlan plan,int f,int ruang){
        var h=plan.Home;var r=new Dadu(Benih(h.Key,f*7+ruang+1,901));string jenis=ruang<0?"":plan.Denah[f].Ruang[ruang].Jenis;
        if(h.Use==0&&ruang<0)r=new Dadu(Benih(h.Key,f/2,902));
        string kusen=new[]{"#6b3f26","#f0ead8","#3e6e63","#8a5a34","#2f5c86","#a3432f"}[Benih(h.Key,9)%6];
        string lantai=keramik[r.N(8)];
        if(jenis is "WC" or "Wudu"){string t=r.Satu("#5fb3b0","#e3e6de","#7fb2d6","#e49aa6","#8cc08a","#e8c66a");return new("#eef0e6",t,jenis=="Wudu"?1.7f:1.52f,Bh.Ubin,.20f,r.Satu("#4d7f86","#8d9aa0","#a05a4a","#6f8f6a"),Bh.Ubin,.10f,kusen);}
        if(jenis=="Dapur"){var c=catRumah[r.N(12)];return new(c.atas,r.Satu("#f0ece0","#e8d9a0","#9fd0cc","#f0b48c","#cfe0ea"),1.34f,Bh.Ubin,.15f,r.Satu("#b4674c","#d6cdb8","#8fa3a0"),Bh.Ubin,.20f,kusen);}
        if(h.Use>=14)return h.Use switch{
            16=>new("#f2efe0","#2f7d5a",1.05f,Bh.Ubin,.30f,"#a9b8a2",Bh.Ubin,.40f,"#6b4425"),17=>new("#f4e6b4","#3f7fb2",1.0f,Bh.Cat,0,"#b09a6c",Bh.Ubin,.30f,"#7a4a2a"),
            19 or 21=>new("#eaf4ec","#6fc0a4",1.12f,Bh.Ubin,.30f,"#a5bdb5",Bh.Ubin,.40f,"#dfe8e2"),14=>new("#e6d6ae","#2f6e8f",1.05f,Bh.Cat,0,"#8d8170",Bh.Ubin,.30f,"#41637a"),
            22=>new("#f6d98a","#d4683a",.95f,Bh.Cat,0,"#b0854f",Bh.Ubin,.30f,"#7a4a2a"),_=>new("#f0e7c8","#a8763e",.92f,Bh.Kayu,0,"#a8966f",Bh.Ubin,.40f,"#6b4425")};
        var w=catRumah[r.N(12)];float b=r.P(.72f)?.92f+.2f*r.U():.12f;
        bool tegel=ruang<0&&r.P(.30f);
        return new(w.atas,w.bawah,b,Bh.Cat,0,tegel?r.Satu("#a8452f","#3f6f78","#b98a3a","#5a6b4a"):lantai,tegel?Bh.Tegel:Bh.Ubin,tegel?.20f:r.Satu(.20f,.30f,.30f,.40f),kusen);
    }

    private void BangunRumah(HousePlan plan){
        var h=plan.Home;
        for(int f=plan.Tampilan.Count;f<h.Floors;f++)BangunLantai(plan,f);
        HuniLampu(plan,true);
        rbRumah=plan;rbTunda.Clear();for(int f=plan.Perabotan;f<h.Floors;f++)rbTunda.Enqueue(f);
        if(plan.Perabotan==0)RbPerabot(plan,rbTunda.Dequeue());
    }
    // A house first seen through its open door only has its ground floor.
    private void BangunLantai(HousePlan plan,int f){
        var h=plan.Home;
        if(plasterCeiling==null){plasterCeiling=KotaMaterial(new Color("#e3dbc6"),.04f,FinishKind.Paint,true);plasterCeiling.SetShaderParameter("soffit",true);}
        _=BahanRumah;
        h.Inside??=Group($"Dalam {h.Key}",new(0,plan.Base,0));
        var root=Group($"Lantai {f+1}",Vector3.Up*(plan.Rise*f),h.Inside);
        var full=Group("Utuh",Vector3.Zero,root);var low=Group("Potongan",Vector3.Zero,root);
        var stair=Group("Naik",Vector3.Zero,root);var face=Group("Daun depan",Vector3.Zero,root);
        plan.Tampilan.Add(new(root,full,low,stair,face));
        low.Visible=false;RbLantai(plan,f,root,full);RbDinding(plan,f,root,full,low,face);
        if(plan.Flight is {} steps)BuildFlight(plan,f,steps,stair,root);
        RbLampu(plan,f,root,full);
    }
    // Goods upstairs are built on the following frames.
    private HousePlan? rbRumah;private readonly Queue<int> rbTunda=new();
    private void RbSelesaikan(bool semua){while(rbRumah==visitPlan&&visitPlan!=null&&rbTunda.Count>0){RbPerabot(visitPlan,rbTunda.Dequeue());if(!semua)return;}}
    private Transform3D RbBingkai(HousePlan p)=>new(new Basis(new(p.Sejajar.X,0,p.Sejajar.Y),Vector3.Up,new(p.Masuk.X,0,p.Masuk.Y)),new(p.Pojok.X,0,p.Pojok.Y));
    private void RbPerabot(HousePlan plan,int f){
        if(f>=plan.Tampilan.Count)return;plan.Perabotan=Math.Max(plan.Perabotan,f+1);
        var isi=new Pengrajin();var tergantung=new Pengrajin();var r=new Dadu(Benih(plan.Home.Key,f,77));
        foreach(var b in plan.Levels[f]){
            if(b.Sekat||b.Pintu||b.Kind=="Orang")continue;
            var d=new Dadu(b.Benih);isi.T=new(new Basis(new(b.U.X,0,b.U.Y),Vector3.Up,new(b.D.X,0,b.D.Y)),new(b.C.X,0,b.C.Y));
            RbGambar(isi,b,ref d,plan,f);
        }
        RbHiasan(plan,f,tergantung,ref r);
        Pasang(isi,plan.Tampilan[f].Root,"Perabot");Pasang(tergantung,plan.Tampilan[f].Full,"Hiasan dinding");
    }
    private void RbLantai(HousePlan plan,int f,Node3D root,Node3D full){
        var h=plan.Home;var l=plan.Denah[f];var g=new Pengrajin{T=RbBingkai(plan)};var atas=new Joinery();
        var tris=Geometry2D.TriangulatePolygon(h.V);var utama=GayaRuang(plan,f,-1);
        for(int i=0;i<tris.Length;i+=3){
            var rim=new List<Vector2>{h.V[tris[i]],h.V[tris[i+1]],h.V[tris[i+2]]};
            if(plan.Flight is not {} s){Alas(rim);if(f==h.Floors-1)Langit(rim);continue;}
            if(f==0)Alas(rim);if(f==h.Floors-1)Langit(rim);
            // keep only what lies outside the stair shaft
            foreach(var axis in new[]{s.D,-s.D,s.U,-s.U}){
                if(rim.Count<3)break;float ext=Abs(axis.Dot(s.D))>.5f?s.L/2:s.W/2;
                var dalam=new List<Vector2>();var luar=new List<Vector2>();var prev=rim[^1];float Dist(Vector2 p)=>(p-s.C).Dot(axis)-ext;
                foreach(var q in rim){float a=Dist(prev),b=Dist(q);if((a>0)!=(b>0)){var cut=prev.Lerp(q,a/(a-b));dalam.Add(cut);luar.Add(cut);}(b>0?luar:dalam).Add(q);prev=q;}
                if(f>0)Alas(luar);if(f<h.Floors-1)Langit(luar);rim=dalam;
            }
        }
        void Alas(List<Vector2> p){g.Pola=utama.Kotak;for(int i=1;i+1<p.Count;i++){var a=plan.Lokal(p[0]);var b=plan.Lokal(p[i]);var c=plan.Lokal(p[i+1]);
            g.Segi(new(a.x,0,a.z),new(b.x,0,b.z),new(c.x,0,c.z),Vector3.Up,Pengrajin.W(utama.Lantai),utama.Alas,new(a.x,a.z),new(b.x,b.z),new(c.x,c.z));}}
        void Langit(List<Vector2> p){for(int i=1;i+1<p.Count;i++){Vector3 V(Vector2 a)=>new(a.X,plan.Rise-.065f,a.Y);if(Abs((p[i]-p[0]).Cross(p[i+1]-p[0]))>1e-6f)atas.Shape.FlatTri(V(p[0]),V(p[i]),V(p[i+1]),new("#e4dcc4"));}}
        for(int i=0;i<l.Ruang.Count;i++){
            var q=l.Ruang[i].R;var y=GayaRuang(plan,f,i);if(l.Ruang[i].Bilik)y=utama;g.Pola=y.Kotak;const float t=.006f;
            g.Bidang(new(q.X0,t,q.Z0),new(q.X1,t,q.Z0),new(q.X1,t,q.Z1),new(q.X0,t,q.Z1),Vector3.Up,Pengrajin.W(y.Lantai),y.Alas,new(q.X0,q.Z0),new(q.X1,q.Z0),new(q.X1,q.Z1),new(q.X0,q.Z1));
            if(!l.Ruang[i].Bilik){g.Pola=0;var u=l.Ruang[i].Pintu.Lubang;g.K(u.Cx,.0f,u.Cz,u.W,.022f,u.L,l.Ruang[i].Jenis=="WC"?"#6f6a62":"#8b6a48",l.Ruang[i].Jenis=="WC"?Bh.Glasir:Bh.Kayu,.004f);}
        }
        Pasang(g,root,"Ubin");
        if(atas.Shape.Triangles>0)full.AddChild(Titip(new MeshInstance3D{Name="Plafon",MaterialOverride=plasterCeiling},atas.Shape.Finish()));
    }

    private const float TinggiPotong=.42f;
    private void RbDinding(HousePlan plan,int f,Node3D root,Node3D full,Node3D low,Node3D face){
        var h=plan.Home;var l=plan.Denah[f];var bingkai=RbBingkai(plan);
        var g=new Pengrajin{T=bingkai};var p=new Pengrajin{T=bingkai};var skin=new KitRoom(this,full);
        float top=plan.Rise-.06f;
        // One face of a wall between two points, painted for the room it faces.
        void Muka(Vector2 a,Vector2 b,Vector2 nn,float y0,float y1){
            var u=(b-a).Normalized();float L=a.DistanceTo(b);if(L<.004f||y1-y0<.004f)return;
            var potong=new List<float>{0,L};
            foreach(var r in l.Ruang)foreach(var q in new[]{new Vector2(r.R.X0,r.R.Z0),new Vector2(r.R.X1,r.R.Z1)})
                foreach(float s in new[]{(q-a).Dot(u)})if(s>.01f&&s<L-.01f)potong.Add(s);
            foreach(var r in l.Ruang)foreach(var q in new[]{new Vector2(r.R.X1,r.R.Z0),new Vector2(r.R.X0,r.R.Z1)}){float s=(q-a).Dot(u);if(s>.01f&&s<L-.01f)potong.Add(s);}
            potong.Sort();
            for(int i=0;i+1<potong.Count;i++){
                float s0=potong[i],s1=potong[i+1];if(s1-s0<.004f)continue;
                var m=a+u*((s0+s1)/2)+nn*.05f;int ruang=l.Di(m.X,m.Y);if(ruang>=0&&l.Ruang[ruang].Bilik)ruang=-1;
                var c=GayaRuang(plan,f,ruang);var k=new Vector3(nn.X,0,nn.Y);
                void Pita(Pengrajin t,float lo,float hi,string warna,Bh bahan,float pola,float maju){
                    if(hi-lo<.003f)return;t.Pola=pola;Vector3 V(float s,float y)=>new Vector3(a.X+u.X*s,y,a.Y+u.Y*s)+k*maju;
                    t.Bidang(V(s0,lo),V(s1,lo),V(s1,hi),V(s0,hi),k,Pengrajin.W(warna),bahan,new(s0,lo),new(s1,lo),new(s1,hi),new(s0,hi));t.Pola=0;}
                float batas=Mathf.Clamp(c.Batas,y0,y1);
                Pita(g,y0,batas,c.Bawah,c.Bahan,c.Bahan==Bh.Cat?0:c.Ubin,0);Pita(g,batas,y1,c.Atas,Bh.Cat,0,0);
                if(c.Batas>y0+.02f&&c.Batas<y1-.02f&&c.Batas>.3f)Pita(g,c.Batas-.014f,c.Batas+.014f,c.Bahan==Bh.Ubin?"#f4f1e6":"#f3e3bd",Bh.Cat,0,.004f);
                if(y0<.01f){
                    if(c.Bahan==Bh.Cat)Pita(g,0,Min(.09f,y1),c.Alas==Bh.Tegel?"#4a2a20":"#7d6248",Bh.Glasir,0,.006f);
                    Pita(p,0,TinggiPotong,c.Bawah,c.Bahan,c.Bahan==Bh.Cat?0:c.Ubin,0);
                }
            }
        }
        // outside walls, with the real window openings
        for(int i=0;i<h.V.Length;i++){
            var a=h.V[i];var b=h.V[(i+1)%h.V.Length];var u=a.DirectionTo(b);var masuk=-u.Orthogonal();float w=a.DistanceTo(b);
            Vector2 Lk(Vector2 q){var t=plan.Lokal(q);return new(t.x,t.z);}
            var la=Lk(a+masuk*.009f);var lu=Lk(a+u)-Lk(a);var ln=Lk(a+masuk)-Lk(a);
            void Wall(float s,float e,float y0,float y1)=>Muka(la+lu*s,la+lu*e,ln,y0,Min(y1,top));
            var cuts=new V2SashCut[2];int n=V2Cuts(h,f,i,Grade(h.Door)+.078f-plan.Base,cuts,false);
            void Panel(float kiri,float kanan){
                float at=kiri;
                for(int j=0;j<n;j++){var c=cuts[j];float s=c.X-c.Half,e=c.X+c.Half;if(s<kiri-.001f||e>kanan+.001f)continue;
                    if(s>at+.001f)Wall(at,s,0,top);Wall(s,e,0,c.Sill);Wall(s,e,c.Head,top);
                    V2BuildSash(skin,c,(x,y,z)=>{var q=a+u*x+masuk*z;return new(q.X,y,q.Y);});at=e;}
                if(kanan>at+.001f)Wall(at,kanan,0,top);
            }
            if(i==0&&f==0){
                float s=(w-h.EntryWidth)/2,e=s+h.EntryWidth;Panel(0,s);Panel(e,w);Wall(s,e,2.25f,top);
                var kusen=GayaRuang(plan,0,-1).Kusen;float cx=l.W/2;
                foreach(int k in new[]{-1,1})g.K(cx+k*(h.EntryWidth/2+.03f),0,.03f,.07f,2.29f,.06f,kusen);
                g.K(cx,2.25f,.03f,h.EntryWidth+.13f,.08f,.06f,kusen);
                // The leaves' inner face, hung on the same two hinges as outside.
                float ew=h.EntryWidth,hw=ew/2;
                foreach(int k in new[]{-1,1}){
                    var sendi=plan.Dunia(cx+k*hw,0);var poros=Group("Daun "+(k<0?"kiri":"kanan"),new(sendi.X,0,sendi.Y),face);
                    var isi=Group("Isi",new(-sendi.X,0,-sendi.Y),poros);var d=new Pengrajin{T=bingkai};
                    d.K(cx+k*hw*.5f,.012f,.02f,hw-.006f,2.22f,.036f,kusen);foreach(float y in new[]{.16f,.88f,1.60f})d.K(cx+k*ew*.25f,y,.042f,ew*.34f,.56f,.016f,kusen,Bh.Kayu,.012f);
                    if(k>0)d.P(cx+ew*.05f,1.0f,.065f,"#d8b25a",Bh.Logam,(0,0),(.022f,.01f),(.022f,.035f),(0,.045f));
                    else d.K(cx-ew*.05f,1.32f,.045f,.05f,.10f,.02f,"#c9c3b2",Bh.Logam);
                    Pasang(d,isi,"Kayu");PintuDaun(h,poros,sendi,false);
                }
            }else Panel(0,w);
        }
        // partitions: both faces, the jambs and a head over each doorway
        foreach(var s in l.Sekat()){
            var q=Lantai.Tembok(s);
            if(s.Datar){Muka(new(q.X0,q.Z0),new(q.X1,q.Z0),new(0,-1),0,top);Muka(new(q.X0,q.Z1),new(q.X1,q.Z1),new(0,1),0,top);}
            else{Muka(new(q.X0,q.Z0),new(q.X0,q.Z1),new(-1,0),0,top);Muka(new(q.X1,q.Z0),new(q.X1,q.Z1),new(1,0),0,top);}
            // ends, and the cut face shown in the plan view
            foreach(int k in new[]{0,1}){
                Vector3 V(float t,float y)=>s.Datar?new(k==0?q.X0:q.X1,y,Mathf.Lerp(q.Z0,q.Z1,t)):new(Mathf.Lerp(q.X0,q.X1,t),y,k==0?q.Z0:q.Z1);
                var nn=(s.Datar?Vector3.Right:Vector3.Back)*(k*2-1);
                foreach(var (t,hi) in new[]{(g,top),(p,TinggiPotong)})t.Bidang(V(0,0),V(1,0),V(1,hi),V(0,hi),nn,Pengrajin.W("#e6dcc4"),Bh.Cat,new(0,0),new(.08f,0),new(.08f,hi),new(0,hi));
            }
            p.Bidang(new(q.X0,TinggiPotong,q.Z0),new(q.X1,TinggiPotong,q.Z0),new(q.X1,TinggiPotong,q.Z1),new(q.X0,TinggiPotong,q.Z1),Vector3.Up,Pengrajin.W("#4b2f22"),Bh.Cat,default,default,default,default);
        }
        foreach(var r in l.Ruang){
            var o=r.Pintu;var c=GayaRuang(plan,f,-1);float hw=o.G/2,kepala=r.Bilik?2.12f:2.08f;
            void Kotak(Pengrajin t,float at,float y,float w,float hh,float tebal,string warna,Bh m=Bh.Kayu){if(o.Datar)t.K(at,y,o.Di,w,hh,tebal,warna,m);else t.K(o.Di,y,at,tebal,hh,w,warna,m);}
            // wall above the opening
            var (x0,z0)=o.Sisi(-.04f);var (x1,z1)=o.Sisi(.04f);var ax=o.Datar?new Vector2(1,0):new Vector2(0,1);var nn=o.Datar?new Vector2(0,o.Arah):new Vector2(o.Arah,0);
            float buka=r.Bilik?hw+.08f:hw;
            Muka(new Vector2(x0,z0)-ax*buka,new Vector2(x0,z0)+ax*buka,-nn,kepala,top);Muka(new Vector2(x1,z1)-ax*buka,new Vector2(x1,z1)+ax*buka,nn,kepala,top);
            Kotak(g,o.C,kepala-.05f,o.G+.12f,.07f,.11f,c.Kusen);
            foreach(int k in new[]{-1,1}){Kotak(g,o.C+k*(hw+.012f),0,.055f,kepala,.11f,c.Kusen);Kotak(p,o.C+k*(hw+.012f),0,.055f,TinggiPotong+.02f,.11f,c.Kusen);}
            if(r.Jenis=="WC")for(int i=0;i<4;i++)Kotak(g,o.C,kepala+.10f+i*.06f,o.G*.8f,.022f,.10f,"#efe8d2");
            var d=new Dadu(Benih(h.Key,(int)(o.C*100),(int)(o.Di*100)));
            if(r.Bilik||o.Daun?.Tutup=="tirai"||o.Tutup=="kosong"&&d.P(.3f)){
                // rail; a sleeping alcove has its curtain drawn half back
                var (rx,rz)=o.Sisi(-.055f);Vector3 R(float s)=>o.Datar?new(o.C+s,2.0f,rz):new(rx,2.0f,o.C+s);
                g.L(.010f,"#c7a35a",Bh.Logam,R(-hw-.03f),R(hw+.03f));
                if(r.Bilik){var t0=g.T;float ww=o.G*.30f;g.T=bingkai*new Transform3D(new Basis(Vector3.Up,o.Datar?0:PI/2),R((d.P(.5f)?-1:1)*(hw-ww/2)));
                    g.Pola=d.N(24);g.G(0,0,0,ww,1.93f,RbKain(ref d),Bh.Batik,6,.030f);g.T=t0;g.Pola=0;}
            }
            if(o.Daun is {} b)RbDaun(plan,b,o,root,c.Kusen,ref d);
        }
        V2CeilingJoists(plan,f,skin);skin.Finish();
        if(f==0)KAResidentialThreshold(h,full);
        Pasang(g,full,"Dinding");Pasang(p,low,"Dinding potong");
    }
    private static readonly string[] kainRumah=["#b8372f","#1f5b8a","#d98a1f","#2e7d5b","#8c3f7a","#c95f7c","#30497d","#e0b13a","#4d9a9a","#a5502b"];
    private static string RbKain(ref Dadu d)=>kainRumah[d.N(kainRumah.Length)];
    private void RbDaun(HousePlan plan,Space b,Bukaan o,Node3D root,string kusen,ref Dadu d){
        var (x,z)=o.Sisi(0);float ujung=o.C+o.Engsel*(o.G/2);var sendi=o.Datar?new Vector2(ujung,o.Di):new Vector2(o.Di,ujung);
        var at=plan.Dunia(sendi.X,sendi.Y);var daun=new Node3D{Name="Daun "+b.Nama,Position=new(at.X,0,at.Y)};root.AddChild(daun);
        var g=new Pengrajin();float w=o.G-.012f;
        if(b.Tutup=="kayu"){
            bool wc=b.Nama=="WC";string warna=wc?d.Satu("#5a9ec4","#7fb79a","#d8d2be","#c98a8a"):kusen;
            g.K(w/2,.018f,0,w,2.0f,.034f,warna,wc?Bh.Plastik:Bh.Kayu);
            for(int s=-1;s<=1;s+=2){
                if(wc)for(int i=0;i<5;i++)g.K(w*(i+.5f)/5,.05f,s*.0185f,w/5-.012f,1.92f,.006f,warna,Bh.Plastik,.003f);
                else foreach(var (y,t) in new[]{(.14f,.78f),(1.04f,.84f)})g.K(w/2,y,s*.019f,w*.70f,t,.012f,warna,Bh.Kayu,.012f);
                g.K(w-.07f,.98f,s*.022f,.035f,.15f,.01f,"#c9b98a",Bh.Logam,.003f);g.L(.008f,"#d5c79c",Bh.Logam,new(w-.07f,1.05f,s*.03f),new(w-.07f,1.05f,s*.055f),new(w-.16f,1.05f,s*.055f));
            }
            // towel or school shirt behind the door
            if(d.P(.55f)){g.Pola=d.N(24);g.G(w*.42f,1.72f,-.05f,.30f,.62f,RbKain(ref d),wc?Bh.Kain:Bh.Batik,2,.018f);g.Pola=0;}
        }else{
            g.Pola=d.N(24);g.G(w/2,2.0f,0,w,1.96f,RbKain(ref d),Bh.Batik,5,.026f);g.Pola=0;
        }
        Pasang(g,daun,"Papan");b.Leaf=daun;b.Leaf.SetMeta("tutup",b.Tutup);
        var arah=o.Datar?plan.Sejajar:plan.Masuk;var ruang=o.Datar?plan.Masuk*o.Arah:plan.Sejajar*o.Arah;
        var pd=-o.Engsel*arah;daun.SetMeta("rapat",Atan2(-pd.Y,pd.X));daun.SetMeta("buka",Atan2(-ruang.Y,ruang.X));
        PasangDaun(b,false);
    }
    private void PasangDaun(Space b,bool gerak=true){
        if(b.Leaf is not {} n)return;float rapat=n.GetMeta("rapat").AsSingle(),buka=n.GetMeta("buka").AsSingle();
        bool tirai=b.Tutup=="tirai";float ke=tirai||!b.Open?rapat:buka,lebar=tirai&&b.Open?.26f:1;
        if(!gerak){n.Rotation=new(0,ke,0);n.Scale=new(lebar,n.Scale.Y,1);return;}
        float dari=n.Rotation.Y,putar=Mathf.AngleDifference(dari,ke);var tw=n.CreateTween();
        tw.TweenProperty(n,"rotation:y",dari+putar,.38f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        tw.Parallel().TweenProperty(n,"scale:x",lebar,.38f);
    }

    private void RbLampu(HousePlan plan,int f,Node3D root,Node3D full){
        var h=plan.Home;var l=plan.Denah[f];var g=new Pengrajin{T=RbBingkai(plan)};float y=plan.Rise-.065f;
        void Lampu(float x,float z,float energi,float jarak,bool putih){
            var p=plan.Dunia(x,z);g.L(.006f,"#2a2622",Bh.Plastik,new(x,y,z),new(x,y-.16f,z));
            if(putih){g.K(x,y-.05f,z,.62f,.045f,.09f,"#e9e6da",Bh.Logam);g.L(.016f,"#f4fbff",Bh.Lampu,new(x-.28f,y-.075f,z),new(x+.28f,y-.075f,z));}
            else{g.P(x,y-.21f,z,"#f3ead0",Bh.Plastik,(.022f,0),(.026f,.05f));g.P(x,y-.33f,z,"#fff0cc",Bh.Lampu,(0,0),(.034f,.015f),(.046f,.05f),(.036f,.09f),(.02f,.12f));}
            root.AddChild(new OmniLight3D{Position=new(p.X,y-.42f,p.Y),LightColor=new Color(putih?"#eef6f4":"#ffdcae"),LightEnergy=energi,OmniRange=jarak,OmniAttenuation=1.15f,LightSpecular=.4f,ShadowEnabled=false});
        }
        var k=plan.Kisi[f];bool toko=h.Use>0;
        var luas=k.Terluas((x,z)=>l.DiDalam(Petak.Di(x,z,.06f,.06f))&&l.Di(x,z)<0&&!(l.Tangga is {} t&&t.Isi(x,z)));
        if(luas.L>5.2f||luas.W>5.2f){bool pj=luas.L>luas.W;foreach(float t in new[]{.24f,.76f})Lampu(pj?luas.Cx:Mathf.Lerp(luas.X0,luas.X1,t),pj?Mathf.Lerp(luas.Z0,luas.Z1,t):luas.Cz,.86f,5.6f,toko);}
        else Lampu(luas.Luas>0?luas.Cx:l.W/2,luas.Luas>0?luas.Cz:.5f,1.0f,5.0f,toko||h.Key%3==0);
        foreach(var r in l.Ruang)if(!r.Bilik)Lampu(r.R.Cx,r.R.Cz,r.Jenis is "WC" or "Gudang"?.55f:.80f,Max(r.R.W,r.R.L)*1.05f+.5f,r.Jenis is not("Kamar" or "Istirahat"));
        Pasang(g,full,"Lampu");
    }

    // What families hang up: portraits, calendars, clocks, shelves, clothes.
    private void RbHiasan(HousePlan plan,int f,Pengrajin g,ref Dadu r){
        var h=plan.Home;var l=plan.Denah[f];var t=new Penata(plan,l,plan.Kisi[f],Benih(h.Key,f,55));var pakai=new List<(int,Petak)>();
        for(int ruang=-1;ruang<l.Ruang.Count;ruang++){
            string jenis=ruang<0?"":l.Ruang[ruang].Jenis;if(jenis is "Gudang" or "Bilik")continue;
            string[] mau=jenis switch{"WC"=>["Handuk","Sabun","CerminKecil"],"Dapur"=>["RakBumbu","Panci","RakBumbu","Kalender"],"Kamar"=>["Baju","Poster","Bingkai","Jam","RakDinding"],"Istirahat"=>["Baju","Jam"],"Periksa"=>["Poster","Jam","Poster"],"Kantor"=>["Bingkai","Jam","Papan"],"Wudu"=>["Handuk"],
                _=>h.Use==0?["Keluarga","Kalender","Jam","Kaligrafi","Bingkai","RakDinding","Topi","Bingkai","Baju","KipasDinding"]:h.Use<14?["Jam","Kalender","Papan","KipasDinding","Poster","Bingkai"]:h.Use==17?["Papan","Peta","Poster","Jam","Poster","Bingkai","Bingkai"]:h.Use==16?["Kaligrafi","Jam","Kaligrafi","KipasDinding","KipasDinding"]:["Bingkai","Jam","Papan","Poster","Kalender","KipasDinding","Bingkai"]};
            if(h.People==0&&h.Use==0)mau=["Kalender","Jam"];
            var muka=t.Muka(ruang);
            foreach(var apa in mau){
                if(!r.P(ruang<0?.86f:.7f))continue;
                var (w,y,hh,maju)=apa switch{"Keluarga"=>(.62f,1.52f,.46f,.03f),"Kalender"=>(.34f,1.38f,.50f,.02f),"Jam"=>(.30f,1.86f,.30f,.05f),"Kaligrafi"=>(.74f,1.80f,.34f,.03f),"Bingkai"=>(.30f,1.50f,.38f,.03f),"RakDinding"=>(.62f,1.58f,.34f,.20f),"Topi"=>(.40f,1.62f,.26f,.14f),"Baju"=>(.62f,1.02f,.80f,.12f),
                    "KipasDinding"=>(.42f,1.84f,.42f,.24f),"Handuk"=>(.40f,1.02f,.60f,.08f),"Sabun"=>(.30f,1.10f,.24f,.12f),"CerminKecil"=>(.28f,1.36f,.38f,.03f),"RakBumbu"=>(.60f,1.42f,.32f,.15f),"Panci"=>(.72f,1.36f,.40f,.12f),"Poster"=>(.44f,1.34f,.60f,.01f),"Papan"=>(1.1f,1.14f,.74f,.03f),_=>(.9f,1.24f,.62f,.02f)};
                for(int coba=0;coba<26;coba++){
                    var (d,at,n,a,b)=muka[r.N(muka.Count)];if(b-a<w+.08f)continue;float u=r.R(a+.04f,b-w-.04f);float dl=Max(maju,.06f);
                    var q=d?(n>0?new Petak(u,at,u+w,at+dl):new(u,at-dl,u+w,at)):n>0?new(at,u,at+dl,u+w):new(at-dl,u,at,u+w);
                    if(!l.DiDalam(q)||(ruang<0?l.Di(q.Cx,q.Cz)>=0:!t.Dalam(ruang).Besar(.02f).Muat(q))||l.Tangga is {} tg&&tg.Kena(q))continue;
                    if(pakai.Any(v=>v.Item2.Besar(.05f).Kena(q))||l.Jendela.Any(j=>j.P.Besar(.06f).Kena(q))||l.Ruang.Any(v=>v.Pintu.Lubang.Besar(.10f).Kena(q))||f==0&&new Petak(l.W/2-h.EntryWidth/2-.1f,-.1f,l.W/2+h.EntryWidth/2+.1f,.2f).Kena(q))continue;
                    if(plan.Levels[f].Any(s=>!s.Sekat&&!s.Pintu&&!s.Lunak&&s.Tinggi>y-.06f&&s.Kotak.Kena(q)))continue;
                    if(plan.Levels[f].Any(s=>s.Pintu&&s.Tutup=="kayu"&&l.Ruang[s.Ruang].Pintu.Rebah.Besar(.04f).Kena(q)))continue;
                    pakai.Add((0,q));
                    // x along the wall, +z into the wall: same frame as furniture
                    var dd=d?new Vector2(0,-n):new Vector2(-n,0);var U=dd.Orthogonal();float tx=d?q.Cx:at,tz=d?at:q.Cz;
                    g.T=RbBingkai(plan)*new Transform3D(new Basis(new(U.X,0,U.Y),Vector3.Up,new(dd.X,0,dd.Y)),new(tx,y,tz));
                    RbTempel(g,apa,w,hh,maju,ref r,plan);break;
                }
            }
        }
    }
    private static void RbTempel(Pengrajin g,string apa,float w,float h,float z,ref Dadu r,HousePlan plan){
        void Orang(float x,float y,float s,string baju,string kulit,bool jilbab){
            g.B(x,y-.02f,-.029f,s*.56f,s*.42f,.005f,baju,Bh.Kain,.55f);
            if(jilbab)g.B(x,y+s*.20f,-.031f,s*.46f,s*.56f,.006f,baju,Bh.Kain,.85f);else g.B(x,y+s*.36f,-.031f,s*.33f,s*.38f,.006f,"#1d1512",Bh.Kain,.9f);
            g.B(x,y+s*.33f,-.034f,s*.26f,s*.33f,.006f,kulit,Bh.Kain,.9f);foreach(int k in new[]{-1,1})g.B(x+k*s*.055f,y+s*.49f,-.0365f,s*.035f,s*.03f,.003f,"#1d1512",Bh.Kain,1);}
        switch(apa){
            case "Keluarga":{g.K(0,0,-.012f,w,h,.024f,"#8a5a22");g.K(0,.03f,-.024f,w-.06f,h-.06f,.006f,"#6f9fb0",Bh.Cat);int n=Math.Clamp(plan.Home.People,2,5);string bj=RbKain(ref r);for(int i=0;i<n;i++)Orang((i-(n-1)/2f)*.105f,.05f,i<2?.40f:.30f,bj,i%2==0?"#8a5638":"#a06a48",i==1);break;}
            case "Bingkai":{g.K(0,0,-.012f,w,h,.024f,r.Satu("#5a3820","#c9a24a","#23201e"));g.K(0,.03f,-.024f,w-.06f,h-.06f,.006f,r.Satu("#b03a34","#345f9a","#cfd6d0"),Bh.Cat);Orang(0,.05f,.48f,RbKain(ref r),"#94603f",r.P(.5f));break;}
            case "Kalender":{g.K(0,0,-.006f,w,h,.010f,"#f5f1e4",Bh.Cat,.001f);g.Pola=r.N(24);g.K(0,h*.52f,-.0125f,w-.02f,h*.46f,.003f,RbKain(ref r),Bh.Batik,.001f);g.Pola=0;for(int i=0;i<5;i++)for(int j=0;j<7;j++)g.K((j-3)*w*.125f,h*(.06f+.085f*i),-.0125f,w*.07f,h*.04f,.002f,j==0?"#c0322c":"#2b2f38",Bh.Cat,0);g.K(0,h-.012f,-.012f,w+.01f,.022f,.014f,"#c33a2c",Bh.Logam,.003f);break;}
            case "Jam":{g.T*=new Transform3D(new Basis(Vector3.Right,-PI/2),new Vector3(0,h/2,0));g.P(0,0,0,r.Satu("#c23a30","#1f1d1c","#2f6fae","#d9b04a"),Bh.Plastik,(0,0),(h/2,0),(h/2,.04f),(h/2-.02f,.046f));g.P(0,.036f,0,"#f7f4ea",Bh.Cat,(h/2-.02f,0),(0,.001f));for(int i=0;i<12;i++){float a=i*PI/6;g.K(Sin(a)*h*.38f,.037f,Cos(a)*h*.38f,.012f,.004f,.012f,"#1a1a1a",Bh.Cat,0);}g.L(.004f,"#161616",Bh.Cat,new(0,.044f,0),new(.05f,.044f,-.04f));g.L(.003f,"#161616",Bh.Cat,new(0,.046f,0),new(-.03f,.046f,-.10f));break;}
            case "Kaligrafi":{g.K(0,0,-.012f,w,h,.024f,"#b98f35",Bh.Logam);g.K(0,.03f,-.024f,w-.06f,h-.06f,.006f,r.Satu("#0f3d33","#14110f","#3a1420"),Bh.Kain);for(int i=0;i<5;i++){float x=(i-2)*w*.15f,a=.03f+.03f*r.U();g.L(.007f,"#e8c45a",Bh.Logam,new(x+.05f,h*.42f+a,-.03f),new(x+.02f,h*.36f,-.03f),new(x-.03f,h*.38f,-.03f),new(x-.05f,h*(.5f+.16f*r.U()),-.03f));g.B(x,h*.62f,-.03f,.014f,.014f,.006f,"#e8c45a",Bh.Logam);}break;}
            case "RakDinding":{g.K(0,0,-z/2,w,.022f,z,"#9a6434");foreach(int s in new[]{-1,1})g.K(s*w*.36f,-.12f,-z*.35f,.02f,.12f,z*.6f,"#5a3820");RbIsi(g,-w/2+.05f,w/2-.05f,.022f,-z/2,z*.7f,h-.05f,ref r,3);break;}
            case "Topi":{g.K(0,.18f,-.01f,w,.05f,.02f,"#7a4a26");for(int i=0;i<3;i++){float x=(i-1)*w*.33f;g.L(.006f,"#c8c0ac",Bh.Logam,new(x,.2f,-.02f),new(x,.19f,-.07f),new(x,.22f,-.08f));}g.B(-w*.33f,.05f,-.08f,.22f,.13f,.10f,RbKain(ref r));g.L(.006f,RbKain(ref r),Bh.Kain,new(w*.33f,.2f,-.07f),new(w*.30f,.0f,-.06f),new(w*.36f,-.06f,-.06f),new(w*.40f,.02f,-.06f),new(w*.33f,.2f,-.07f));break;}
            case "Baju":{g.K(0,h-.04f,-.012f,w,.06f,.024f,"#7a4a26");for(int i=0;i<4;i++){float x=(i-1.5f)*w*.25f;g.L(.005f,"#c8c0ac",Bh.Logam,new(x,h-.01f,-.02f),new(x,h-.02f,-.07f));if(!r.P(.8f))continue;g.Pola=r.N(24);g.G(x,h-.02f,-.06f-.012f*(i%2),.17f,.40f+.34f*r.U(),RbKain(ref r),r.P(.5f)?Bh.Batik:Bh.Kain,2,.026f);}g.Pola=0;break;}
            case "KipasDinding":{g.K(0,.13f,-.03f,.12f,.16f,.06f,"#e8e6dc",Bh.Plastik);g.L(.018f,"#e8e6dc",Bh.Plastik,new(0,.2f,-.05f),new(0,.22f,-.12f));RbKipas(g,0,.22f,-.17f,.19f,r.Satu("#3a86b8","#4c9a6a","#d8d8d2"));break;}
            case "Handuk":{g.L(.008f,"#d8dad8",Bh.Logam,new(-w/2,h,-.05f),new(w/2,h,-.05f));g.G(-.04f,h,-.055f,.26f,.52f,RbKain(ref r),Bh.Kain,2,.012f);break;}
            case "Sabun":{g.K(0,0,-z/2,w,.02f,z,"#e6e8e4",Bh.Plastik);for(int i=0;i<4;i++)RbBotol(g,(i-1.5f)*.065f,.02f,-z/2,.13f+.05f*r.U(),.024f,r.Satu("#d8433a","#2f7fbf","#f0c23a","#f4f4f0","#4aa86a"));for(int i=0;i<Math.Clamp(plan.Home.People,1,5);i++)g.L(.004f,kainRumah[i],Bh.Plastik,new(w*.42f-i*.012f,.02f,-z*.7f),new(w*.42f-i*.02f,.19f,-z*.8f));break;}
            case "CerminKecil":{g.K(0,0,-.01f,w,h,.02f,r.Satu("#e0574a","#4a9ac0","#e8e4d4"),Bh.Plastik);g.K(0,.025f,-.02f,w-.05f,h-.05f,.004f,"#b9ccd0",Bh.Kaca,.001f);break;}
            case "RakBumbu":{g.K(0,0,-z/2,w,.018f,z,"#a9743e");foreach(int s in new[]{-1,1})g.K(s*(w/2-.01f),0,-z/2,.018f,h*.6f,z,"#a9743e");for(int i=0;i<8;i++){float x=-w/2+.05f+i*(w-.1f)/7;g.S(x,.018f,-z/2,.026f,.09f+.03f*(i%3),r.Satu("#c8542a","#e2b23a","#7d3a1c","#efe9d6","#3f6a34"),Bh.Kaca);g.S(x,.108f+.03f*(i%3),-z/2,.027f,.018f,r.Satu("#d23a30","#2f6fb0","#3f9a5a"));}break;}
            case "Panci":{g.L(.007f,"#c8c8c4",Bh.Logam,new(-w/2,h,-.03f),new(w/2,h,-.03f));for(int i=0;i<4;i++){float x=(i-1.5f)*w*.26f,q=.075f+.03f*r.U();g.L(.006f,"#3a3632",Bh.Plastik,new(x,h-.01f,-.04f),new(x,h-.15f,-.045f));var t=g.T;g.T*=new Transform3D(new Basis(Vector3.Right,-PI/2),new Vector3(x,h-.15f-q,-.02f));g.P(0,0,0,r.Satu("#b9bcbc","#2b2927","#d8743a"),Bh.Logam,(0,0),(q*.8f,0),(q,.06f),(q-.006f,.06f),(q*.78f,.008f),(0,.008f));g.T=t;}break;}
            case "Papan":{bool tulis=plan.Home.Use==17;g.K(0,0,-.014f,w,h,.026f,tulis?"#d8d4c8":"#7a4c28",tulis?Bh.Logam:Bh.Kayu);g.K(0,.03f,-.028f,w-.06f,h-.06f,.005f,tulis?"#f7f8f6":"#2f6a4c",tulis?Bh.Glasir:Bh.Kain,.001f);for(int i=0;i<(tulis?5:7);i++){if(tulis)g.L(.004f,i%2==0?"#1f3f8f":"#c02a2a",Bh.Cat,new(-w*.40f,h*(.82f-i*.14f),-.032f),new(-w*.40f+w*(.3f+.4f*r.U()),h*(.82f-i*.14f)+.01f,-.032f));else g.K(-w*.38f+(i%4)*w*.25f,h*(i<4?.52f:.14f),-.032f,w*.17f,h*.30f,.003f,r.Satu("#f6f2e2","#f4d870","#f0b0b0","#b8dcf0"),Bh.Cat,.001f);}break;}
            case "Peta":{g.K(0,0,-.006f,w,h,.01f,"#8ec8dc",Bh.Cat,.001f);foreach(var (x,y,a,b) in new[]{(-.34f,.34f,.24f,.10f),(-.20f,.18f,.26f,.05f),(-.02f,.34f,.20f,.20f),(.14f,.30f,.10f,.16f),(.34f,.24f,.22f,.18f)})g.B(x,y,-.012f,a,b,.008f,r.Satu("#5f9a4a","#d8a83a","#c8683a"),Bh.Cat,.8f);break;}
            default:{g.K(0,0,-.004f,w,h,.006f,r.Satu("#f4d24a","#e8584a","#4aa0c8","#f4f0e2","#7ab85a"),Bh.Cat,.001f);g.B(0,h*.36f,-.009f,w*.62f,h*.42f,.006f,r.Satu("#ffffff","#2f5f9a","#e88a2a"),Bh.Cat,.9f);for(int i=0;i<3;i++)g.K(0,h*(.08f+.07f*i),-.009f,w*(.7f-.15f*i),h*.03f,.003f,"#24282c",Bh.Cat,0);break;}
        }
    }
}
