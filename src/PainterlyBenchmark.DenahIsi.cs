using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using ArkaAndCitra.Population;
using static System.MathF;
namespace ArkaAndCitra;

// Furnishing. Every piece stands with its back to a wall, keeps doorways,
// windows and stairs clear, and is dropped again if it cuts off any other
// place. Sleeping places are counted against the registered residents.
public partial class PainterlyBenchmark
{
    // width along the wall, depth, height
    private static readonly Dictionary<string,(float w,float l,float t)> mebel=new(){
        ["SofaTiga"]=(1.80f,.76f,.84f),["SofaDua"]=(1.34f,.72f,.82f),["KursiKayu"]=(1.14f,.60f,.86f),["KursiRotan"]=(.64f,.62f,.82f),["KursiPlastik"]=(.50f,.50f,.82f),["Dingklik"]=(.34f,.30f,.30f),
        ["LemariTV"]=(1.50f,.44f,1.72f),["MejaTV"]=(1.06f,.42f,1.16f),["RakTV"]=(.74f,.40f,1.06f),["Bufet"]=(1.0f,.40f,1.12f),["LemariPajang"]=(.80f,.38f,1.76f),
        ["RakSepatu"]=(.62f,.28f,.76f),["Dispenser"]=(.34f,.36f,1.32f),["Kulkas"]=(.56f,.60f,1.46f),["MejaMakan"]=(.94f,.70f,.78f),["MejaBelajar"]=(.86f,.84f,1.10f),
        ["RakBuku"]=(.66f,.28f,1.50f),["Jahit"]=(1.02f,1.02f,1.06f),["MotorParkir"]=(1.86f,.70f,1.08f),["SepedaAnak"]=(.98f,.42f,.72f),["Kardus"]=(.50f,.42f,1.0f),
        ["KasurLipat"]=(.96f,.36f,.84f),["Setrika"]=(1.14f,.36f,.92f),["Akuarium"]=(.64f,.32f,1.16f),["KipasDiri"]=(.38f,.38f,1.22f),["Tanaman"]=(.36f,.36f,1.0f),
        ["KotakMainan"]=(.50f,.36f,.44f),["RakMukena"]=(.44f,.28f,1.10f),["Ayunan"]=(.62f,.62f,1.62f),["Galon"]=(.32f,.32f,.52f),["Cucian"]=(.44f,.38f,.62f),["Cermin"]=(.42f,.30f,1.52f),
        ["Kompor3"]=(1.52f,.52f,.88f),["Kompor2"]=(1.20f,.50f,.88f),["Kompor1"]=(.90f,.48f,.88f),["KomporKecil"]=(.60f,.42f,.88f),["RakPiring"]=(.58f,.32f,1.46f),["LemariMakan"]=(.68f,.40f,1.60f),
        ["Tempayan"]=(.46f,.46f,.74f),["MesinCuci"]=(.74f,.46f,.94f),["BakCuci"]=(.62f,.50f,.80f),["MejaDapur"]=(.72f,.44f,.80f),["Jemuran"]=(1.10f,.50f,1.16f),
        ["BakMandi"]=(.46f,.50f,.74f),["BakBesar"]=(.62f,.60f,.76f),["Ember"]=(.30f,.30f,.36f),["KlosetDuduk"]=(.38f,.62f,.78f),["KlosetJongkok"]=(.46f,.58f,.12f),
        ["RanjangBesar"]=(1.99f,1.52f,.98f),["RanjangSedang"]=(1.97f,1.20f,.96f),["RanjangKecil"]=(1.95f,.90f,.94f),["RanjangSusun"]=(1.99f,.94f,1.78f),["KasurBesar"]=(1.95f,1.40f,.26f),["KasurKecil"]=(1.92f,.88f,.24f),
        ["LemariBesar"]=(1.24f,.54f,1.96f),["LemariBaju"]=(.90f,.50f,1.86f),["LemariPlastik"]=(.62f,.44f,1.36f),["MejaRias"]=(.70f,.40f,1.46f),["Kontainer"]=(.42f,.50f,1.08f),
        ["EtalaseLauk"]=(1.50f,.62f,1.48f),["MejaPanjang"]=(1.46f,.96f,.78f),["KulkasKaca"]=(.60f,.60f,1.82f),["Steam"]=(.82f,.50f,.96f),["RakSabun"]=(.86f,.34f,1.66f),["BangkuPanjang"]=(1.40f,.32f,.46f),["Drum"]=(.58f,.58f,.90f),
        ["MejaKopi"]=(1.42f,.56f,1.52f),["MejaBundar"]=(1.10f,.96f,.76f),["Pangkas"]=(1.12f,1.42f,1.98f),["RakHanduk"]=(.62f,.34f,1.60f),
        ["KarungBeras"]=(1.06f,.80f,1.16f),["PetiBeras"]=(1.44f,.52f,1.10f),["Timbangan"]=(.50f,.52f,1.16f),["MejaKasir"]=(.94f,.52f,1.22f),
        ["CuciBesar"]=(.64f,.66f,.98f),["Pengering"]=(.68f,.68f,1.86f),["RakLaundry"]=(1.04f,.42f,1.86f),["MejaSetrika"]=(1.24f,.50f,1.10f),
        ["RakKain"]=(1.06f,.44f,1.84f),["Manekin"]=(.44f,.44f,1.62f),["MejaPotong"]=(1.52f,.80f,1.02f),["RelBaju"]=(1.16f,.46f,1.62f),["Obras"]=(1.02f,1.02f,1.12f),
        ["GerobakMi"]=(1.52f,.66f,1.96f),["RakPerkakas"]=(1.24f,.40f,1.86f),["TumpukBan"]=(.60f,.60f,.96f),["Kompresor"]=(.94f,.46f,.84f),["MejaKerja"]=(1.32f,.56f,1.06f),
        ["EtalaseHP"]=(1.24f,.50f,1.08f),["RakAksesori"]=(1.06f,.22f,1.90f),["MesinRO"]=(1.52f,.54f,1.92f),["RakGalon"]=(1.20f,.42f,1.66f),["Tandon"]=(.92f,.92f,1.62f),
        ["EtalaseKue"]=(1.32f,.56f,1.40f),["MejaAdonan"]=(1.32f,.62f,1.10f),["Oven"]=(.82f,.62f,1.62f),["RakLoyang"]=(.62f,.50f,1.72f),
        ["EtalaseWarung"]=(1.32f,.50f,1.10f),["RakWarung"]=(1.10f,.38f,1.94f),["PetiEs"]=(1.02f,.62f,.94f),["Telur"]=(.60f,.44f,.98f),
        ["Lapak"]=(1.36f,.86f,1.02f),["Loket"]=(1.52f,.62f,1.22f),["KursiTunggu"]=(1.56f,.56f,.84f),["LemariArsip"]=(.92f,.46f,1.84f),["MejaKantor"]=(1.32f,1.22f,1.18f),
        ["Mimbar"]=(.82f,.62f,1.36f),["RakQuran"]=(.82f,.30f,1.24f),["Beduk"]=(1.0f,.84f,1.26f),["MejaGuru"]=(1.12f,1.12f,1.0f),["MejaMurid"]=(1.0f,.98f,.78f),
        ["MejaRapat"]=(1.86f,1.86f,.86f),["RakPiala"]=(.92f,.38f,1.66f),["PelantangSuara"]=(.52f,.42f,1.42f),["RanjangPeriksa"]=(1.92f,.66f,1.02f),["LemariObat"]=(.92f,.40f,1.82f),
        ["TimbangBadan"]=(.42f,.48f,1.50f),["EtalaseObat"]=(1.42f,.50f,1.12f),["RakObat"]=(1.24f,.34f,2.02f),["RakBukuBesar"]=(1.24f,.30f,1.92f),["MejaBaca"]=(1.24f,1.24f,.52f),["Wastafel"]=(.52f,.44f,1.50f)
    };

    private sealed class Penata(HousePlan plan,Lantai l,Kisi kisi,uint benih){
        public readonly HousePlan Plan=plan;public readonly Lantai L=l;public readonly Kisi K=kisi;
        public Dadu R=new(benih);
        public readonly List<Space> Isi=plan.Levels[l.F];
        private readonly List<Petak> kosong=new(); // doorways, entrance, stair ends
        public void Jaga(Petak p)=>kosong.Add(p);
        public Petak Dalam(int i){
            var p=L.Ruang[i].R;float S(float x,float z,bool datar){
                for(int k=0;k<14;k++){float m=.02f+k*.96f/13;
                    if(L.DiDalam(datar?Petak.Di(Mathf.Lerp(p.X0,p.X1,m),z,.02f,.02f):Petak.Di(x,Mathf.Lerp(p.Z0,p.Z1,m),.02f,.02f)))return TebalSekat/2+.004f;}
                return .012f;}
            return new(p.X0+S(p.X0-.03f,0,false),p.Z0+S(0,p.Z0-.03f,true),p.X1-S(p.X1+.03f,0,false),p.Z1-S(0,p.Z1+.03f,true));
        }
        // (runs along x, wall coordinate, side the room is on, from, to)
        public List<(bool d,float at,int n,float a,float b)> Muka(int ruang){
            var q=new List<(bool,float,int,float,float)>();
            if(ruang>=0){var p=Dalam(ruang);q.Add((true,p.Z0,1,p.X0,p.X1));q.Add((true,p.Z1,-1,p.X0,p.X1));q.Add((false,p.X0,1,p.Z0,p.Z1));q.Add((false,p.X1,-1,p.Z0,p.Z1));return q;}
            const float g=.012f;
            q.Add((true,g,1,0,L.W));q.Add((false,g,1,0,L.D));q.Add((false,L.W-g,-1,0,L.D));
            if(L.Bersayap){
                if(L.Kiri>.3f)q.Add((true,L.D-g,-1,0,L.Kiri));if(L.Kanan<L.W-.3f)q.Add((true,L.D-g,-1,L.Kanan,L.W));
                q.Add((true,L.End-g,-1,L.Kiri,L.Kanan));q.Add((false,L.Kiri+g,1,L.Kiri<.02f?0:L.D,L.End));q.Add((false,L.Kanan-g,-1,L.Kanan>L.W-.02f?0:L.D,L.End));
            }else q.Add((true,L.D-g,-1,0,L.W));
            foreach(var r in L.Ruang){
                var p=r.R.Besar(TebalSekat/2+.004f);bool B(bool d,float at)=>r.Bilik&&r.Pintu.Datar==d&&Abs(r.Pintu.Di-at)<.01f;
                if(!B(true,r.R.Z0))q.Add((true,p.Z0,-1,p.X0,p.X1));if(!B(true,r.R.Z1))q.Add((true,p.Z1,1,p.X0,p.X1));
                if(!B(false,r.R.X0))q.Add((false,p.X0,-1,p.Z0,p.Z1));if(!B(false,r.R.X1))q.Add((false,p.X1,1,p.Z0,p.Z1));
            }
            return q;
        }
        public bool Kosong(in Petak p,int ruang,float t,bool lunak=false){
            if(ruang>=0){if(!Dalam(ruang).Muat(p))return false;}
            else{
                if(!L.DiDalam(p))return false;
                foreach(var r in L.Ruang)if(r.R.Besar(TebalSekat/2).Kena(p))return false;
                if(L.Tangga is {} s&&s.Kena(p))return false;
            }
            foreach(var o in Isi)if(!o.Sekat&&!o.Pintu&&(!o.Lunak||lunak)&&o.Kotak.Besar(.008f).Kena(p))return false;
            if(!lunak){
                foreach(var o in kosong)if(o.Kena(p))return false;
                foreach(var (j,sill) in L.Jendela)if(t>sill+.02f&&j.Kena(p))return false;
            }
            return true;
        }
        public Space Jadikan(string jenis,in Petak p,(int x,int z) d,float w,float l,float t){
            var s=new Space(jenis,Plan.Dunia(p.Cx,p.Cz),Plan.Sejajar*d.x+Plan.Masuk*d.z,w,l){Tinggi=t,Kotak=p,Benih=(uint)(R.U()*4e9f)+1};return s;
        }
        public Space? Tempel(int ruang,string jenis,Func<float,float,float>? nilai=null,bool pakai=true,bool lunak=false,(float w,float l,float t)? uk=null,int uji=9){
            var (w,l,t)=uk??mebel[jenis];var calon=new List<(float s,Petak p,(int,int) d)>();
            foreach(var (d,at,n,a,b) in Muka(ruang)){
                if(b-a<w+.01f)continue;int m=(int)((b-a-w)/.1f);
                for(int i=0;i<=m+1;i++){
                    float u=i<=m?a+.004f+i*.1f:b-w-.004f;if(u<a)continue;
                    var p=d?(n>0?new Petak(u,at,u+w,at+l):new(u,at-l,u+w,at)):n>0?new(at,u,at+l,u+w):new(at-l,u,at,u+w);
                    if(!Kosong(p,ruang,t))continue;
                    float s=R.U()*.7f+(i==0||i==m+1?.45f:0)+(nilai?.Invoke(p.Cx,p.Cz)??0);
                    calon.Add((s,p,d?(0,-n):(-n,0)));
                }
            }
            calon.Sort((x,y)=>y.s.CompareTo(x.s));
            foreach(var (_,p,d) in calon.Take(uji))if(Taruh(ruang,jenis,p,d,w,l,t,pakai,lunak) is {} s)return s;
            return null;
        }
        public (float x,float z) Depan(in Petak p,(int x,int z) d,float l,float r=.40f)=>(p.Cx-d.x*(l/2+r),p.Cz-d.z*(l/2+r));
        public Space? Taruh(int ruang,string jenis,in Petak p,(int,int) d,float w,float l,float t,bool pakai,bool lunak){
            var muka=Depan(p,d,l);
            if(!lunak)K.Padat(p);
            if(!lunak||pakai)if(!K.Lolos(pakai?muka:null)){if(!lunak)K.Buang();return null;}
            if(pakai)K.Wajib.Add(muka);
            var s=Jadikan(jenis,p,d,w,l,t);s.Lunak=lunak;s.Ruang=ruang;s.Pakai=pakai;Isi.Add(s);return s;
        }
        // Free-standing piece facing one way, scored over the whole room.
        public Space? Tengah(int ruang,string jenis,(int x,int z) d,Func<float,float,float> nilai,bool pakai=true){
            var (w,l,t)=mebel[jenis];float a=d.x!=0?l:w,b=d.x!=0?w:l;var luas=ruang>=0?Dalam(ruang):new Petak(0,0,L.W,L.End);
            var calon=new List<(float,Petak)>();
            for(float x=luas.X0+a/2+.02f;x<=luas.X1-a/2;x+=.15f)for(float z=luas.Z0+b/2+.02f;z<=luas.Z1-b/2;z+=.15f){
                var p=Petak.Di(x,z,a,b);float n=nilai(x,z);if(n>-99&&Kosong(p,ruang,t))calon.Add((n,p));
            }
            calon.Sort((x,y)=>y.Item1.CompareTo(x.Item1));
            foreach(var (_,p) in calon.Take(14))if(Taruh(ruang,jenis,p,d,w,l,t,pakai,false) is {} s)return s;
            return null;
        }
        public Space? Salah1(int ruang,Func<float,float,float>? nilai,params string[] jenis){
            foreach(var j in jenis)if(Tempel(ruang,j,nilai) is {} s)return s;return null;
        }
        public string[] Kocok(params string[] daftar){var a=(string[])daftar.Clone();for(int i=a.Length-1;i>0;i--){int j=R.N(i+1);(a[i],a[j])=(a[j],a[i]);}return a;}
        public void Tikar(int ruang,string jenis,float maksW,float maksL){
            Petak batas=ruang>=0?Dalam(ruang):default;
            var luas=K.Terluas((x,z)=>{
                var p=Petak.Di(x,z,.08f,.08f);if(ruang>=0&&!batas.Muat(p))return false;return Kosong(p,ruang,0,true);});
            if(luas.W<.9f||luas.L<.8f)return;
            float w=Min(luas.W-.06f,maksW),l=Min(luas.L-.06f,maksL);if(luas.W<luas.L){w=Min(luas.W-.06f,maksL);l=Min(luas.L-.06f,maksW);}
            var q=Petak.Di(luas.Cx,luas.Cz,w,l);var s=Jadikan(jenis,q,(0,1),w,l,.02f);s.Lunak=true;s.Ruang=ruang;Isi.Insert(0,s);
        }
    }

    private void DnIsi(HousePlan plan,Lantai l,Kisi dasar,(float x,float z) dari){
        var h=plan.Home;var k=DnJalan(l,dasar)??throw new InvalidOperationException($"Rooms cut off in {h.Key}/{l.F}");
        plan.Kisi.Add(k);
        var t=new Penata(plan,l,k,Benih(h.Key,l.F,5));
        foreach(var s in l.Sekat()){
            var p=Lantai.Tembok(s);var d=s.Datar?(0,1):(1,0);
            var b=t.Jadikan("Sekat",p,d,s.B-s.A,TebalSekat,plan.Rise);t.Isi.Add(b);
        }
        foreach(var p in l.Bebas)t.Jaga(p);
        for(int i=0;i<l.Ruang.Count;i++){
            var r=l.Ruang[i];var q=r.Pintu;t.Jaga(q.Jalan(-1,r.Bilik?.60f:.58f));if(r.Bilik)continue;t.Jaga(q.Jalan(1,.56f));
            if(q.Tutup=="kosong")continue;
            if(q.Tutup=="kayu")t.Jaga(q.Rebah);
            var d=q.Datar?(0,q.Arah):(q.Arah,0);
            var b=t.Jadikan("Pintu",q.Lubang,d,q.G,.05f,2.05f);b.Nama=r.Jenis;b.Tutup=q.Tutup;b.Ruang=i;
            b.Engsel=q.Engsel;b.Open=t.R.P(r.Jenis is "WC" or "Gudang"?.35f:.62f);q.Daun=b;t.Isi.Add(b);
        }
        // the essentials of every room first, then what makes it lived in
        for(int i=0;i<l.Ruang.Count;i++)switch(l.Ruang[i].Jenis){
            case "WC":DnKamarMandi(t,i);break;
            case "Dapur":DnDapur(t,i);break;
        }
        // a kitchen that is only a passage leaves its stove by the front room
        if(l.F==0&&h.Use==0&&!t.Isi.Any(b=>b.Kind.StartsWith("Kompor"))&&t.Salah1(-1,Jauh(l.W/2,0,.5f),"Kompor1","KomporKecil") is null)
            for(int i=-1;i<l.Ruang.Count;i++)if((i<0||l.Ruang[i].Jenis is "Dapur" or "Kamar")&&t.Tempel(i,"KomporKecil",null,pakai:false) is not null)break;
        if(h.Use==0)DnTidur(t);
        if(h.Use==0)DnRuangDepan(t);else if(h.Use<14)DnToko(t);else DnUmum(t);
        for(int i=0;i<l.Ruang.Count;i++)switch(l.Ruang[i].Jenis){
            case "Dapur":DnDapurLanjut(t,i);break;
            case "Gudang":DnGudang(t,i);break;
            case "Istirahat":DnIstirahat(t,i);break;
            case "Kamar":DnKamarLanjut(t,i);break;
        }
        DnWarga(t);
    }
    private static Func<float,float,float> Dekat(float x,float z,float bobot=.6f)=>(a,b)=>-bobot*Sqrt((a-x)*(a-x)+(b-z)*(b-z));
    private static Func<float,float,float> Jauh(float x,float z,float bobot=.4f)=>(a,b)=>bobot*Sqrt((a-x)*(a-x)+(b-z)*(b-z));

    private static void DnKamarMandi(Penata t,int i){
        var (px,pz)=t.L.Ruang[i].Pintu.Sisi(0);var p=t.Dalam(i);bool luas=p.Luas>2.0f;
        var bak=t.Salah1(i,Jauh(px,pz),luas?["BakBesar","BakMandi"]:["BakMandi","Ember"]);
        bool duduk=p.Luas>1.75f&&t.R.P(.34f)&&t.Tempel(i,"KlosetDuduk",Jauh(px,pz,.3f)) is not null;
        if(!duduk)t.Tempel(i,"KlosetJongkok",Jauh(px,pz,.5f),pakai:false,lunak:true);
        if(luas)t.Tempel(i,"Ember",null,pakai:false);
        if(p.Luas>2.9f)t.Tempel(i,t.R.P(.5f)?"MesinCuci":"BakCuci",null);
    }
    private static void DnDapur(Penata t,int i){
        var (px,pz)=t.L.Ruang[i].Pintu.Sisi(0);
        _=t.Salah1(i,Jauh(px,pz,.25f),"Kompor3","Kompor2","Kompor1","KomporKecil");
    }
    private static void DnDapurLanjut(Penata t,int i){
        t.Tempel(i,"RakPiring",null);
        if(t.R.P(.55f))t.Tempel(i,"Kulkas",null);
        foreach(var j in t.Kocok("LemariMakan","Galon","Tempayan","MejaDapur","Cucian"))if(t.R.P(.6f))t.Tempel(i,j,null,pakai:j is "LemariMakan" or "MejaDapur");
        if(t.Plan.Home.Use==0&&!t.Isi.Any(b=>b.Kind=="MesinCuci")&&t.R.P(.5f))t.Tempel(i,"MesinCuci",null);
    }
    private static readonly string[] daftarRanjang=["RanjangBesar","RanjangSusun","KasurBesar","RanjangSedang","RanjangKecil","KasurKecil"];
    private static int MuatRanjang(string j)=>j switch{"RanjangBesar"=>3,"KasurBesar"=>3,"RanjangSusun"=>2,"RanjangSedang"=>2,_=>1};
    // Registered people divided over the bedrooms of all floors.
    private static void DnTidur(Penata t){
        var plan=t.Plan;int orang=Math.Max(plan.Home.People,plan.Home.People==0?1:0);
        int sisa=orang-plan.Levels.Sum(v=>v.Sum(b=>b.Muat));
        var kamar=Enumerable.Range(0,t.L.Ruang.Count).Where(i=>t.L.Ruang[i].Jenis is "Kamar" or "Bilik").OrderByDescending(i=>t.L.Ruang[i].R.Luas).ToList();
        int nanti=(plan.Home.Floors-1-t.L.F);
        for(int n=0;n<kamar.Count;n++){
            int i=kamar[n];int bagian=Math.Max(1,(int)Ceiling(sisa/(float)(kamar.Count-n+nanti)));
            if(t.L.Ruang[i].Bilik){
                var p=t.Dalam(i);var q=t.L.Ruang[i].Pintu;var d=q.Datar?(0,q.Arah):(q.Arah,0);
                // the open long side keeps 6 cm for the curtain
                float w=(q.Datar?p.W:p.L)-.01f,l=(q.Datar?p.L:p.W)-.07f;
                var r=q.Datar?(q.Arah>0?new Petak(p.X0,p.Z1-l,p.X1,p.Z1):new(p.X0,p.Z0,p.X1,p.Z0+l)):q.Arah>0?new(p.X1-l,p.Z0,p.X1,p.Z1):new(p.X0,p.Z0,p.X0+l,p.Z1);
                bool susun=bagian>=2;var s=t.Jadikan(susun?"RanjangSusun":t.R.P(.5f)?"RanjangKecil":"KasurKecil",r,d,w,l,susun?1.78f:.9f);
                s.Muat=susun?(l>1.12f?3:2):l>1.12f?2:1;s.Ruang=i;s.Pakai=true;t.Isi.Add(s);sisa-=s.Muat;continue;
            }
            for(int kali=0;kali<2&&(kali==0||bagian>0);kali++){
                var urut=t.Kocok(daftarRanjang).OrderByDescending(j=>Math.Min(MuatRanjang(j),bagian)*2-Math.Max(0,MuatRanjang(j)-bagian)).ToArray();
                Space? s=null;foreach(var j in urut)if((s=t.Tempel(i,j,null))!=null){s.Muat=MuatRanjang(j);break;}
                if(s==null)break;bagian-=s.Muat;sisa-=s.Muat;
            }
        }
    }
    private static void DnKamarLanjut(Penata t,int i){
        var a=t.Salah1(i,null,t.Dalam(i).Luas>6?["LemariBesar","LemariBaju","LemariPlastik"]:t.Kocok("LemariBaju","LemariPlastik"));
        if(a==null)t.Tempel(i,"Kontainer",null,pakai:false);
        foreach(var j in t.Kocok("MejaRias","MejaBelajar","KipasDiri","Kontainer","Cermin","KotakMainan","RakMukena","RakBuku","Ayunan"))
            if(t.R.P(j=="Ayunan"?.1f:.5f))t.Tempel(i,j,null,pakai:j is not ("KipasDiri" or "Kontainer" or "KotakMainan"));
    }
    private void DnRuangDepan(Penata t){
        var h=t.Plan.Home;var l=t.L;ref var r=ref t.R;float px=l.W/2;
        bool dasar=l.F==0,puncak=l.F==h.Floors-1;
        int muat=t.Plan.Levels.Sum(v=>v.Sum(b=>b.Muat)),kurang=puncak?h.People-muat:0;
        if(!l.Ruang.Any(q=>q.Jenis=="Dapur")&&dasar)_=t.Salah1(-1,Jauh(px,0,.5f),"Kompor2","Kompor1","KomporKecil");
        if(dasar&&!t.Isi.Any(b=>b.Kind.StartsWith("Kompor"))){for(int i=0;i<l.Ruang.Count;i++)if(l.Ruang[i].Jenis is "Dapur" or "Kamar"&&t.Tempel(i,"KomporKecil",null) is not null)break;}
        // whoever has no bed keeps a folding mattress in the front room
        while(kurang>0){var s=t.Tempel(-1,"KasurLipat",Jauh(px,0,.2f),pakai:false)??t.Tempel(-1,"KasurLipat",null,false,false,(.60f,.34f,1.05f));if(s==null)break;s.Muat=Math.Min(4,kurang);kurang-=s.Muat;}
        for(int i=0;i<l.Ruang.Count&&kurang>0;i++)if(l.Ruang[i].Jenis is "Kamar" or "Gudang"&&t.Tempel(i,"KasurLipat",null,false) is {} s){s.Muat=Math.Min(4,kurang);kurang-=s.Muat;}
        if(kurang>0&&t.Plan.Levels.SelectMany(v=>v).Where(b=>b.Muat>0).MaxBy(b=>b.Kind=="KasurLipat"?9:b.W*b.L) is {} padat)padat.Muat+=kurang;
        if(h.People==0){DnKosong(t);return;}
        if(dasar)t.Tempel(-1,"RakSepatu",Dekat(px,.3f,.9f),pakai:false);
        float luas=t.K.Terluas((x,z)=>t.Kosong(Petak.Di(x,z,.05f,.05f),-1,0,true)).Luas;
        if(dasar&&luas<=4.2f&&t.Salah1(-1,Jauh(px,0,.3f),t.Kocok("KursiRotan","KursiPlastik","Dingklik")) is null)t.Tempel(-1,"Dingklik",null,pakai:false);
        var tv=dasar||r.P(.4f)?t.Salah1(-1,null,luas>7?["LemariTV","MejaTV","RakTV"]:t.Kocok("MejaTV","RakTV")):null;
        if(luas>4.2f){
            var lawan=tv==null?null:Dekat(l.W-tv.Kotak.Cx,tv.Kotak.Cz,.25f);
            _=t.Salah1(-1,lawan,luas>7.5f&&r.P(.7f)?["SofaTiga","SofaDua","KursiKayu"]:t.Kocok("SofaDua","KursiKayu","KursiRotan"));
            if(luas>8)_=t.Salah1(-1,lawan,t.Kocok("KursiRotan","KursiKayu"));
        }
        int anak=t.Plan.Warga.Count==0?0:0;
        var lain=new List<string>{"Kulkas","Dispenser","KipasDiri","LemariPajang","Bufet","MejaMakan","MejaBelajar","RakBuku","Jahit","SepedaAnak","Kardus","Setrika","Akuarium","Tanaman","KotakMainan","RakMukena","Galon","Cucian","Cermin","Ayunan","MesinCuci","Jemuran"};
        if(dasar&&luas>6.5f&&r.P(.42f))t.Tempel(-1,"MotorParkir",Dekat(px,1.2f,.3f),pakai:false);
        if(!dasar&&puncak){t.Tempel(-1,"Jemuran",null,pakai:false);if(r.P(.6f))t.Tempel(-1,"MesinCuci",null);}
        int batas=3+(int)(luas*.9f);
        foreach(var j in t.Kocok([..lain])){
            if(batas<=0)break;if(j is "Kulkas" or "MesinCuci" or "Dispenser"&&t.Isi.Any(b=>b.Kind==j))continue;
            if(j is "Ayunan" or "Akuarium" or "Jahit"&&!r.P(.35f))continue;
            if(t.Tempel(-1,j,null,pakai:j is "MejaMakan" or "MejaBelajar" or "Jahit" or "LemariPajang" or "Bufet" or "RakBuku" or "Kulkas" or "Dispenser" or "MesinCuci")!=null)batas--;
        }
        t.Tikar(-1,r.P(.5f)?"Tikar":"Karpet",2.4f,1.7f);
    }
    // Registered as unoccupied: to let, a store, or a sewing workshop.
    private static void DnKosong(Penata t){
        int macam=(int)(Benih(t.Plan.Home.Key,3)%3);
        if(macam==0){foreach(var j in t.Kocok("Kardus","Kontainer","Cermin","KipasDiri"))if(t.R.P(.4f))t.Tempel(-1,j,null,false);return;}
        if(macam==1){for(int i=0;i<7;i++)t.Tempel(-1,t.R.Satu("Kardus","KarungBeras","Drum","Kardus","TumpukBan","RakGalon","Galon"),null,false);return;}
        for(int i=0;i<4;i++)if(t.Tempel(-1,i%3==2?"Obras":"Jahit",null)==null)break;
        foreach(var j in new[]{"MejaPotong","RakKain","RelBaju","KarungBeras","KipasDiri","Manekin"})t.Tempel(-1,j,null,pakai:j is "MejaPotong" or "RakKain");
    }
    private static void DnGudang(Penata t,int i){
        int use=t.Plan.Home.Use;string[] isi=use switch{1 or 3 or 8=>["KarungBeras","PetiEs","Galon","Kardus","RakPiring"],5=>["KarungBeras","KarungBeras","Timbangan","Kardus"],6=>["RakLaundry","Kardus","Cucian","Setrika"],
            7=>["RakKain","Kardus","RelBaju","Manekin"],9=>["TumpukBan","RakPerkakas","Drum","Kardus"],11=>["RakGalon","Tandon","Galon"],12=>["KarungBeras","RakLoyang","Telur","Kardus"],
            2=>["Drum","RakSabun","Galon","Kardus"],10=>["Kardus","RakAksesori","Kontainer"],13=>["Kardus","RakWarung","Galon","KarungBeras"],16=>["RakMukena","Kontainer","Setrika"],17 or 22=>["RakBuku","Kardus","Kontainer"],
            19 or 21=>["LemariObat","Kardus","Kontainer"],15 or 18 or 20=>["LemariArsip","Kardus","KursiPlastik","Kontainer"],_=>["Kardus","Kontainer","Setrika","SepedaAnak","KasurLipat","KipasDiri"]};
        foreach(var j in isi)t.Tempel(i,j,null,pakai:false);
        for(int n=0;n<3;n++)t.Tempel(i,t.R.Satu(isi),null,pakai:false);
    }
    private static void DnIstirahat(Penata t,int i){
        _=t.Salah1(i,null,t.Kocok("KasurBesar","RanjangKecil","KasurKecil"));
        foreach(var j in t.Kocok("LemariPlastik","KipasDiri","RakTV","Dispenser","RakMukena","Cermin"))if(t.R.P(.65f))t.Tempel(i,j,null,pakai:j is "RakTV" or "Dispenser" or "LemariPlastik");
    }
    private static void DnToko(Penata t){
        var h=t.Plan.Home;var l=t.L;float px=l.W/2;var muka=Dekat(px,1.6f,.35f);
        if(l.F>0){
            string[] atas=h.Use switch{1 or 3 or 8=>["MejaPanjang","MejaBundar","KipasDiri","MejaPanjang","Kulkas","Tanaman"],7=>["Jahit","Obras","Jahit","MejaPotong","RakKain","RelBaju","KipasDiri"],6=>["Jemuran","MejaSetrika","Jemuran","RakLaundry","Pengering","KipasDiri"],
                12=>["MejaAdonan","Oven","RakLoyang","KarungBeras","Telur"],5=>["KarungBeras","KarungBeras","KarungBeras","Timbangan","MejaKerja"],_=>["Kardus","Kardus","MejaBelajar","Dispenser","KipasDiri","RakSabun","LemariArsip","Kardus"]};
            foreach(var j in atas)t.Tempel(-1,j,null,pakai:j is not ("Kardus" or "KipasDiri" or "KarungBeras" or "Jemuran" or "Tanaman"));
            for(int n=0;n<3;n++)t.Tempel(-1,t.R.Satu("Kardus","Kontainer","Galon","KipasDiri"),null,false);
            return;
        }
        string[] utama=h.Use switch{
            1=>["EtalaseLauk","MejaPanjang","KulkasKaca","MejaPanjang","Dispenser","RakPiring"],
            2=>["Steam","MotorParkir","RakSabun","MejaKasir","BangkuPanjang","Drum","Steam"],
            3=>["MejaKopi","MejaBundar","KulkasKaca","MejaBundar","RakWarung","BangkuPanjang"],
            4=>["Pangkas","Pangkas","BangkuPanjang","RakHanduk","Pangkas","MejaKasir","Dispenser"],
            5=>["PetiBeras","Timbangan","KarungBeras","MejaKasir","PetiBeras","KarungBeras","Telur"],
            6=>["MejaKasir","CuciBesar","RakLaundry","CuciBesar","Pengering","MejaSetrika","CuciBesar","Timbangan","RakLaundry"],
            7=>["Jahit","MejaPotong","RakKain","Obras","Manekin","RelBaju","Jahit","MejaKasir"],
            8=>["GerobakMi","MejaPanjang","MejaBundar","KulkasKaca","MejaPanjang","Dispenser"],
            9=>["MejaKerja","MotorParkir","RakPerkakas","TumpukBan","Kompresor","BangkuPanjang","TumpukBan","MejaKasir"],
            10=>["EtalaseHP","RakAksesori","MejaKasir","RakAksesori","EtalaseHP","KursiPlastik","KipasDiri"],
            11=>["MesinRO","RakGalon","Tandon","MejaKasir","RakGalon","Galon"],
            12=>["EtalaseKue","MejaAdonan","Oven","RakLoyang","KulkasKaca","Telur","MejaKasir"],
            _=>["EtalaseWarung","RakWarung","KulkasKaca","RakWarung","PetiEs","Telur","RakWarung","Galon"]};
        int n0=0;
        foreach(var j in utama){if(n0==1&&t.Tempel(-1,"KursiPlastik",null,false) is null)t.Tempel(-1,"Dingklik",null,false);t.Tempel(-1,j,n0++==0?muka:null,pakai:j is not ("Drum" or "Galon" or "TumpukBan" or "Manekin" or "KarungBeras" or "MotorParkir"));}
        // A deep shop keeps going: island stock down the middle, then the walls again.
        string pulau=h.Use switch{1 or 8=>"MejaPanjang",3=>"MejaBundar",4=>"BangkuPanjang",7=>"MejaPotong",12=>"MejaAdonan",5=>"KarungBeras",9 or 2=>"MotorParkir",6=>"MejaSetrika",10=>"RakAksesori",11=>"RakGalon",_=>"RakWarung"};
        if(l.W>2.7f)for(int n=0;n<(int)Mathf.Clamp((l.W-1.9f)*l.D/4f,0,6);n++)if(t.Tengah(-1,pulau,(0,1),(x,z)=>-Abs(x-px)*.4f+z*.05f)==null)break;
        foreach(var j in utama)if(l.W*l.D>14)t.Tempel(-1,j,null,pakai:j is not ("Drum" or "Galon" or "TumpukBan" or "Manekin" or "KarungBeras" or "MotorParkir"));
        for(int n=0;n<(int)Mathf.Clamp(l.W*l.D/2.4f,5,16);n++)t.Tempel(-1,t.R.Satu("KipasDiri","Kardus","KursiPlastik","Tanaman","Galon","Dispenser",utama[t.R.N(utama.Length)]),null,pakai:false);
        t.Tikar(-1,"Keset",.7f,.45f);
    }
    private static void DnUmum(Penata t){
        var h=t.Plan.Home;var l=t.L;float px=l.W/2;int f=l.F;
        void Banyak(string j,int n,Func<float,float,float>? s=null,bool pakai=true){for(int i=0;i<n;i++)if(t.Tempel(-1,j,s,pakai)==null)break;}
        void Baris(string j,int n,(int,int) d,Func<float,float,float> s){for(int i=0;i<n;i++)if(t.Tengah(-1,j,d,s)==null)break;}
        // Rows with real aisles over the open floor of a hall.
        void Petakan(string j,float sx,float sz,int maks,float dariZ=1.5f){
            int kol=(int)((l.W-.5f)/sx),n=0;if(kol<1)return;float x0=(l.W-(kol-1)*sx)/2;
            for(float cz=dariZ;cz<l.End-.7f&&n<maks;cz+=sz)for(int i=0;i<kol&&n<maks;i++){float cx=x0+i*sx,z0=cz;
                if(t.Tengah(-1,j,(0,1),(x,z)=>Abs(x-cx)<.36f&&Abs(z-z0)<.30f?-Abs(x-cx)-Abs(z-z0):-100)!=null)n++;}
        }
        for(int i=0;i<l.Ruang.Count;i++){
            if(l.Ruang[i].Jenis=="Periksa"){t.Tempel(i,"RanjangPeriksa");t.Tempel(i,"MejaKantor");t.Tempel(i,"Wastafel");t.Tempel(i,"LemariObat");t.Tempel(i,"TimbangBadan",null,false);}
            if(l.Ruang[i].Jenis=="Kantor"){t.Tempel(i,"MejaKantor");t.Tempel(i,"LemariArsip");t.Tempel(i,"SofaDua");t.Tempel(i,"Tanaman",null,false);t.Tempel(i,"LemariArsip");}
            if(l.Ruang[i].Jenis=="Wudu"){t.Tempel(i,"BakBesar");t.Tempel(i,"Ember",null,false);}
        }
        switch(h.Use){
            case 14:Banyak("Lapak",9);Petakan("Lapak",2.2f,1.8f,20,1.9f);Banyak("KarungBeras",2,null,false);Banyak("Timbangan",1);Banyak("Kardus",4,null,false);break;
            case 15:if(f==0){Banyak("Loket",2,Jauh(px,0,.3f));Banyak("KursiTunggu",3,Dekat(px,1.5f,.2f));Petakan("KursiTunggu",2.4f,1.6f,8,2.0f);Banyak("LemariArsip",2);Banyak("Dispenser",1);Banyak("Tanaman",2,null,false);}
                else{Banyak("MejaKantor",4);Banyak("LemariArsip",3);Baris("MejaRapat",1,(0,1),(x,z)=>-Abs(x-px)-Abs(z-l.D/2));Banyak("Dispenser",1);Banyak("Tanaman",2,null,false);}break;
            case 16:Banyak("Mimbar",1,(x,z)=>-(x-0)*.9f);Banyak("RakQuran",2);Banyak("RakMukena",2);if(f==0)Banyak("Beduk",1,Dekat(px,1.4f,.2f),false);Banyak("KipasDiri",2,null,false);t.Tikar(-1,"Sajadah",20,20);break;
            case 17:Banyak("MejaGuru",1,(x,z)=>-z*.4f);Banyak("RakBuku",3);Petakan("MejaMurid",1.95f,1.62f,30,1.9f);Banyak("LemariArsip",1);Banyak("Tanaman",1,null,false);break;
            case 18 or 20:if(f==0)Banyak("Loket",1);Banyak("RakPiala",1);Petakan("MejaRapat",3.0f,3.0f,6,2.4f);Banyak("KursiTunggu",3);Banyak("PelantangSuara",1,null,false);Banyak("LemariArsip",1);Banyak("Dispenser",1);Banyak("KursiPlastik",4,null,false);break;
            case 19:if(f==0)Banyak("Loket",1,Dekat(px,2.4f,.3f));Banyak("KursiTunggu",4);Banyak("TimbangBadan",1);Banyak("LemariObat",2);Banyak("Wastafel",1);Banyak("Dispenser",1);if(f>0)Banyak("MejaKantor",2);Banyak("Tanaman",2,null,false);break;
            case 21:Banyak("EtalaseObat",2,Dekat(px,2.6f,.2f));Banyak("RakObat",6);Petakan("KursiTunggu",2.6f,1.7f,4,1.9f);Petakan("RakObat",2.1f,1.9f,8,4.6f);Banyak("KursiTunggu",1);Banyak("MejaKasir",1);Banyak("Dispenser",1);if(f>0)Banyak("Kardus",4,null,false);break;
            default:Banyak("RakBukuBesar",6);Petakan("MejaBaca",2.5f,2.4f,6,2.0f);Banyak("MejaBelajar",2);Banyak("KotakMainan",1,null,false);Banyak("KipasDiri",1,null,false);t.Tikar(-1,"Karpet",3,2);break;
        }
    }
}
