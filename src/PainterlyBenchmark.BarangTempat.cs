using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Where things stand and why. Clutter follows use: every group is the trace of
// somebody's work, storage or rest against the wall they live behind. A lane
// keeps its passing width; everything beside that width is occupied.
public partial class PainterlyBenchmark
{
    private sealed class BrgPetak{public readonly List<Benda> Isi=new();public readonly List<Adegan> Adegan=new();public bool Tampil;public Node3D? Lekat;}
    private readonly Dictionary<Vector2I,BrgPetak> brgPetak=new();
    private readonly List<BrgPetak> brgDekat=new();
    private readonly record struct Tapak(Vector2 C,Vector2 U,float W,float D,int L); // half extents
    private readonly Dictionary<Vector2I,List<Tapak>> brgTapak=new();
    private readonly Dictionary<Vector2I,List<Persil>> brgPintu=new();
    private readonly Dictionary<Vector2I,List<(Vector2 A,Vector2 B)>> brgJalan=new();
    private readonly Dictionary<(int,Vector2I),List<(Vector2 A,Vector2 B)>> brgLorong=new();
    private static Vector2I BrgSel(Vector2 p)=>new(Mathf.FloorToInt(p.X/8),Mathf.FloorToInt(p.Y/8));
    private int BrgRadius=>tier==Tier.Low?3:tier==Tier.Medium?4:5;

    private void BrgMulai(){
        foreach(var h in parcels)TkCatat(brgPintu,new Rect2(h.Door,Vector2.Zero),3.7f,h);
        for(int i=0;i<junctions.Count;i++)foreach(int j in junctions[i].Next)if(j>i)TkCatat(brgJalan,TkKotak([junctions[i].Point,junctions[j].Point]),.6f,(junctions[i].Point,junctions[j].Point));
        foreach(var (level,line) in tkJalur)for(int i=1;i<line.Length;i++){
            var box=TkKotak([line[i-1],line[i]]).Grow(.6f);var lo=TkSel(box.Position);var hi=TkSel(box.End);
            for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++){var k=(level,new Vector2I(x,y));if(!brgLorong.TryGetValue(k,out var l))brgLorong[k]=l=new();l.Add((line[i-1],line[i]));}
        }
        FsMulai();
    }
    // Half of the width that must stay passable, from what really uses it.
    private static float BrgSisa(float w)=>w<1.25f?w*.5f-.13f:Min(w*.5f-.14f,Max(.40f,w*.21f+(w>=3.7f?.90f:w>2.6f?.44f:.28f)));
    private bool BrgBebas(Vector2 p,int level,bool jalan=true){
        if(level>0){
            bool on=false;
            if(tkDekSel.TryGetValue(TkSel(p),out var deks))foreach(var d in deks)
                if(d.Level==level && d.Box.HasPoint(p) && Geometry2D.IsPointInPolygon(p,d.V)){if(d.Kind==1)return false;on=true;if(d.Kind==2)foreach(var o in TkPerabot(d))if(o.P.DistanceTo(p)<o.R+.06f)return false;}
            if(!on)return false;
            if(jalan&&brgLorong.TryGetValue((level,TkSel(p)),out var lines))foreach(var (a,b) in lines)if(Geometry2D.GetClosestPointToSegment(p,a,b).DistanceSquaredTo(p)<.30f*.30f)return false;
            if(tkTepiSel.TryGetValue(TkSel(p),out var rims))foreach(var (l,e) in rims)if(l==level && e.Jenis==2 && Geometry2D.GetClosestPointToSegment(p,e.A,e.B).DistanceTo(p)<.62f)return false;
            if(tkTanggaSel.TryGetValue(TkSel(p),out var up))foreach(var t in up){if(t.From!=level)continue;var q=t.Local(p);if(Abs(q.X)<t.W*.5f+.08f && q.Y>-.7f && q.Y<t.L+.08f)return false;}
            return true;
        }
        float u=p.X-Kali(p.Y);
        if(p.Y<1||p.Y>849||u<-73||p.X>eastLimit-.6f||u>-25.7f&&u<.75f)return false;
        if(KAV2WallMate(null!,p)!=null||TkIsiDi(p)!=null)return false;
        if(!KADensityClear(p)||!KaAlleyEdgeAllows(p))return false;
        if(tkTanggaSel.TryGetValue(TkSel(p),out var fl))foreach(var t in fl){if(t.From!=0)continue;var q=t.Local(p);if(Abs(q.X)<t.W*.5f+.08f && q.Y>-.9f && q.Y<t.L+.08f)return false;}
        if(brgPintu.TryGetValue(TkSel(p),out var homes))foreach(var h in homes){
            var v=p-h.Door;float x=Abs(v.Dot(h.Out.Orthogonal())),z=v.Dot(h.Out);
            if(z>-.05f && z<1.0f && x<h.EntryWidth*.5f+.10f)return false;
            if(BrgDagangan(h,p))return false;
        }
        if(LlParkirDi(p))return false;
        if(!jalan)return true;
        foreach(var (a,b,w) in KAV2StreetEdges(p)){float need=BrgSisa(w);if(Geometry2D.GetClosestPointToSegment(p,a,b).DistanceSquaredTo(p)<need*need)return false;}
        if(brgJalan.TryGetValue(TkSel(p),out var walks))foreach(var (a,b) in walks)if(Geometry2D.GetClosestPointToSegment(p,a,b).DistanceSquaredTo(p)<.40f*.40f)return false;
        return true;
    }
    // Does this point fall on a shop's own counter, shelf, stall or cart?
    private bool BrgDagangan(Persil h,Vector2 p){
            var v=p-h.Door;float x=Abs(v.Dot(h.Out.Orthogonal())),z=v.Dot(h.Out);
            if(h.Use==0)return false;
            BrgMuka(h);
            if(kav2FrontByParcel.GetValueOrDefault(h.Key) is {} f && f.Touch(p,.34f))return true;
            if(kav2NicheByParcel.GetValueOrDefault(h.Key) is {} n && n.Touch(p,.10f))return true;
            if(h.Use>13 && z>-.05f && z<.9f && x<h.Width*.5f)return true;
            if(BrgGerobak(h) is {} g){var q=p-g;if(Abs(q.Dot(h.Out))<.55f && Abs(q.Dot(h.Out.Orthogonal()))<1.05f)return true;}
            return false;
    }
    // Shop fittings are planned from the same numbers the house builder uses.
    private void BrgMuka(Persil h){
        if(h.RoadWidth==0)h.RoadWidth=KAV2RoadWidthAt(h.Door+h.Out*.35f);
        if(h.Use is <1 or >14||h.Width<2.55f)return;
        if(h.Width>3.6f && h.RoadWidth>=2.2f){float span=Min(h.Width*.5f-.95f,2.29f);if(KAV2FitFront(h,(h.Key%2==0?1:-1)*(.84f+span*.5f),span)!=null)return;}
        KAV2FitNiche(h);
    }
    private Vector2? BrgGerobak(Persil h){
        if(h.RoadWidth<4.2f||h.Width<=4.55f||!((h.Key%5==0 && h.Use!=16 && h.Use!=19)||h.Use==14))return null;
        float cx=(h.Use>0?-(h.Key%2==0?1:-1):1)*(h.Width*.5f-1.06f);return h.Door+h.Out*.74f-h.V[0].DirectionTo(h.V[1])*cx;
    }
    private bool BrgLapang(Tapak t,bool catat=true){
        var n=new Vector2(-t.U.Y,t.U.X);var ext=t.U.Abs()*t.W+n.Abs()*t.D;var lo=BrgSel(t.C-ext);var hi=BrgSel(t.C+ext);
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++)if(brgTapak.TryGetValue(new(x,y),out var l))foreach(var o in l){
            if(o.L!=t.L)continue;var d=o.C-t.C;var m=new Vector2(-o.U.Y,o.U.X);bool apart=false;
            foreach(var a in new[]{t.U,n,o.U,m}){
                float r=t.W*Abs(a.Dot(t.U))+t.D*Abs(a.Dot(n))+o.W*Abs(a.Dot(o.U))+o.D*Abs(a.Dot(m));
                if(Abs(d.Dot(a))>r+.012f){apart=true;break;}
            }
            if(!apart)return false;
        }
        if(catat)for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++){var k=new Vector2I(x,y);if(!brgTapak.TryGetValue(k,out var l))brgTapak[k]=l=new();l.Add(t);}
        return true;
    }

    // ---- the hand that sets a group down -----------------------------------
    private sealed class Tukang(PainterlyBenchmark g,BrgPetak p,Vector2 o,Vector2 n,int level,int seed){
        public readonly Vector2 O=o,N=n,X=n.Orthogonal();public readonly int L=level,Seed=seed;private int ke;
        public float A(int salt)=>Acak(Seed,salt);
        public T Satu<T>(int salt,params T[] a)=>a[(int)(A(salt)*a.Length)%a.Length];
        public Vector2 Di(float x,float z)=>O+X*x+N*z;
        public Basis Arah(float yaw)=>new Basis(new(X.X,0,X.Y),Vector3.Up,new(N.X,0,N.Y))*new Basis(Vector3.Up,yaw);
        private Benda Jadi(Brg k,int v,Transform3D t){var b=new Benda(k,v,t,L){Petak=p};p.Isi.Add(b);if(brgData[k].Tinggi>1.1f)g.BrgLapang(new(b.Di,X,brgData[k].Panjang>0?brgData[k].Panjang:.40f,.2f,L+20));return b;}
        // On a nail: `kait` is the point of the thing the nail holds.
        public void Gantung(Brg k,float x,float tinggi,Basis arah,Vector3 kait,float keluar){
            int r=Rupa(-1);var basis=Arah(0)*arah;var q=Di(x,keluar);var o=new Vector3(q.X,g.BrgAlas(O,L)+tinggi,q.Y);Jadi(k,r,new(basis,o-basis*kait)).Paku=o;}
        private int Rupa(int v)=>v>=0?v:(int)(Acak(Seed*3+ke++,77)*97);
        public Benda Taruh(Brg k,float x,float z,float yaw=0,float y=0,int v=-1){var q=Di(x,z);return Jadi(k,Rupa(v),new(Arah(yaw),new(q.X,g.BrgAlas(q,L)+y,q.Y)));}
        // Propped on the wall at the angle friction will hold.
        public Benda Sandar(Brg k,float x,float lean=.19f,float maju=0,int v=-1){
            int r=Rupa(v);var box=g.BrgDapat(k,r).Jala.GetAabb();float z=box.Size.Y*Sin(lean)+box.End.Z+.012f+maju;var q=Di(x,z);
            return Jadi(k,r,new(Arah(0)*new Basis(Vector3.Right,-lean),new(q.X,g.BrgAlas(q,L)+box.End.Z*Sin(lean)+.002f,q.Y)));}
        // Lying flat, long side along yaw.
        public Benda Rebah(Brg k,float x,float z,float yaw,float y=0,int v=-1){
            int r=Rupa(v);var box=g.BrgDapat(k,r).Jala.GetAabb();var b=Arah(yaw)*new Basis(Vector3.Right,PI/2);var q=Di(x,z);var c=b*new Vector3(0,box.GetCenter().Y,0);
            return Jadi(k,r,new(b,new(q.X-c.X,g.BrgAlas(q,L)+box.End.Z+y+.002f,q.Y-c.Z)));}
        public Benda Atas(Benda alas,Brg k,float x,float z,float yaw=0,int v=-1,float naik=0){
            var t=alas.T;var d=brgData[alas.Jenis];return Jadi(k,Rupa(v),new(t.Basis*new Basis(Vector3.Up,yaw),t*new Vector3(x,(d.Meja>0?d.Meja:BrgTumpuk(alas.Jenis))+naik+.001f,z)));}
        public Adegan Main(Kegiatan k,params Benda[] alat){var a=new Adegan(k,O+N*.5f,L,Seed,alat);p.Adegan.Add(a);return a;}
        public (Vector2,float) Tempat(float x,float z,float yaw){var q=Di(x,z);var f=Arah(yaw).Z;return(q,Atan2(f.X,f.Z));}
    }
    private static float BrgTumpuk(Brg b)=>b switch{Brg.Kardus=>.306f,Brg.KratBotol=>.292f,Brg.Bata=>.053f,Brg.Batako=>.191f,Brg.KarungPasir=>.161f,Brg.BanBekas=>.167f,Brg.Genteng=>.042f,Brg.Karung=>.40f,Brg.Keranjang=>.285f,
        Brg.TvTabung=>.446f,Brg.LemariRusak=>1.552f,Brg.RakKayu=>1.034f,Brg.KulkasRusak=>1.281f,Brg.MesinCuci=>.862f,Brg.Drum=>.842f,Brg.KotakPerkakas=>.181f,Brg.Baskom=>.146f,Brg.Ember=>.262f,Brg.PapanCatur=>.0265f,_=>brgData[b].Tinggi};

    private sealed record Pola(string Nama,float W,float D,float Bobot,Action<Tukang> Buat,Func<Konteks,float>? Kali=null);
    private readonly record struct Konteks(int Use,int Level,float Road,bool Teras);
    private Pola[]? pola;
    private static float DiAtasSaja(Konteks k)=>k.Level>0?1:0;
    private static float DiTanah(Konteks k)=>k.Level==0?1:0;
    private static Func<Konteks,float> Lebih(float base0,float bonus,params int[] use)=>k=>use.Contains(k.Use)?bonus:base0;
    private static readonly Brg[] Bunga=[Brg.PotTanah,Brg.PotKaleng,Brg.PotCabai,Brg.LidahMertua];
    private static readonly Brg[] Botolan=[Brg.BotolPlastik,Brg.Kaleng,Brg.GelasPlastik,Brg.BotolKaca];
    private Pola[] BrgPola()=>pola??=[
        // --- people at rest or at work ---
        new("catur",1.70f,1.02f,5,t=>{
            var m=t.Taruh(Brg.MejaCatur,0,.46f);var a=t.Taruh(t.Satu(1,Brg.BangkuPlastik,Brg.KursiPlastik),-.55f,.46f,PI/2);var b=t.Taruh(t.Satu(2,Brg.BangkuPlastik,Brg.KursiKayu),.55f,.46f,-PI/2);
            var papan=t.Atas(m,Brg.PapanCatur,0,0);var alat=new List<Benda>{m,papan,a,b};int[] baris=[1,2,3,4,5,3,2,1];
            for(int i=0;i<32;i++){int f=i%8,r=i/8;bool hitam=r>=2;int rank=r switch{0=>0,1=>1,2=>6,_=>7};int jenis=r is 1 or 2?0:baris[f];
                alat.Add(t.Atas(papan,Brg.Bidak,CaturX(rank),CaturZ(f),hitam?-PI/2:PI/2,jenis+(hitam?6:0)));}
            t.Atas(m,Brg.Gelas,.26f,.17f);t.Atas(m,Brg.Gelas,-.26f,-.17f);
            var s=t.Main(Kegiatan.Catur,[..alat]);s.Kursi(a,b);s.Berdiri(t.Tempat(.10f,.94f,PI));}),
        new("ngopi",1.75f,1.10f,6,t=>{
            var m=t.Taruh(t.Satu(1,Brg.MejaKayu,Brg.MejaPlastik),0,.44f);Brg k=t.Satu(2,Brg.KursiPlastik,Brg.BangkuPlastik,Brg.KursiKayu);
            var a=t.Taruh(k,-.66f,.44f,PI/2+.1f);var b=t.Taruh(k,.66f,.44f,-PI/2-.15f);
            var g1=t.Atas(m,Brg.Gelas,-.22f,.10f);var g2=t.Atas(m,Brg.Gelas,.22f,-.08f);t.Atas(m,Brg.Termos,.02f,-.17f);t.Atas(m,Brg.Toples,-.16f,-.17f);t.Atas(m,Brg.Piring,.06f,.10f);
            t.Main(Kegiatan.Ngopi,m,g1,g2).Kursi(a,b);},Lebih(1,2.6f,1,3,8,13)),
        new("bangku",1.45f,.80f,7,t=>{
            var b=t.Taruh(Brg.BangkuPanjang,0,.24f);var alat=new List<Benda>{b};
            if(t.A(1)<.5f)alat.Add(t.Taruh(Brg.Koran,.52f,.62f,.4f));if(t.A(2)<.5f)t.Taruh(Brg.Gelas,-.62f,.40f);
            t.Main(Kegiatan.Santai,[..alat]).Bangku(b,2);}),
        new("kursi sendiri",.62f,.86f,5,t=>{var k=t.Taruh(t.Satu(1,Brg.KursiPlastik,Brg.KursiKayu),0,.32f);t.Main(Kegiatan.Santai,k).Kursi(k);if(t.A(3)<.5f)t.Taruh(Brg.Sandal,.2f,.70f,.3f);}),
        new("sofa bekas",.95f,1.0f,2.2f,t=>{var k=t.Taruh(Brg.SofaBekas,0,.44f);t.Main(Kegiatan.Santai,k).Kursi(k);t.Atas(k,Brg.Bantal,-.1f,-.05f,0,-1,-.33f);}),
        new("cuci",1.35f,1.05f,4,t=>{
            var w=t.Taruh(Brg.Baskom,0,.74f);var kain=t.Taruh(Brg.KainTergeletak,0,.74f,0,.10f);t.Taruh(Brg.Ember,.46f,.62f);t.Taruh(Brg.Keranjang,-.46f,.36f,.1f);var g=t.Taruh(Brg.Gayung,.45f,.92f,1.2f);
            t.Main(Kegiatan.Cuci,w,kain).Berdiri(t.Tempat(0,.30f,0));},Lebih(1,3,6)),
        new("pilah rongsok",1.55f,1.10f,5,t=>{
            var k=t.Taruh(Brg.Karung,.44f,.40f);var alat=new List<Benda>{k};
            for(int i=0;i<9;i++){float a=i*2.4f,r=.05f+.075f*Sqrt(i);var b=Botolan[(int)(t.A(20+i)*4)];alat.Add(t.Taruh(b,-.36f+r*Cos(a),.62f+r*Sin(a),a));}
            t.Taruh(Brg.Karung,.62f,.78f,1);t.Main(Kegiatan.Pilah,[..alat]).Berdiri(t.Tempat(.02f,.32f,-.35f));},Lebih(1,1.4f,9,2)),
        new("bengkel",1.35f,1.08f,4,t=>{
            var o=t.Taruh(t.Satu(1,Brg.MesinRongsok,Brg.KipasAngin,Brg.TvTabung,Brg.MesinRongsok),0,.80f,PI);var p=t.Taruh(Brg.Palu,.30f,.66f,.7f);t.Taruh(Brg.KotakPerkakas,.46f,.36f);t.Taruh(Brg.GulunganKabel,-.48f,.36f);t.Taruh(Brg.Kaleng,-.40f,.72f);
            t.Main(Kegiatan.Tukang,o,p).Berdiri(t.Tempat(0,.30f,0));},Lebih(1,4,9,2)),
        new("siram bunga",1.70f,1.02f,4,t=>{
            var alat=new List<Benda>();for(int i=0;i<4;i++)alat.Add(t.Taruh(Bunga[(int)(t.A(5+i)*4)],-.60f+.40f*i,.20f));
            var e=t.Taruh(Brg.Ember,.62f,.72f);var g=t.Taruh(Brg.Gayung,.36f,.84f,.4f);t.Main(Kegiatan.Siram,[e,g,..alat]).Berdiri(t.Tempat(.05f,.78f,PI));}),
        new("gorengan",1.35f,1.22f,3,t=>{
            var m=t.Taruh(Brg.MejaKayu,0,.86f);var kp=t.Atas(m,Brg.KomporGas,-.10f,0);var w=t.Atas(kp,Brg.Wajan,.16f,0,0,-1,.0f);t.Atas(m,Brg.Piring,.36f,.12f);t.Atas(m,Brg.Piring,.36f,-.12f);t.Taruh(Brg.TabungGas,-.28f,.80f);
            var su=t.Atas(m,Brg.Sutil,.24f,0,0);t.Main(Kegiatan.Masak,m,w,su).Berdiri(t.Tempat(.06f,.30f,0));},Lebih(.5f,3.4f,1,8,12)),
        new("jahit",1.55f,.80f,2.2f,t=>{
            var m=t.Taruh(Brg.MesinJahit,-.30f,.36f,PI/2);var k=t.Taruh(Brg.KursiPlastik,.42f,.36f,-PI/2);var c=t.Atas(m,Brg.KainTergeletak,.0f,.10f,0,-1,-.24f);
            t.Main(Kegiatan.Jahit,m,c).Kursi(k);},Lebih(.5f,5,7)),
        new("nonton tv",1.70f,1.85f,2.4f,t=>{
            var m=t.Taruh(Brg.MejaPlastik,0,.42f);t.Atas(m,Brg.TvTabung,0,-.04f);var a=t.Taruh(Brg.BangkuPlastik,-.42f,1.42f,PI);var b=t.Taruh(Brg.BangkuPlastik,.38f,1.50f,PI);t.Main(Kegiatan.Santai,m).Kursi(a,b);}),
        // --- storage that porters move between ---
        new("tumpukan kardus",1.05f,.74f,5,t=>{
            var alat=new List<Benda>();for(int i=0;i<2;i++){var b=t.Taruh(Brg.Kardus,-.24f+.46f*i,.20f,.05f*(i-.5f));alat.Add(b);var c=t.Atas(b,Brg.Kardus,.01f,0,.06f);alat.Add(c);if(t.A(3+i)<.45f)alat.Add(t.Atas(c,Brg.Kardus,-.01f,.01f,-.05f));}
            t.Main(Kegiatan.Tumpukan,[..alat]).Kosong(t.Taruh(Brg.Kardus,-.24f,.54f),t.Taruh(Brg.Kardus,.22f,.54f));},Lebih(1,2,13,5,14)),
        new("galon",.98f,.70f,4,t=>{var alat=new List<Benda>();for(int i=0;i<3;i++)alat.Add(t.Taruh(Brg.Galon,-.32f+.30f*i,.17f));t.Main(Kegiatan.Tumpukan,[..alat]).Kosong(t.Taruh(Brg.Galon,-.16f,.46f),t.Taruh(Brg.Galon,.14f,.46f));},Lebih(1,4,11,13)),
        new("karung",.98f,.76f,4,t=>{var alat=new List<Benda>();for(int i=0;i<2;i++)alat.Add(t.Taruh(Brg.Karung,-.23f+.46f*i,.24f));t.Main(Kegiatan.Tumpukan,[..alat]).Kosong(t.Taruh(Brg.Karung,-.02f,.62f));},Lebih(1,5,5)),
        new("krat",.62f,.36f,5,t=>{var a=t.Taruh(Brg.KratBotol,0,.18f);var b=t.Atas(a,Brg.KratBotol,.01f,0,.03f);if(t.A(1)<.5f)t.Atas(b,Brg.KratBotol,0,.01f,-.04f);},Lebih(1,3,13,1,3)),
        // --- broken and kept ---
        new("elektronik bekas",1.15f,.62f,4,t=>{var a=t.Taruh(t.Satu(1,Brg.KulkasRusak,Brg.MesinCuci),-.22f,.30f);t.Atas(a,t.Satu(2,Brg.Radio,Brg.PenanakNasi,Brg.Kardus),0,0,.2f);t.Taruh(Brg.TvTabung,.34f,.26f,.2f);t.Atas(t.Taruh(Brg.Bata,.34f,.54f),Brg.Kaleng,0,0);}),
        new("lemari",.95f,.48f,3,t=>{var a=t.Taruh(Brg.LemariRusak,0,.23f);t.Atas(a,Brg.Kardus,-.1f,0,.1f);}),
        new("rak",.86f,.38f,6,t=>{var r=t.Taruh(Brg.RakKayu,0,.18f);foreach(float y in new[]{-.88f,-.444f,0f})for(int i=0;i<4;i++){Brg k=t.Satu(10+i+(int)(y*20),Brg.Toples,Brg.Kaleng,Brg.Panci,Brg.BotolKaca,Brg.Termos,Brg.PotKaleng,Brg.Gelas,Brg.Ceret);if(brgData[k].Tinggi>.38f && y<0)k=Brg.Kaleng;t.Atas(r,k,-.29f+.19f*i,0,0,-1,y);}}),
        new("kasur",.90f,.34f,3,t=>{t.Sandar(Brg.KasurBekas,0,.12f);}),
        new("motor",2.0f,.72f,6,t=>{t.Taruh(Brg.Motor,0,.40f,PI/2);if(t.A(1)<.6f)t.Taruh(Brg.Helm,.86f,.22f);},DiTanah),
        new("gerobak dorong",1.35f,.72f,2.4f,t=>{var g=t.Taruh(Brg.GerobakDorong,.05f,.36f,PI/2);t.Sandar(Brg.Sekop,-.55f);},DiTanah),
        // --- scrap ---
        new("seng bersandar",.80f,.40f,8,t=>{t.Sandar(Brg.SengBekas,0,.17f);if(t.A(1)<.6f)t.Sandar(Brg.SengBekas,.05f,.17f,.035f);}),
        new("papan bersandar",.66f,.38f,8,t=>{for(int i=0;i<3;i++)t.Sandar(t.Satu(4+i,Brg.Papan,Brg.Papan,Brg.Balok),-.22f+.22f*i,.16f+.02f*i);}),
        new("tangga kayu",.50f,.46f,2.5f,t=>{t.Sandar(Brg.Tangga,0,.15f);}),
        new("ban",.66f,.62f,6,t=>{var a=t.Taruh(Brg.BanBekas,0,.31f);int n=(int)(t.A(1)*4);for(int i=0;i<n;i++)a=t.Atas(a,Brg.BanBekas,.015f*Sin(i*2),.01f,i);t.Taruh(Brg.PecahanTanah,.28f,.58f);},Lebih(1,3,9)),
        new("besi tua",2.0f,.44f,5,t=>{for(int i=0;i<3;i++)t.Rebah(i==1?Brg.Pipa:Brg.Besi,0,.10f+.13f*i,PI/2+.04f*(i-1));},k=>k.Level==0?1:.2f),
        new("batu bata",1.05f,.42f,6,t=>{for(int y=0;y<4;y++)for(int i=0;i<4-(y>2?2:0);i++)t.Taruh(Brg.Bata,-.33f+.215f*i+.02f*(y%2),.11f,0,.054f*y);for(int i=0;i<4;i++)t.Taruh(Brg.Bata,-.30f+.22f*i,.32f,t.A(30+i)*3);}),
        new("batako",.90f,.42f,3,t=>{for(int i=0;i<2;i++){var b=t.Taruh(Brg.Batako,-.21f+.42f*i,.12f);if(t.A(2+i)<.7f)t.Atas(b,Brg.Batako,0,0,.03f);}t.Taruh(Brg.BatuKali,.1f,.32f);}),
        new("pasir",1.25f,.40f,3,t=>{for(int i=0;i<2;i++)t.Taruh(Brg.KarungPasir,-.30f+.60f*i,.19f);t.Taruh(Brg.KarungPasir,0,.19f,.04f,.163f);},DiTanah),
        new("batu",.70f,.40f,5,t=>{for(int i=0;i<4;i++)t.Taruh(Brg.BatuKali,-.22f+.16f*i,.16f+.12f*(i%2),i*1.3f);},DiTanah),
        new("genteng",.60f,.36f,3,t=>{for(int i=0;i<2;i++)for(int y=0;y<4;y++)t.Taruh(Brg.Genteng,-.13f+.26f*i,.17f,0,.043f*y);}),
        new("velg",.72f,.24f,3,t=>{t.Sandar(Brg.Velg,-.02f,.20f);t.Taruh(Brg.Kaleng,.31f,.12f);},Lebih(1,3,9)),
        new("drum",.68f,.66f,6,t=>{var d=t.Taruh(Brg.Drum,0,.32f);if(t.A(1)<.5f)t.Atas(d,Brg.Ember,.03f,0);else t.Atas(d,Brg.PotKaleng,0,.02f);}),
        new("jerigen",.72f,.32f,5,t=>{for(int i=0;i<3;i++)t.Taruh(Brg.Jerigen,-.22f+.22f*i,.16f,.1f*(i-1));},Lebih(1,2.5f,11,9,2)),
        new("gas",.62f,.32f,2.5f,t=>{for(int i=0;i<2;i++)t.Taruh(Brg.TabungGas,-.15f+.30f*i,.16f);},Lebih(.7f,3,1,8,13)),
        new("sampah kantong",.98f,.62f,8,t=>{for(int i=0;i<4;i++)t.Taruh(Brg.KantongSampah,-.31f+.31f*(i%3),.21f+(i>2?.30f:0),i);for(int i=0;i<3;i++)t.Taruh(Botolan[(int)(t.A(9+i)*4)],-.02f+.19f*i,.49f+.06f*(i%2),i);}),
        new("tong sampah",.66f,.56f,7,t=>{t.Taruh(Brg.TongSampah,-.05f,.27f);t.Taruh(Brg.KantongSampah,-.05f,.27f,0,.46f);for(int i=0;i<2;i++)t.Taruh(Brg.Bungkus,.22f,.2f+.2f*i,i);}),
        // --- small things that fit a hand-wide ledge ---
        new("pot berjajar",.95f,.32f,12,t=>{for(int i=0;i<3;i++)t.Taruh(Bunga[(int)(t.A(5+i)*4)],-.31f+.31f*i,.165f,i);}),
        new("pot satu",.36f,.34f,9,t=>{t.Taruh(Brg.PotTanah,0,.17f);}),
        new("vas",.70f,.36f,3,t=>{var b=t.Taruh(Brg.Kardus,-.10f,.17f);t.Atas(b,Brg.VasBunga,.0f,0);t.Taruh(Brg.PotCabai,.23f,.16f);}),
        new("pot kaleng",.50f,.24f,10,t=>{for(int i=0;i<2;i++)t.Taruh(i==0?Brg.PotKaleng:Brg.PotCabai,-.12f+.25f*i,.12f);}),
        new("ember",.82f,.48f,8,t=>{t.Taruh(Brg.Ember,-.22f,.17f);t.Taruh(Brg.Baskom,.17f,.24f);t.Taruh(Brg.Gayung,-.20f,.40f,1.4f);}),
        new("cucian",.94f,.44f,6,t=>{t.Taruh(Brg.Keranjang,-.20f,.20f);var b=t.Taruh(Brg.Ember,.18f,.18f);t.Taruh(Brg.KainTergeletak,.18f,.18f,.4f,.262f);},Lebih(1,3,6)),
        new("sepatu",.62f,.28f,11,t=>{for(int i=0;i<4;i++)t.Taruh(Brg.Sandal,-.22f+.13f*i+(i>1?.04f:0),.14f,(t.A(3+i)-.5f)*.9f,0,(int)(t.A(7+i/2)*8));}),
        new("botol",.44f,.13f,9,t=>{for(int i=0;i<4;i++)t.Taruh(Botolan[(int)(t.A(5+i)*4)],-.15f+.10f*i,.055f,i);}),
        new("pipa",.24f,.30f,8,t=>{t.Sandar(Brg.Pipa,-.05f,.11f);t.Sandar(Brg.Pipa,.05f,.12f);}),
        new("sapu",.30f,.30f,6,t=>{t.Sandar(Brg.SapuLidi,0,.17f);}),
        new("payung",.24f,.22f,4,t=>{t.Sandar(t.Satu(1,Brg.Payung,Brg.TikarGulung),0,.14f);}),
        new("dapur luar",.98f,.44f,5,t=>{t.Taruh(Brg.KomporGas,-.14f,.19f);t.Taruh(Brg.Panci,.02f,.19f,0,.147f);t.Taruh(Brg.Ceret,-.30f,.19f,0,.147f);t.Taruh(Brg.Wajan,.32f,.22f);}),
        new("kabel",.48f,.46f,6,t=>{var a=t.Taruh(Brg.GulunganKabel,0,.23f);if(t.A(1)<.6f)t.Atas(a,Brg.GulunganKabel,.02f,0,1);}),
        new("ayam",.72f,.70f,2.4f,t=>{t.Taruh(Brg.KurunganAyam,0,.35f);t.Taruh(Brg.Kotoran,.25f,.62f);}),
        new("mainan",.95f,.52f,4,t=>{t.Taruh(Brg.SepedaAnak,-.05f,.26f,PI/2);t.Taruh(Brg.Bola,.34f,.14f);t.Taruh(Brg.Boneka,.36f,.40f,.6f);}),
        new("perkakas",.80f,.40f,4,t=>{t.Taruh(Brg.KotakPerkakas,-.14f,.18f);t.Taruh(Brg.Palu,.20f,.18f,.4f);t.Sandar(Brg.Sekop,.33f,.17f);}),
        new("tikar jemur",.78f,.46f,3,t=>{t.Taruh(Brg.Bantal,-.08f,.19f);t.Taruh(Brg.KainTergeletak,.10f,.30f,.3f);}),
    ];
    private static float CaturX(int rank)=>-.1575f+.045f*rank;
    private static float CaturZ(int file)=>-.1575f+.045f*file;

    // ---- filling one 8 m cell -----------------------------------------------
    private readonly record struct Dinding(Vector2 A,Vector2 B,int Use,int Level,int Seed,bool Teras,float Jarak);
    private readonly Dictionary<Vector2I,List<Dinding>> brgDinding=new();
    private void BrgDindingBaca(){
        void Isi(Vector2[] v,int use,int seed){for(int i=0;i<v.Length;i++){var a=v[i];var b=v[(i+1)%v.Length];if(a.DistanceTo(b)>.25f)TkCatat(brgDinding,TkKotak([a,b]),.1f,new Dinding(a,b,use,0,seed*7+i,false,.02f));}}
        foreach(var h in parcels)Isi(h.V,h.Use,h.Key);foreach(var s in tkIsi)Isi(s.V,0,s.Seed+90000);
        foreach(var blok in tkPetak.Values)for(int l=1;l<=2;l++)foreach(var e in blok.Tepi[l])if(e.Jenis!=2 && e.A.DistanceTo(e.B)>.25f)
            TkCatat(brgDinding,TkKotak([e.A,e.B]),.1f,new Dinding(e.B,e.A,0,l,(int)Mathf.PosMod(e.A.X*61+e.A.Y*37,99991),e.Jenis==0,e.Jenis==0?.09f:.03f));
    }
    private int brgKelompok;
    private readonly Dictionary<string,int> brgHitung=new();
    private BrgPetak BrgIsi(Vector2I k){
        if(brgDinding.Count==0)BrgDindingBaca();
        var petak=brgPetak[k]=new BrgPetak();var list=BrgPola();
        var lo=TkSel(new Vector2(k.X*8,k.Y*8));var hi=TkSel(new Vector2(k.X*8+7.99f,k.Y*8+7.99f));var seen=new HashSet<Dinding>();
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++)if(brgDinding.TryGetValue(new(x,y),out var bin))foreach(var w in bin)if(seen.Add(w))BrgSepanjang(petak,k,w,list);
        foreach(var w in seen)BrgPaku(petak,k,w);
        BrgSerakan(petak,k);
        return petak;
    }
    private void BrgSepanjang(BrgPetak petak,Vector2I k,Dinding w,Pola[] list){
        const float ds=.15f;var u=w.A.DirectionTo(w.B);var n=u.Orthogonal();float L=w.A.DistanceTo(w.B);int count=(int)(L/ds);if(count<1)return;
        var deep=new float[count+1];
        for(int i=0;i<=count;i++){
            var foot=w.A+u*(i*ds)+n*(w.Jarak+.05f);if(BrgSel(foot)!=k){continue;}
            float d=0;while(d<1.95f && BrgBebas(foot+n*d,w.Level))d+=d<.3f?.07f:.13f;deep[i]=d>0?d+.03f:0;
        }
        float road=w.Level==0?KAV2RoadWidthAt((w.A+w.B)*.5f+n*.4f):0;var ctx=new Konteks(w.Use,w.Level,road,w.Teras);
        int at=0;int salt=0;Span<float> score=stackalloc float[list.Length];
        while(at<count){
            if(deep[at]<=0){at++;continue;}
            int seed=w.Seed*131+at*17+salt++;
            if(Acak(seed,1)<.06f){at+=2;continue;} // a gap where somebody sweeps
            float total=0;score.Clear();
            for(int i=0;i<list.Length;i++){
                var q=list[i];int need=(int)Ceiling(q.W/ds);if(at+need>count||deep[at]<Min(q.D,.2f))continue;
                bool ok=true;for(int j=at;j<=at+need;j++)if(deep[j]<q.D){ok=false;break;}
                if(!ok)continue;float s=q.Bobot*(q.Kali?.Invoke(ctx)??1)*(1+q.W*q.D*2.2f);score[i]=s;total+=s;
            }
            if(total<=0){at++;continue;}
            float pick=Acak(seed,2)*total;int choice=0;for(int i=0;i<list.Length;i++){if(score[i]<=0)continue;choice=i;pick-=score[i];if(pick<=0)break;}
            var p=list[choice];var o=w.A+u*(at*ds+p.W*.5f)+n*w.Jarak;
            if(!BrgLapang(new(o+n*p.D*.5f,n.Orthogonal(),p.W*.5f-.01f,p.D*.5f-.01f,w.Level))){at++;continue;}
            p.Buat(new Tukang(this,petak,o,n,w.Level,seed));brgKelompok++;brgHitung[p.Nama]=brgHitung.GetValueOrDefault(p.Nama)+1;
            at+=(int)Ceiling(p.W/ds)+(Acak(seed,3)<.25f?1:0);
        }
    }
    // Above the floor stock, walls carry the rest: nails every hand's breadth.
    private void BrgPaku(BrgPetak petak,Vector2I k,Dinding w){
        if(w.Teras)return;var u=w.A.DirectionTo(w.B);var n=u.Orthogonal();float L=w.A.DistanceTo(w.B);
        for(float t=.22f;t<L-.2f;){
            int seed=w.Seed*77+(int)(t*20);float maju=.26f+.30f*Acak(seed,1);var foot=w.A+u*t+n*(w.Jarak+.03f);t+=maju;
            if(BrgSel(foot)!=k||Acak(seed,2)>.62f||!BrgBebas(foot,w.Level,false)||!BrgBebas(foot+n*.14f,w.Level,false))continue;
            float lebar=w.Level==0?KAV2RoadWidthAt(foot+n*.5f):1.5f;bool lega=lebar>1.75f&&BrgBebas(foot+n*.30f,w.Level,false);
            Brg[] datar=[Brg.Wajan,Brg.Handuk,Brg.Gayung,Brg.GulunganKabel,Brg.Handuk,Brg.Velg,Brg.Panci,Brg.SapuLidi,Brg.Baskom,Brg.Payung,Brg.PotKaleng,Brg.Sandal];
            Brg[] tebal=[Brg.Ember,Brg.PotKaleng,Brg.Helm,Brg.PotKaleng,Brg.Keranjang,Brg.BanBekas,Brg.PotCabai];
            var b=lega&&Acak(seed,3)<.5f?tebal[(int)(Acak(seed,4)*tebal.Length)]:datar[(int)(Acak(seed,4)*datar.Length)];
            var d=brgData[b];bool tegak=b is Brg.SapuLidi or Brg.Payung or Brg.Handuk;if(!lega&&b==Brg.PotKaleng){b=Brg.Handuk;tegak=true;}d=brgData[b];
            float h=tegak?1.72f+.2f*Acak(seed,5):1.38f+.62f*Acak(seed,5),r=b==Brg.Handuk?.17f:tegak?.08f:Min(.30f,d.R);
            if(!BrgLapang(new(foot,n.Orthogonal(),r,.05f,w.Level+20)))continue;t+=Max(0,r*2-maju+.03f);
            var o=new Tukang(this,petak,foot,n,w.Level,seed);var rata=new Basis(Vector3.Right,PI/2);
            if(tegak)o.Gantung(b,0,h,Basis.Identity,new(0,d.Tinggi-.02f,0),b==Brg.SapuLidi?.075f:b==Brg.Handuk?.02f:.05f);
            else if(b is Brg.Gayung)o.Gantung(b,0,h,new Basis(Vector3.Right,-PI/2),new(0,.092f,.20f),.02f);
            else if(b is Brg.Velg)o.Gantung(b,0,h,Basis.Identity,new(0,.60f,0),.05f);
            else if(b is Brg.Ember or Brg.Helm or Brg.PotKaleng or Brg.PotCabai)o.Gantung(b,0,h,Basis.Identity,new(0,BrgTumpuk(b)<d.Tinggi&&b is not (Brg.Ember or Brg.Helm)?.20f:d.Tinggi-.01f,-.02f),d.R+.03f);
            else o.Gantung(b,0,h,rata,new(0,.012f,-(b==Brg.BanBekas?.18f:b==Brg.GulunganKabel?.17f:b==Brg.Keranjang?.17f:d.R*.85f)),.024f);
        }
    }
    // Loose litter: thin on the wheel line, thick along the wall foot.
    private static readonly Brg[] Serakan=[Brg.Bungkus,Brg.Bungkus,Brg.Bungkus,Brg.DaunKering,Brg.DaunKering,Brg.GelasPlastik,Brg.BotolPlastik,Brg.Kaleng,Brg.Koran,Brg.KulitPisang,Brg.Kotoran,Brg.KainTergeletak,Brg.Sandal,Brg.Styrofoam,Brg.PecahanTanah,Brg.BatuKali,Brg.Bungkus,Brg.Bungkus];
    private void BrgSerakan(BrgPetak petak,Vector2I k){
        int seed=k.X*7919+k.Y*104729,n=tier==Tier.Low?30:60;
        for(int i=0;i<n;i++){
            var p=new Vector2((k.X+Acak(seed+i,1))*8,(k.Y+Acak(seed+i,2))*8);float u=p.X-Kali(p.Y);
            if(p.Y<1||p.Y>849||u<-73||p.X>eastLimit-.5f||u>-25.6f&&u<.6f||KAV2WallMate(null!,p)!=null||TkIsiDi(p)!=null||!TkTanahBebas(p)||!KADensityClear(p))continue;
            if(brgPintu.TryGetValue(TkSel(p),out var toko)&&toko.Any(h=>BrgDagangan(h,p)))continue;
            bool pinggir=BrgBebas(p,0);if(!pinggir && Acak(seed+i,3)<.45f)continue;
            var b=Serakan[(int)(Acak(seed+i,4)*Serakan.Length)%Serakan.Length];
            if(!pinggir && b is Brg.BatuKali or Brg.KainTergeletak)b=Brg.Bungkus;
            float r=brgData[b].R;if(!BrgLapang(new(p,Vector2.Right,r,r,0),false))continue;
            petak.Isi.Add(new Benda(b,(int)(Acak(seed+i,5)*90),new(new Basis(Vector3.Up,Acak(seed+i,6)*Tau),new(p.X,BrgPijak(p)+.002f,p.Y)),0){Petak=petak});
        }
    }
    private Vector2I brgPusat=new(-9999,0);private bool brgKurang;
    private void BrgAlirkan(bool semua){
        var c=BrgSel(feet);
        if(c!=brgPusat){
            brgPusat=c;brgKurang=true;brgDekat.Clear();
            foreach(var (k,p) in brgPetak){int d=Math.Max(Math.Abs(k.X-c.X),Math.Abs(k.Y-c.Y));if(d<=2)brgDekat.Add(p);if(d>BrgRadius+1 && p.Tampil)BrgSimpan(p);}
        }
        if(!brgKurang)return;int budget=semua?int.MaxValue:1;brgKurang=false;
        for(int r=0;r<=BrgRadius;r++)for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++){
            if(Math.Max(Math.Abs(i),Math.Abs(j))!=r)continue;var k=c+new Vector2I(i,j);
            if(brgPetak.TryGetValue(k,out var p) && p.Tampil)continue;
            if(budget--<=0){brgKurang=true;return;}
            p??=BrgIsi(k);if(r<=2 && !brgDekat.Contains(p))brgDekat.Add(p);
            foreach(var b in p.Isi)BrgTampil(b);p.Lekat=BrgLekat(k);p.Tampil=true;
        }
    }
    private void BrgSimpan(BrgPetak p){
        p.Tampil=false;p.Lekat?.QueueFree();p.Lekat=null;
        for(int i=p.Isi.Count-1;i>=0;i--){var b=p.Isi[i];if(b==pegang)continue;if(b.Sementara){BrgHapus(b);continue;}BrgMatikan(b);b.Rupa?.QueueFree();b.Rupa=null;}
        foreach(var a in p.Adegan)a.Tutup();
    }
    // What cannot be picked up: runs of cable, seepage, stickers, moss.
    private Node3D? BrgLekat(Vector2I k){
        var kabel=new Joinery();var noda=new Joinery();var tempel=new Joinery();
        var lo=TkSel(new Vector2(k.X*8,k.Y*8));var hi=TkSel(new Vector2(k.X*8+7.99f,k.Y*8+7.99f));var seen=new HashSet<Dinding>();
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++)if(brgDinding.TryGetValue(new(x,y),out var bin))foreach(var w in bin){
            if(w.Teras||!seen.Add(w))continue;var u=w.A.DirectionTo(w.B);var n=u.Orthogonal();float L=w.A.DistanceTo(w.B);
            if(L<1||BrgSel((w.A+w.B)*.5f)!=k||KAV2WallMate(null!,(w.A+w.B)*.5f+n*.25f)!=null||TkIsiDi((w.A+w.B)*.5f+n*.25f)!=null)continue;
            Vector3 P(float t,float h,float z){var p=w.A+u*t+n*z;return new(p.X,(w.Level==0?Grade(p):BrgAlas(p,w.Level))+h,p.Y);}
            int runs=1+(int)(Acak(w.Seed,1)*3);
            for(int r=0;r<runs;r++){ // stapled feeds that sag between nails
                float h=1.9f+.75f*Acak(w.Seed,2+r);string c=Pilih(["#1b1a1a","#2b2a2c","#c9c3b2","#3a3f55"],w.Seed,6+r);int seg=(int)(L/.7f)+1;
                for(int i=0;i<seg;i++)for(int m=0;m<3;m++){float t0=(i+m/3f)/seg,t1=(i+(m+1)/3f)/seg;float S(float t){float f=t*seg-MathF.Floor(t*seg);return .10f*4*f*(1-f)*Acak(w.Seed,20+i+r);}kabel.Beam(P(L*t0,h-S(t0),.03f),P(L*t1,h-S(Min(.9999f,t1)),.03f),.007f,c,3);}
                if(Acak(w.Seed,40+r)<.4f){float t=L*(.15f+.7f*Acak(w.Seed,44+r));for(int m=0;m<6;m++)kabel.Beam(P(t+.05f*Sin(m*1.3f),h-m*.22f,.035f),P(t+.05f*Sin((m+1)*1.3f),h-(m+1)*.22f,.035f),.006f,c,3);kabel.Plank(P(t+.05f*Sin(7.8f),h-1.36f,.05f).X,P(t,h-1.36f,.05f).Y,P(t+.05f*Sin(7.8f),h-1.36f,.05f).Z,.09f,.05f,.05f,"#d9d3c2");}
            }
            if(w.Level==0)for(int i=0;i<(int)(L/.8f);i++){ // splash line at the wall foot
                float t=(i+Acak(w.Seed,50+i))*.8f;float s=.16f+.26f*Acak(w.Seed,60+i);var q=w.A+u*t+n*(.05f+s*.4f);if(KAV2WallMate(null!,q)!=null||TkIsiDi(q)!=null)continue;
                var c=new Color(Pilih(["#2c241b","#3a3021","#27301f","#40382c"],w.Seed,70+i));for(int m=0;m<7;m++){float a=m*Tau/7,b=(m+1)*Tau/7;Vector3 G(float g){float rr=s*(.7f+.3f*Sin(g*3+i));var e=q+u*Cos(g)*rr*1.5f+n*Sin(g)*rr*.5f;return new(e.X,BrgPijak(e)+.006f,e.Y);}KaUpTri(noda.Shape,new(q.X,BrgPijak(q)+.007f,q.Y),G(a),G(b),c.Darkened(.04f*(m%2)));}
            }
            if(Acak(w.Seed,80)<.55f)for(int i=0;i<3;i++){float t=L*(.1f+.8f*Acak(w.Seed,81+i)),h=1.05f+.75f*Acak(w.Seed,85+i),a=.09f+.05f*Acak(w.Seed,88+i);tempel.Shape.FlatQuad(P(t-a,h,.022f),P(t+a,h+.01f,.022f),P(t+a,h+a*1.5f,.022f),P(t-a,h+a*1.45f,.022f),new(Pilih(["#d9d2bd","#c7a93b","#b9c4c0","#b5483a","#3f6f8f"],w.Seed,90+i)));
                for(int m=0;m<3;m++)tempel.Shape.FlatQuad(P(t-a*.75f,h+a*(.3f+.35f*m),.024f),P(t+a*.7f,h+a*(.3f+.35f*m),.024f),P(t+a*.7f,h+a*(.42f+.35f*m),.024f),P(t-a*.75f,h+a*(.42f+.35f*m),.024f),new("#3a3430"));}
        }
        if(kabel.Shape.Triangles+noda.Shape.Triangles+tempel.Shape.Triangles==0)return null;
        var root=Group($"Lekat{k.X}_{k.Y}",Vector3.Zero);Place(kabel,"#d8d2c8",root,.4f,FinishKind.Rubber);Place(noda,"#a59a88",root,.5f,FinishKind.Soil);Place(tempel,"#cfc8b8",root,.6f,FinishKind.Fabric);
        foreach(var m in root.GetChildren().OfType<MeshInstance3D>())m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        return root;
    }
}
