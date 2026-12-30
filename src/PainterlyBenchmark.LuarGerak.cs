using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

// Everything on the street front that moves: pendulums (signs, lamps, loose
// tin), washing as position-based cloth, and scraps of paper that glide.
public partial class PainterlyBenchmark
{
    // ---- wind ----------------------------------------------------------------
    // One breeze for all: the damped gust of Breeze.cs, broken up along the lane.
    private Vector3 LuAngin(Vector3 p){
        if(stillWeather&&!luUji)return Vector3.Zero;float t=luJam;
        float s=1.55f*Max(0,luUji?luAnginUji:windBend)*(1+.45f*Sin(t*1.7f+p.X*.35f+p.Z*.21f)+.35f*Sin(t*3.9f+p.Z*.83f-p.X*.4f)),a=.6f+.7f*Sin(t*.11f)+.5f*Sin(t*.9f+p.X*.11f);
        return new(s*Cos(a),.12f*s*Sin(t*2.7f+p.X),s*Sin(a));
    }
    private float luJam,luAnginUji=.6f;private bool luUji;

    // ---- pendulums -----------------------------------------------------------
    private sealed class Gantung(Node3D poros,int cara,float panjang,string nama,Bunyi suara){
        public readonly Node3D Poros=poros;public readonly int Cara=cara; // 0 top hinge, 1 arm hinge, 2 free cable
        public readonly float Panjang=panjang;public readonly string Nama=nama;public readonly Bunyi Suara=suara;
        public Vector3 Tengah;public Vector2 Batas=new(-1.1f,1.1f);public float Jari=.2f,Angin=1,Redam=.8f,X,Z,Vx,Vz,Diam;public Basis Asal=poros.Basis;
        public int Lampu;public bool Nyala,Pecah;public MeshInstance3D? Bohlam;public Vector3 Pusat=>Poros.ToGlobal(Tengah);
        public void Dorong(Vector3 lokal){if(Cara!=1)Vx+=lokal.Z/Panjang;if(Cara!=0)Vz-=lokal.X/Panjang;Diam=0;}
    }
    private Gantung LuAyun(LuRumah lu,Node3D root,Vector3 at,float yaw,int cara,float panjang,string nama,Bunyi suara){
        var n=Group("Ayun",at,root);n.Rotation=new(0,yaw,0);var g=new Gantung(n,cara,panjang,nama,suara){Tengah=new(0,-panjang,0)};lu.Ayun.Add(g);return g;
    }
    private readonly Dictionary<int,(bool nyala,bool pecah)> luLampu=new();
    private void LuLampu(LuRumah lu,Node3D root,Vector3 at,float yaw,int id,float kabel){
        var g=LuAyun(lu,root,at,yaw,2,kabel+.10f,"lampu",Bunyi.Kaca);g.Lampu=id;g.Jari=.13f;g.Angin=.55f;g.Tengah=new(0,-kabel-.10f,0);g.Batas=new(-.8f,.8f);
        (g.Nyala,g.Pecah)=luLampu.TryGetValue(id,out var l)?l:(Acak(id,1)<.68f,false);
        var c=new Cetakan();int tudung=(int)(Acak(id,2)*5);float y=-kabel;
        c.Putar(new(0,y-.045f,0),new("#1d1b1a"),0,.1f,8,(0,0),(.017f,0),(.017f,.04f),(.008f,.052f),(.003f,.07f),(.003f,kabel+.04f));
        if(tudung==0)c.Putar(new(0,y-.10f,0),new("#7fae8c"),0,.1f,11,(.078f,0),(.074f,.05f),(.05f,.085f),(.018f,.11f)); // cut drink bottle
        else if(tudung==1)c.Putar(new(0,y-.11f,0),new(Pilih(["#a8402e","#c8b24a","#5a7fa0"],id,3)),0,.1f,12,(.052f,0),(.052f,.10f),(.015f,.102f)); // milk tin
        else if(tudung==2)c.Putar(new(0,y-.07f,0),new(Pilih(["#2f5f52","#e0dccc","#7a3126"],id,3)),0,.1f,14,(.15f,0),(.13f,.028f),(.05f,.075f),(.018f,.10f)); // enamel dish
        else if(tudung==3)c.Putar(new(0,y-.085f,0),new("#b8925a"),0,.1f,9,(.10f,0),(.085f,.05f),(.045f,.10f),(.018f,.12f)); // old basket
        CetakPasang(c,g.Poros,"Tudung");
        var b=new Cetakan();var warna=Acak(id,4)<.72f?LuHangat:LuPutih;b.Putar(new(0,y-.155f,0),warna,.62f,Acak(id,5)<.12f?.95f:.2f,10,(0,0),(.018f,.004f),(.030f,.022f),(.033f,.042f),(.026f,.066f),(.015f,.090f),(.013f,.112f));
        g.Bohlam=CetakPasang(b,g.Poros,"Bohlam",false);LuTerang(g);LuCatat("lampu");
    }
    private static void LuTerang(Gantung g){if(g.Bohlam==null)return;g.Bohlam.Visible=!g.Pecah;g.Bohlam.SetInstanceShaderParameter("nyala",g.Nyala&&!g.Pecah?1f:0f);}
    private void LuSakelar(Gantung g){if(g.Pecah){BrgKatakan("Bohlamnya sudah pecah");return;}g.Nyala=!g.Nyala;luLampu[g.Lampu]=(g.Nyala,false);LuTerang(g);LuSuara(Bunyi.Plastik,g.Pusat,-14,2f);luCahayaKotor=true;}
    private void LuPecah(Gantung g){
        if(g.Pecah)return;g.Pecah=true;g.Nyala=false;luLampu[g.Lampu]=(false,true);LuTerang(g);LuSuara(Bunyi.Kaca,g.Pusat,-2,1.5f);luCahayaKotor=true;foreach(var o in pemain)o.Dengar(g.Pusat);
        for(int i=0;i<3;i++){var bit=new Benda(Brg.PecahanKaca,i,new(new Basis(Vector3.Up,i*2.1f),g.Pusat+new Vector3(Cos(i*2.1f),0,Sin(i*2.1f))*.05f),lantai){Sementara=true};if(brgPetak.TryGetValue(BrgSel(feet),out var p)){bit.Petak=p;p.Isi.Add(bit);}BrgHidupkan(bit,false);}
    }
    private void LuAyunLangkah(Gantung g,float dt){
        var at=g.Pusat;var angin=LuAngin(at);var lokal=g.Asal.Inverse()*angin;
        // whoever walks into it, and whatever is thrown at it
        foreach(var (kaki,v) in luTubuh){var d=new Vector2(at.X-kaki.X,at.Z-kaki.Z);if(at.Y-g.Jari<kaki.Y+1.72f && at.Y+g.Jari>kaki.Y && d.Length()<.24f+g.Jari*.6f){var o=d.LengthSquared()<1e-4f?Vector2.Right:d.Normalized();g.Dorong(g.Asal.Inverse()*(new Vector3(o.X,0,o.Y)*.5f+v*.5f)*Min(1,dt*9));}}
        for(int i=brgAktif.Count-1;i>=0;i--){var b=brgAktif[i];if(b.Laju.LengthSquared()<1.2f||b==pegang)continue;var c=b.T.Origin+b.T.Basis.Y*brgData[b.Jenis].Tinggi*.5f;if(c.DistanceSquaredTo(at)>Pow(g.Jari+brgData[b.Jenis].R,2))continue;
            g.Dorong(g.Asal.Inverse()*b.Laju*Min(1.2f,brgData[b.Jenis].Massa*1.6f)*Min(1,dt*14));if(g.Lampu!=0 && b.Laju.LengthSquared()>9)LuPecah(g);}
        if(g.Diam>1.2f && angin.LengthSquared()<.02f)return;
        float k=9.81f/g.Panjang,f=.9f*g.Angin/g.Panjang;int n=dt>.02f?2:1;float h=dt/n;
        for(int i=0;i<n;i++){
            if(g.Cara!=1){float a=-k*Sin(g.X)-g.Redam*g.Vx+f*lokal.Z*Abs(lokal.Z)*.55f;if(g.Cara==0)a-=.0f;g.Vx+=a*h;g.X+=g.Vx*h;
                float lo=g.Cara==0?Max(g.Batas.X,0):g.Batas.X;if(g.X<lo||g.X>g.Batas.Y){float laju=Abs(g.Vx)*g.Panjang;if(laju>.35f)LuSuara(g.Suara,at,-24+12*Min(1.6f,laju),g.Suara==Bunyi.Logam?.62f:1);g.X=Mathf.Clamp(g.X,lo,g.Batas.Y);g.Vx*=-.28f;if(Abs(g.Vx)<.12f)g.Vx=0;}}
            if(g.Cara!=0){float a=-k*Sin(g.Z)-g.Redam*g.Vz-f*lokal.X*Abs(lokal.X)*.55f;g.Vz+=a*h;g.Z+=g.Vz*h;if(Abs(g.Z)>g.Batas.Y){g.Z=Mathf.Clamp(g.Z,g.Batas.X,g.Batas.Y);g.Vz*=-.3f;LuSuara(g.Suara,at,-14,.9f);}}
        }
        g.Diam=Abs(g.Vx)+Abs(g.Vz)<.02f?g.Diam+dt:0;
        // +X tips the bottom outwards (+Z): rotation about local X is negative there
        g.Poros.Basis=g.Asal*new Basis(Vector3.Right,-g.X)*new Basis(Vector3.Back,g.Z)*Basis.Identity;
    }

    // ---- sounds --------------------------------------------------------------
    private float luDiamSuara;
    private void LuSuara(Bunyi b,Vector3 at,float db,float nada){
        if(luDiamSuara>luJam||at.DistanceSquaredTo(walker.Position)>400)return;luDiamSuara=luJam+.03f;luBunyiJumlah++;
        if(brgCorong.Count==0)for(int i=0;i<10;i++){var p=new AudioStreamPlayer3D{MaxDistance=26,UnitSize=3};world.AddChild(p);brgCorong.Add(p);}
        var s=brgCorong[brgCorongKe++%brgCorong.Count];s.Position=at;s.Stream=BrgGema(b);s.PitchScale=nada;s.VolumeDb=Mathf.Clamp(db,-32,2);s.Play();
    }
    private int luBunyiJumlah;

    // ---- lamplight near the player -------------------------------------------
    private readonly List<OmniLight3D> luCahaya=new();private bool luCahayaKotor=true;private float luCahayaJam;
    private void LuCahaya(float dt){
        luCahayaJam-=dt;if(luCahayaJam<=0||luCahayaKotor){luCahayaJam=.4f;luCahayaKotor=false;
            int max=tier==Tier.Low?2:tier==Tier.Medium?4:7;while(luCahaya.Count<max){var l=new OmniLight3D{ShadowEnabled=false,OmniRange=3.4f,OmniAttenuation=.9f,LightSpecular=.15f,Visible=false};world.AddChild(l);luCahaya.Add(l);}
            luTerdekat.Clear();foreach(var r in luSemua)foreach(var g in r.Ayun)if(g.Lampu!=0&&g.Nyala&&g.Pusat.DistanceSquaredTo(walker.Position)<18*18)luTerdekat.Add(g);
            luTerdekat.Sort((a,b)=>a.Pusat.DistanceSquaredTo(walker.Position).CompareTo(b.Pusat.DistanceSquaredTo(walker.Position)));}
        for(int i=0;i<luCahaya.Count;i++){bool ada=i<luTerdekat.Count&&IsInstanceValid(luTerdekat[i].Poros);luCahaya[i].Visible=ada;if(!ada)continue;var g=luTerdekat[i];
            luCahaya[i].Position=g.Pusat+Vector3.Down*.06f+g.Asal.Z*.08f;luCahaya[i].LightColor=Acak(g.Lampu,4)<.72f?LuHangat:LuPutih;luCahaya[i].LightEnergy=.55f;}
    }
    private readonly List<Gantung> luTerdekat=new();

    // ---- washing -------------------------------------------------------------
    // Pegs sit where people peg that garment; the rest is left to gravity.
    private readonly record struct Pakaian(string Id,string Nama,float L,params float[] Jepit);
    private static readonly Pakaian[] LuPakaian=[
        new("kaosMerah","kaos",.58f,.33f,.67f),new("kaosGaris","kaos",.56f,.33f,.67f),new("kaosHijau","kaos",.58f,.33f,.67f),new("kaosPutih","kaos",.56f,.33f,.67f),new("kaosHitam","kaos",.60f,.33f,.67f),new("kaosSenja","kaos",.54f,.33f,.67f),
        new("sekolah","seragam sekolah",.48f,.36f,.64f),new("kotak","kemeja",.60f,.36f,.64f),new("batikCoklat","kemeja batik",.60f,.36f,.64f),new("koko","baju koko",.62f,.36f,.64f),
        new("jeans","celana jins",.44f,.16f,.84f),new("celanaSD","celana sekolah",.40f,.16f,.84f),new("celanaCoklat","celana",.44f,.16f,.84f),new("kolor","kolor",.40f,.16f,.84f),
        new("sarung","sarung",.72f,.05f,.5f,.95f),new("sarungBiru","sarung",.72f,.05f,.5f,.95f),new("handuk","handuk",.50f,.06f,.94f),new("handukJingga","handuk",.50f,.06f,.94f),
        new("seprai","seprai",1.05f,.03f,.35f,.66f,.97f),new("jilbab","kerudung",.62f,.07f,.93f),new("daster","daster",.58f,.39f,.61f),new("rok","rok sekolah",.46f,.30f,.70f),new("jaket","jaket",.60f,.35f,.65f),new("bayi","baju bayi",.27f,.35f,.65f)];
    private const int LkX=8,LkY=10,LkN=(LkX+1)*(LkY+1);
    private sealed class Cucian{
        public required Pakaian P;public required int Id;public Vector3 A,B;public float L,T;public bool[] Pegang=[];public int Jatuh; // 0 pegged, 1 one peg, 2 on the ground
        public readonly Vector3[] Q=new Vector3[LkN],Lama=new Vector3[LkN];public float Lantai;public float Seed;public float Gerak;public Vector3 Pusat,Tembok,TembokN;
    }
    private sealed class Tali(Vector3 a,Vector3 b,LuRumah rumah){public readonly Vector3 A=a,B=b;public readonly LuRumah Rumah=rumah;public readonly List<Cucian> Isi=new();public MeshInstance3D? Diam;public bool Hidup;public Vector3 Tengah=>(A+B)*.5f;}
    private static readonly (int a,int b,float x,float y,float kaku)[] LkIkat=LkBuat();
    private static (int,int,float,float,float)[] LkBuat(){
        var l=new List<(int,int,float,float,float)>();int I(int x,int y)=>y*(LkX+1)+x;
        void T(int x,int y,int dx,int dy,float k){int X=x+dx,Y=y+dy;if(X>=0&&X<=LkX&&Y<=LkY)l.Add((I(x,y),I(X,Y),Abs(dx),dy,k));}
        for(int y=0;y<=LkY;y++)for(int x=0;x<=LkX;x++){T(x,y,1,0,1);T(x,y,0,1,1);T(x,y,1,1,.35f);T(x,y,-1,1,.35f);T(x,y,2,0,.10f);T(x,y,0,2,.10f);}
        return l.ToArray();
    }
    private static readonly int[] LkSegi=LkIndeks();
    private static int[] LkIndeks(){var l=new List<int>();for(int j=0;j<LkY;j++)for(int i=0;i<LkX;i++){int a=j*(LkX+1)+i,b=a+1,c=b+LkX+1,d=a+LkX+1;l.AddRange([d,a,b,d,b,c]);}return l.ToArray();}
    private readonly Dictionary<int,int> luJemur=new(); // what the player did to each garment

    private void LuTali(LuRumah lu,Vector3 a,Vector3 b,int seed,float isi,Joinery jepit){
        float len=a.DistanceTo(b);var t=new Tali(a,b,lu);Vector3 At(float s)=>a.Lerp(b,s)+Vector3.Down*(.05f*len*4*s*(1-s)*.5f);
        float x=.10f;for(int n=0;n<16;n++){
            var p=LuPakaian[(int)(Acak(seed,n+300)*LuPakaian.Length)%LuPakaian.Length];if(p.L>len-.2f-x)p=LuPakaian[(int)(Acak(seed,n+320)*6)];if(x+p.L>len-.08f)break;
            if(Acak(seed,n+340)<isi){
                var c=cetakPeta["kain."+p.Id];var k=new Cucian{P=p,Id=seed*16+n,A=At(x/len),B=At((x+p.L)/len),L=p.L,T=p.L*c.H/c.W,Seed=Acak(seed,n+360)};
                k.Pegang=p.Jepit.Select(_=>true).ToArray();k.Jatuh=luJemur.GetValueOrDefault(k.Id);if(k.Jatuh==1)k.Pegang[^1]=false;t.Isi.Add(k);
                foreach(float s in p.Jepit){var q=k.A.Lerp(k.B,s);jepit.Plank(q.X,q.Y-.012f,q.Z,.014f,.055f,.014f,Pilih(["#d8b06a","#d83a2e","#2f7fc4","#e8c83a","#4fa05a"],seed+n,381));}
                LkAwal(k);LuCatat("cucian");
            }
            x+=p.L+.03f+.12f*Acak(seed,n+400);
        }
        if(t.Isi.Count>0)lu.Jemuran.Add(t);
    }
    private Rect2 LkUv(Cucian k)=>cetakPeta["kain."+k.P.Id].Uv;
    private void LkAwal(Cucian k){
        // hung from the pegs with the slack bellied out a little, never flat as card
        var u=(k.B-k.A);var n=u.Cross(Vector3.Down).Normalized();bool lantai=k.Jatuh==2;
        for(int j=0;j<=LkY;j++)for(int i=0;i<=LkX;i++){float x=i/(float)LkX,y=j/(float)LkY;
            float dekat=k.P.Jepit.Min(q=>Abs(q-x));var p=k.A+u*x+Vector3.Down*(k.T*y*(1-.02f*y)+dekat*k.L*.35f*(1-y*.5f))+n*(.022f*Sin(x*9.5f+k.Seed*20)*(.3f+y)+.012f*Sin(y*6+k.Seed*9));
            k.Q[j*(LkX+1)+i]=k.Lama[j*(LkX+1)+i]=p;}
        k.Pusat=(k.A+k.B)*.5f+Vector3.Down*k.T*.5f;if(lantai)LkGeletak(k);
    }
    private void LkGeletak(Cucian k){ // already on the ground from an earlier visit
        var c=(k.A+k.B)*.5f;k.Lantai=GroundAt(new(c.X,c.Z),.075f).Y;for(int i=0;i<LkN;i++){int x=i%(LkX+1),y=i/(LkX+1);var p=c+new Vector3((x/(float)LkX-.5f)*k.L*.8f,0,(y/(float)LkY-.5f)*k.T*.7f);p.Y=k.Lantai+.012f+.014f*Sin(x*1.9f+k.Seed*9)*Sin(y*1.3f);k.Q[i]=k.Lama[i]=p;}k.Pusat=new(c.X,k.Lantai+.03f,c.Z);
    }
    private static Vector3 LkPaku(Cucian k,int m){return k.A.Lerp(k.B,.5f+(LkTitik(k,m)/(float)LkX-.5f)*.955f)+Vector3.Down*.008f;}
    private static int LkTitik(Cucian k,int m)=>Math.Clamp((int)Round(k.P.Jepit[m]*LkX),0,LkX);
    // Position-based cloth. Tethers to the pegs stop the weave from stretching.
    private void LkLangkah(Cucian k,float dt){
        if(k.Jatuh==2&&k.Gerak<.0004f&&!luTubuh.Any(t=>new Vector2(t.kaki.X-k.Pusat.X,t.kaki.Z-k.Pusat.Z).LengthSquared()<.36f)&&!luUji)return;
        var q=k.Q;var o=k.Lama;float sx=k.L/LkX,sy=k.T/LkY;var angin=LuAngin(k.Pusat);const float redam=.986f;
        for(int j=0;j<=LkY;j++)for(int i=0;i<=LkX;i++){int m=j*(LkX+1)+i;
            int a=i<LkX?m+1:m,b=i>0?m-1:m,c=j<LkY?m+LkX+1:m,d=j>0?m-LkX-1:m;var n=(q[a]-q[b]).Cross(q[c]-q[d]);float l=n.Length();n=l>1e-9f?n/l:Vector3.Zero;
            var v=(q[m]-o[m])/dt;float vn=(angin-v).Dot(n);var acc=Vector3.Down*9.81f+n*Mathf.Clamp(vn*Abs(vn)*3.6f,-40,40)+(angin-v)*.10f; // 0.18 kg/m2 cotton
            var p=q[m]+(q[m]-o[m])*redam+acc*dt*dt;o[m]=q[m];q[m]=p;}
        Span<bool> mati=stackalloc bool[LkN];for(int m=0;m<k.Pegang.Length;m++)if(k.Pegang[m]){int e=LkTitik(k,m);mati[e]=true;q[e]=LkPaku(k,m);} // pegged points have no give
        for(int it=0;it<11;it++)for(int z=0;z<LkIkat.Length;z++){
            var (a,b,x,y,kaku)=LkIkat[(it&1)==0?z:LkIkat.Length-1-z];if(kaku<.2f&&it>5)continue;var d=q[b]-q[a];float r=Sqrt(x*x*sx*sx+y*y*sy*sy),l=d.Length();if(l<1e-6f)continue;if(kaku<.2f&&l>r)continue;
            float wa=mati[a]?0:1,wb=mati[b]?0:1,w=wa+wb;if(w==0)continue;var g=d*((l-r)/l/w*kaku);q[a]+=g*wa;q[b]-=g*wb;
        }
        for(int m=0;m<k.Pegang.Length;m++)if(k.Pegang[m]){var s=LkPaku(k,m);int si=LkTitik(k,m);for(int e=0;e<LkN;e++){int i=e%(LkX+1),j=e/(LkX+1);float r=Sqrt((i-si)*(i-si)*sx*sx+j*j*sy*sy)*1.015f;var d=q[e]-s;float l=d.Length();if(l>r&&l>1e-6f)q[e]=s+d*(r/l);}}
        // Last word on stretch: walk away from the pegs, pulling each thread back to length.
        if(k.Jatuh!=2)for(int it=0;it<2;it++){
            for(int j=0;j<=LkY;j++)for(int i=0;i<LkX;i++){int e=j*(LkX+1)+i;var d=q[e+1]-q[e];float l=d.Length();if(l>sx*1.02f){float wa=mati[e]?0:1,wb=mati[e+1]?0:1;if(wa+wb>0){d*=(l-sx*1.02f)/l/(wa+wb);q[e]+=d*wa;q[e+1]-=d*wb;}}}
            for(int e=LkX+1;e<LkN;e++){var d=q[e]-q[e-LkX-1];float l=d.Length();if(l>sy*1.02f)q[e]-=d*((l-sy*1.02f)/l);}
        }
        foreach(var (kaki,v) in luTubuh){ // people brush past
            if(new Vector2(kaki.X-k.Pusat.X,kaki.Z-k.Pusat.Z).LengthSquared()>1.7f)continue;
            for(int e=0;e<LkN;e++){float y=q[e].Y-kaki.Y;if(y<-.02f||y>1.74f)continue;float r=y>1.45f?.15f:.25f;var d=new Vector2(q[e].X-kaki.X,q[e].Z-kaki.Z);float l=d.Length();if(l>r)continue;d=l<1e-4f?Vector2.Right:d/l;
                q[e]=new(kaki.X+d.X*r,q[e].Y,kaki.Z+d.Y*r);if(k.Jatuh==2)o[e]=q[e]-v*dt*.4f;}
        }
        foreach(var b in brgAktif){if(b.Laju.LengthSquared()<.3f&&b!=pegang)continue;float R=Max(.07f,brgData[b.Jenis].R);var c=b.T.Origin+b.T.Basis.Y*brgData[b.Jenis].Tinggi*.5f;if(c.DistanceSquaredTo(k.Pusat)>Pow(R+k.T,2))continue;
            for(int e=0;e<LkN;e++){var d=q[e]-c;float l=d.Length();if(l<R&&l>1e-5f)q[e]=c+d*(R/l);}}
        if(k.TembokN!=Vector3.Zero)for(int e=0;e<LkN;e++){float d=(q[e]-k.Tembok).Dot(k.TembokN);if(d<0){q[e]-=k.TembokN*d;o[e]=o[e].Lerp(q[e],.35f);}} // hung flat to a wall
        float gerak=0;var pusat=Vector3.Zero;
        for(int e=0;e<LkN;e++){if(k.Jatuh==2){float y=k.Lantai+.006f+.010f*(.5f+.5f*Sin(e*2.4f));if(q[e].Y<y){q[e].Y=y;o[e]=new(Mathf.Lerp(o[e].X,q[e].X,.7f),y,Mathf.Lerp(o[e].Z,q[e].Z,.7f));}}gerak+=q[e].DistanceSquaredTo(o[e]);pusat+=q[e];}
        k.Pusat=pusat/LkN;k.Gerak=gerak;
        if(!float.IsFinite(gerak)){k.Jatuh=0;k.Pegang=k.P.Jepit.Select(_=>true).ToArray();LkAwal(k);}
    }
    private void LkPakai(Cucian k){ // unpeg one side, let it fall, hang it again
        if(k.Jatuh==0){k.Pegang[^1]=false;for(int i=1;i+1<k.Pegang.Length;i++)k.Pegang[i]=false;k.Jatuh=1;LuSuara(Bunyi.Kayu,LkPaku(k,k.Pegang.Length-1),-12,2f);}
        else if(k.Jatuh==1){Array.Fill(k.Pegang,false);k.Jatuh=2;LuSuara(Bunyi.Kayu,LkPaku(k,0),-12,2f);
            var ray=PhysicsRayQueryParameters3D.Create(k.Pusat,k.Pusat+Vector3.Down*4,FsDunia);var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);k.Lantai=hit.Count>0?hit["position"].AsVector3().Y:GroundAt(new(k.Pusat.X,k.Pusat.Z),.07f).Y;k.Gerak=1;}
        else{k.Jatuh=0;Array.Fill(k.Pegang,true);LkAwal(k);LuSuara(Bunyi.Lunak,k.Pusat,-10,1.8f);}
        luJemur[k.Id]=k.Jatuh;
    }
    private readonly List<Cucian> luKain=new();private MeshInstance3D? luKainRupa;private Vector3[] lkV=[],lkN=[];private Vector2[] lkU=[],lkU2=[];private Color[] lkC=[];private int[] lkI=[];private float luSisa;
    private readonly Godot.Collections.Array lkLarik=new();
    private void LuKainLangkah(float dt){
        // Lines within a few strides are simulated; the rest keep a posed sheet.
        bool ubah=false;int jumlah=0;luUrut.Clear();
        foreach(var r in luSemua)foreach(var t in r.Jemuran)luUrut.Add((t.Tengah.DistanceTo(walker.Position),t));luUrut.Sort((a,b)=>a.d.CompareTo(b.d));
        int batas=tier==Tier.Low?16:tier==Tier.Medium?26:36;
        foreach(var (d,t) in luUrut){
            bool mau=d<(t.Hidup?13:11.5f) && jumlah+t.Isi.Count<=batas && (Abs(t.Tengah.Y-walker.Position.Y)<6);if(mau)jumlah+=t.Isi.Count;
            if(t.Diam==null){t.Diam=LuTaliDiam(t);ubah=true;}
            if(mau!=t.Hidup){t.Hidup=mau;ubah=true;if(!mau){t.Diam?.QueueFree();t.Diam=LuTaliDiam(t);}}
            if(t.Diam!=null)t.Diam.Visible=!t.Hidup;
        }
        if(ubah||luKainUbah){luKainUbah=false;luKain.Clear();foreach(var (_,t) in luUrut)if(t.Hidup)luKain.AddRange(t.Isi);LkSusun();}
        if(luKain.Count==0){if(luKainRupa!=null)luKainRupa.Visible=false;return;}
        const float h=1/60f;luSisa=Min(luSisa+dt,.05f);int n=0;while(luSisa>=h&&n++<3){luSisa-=h;foreach(var k in luKain)LkLangkah(k,h);}
        if(n==0)return;
        for(int c=0;c<luKain.Count;c++){var q=luKain[c].Q;int z=c*LkN;for(int j=0;j<=LkY;j++)for(int i=0;i<=LkX;i++){int m=j*(LkX+1)+i,a=i<LkX?m+1:m,b=i>0?m-1:m,e=j<LkY?m+LkX+1:m,f=j>0?m-LkX-1:m;lkV[z+m]=q[m];lkN[z+m]=(q[a]-q[b]).Cross(q[f]-q[e]).Normalized();}}
        if(luKainRupa==null){luKainRupa=new MeshInstance3D{Name="Cucian",Mesh=new ArrayMesh(),MaterialOverride=cetakBahan,CastShadow=GeometryInstance3D.ShadowCastingSetting.DoubleSided};world.AddChild(luKainRupa);}
        luKainRupa.Visible=true;var mesh=(ArrayMesh)luKainRupa.Mesh;mesh.ClearSurfaces();
        lkLarik[(int)Godot.Mesh.ArrayType.Vertex]=lkV;lkLarik[(int)Godot.Mesh.ArrayType.Normal]=lkN;mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles,lkLarik);
    }
    private readonly Cetakan luSerpihCetak=new();private bool luKainUbah;private readonly List<(float d,Tali t)> luUrut=new();
    private void LkSusun(){
        int c=luKain.Count;lkV=new Vector3[c*LkN];lkN=new Vector3[c*LkN];lkU=new Vector2[c*LkN];lkU2=new Vector2[c*LkN];lkC=new Color[c*LkN];lkI=new int[c*LkSegi.Length];
        for(int k=0;k<c;k++){var uv=LkUv(luKain[k]);var kode=Cetakan.Kode(Bh2.Kain,.15f+.5f*luKain[k].Seed,luKain[k].Seed,0);
            for(int m=0;m<LkN;m++){float x=(m%(LkX+1))/(float)LkX,y=(m/(LkX+1))/(float)LkY;lkU[k*LkN+m]=uv.Position+new Vector2(x,y)*uv.Size;lkU2[k*LkN+m]=new(x,1-y);lkC[k*LkN+m]=kode;}
            for(int m=0;m<LkSegi.Length;m++)lkI[k*LkSegi.Length+m]=LkSegi[m]+k*LkN;}
        lkLarik.Clear();lkLarik.Resize((int)Godot.Mesh.ArrayType.Max);lkLarik[(int)Godot.Mesh.ArrayType.TexUV]=lkU;lkLarik[(int)Godot.Mesh.ArrayType.TexUV2]=lkU2;lkLarik[(int)Godot.Mesh.ArrayType.Color]=lkC;lkLarik[(int)Godot.Mesh.ArrayType.Index]=lkI;
    }
    private MeshInstance3D? LuTaliDiam(Tali t){
        var c=new Cetakan();
        foreach(var k in t.Isi){var uv=LkUv(k);var q=k.Q;int o=c.V.Count;
            for(int j=0;j<=LkY;j+=2)for(int i=0;i<=LkX;i+=2){int m=j*(LkX+1)+i,a=i<LkX?m+1:m,b=i>0?m-1:m,e=j<LkY?m+LkX+1:m,f=j>0?m-LkX-1:m;float x=i/(float)LkX,y=j/(float)LkY;
                c.V.Add(q[m]);c.N.Add((q[a]-q[b]).Cross(q[f]-q[e]).Normalized());c.U.Add(uv.Position+new Vector2(x,y)*uv.Size);c.U2.Add(new(x,1-y));c.C.Add(Cetakan.Kode(Bh2.Kain,.15f+.5f*k.Seed,k.Seed,k.Jatuh==2?0:y*.8f));}
            const int X=LkX/2+1;for(int j=0;j<LkY/2;j++)for(int i=0;i<LkX/2;i++){int a=o+j*X+i;c.I.AddRange([a+X,a,a+1,a+X,a+1,a+X+1]);}}
        return CetakPasang(c,t.Rumah.Akar,"Cucian");
    }

    // ---- posters and the scraps they leave ------------------------------------
    private sealed class Tempel{public required int Id;public required string Cetak;public required Vector3 A,B,C,D;public required LuRumah Rumah;public Vector3 Pusat;public float Usia,Jari;public string Nama="";}
    private readonly Dictionary<int,float> luSobek=new();
    private void LuKertas(LuRumah r){
        r.Kertas?.QueueFree();r.Kertas=null;var c=new Cetakan();
        foreach(var t in r.Tempelan){float usia=luSobek.TryGetValue(t.Id,out var u)?u:t.Usia;if(usia>=1)continue;float s=Acak(t.Id,3),angkat=.004f+.030f*Max(0,usia-.25f);
            c.Lembar(t.Cetak,t.A,t.B,t.C,t.D,Bh2.Kertas,usia,s,3,4,(x,y)=>angkat*(Pow(1-y,3)*(s<.5f?x:1-x)+.5f*Pow(y,5)*(s<.5f?1-x:x)),(x,y)=>angkat*6*Pow(1-y,3)*(s<.5f?x:1-x));}
        r.Kertas=CetakPasang(c,r.Akar,"Kertas",false);
    }
    private void LuSobek(Tempel t){
        float u=luSobek.TryGetValue(t.Id,out var v)?v:t.Usia;u=u<.45f?.62f:u<.75f?.86f:1;luSobek[t.Id]=u;LuKertas(t.Rumah);LuSuara(Bunyi.Lunak,t.Pusat,-3,2.6f);
        var uv=cetakPeta[t.Cetak].Uv;var n=(t.B-t.A).Cross(t.D-t.A).Normalized();
        for(int i=0;i<(u>=1?6:4);i++){float x=Acak(t.Id+i,5),y=Acak(t.Id+i*3,6);
            luSerpih.Add(new Serpih{P=t.A.Lerp(t.B,x).Lerp(t.D.Lerp(t.C,x),y)+n*.05f,V=n*(.5f+.5f*x)+Vector3.Up*.6f,Sudut=Acak(t.Id+i,7)*Tau,Putar=(x-.5f)*8,Hadap=Atan2(n.X,n.Z)+(y-.5f)*1.6f,L=.045f+.05f*y,Uv=new(uv.Position+new Vector2(x*.72f,y*.72f)*uv.Size,uv.Size*.26f),Terbang=true,Seed=x});}
        if(luSerpih.Count>260)luSerpih.RemoveRange(0,luSerpih.Count-260);luSerpihKotor=true;
    }

    private sealed class Serpih{public Vector3 P,V;public float Sudut,Putar,Hadap,L,Seed,Umur;public Rect2 Uv;public bool Terbang;}
    private readonly List<Serpih> luSerpih=new();private readonly Dictionary<Vector2I,List<Serpih>> luSerpihSel=new();private MeshInstance3D? luSerpihRupa;private bool luSerpihKotor;private Vector2I luSerpihPusat=new(-9999,0);
    private readonly List<Serpih> luDekat=new();
    private List<Serpih> LuSerpihIsi(Vector2I k){
        if(luSerpihSel.TryGetValue(k,out var l))return l;l=luSerpihSel[k]=new();if(brgDinding.Count==0)BrgDindingBaca();
        var lo=TkSel(new Vector2(k.X*8,k.Y*8));var hi=TkSel(new Vector2(k.X*8+7.99f,k.Y*8+7.99f));var seen=new HashSet<Dinding>();
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++)if(brgDinding.TryGetValue(new(x,y),out var bin))foreach(var w in bin){
            if(w.Level!=0||w.Teras||!seen.Add(w))continue;var u=w.A.DirectionTo(w.B);var n=u.Orthogonal();float len=w.A.DistanceTo(w.B);
            for(float t=.1f;t<len;t+=.38f){int s=w.Seed*53+(int)(t*50);if(Acak(s,1)>.52f)continue;var p=w.A+u*t+n*(.05f+.75f*Acak(s,2)*Acak(s,3));if(BrgSel(p)!=k||KAV2WallMate(null!,p)!=null||TkIsiDi(p)!=null||BrgDiKali(p))continue;
                string id=CetakPilih(Acak(s,4)<.5f?"nota":"poster",s,5);var uv=cetakPeta[id].Uv;float e=.10f+.22f*Acak(s,6);
                l.Add(new Serpih{P=new(p.X,BrgPijak(p)+.005f+.002f*Acak(s,7),p.Y),Hadap=Acak(s,8)*Tau,L=.022f+.050f*Acak(s,9)*Acak(s,9),Seed=Acak(s,10),Uv=new(uv.Position+new Vector2(Acak(s,11)*(1-e),Acak(s,12)*(1-e))*uv.Size,uv.Size*e)});}
        }
        return l;
    }
    // A thin plate falls edge-on much faster than flat, and the same flow turns
    // it broadside again: that pair of terms alone gives the side-to-side glide.
    private void LuSerpihLangkah(Serpih s,float dt){
        var w=LuAngin(s.P);var maju=new Vector3(Sin(s.Hadap),0,Cos(s.Hadap));const int n=2;float h=dt/n;
        for(int i=0;i<n;i++){
            var t=maju*Cos(s.Sudut)+Vector3.Up*Sin(s.Sudut);var m=-maju*Sin(s.Sudut)+Vector3.Up*Cos(s.Sudut);var v=s.V-w*1.3f;float vt=v.Dot(t),vn=v.Dot(m);var sisi=v-t*vt-m*vn;
            s.V+=(Vector3.Down*9.81f-m*vn*(4+7*Abs(vn))-t*vt*(.6f+.5f*Abs(vt))-sisi*2)*h;s.Putar+=(-3.2f*s.Putar-26*vt*vn)*h;s.Putar=Mathf.Clamp(s.Putar,-22,22);s.Sudut+=s.Putar*h;s.P+=s.V*h;
        }
        s.Umur+=dt;var p=new Vector2(s.P.X,s.P.Z);float y=BrgDiKali(p)?-7.32f:BrgPijak(p)+.006f;
        if(KAV2WallMate(null!,p)!=null){s.P-=new Vector3(s.V.X,0,s.V.Z)*dt*2;s.V=new(-s.V.X*.3f,s.V.Y,-s.V.Z*.3f);}
        if(s.P.Y<y){s.P.Y=y;s.Terbang=false;s.Sudut=0;s.Putar=0;s.V=Vector3.Zero;}
    }
    private void LuSerpihSemua(float dt){
        var c=BrgSel(feet);if(c!=luSerpihPusat){luSerpihPusat=c;luDekat.Clear();for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)luDekat.AddRange(LuSerpihIsi(c+new Vector2I(i,j)));luSerpihKotor=true;}
        bool gerak=false;float hembus=stillWeather&&!luUji?0:Max(0,windBend-.72f);
        void Satu(Serpih s,int i){
            if(!s.Terbang){ // feet, wheels and gusts lift what lies loose
                foreach(var (kaki,v) in luTubuh){float laju=new Vector2(v.X,v.Z).Length();if(laju<.7f)continue;var d=new Vector2(s.P.X-kaki.X,s.P.Z-kaki.Z);float r=laju>3.5f?.95f:.30f;if(d.LengthSquared()<r*r&&Abs(s.P.Y-kaki.Y)<.4f){float a=Acak(i,(int)(luJam*9));if(a>.5f)continue;s.Terbang=true;s.V=v*.35f+new Vector3(d.X,0,d.Y)*1.2f+Vector3.Up*(.5f+.9f*a);s.Putar=(a-.25f)*30;s.Hadap=a*20;break;}}
                if(!s.Terbang&&hembus>0&&Acak(i,(int)(luJam*4)+17)<hembus*dt*.8f){s.Terbang=true;var w=LuAngin(s.P);s.V=w*.8f+Vector3.Up*(.5f+w.Length()*.35f);s.Putar=8;s.Hadap=Atan2(w.X,w.Z);}
            }
            if(s.Terbang){LuSerpihLangkah(s,dt);gerak=true;}
        }
        for(int i=0;i<luDekat.Count;i++)Satu(luDekat[i],i);for(int i=0;i<luSerpih.Count;i++)Satu(luSerpih[i],i+7000);
        if(!gerak&&!luSerpihKotor)return;luSerpihKotor=false;
        var m=luSerpihCetak;m.Kosongkan();for(int n=0;n<luDekat.Count+luSerpih.Count;n++){var s=n<luDekat.Count?luDekat[n]:luSerpih[n-luDekat.Count];if(s.P.DistanceSquaredTo(walker.Position)>14*14)continue;
            var f=new Vector3(Sin(s.Hadap),0,Cos(s.Hadap));var t=(f*Cos(s.Sudut)+Vector3.Up*Sin(s.Sudut))*s.L;var e=f.Cross(Vector3.Up)*s.L*(.7f+.6f*s.Seed);float g=s.L*.28f*(s.Seed-.2f);
            m.Lembar(s.Uv,s.P-t-e,s.P-t+e,s.P+t+e,s.P+t-e,Bh2.Kertas,.24f,s.Seed,2,2,(x,y)=>g*(1-4*(x-.5f)*(x-.5f))*(.4f+y));}
        if(luSerpihRupa==null){luSerpihRupa=new MeshInstance3D{Name="Serpihan",MaterialOverride=cetakBahan,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};world.AddChild(luSerpihRupa);}
        luSerpihRupa.Mesh??=new ArrayMesh();m.Ulang((ArrayMesh)luSerpihRupa.Mesh); // one mesh, refilled: a new one each step piles up in video memory
    }

    // ---- frame ---------------------------------------------------------------
    private readonly List<(Vector3 kaki,Vector3 v)> luTubuh=new();private readonly Dictionary<ulong,Vector3> luTubuhLama=new();private readonly HashSet<ulong> luTubuhAda=new();private double luMs;private int luMsN;
    private void LuBersih(){for(int i=luSemua.Count-1;i>=0;i--)if(!IsInstanceValid(luSemua[i].Akar)||luSemua[i].Akar.IsQueuedForDeletion()){luSemua.RemoveAt(i);luKainUbah=luCahayaKotor=true;}}
    private void LuLangkah(float dt){
        long jam=System.Diagnostics.Stopwatch.GetTimestamp();luJam+=dt;
        LuBersih();if(dt<=0)return;
        luTubuh.Clear();luTubuhAda.Clear();
        foreach(var (who,b) in fsOrang){if(!IsInstanceValid(who)||b.GlobalPosition.DistanceSquaredTo(walker.Position)>13*13)continue;var k=who.GlobalPosition;ulong id=who.GetInstanceId();var v=luTubuhLama.TryGetValue(id,out var l)?(k-l)/dt:Vector3.Zero;if(v.LengthSquared()>150)v=Vector3.Zero;luTubuhLama[id]=k;luTubuhAda.Add(id);luTubuh.Add((k,v));}
        if(luTubuhLama.Count>luTubuhAda.Count+40)foreach(var id in luTubuhLama.Keys.Where(k=>!luTubuhAda.Contains(k)).ToArray())luTubuhLama.Remove(id);
        foreach(var r in luSemua)foreach(var g in r.Ayun)if(g.Poros.GlobalPosition.DistanceSquaredTo(walker.Position)<16*16)LuAyunLangkah(g,Min(dt,.05f));
        LuKainLangkah(Min(dt,.05f));LuSerpihSemua(Min(dt,.05f));LuCahaya(dt);
        luMs+=System.Diagnostics.Stopwatch.GetElapsedTime(jam).TotalMilliseconds;luMsN++;
    }

    // ---- hands ---------------------------------------------------------------
    private object? LuIncar(){
        LuBersih();if(Indoors||pegang!=null||dudukDi!=null)return null;
        var from=firstPerson?camera.GlobalPosition:walker.Position+Vector3.Up*1.3f;var dir=firstPerson?-camera.GlobalBasis.Z:walker.Basis.Z;object? best=null;float skor=float.MaxValue;
        void Coba(object o,Vector3 c,float r,float ekstra=0){var to=c-from;float d=to.Length();if(d>2.35f+r)return;float s;
            if(firstPerson){float maju=to.Dot(dir);if(maju<.12f)return;float lepas=(to-dir*maju).Length();if(lepas>r+.05f)return;s=lepas/(r+.05f)+maju*.12f+ekstra;}
            else{var h=new Vector2(to.X,to.Z);if(h.Length()>1.5f+r||h.Normalized().Dot(new Vector2(dir.X,dir.Z))<.45f)return;s=d+ekstra;}
            if(s<skor){skor=s;best=o;}}
        foreach(var r in luSemua){
            if(!r.Akar.Visible)continue;
            foreach(var g in r.Ayun)if(g.Poros.GlobalPosition.DistanceSquaredTo(from)<16)Coba(g,g.Pusat,g.Jari,g.Lampu!=0?-.35f:0);
            foreach(var t in r.Tempelan)if(t.Pusat.DistanceSquaredTo(from)<9 && (luSobek.TryGetValue(t.Id,out var u)?u:t.Usia)<1)Coba(t,t.Pusat,t.Jari*.8f,.1f);
        }
        foreach(var k in luKain)if(k.Pusat.DistanceSquaredTo(from)<16)Coba(k,k.Pusat,k.Jatuh==2?.3f:Min(.42f,k.T*.5f));
        if(best!=null && BrgIncar() is {} b){ // goods in front of the wall win when they are closer to the crosshair
            var to=b.T.Origin+b.T.Basis.Y*brgData[b.Jenis].Tinggi*.5f-from;float maju=to.Dot(dir),lepas=(to-dir*maju).Length();if(firstPerson?lepas/(brgData[b.Jenis].R+.05f)+maju*.12f<skor:to.Length()<skor)return null;}
        return best;
    }
    private string LuPetunjuk()=>brgPesanWaktu>0?"":LuIncar() switch{
        Gantung{Lampu:not 0} g=>g.Pecah?"   •   Lampu pecah    Klik/G  Ayun":$"   •   Lampu:  F  {(g.Nyala?"Matikan":"Nyalakan")}    Klik/G  Ayun",
        Gantung g=>$"   •   {char.ToUpper(g.Nama[0])+g.Nama[1..]}:  Klik/G  "+(g.Nama=="lembar lepas"?"Gebrak":"Ayun"),
        Tempel t=>$"   •   {char.ToUpper(t.Nama[0])+t.Nama[1..]}:  F  Sobek",
        Cucian k=>$"   •   {char.ToUpper(k.P.Nama[0])+k.P.Nama[1..]}:  F  "+(k.Jatuh switch{0=>"Lepas jepitan",1=>"Turunkan",_=>"Jemur lagi"})+(k.Jatuh<2?"    Klik/G  Kibaskan":""),_=>""};
    private bool LuPakai(bool ambil){
        if(LuIncar() is not {} o)return false;var dir=BrgArah();
        switch(o){
            case Gantung g when ambil&&g.Lampu!=0:LuSakelar(g);return true;
            case Gantung g:var l=g.Asal.Inverse()*new Vector3(dir.X,0,dir.Z);
                if(g.Cara==0){g.Vx+=3.4f;g.Diam=0;if(g.Nama=="lembar lepas")foreach(var p in pemain)p.Dengar(g.Pusat);LuSuara(g.Suara,g.Pusat,-5,g.Suara==Bunyi.Logam?.6f:1);}else g.Dorong(l*(g.Lampu!=0?.9f:1.9f));if(!ambil)kick=.45f;return true;
            case Tempel t:LuSobek(t);return true;
            case Cucian k when ambil:LkPakai(k);return true;
            case Cucian k:if(k.Jatuh==2)return false;for(int i=0;i<LkN;i++)k.Lama[i]-=dir*(.045f+.03f*Sin(i*.7f));kick=.45f;return true;
        }
        return false;
    }
}
