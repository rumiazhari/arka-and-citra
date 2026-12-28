using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Catalogue of loose household goods. Each entry is a metric model, a set of
// convex collision parts and a mass; the solver derives centre of mass and
// inertia from the parts. Local origin: middle of the footprint, on the floor.
public partial class PainterlyBenchmark
{
    private enum Brg {
        KursiPlastik,KursiKayu,BangkuPlastik,BangkuPanjang,MejaKayu,MejaPlastik,LemariRusak,RakKayu,KasurBekas,SofaBekas,
        KipasAngin,TvTabung,KulkasRusak,MesinCuci,Radio,PenanakNasi,KomporGas,MesinJahit,
        Ember,Baskom,Jerigen,Galon,TabungGas,Drum,KratBotol,Keranjang,Kardus,Karung,KarungPasir,Panci,Wajan,Ceret,Gelas,Piring,Termos,BotolPlastik,BotolKaca,Kaleng,Toples,
        PotTanah,PotKaleng,PotCabai,VasBunga,LidahMertua,PotGantung,
        SengBekas,BanBekas,Velg,Pipa,Balok,Papan,Bata,Batako,BatuKali,Genteng,GulunganKabel,MesinRongsok,Besi,PecahanTanah,PecahanKaca,
        KantongSampah,Bungkus,Koran,GelasPlastik,KulitPisang,Kotoran,DaunKering,Styrofoam,TongSampah,
        KainTergeletak,Sandal,Bantal,TikarGulung,
        SapuLidi,Sekop,Palu,Gayung,Tangga,GerobakDorong,KotakPerkakas,
        MejaCatur,PapanCatur,Bidak,Bola,Boneka,SepedaAnak,KurunganAyam,Helm,Payung,Motor,Sutil,Handuk
    }
    private enum Bunyi { Plastik, Kayu, Logam, Kaca, Batu, Lunak }
    private const uint FsDunia=1,FsBerat=2,FsRingan=4,FsRendah=8,FsOrang=16,FsKendaraan=32,FsHelai=64,FsTangan=128;
    private sealed record BrgJenis(float Massa,FinishKind Bahan,uint Lapis,float R,float Tinggi,Bunyi Suara,int Ragam=3){
        public float Duduk,Meja,Licin=.55f,Pantul=.08f,Panjang;
        public bool Pecah,Sampah,Angkut,Sandar,Apung,Tertib;
    }
    private static readonly Dictionary<Brg,BrgJenis> brgData=new(){
        [Brg.KursiPlastik]=new(2.7f,FinishKind.Paint,FsBerat,.25f,.80f,Bunyi.Plastik,5){Duduk=.42f,Licin=.42f,Apung=true,Tertib=true},
        [Brg.KursiKayu]=new(5.2f,FinishKind.Wood,FsBerat,.25f,.86f,Bunyi.Kayu){Duduk=.44f,Apung=true,Tertib=true},
        [Brg.BangkuPlastik]=new(.95f,FinishKind.Paint,FsBerat,.17f,.40f,Bunyi.Plastik,5){Duduk=.40f,Licin=.42f,Apung=true,Tertib=true,Angkut=true},
        [Brg.BangkuPanjang]=new(11,FinishKind.Wood,FsBerat,.20f,.43f,Bunyi.Kayu){Duduk=.43f,Panjang=1.25f,Apung=true,Tertib=true},
        [Brg.MejaKayu]=new(14,FinishKind.Wood,FsBerat,.42f,.72f,Bunyi.Kayu){Meja=.72f,Apung=true,Tertib=true},
        [Brg.MejaPlastik]=new(5.5f,FinishKind.Paint,FsBerat,.38f,.68f,Bunyi.Plastik,4){Meja=.68f,Licin=.42f,Apung=true,Tertib=true},
        [Brg.LemariRusak]=new(34,FinishKind.Wood,FsBerat,.32f,1.55f,Bunyi.Kayu){Apung=true},
        [Brg.RakKayu]=new(9,FinishKind.Wood,FsBerat,.28f,1.05f,Bunyi.Kayu){Apung=true},
        [Brg.KasurBekas]=new(9,FinishKind.Fabric,FsBerat,.16f,1.75f,Bunyi.Lunak){Sandar=true,Licin=.9f,Apung=true,Panjang=.85f},
        [Brg.SofaBekas]=new(27,FinishKind.Fabric,FsBerat,.42f,.74f,Bunyi.Lunak){Duduk=.39f,Licin=.8f},
        [Brg.KipasAngin]=new(3.4f,FinishKind.Paint,FsBerat,.19f,.98f,Bunyi.Logam),
        [Brg.TvTabung]=new(15,FinishKind.Paint,FsBerat,.27f,.45f,Bunyi.Plastik){Angkut=true},
        [Brg.KulkasRusak]=new(38,FinishKind.Paint,FsBerat,.31f,1.28f,Bunyi.Logam),
        [Brg.MesinCuci]=new(24,FinishKind.Paint,FsBerat,.33f,.86f,Bunyi.Plastik),
        [Brg.Radio]=new(1.8f,FinishKind.Paint,FsRingan,.13f,.20f,Bunyi.Plastik),
        [Brg.PenanakNasi]=new(2.4f,FinishKind.Paint,FsRingan,.15f,.27f,Bunyi.Logam),
        [Brg.KomporGas]=new(6.5f,FinishKind.Iron,FsRendah,.30f,.15f,Bunyi.Logam),
        [Brg.MesinJahit]=new(26,FinishKind.Iron,FsBerat,.36f,.98f,Bunyi.Logam),
        [Brg.Ember]=new(.75f,FinishKind.Paint,FsRingan,.15f,.27f,Bunyi.Plastik,5){Angkut=true,Apung=true,Licin=.4f},
        [Brg.Baskom]=new(.65f,FinishKind.Paint,FsRingan,.22f,.15f,Bunyi.Plastik,5){Angkut=true,Apung=true,Licin=.4f},
        [Brg.Jerigen]=new(4.5f,FinishKind.Paint,FsBerat,.16f,.40f,Bunyi.Plastik,4){Angkut=true,Apung=true},
        [Brg.Galon]=new(8,FinishKind.Paint,FsBerat,.15f,.49f,Bunyi.Plastik,2){Angkut=true,Apung=true,Tertib=true},
        [Brg.TabungGas]=new(7.6f,FinishKind.Paint,FsBerat,.14f,.34f,Bunyi.Logam,2){Angkut=true,Tertib=true},
        [Brg.Drum]=new(19,FinishKind.Iron,FsBerat,.29f,.87f,Bunyi.Logam,4),
        [Brg.KratBotol]=new(9,FinishKind.Paint,FsBerat,.24f,.30f,Bunyi.Kaca,3){Angkut=true},
        [Brg.Keranjang]=new(1.3f,FinishKind.Paint,FsBerat,.24f,.31f,Bunyi.Plastik,4){Angkut=true,Apung=true},
        [Brg.Kardus]=new(1.5f,FinishKind.Fabric,FsBerat,.24f,.33f,Bunyi.Lunak,4){Angkut=true,Apung=true},
        [Brg.Karung]=new(21,FinishKind.Fabric,FsBerat,.24f,.62f,Bunyi.Lunak,4){Angkut=true,Licin=.8f},
        [Brg.KarungPasir]=new(24,FinishKind.Fabric,FsRendah,.32f,.17f,Bunyi.Lunak,2){Licin=.9f},
        [Brg.Panci]=new(.9f,FinishKind.Iron,FsRingan,.15f,.19f,Bunyi.Logam),
        [Brg.Wajan]=new(1.2f,FinishKind.Iron,FsRingan,.19f,.11f,Bunyi.Logam,1),
        [Brg.Ceret]=new(.8f,FinishKind.Iron,FsRingan,.12f,.24f,Bunyi.Logam),
        [Brg.Gelas]=new(.24f,FinishKind.Glass,FsRingan,.036f,.115f,Bunyi.Kaca,4){Pecah=true},
        [Brg.Piring]=new(.32f,FinishKind.Ceramic,FsRingan,.105f,.026f,Bunyi.Kaca,3){Pecah=true},
        [Brg.Termos]=new(1.4f,FinishKind.Paint,FsRingan,.075f,.35f,Bunyi.Logam,4),
        [Brg.BotolPlastik]=new(.05f,FinishKind.Glass,FsRingan,.036f,.23f,Bunyi.Plastik,4){Sampah=true,Apung=true,Pantul=.25f},
        [Brg.BotolKaca]=new(.42f,FinishKind.Glass,FsRingan,.034f,.24f,Bunyi.Kaca,3){Pecah=true,Sampah=true},
        [Brg.Kaleng]=new(.09f,FinishKind.Iron,FsRingan,.034f,.12f,Bunyi.Logam,5){Sampah=true,Apung=true,Pantul=.2f},
        [Brg.Toples]=new(.8f,FinishKind.Glass,FsRingan,.075f,.21f,Bunyi.Kaca,3){Pecah=true},
        [Brg.PotTanah]=new(5.2f,FinishKind.Paint,FsBerat,.17f,.72f,Bunyi.Batu,6){Pecah=true,Tertib=true,Angkut=true},
        [Brg.PotKaleng]=new(2.8f,FinishKind.Iron,FsBerat,.12f,.55f,Bunyi.Logam,6){Tertib=true,Angkut=true},
        [Brg.PotCabai]=new(2.1f,FinishKind.Fabric,FsBerat,.11f,.62f,Bunyi.Lunak,4){Tertib=true,Angkut=true},
        [Brg.VasBunga]=new(1.6f,FinishKind.Ceramic,FsRingan,.085f,.52f,Bunyi.Kaca,5){Pecah=true,Tertib=true},
        [Brg.LidahMertua]=new(4.4f,FinishKind.Paint,FsBerat,.15f,.75f,Bunyi.Batu,3){Pecah=true,Tertib=true,Angkut=true},
        [Brg.PotGantung]=new(1.1f,FinishKind.Paint,FsRingan,.12f,.30f,Bunyi.Plastik,3),
        [Brg.SengBekas]=new(4.6f,FinishKind.Zinc,FsBerat,.06f,1.45f,Bunyi.Logam,5){Sandar=true,Panjang=.74f},
        [Brg.BanBekas]=new(6.8f,FinishKind.Rubber,FsRendah,.29f,.17f,Bunyi.Lunak,2){Licin=.95f,Pantul=.45f,Apung=true},
        [Brg.Velg]=new(2.1f,FinishKind.Iron,FsBerat,.05f,.62f,Bunyi.Logam,2){Sandar=true,Panjang=.62f},
        [Brg.Pipa]=new(1.6f,FinishKind.Paint,FsRingan,.04f,1.9f,Bunyi.Plastik,3){Sandar=true,Apung=true,Panjang=.08f},
        [Brg.Balok]=new(4.2f,FinishKind.Wood,FsBerat,.05f,1.7f,Bunyi.Kayu,4){Sandar=true,Apung=true,Panjang=.10f},
        [Brg.Papan]=new(3.4f,FinishKind.Wood,FsBerat,.04f,1.6f,Bunyi.Kayu,6){Sandar=true,Apung=true,Panjang=.24f},
        [Brg.Bata]=new(1.9f,FinishKind.Brick,FsRendah,.11f,.052f,Bunyi.Batu,3){Licin=.8f},
        [Brg.Batako]=new(9.5f,FinishKind.Concrete,FsRendah,.20f,.19f,Bunyi.Batu,2){Licin=.8f},
        [Brg.BatuKali]=new(6,FinishKind.Concrete,FsRendah,.14f,.17f,Bunyi.Batu,5){Licin=.85f},
        [Brg.Genteng]=new(1.3f,FinishKind.Clay,FsRendah,.16f,.045f,Bunyi.Batu,3){Pecah=true},
        [Brg.GulunganKabel]=new(2.2f,FinishKind.Rubber,FsRingan,.21f,.10f,Bunyi.Lunak,3){Licin=.8f},
        [Brg.MesinRongsok]=new(23,FinishKind.Iron,FsBerat,.25f,.40f,Bunyi.Logam,2),
        [Brg.Besi]=new(3.2f,FinishKind.Iron,FsRendah,.04f,1.5f,Bunyi.Logam,3){Sandar=true,Panjang=.12f},
        [Brg.PecahanTanah]=new(.16f,FinishKind.Clay,FsRingan,.05f,.03f,Bunyi.Batu,4){Sampah=true},
        [Brg.PecahanKaca]=new(.05f,FinishKind.Glass,FsRingan,.035f,.012f,Bunyi.Kaca,4){Sampah=true},
        [Brg.KantongSampah]=new(2.6f,FinishKind.Rubber,FsBerat,.19f,.40f,Bunyi.Lunak,5){Apung=true,Licin=.75f,Angkut=true},
        [Brg.Bungkus]=new(.012f,FinishKind.Fabric,FsHelai,.07f,.02f,Bunyi.Lunak,8){Sampah=true,Apung=true,Licin=.8f},
        [Brg.Koran]=new(.05f,FinishKind.Fabric,FsHelai,.16f,.02f,Bunyi.Lunak,3){Sampah=true,Apung=true,Licin=.8f},
        [Brg.GelasPlastik]=new(.02f,FinishKind.Glass,FsRingan,.038f,.10f,Bunyi.Plastik,4){Sampah=true,Apung=true,Pantul=.2f},
        [Brg.KulitPisang]=new(.05f,FinishKind.Fabric,FsHelai,.09f,.03f,Bunyi.Lunak,2){Sampah=true,Licin=.15f},
        [Brg.Kotoran]=new(.08f,FinishKind.Soil,FsHelai,.06f,.03f,Bunyi.Lunak,3){Sampah=true,Licin=.95f},
        [Brg.DaunKering]=new(.006f,FinishKind.Leaf,FsHelai,.07f,.02f,Bunyi.Lunak,4){Sampah=true,Apung=true,Licin=.7f},
        [Brg.Styrofoam]=new(.03f,FinishKind.Paint,FsRingan,.10f,.07f,Bunyi.Lunak,2){Sampah=true,Apung=true,Pantul=.2f},
        [Brg.TongSampah]=new(4.2f,FinishKind.Paint,FsBerat,.24f,.62f,Bunyi.Plastik,4){Apung=true,Tertib=true},
        [Brg.KainTergeletak]=new(.35f,FinishKind.Fabric,FsHelai,.24f,.05f,Bunyi.Lunak,8){Licin=.95f},
        [Brg.Sandal]=new(.12f,FinishKind.Rubber,FsRingan,.10f,.05f,Bunyi.Lunak,8){Apung=true,Licin=.8f},
        [Brg.Bantal]=new(.7f,FinishKind.Fabric,FsRingan,.25f,.13f,Bunyi.Lunak,4){Apung=true,Licin=.9f},
        [Brg.TikarGulung]=new(1.4f,FinishKind.Fabric,FsRingan,.07f,1.15f,Bunyi.Lunak,3){Sandar=true,Panjang=.14f},
        [Brg.SapuLidi]=new(.6f,FinishKind.Wood,FsRingan,.06f,1.25f,Bunyi.Kayu,2){Sandar=true,Apung=true,Panjang=.16f},
        [Brg.Sekop]=new(2.2f,FinishKind.Iron,FsRingan,.06f,1.15f,Bunyi.Logam,2){Sandar=true,Panjang=.22f},
        [Brg.Palu]=new(.7f,FinishKind.Iron,FsRingan,.14f,.04f,Bunyi.Logam,1),
        [Brg.Gayung]=new(.18f,FinishKind.Paint,FsRingan,.12f,.11f,Bunyi.Plastik,4){Apung=true},
        [Brg.Tangga]=new(8.5f,FinishKind.Wood,FsBerat,.06f,2.3f,Bunyi.Kayu,2){Sandar=true,Apung=true,Panjang=.42f},
        [Brg.GerobakDorong]=new(17,FinishKind.Iron,FsBerat,.45f,.62f,Bunyi.Logam,3){Panjang=.7f},
        [Brg.KotakPerkakas]=new(5,FinishKind.Iron,FsRendah,.22f,.24f,Bunyi.Logam,3){Angkut=true},
        [Brg.MejaCatur]=new(8.5f,FinishKind.Wood,FsBerat,.30f,.60f,Bunyi.Kayu,2){Meja=.60f,Tertib=true},
        [Brg.PapanCatur]=new(1.4f,FinishKind.Wood,FsRingan,.22f,.03f,Bunyi.Kayu,1){Licin=.7f},
        [Brg.Bidak]=new(.045f,FinishKind.Wood,FsRingan,.014f,.05f,Bunyi.Kayu,12){Licin=.7f},
        [Brg.Bola]=new(.32f,FinishKind.Rubber,FsRingan,.11f,.22f,Bunyi.Lunak,3){Pantul=.68f,Licin=.7f,Apung=true},
        [Brg.Boneka]=new(.25f,FinishKind.Fabric,FsRingan,.10f,.24f,Bunyi.Lunak,3){Apung=true},
        [Brg.SepedaAnak]=new(6.5f,FinishKind.Iron,FsBerat,.24f,.62f,Bunyi.Logam,3){Panjang=.8f},
        [Brg.KurunganAyam]=new(2.4f,FinishKind.Wood,FsBerat,.33f,.58f,Bunyi.Kayu,1){Apung=true},
        [Brg.Helm]=new(1.1f,FinishKind.Paint,FsRingan,.13f,.22f,Bunyi.Plastik,5){Apung=true},
        [Brg.Payung]=new(.5f,FinishKind.Fabric,FsRingan,.05f,.88f,Bunyi.Lunak,4){Sandar=true,Panjang=.10f},
        [Brg.Sutil]=new(.18f,FinishKind.Iron,FsRingan,.05f,.34f,Bunyi.Logam,1){Sandar=true,Panjang=.08f},
        [Brg.Handuk]=new(.3f,FinishKind.Fabric,FsHelai,.24f,.72f,Bunyi.Lunak,12){Licin=.95f},
        [Brg.Motor]=new(96,FinishKind.Iron,FsBerat,.42f,1.1f,Bunyi.Logam,2){Panjang=1.6f,Licin=.7f},
    };
    private static string BrgNama(Brg b)=>b switch{Brg.TvTabung=>"TV tabung",Brg.PenanakNasi=>"penanak nasi",Brg.Kotoran=>"kotoran",
        _=>System.Text.RegularExpressions.Regex.Replace(b.ToString(),"(?<!^)([A-Z])"," $1").ToLowerInvariant()};

    // ---- one model per kind and variant, shared by every copy ---------------
    private sealed class BrgBentuk { public required ArrayMesh Jala;public readonly List<(Shape3D S,Transform3D T)> Bagian=new(); }
    private readonly Dictionary<(Brg,int),BrgBentuk> brgBentuk=new();
    private readonly Dictionary<FinishKind,ShaderMaterial> brgCat=new();
    private ShaderMaterial BrgMaterial(FinishKind kind){
        if(brgCat.TryGetValue(kind,out var m))return m;
        m=KotaMaterial(new Color("#fbf4e6"),.45f,kind==FinishKind.Glass?FinishKind.Ceramic:kind);
        m.SetShaderParameter("carried",true);m.SetShaderParameter("parallax",false);
        return brgCat[kind]=m;
    }
    private static readonly string[] BrgPlastik=["#b8322c","#2a62a4","#2f7d54","#d9a92f","#d8d2c0","#c25a86"];
    private static readonly string[] BrgBunga=["#d8352f","#e9b52d","#e87fa6","#f2ece0","#a052a3","#e8743a"];
    private BrgBentuk BrgDapat(Brg b,int v){
        v%=brgData[b].Ragam;
        if(brgBentuk.TryGetValue((b,v),out var known))return known;
        var j=new Joinery();j.Shape.Gamma=b is Brg.Bidak or Brg.PapanCatur?1.25f:1.75f;var parts=new List<(Shape3D,Transform3D)>();
        BrgRakit(b,v,j,parts);
        var made=new BrgBentuk{Jala=j.Shape.Finish()};made.Bagian.AddRange(parts);
        return brgBentuk[(b,v)]=made;
    }
    private void BrgRakit(Brg b,int v,Joinery j,List<(Shape3D,Transform3D)> s){
        var d=brgData[b];
        void P(float x,float y,float z,float w,float h,float l,string c)=>j.Plank(x,y,z,w,h,l,c);
        void B(float x,float y,float z,float x2,float y2,float z2,float r,string c,int n=6)=>j.Beam(new(x,y,z),new(x2,y2,z2),r,c,n);
        void S(float x,float y,float z,string c,params (float,float)[] p)=>Spin(j,new(x,y,z),c,p);
        void K(float x,float y,float z,float w,float h,float l)=>s.Add((new BoxShape3D{Size=new(w,h,l)},new(Basis.Identity,new(x,y,z))));
        void T(float x,float y,float z,float r,float h)=>s.Add((new CylinderShape3D{Radius=r,Height=h},new(Basis.Identity,new(x,y,z))));
        string C(string[] a,int salt=0)=>a[(v+salt)%a.Length];
        string dye=C(BrgPlastik);
        // Hollow vessel: closed outer skin, rolled lip, visible inside.
        void Wadah(float x,float z,float y,float r0,float r1,float h,string c,float dalam=.06f)=>S(x,y,z,c,(0,0),(r0,0),(r1,h),(r1*1.06f,h+.006f),(r1*.93f,h),(r0*.92f,h*dalam),(0,h*dalam));
        void Dinding(float r0,float r1,float h,int n=8){ // open top: things can be dropped in
            T(0,.012f,0,r0,.024f);
            for(int i=0;i<n;i++){float a=i*Tau/n,r=(r0+r1)*.5f;float w=2.1f*r1*Sin(PI/n)+.004f;
                s.Add((new BoxShape3D{Size=new(w,h,.014f)},new(new Basis(Vector3.Up,PI/2-a),new(Cos(a)*r,h/2,Sin(a)*r))));}
        }
        void Daun(float x,float y,float z,int n,float reach,float up,float w,string c0,string c1){
            for(int i=0;i<n;i++){float a=i*2.4f+v,l=reach*(.55f+.45f*Acak(i*7+v,5));var root=new Vector3(x,y,z);
                var tip=root+new Vector3(Cos(a)*l,up*(.35f+.65f*Acak(i*3+v,6)),Sin(a)*l);
                j.Shape.Leaf(root+Vector3.Up*up*.2f*(i%3),tip,w,new(i%2==0?c0:c1));j.Shape.Leaf(tip,root+Vector3.Up*up*.2f*(i%3),w*.98f,new Color(c1).Darkened(.25f));}
        }
        void Kembang(float x,float y,float z,float r,string c){
            for(int i=0;i<5;i++){float a=i*Tau/5;j.Shape.Leaf(new(x,y,z),new(x+Cos(a)*r,y+r*.45f,z+Sin(a)*r),r*.34f,new(c));j.Shape.Leaf(new(x+Cos(a)*r,y+r*.45f,z+Sin(a)*r),new(x,y,z),r*.33f,new Color(c).Darkened(.2f));}
            S(x,y,z,"#e2b437",(0,0),(r*.24f,r*.1f),(0,r*.34f));
        }
        void Kursi(string c,float w,float seat,float back,float leg,bool slat){
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){B(x*w*.5f,0,z*w*.48f,x*w*.43f,seat,z*w*.42f,leg,c,5);K(x*w*.46f,seat*.5f,z*w*.45f,leg*2,seat,leg*2);}
            P(0,seat-.018f,0,w*.96f,.036f,w*.94f,c);K(0,seat-.018f,0,w*.96f,.036f,w*.94f);
            foreach(int x in new[]{-1,1})B(x*w*.43f,seat-.02f,-w*.42f,x*w*.42f,back,-w*.56f,leg,c,5);
            string dark="#"+new Color(c).Darkened(.18f).ToHtml(false);
            if(slat)for(int i=0;i<3;i++)P(0,seat+.13f+.11f*i,-w*(.46f+.028f*i),w*.84f,.065f,.02f,i%2==0?c:dark);
            else for(int i=-2;i<=2;i++)B(i*w*.17f,seat+.02f,-w*.44f,i*w*.17f,back-.03f,-w*.555f,.017f,i%2==0?c:dark,4);
            P(0,back,-w*.565f,w*.9f,.06f,.026f,c);
            s.Add((new BoxShape3D{Size=new(w*.88f,back-seat,.034f)},new(new Basis(Vector3.Right,-.14f),new(0,(back+seat)/2,-w*.50f))));
        }
        void Meja(float w,float l,float h,string c,string leg,float r){
            P(0,h-.016f,0,w,.032f,l,c);K(0,h-.016f,0,w,.032f,l);
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){P(x*(w/2-.05f),h/2-.016f,z*(l/2-.05f),r,h-.032f,r,leg);K(x*(w/2-.05f),h/2-.016f,z*(l/2-.05f),r,h-.034f,r);}
            foreach(int z in new[]{-1,1})P(0,h-.075f,z*(l/2-.045f),w-.12f,.075f,.02f,leg);
            foreach(int x in new[]{-1,1})P(x*(w/2-.045f),h-.075f,0,.02f,.075f,l-.12f,leg);
        }
        void Sepeda(float r,float len,string c){
            foreach(int z in new[]{-1,1})for(int i=0;i<14;i++){
                Vector3 Q(int k)=>new(0,r+r*.93f*Sin(k*Tau/14),z*len*.5f+r*.93f*Cos(k*Tau/14));j.Beam(Q(i),Q(i+1),r*.10f,"#1d1d1e",5);if(i%2==0)j.Beam(new(0,r,z*len*.5f),Q(i),.004f,"#a9a69c",3);}
            B(0,r,-len*.5f,0,r*1.05f,-.02f,.014f,c);B(0,r,-len*.5f,0,r*2.05f,-len*.22f,.013f,c);B(0,r*1.05f,-.02f,0,r*2.2f,-len*.24f,.016f,c);
            B(0,r*1.05f,-.02f,0,r*2.05f,len*.36f,.017f,c);B(0,r,len*.5f,0,r*2.6f,len*.32f,.016f,c);B(-r*.95f,r*2.65f,len*.30f,r*.95f,r*2.65f,len*.30f,.011f,"#a9a69c");
            P(0,r*2.3f,-len*.25f,.09f,.035f,.19f,"#242122");
        }
        void Botol(string glass,string cap,float r,float h,float lie=0){
            S(0,0,0,glass,(0,0),(r*.9f,0),(r,.012f),(r,h*.62f),(r*.42f,h*.80f),(r*.36f,h*.95f),(0,h*.95f));
            S(0,h*.90f,0,cap,(r*.40f,0),(r*.40f,h*.10f),(0,h*.10f));T(0,h*.34f,0,r,h*.68f);T(0,h*.84f,0,r*.42f,h*.32f);
        }
        switch(b){
        case Brg.KursiPlastik:Kursi(dye,.46f,.42f,.80f,.018f,false);
            foreach(int x in new[]{-1,1}){B(x*.215f,.62f,-.22f,x*.225f,.62f,.17f,.016f,dye,5);B(x*.225f,.62f,.17f,x*.21f,.41f,.19f,.015f,dye,5);}break;
        case Brg.KursiKayu:Kursi(C(KuPapan),.42f,.44f,.86f,.021f,true);B(-.19f,.17f,.19f,.19f,.17f,.19f,.013f,C(KuPapan,1),4);break;
        case Brg.BangkuPlastik:{
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})j.Shape.FlatQuad(new(x*.155f-.03f*x,0,z*.16f),new(x*.12f-.04f*x,.38f,z*.13f),new(x*.12f,.38f,z*.13f),new(x*.155f,0,z*.16f),new(dye));
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})B(x*.15f,0,z*.15f,x*.115f,.385f,z*.115f,.022f,dye,5);
            P(0,.385f,0,.28f,.03f,.28f,dye);P(0,.402f,0,.10f,.004f,.022f,"#2a2522");
            s.Add((new ConvexPolygonShape3D{Points=[new(-.165f,0,-.165f),new(.165f,0,-.165f),new(.165f,0,.165f),new(-.165f,0,.165f),new(-.14f,.40f,-.14f),new(.14f,.40f,-.14f),new(.14f,.40f,.14f),new(-.14f,.40f,.14f)]},Transform3D.Identity));break;}
        case Brg.BangkuPanjang:
            P(0,.41f,0,1.30f,.04f,.30f,C(KuPapan));K(0,.41f,0,1.30f,.04f,.30f);
            foreach(int x in new[]{-1,1}){foreach(int z in new[]{-1,1})B(x*.54f,0,z*.15f,x*.50f,.40f,z*.09f,.025f,C(KuPapan,2),4);K(x*.52f,.195f,0,.05f,.39f,.30f);B(x*.52f,.15f,-.12f,x*.52f,.15f,.12f,.016f,C(KuPapan,2),4);}
            B(-.52f,.16f,0,.52f,.16f,0,.017f,C(KuPapan,2),4);break;
        case Brg.MejaKayu:Meja(.92f,.58f,.72f,C(KuPapan),C(KuPapan,3),.055f);break;
        case Brg.MejaPlastik:Meja(.72f,.72f,.68f,dye,"#d8d2c0",.045f);break;
        case Brg.MejaCatur:Meja(.62f,.46f,.60f,C(KuPapan,1),C(KuPapan,2),.045f);break;
        case Brg.LemariRusak:{
            string c=C(KuPapan);P(0,.77f,-.20f,.86f,1.5f,.02f,c);foreach(int x in new[]{-1,1})P(x*.42f,.77f,0,.025f,1.54f,.42f,c);
            foreach(float y in new[]{.04f,.52f,1.0f,1.53f})P(0,y,0,.84f,.024f,.41f,C(KuPapan,1));
            j.Shape.FlatQuad(new(.42f,.05f,.21f),new(.62f,.05f,.52f),new(.62f,1.50f,.50f),new(.42f,1.51f,.21f),new Color(c).Darkened(.1f));j.Shape.FlatQuad(new(.62f,.05f,.52f),new(.42f,.05f,.21f),new(.42f,1.51f,.21f),new(.62f,1.50f,.50f),new Color(c).Darkened(.3f));
            P(-.21f,.80f,.21f,.40f,1.40f,.022f,c);K(0,.775f,0,.86f,1.55f,.44f);break;}
        case Brg.RakKayu:{
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){P(x*.36f,.52f,z*.13f,.04f,1.04f,.04f,C(KuPapan));K(x*.36f,.52f,z*.13f,.04f,1.04f,.04f);}
            foreach(float y in new[]{.12f,.56f,1.02f}){P(0,y,0,.78f,.026f,.32f,C(KuPapan,2));K(0,y,0,.78f,.026f,.32f);}break;}
        case Brg.KasurBekas:{ // stands on its edge, thickness along z
            var c=new[]{"#b7a78c","#8f9aa5","#a98f86"}[v];P(0,.87f,0,.85f,1.74f,.13f,c);
            for(int i=0;i<4;i++)for(int f=-1;f<=1;f+=2)P(-.30f+.2f*i,.87f,f*.066f,.018f,1.70f,.004f,i%2==0?"#6d7c92":"#8a5a50");
            P(.12f,.52f,.068f,.30f,.34f,.004f,"#7d6646");K(0,.87f,0,.85f,1.74f,.13f);break;}
        case Brg.SofaBekas:{
            var c=new[]{"#7b3a36","#5a6b52","#7a6748"}[v];P(0,.21f,.04f,.80f,.36f,.70f,c);P(0,.56f,-.29f,.80f,.36f,.16f,c);foreach(int x in new[]{-1,1})P(x*.37f,.40f,.03f,.13f,.24f,.66f,c);
            P(.02f,.385f,.06f,.58f,.05f,.56f,"#"+new Color(c).Lightened(.1f).ToHtml(false));P(-.18f,.412f,.12f,.16f,.012f,.11f,"#c9b27c");
            K(0,.20f,.04f,.80f,.40f,.70f);K(0,.56f,-.29f,.80f,.36f,.16f);break;}
        case Brg.KipasAngin:{
            S(0,0,0,dye,(0,0),(.17f,0),(.18f,.02f),(.05f,.05f),(.025f,.08f),(0,.08f));B(0,.05f,0,0,.76f,0,.016f,"#b9b5aa");
            S(0,.70f,0,dye,(0,0),(.05f,.01f),(.055f,.10f),(0,.12f));
            for(int i=0;i<16;i++){Vector3 Q(int k,float r,float z)=>new(r*Cos(k*Tau/16),.79f+r*Sin(k*Tau/16),z);
                j.Beam(Q(i,.17f,.07f),Q(i+1,.17f,.07f),.006f,"#8d8a80",3);j.Beam(Q(i,.02f,.10f),Q(i,.17f,.07f),.003f,"#a5a298",3);j.Beam(Q(i,.03f,.02f),Q(i,.17f,.07f),.003f,"#a5a298",3);}
            for(int i=0;i<3;i++){float a=i*Tau/3;var q=new Vector3(.13f*Cos(a),.79f+.13f*Sin(a),.05f);var r=new Vector3(.12f*Cos(a+.7f),.79f+.12f*Sin(a+.7f),.065f);var o=new Vector3(0,.79f,.055f);j.Shape.FlatTri(o,q,r,new("#3e6f8d"));j.Shape.FlatTri(o,r,q,new("#3e6f8d"));}
            T(0,.02f,0,.18f,.04f);T(0,.38f,0,.03f,.70f);s.Add((new CylinderShape3D{Radius=.175f,Height=.09f},new(new Basis(Vector3.Right,PI/2),new(0,.79f,.06f))));break;}
        case Brg.TvTabung:
            P(0,.225f,.10f,.52f,.43f,.18f,"#33302e");P(0,.24f,-.10f,.38f,.32f,.26f,"#2a2827");P(-.04f,.24f,.194f,.38f,.31f,.012f,"#56655f");P(.21f,.24f,.196f,.06f,.31f,.01f,"#7d7a73");
            for(int i=0;i<3;i++)P(.21f,.32f-.06f*i,.204f,.028f,.028f,.012f,"#1b1a19");B(0,.44f,.05f,-.20f,.70f,.02f,.004f,"#b9b6ab",3);B(0,.44f,.05f,.17f,.72f,.05f,.004f,"#b9b6ab",3);
            K(0,.225f,.10f,.52f,.44f,.18f);K(0,.24f,-.10f,.38f,.32f,.26f);break;
        case Brg.KulkasRusak:{
            var c=new[]{"#c9c6b8","#8fa9a2","#b98a78"}[v];P(0,.65f,0,.54f,1.26f,.52f,c);P(0,.94f,.268f,.53f,.62f,.02f,"#"+new Color(c).Lightened(.07f).ToHtml(false));P(0,.32f,.268f,.53f,.58f,.02f,c);
            P(.21f,.80f,.29f,.026f,.24f,.024f,"#8b8880");P(-.1f,.18f,.281f,.22f,.18f,.004f,"#7a4a2c");P(.16f,1.18f,.281f,.12f,.08f,.004f,"#7a4a2c");K(0,.64f,0,.54f,1.28f,.55f);break;}
        case Brg.MesinCuci:
            P(0,.42f,0,.66f,.82f,.42f,"#cfccc0");P(0,.85f,-.15f,.66f,.09f,.12f,"#8aa0a8");foreach(int x in new[]{-1,1})P(x*.16f,.835f,.05f,.28f,.018f,.26f,x<0?"#5e7f93":"#dad7cb");
            for(int i=0;i<3;i++)S(-.2f+.2f*i,.86f,-.085f,"#4a4a48",(0,0),(.026f,0),(.022f,.03f),(0,.03f));K(0,.43f,0,.66f,.86f,.42f);break;
        case Brg.Radio:P(0,.09f,0,.26f,.16f,.08f,dye);P(-.06f,.09f,.042f,.11f,.11f,.006f,"#2a2928");P(.07f,.12f,.042f,.09f,.03f,.006f,"#d8cfb1");foreach(int i in new[]{0,1})P(.05f+.045f*i,.065f,.043f,.024f,.024f,.01f,"#c8c3b5");
            B(-.10f,.17f,0,-.08f,.20f,0,.007f,"#2a2928",4);B(-.08f,.20f,0,.08f,.20f,0,.008f,"#2a2928",4);B(.08f,.20f,0,.10f,.17f,0,.007f,"#2a2928",4);B(.12f,.17f,-.03f,.22f,.42f,-.03f,.003f,"#bdb9ae",3);K(0,.09f,0,.26f,.18f,.08f);break;
        case Brg.PenanakNasi:S(0,0,0,"#ddd8ca",(0,0),(.12f,0),(.14f,.03f),(.145f,.19f),(.13f,.24f),(.03f,.26f),(0,.26f));P(0,.09f,.142f,.10f,.07f,.012f,C(BrgPlastik));S(0,.255f,0,"#3b3836",(.022f,0),(.026f,.02f),(0,.024f));T(0,.13f,0,.14f,.26f);break;
        case Brg.KomporGas:
            P(0,.07f,0,.62f,.10f,.34f,"#77756e");foreach(int x in new[]{-1,1}){S(x*.16f,.12f,0,"#2b2927",(0,0),(.055f,0),(.05f,.02f),(0,.02f));for(int i=0;i<4;i++){float a=i*PI/2+.8f;B(x*.16f+.03f*Cos(a),.145f,.03f*Sin(a),x*.16f+.11f*Cos(a),.145f,.11f*Sin(a),.007f,"#1c1b1a",4);}S(x*.16f,.05f,.17f,"#1b1a1a",(0,0),(.02f,.01f),(0,.03f));}K(0,.07f,0,.62f,.14f,.34f);break;
        case Brg.MesinJahit:
            P(0,.72f,0,.80f,.03f,.40f,C(KuPapan));foreach(int x in new[]{-1,1}){foreach(int z in new[]{-1,1})B(x*.33f,0,z*.16f,x*.30f,.70f,z*.12f,.014f,"#2b2a29",5);B(x*.32f,.08f,-.15f,x*.32f,.08f,.15f,.012f,"#2b2a29",5);}
            P(0,.09f,0,.34f,.02f,.24f,"#2f2d2b");B(-.32f,.30f,0,.32f,.30f,0,.012f,"#2b2a29");P(-.02f,.745f,0,.36f,.02f,.15f,"#1e1d1d");P(.12f,.84f,0,.07f,.18f,.08f,"#1e1d1d");P(-.02f,.93f,0,.34f,.07f,.07f,"#1e1d1d");P(-.17f,.86f,0,.05f,.13f,.06f,"#1e1d1d");B(-.17f,.80f,0,-.17f,.755f,0,.005f,"#c9c5b8",4);
            s.Add((new CylinderShape3D{Radius=.07f,Height=.02f},new(new Basis(Vector3.Forward,PI/2),new(.18f,.90f,0))));K(0,.72f,0,.80f,.03f,.40f);K(0,.35f,0,.66f,.70f,.32f);K(-.01f,.85f,0,.38f,.22f,.09f);break;
        case Brg.Ember:Wadah(0,0,0,.105f,.145f,.26f,dye);for(int i=0;i<8;i++){float a=PI*i/8,c=PI*(i+1)/8;B(.15f*Cos(a),.255f-.10f*Sin(a),.02f+.10f*Sin(a),.15f*Cos(c),.255f-.10f*Sin(c),.02f+.10f*Sin(c),.0045f,"#b9b6ab",3);}Dinding(.105f,.145f,.26f);break;
        case Brg.Baskom:Wadah(0,0,0,.14f,.21f,.14f,dye);Dinding(.14f,.21f,.14f);break;
        case Brg.Jerigen:P(0,.17f,0,.17f,.32f,.27f,dye);P(0,.345f,-.03f,.13f,.03f,.18f,dye);B(0,.36f,.07f,0,.39f,-.02f,.016f,dye);B(0,.39f,-.02f,0,.36f,-.10f,.016f,dye);S(.0f,.33f,.10f,"#d8d2c0",(.024f,0),(.024f,.05f),(0,.055f));K(0,.17f,0,.17f,.34f,.27f);K(0,.37f,0,.04f,.05f,.20f);break;
        case Brg.Galon:S(0,0,0,v==0?"#6fa3c4":"#8fbfd2",(0,0),(.125f,0),(.135f,.03f),(.135f,.10f),(.127f,.12f),(.135f,.14f),(.135f,.24f),(.127f,.26f),(.135f,.28f),(.13f,.35f),(.05f,.42f),(.03f,.43f),(0,.43f));S(0,.42f,0,"#2559a0",(.034f,0),(.034f,.055f),(0,.06f));T(0,.18f,0,.135f,.36f);T(0,.42f,0,.04f,.13f);break;
        case Brg.TabungGas:S(0,0,0,v==0?"#67a83c":"#3b6fb0",(0,0),(.095f,0),(.10f,.035f),(.13f,.07f),(.132f,.19f),(.10f,.245f),(.03f,.265f),(0,.265f));for(int i=0;i<3;i++){float a=i*Tau/3;B(.085f*Cos(a),.25f,.085f*Sin(a),.085f*Cos(a),.325f,.085f*Sin(a),.010f,"#4f8a2c",4);}
            for(int i=0;i<10;i++)if(i%5!=0)B(.085f*Cos(i*Tau/10),.325f,.085f*Sin(i*Tau/10),.085f*Cos((i+1)*Tau/10),.325f,.085f*Sin((i+1)*Tau/10),.011f,"#4f8a2c",4);S(0,.26f,0,"#b99a45",(0,0),(.018f,0),(.018f,.04f),(0,.045f));T(0,.13f,0,.13f,.26f);T(0,.295f,0,.09f,.07f);break;
        case Brg.Drum:{var c=new[]{"#2a68a5","#8a4a2c","#4b5a52","#b7562b"}[v];S(0,0,0,c,(0,0),(.28f,0),(.285f,.02f),(.278f,.04f),(.278f,.28f),(.288f,.29f),(.278f,.31f),(.278f,.56f),(.288f,.57f),(.278f,.59f),(.278f,.84f),(.288f,.86f),(.26f,.86f),(.258f,.80f),(0,.80f));T(0,.42f,0,.285f,.84f);break;}
        case Brg.KratBotol:{
            string c=C(["#a8281f","#2a62a4","#d0802a"]);P(0,.02f,0,.44f,.03f,.30f,c);K(0,.13f,0,.44f,.26f,.30f);
            foreach(int z in new[]{-1,1})foreach(float y in new[]{.09f,.21f})P(0,y,z*.145f,.44f,.07f,.014f,c);foreach(int x in new[]{-1,1})foreach(float y in new[]{.09f,.21f})P(x*.213f,y,0,.014f,.07f,.30f,c);
            for(int i=0;i<4;i++)for(int k=0;k<3;k++)if((i*5+k*3+v)%7!=0)S(-.15f+.10f*i,.035f,-.085f+.085f*k,"#4d6b52",(0,0),(.032f,0),(.032f,.15f),(.012f,.21f),(.012f,.255f),(0,.255f));break;}
        case Brg.Keranjang:{foreach(float y in new[]{.02f,.10f,.18f,.27f}){float w=.40f+.10f*y/.27f,l=.28f+.08f*y/.27f;foreach(int q in new[]{-1,1}){P(0,y,q*l/2,w,.035f,.012f,dye);P(q*w/2,y,0,.012f,.035f,l,dye);}}
            for(int i=0;i<5;i++)foreach(int q in new[]{-1,1})B(-.17f+.085f*i,0,q*.14f,-.20f+.10f*i,.28f,q*.18f,.008f,dye,3);P(0,.012f,0,.39f,.016f,.27f,dye);
            var kain=new[]{"#d8c9a4","#4f7393","#b35b52","#6f8a55"};for(int i=0;i<3;i++)P(-.10f+.10f*i,.10f+.045f*(i%2),.02f*(i-1),.20f,.10f,.20f,kain[(v+i)%4]);K(0,.14f,0,.47f,.28f,.33f);break;}
        case Brg.Kardus:{string c=C(["#a8804f","#b48d5c","#96713f","#a27a52"]);P(0,.15f,0,.42f,.30f,.32f,c);P(0,.302f,0,.42f,.006f,.05f,"#c9b382");
            foreach(int z in new[]{-1,1})if((v+z)%2==0){j.Shape.FlatQuad(new(-.21f,.30f,z*.16f),new(.21f,.30f,z*.16f),new(.21f,.36f,z*.26f),new(-.21f,.36f,z*.26f),new(c));j.Shape.FlatQuad(new(.21f,.30f,z*.16f),new(-.21f,.30f,z*.16f),new(-.21f,.36f,z*.26f),new(.21f,.36f,z*.26f),new Color(c).Darkened(.2f));}
            P(.05f,.16f,.162f,.17f,.09f,.004f,C(BrgPlastik,2));K(0,.15f,0,.42f,.31f,.32f);break;}
        case Brg.Karung:{string c=C(["#c9bd9f","#b9a987","#d2ccb8","#8fa07b"]);S(0,0,0,c,(0,0),(.17f,.0f),(.215f,.08f),(.225f,.25f),(.20f,.42f),(.12f,.52f),(.055f,.55f),(.09f,.61f),(0,.59f));P(0,.27f,.222f,.20f,.15f,.006f,C(BrgPlastik,1));T(0,.24f,0,.21f,.48f);T(0,.53f,0,.08f,.14f);break;}
        case Brg.KarungPasir:{var c=v==0?"#a59a7f":"#8f9a90";P(0,.075f,0,.56f,.13f,.32f,c);P(0,.10f,0,.48f,.12f,.27f,c);P(.29f,.07f,0,.06f,.05f,.18f,c);K(0,.08f,0,.57f,.16f,.32f);break;}
        case Brg.Panci:Wadah(0,0,0,.13f,.135f,.16f,"#a9a79d");foreach(int x in new[]{-1,1})B(x*.14f,.13f,-.03f,x*.175f,.13f,.03f,.008f,"#4a4743",4);if(v>0)S(0,.165f,0,"#98968c",(.14f,0),(.02f,.03f),(.018f,.05f),(0,.052f));else P(0,.02f,0,.1f,.005f,.1f,"#5a4b38");T(0,.085f,0,.14f,.17f);break;
        case Brg.Wajan:S(0,0,0,"#34312e",(0,0),(.08f,0),(.15f,.04f),(.19f,.10f),(.18f,.10f),(.14f,.05f),(.07f,.012f),(0,.012f));foreach(int x in new[]{-1,1})B(x*.18f,.09f,-.04f,x*.225f,.105f,.04f,.009f,"#2a2725",4);T(0,.03f,0,.13f,.06f);T(0,.08f,0,.19f,.04f);break;
        case Brg.Ceret:{var c=new[]{"#a9a79d","#3f6d86","#8a4c37"}[v];S(0,0,0,c,(0,0),(.09f,0),(.11f,.05f),(.10f,.13f),(.055f,.17f),(.02f,.18f),(.018f,.20f),(0,.205f));B(.09f,.08f,0,.175f,.17f,0,.014f,c);for(int i=0;i<6;i++){float a=PI*i/6,q=PI*(i+1)/6;B(-.08f*Cos(a),.15f+.09f*Sin(a),0,-.08f*Cos(q),.15f+.09f*Sin(q),0,.007f,"#2a2725",4);}T(0,.09f,0,.105f,.18f);break;}
        case Brg.Gelas:{S(0,0,0,"#c7d3cd",(0,0),(.028f,0),(.034f,.11f),(.031f,.11f),(.027f,.012f),(0,.012f));var isi=new[]{"#3a2115","#a5612a","#c98f4d","#b7c7bd"}[v];S(0,.012f,0,isi,(.026f,0),(.030f,.072f),(0,.073f));T(0,.055f,0,.033f,.11f);break;}
        case Brg.Piring:S(0,0,0,new[]{"#e2ddcc","#cdd9d6","#d9c7a7"}[v],(0,0),(.06f,0),(.105f,.024f),(.10f,.026f),(.058f,.007f),(0,.007f));T(0,.012f,0,.098f,.024f);break;
        case Brg.Termos:S(0,0,0,dye,(0,0),(.065f,0),(.07f,.02f),(.07f,.25f),(.045f,.29f),(0,.29f));S(0,.285f,0,"#d8d2c0",(.04f,0),(.045f,.055f),(0,.06f));B(-.07f,.10f,0,-.115f,.13f,0,.009f,"#2b2928",4);B(-.115f,.13f,0,-.115f,.23f,0,.009f,"#2b2928",4);B(-.115f,.23f,0,-.07f,.25f,0,.009f,"#2b2928",4);T(0,.17f,0,.07f,.34f);break;
        case Brg.BotolPlastik:Botol(C(["#bcd0d2","#a9c6b0","#c9b58d","#c7d3d6"]),C(["#2a62a4","#b8322c","#e2ddcc"]),.033f,.22f);P(0,.09f,.0f,.052f,.045f,.052f,C(["#2a62a4","#2f7d54","#c5392c","#e0a62b"]));break;
        case Brg.BotolKaca:Botol(C(["#35502f","#5a3a1d","#8aa39a"]),"#c9b34e",.032f,.24f);break;
        case Brg.Kaleng:S(0,0,0,C(["#b8322c","#2a62a4","#c7c3b8","#2f7d54","#d9a92f"]),(0,0),(.027f,0),(.032f,.008f),(.032f,.108f),(.027f,.116f),(0,.114f));T(0,.058f,0,.032f,.116f);break;
        case Brg.Toples:S(0,0,0,"#c4cfc4",(0,0),(.068f,0),(.072f,.02f),(.072f,.16f),(.06f,.175f),(0,.175f));S(0,.02f,0,C(["#c98f4d","#8a4c37","#dcb966"]),(.0f,0),(.0735f,0),(.0735f,.10f),(0,.10f));S(0,.172f,0,C(BrgPlastik),(.066f,0),(.068f,.032f),(0,.034f));T(0,.10f,0,.072f,.20f);break;
        case Brg.PotTanah:case Brg.LidahMertua:{
            string c=C(["#a35a35","#8d4b2d","#b06a43"]);S(0,0,0,c,(0,0),(.10f,0),(.145f,.20f),(.16f,.205f),(.16f,.24f),(.14f,.24f),(.135f,.215f),(0,.215f));S(0,.212f,0,"#3a2a1c",(0,.004f),(.136f,0),(0,-.01f));
            if(b==Brg.LidahMertua)for(int i=0;i<9;i++){float a=i*2.4f,r=.02f+.05f*(i%3)/2f,h=.30f+.20f*Acak(i,v);var q=new Vector3(r*Cos(a),.21f,r*Sin(a));var t=q+new Vector3(.06f*Cos(a),h,.06f*Sin(a));j.Shape.Leaf(q,t,.028f,new("#4a6b3c"));j.Shape.Leaf(t,q,.028f,new("#8f9a4e"));}
            else{B(0,.20f,0,.01f,.40f,0,.010f,"#6b5236",5);Daun(0,.24f,0,16,.22f,.42f,.055f,"#52763c","#7b954c");if(v%2==0)for(int i=0;i<4;i++){float a=i*1.9f+v;Kembang(.13f*Cos(a),.50f+.05f*(i%3),.13f*Sin(a),.052f,BrgBunga[v%6]);}}
            T(0,.12f,0,.145f,.24f);break;}
        case Brg.PotKaleng:S(0,0,0,C(["#c9c2ae","#3a6b94","#a5432f","#4b4c4a","#c9a13c","#7c8c6b"]),(0,0),(.10f,0),(.105f,.01f),(.105f,.20f),(.10f,.205f),(.095f,.17f),(0,.17f));Daun(0,.17f,0,13,.18f,.36f,.043f,"#5c7d3f","#87a052");if(v%3==1)for(int i=0;i<3;i++)Kembang(.08f*Cos(i*2.1f),.42f+.03f*i,.08f*Sin(i*2.1f),.042f,BrgBunga[(v+2)%6]);T(0,.10f,0,.105f,.20f);break;
        case Brg.PotCabai:S(0,0,0,"#26262a",(0,0),(.09f,0),(.10f,.06f),(.095f,.17f),(.085f,.18f),(0,.165f));B(0,.16f,0,0,.46f,0,.007f,"#5b7340",4);for(int i=0;i<4;i++){float a=i*1.6f;B(0,.30f+.03f*i,0,.11f*Cos(a),.47f+.02f*i,.11f*Sin(a),.005f,"#5b7340",3);}
            Daun(0,.34f,0,14,.16f,.24f,.03f,"#4f7a3b","#6f9447");for(int i=0;i<7;i++){float a=i*2.4f;B(.10f*Cos(a),.44f,.10f*Sin(a),.105f*Cos(a),.38f,.105f*Sin(a),.007f,i%3==0?"#5d8a35":"#c42a1f",4);}T(0,.09f,0,.095f,.18f);break;
        case Brg.VasBunga:S(0,0,0,C(["#d6d2c4","#3f6f86","#9c4a3a","#7d8f5a","#caa75a"]),(0,0),(.045f,0),(.07f,.05f),(.072f,.11f),(.035f,.18f),(.045f,.215f),(.038f,.215f),(.03f,.18f),(0,.17f));
            for(int i=0;i<6;i++){float a=i*Tau/6+.3f,r=.05f+.05f*(i%2),h=.36f+.05f*(i%3);B(0,.16f,0,r*Cos(a),h,r*Sin(a),.004f,"#55753e",3);Kembang(r*Cos(a),h,r*Sin(a),.045f,BrgBunga[(v+i%2)%6]);}Daun(0,.20f,0,6,.11f,.12f,.022f,"#55753e","#7b954c");T(0,.105f,0,.066f,.21f);break;
        case Brg.PotGantung:S(0,.02f,0,dye,(0,0),(.08f,0),(.115f,.12f),(.105f,.12f),(0,.10f));for(int i=0;i<12;i++){float a=i*2.4f,l=.12f+.07f*(i%3);var q=new Vector3(.09f*Cos(a),.13f,.09f*Sin(a));j.Shape.Leaf(q,q+new Vector3(l*Cos(a),.05f-.10f*(i%2),l*Sin(a)),.03f,new(i%2==0?"#6a8f48":"#8fae5c"));}T(0,.08f,0,.11f,.12f);break;
        case Brg.SengBekas:{ // corrugated sheet on its short edge, thickness along z
            var c=new Color(KuSeng[v]);const int n=14;float W=.74f,H=1.45f;float Z(int i)=>i%2==0?.009f:-.009f;
            for(int i=0;i<n;i++){float a=-W/2+W*i/n,q=-W/2+W*(i+1)/n;var t=i%5==1?c.Lerp(new("#7d4325"),.55f):c.Darkened(i%2*.12f);float top=H-(i>10?.16f*(i-10):0);
                j.Shape.FlatQuad(new(a,0,Z(i)),new(q,0,Z(i+1)),new(q,top,Z(i+1)),new(a,top,Z(i)),t);j.Shape.FlatQuad(new(q,0,Z(i+1)),new(a,0,Z(i)),new(a,top,Z(i)),new(q,top,Z(i+1)),t.Darkened(.22f));}
            K(0,H*.47f,0,W,H*.94f,.024f);break;}
        case Brg.BanBekas:{const int n=18;for(int i=0;i<n;i++){Vector3 Q(int k,float r,float y)=>new(r*Cos(k*Tau/n),y,r*Sin(k*Tau/n));var dark=new Color(v==0?"#1f1f20":"#2a2826");
                (float,float)[] ring=[(.17f,.03f),(.20f,.005f),(.27f,.01f),(.29f,.045f),(.29f,.125f),(.27f,.16f),(.20f,.165f),(.17f,.14f),(.175f,.085f),(.17f,.03f)];
                for(int q=1;q<ring.Length;q++)j.Shape.Quad(Q(i,ring[q-1].Item1,ring[q-1].Item2),Q(i+1,ring[q-1].Item1,ring[q-1].Item2),Q(i+1,ring[q].Item1,ring[q].Item2),Q(i,ring[q].Item1,ring[q].Item2),q is 4 or 5&&i%2==0?dark.Lightened(.05f):dark);}
            for(int i=0;i<10;i++){float a=i*Tau/10;s.Add((new BoxShape3D{Size=new(.115f,.165f,.18f)},new(new Basis(Vector3.Up,-a),new(.23f*Cos(a),.083f,.23f*Sin(a)))));}break;}
        case Brg.Velg:{for(int i=0;i<20;i++){Vector3 Q(int k)=>new(.29f*Cos(k*Tau/20),.31f+.29f*Sin(k*Tau/20),0);j.Beam(Q(i),Q(i+1),.013f,i%4==0?"#7a4a2c":"#a7a49a",5);if(i%2==0)j.Beam(new(0,.31f,0),Q(i),.003f,"#97948a",3);}
            B(0,.31f,-.04f,0,.31f,.04f,.022f,"#6c6a63");s.Add((new CylinderShape3D{Radius=.303f,Height=.03f},new(new Basis(Vector3.Right,PI/2),new(0,.31f,0))));break;}
        case Brg.Pipa:{var c=C(["#c6c8c4","#8b8d8a","#c78a52"]);B(0,0,0,0,1.9f,0,.030f,c,8);T(0,.95f,0,.031f,1.9f);break;}
        case Brg.Balok:P(0,.85f,0,.08f,1.7f,.06f,C(KuPapan));B(.045f,1.5f,0,.07f,1.5f,0,.003f,"#8a8a86",3);K(0,.85f,0,.08f,1.7f,.06f);break;
        case Brg.Papan:P(0,.80f,0,.23f,1.6f,.024f,C(KuPapan));foreach(float y in new[]{.12f,1.45f})foreach(int x in new[]{-1,1})P(x*.08f,y,.013f,.008f,.008f,.004f,"#2c2a28");K(0,.80f,0,.23f,1.6f,.026f);break;
        case Brg.Bata:P(0,.026f,0,.21f,.052f,.10f,C(["#a5533a","#8c4530","#b0664a"]));K(0,.026f,0,.21f,.052f,.10f);break;
        case Brg.Batako:{string c=v==0?"#8f8c83":"#7d7a71";P(0,.095f,-.04f,.38f,.19f,.022f,c);P(0,.095f,.04f,.38f,.19f,.022f,c);foreach(float x in new[]{-.18f,0,.18f})P(x,.095f,0,.024f,.19f,.09f,c);P(0,.03f,0,.36f,.02f,.07f,"#4d4a44");K(0,.095f,0,.38f,.19f,.105f);break;}
        case Brg.BatuKali:{ // a rounded, irregular convex stone
            var pts=new List<Vector3>();var c=new Color(C(["#7f7d76","#6d6a63","#8d877b","#5f6260","#918b80"]));const int n=8;
            Vector3 Q(int k,int l){float a=k%n*Tau/n,q=(l+.5f)/4*PI,r=.12f*(1+.18f*Acak(k%n*5+l,v+9));return new(r*Sin(q)*Cos(a)*1.15f,.075f-.078f*Cos(q)*(l==0?.9f:1),r*Sin(q)*Sin(a));}
            for(int k=0;k<n;k++){for(int l=0;l<3;l++)j.Shape.Quad(Q(k,l),Q(k+1,l),Q(k+1,l+1),Q(k,l+1),c.Darkened(.05f*(k%3)));j.Shape.Tri(new(0,.15f,0),Q(k,3),Q(k+1,3),c);j.Shape.Tri(new(0,0,0),Q(k+1,0),Q(k,0),c);for(int l=0;l<4;l++)pts.Add(Q(k,l));}
            pts.Add(new(0,.15f,0));pts.Add(Vector3.Zero);s.Add((new ConvexPolygonShape3D{Points=pts.ToArray()},Transform3D.Identity));break;}
        case Brg.Genteng:{var c=new Color(C(["#a85233","#8e4329","#b8674a"]));for(int i=0;i<8;i++){float a=-.11f+.0275f*i,q=a+.0275f;float Y(float x)=>.012f+.026f*Abs(Sin((x+.11f)*28.6f*.5f));
                j.Shape.FlatQuad(new(a,Y(a),.15f),new(q,Y(q),.15f),new(q,Y(q),-.15f),new(a,Y(a),-.15f),c.Darkened(i%2*.06f));j.Shape.FlatQuad(new(q,Y(q)-.012f,.15f),new(a,Y(a)-.012f,.15f),new(a,Y(a)-.012f,-.15f),new(q,Y(q)-.012f,-.15f),c.Darkened(.3f));}
            P(0,.018f,.148f,.21f,.03f,.012f,"#"+c.ToHtml(false));K(0,.02f,0,.22f,.04f,.30f);break;}
        case Brg.GulunganKabel:{var c=C(["#232224","#3b4a6b","#8a3a2f"]);for(int l=0;l<5;l++)for(int i=0;i<18;i++){float r=.17f+.018f*Sin(l*2.3f),y=.014f+.018f*l;float w=.012f*Sin(i*1.7f+l*2);B((r+w)*Cos(i*Tau/18),y,(r+w)*Sin(i*Tau/18),(r+.012f*Sin((i+1)*1.7f+l*2))*Cos((i+1)*Tau/18),y+.002f,(r+.012f*Sin((i+1)*1.7f+l*2))*Sin((i+1)*Tau/18),.010f,c,4);}
            for(int i=0;i<4;i++)B(.18f+.05f*i,.012f,.05f*Sin(i*1.4f),.23f+.05f*i,.012f,.05f*Sin((i+1)*1.4f),.010f,c,4);T(0,.05f,0,.19f,.10f);break;}
        case Brg.MesinRongsok:P(0,.15f,0,.34f,.24f,.30f,"#55504a");P(-.02f,.31f,0,.24f,.12f,.24f,"#6b4a36");for(int i=0;i<5;i++)P(-.02f,.26f+.026f*i,0,.29f,.009f,.29f,"#7b756b");S(.20f,.02f,0,"#3b3835",(0,0),(.05f,0),(.05f,.05f),(0,.06f));B(.12f,.20f,.10f,.32f,.12f,.16f,.024f,"#7a4a2c");B(.15f,.08f,-.12f,.15f,.08f,-.24f,.03f,"#3b3835");s.Add((new CylinderShape3D{Radius=.05f,Height=.12f},new(new Basis(Vector3.Right,PI/2),new(.15f,.08f,-.18f))));K(0,.15f,0,.34f,.30f,.30f);K(-.02f,.33f,0,.26f,.14f,.26f);break;
        case Brg.Besi:for(int i=0;i<3;i++)B(-.04f+.035f*i,0,.01f*(i%2),-.03f+.04f*i,1.5f-.12f*i,.012f*(i%2),.011f,i==1?"#6f4a33":"#7d4a2c",5);K(0,.70f,.005f,.11f,1.4f,.03f);break;
        case Brg.PecahanTanah:case Brg.PecahanKaca:{var c=new Color(b==Brg.PecahanTanah?C(["#a35a35","#8d4b2d","#b06a43","#97502f"]):C(["#c7d3cd","#9db5ac","#6d8a6a","#cfd8d2"]));float r=d.R,h=d.Tinggi;Vector3[] q=[new(-r,0,-r*.5f),new(r*.8f,0,-r*.7f),new(r*.5f,0,r*.8f),new(-r*.6f,0,r*.5f)];var up=Vector3.Up*h;
            j.Shape.FlatQuad(q[0]+up,q[1]+up*.6f,q[2]+up,q[3]+up*.7f,c);j.Shape.FlatQuad(q[3],q[2],q[1],q[0],c.Darkened(.3f));for(int i=0;i<4;i++){var a=q[i];var e=q[(i+1)%4];j.Shape.FlatQuad(a,e,e+up*(i%2==0?.6f:.7f),a+up*(i%2==0?1:.6f),c.Darkened(.15f));}K(0,h*.45f,0,r*1.6f,h*.9f,r*1.3f);break;}
        case Brg.KantongSampah:S(0,0,0,C(["#1b1c1e","#b8322c","#1e1d22","#d6d1c3","#2a4c7d"]),(0,0),(.13f,0),(.185f,.07f),(.19f,.17f),(.13f,.28f),(.04f,.315f),(.075f,.38f),(0,.36f));for(int i=0;i<6;i++)B(.16f*Cos(i*1.05f),.06f,.16f*Sin(i*1.05f),.05f*Cos(i*1.05f),.30f,.05f*Sin(i*1.05f),.012f,C(["#26272a","#c44a42","#2b2a30","#c5bfae","#365c91"]),4);T(0,.13f,0,.18f,.26f);T(0,.31f,0,.07f,.12f);break;
        case Brg.Bungkus:{var c=new Color(C(["#d8d3c5","#b52f28","#2c67a8","#e0b52e","#54814b","#d77f9b","#e87f2b","#c9c6bb"]));for(int q=0;q<2;q++)for(int i=0;i<3;i++)for(int k=0;k<2;k++){Vector3 V(int a,int e)=>new(-.065f+.0433f*a,.004f+.022f*Acak(a*3+e,v+20)+(q==0?.002f:0),-.045f+.045f*e);
                if(q==0)KaUpQuad(j.Shape,V(i,k),V(i+1,k),V(i+1,k+1),V(i,k+1),c);else j.Shape.FlatQuad(V(i,k),V(i+1,k),V(i+1,k+1),V(i,k+1),c.Darkened(.25f));if(q==1)j.Shape.FlatQuad(V(i,k+1),V(i+1,k+1),V(i+1,k),V(i,k),c.Darkened(.25f));}K(0,.012f,0,.13f,.022f,.09f);break;}
        case Brg.Koran:for(int i=0;i<3;i++)P(.01f*i,.004f+.005f*i,.006f*i,.29f-.03f*(i%2),.004f,.20f,i==1?"#c6c0ae":"#d6d1c1");for(int i=0;i<5;i++)P(-.02f,.0175f,-.07f+.03f*i,.20f,.001f,.010f,"#6f6c66");K(0,.01f,0,.30f,.02f,.21f);break;
        case Brg.GelasPlastik:{Wadah(0,0,0,.026f,.036f,.095f,C(["#c9d6d6","#d9c9ac","#bfd2c6","#d8d3c8"]),.1f);T(0,.047f,0,.033f,.094f);B(0,.03f,0,.03f,.15f,.01f,.003f,C(BrgPlastik),3);break;}
        case Brg.KulitPisang:for(int i=0;i<4;i++){float a=i*PI/2+.3f;var t=new Vector3(.09f*Cos(a),.004f,.09f*Sin(a));var m=new Vector3(0,.028f,0);j.Shape.Leaf(m,t,.022f,new(v==0?"#c9a52c":"#8a6a24"));j.Shape.Leaf(t,m,.021f,new("#d9cfa0"));}T(0,.012f,0,.06f,.024f);break;
        case Brg.Kotoran:S(0,0,0,C(["#3d2b1b","#4a3520","#2f2418"]),(0,0),(.05f,0),(.045f,.013f),(.026f,.018f),(.022f,.027f),(0,.033f));S(.045f,0,.02f,"#4a3520",(0,0),(.024f,0),(.016f,.012f),(0,.015f));T(0,.013f,0,.045f,.026f);break;
        case Brg.DaunKering:{var c=C(["#8a6a35","#a5803c","#6f5a2e","#7d7a3a"]);for(int i=0;i<2;i++){var q=new Vector3(-.06f,.004f,-.02f+.04f*i);var t=new Vector3(.06f,.012f,.02f-.03f*i);j.Shape.Leaf(q,t,.024f,new(c));j.Shape.Leaf(t,q,.024f,new Color(c).Darkened(.2f));}K(0,.008f,0,.12f,.014f,.07f);break;}
        case Brg.Styrofoam:P(0,.03f,0,.19f,.055f,.12f,"#e6e2d6");P(0,.064f,-.055f,.19f,.012f,.10f,"#dcd8cb");P(.02f,.058f,0,.12f,.006f,.07f,v==0?"#b5612c":"#caa04a");K(0,.034f,0,.19f,.068f,.12f);break;
        case Brg.TongSampah:Wadah(0,0,0,.17f,.23f,.60f,C(["#2a62a4","#2f7d54","#4b4c4a","#b7562b"]),.35f);S(0,.33f,0,"#3a3329",(0,.05f),(.17f,.02f),(.19f,0),(0,-.01f));for(int i=0;i<6;i++){float a=i*1.1f;P(.09f*Cos(a),.38f,.09f*Sin(a),.09f,.03f,.07f,C(["#d8d3c5","#b52f28","#e0b52e","#54814b"],i));}Dinding(.17f,.23f,.60f);T(0,.17f,0,.17f,.33f);break;
        case Brg.KainTergeletak:{var c=new Color(KuBaju[(v*5+1)%KuBaju.Length]);const int n=7;Vector3 V(int a,int e){float x=-.24f+.48f*a/n,z=-.17f+.34f*e/n;return new(x+.035f*Sin(e*2.1f+v),.006f+.042f*Max(0,Sin(a*1.9f+v)*Cos(e*1.6f+v*2)),z+.03f*Cos(a*1.7f+v));}
            for(int i=0;i<n;i++)for(int k=0;k<n;k++){if((i==0||i==n-1)&&(k==0||k==n-1))continue;var t=(k+v)%3==0&&v%3==0?c.Lightened(.18f):c.Darkened(.05f*((i+k)%2));KaUpQuad(j.Shape,V(i,k),V(i+1,k),V(i+1,k+1),V(i,k+1),t);}
            K(0,.016f,0,.42f,.03f,.28f);break;}
        case Brg.Sandal:{var c=C(["#2a62a4","#b8322c","#2b2a2a","#2f7d54","#d8d2c0","#7a4a2c","#c25a86","#4a6f86"]);P(0,.012f,0,.09f,.022f,.24f,c);P(0,.024f,0,.082f,.003f,.23f,"#c9c3b3");foreach(int x in new[]{-1,1}){B(0,.026f,.06f,x*.022f,.048f,.02f,.006f,c,4);B(x*.022f,.048f,.02f,x*.043f,.022f,-.03f,.006f,c,4);}K(0,.014f,0,.09f,.028f,.24f);break;}
        case Brg.Bantal:{var c=C(["#c9bfa8","#8fa3ad","#c79a8a","#b9b58a"]);P(0,.055f,0,.46f,.07f,.30f,c);P(0,.06f,0,.38f,.12f,.24f,c);P(.08f,.121f,.03f,.14f,.002f,.09f,"#8a6f45");K(0,.06f,0,.46f,.11f,.30f);break;}
        case Brg.TikarGulung:{var c=C(["#b48f54","#3f7d6a","#a2493a"]);B(0,0,0,0,1.15f,0,.065f,c,10);foreach(float y in new[]{.25f,.85f})B(0,y,0,0,y+.03f,0,.068f,"#4a3a25",10);T(0,.575f,0,.066f,1.15f);break;}
        case Brg.SapuLidi:B(0,.42f,0,0,1.25f,0,.012f,"#a98d55",5);for(int i=0;i<16;i++){float a=i*2.4f,r=.03f+.05f*(i%4)/3f;B(.012f*Cos(a),.46f,.012f*Sin(a),r*Cos(a),0,r*.6f*Sin(a),.0035f,i%3==0?"#8a6a35":"#c09659",3);}B(0,.40f,0,0,.47f,0,.021f,C(BrgPlastik));T(0,.84f,0,.013f,.82f);K(0,.22f,0,.14f,.44f,.07f);break;
        case Brg.Sekop:B(0,.32f,0,0,1.05f,0,.015f,"#9a7a4c",6);B(-.06f,1.10f,0,.06f,1.10f,0,.013f,"#9a7a4c",5);B(0,1.04f,0,0,1.10f,0,.013f,"#9a7a4c",5);for(int f=0;f<2;f++){Vector3 A=new(-.11f,.32f,0),D=new(.11f,.32f,0),E=new(.10f,.08f,.02f),G=new(0,0,.03f),H=new(-.10f,.08f,.02f);var c=new Color("#7a7770");if(f==0){j.Shape.FlatQuad(A,D,E,H,c);j.Shape.FlatTri(H,E,G,c);}else{j.Shape.FlatQuad(D,A,H,E,c.Darkened(.2f));j.Shape.FlatTri(E,H,G,c.Darkened(.2f));}}T(0,.70f,0,.018f,.80f);K(0,.16f,.012f,.22f,.32f,.03f);break;
        case Brg.Palu:B(0,.016f,-.14f,0,.016f,.13f,.013f,"#a07b4a",6);P(0,.022f,.14f,.11f,.036f,.036f,"#5f5d58");K(0,.016f,0,.026f,.028f,.28f);K(0,.02f,.14f,.11f,.038f,.038f);break;
        case Brg.Gayung:Wadah(0,0,0,.06f,.075f,.10f,dye);B(0,.09f,.07f,0,.095f,.21f,.012f,dye,5);T(0,.05f,0,.073f,.10f);K(0,.092f,.14f,.026f,.026f,.14f);break;
        case Brg.Tangga:{string c=C(KuPapan,1);foreach(int x in new[]{-1,1}){B(x*.20f,0,0,x*.17f,2.3f,0,.027f,c,5);K(x*.185f,1.15f,0,.055f,2.3f,.055f);}for(int i=0;i<8;i++){B(-.20f,.22f+.27f*i,0,.20f,.22f+.27f*i,0,.018f,C(KuPapan,3),5);K(0,.22f+.27f*i,0,.36f,.036f,.036f);}break;}
        case Brg.GerobakDorong:{var c=new Color(C(["#3f7d54","#b7562b","#4a6f86"]));Vector3[] lo=[new(-.20f,.26f,-.22f),new(.20f,.26f,-.22f),new(.17f,.26f,.24f),new(-.17f,.26f,.24f)],hi=[new(-.32f,.55f,-.36f),new(.32f,.55f,-.36f),new(.27f,.52f,.40f),new(-.27f,.52f,.40f)];
            for(int i=0;i<4;i++){int k=(i+1)%4;j.Shape.FlatQuad(lo[i],lo[k],hi[k],hi[i],c);j.Shape.FlatQuad(lo[k],lo[i],hi[i],hi[k],c.Darkened(.25f));}KaUpQuad(j.Shape,lo[0],lo[1],lo[2],lo[3],c.Darkened(.2f));j.Shape.FlatQuad(lo[0],lo[1],lo[2],lo[3],c.Darkened(.4f));
            for(int i=0;i<14;i++)j.Beam(new(0,.17f+.15f*Sin(i*Tau/14),.42f+.15f*Cos(i*Tau/14)),new(0,.17f+.15f*Sin((i+1)*Tau/14),.42f+.15f*Cos((i+1)*Tau/14)),.026f,"#1e1e1f",5);
            foreach(int x in new[]{-1,1}){B(x*.04f,.17f,.42f,x*.22f,.27f,-.2f,.016f,"#5a5852");B(x*.22f,.27f,-.2f,x*.27f,.56f,-.86f,.016f,"#5a5852");B(x*.20f,.25f,-.12f,x*.22f,0,-.24f,.015f,"#5a5852");K(x*.21f,.13f,-.20f,.04f,.26f,.10f);}
            s.Add((new CylinderShape3D{Radius=.17f,Height=.05f},new(new Basis(Vector3.Forward,PI/2),new(0,.17f,.42f))));s.Add((new ConvexPolygonShape3D{Points=lo.Concat(hi).ToArray()},Transform3D.Identity));K(0,.53f,-.62f,.54f,.03f,.46f);break;}
        case Brg.KotakPerkakas:P(0,.08f,0,.40f,.15f,.18f,dye);P(0,.165f,0,.41f,.025f,.19f,"#3b3a38");B(-.10f,.18f,0,-.08f,.23f,0,.008f,"#2b2a29",4);B(-.08f,.23f,0,.08f,.23f,0,.011f,"#2b2a29",5);B(.08f,.23f,0,.10f,.18f,0,.008f,"#2b2a29",4);P(0,.13f,.092f,.05f,.04f,.01f,"#c1bdb1");K(0,.09f,0,.41f,.18f,.19f);break;
        case Brg.PapanCatur:P(0,.012f,0,.40f,.024f,.40f,"#5a3820");for(int i=0;i<8;i++)for(int k=0;k<8;k++)P(-.1575f+.045f*i,.0245f,-.1575f+.045f*k,.045f,.003f,.045f,(i+k)%2==0?"#e6d3a6":"#5f3a22");K(0,.013f,0,.40f,.026f,.40f);break;
        case Brg.Bidak:{ // 0..5 white, 6..11 black: pawn rook knight bishop queen king
            string c=v<6?"#e8dcb8":"#2a1c14";int k=v%6;float h=new[]{.034f,.038f,.043f,.047f,.055f,.060f}[k];S(0,0,0,c,(0,0),(.0145f,0),(.0145f,.006f),(.008f,.011f),(.006f,h*.62f),(.0095f,h*.68f),(k==1?.011f:.008f,h*.80f),(k==1?.011f:.0045f,h*.97f),(0,h*.99f));
            if(k==0)S(0,h*.66f,0,c,(0,0),(.009f,.006f),(0,.013f));if(k==2)P(0,h*.86f,.004f,.010f,.014f,.021f,c);if(k==5){P(0,h+.004f,0,.003f,.012f,.003f,c);P(0,h+.004f,0,.009f,.003f,.003f,c);}
            T(0,h*.2f,0,.0145f,h*.4f);T(0,h*.7f,0,.009f,h*.6f);break;}
        case Brg.Bola:{var c0=new Color(C(["#c9402e","#e3dccb","#2f6fb0"]));var c1=new Color(C(["#e6ddc6","#26262a","#e0b52e"]));for(int i=0;i<12;i++)for(int k=0;k<8;k++){Vector3 Q(int a,int e){float x=a*Tau/12,y=e*PI/8;return new(.108f*Sin(y)*Cos(x),.11f-.108f*Cos(y),.108f*Sin(y)*Sin(x));}
                var t=(i/2+k/2)%2==0?c0:c1;if(k==0)j.Shape.Tri(Q(i,0),Q(i+1,1),Q(i,1),t);else if(k==7)j.Shape.Tri(Q(i,7),Q(i+1,7),Q(i,8),t);else j.Shape.Quad(Q(i,k),Q(i+1,k),Q(i+1,k+1),Q(i,k+1),t);}
            s.Add((new SphereShape3D{Radius=.11f},new(Basis.Identity,new(0,.11f,0))));break;}
        case Brg.Boneka:{var c=C(["#a87a4a","#c98fa6","#7d93ad"]);S(0,0,0,c,(0,0),(.05f,.01f),(.065f,.06f),(.045f,.12f),(0,.13f));S(0,.12f,0,c,(0,0),(.045f,.02f),(.05f,.055f),(.03f,.095f),(0,.105f));foreach(int x in new[]{-1,1}){S(x*.036f,.20f,0,c,(0,0),(.016f,.01f),(0,.03f));B(x*.05f,.10f,0,x*.09f,.05f,.03f,.018f,c,6);B(x*.03f,.02f,.02f,x*.045f,.02f,.09f,.021f,c,6);P(x*.017f,.185f,.046f,.008f,.010f,.006f,"#1b1a1a");}K(0,.115f,.01f,.12f,.23f,.11f);break;}
        case Brg.SepedaAnak:{Sepeda(.155f,.62f,C(BrgPlastik));foreach(int x in new[]{-1,1}){for(int i=0;i<10;i++)j.Beam(new(x*.13f,.05f+.045f*Sin(i*Tau/10),-.31f+.045f*Cos(i*Tau/10)),new(x*.13f,.05f+.045f*Sin((i+1)*Tau/10),-.31f+.045f*Cos((i+1)*Tau/10)),.010f,"#26262a",4);B(x*.13f,.05f,-.31f,0,.155f,-.31f,.007f,"#8d8a80",4);K(x*.13f,.05f,-.31f,.02f,.10f,.10f);}K(0,.155f,.31f,.04f,.31f,.31f);K(0,.26f,-.05f,.05f,.30f,.60f);K(0,.42f,.20f,.28f,.03f,.04f);break;}
        case Brg.KurunganAyam:for(int i=0;i<18;i++){float a=i*Tau/18;Vector3 Q(float r,float y,float e)=>new(r*Cos(a+e),y,r*Sin(a+e));Vector3[] rib=[Q(.33f,0,0),Q(.33f,.24f,.06f),Q(.25f,.45f,.12f),Q(.06f,.57f,.16f)];for(int k=1;k<4;k++)j.Beam(rib[k-1],rib[k],.007f,i%3==0?"#8f7340":"#b3935a",4);foreach(var (r,y) in new[]{(.33f,.02f),(.335f,.20f),(.27f,.42f)})j.Beam(Q(r,y,0),Q(r,y,Tau/18),.008f,"#a0824c",4);}S(0,.56f,0,"#8f7340",(.06f,0),(.05f,.02f),(0,.02f));T(0,.12f,0,.33f,.24f);T(0,.36f,0,.25f,.24f);T(0,.53f,0,.10f,.10f);break;
        case Brg.Helm:{var c=C(["#1c8a45","#232325","#8f2320","#c7c3b8","#27466e"]);S(0,0,0,c,(.095f,0),(.125f,.05f),(.13f,.11f),(.10f,.18f),(.05f,.215f),(0,.222f));S(0,0,0,"#2b2724",(0,.05f),(.09f,.04f),(.095f,0));P(0,.10f,.105f,.20f,.07f,.05f,"#20282c");T(0,.06f,0,.125f,.12f);T(0,.16f,0,.10f,.10f);break;}
        case Brg.Payung:{var c=C(["#26262a","#8f2320","#2a62a4","#c25a86"]);S(0,.10f,0,c,(0,0),(.012f,.02f),(.032f,.40f),(.018f,.52f),(0,.53f));B(0,0,0,0,.86f,0,.006f,"#a9a69c",4);B(0,.86f,0,.05f,.87f,0,.010f,"#3a2a1c",5);B(.05f,.87f,0,.06f,.80f,0,.010f,"#3a2a1c",5);T(0,.05f,0,.012f,.10f);T(0,.38f,0,.030f,.56f);T(0,.74f,0,.012f,.26f);break;}
        case Brg.Handuk:{ // a shirt or a towel, gathered at the nail and falling in folds
            var c=new Color(KuBaju[v%KuBaju.Length]);bool baju=v%3!=0;const int n=8,m=6;
            Vector3 V(int a,int e){float s=a/(float)n*2-1,y=.70f-.68f*e/m,lebar=e==0?.05f:baju?(e==1?.21f:.165f+.006f*e):.10f+.022f*e;return new(s*lebar+.012f*Sin(e*1.7f+v),y-(e==1&&baju?.05f*Abs(s):0)+(e==m?.018f*Sin(a*2.1f+v):0),.022f+.016f*Sin(a*1.9f+v*1.3f)*Min(1,e*.4f));}
            for(int i=0;i<n;i++)for(int k=0;k<m;k++){var t=!baju&&k%2==0?c.Lightened(.16f):c.Darkened(.10f*((i+v)%2));j.Shape.FlatQuad(V(i,k+1),V(i+1,k+1),V(i+1,k),V(i,k),t);j.Shape.FlatQuad(V(i+1,k+1),V(i,k+1),V(i,k),V(i+1,k),t.Darkened(.2f));}
            K(0,.35f,.02f,.32f,.66f,.045f);break;}
        case Brg.Sutil:B(0,.08f,0,0,.34f,0,.008f,"#6b4c30",5);P(0,.04f,0,.075f,.085f,.004f,"#aaa79c");K(0,.04f,0,.075f,.085f,.012f);T(0,.21f,0,.009f,.26f);break;
        case Brg.Motor: // visuals come from Bike(); hull stands on tyre and side stand
            K(0,.31f,-.61f,.11f,.62f,.62f);K(0,.31f,.61f,.11f,.62f,.62f);K(0,.55f,0,.26f,.50f,1.0f);K(-.10f,.14f,-.12f,.22f,.28f,.16f);K(.09f,.14f,.02f,.16f,.28f,.10f);K(0,1.05f,.38f,.66f,.08f,.10f);K(0,.80f,-.30f,.24f,.16f,.70f);break;
        }
    }
}
