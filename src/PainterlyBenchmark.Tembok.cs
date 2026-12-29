using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;

namespace ArkaAndCitra;

// The ring wall round Kali Anyar. Officially a flood levee; it also keeps people
// in. One closed line encloses both banks, so the river leaves through a barred
// water gate instead of through a hole. See docs/KALI-ANYAR-TEMBOK.md.
public partial class PainterlyBenchmark
{
    // Setback, thickness and level crest, metres. The setback is chosen so that the
    // nearest roof edge (1.61 m inside the old limit) is 9.11 m from the face.
    private const float TbSela=7.5f,TbTebal=4.4f,TbPuncak=20f,TbPagarAtas=1.2f,TbPotong=2.2f;
    private const float TbSofitAir=-3.2f,TbDasarAir=-9.5f,TbJeruji=.012f,TbJarak=.134f; // bar radius, pitch
    private const float TbPintuZ=450.267f,TbBarangX=284.9f;
    private bool tembok=true;
    private enum TbBukaan{Air,Kerja,Barang}
    private readonly record struct TbLubang(TbBukaan Jenis,float Dari,float Ke,float Sofit);
    // One straight run of the inner face. D grows outward, away from the kampung.
    private sealed class TbRuas(Vector2 a,Vector2 b){
        public readonly Vector2 A=a,B=b,U=a.DirectionTo(b),N=a.DirectionTo(b).Orthogonal();
        public Vector2 Ma,Mb;public readonly List<TbLubang> Lubang=new();
        public float L=>A.DistanceTo(B);
        public Vector2 Di(float s,float d)=>A+U*s+d*Ma.Lerp(Mb,s/L);
        public Vector3 P(float s,float y,float d){var p=Di(s,d);return new(p.X,y,p.Y);}
    }
    private readonly List<TbRuas> tbRuas=new();
    private float[] tbBarat=[];
    private readonly List<(Vector2 a,Vector2 b)> tbPagar=new();
    private readonly List<(Node3D Atas,Vector2 N)> tbAtas=new();
    private readonly List<(Figure Sosok,Vector2 Di)> tbOrang=new();
    private ShaderMaterial? tbSiluet;private MeshInstance3D? tbJauh;
    private readonly int[] tbHitung=new int[4]; // bars, bays, panels, lamps

    private float TbLuar=>tembok?TbSela+TbTebal+27:0;
    private float TbTanah(Vector2 p)=>Grade(p);
    private float TbBarat(float z){
        float s=Mathf.Clamp(z+TbSela,0,tbBarat.Length-1.001f);int i=(int)s;
        return Mathf.Lerp(tbBarat[i],tbBarat[i+1],s-i);
    }
    // True for a body centre that stands clear of the wall and its railings.
    private bool TbBoleh(Vector2 p){
        if(p.Y<Body-TbSela||p.Y>850+TbSela-Body||p.X>eastLimit+TbSela-Body)return false;
        if(p.X<TbBarat(p.Y)+Body)return false;
        if(p.X<Kali(p.Y)-70)foreach(var r in tbRuas) // the bend makes the horizontal gap larger than the true one
            if(Abs(r.A.Y-p.Y)<14&&Geometry2D.GetClosestPointToSegment(p,r.A,r.B).DistanceSquaredTo(p)<Body*Body)return false;
        if(p.X>eastLimit-1||p.Y<1||p.Y>849){
            foreach(var (a,b) in tbPagar)if(Geometry2D.GetClosestPointToSegment(p,a,b).DistanceTo(p)<Body)return false;
            foreach(var o in tbOrang)if(o.Di.DistanceSquaredTo(p)<.2f)return false;
        }
        return true;
    }
    private void TbDenah(){
        // Exact offset of the winding western limit: at each z the nearest point
        // of the limit is TbSela away, however steeply the bank runs.
        int n=(int)(850+2*TbSela);tbBarat=new float[n+1];
        for(int i=0;i<=n;i++){
            float z=i-TbSela,x=float.MaxValue;
            for(float q=-TbSela;q<=TbSela;q+=.25f)x=Min(x,Kali(z+q)-75-Sqrt(TbSela*TbSela-q*q));
            tbBarat[i]=x;
        }
        float e=eastLimit+TbSela,u=-TbSela,s=850+TbSela;
        var titik=new List<Vector2>{new(tbBarat[0],u),new(e,u),new(e,s),new(tbBarat[n],s)};
        for(int i=n-5;i>=5;i-=5)titik.Add(new(tbBarat[i],i-TbSela));
        for(int i=0;i<titik.Count;i++)tbRuas.Add(new(titik[i],titik[(i+1)%titik.Count]));
        for(int i=0;i<tbRuas.Count;i++){
            var r=tbRuas[i];var kiri=tbRuas[(i+tbRuas.Count-1)%tbRuas.Count];var kanan=tbRuas[(i+1)%tbRuas.Count];
            r.Ma=(kiri.N+r.N)/(1+kiri.N.Dot(r.N));r.Mb=(kanan.N+r.N)/(1+kanan.N.Dot(r.N));
        }
        void Lubang(TbRuas r,TbBukaan j,Vector2 a,Vector2 b,float sofit){
            float p=(a-r.A).Dot(r.U),q=(b-r.A).Dot(r.U);r.Lubang.Add(new(j,Min(p,q),Max(p,q),sofit));}
        Lubang(tbRuas[0],TbBukaan.Air,new(Kali(0)-25,u),new(Kali(0),u),TbSofitAir);
        Lubang(tbRuas[0],TbBukaan.Barang,new(TbBarangX-4.6f,u),new(TbBarangX+4.6f,u),6);
        Lubang(tbRuas[1],TbBukaan.Kerja,new(e,TbPintuZ-3.4f),new(e,TbPintuZ+3.4f),5);
        Lubang(tbRuas[2],TbBukaan.Air,new(Kali(850)-25,s),new(Kali(850),s),TbSofitAir);
    }
    // Quad whose generated normal faces the wanted side.
    private static void TbBidang(Sculpt s,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 arah,Color w){
        if((a-c).Cross(a-b).Dot(arah)>=0)s.FlatQuad(a,b,c,d,w);else s.FlatQuad(a,d,c,b,w);
    }
    private static Vector3 Tiga(Vector2 v)=>new(v.X,0,v.Y);
    private static void TbBalok(Sculpt s,TbRuas r,float s0,float s1,float y0,float y1,float d0,float d1,Color w){
        Vector3 n=Tiga(r.N),u=Tiga(r.U);
        TbBidang(s,r.P(s0,y0,d0),r.P(s1,y0,d0),r.P(s1,y1,d0),r.P(s0,y1,d0),-n,w);
        TbBidang(s,r.P(s0,y0,d1),r.P(s1,y0,d1),r.P(s1,y1,d1),r.P(s0,y1,d1),n,w);
        TbBidang(s,r.P(s0,y1,d0),r.P(s1,y1,d0),r.P(s1,y1,d1),r.P(s0,y1,d1),Vector3.Up,w);
        TbBidang(s,r.P(s0,y0,d0),r.P(s1,y0,d0),r.P(s1,y0,d1),r.P(s0,y0,d1),Vector3.Down,w);
        TbBidang(s,r.P(s0,y0,d0),r.P(s0,y1,d0),r.P(s0,y1,d1),r.P(s0,y0,d1),-u,w);
        TbBidang(s,r.P(s1,y0,d0),r.P(s1,y1,d0),r.P(s1,y1,d1),r.P(s1,y0,d1),u,w);
    }
    private void BangunTembok(JsonElement map){
        if(!tembok)return;
        TbLahan(map);
        var jauh=new Sculpt();int nomor=0,urut=0;float putar=0;
        foreach(var r in tbRuas){
            // Panels never straddle the edge of an opening.
            var tepi=new List<float>{0,r.L};foreach(var l in r.Lubang){tepi.Add(l.Dari);tepi.Add(l.Ke);}
            tepi.Sort();var batas=new List<float>{0};
            for(int i=1;i<tepi.Count;i++){int k=Math.Max(1,(int)Ceiling((tepi[i]-tepi[i-1])/5));for(int j=1;j<=k;j++)batas.Add(Mathf.Lerp(tepi[i-1],tepi[i],j/(float)k));}
            for(int mulai=0;mulai<batas.Count-1;mulai+=4){
                int akhir=Math.Min(batas.Count-1,mulai+4);
                var kaki=new Sculpt{Cor=true};var badan=new Sculpt{Cor=true};var besi=new Joinery();
                var atas=Group($"Tembok{nomor++}",Vector3.Zero);tbAtas.Add((atas,r.N));
                for(int i=mulai;i<akhir;i++){
                    float s0=batas[i],s1=batas[i+1],m=(s0+s1)/2;var buka=r.Lubang.FirstOrDefault(l=>m>l.Dari&&m<l.Ke);bool ada=buka.Ke>0;
                    TbPanel(r,s0,s1,ada?buka.Sofit:null,kaki,badan,besi,urut++);
                    TbBidang(jauh,r.P(s0,-14,0),r.P(s1,-14,0),r.P(s1,TbPuncak+TbPagarAtas,0),r.P(s0,TbPuncak+TbPagarAtas,0),-Tiga(r.N),Colors.White);
                }
                if(kaki.Triangles>0)Authored(kaki,Vector3.Zero,"#c9c6bb",world,.17f,FinishKind.Concrete);
                Authored(badan,Vector3.Zero,"#c9c6bb",atas,.13f,FinishKind.Concrete);
                Place(besi,"#a7a39a",atas,.5f,FinishKind.Iron);
            }
            // Solid bodies stop thrown goods, one box per run.
            var tubuh=new StaticBody3D{CollisionLayer=FsDunia,CollisionMask=0};var pusat=r.Di(r.L/2,TbTebal/2);
            tubuh.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(r.L,34,TbTebal)}});
            tubuh.Transform=new(new Basis(Vector3.Up,Atan2(-r.U.Y,r.U.X)),new(pusat.X,8,pusat.Y));world.AddChild(tubuh);
            putar+=r.L;
        }
        TbMenara(jauh);TbPintuAir(tbRuas[0],true);TbPintuAir(tbRuas[2],false);TbGerbangKerja(tbRuas[1]);TbGerbangBarang(tbRuas[0]);TbTulisan();
        // Beyond the streamed streets the wall is drawn as one plain skyline. The
        // shader slides it along each view ray, so it needs no longer far plane.
        tbSiluet=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/tembok-jauh.gdshader")};
        tbJauh=new MeshInstance3D{Name="TembokJauh",Mesh=jauh.Finish(),MaterialOverride=tbSiluet,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=16384,IgnoreOcclusionCulling=true};
        world.AddChild(tbJauh);
        GD.Print($"TEMBOK keliling={putar:F0}m panel={tbHitung[2]} jeruji={tbHitung[0]} bentang_air={tbHitung[1]} lampu={tbHitung[3]}");
    }
    private void TbPanel(TbRuas r,float s0,float s1,float? sofit,Sculpt kaki,Sculpt badan,Joinery besi,int id){
        tbHitung[2]++;
        float tanah=TbTanah(r.Di((s0+s1)/2,0)),dasar=Min(TbTanah(r.Di(s0,0)),TbTanah(r.Di(s1,0)))-.4f,potong=tanah+TbPotong,tengah=(s0+s1)/2,lebar=s1-s0;
        float bawah=sofit??dasar;Vector3 dalam=-Tiga(r.N),luar=Tiga(r.N);
        var semen=new Color("#aeaba0");
        Color Warna(int k)=>semen.Darkened(.10f*Acak(id,300+k)).Lerp(new Color("#9a9279"),.22f*Acak(id/3,320+k));
        void Muka(Sculpt s,float a,float b,float y0,float y1,float d,Color w)=>TbBidang(s,r.P(a,y0,d),r.P(b,y0,d),r.P(b,y1,d),r.P(a,y1,d),dalam,w);
        if(sofit==null){
            Muka(kaki,s0,s1,dasar,potong,0,Warna(0));
            // Damp and splashed mud climb the foot; the low western side sits wetter.
            // Heights belong to shared edges, so the line runs on across panels.
            float Basah(int k)=>(tanah<-4?1.25f:.55f)*(.78f+.34f*Acak(id*4+k,340));
            for(int k=0;k<4;k++){
                float a=s0+lebar*k/4,b=s0+lebar*(k+1)/4;
                TbBidang(kaki,r.P(a,dasar,-.012f),r.P(b,dasar,-.012f),r.P(b,tanah+Basah(k+1),-.012f),r.P(a,tanah+Basah(k),-.012f),dalam,new("#77735f"));
            }
            TbBidang(kaki,r.P(s0,potong,0),r.P(s1,potong,0),r.P(s1,potong,TbTebal),r.P(s0,potong,TbTebal),Vector3.Up,new("#4f4c46"));
            TbBidang(kaki,r.P(s0,dasar,TbTebal),r.P(s1,dasar,TbTebal),r.P(s1,potong,TbTebal),r.P(s0,potong,TbTebal),luar,Warna(1));
        }
        float y0=Max(bawah,sofit==null?potong:bawah);
        // Precast courses on fixed levels, so the joints run level round the ring.
        for(float y=-8;y<TbPuncak;y+=4){
            float a=Max(y,y0),b=Min(y+4,TbPuncak);if(b<=a)continue;int k=(int)(y+8)/4;
            Muka(badan,s0,s1,a,b,0,Warna(k));
            if(y>y0)Muka(badan,s0,s1,y-.035f,y+.035f,-.010f,new("#5d5a52"));
            // Rust and lime weep from the joint, more often under the crest.
            if(Acak(id*7+k,350)<.34f+.04f*k){
                float x=s0+lebar*(.12f+.7f*Acak(id*7+k,351)),w=.10f+.34f*Acak(id*7+k,352),t=Max(y0,b-(1.2f+2.6f*Acak(id*7+k,353)));
                TbBidang(badan,r.P(x,b,-.014f),r.P(x+w,b,-.014f),r.P(x+w*.62f,t,-.014f),r.P(x+w*.38f,t,-.014f),dalam,new(Acak(id+k,354)<.3f?"#8a6a4c":"#7d796c"));
            }
        }
        Muka(badan,s0-.03f,s0+.03f,y0,TbPuncak+TbPagarAtas,-.010f,new("#5d5a52"));
        if(sofit is float langit)TbBidang(badan,r.P(s0,langit,0),r.P(s1,langit,0),r.P(s1,langit,TbTebal),r.P(s0,langit,TbTebal),Vector3.Down,new("#77736a"));
        // Outer skin with its ribs. Buttresses are outside: nothing to climb within.
        TbBidang(badan,r.P(s0,y0,TbTebal),r.P(s1,y0,TbTebal),r.P(s1,TbPuncak,TbTebal),r.P(s0,TbPuncak,TbTebal),luar,Warna(8));
        if(sofit==null)TbBalok(badan,r,tengah-.4f,tengah+.4f,dasar,TbPuncak-2,TbTebal,TbTebal+1.2f,Warna(9));
        // Patrol deck between two parapets.
        TbBidang(badan,r.P(s0,TbPuncak,0),r.P(s1,TbPuncak,0),r.P(s1,TbPuncak,TbTebal),r.P(s0,TbPuncak,TbTebal),Vector3.Up,new("#8b887e"));
        TbBalok(badan,r,s0,s1,TbPuncak,TbPuncak+TbPagarAtas,0,.28f,Warna(10));TbBalok(badan,r,s0,s1,TbPuncak,TbPuncak+TbPagarAtas,TbTebal-.28f,TbTebal,Warna(11));
        // The barbed outrigger leans INTO the kampung.
        const float naik=.95f,condong=1.5f;float puncak=TbPuncak+TbPagarAtas;
        besi.Beam(r.P(s0,puncak,.12f),r.P(s0,puncak+naik,-condong),.045f,"#6d675c",5);
        for(int k=1;k<=4;k++){float f=k/4f;besi.Beam(r.P(s0,puncak+naik*f,.12f-(condong+.12f)*f),r.P(s1,puncak+naik*f,.12f-(condong+.12f)*f),.013f,"#77736b",3);}
        int gelung=(int)(lebar/.62f);Vector3 lalu=default;
        for(int k=0;k<=gelung*2;k++){float f=k/(gelung*2f);var q=r.P(Mathf.Lerp(s0,s1,f),puncak+naik+(k%2==0?.30f:-.16f),-condong+(k%4<2?.2f:-.2f));if(k>0)besi.Beam(lalu,q,.010f,"#8d8a82",3);lalu=q;}
        if(id%5==2){
            tbHitung[3]++;
            besi.Beam(r.P(tengah,puncak,.14f),r.P(tengah,puncak+3.1f,.14f),.075f,"#5c594f",6);
            besi.Beam(r.P(tengah,puncak+3f,.14f),r.P(tengah,puncak+3f,-.9f),.05f,"#5c594f",5);
            TbBalok(besi.Shape,r,tengah-.55f,tengah+.55f,puncak+2.72f,puncak+3.02f,-1.15f,-.75f,new("#3f423f"));
            TbBidang(besi.Shape,r.P(tengah-.5f,puncak+2.71f,-1.13f),r.P(tengah+.5f,puncak+2.71f,-1.13f),r.P(tengah+.5f,puncak+2.71f,-.78f),r.P(tengah-.5f,puncak+2.71f,-.78f),Vector3.Down,new("#fff3cf"));
        }
        if(id%9==4){TbBalok(besi.Shape,r,tengah-.09f,tengah+.09f,11.9f,12.1f,-.55f,0,new("#d8d5c8"));TbBalok(besi.Shape,r,tengah-.13f,tengah+.13f,11.62f,11.9f,-.85f,-.42f,new("#2d3031"));}
    }
    private void TbMenara(Sculpt jauh){
        for(int i=0;i<4;i++){
            var r=tbRuas[i];var sisi=tbRuas[(i+tbRuas.Count-1)%tbRuas.Count];
            var beton=new Sculpt{Cor=true};var kaca=new Sculpt();var besi=new Joinery();var akar=Group("Pengawas",Vector3.Zero);
            // A watch post sits on each corner, reached only along the crest.
            var c=r.A+(r.N+sisi.N)*(TbTebal*.5f);
            void Kotak(Sculpt s,float h,float y0,float y1,Color w){
                Vector3 V(int a,int b,float y)=>new(c.X+a*h,y,c.Y+b*h);
                TbBidang(s,V(-1,-1,y1),V(1,-1,y1),V(1,1,y1),V(-1,1,y1),Vector3.Up,w);TbBidang(s,V(-1,-1,y0),V(1,-1,y0),V(1,1,y0),V(-1,1,y0),Vector3.Down,w);
                foreach(int q in new[]{-1,1}){TbBidang(s,V(q,-1,y0),V(q,1,y0),V(q,1,y1),V(q,-1,y1),new(q,0,0),w);TbBidang(s,V(-1,q,y0),V(1,q,y0),V(1,q,y1),V(-1,q,y1),new(0,0,q),w);}
            }
            Kotak(beton,2.9f,TbPuncak-4,TbPuncak+3.4f,new("#a19e94"));Kotak(beton,3.6f,TbPuncak+3.4f,TbPuncak+4.4f,new("#8d8a80"));
            Kotak(kaca,3.3f,TbPuncak+4.4f,TbPuncak+6.2f,new("#2c3a3d"));Kotak(beton,4.1f,TbPuncak+6.2f,TbPuncak+6.6f,new("#77746b"));
            besi.Beam(new(c.X,TbPuncak+6.6f,c.Y),new(c.X,TbPuncak+11,c.Y),.06f,"#6a665b");
            Kotak(jauh,3.2f,TbPuncak,TbPuncak+6.6f,Colors.White);
            Authored(beton,Vector3.Zero,"#c9c6bb",akar,.13f,FinishKind.Concrete);Authored(kaca,Vector3.Zero,"#8fa0a0",akar,.2f,FinishKind.Glass);Place(besi,"#a7a39a",akar,.5f,FinishKind.Iron);
            tbAtas.Add((akar,i is 1 or 2 or 3?Vector2.One.Normalized():-Vector2.One.Normalized()));
        }
    }
    // Four bays, three piers. Water passes; the clear gap between bars does not
    // pass a head, and the bars run 2.1 m below the water line.
    private void TbPintuAir(TbRuas r,bool hilir){
        var buka=r.Lubang.First(l=>l.Jenis==TbBukaan.Air);
        var beton=new Sculpt{Cor=true};var daun=new Sculpt();var besi=new Joinery();var akar=Group(hilir?"PintuAirHilir":"PintuAirHulu",Vector3.Zero);
        float lebar=buka.Ke-buka.Dari;const float pilar=1.2f;float petak=(lebar-3*pilar)/4;
        foreach(float s in new[]{buka.Dari,buka.Ke})TbBidang(beton,r.P(s,TbDasarAir,0),r.P(s,TbDasarAir,TbTebal),r.P(s,TbSofitAir,TbTebal),r.P(s,TbSofitAir,0),Tiga(r.U)*(s==buka.Dari?1:-1),new("#7c796c"));
        for(int i=0;i<4;i++){
            float a=buka.Dari+i*(petak+pilar),b=a+petak;tbHitung[1]++;
            if(i<3)TbBalok(beton,r,b,b+pilar,TbDasarAir,TbSofitAir+.02f,-1.5f,TbTebal+.6f,new("#96938a"));
            int n=(int)Ceiling(petak/TbJarak);
            for(int k=0;k<=n;k++){float s=a+petak*k/n;besi.Beam(r.P(s,TbDasarAir,.55f),r.P(s,TbSofitAir,.55f),TbJeruji,"#5e5247",4);tbHitung[0]++;}
            for(float y=-6.9f;y<TbSofitAir;y+=1.15f)TbBalok(besi.Shape,r,a,b,y-.05f,y+.05f,.58f,.66f,new("#54493f"));
            // The lift gate, raised. Lowered, it closes the bay to the sill.
            TbBalok(daun,r,a-.25f,b+.25f,TbSofitAir-.25f,TbSofitAir+4.0f,-.50f,-.30f,new("#5d6f63"));
            for(int k=0;k<4;k++)TbBalok(daun,r,a-.2f,b+.2f,TbSofitAir+.15f+k*1.05f,TbSofitAir+.33f+k*1.05f,-.66f,-.50f,new("#4d5d53"));
            for(int k=0;k<=4;k++){float s=Mathf.Lerp(a-.1f,b+.1f,k/4f);TbBalok(daun,r,s-.06f,s+.06f,TbSofitAir-.2f,TbSofitAir+3.95f,-.62f,-.50f,new("#506156"));}
            foreach(float s in new[]{a+petak*.25f,a+petak*.75f}){besi.Beam(r.P(s,TbSofitAir+3.9f,-.4f),r.P(s,4.1f,-.4f),.06f,"#8d8674",6);TbBalok(besi.Shape,r,s-.35f,s+.35f,3.1f,3.9f,-.75f,-.1f,new("#a77b2b"));}
            foreach(float s in new[]{a-.3f,b+.3f})TbBalok(besi.Shape,r,s-.12f,s+.12f,TbSofitAir-.3f,3f,-.55f,-.02f,new("#4e4a43"));
        }
        // Hoist gallery, out of reach of the banks, entered from inside the wall.
        TbBalok(beton,r,buka.Dari-1,buka.Ke+1,2.7f,3f,-1.9f,0,new("#8c897f"));
        foreach(float y in new[]{3.55f,4.05f})besi.Beam(r.P(buka.Dari-1,y,-1.85f),r.P(buka.Ke+1,y,-1.85f),.03f,"#b38a35",5);
        for(int k=0;k<=18;k++){float s=Mathf.Lerp(buka.Dari-1,buka.Ke+1,k/18f);besi.Beam(r.P(s,3,-1.85f),r.P(s,4.05f,-1.85f),.025f,"#b38a35",5);}
        TbBalok(daun,r,buka.Dari-.95f,buka.Dari-.05f,3f,5.1f,-.03f,0,new("#3c4643"));
        // Gauge board on the first pier; 0 is the mean level drawn in game.
        for(int k=0;k<18;k++)TbBalok(besi.Shape,r,buka.Dari+petak+.35f,buka.Dari+petak+.65f,-7.4f+k*.2f,-7.2f+k*.2f,-1.53f,-1.5f,new(k%5==4?"#b63723":k%2==0?"#e6e2cc":"#2a2a28"));
        // Railings carry on from the kampung bank to the wall.
        float ujung=hilir?0:850;foreach(float x in new[]{Kali(ujung)+.055f,Kali(ujung)-25.055f})
            for(int k=0;k<7;k++){float z=ujung+(hilir?-1:1)*k,z2=z+(hilir?-1:1);besi.Beam(new(x,-5.6f,z),new(x,-4.68f,z),.038f,"#7d5843",5);foreach(float y in new[]{-5.35f,-4.73f})besi.Beam(new(x,y,z),new(x,y,z2),.029f,"#817461",5);}
        if(hilir){
            // The kampung's own litter meets the bars from inside and stays there.
            var apung=new Joinery();string[] rupa=["#d9d6c8","#3f6f9a","#b7402f","#d8b13c","#4b7a50","#26282a","#8a6a45","#e9e6dc"];
            for(int k=0;k<1500;k++){
                float s=buka.Dari+.2f+(lebar-.4f)*Acak(k,401),jauh=6.4f*Acak(k,402)*Acak(k,403)*Acak(k,409),u=.07f+.26f*Acak(k,404);
                var p=r.P(s,-7.36f+.16f*Acak(k,405)*(1-jauh/6.4f),.35f-jauh);if(jauh<1.6f&&Enumerable.Range(0,3).Any(i=>Abs(s-(buka.Dari+(i+1)*petak+(i+.5f)*pilar))<pilar*.5f+.05f))continue;
                apung.Plank(p.X,p.Y,p.Z,u,.04f+.09f*Acak(k,406),u*(.4f+.6f*Acak(k,407)),rupa[(int)(Acak(k,408)*8)%8]);
            }
            for(int k=0;k<26;k++){float s=buka.Dari+lebar*Acak(k,411),d=-.4f-4*Acak(k,412),a=Tau*Acak(k,413);var p=r.P(s,-7.3f,d);apung.Beam(p,p+new Vector3(Cos(a),.03f,Sin(a))*(.8f+1.6f*Acak(k,414)),.05f,"#7d6442",5);}
            Place(apung,"#c8c2b2",akar,.6f,FinishKind.Paint);
        }
        Authored(beton,Vector3.Zero,"#c9c6bb",akar,.13f,FinishKind.Concrete);Authored(daun,Vector3.Zero,"#bcc4b8",akar,.66f,FinishKind.Iron);Place(besi,"#b7afa0",akar,.6f,FinishKind.Iron);
        TbTanda(akar,r,(buka.Dari+buka.Ke)/2,6.6f,-.06f,hilir?"PINTU AIR HILIR":"PINTU AIR HULU",.85f,"#e9e4cf");
        TbTanda(akar,r,(buka.Dari+buka.Ke)/2,5.7f,-.06f,hilir?"DILARANG MEMBUANG SAMPAH":"DITUTUP SAAT SIAGA 1",.42f,"#d8b13c");
    }
    private void TbJalurPagar(Joinery j,Vector2 a,Vector2 b){
        tbPagar.Add((a,b));float L=a.DistanceTo(b);int n=Math.Max(1,(int)(L/1.2f));
        for(int k=0;k<=n;k++){var p=GroundAt(a.Lerp(b,k/(float)n));j.Beam(p,p+Vector3.Up*1.08f,.028f,"#8d8a80",6);}
        foreach(float y in new[]{.5f,1.06f})j.Beam(GroundAt(a,y),GroundAt(b,y),.024f,"#9b988d",6);
    }
    private void TbGerbangKerja(TbRuas r){
        var l=r.Lubang.First(l=>l.Jenis==TbBukaan.Kerja);float m=(l.Dari+l.Ke)/2,y=TbTanah(r.Di(m,0));
        var beton=new Sculpt{Cor=true};var baja=new Sculpt();var j=new Joinery();var akar=Group("GerbangKerja",Vector3.Zero);
        foreach(float s in new[]{l.Dari,l.Ke})TbBidang(beton,r.P(s,y-.4f,0),r.P(s,y-.4f,TbTebal),r.P(s,l.Sofit,TbTebal),r.P(s,l.Sofit,0),Tiga(r.U)*(s==l.Dari?1:-1),new("#8f8c81"));
        TbBidang(beton,r.P(l.Dari,y+.05f,0),r.P(l.Ke,y+.05f,0),r.P(l.Ke,y+.05f,TbTebal),r.P(l.Dari,y+.05f,TbTebal),Vector3.Up,new("#6f6c65"));
        // Four full-height turnstiles, then a roller door that opens by shift.
        for(int i=0;i<4;i++){
            float s=l.Dari+.85f+i*1.7f;
            foreach(int q in new[]{-1,1}){if(i>0&&q<0)continue;for(int k=0;k<9;k++)j.Beam(r.P(s+q*.85f,y+.1f,.15f+k*.18f),r.P(s+q*.85f,y+2.35f,.15f+k*.18f),.018f,"#8d9088",5);}
            j.Beam(r.P(s,y,.85f),r.P(s,y+2.4f,.85f),.05f,"#6b6e68",8);
            for(int a=0;a<3;a++){float t=a*Tau/3+.5f;for(float h=.3f;h<2.3f;h+=.26f)j.Beam(r.P(s,y+h,.85f),r.P(s+.72f*Cos(t),y+h,.85f+.72f*Sin(t)),.016f,"#a5a8a0",5);}
            TbBalok(baja,r,s+.52f,s+.76f,y+.95f,y+1.3f,-.12f,.12f,new("#2f3a3c"));TbBalok(baja,r,s+.58f,s+.70f,y+1.14f,y+1.22f,-.135f,-.12f,new("#b63723"));
        }
        TbBalok(baja,r,l.Dari,l.Ke,y+2.4f,y+2.62f,0,1.75f,new("#51564f"));
        for(float h=y;h<l.Sofit;h+=.28f)TbBalok(baja,r,l.Dari,l.Ke,h,h+.25f,3.2f,3.28f,new((int)((h-y)/.28f)%2==0?"#7b8078":"#6f746c"));
        // Lintel, canopy, issue counter.
        TbBalok(baja,r,l.Dari-.5f,l.Ke+.5f,l.Sofit-.1f,l.Sofit+1.2f,-.18f,0,new("#25423f"));
        TbBalok(baja,r,l.Dari-.6f,l.Ke+.6f,y+3.72f,y+3.84f,-5.2f,-.1f,new("#6e7a74"));
        foreach(float s in new[]{l.Dari-.45f,l.Ke+.45f})foreach(float d in new[]{-5f,-2.6f}){j.Beam(r.P(s,y,d),r.P(s,y+3.75f,d),.07f,"#56615c",8);tbPagar.Add((r.Di(s,d),r.Di(s,d)+Vector2.Down*.01f));}
        foreach(float s in new[]{l.Dari+.85f+.85f,l.Dari+.85f+.85f+1.7f,l.Dari+.85f+.85f+3.4f})TbJalurPagar(j,r.Di(s,-6.2f),r.Di(s,-.1f));
        TbJalurPagar(j,r.Di(l.Dari,-6.2f),r.Di(l.Dari,-.1f));TbJalurPagar(j,r.Di(l.Ke,-6.2f),r.Di(l.Ke,-.1f));
        TbBalok(baja,r,l.Ke+1.3f,l.Ke+3.5f,y+1.0f,y+2.0f,-.05f,.02f,new("#1f2a2c"));TbBalok(baja,r,l.Ke+1.1f,l.Ke+3.7f,y+.88f,y+1.0f,-.45f,0,new("#7b7f77"));
        for(int k=0;k<=11;k++)j.Beam(r.P(l.Ke+1.3f+.2f*k,y+1,-.08f),r.P(l.Ke+1.3f+.2f*k,y+2,-.08f),.012f,"#9a9d94",4);
        Authored(beton,Vector3.Zero,"#c9c6bb",akar,.13f,FinishKind.Concrete);Authored(baja,Vector3.Zero,"#c5c8bf",akar,.45f,FinishKind.Iron);Place(j,"#b9bcb2",akar,.4f,FinishKind.Iron);
        TbTanda(akar,r,m,l.Sofit+.68f,-.2f,"GERBANG KERJA",.62f,"#f1e7c4");TbTanda(akar,r,m,l.Sofit+.18f,-.2f,"KELUAR 04.30  •  KEMBALI SEBELUM 21.00",.24f,"#e5c65a");
        TbTanda(akar,r,l.Ke+2.4f,y+2.28f,-.03f,"LOKET IZIN KELUAR",.24f,"#26302f");TbTanda(akar,r,l.Dari-2.6f,y+2.5f,-.03f,"WAJIB: KTP • KARTU KERJA",.2f,"#26302f");
        TbTanda(akar,r,l.Dari-2.6f,y+2.15f,-.03f,"PENJAMIN: 1 ANGGOTA KELUARGA",.2f,"#8c2b1f");
        // The queue, and two guards at the head of it.
        void Orang(int id,Vector2 di,Vector2 hadap,Busana baju){
            var p=Warga.Buat(52000+id,22+(int)(30*Acak(id,431)),id%3==1);var f=Figure.Create(p,id<2?Kit.Everyday:Kit.Satchel,Condition.Well,baju);
            f.CollisionLayer=f.CollisionMask=0;world.AddChild(f);f.Position=GroundAt(di,.076f);f.Rotation=new(0,Atan2(hadap.X,hadap.Y),0);f.Pose(Activity.Stand,id*1.7f);f.Visible=false;tbOrang.Add((f,di));}
        Orang(0,r.Di(l.Dari-.95f,-1),-r.N,Busana.Jaket);Orang(1,r.Di(l.Ke+.95f,-1.3f),-r.N,Busana.Jaket);
        for(int k=0;k<8;k++)Orang(2+k,r.Di(l.Dari+.85f+(k%2)*1.7f,-.75f-(k/2)*1.15f-.3f*Acak(k,432)),r.N,k%3==2?Busana.Kuli:Busana.Biasa);
    }
    private void TbGerbangBarang(TbRuas r){
        var l=r.Lubang.First(l=>l.Jenis==TbBukaan.Barang);float m=(l.Dari+l.Ke)/2,y=TbTanah(r.Di(m,0));
        var beton=new Sculpt{Cor=true};var baja=new Sculpt();var j=new Joinery();var akar=Group("GerbangBarang",Vector3.Zero);
        foreach(float s in new[]{l.Dari,l.Ke})TbBidang(beton,r.P(s,y-.4f,0),r.P(s,y-.4f,TbTebal),r.P(s,l.Sofit,TbTebal),r.P(s,l.Sofit,0),Tiga(r.U)*(s==l.Dari?1:-1),new("#8f8c81"));
        for(int i=0;i<2;i++){float a=l.Dari+i*(l.Ke-l.Dari)/2,b=a+(l.Ke-l.Dari)/2-.05f;TbBalok(baja,r,a,b,y+.06f,l.Sofit,.8f,.95f,new("#6b4a3a"));
            for(float s=a+.15f;s<b;s+=.42f)TbBalok(baja,r,s,s+.16f,y+.1f,l.Sofit-.05f,.70f,.80f,new("#7a5644"));
            foreach(float h in new[]{1f,3f,5f})TbBalok(baja,r,a+.05f,b-.05f,y+h,y+h+.18f,.62f,.72f,new("#5a4034"));}
        for(int k=0;k<14;k++)TbBalok(baja,r,l.Dari+k*(l.Ke-l.Dari)/14,l.Dari+(k+1)*(l.Ke-l.Dari)/14,l.Sofit-.45f,l.Sofit,-.05f,0,new(k%2==0?"#d8b13c":"#2a2a28"));
        // Barrier arm across the carriageway; walkers can pass round its end.
        j.Beam(r.P(l.Dari-.6f,y,-4),r.P(l.Dari-.6f,y+1.15f,-4),.11f,"#d8b13c",8);for(int k=0;k<9;k++)j.Beam(r.P(l.Dari-.6f+k,y+1.05f,-4),r.P(l.Dari+.4f+k,y+1.05f,-4),.05f,k%2==0?"#b63723":"#e9e4cf",6);
        tbPagar.Add((r.Di(l.Dari-.6f,-4),r.Di(l.Dari+8.4f,-4)));
        Authored(beton,Vector3.Zero,"#c9c6bb",akar,.13f,FinishKind.Concrete);Authored(baja,Vector3.Zero,"#c9beb2",akar,.7f,FinishKind.Iron);Place(j,"#c9c6bb",akar,.4f,FinishKind.Iron);
        TbTanda(akar,r,m,l.Sofit+.75f,-.04f,"PINTU BARANG",.8f,"#26302f");TbTanda(akar,r,m,l.Sofit+.2f,-.04f,"TRUK 22.00 – 04.00   •   ORANG DILARANG IKUT",.3f,"#8c2b1f");
    }
    private static void TbTanda(Node3D akar,TbRuas r,float s,float y,float d,string isi,float tinggi,string warna){
        akar.AddChild(new Label3D{Text=isi,Position=r.P(s,y,d),Rotation=new(0,Atan2(-r.N.X,-r.N.Y),0),PixelSize=tinggi/64,FontSize=64,OutlineSize=0,Modulate=new Color(warna),VisibilityRangeEnd=100,AlphaCut=Label3D.AlphaCutMode.Discard,Shaded=true});
    }
    private void TbTulisan(){
        // Stencilled sector numbers and slogans every so often; the replies in
        // paint are what people could reach from the ground.
        string[] resmi=["DI LUAR MASIH BERACUN AKIBAT PERANG","ZONA STERIL  •  DILARANG BERHENTI","TEMBOK KUAT, UDARA SEHAT","DEMI KESELAMATAN ANDA"];
        string[] balas=["ANGINNYA DARI MANA, PAK","KOK KAWATNYA KE SINI?","SELAMAT DARI SIAPA","KAPAN DIBUKA"];
        float jarak=26;int n=0;
        foreach(var r in tbRuas){
            for(;jarak<r.L;jarak+=52,n++){
                var p=r.Di(jarak,0);if(r.Lubang.Any(l=>jarak>l.Dari-12&&jarak<l.Ke+12)||r.L<5)continue;
                float y=TbTanah(p);var akar=tbAtas.Where(t=>t.N==r.N).Select(t=>t.Atas).First();
                TbTanda(akar,r,jarak,10.2f,-.03f,$"SEKTOR {n+1:00}",1.5f,"#4c4f4b");
                if(n%2==0)TbTanda(akar,r,jarak,8.2f,-.03f,resmi[n/2%4],.95f,"#2d4f5c");
                if(n%3==1)TbTanda(world,r,jarak+3,y+1.35f,-.03f,balas[n/3%4],.42f,n%2==0?"#8c2b1f":"#23282a");
            }
            jarak-=r.L;
        }
        // The old arterial still points south, into concrete.
        var s=tbRuas[2];float di=(new Vector2(285.4f,850+TbSela)-s.A).Dot(s.U);
        TbTanda(world,s,di,4.3f,-.03f,"JALAN DITUTUP",1.1f,"#8c2b1f");TbTanda(world,s,di,3.4f,-.03f,"DEMI KESELAMATAN ANDA",.45f,"#26302f");
        var tiang=new Joinery();float t=GroundAt(new(292.6f,853)).Y;tiang.Plank(292.6f,t+1.6f,853,.10f,3.2f,.10f,"#6d6f68");tiang.Plank(292.6f,t+3.1f,852.93f,2.3f,.95f,.06f,"#245f46");Place(tiang,"#c9c6bb",world,.4f,FinishKind.Iron);
        world.AddChild(new Label3D{Text="PUSAT KOTA  4 KM\n↑",Position=new(292.6f,t+3.1f,852.88f),Rotation=new(0,PI,0),PixelSize=.0042f,FontSize=64,OutlineSize=0,Modulate=new("#f2efe0"),Shaded=true,VisibilityRangeEnd=60});
    }
    private void TbLahan(JsonElement map){
        // Ground under the setback, the wall and a cleared belt outside it.
        var tanah=new Sculpt();var steril=new Sculpt();var jalan=new Sculpt();var cat=new Joinery();
        float jauh=TbLuar+34;var coklat=new Color("#8d7352");
        void Alas(Sculpt s,float x0,float x1,float z0,float z1,float naik,Color w){
            // Split where the slope of the district begins and ends.
            float k=Kali(z0);var xs=new[]{x0,x1,k+9,k+9+5.6f/.023f}.Where(x=>x>=x0&&x<=x1).Distinct().Order().ToArray();
            for(int i=1;i<xs.Length;i++)TbBidang(s,GroundAt(new(xs[i-1],z0),naik),GroundAt(new(xs[i],z0),naik),GroundAt(new(xs[i],z1),naik),GroundAt(new(xs[i-1],z1),naik),Vector3.Up,w);
        }
        var pasir=new Color("#b9ab8c");
        foreach(var (dalam,luar) in new[]{(0f,-jauh),(850f,850+jauh)}){
            float z0=Min(dalam,luar),z1=Max(dalam,luar),k=Kali(dalam),t0=dalam==0?-TbSela-.2f:850,t1=dalam==0?0:850+TbSela+.2f,x0=k-75;
            Alas(tanah,x0-jauh,k-25,z0,z1,0,coklat);Alas(tanah,k,eastLimit+jauh,z0,z1,0,coklat);
            for(float x=x0-TbSela;x<k-25;x+=4)Alas(steril,x,Min(x+4,k-25),t0,t1,.03f,pasir.Darkened(.07f*Acak((int)x,441)));
            for(float x=k;x<eastLimit+TbSela+.2f;x+=4)Alas(steril,x,Min(x+4,eastLimit+TbSela+.2f),t0,t1,.03f,pasir.Darkened(.07f*Acak((int)x,442)));
        }
        for(int i=0;i<170;i++){
            float a=i*5,b=a+5;Vector3 T(float x,float z,float y)=>new(x,-5.6f+y,z);
            TbBidang(tanah,T(bend[i]-75-jauh,a,0),T(bend[i]-75,a,0),T(bend[i+1]-75,b,0),T(bend[i+1]-75-jauh,b,0),Vector3.Up,coklat);
            var w=pasir.Darkened(.05f+.08f*Acak(i,443));
            TbBidang(steril,T(TbBarat(a)-.3f,a,.03f),T(bend[i]-75.1f,a,.03f),T(bend[i+1]-75.1f,b,.03f),T(TbBarat(b)-.3f,b,.03f),Vector3.Up,w);
            TbBidang(steril,GroundAt(new(eastLimit,a),.03f),GroundAt(new(eastLimit+TbSela+.2f,a),.03f),GroundAt(new(eastLimit+TbSela+.2f,b),.03f),GroundAt(new(eastLimit,b),.03f),Vector3.Up,w);
        }
        // Streets that used to go on: each carriageway runs on until the wall.
        void Terus(Vector2 dari,Vector2 arah,float w){
            var n=arah.Orthogonal()*w*.5f;var ke=dari+arah*(TbSela+.1f);
            TbBidang(jalan,GroundAt(dari-n,.044f),GroundAt(dari+n,.044f),GroundAt(ke+n,.044f),GroundAt(ke-n,.044f),Vector3.Up,new(w>6?"#53575a":"#645f58"));
            if(w>6)for(int k=0;k<3;k++){var p=dari+arah*(1+k*2.4f);var q=p+arah*1.2f;var g=arah.Orthogonal()*.06f;TbBidang(jalan,GroundAt(p-g,.054f),GroundAt(p+g,.054f),GroundAt(q+g,.054f),GroundAt(q-g,.054f),Vector3.Up,new("#a79c84"));}
        }
        foreach(var row in map.GetProperty("roads").EnumerateArray()){
            float w=row[0].GetSingle();if(row[1].GetInt32()!=1||w<3.5f)continue;var v=ReadPairs(row[2]);
            foreach(var p in new[]{v[0],v[^1]}){
                if(p.Y<.01f)Terus(p,Vector2.Up,w);else if(p.Y>849.99f)Terus(p,Vector2.Down,w);
                else if(Abs(p.X-eastLimit)<.02f&&p.Y>5&&p.Y<845)Terus(p,Vector2.Right,w);
            }
        }
        // Low striped markers show where the cleared strip starts. No fence: the
        // strip works by being empty and overlooked.
        void Patok(Vector2 p){var g=GroundAt(p);for(int k=0;k<4;k++)cat.Plank(g.X,g.Y+.09f+k*.18f,g.Z,.13f,.18f,.13f,k%2==0?"#b63723":"#e9e4cf");}
        for(int z=8;z<850;z+=16){Patok(new(eastLimit+.55f,z));Patok(new(Kali(z)-75.6f,z));}
        foreach(float z in new[]{-.65f,850.65f})for(float x=Kali(z)-68;x<eastLimit;x+=16)if((x<Kali(z)-26||x>Kali(z)+1)&&Abs(x-TbBarangX)>8)Patok(new(x,z));
        Authored(tanah,Vector3.Zero,"#8a7050",world,.71f,FinishKind.Soil);Authored(steril,Vector3.Zero,"#cfc4aa",world,.55f,FinishKind.Soil);
        Authored(jalan,Vector3.Zero,"#ddd4c5",world,.7f,FinishKind.Asphalt);Place(cat,"#c9c6bb",world,.4f,FinishKind.Paint);
    }
    private void TbKamera(){
        if(!tembok||tbJauh==null)return;
        // In the isometric view the two sides nearest the lens are cut down to
        // their footing, the way houses are; the far sides keep their height.
        var mata=new Vector2(18,21).Normalized();
        foreach(var (n,arah) in tbAtas)n.Visible=firstPerson||arah.Dot(mata)<.05f;
        tbJauh.Visible=firstPerson;
        var env=Atmosphere;var kabut=env.FogLightColor*env.FogLightEnergy;kabut.A=1;tbSiluet!.SetShaderParameter("kabut",kabut);
        foreach(var (f,di) in tbOrang){bool dekat=di.DistanceTo(feet)<55;if(f.Visible!=dekat)f.Visible=dekat;if(dekat&&!stillWeather)f.Pose(Activity.Stand,idleTime+f.Position.Z);}
    }
    private string? TbNama(){
        if(!tembok||tbRuas.Count==0)return null;
        if(feet.DistanceTo(new(eastLimit+2,TbPintuZ))<8)return "GERBANG KERJA   •   Perlu kartu kerja dan penjamin";
        if(feet.Y<6&&Abs(feet.X-TbBarangX)<12)return "PINTU BARANG";
        if(feet.Y<8&&Abs(feet.X-Kali(0)+12.5f)<26)return "PINTU AIR HILIR";if(feet.Y>842&&Abs(feet.X-Kali(850)+12.5f)<26)return "PINTU AIR HULU";
        if(feet.X>eastLimit||feet.Y<0||feet.Y>850||feet.X<Kali(feet.Y)-75)return "KAKI TEMBOK";
        return null;
    }
    private int tbTuju=-1;
    private (string Nama,Vector2 Di,Vector2 Pandang)[] TbTempat()=>[
        ("Gerbang Kerja",new(eastLimit-8,TbPintuZ+1.5f),new(eastLimit+TbSela,TbPintuZ)),
        ("Pintu Air Hilir",new(Kali(9)+1.6f,9),new(Kali(0)-12,-TbSela)),
        ("Pintu Barang",new(TbBarangX-3,15),new(TbBarangX,-TbSela)),
        ("Pintu Air Hulu",new(Kali(842)+1.6f,842),new(Kali(850)-12,850+TbSela)),
        ("Jalan Buntu",new(285,833),new(285.4f,850+TbSela)),
        ("Tembok Barat",new(Kali(400)-74.2f,400),new(Kali(400)-90,372))];
    private void TbKunjung(int i){
        var t=TbTempat()[i];Arrive(0);LeaveHouse();feet=t.Di;lastBlock=new(-500,-500);StreamKota();walker.Position=GroundAt(feet,.08f);
        var d=feet.DirectionTo(t.Pandang);lookYaw=Atan2(-d.X,-d.Y);lookPitch=.16f;walker.Rotation=new(0,lookYaw+PI,0);
        foreach(var p in neighbours)p.Actor.Visible=false;KotaTrafikReset();BrgAlirkan(true);FsAlirkan(true);HidupReset();StreetCrowd(0);TkKerumunan(0);HidupLangkah(0);KotaCamera();
    }
    private Line2D? tbGaris;
    private void TbPeta(float skala){
        if(!tembok)return;
        if(tbGaris==null){
            tbGaris=new Line2D{Closed=true,Width=9,DefaultColor=new("#2b2d2e"),JointMode=Line2D.LineJointMode.Round,Points=tbRuas.Select(r=>r.Di(0,TbTebal*.5f)+new Vector2(480,25)).ToArray()};atlas.AddChild(tbGaris);
            foreach(var (p,w) in new[]{(new Vector2(eastLimit+TbSela+2,TbPintuZ),"#e5b52e"),(new(TbBarangX,-TbSela-2),"#e07b2c"),(new(Kali(0)-12.5f,-TbSela-2),"#3aa0c8"),(new(Kali(850)-12.5f,850+TbSela+2),"#3aa0c8")})
                tbGaris.AddChild(new Polygon2D{Polygon=Enumerable.Range(0,12).Select(i=>p+new Vector2(480,25)+10*new Vector2(Cos(i*Tau/12),Sin(i*Tau/12))).ToArray(),Color=new(w)});
            foreach(float z in KAJembatan){
                var a=new Vector2(Kali(z)+1.5f,z)+new Vector2(480,25);
                tbGaris.AddChild(new Line2D{Width=9,DefaultColor=new("#2b2d2e"),Points=[a,a+Vector2.Left*28]});tbGaris.AddChild(new Line2D{Width=5.5f,DefaultColor=new("#f0b04a"),Points=[a,a+Vector2.Left*28]});
            }
            kotaLegend.Text+="\nGaris jingga   Jembatan ke seberang\nHitam tebal   Tembok (T)\n● kuning   Gerbang Kerja\n● jingga   Pintu Barang\n● biru   Pintu Air";
        }
        tbGaris.Scale=Vector2.One*skala;
    }
}
