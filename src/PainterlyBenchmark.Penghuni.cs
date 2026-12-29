using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using ArkaAndCitra.Population;
using static System.MathF;
namespace ArkaAndCitra;

// Residents. The register gives every house a number of families and people;
// the same household is built each time, and it is met at home: seated on
// its own chairs, cooking at its own stove, asleep in its own beds. Those who
// are out keep their bed, plate and toothbrush.
public partial class PainterlyBenchmark
{
    private sealed class Penghuni(int benih,int umur,bool wanita,string peran){
        public readonly int Benih=benih,Umur=umur;public readonly bool Wanita=wanita;public readonly string Peran=peran;
        public bool Pergi=true;public int Lantai;public string Laku="";
        public Vector2 Di,Hadap;public float Tinggi;public Space? Alas,Badan;public Figure? Tubuh;public float T;
    }
    private static List<Penghuni> DnKeluarga(Persil h){
        var q=new List<Penghuni>();int n=0;var r=new Dadu(Benih(h.Key,41,h.RT));
        void Orang(int umur,bool w,string peran)=>q.Add(new((int)(Benih(h.Key,600+n++)&0xfffff),umur,w,peran));
        if(h.Use==0){
            int sisa=h.People;
            for(int k=0;k<h.Families&&sisa>0;k++){
                int isi=k==h.Families-1?sisa:Math.Max(1,sisa/(h.Families-k));sisa-=isi;
                if(isi==1){Orang(r.P(.35f)?60+r.N(18):19+r.N(30),r.P(.5f),"Sendiri");continue;}
                int ayah=24+r.N(36),ibu=Math.Max(20,ayah-r.N(8));bool tunggal=isi<=4&&r.P(.14f);
                if(tunggal)Orang(ibu,true,"Ibu");else{Orang(ayah,false,"Ayah");Orang(ibu,true,"Ibu");}
                int lagi=isi-(tunggal?1:2);
                if(lagi>=2&&r.P(.38f)){bool w=r.P(.62f);Orang(Math.Min(80,ayah+22+r.N(8)),w,w?"Nenek":"Kakek");lagi--;}
                int sulung=Math.Clamp(ibu-19-r.N(4),0,30);
                for(int i=0;i<lagi;i++){int u=Math.Max(6,sulung-i*(2+r.N(3)));Orang(u,r.P(.49f),u>=24&&i>1?"Saudara":"Anak");}
            }
        }else if(h.Use<14)for(int i=0;i<1+r.N(3);i++)Orang(18+r.N(38),h.Use is 1 or 6 or 7 or 12 or 13?r.P(.68f):h.Use is 2 or 4 or 9 or 11?r.P(.05f):r.P(.4f),"Pekerja");
        else{
            int murid=h.Use switch{17=>14,22=>5,_=>0};for(int i=0;i<murid;i++)Orang(7+r.N(6),r.P(.5f),"Murid");
            for(int i=0;i<(h.Use==14?8:3);i++)Orang(24+r.N(32),r.P(.5f),"Petugas");
            for(int i=0;i<(h.Use is 19 or 21 or 15 or 18 or 20?6:2);i++)Orang(18+r.N(50),r.P(.55f),"Tamu");
        }
        return q;
    }
    // (along, depth, seat height, facing along, facing depth, manner)
    private static (float a,float b,float t,float ha,float hb,string laku)[] Dudukan(Space s)=>s.Kind switch{
        "SofaTiga"=>[(-.50f,.05f,.42f,0,-1,"duduk"),(.46f,.05f,.42f,0,-1,"duduk")],
        "SofaDua"=>[(-.27f,.03f,.42f,0,-1,"duduk"),(.27f,.03f,.42f,0,-1,"duduk")],
        "KursiKayu"=>[(-.25f,.0f,.43f,0,-1,"duduk"),(.27f,.0f,.43f,0,-1,"duduk")],
        "KursiRotan"=>[(0,.02f,.42f,0,-1,"duduk")],"KursiPlastik"=>[(0,.0f,.43f,0,-1,"duduk")],"Dingklik"=>[(0,.0f,.30f,0,-1,"duduk")],
        "MejaBelajar"=>[(0,-.20f,.44f,0,1,"tulis")],"Jahit" or "Obras"=>[(0,-.27f,.46f,0,1,"jahit")],
        "MejaPanjang"=>[(-.36f,-.30f,.44f,0,1,"makan"),(.36f,-.30f,.44f,0,1,"makan")],
        "MejaBundar"=>[(-.36f,0,.43f,1,0,"makan"),(.36f,0,.43f,-1,0,"makan")],
        "BangkuPanjang"=>[(-.36f,.0f,.44f,0,-1,"duduk"),(.36f,.0f,.44f,0,-1,"duduk")],
        "KursiTunggu"=>[(-.52f,.0f,.43f,0,-1,"duduk"),(0,.0f,.43f,0,-1,"duduk"),(.52f,.0f,.43f,0,-1,"duduk")],
        "Pangkas"=>[(0,-.26f,.50f,0,1,"duduk")],"MejaKantor" or "MejaGuru"=>[(0,s.L/2-.30f,.46f,0,-1,"tulis")],
        "MejaMurid"=>[(-.24f,-.24f,.42f,0,1,"tulis"),(.24f,-.24f,.42f,0,1,"tulis")],
        "MejaRapat"=>[(-.36f,-.68f,.44f,0,1,"duduk"),(.36f,-.68f,.44f,0,1,"duduk"),(-.36f,.68f,.44f,0,-1,"duduk"),(.36f,.68f,.44f,0,-1,"duduk")],
        "MejaBaca"=>[(0,-.44f,.06f,0,1,"lesehan"),(-.44f,0,.06f,1,0,"lesehan"),(.44f,0,.06f,-1,0,"lesehan")],
        "RanjangBesar" or "RanjangSedang" or "RanjangKecil"=>[(-.30f,-s.L/2+.20f,.47f,0,-1,"duduk")],
        _=>[]};
    private static readonly string[] loketan=["EtalaseLauk","MejaKopi","MejaKasir","EtalaseHP","EtalaseKue","EtalaseWarung","EtalaseObat","Loket","GerobakMi","PetiBeras","MejaAdonan","MejaPotong","MejaSetrika","MejaKerja","Lapak","Pangkas","CuciBesar","MesinRO","Steam","RakBukuBesar","RakLaundry"];
    private void DnWarga(Penata t){
        var plan=t.Plan;var h=plan.Home;int f=t.L.F;
        if(f==0){
            plan.Warga.AddRange(DnKeluarga(h));
            var a=new Dadu(Benih(h.Key,43));int maks=(int)(plan.Warga.Count*.2f);
            foreach(var p in plan.Warga){
                float peluang=h.Use>0?0:p.Umur>59?.03f:p.Umur<18?.10f:.16f; // hot afternoon: home
                p.Laku="siap";if(maks>0&&a.P(peluang)){p.Laku="keluar";maks--;}
            }
        }
        var tunggu=plan.Warga.Where(p=>p.Laku=="siap").ToList();if(tunggu.Count==0)return;
        int jatah=h.Use>0?tunggu.Count:(int)Ceiling(tunggu.Count/(float)(h.Floors-f));
        var terisi=new HashSet<(Space,int)>();int dapur=0,tidur=0;
        tunggu=tunggu.OrderBy(p=>(p.Umur is >=18 and <60?0:1,p.Benih)).ToList();
        foreach(var p in tunggu){
            if(jatah<=0)break;
            string[] cara=h.Use>0?(p.Peran switch{"Murid"=>["kursi","lantai"],"Tamu"=>["kursi","lantai"],_=>["alat","loket","meja","kursi","lantai"]}):
                p.Umur<18?t.Kocok("belajar","lantai","kursi","tidur"):p.Umur>59?t.Kocok("kursi","ranjang","tidur","lantai"):
                p.Wanita?t.Kocok("masak","masak","kursi","alat","lipat"):t.Kocok("kursi","lantai","tidur","alat","ranjang");
            bool dapat=false;
            foreach(var c in cara.Concat(h.Use>0?["kursi","lantai","tegak"]:["kursi","lantai","ranjang","masak","tidur","lipat","tegak"])){
                if(c=="masak"&&dapur>0||c=="tidur"&&tidur>=Math.Max(1,h.People/3))continue;
                dapat=c switch{
                    "kursi"=>Kursi(p,s=>s.Kind is not ("Jahit" or "Obras" or "MejaKantor" or "MejaGuru")&&!s.Kind.StartsWith("Ranjang")),
                    "ranjang"=>Kursi(p,s=>s.Kind.StartsWith("Ranjang")),
                    "belajar"=>Kursi(p,s=>s.Kind=="MejaBelajar"),"alat"=>Kursi(p,s=>s.Kind is "Jahit" or "Obras"),"meja"=>Kursi(p,s=>s.Kind is "MejaKantor" or "MejaGuru"),
                    "masak"=>Berdiri(p,s=>s.Kind.StartsWith("Kompor"),"masak"),"loket"=>Berdiri(p,s=>loketan.Contains(s.Kind),"layan"),
                    "lipat"=>Berdiri(p,s=>s.Kind is "LemariBaju" or "LemariBesar" or "Setrika" or "Cucian","lipat"),
                    "tidur"=>Tidur(p),"tegak"=>Tegak(p),_=>Lantai1(p)};
                if(dapat){if(c=="masak")dapur++;if(c=="tidur")tidur++;break;}
            }
            if(dapat){p.Pergi=false;p.Lantai=f;p.T=t.R.U()*40;jatah--;}
        }
        // In the very smallest rooms the rolled-up bedding or the mat is the only seat.
        if(f==h.Floors-1&&h.People>0&&plan.Warga.All(p=>p.Pergi)&&t.Isi.OrderBy(s=>s.Kind=="KasurLipat"?0:1).FirstOrDefault(s=>s.Kind is "KasurLipat" or "Tikar" or "Karpet" or "Keset") is {} alas){
            var p=plan.Warga.MaxBy(p=>p.Umur)!;bool lipat=alas.Kind=="KasurLipat";
            p.Di=alas.At(0,lipat?-.04f:0);p.Hadap=-alas.D;p.Tinggi=lipat?Min(.52f,alas.Tinggi):0;p.Alas=alas;p.Laku=lipat?"duduk":"lesehan";p.Pergi=false;p.Lantai=f;
        }
        if(f==h.Floors-1)foreach(var p in plan.Warga)if(p.Laku=="siap")p.Laku="keluar";

        bool Kursi(Penghuni p,Func<Space,bool> pilih){
            foreach(var s in t.Isi)if(pilih(s)){
                var d=Dudukan(s);
                for(int i=0;i<d.Length;i++)if(terisi.Add((s,i))){
                    if(s.Kind.StartsWith("Ranjang")&&terisi.Contains((s,-1)))continue;
                    var q=d[i];p.Di=s.At(q.a,q.b);p.Hadap=s.U*q.ha+s.D*q.hb;p.Tinggi=q.t;p.Alas=s;p.Laku=q.laku;return true;
                }
            }
            return false;
        }
        bool Tidur(Penghuni p){
            foreach(var s in t.Isi)if(s.Muat>0&&s.Kind!="KasurLipat"&&!terisi.Contains((s,-1))&&!terisi.Contains((s,0))){
                terisi.Add((s,-1));p.Di=s.C;p.Hadap=s.U;p.Tinggi=TinggiKasur(s.Kind);p.Alas=s;p.Laku="tidur";return true;
            }
            return false;
        }
        // Standing people are solid too, so the way past them is tested.
        bool Berdiri(Penghuni p,Func<Space,bool> pilih,string laku){
            foreach(var s in t.Isi.ToArray())if(pilih(s)&&s.Pakai&&!terisi.Contains((s,-2))){
                var c=s.Front-s.D*.23f;var q=plan.Lokal(c);var kotak=Petak.Di(q.x,q.z,.40f,.40f);
                if(t.Isi.Any(o=>o.Kind=="Orang"&&o.Kotak.Kena(kotak)))continue;
                var pad=plan.Lokal(s.Pad);var persis=t.K.Wajib.Where(w=>Abs(w.x-pad.x)<.01f&&Abs(w.z-pad.z)<.01f).Cast<(float,float)?>().FirstOrDefault();
                t.K.Padat(kotak);if(!t.K.Lolos(null,persis)){t.K.Buang();continue;}
                if(persis is {} x)t.K.Wajib.RemoveAll(w=>w==x);s.Pakai=false;
                terisi.Add((s,-2));p.Badan=t.Jadikan("Orang",kotak,(0,1),.40f,.40f,1.6f);t.Isi.Add(p.Badan);
                p.Di=c;p.Hadap=laku=="layan"&&(p.Benih&1)==0?-s.D:s.D;p.Alas=s;p.Laku=laku;return true;
            }
            return false;
        }
        bool Tegak(Penghuni p){
            for(int ruang=-1;ruang<t.L.Ruang.Count;ruang++)if((ruang<0||t.L.Ruang[ruang].Jenis is not ("WC" or "Wudu"))&&t.Tempel(ruang,"Orang",null,false,false,(.40f,.40f,1.6f),16) is {} s){
                p.Di=s.C;p.Hadap=-s.D;p.Badan=s;p.Laku=h.Use>0?"layan":"tegak";return true;
            }
            return false;
        }
        bool Lantai1(Penghuni p){
            for(int ruang=-1;ruang<t.L.Ruang.Count;ruang++){
                if(ruang>=0&&t.L.Ruang[ruang].Jenis is not ("Kamar" or "Istirahat"))continue;
                if(t.Tempel(ruang,"Orang",null,false,false,(.54f,.60f,.86f),16) is not {} s)continue;
                p.Di=s.At(0,.08f);p.Hadap=-s.D;p.Tinggi=.0f;p.Badan=s;p.Laku="lesehan";return true;
            }
            return false;
        }
    }
    private static float TinggiKasur(string j)=>j switch{"RanjangBesar" or "RanjangSedang" or "RanjangKecil"=>.50f,"RanjangSusun"=>.44f,_=>.20f};

    // ---- bodies: one at a time, so opening a door does not stall -----------
    private HousePlan? pgRumah;private int pgGiliran,pgJeda;
    private void PgLangkah(float dt){
        if(visitPlan!=pgRumah){pgRumah=visitPlan;pgGiliran=0;pgJeda=2;}
        if(pgRumah is not {} plan||plan.Home.Inside==null)return;
        if(pgGiliran<plan.Warga.Count&&--pgJeda<=0){PgBuat(plan,plan.Warga[pgGiliran++]);pgJeda=3;}
        foreach(var p in plan.Warga)if(p.Tubuh is {} b&&b.IsVisibleInTree()){p.T+=dt;PgPose(p,b);}
    }
    private void PgSemua(){if(visitPlan is {} plan){if(pgRumah!=plan)pgGiliran=0;pgRumah=plan;while(pgGiliran<plan.Warga.Count)PgBuat(plan,plan.Warga[pgGiliran++]);}}
    private void PgBuat(HousePlan plan,Penghuni p){
        if(p.Pergi||p.Tubuh!=null||p.Lantai>=storeys.Count)return;
        var who=Population.Warga.Buat(p.Benih,p.Umur,p.Wanita);
        var b=Figure.Create(who,Kit.Everyday,Condition.Well,p.Peran=="Murid"&&plan.Home.Use==17?Busana.Seragam:Busana.Biasa);
        b.CollisionLayer=b.CollisionMask=0;storeys[p.Lantai].Root.AddChild(b);p.Tubuh=b;
        float yaw=Atan2(p.Hadap.X,p.Hadap.Y);
        if(p.Laku=="tidur"){
            // on the back, head at the pillow end, a hand's breadth above the sheet
            var atas=new Vector3(p.Hadap.X,0,p.Hadap.Y);var kanan=Vector3.Up.Cross(atas).Normalized()*-1;
            var basis=new Basis(atas.Cross(Vector3.Up).Normalized(),atas,Vector3.Up);float t=b.Tinggi;
            b.Transform=new(basis,new Vector3(p.Di.X,p.Tinggi+.105f,p.Di.Y)-atas*(t*.5f));
        }else{b.Position=new(p.Di.X,0,p.Di.Y);b.Rotation=new(0,yaw,0);}
        PgPose(p,b);
    }
    private static void PgPose(Penghuni p,Figure b){
        switch(p.Laku){
            case "tidur":b.Rebah(p.T);break;
            case "lesehan":b.Lesehan(p.Tinggi,p.T);break;
            case "tegak":b.Berdiri(0,0,p.T);break;
            case "masak":b.Memasak(p.T);break;
            case "lipat":b.Pose(Activity.Fold,p.T);break;
            case "layan":b.Beraksi(Gerak.Ngobrol,p.T);break;
            case "jahit":b.DudukPada(p.Tinggi,.18f,p.T);b.TanganKerja(p.T,.9f);break;
            case "tulis":b.DudukPada(p.Tinggi,.20f,p.T);b.TanganKerja(p.T,.25f);break;
            case "makan":b.DudukPada(p.Tinggi,.10f,p.T);b.TanganKerja(p.T,.5f);break;
            default:b.DudukPada(p.Tinggi,-.04f,p.T);break;
        }
    }
    private string PgKabar(){
        if(visitPlan is not {} plan)return "";
        int di=plan.Warga.Count(p=>!p.Pergi),semua=plan.Warga.Count;
        string ruang="";var q=plan.Lokal(feet);int i=plan.Denah[level].Di(q.x,q.z);
        if(i>=0)ruang=plan.Denah[level].Ruang[i].Jenis switch{"WC"=>"Kamar mandi","Bilik"=>"Bilik tidur","Istirahat"=>"Kamar karyawan","Periksa"=>"Ruang periksa","Wudu"=>"Tempat wudu",var s=>s};
        else ruang=plan.Home.Use>0?(plan.Home.Use<14&&level==0?"Ruang usaha":"Ruang utama"):level==0?"Ruang depan":"Ruang keluarga";
        return $"   •   {ruang}"+(plan.Home.Use==0?plan.Home.People==0?"   •   Tidak dihuni":$"   •   {plan.Home.Families} KK, {semua} orang ({di} di rumah)":"");
    }
}
