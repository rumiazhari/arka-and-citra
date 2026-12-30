using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// People at work with the things around them. A scene owns real objects and
// the places people take beside them; every hand is solved onto the object it
// uses, and whatever gets knocked over is noticed, fetched and set right.
public partial class PainterlyBenchmark
{
    private enum Kegiatan{Catur,Ngopi,Santai,Cuci,Pilah,Tukang,Siram,Masak,Jahit,Tumpukan}
    private sealed class Tempatan{public Benda? Kursi;public float Geser,Yaw;public Vector2 P;public Pemain? Isi;}
    private sealed class Adegan(Kegiatan jenis,Vector2 pusat,int lantai,int seed,Benda[] alat){
        public readonly Kegiatan Jenis=jenis;public readonly Vector2 Pusat=pusat;public readonly int Lantai=lantai,Seed=seed;public readonly Benda[] Alat=alat;
        public readonly List<Tempatan> Slot=new();public readonly List<Transform3D> Lowong=new();
        public float T,Ganggu;public int Langkah,Hitung;public bool Rusak;
        // chess
        public int[]? Papan;public readonly Queue<(int Bidak,Vector3 Ke,int Siapa)> Antre=new();public Vector3[]? Seharusnya;public readonly int[] Makan=new int[2];
        public MeshInstance3D? Air;
        public void Kursi(params Benda[] k){foreach(var b in k)Slot.Add(new(){Kursi=b,P=b.Di});}
        public void Bangku(Benda b,int n){for(int i=0;i<n;i++)Slot.Add(new(){Kursi=b,Geser=(i-(n-1)*.5f)*.60f,P=b.Di});}
        public void Berdiri(params (Vector2 P,float Yaw)[] q){foreach(var (p,y) in q)Slot.Add(new(){P=p,Yaw=y});}
        public void Kosong(params Benda[] contoh){foreach(var b in contoh){Lowong.Add(b.T);b.Petak?.Isi.Remove(b);}}
        public void Tutup(){
            foreach(var s in Slot)s.Isi?.Bebas();
            if(Jenis==Kegiatan.Pilah)foreach(var b in Alat)if(b.Hilang&&b.Badan==null){b.Hilang=false;b.T=b.Rumah;} // tomorrow's load
            if(Air!=null){Air.QueueFree();Air=null;}}
    }
    private enum Peran{Adegan,Kuli,Sapu,Anak}
    private sealed class Pemain(Figure f,int id,Peran peran){
        public readonly Figure Tubuh=f;public readonly int Id=id;public readonly Peran Peran=peran;
        public Adegan? A;public Tempatan? S;public Benda? Bawa,Sasaran;public Vector2 At,Tuju;public float Yaw,T,Kagetan,Toleh,Fase,Tunggu;public int Tahap,Lantai;
        public Action<Benda>? Pulang,Ringankan; // hand back what was held
        public Vector3 Titik;public Transform3D Asal,Akhir,Akhir2,Rumah0;public bool Berjalan;public Adegan? Dari,Ke;
        public void Dengar(Vector3 at){if(Tubuh.Visible && at.DistanceSquaredTo(Tubuh.Position)<49){Titik=at;Toleh=1.8f;}}
        public void Kaget(Vector3 dari){Titik=dari+Vector3.Up*1.4f;Toleh=2.4f;Kagetan=.9f;if(A!=null)A.Ganggu=Max(A.Ganggu,1.6f);}
        public void Bebas(){
            if(S is {} s){s.Isi=null;if(s.Kursi is {} k){Ringankan?.Invoke(k);if(k.Pemakai==this)k.Pemakai=null;}}
            if(Bawa is {} b){Bawa=null;Pulang?.Invoke(b);}if(Sasaran!=null){if(Sasaran.Pemakai==this)Sasaran.Pemakai=null;Sasaran=null;}
            A=null;S=null;Tahap=0;T=0;Tubuh.Visible=false;Berjalan=false;Dari=Ke=null;
        }
    }
    private readonly List<Pemain> pemain=new();
    private int HidupJumlah=>tier==Tier.Low?26:tier==Tier.Medium?36:50;
    private int hidupPindah,hidupRapi,hidupLangkahCatur,hidupTendang,hidupSapuan;private float hidupSisaRaih;private float hidupAtur;
    private void HidupMulai(){
        int kuli=tier==Tier.Low?3:5,sapu=2,anak=3,total=HidupJumlah;int dewasa=0,bocah=0;
        for(int i=0;pemain.Count<total && i<400;i++){
            var (who,kit,busana)=KotaSosok(1000+i);bool kecil=who.Age is >0 and <13;
            Peran r=bocah<anak && kecil?Peran.Anak:!kecil && who.Age is 0 or >=16?dewasa<kuli?Peran.Kuli:dewasa<kuli+sapu?Peran.Sapu:Peran.Adegan:(Peran)(-1);
            if((int)r<0)continue;if(r==Peran.Anak)bocah++;else dewasa++;
            if(busana is Busana.Bakul or Busana.Caping)busana=Busana.Biasa;
            var f=Figure.Create(who,Kit.Everyday,Condition.Well,busana);f.CollisionLayer=f.CollisionMask=0;f.Visible=false;world.AddChild(f);pemain.Add(new(f,i,r){Pulang=b=>{if(!b.Hilang)BrgLetak(b,b.Rumah);},Ringankan=b=>BrgMuatan(b,0)});
        }
    }

    // ---- shared body work ---------------------------------------------------
    private void HidupPosisi(Pemain p){p.Tubuh.Position=new(p.At.X,BrgAlas(p.At,p.Lantai),p.At.Y);p.Tubuh.Rotation=new(0,p.Yaw,0);p.Tubuh.Visible=true;}
    private bool HidupBebas(Vector2 p,int level){
        if(level>0)return true;
        return KAV2WallMate(null!,p)==null && TkIsiDi(p)==null && TkTanahBebas(p) && KADensityClear(p);
    }
    private bool HidupLurus(Vector2 a,Vector2 b,int level){int n=(int)(a.DistanceTo(b)/.3f)+1;for(int i=0;i<=n;i++)if(!HidupBebas(a.Lerp(b,i/(float)n),level))return false;return true;}
    private bool Jalan(Pemain p,Vector2 ke,float dt,float laju,float sampai=.05f){
        var d=ke-p.At;float l=d.Length();p.Berjalan=l>sampai;if(l<=sampai)return true;
        float want=Atan2(d.X,d.Y);p.Yaw=Mathf.LerpAngle(p.Yaw,want,Min(1,dt*9));p.At+=d/l*Min(l,laju*dt);p.Fase+=Min(l,laju*dt)/p.Tubuh.LangkahMeter;return false;
    }
    private static Transform3D Campur(Transform3D a,Transform3D b,float u,float lengkung=0){
        u=Mathf.Clamp(u,0,1);u=u*u*(3-2*u);
        return new(new Basis(a.Basis.GetRotationQuaternion().Normalized().Slerp(b.Basis.GetRotationQuaternion().Normalized(),u)),a.Origin.Lerp(b.Origin,u)+Vector3.Up*lengkung*4*u*(1-u));
    }
    // Both palms on the two sides of a load.
    private void DuaTangan(Pemain p,Benda b,float w){
        var d=brgData[b.Jenis];var mid=b.T*new Vector3(0,Min(d.Tinggi*.5f,.24f),0);var x=p.Tubuh.GlobalBasis.X;float half=Mathf.Clamp(d.R*.85f,.03f,.24f);
        for(int i=0;i<2;i++)p.Tubuh.Raih(i,mid+x*(i*2-1)*half,w);
    }
    private void BrgLetak(Benda b,Transform3D t){
        BrgTaruh(b,t);b.Pemakai=null;if(b.Badan==null)return;BrgPadat(b);b.Badan.LinearVelocity=b.Badan.AngularVelocity=Vector3.Zero;b.Badan.Sleeping=true;b.Laju=Vector3.Zero;
    }
    // Walk, squat, grip, lift, carry, lower, let go. True once it stands there.
    private bool Pindahkan(Pemain p,Benda b,Transform3D tuju,float dt,float cepat=1){
        p.T+=dt*cepat;var d=brgData[b.Jenis];float jarak=.30f+Min(.34f,d.R),kg=d.Massa;var f=p.Tubuh;
        if(b.Hilang||b==pegang){if(p.Bawa==b)p.Bawa=null;p.Tahap=0;return true;}
        float Rendah(Vector3 o)=>Mathf.Clamp(1.05f-(o.Y-BrgAlas(p.At,p.Lantai)+Min(d.Tinggi*.5f,.24f))*1.35f,0,1);
        Transform3D Dada(){var z=new Vector3(Sin(p.Yaw),0,Cos(p.Yaw));return new(new Basis(Vector3.Up,p.Yaw),new Vector3(p.At.X,BrgAlas(p.At,p.Lantai),p.At.Y)+z*jarak+Vector3.Up*((kg>12?.60f:.86f)-Min(d.Tinggi*.5f,.24f)));}
        switch(p.Tahap){
            case 0:{
                var to=b.Di;var dir=to.DirectionTo(p.At);if(dir==Vector2.Zero)dir=Vector2.Down;
                if(!Jalan(p,to+dir*jarak,dt,1.15f*cepat)){f.SembunyikanAlat();f.Melangkah(p.Fase);HidupPosisi(p);return false;}
                p.Yaw=Mathf.LerpAngle(p.Yaw,Atan2(-dir.X,-dir.Y),Min(1,dt*10));if(Abs(Mathf.AngleDifference(p.Yaw,Atan2(-dir.X,-dir.Y)))<.12f){p.Tahap=1;p.T=0;p.Asal=b.T;b.Pemakai=p;p.Bawa=b;}
                f.Berdiri(0,.05f,idleTime);HidupPosisi(p);return false;}
            case 1:{
                float u=Min(1,p.T/.6f),low=Rendah(p.Asal.Origin);f.Berdiri(low*u,(.18f+.30f*low)*u,idleTime);HidupPosisi(p);DuaTangan(p,b,u);if(u>=1){p.Tahap=2;p.T=0;}return false;}
            case 2:{
                float u=Min(1,p.T/.65f),low=Rendah(p.Asal.Origin);
                if(u<1)f.Berdiri(low*(1-u),(.18f+.30f*low)*(1-u)-.04f,idleTime);
                else{var o=new Vector2(tuju.Origin.X,tuju.Origin.Z);var dir=o.DirectionTo(p.At);
                    if(Jalan(p,o+dir*jarak,dt,(kg>12?.72f:.98f)*cepat)){p.Tahap=3;p.T=0;p.Akhir=b.T;}
                    if(p.Berjalan)f.Melangkah(p.Fase);else f.Berdiri(0,-.04f,idleTime);f.SembunyikanAlat();}
                HidupPosisi(p);BrgTaruh(b,Campur(p.Asal,Dada(),u));DuaTangan(p,b,1);return false;}
            default:{
                float u=Min(1,p.T/.7f),low=Rendah(tuju.Origin);f.Berdiri(low*u,(.18f+.30f*low)*u,idleTime);HidupPosisi(p);BrgTaruh(b,Campur(p.Akhir,tuju,u));DuaTangan(p,b,1);
                if(u<1)return false;BrgLetak(b,tuju);p.Bawa=null;p.Tahap=0;p.T=0;hidupPindah++;return true;}
        }
    }
    private void HidupDuduk(Pemain p,Benda k,float geser,float condong){
        var t=k.T;var o=t*new Vector3(geser,0,0);var z=t.Basis.Z;p.At=new(o.X,o.Z);p.Yaw=Atan2(z.X,z.Z);
        p.Tubuh.Rotation=new(0,p.Yaw,0);p.Tubuh.Position=new(o.X,o.Y,o.Z);p.Tubuh.Visible=true;p.Tubuh.DudukPada(brgData[k.Jenis].Duduk,condong,idleTime+p.Id);
        for(int i=0;i<2;i++)p.Tubuh.Raih(i,p.Tubuh.GlobalTransform*new Vector3((i==0?-1:1)*.11f,brgData[k.Jenis].Duduk+.135f,.33f),.92f); // hands rest on the thighs until they have work
    }

    // ---- casting --------------------------------------------------------------
    private bool HidupTerlihat(Vector3 at)=>Tampak(new(at.X,at.Z));
    private IEnumerable<Adegan> HidupAdegan(int r){var c=BrgSel(feet);for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++)if(brgPetak.TryGetValue(c+new Vector2I(i,j),out var p) && p.Tampil)foreach(var a in p.Adegan)yield return a;}
    private void HidupBagi(bool tiba){
        foreach(var p in pemain)if(p.A!=null && p.At.DistanceTo(feet) is var jauh && jauh>31 && (tiba||jauh>76||!Tampak(p.At,true)))p.Bebas();
        var free=new Queue<Pemain>(pemain.Where(p=>p.Peran==Peran.Adegan && p.A==null));
        foreach(var a in HidupAdegan(3).Where(a=>a.Jenis!=Kegiatan.Tumpukan && a.Slot.Count>0 && a.Slot.All(s=>s.Isi==null)).OrderBy(a=>a.Pusat.DistanceSquaredTo(feet))){
            float d=a.Pusat.DistanceTo(feet);if(d>27||free.Count<a.Slot.Count)continue;
            if(d<1.5f||!tiba && (Tampak(a.Pusat,true)||a.Slot.Any(s=>Tampak(s.P,true))))continue;
            if(a.Alat.Concat(a.Slot.Where(s=>s.Kursi!=null).Select(s=>s.Kursi!)).Any(b=>b.Hilang||b.Tergeser&&brgData[b.Jenis].Massa>.5f||b.Pemakai!=null||b==pegang))continue;
            // The seat is theirs: passers-by placed here earlier are set down elsewhere.
            if(a.Lantai==0)foreach(var n in neighbours)if(n.Actor.Visible&&a.Slot.Any(s=>s.P.DistanceSquaredTo(new(n.Actor.Position.X,n.Actor.Position.Z))<.30f)){n.Actor.Visible=false;n.Station=null;}
            a.T=3*Acak(a.Seed,5);a.Ganggu=0;a.Rusak=false;
            foreach(var s in a.Slot){var p=free.Dequeue();p.A=a;p.S=s;s.Isi=p;p.Lantai=a.Lantai;p.T=0;p.Tahap=0;p.At=s.P;p.Yaw=s.Yaw;if(s.Kursi is {} k){k.Pemakai=p;BrgMuatan(k,k.Muatan+58);}}
            foreach(var s in a.Slot)if(s.Isi!=null){if(s.Kursi is {} k)HidupDuduk(s.Isi,k,s.Geser,0);else HidupPosisi(s.Isi);}
        }
    }
    private bool HidupDekat(Vector2 p)=>barang&&pemain.Any(o=>o.Tubuh.Visible&&o.Lantai==0&&o.At.DistanceSquaredTo(p)<.36f);
    private readonly HashSet<Adegan> hidupGiliran=new();
    private void HidupLangkah(float dt){
        if(!barang)return;
        hidupAtur-=dt;if(dt==0||hidupAtur<=0){hidupAtur=.45f;HidupBagi(dt==0);}
        hidupGiliran.Clear();
        foreach(var p in pemain){p.Kagetan=Max(0,p.Kagetan-dt);p.Toleh=Max(0,p.Toleh-dt);if(p.A!=null)hidupGiliran.Add(p.A);}
        HidupRenggang(dt);
        foreach(var a in hidupGiliran)HidupMain(a,dt);
        foreach(var p in pemain)switch(p.Peran){case Peran.Kuli:HidupKuli(p,dt);break;case Peran.Sapu:HidupMenyapu(p,dt);break;}
        HidupBola(dt);
        foreach(var p in pemain){
            if(!p.Tubuh.Visible)continue;
            if(p.Kagetan>0){p.Tubuh.Terkejut(Min(1,p.Kagetan*2));p.Tubuh.Rasa(Mood.Frightened);}
            if(p.Toleh>0)p.Tubuh.Lihat(p.Titik,Min(1,p.Toleh));
            else if(p.A is {Jenis:Kegiatan.Santai}&&feet.DistanceTo(p.At)<3.2f&&(p.Id&1)==0)p.Tubuh.Lihat(walker.Position+Vector3.Up*1.45f,.7f);
        }
    }
    // Bodies are solid to each other: whoever is on their feet gives way.
    private const float BadanJarak=.46f;
    private bool Bergeming(Pemain p)=>p.A!=null&&!p.A.Rusak;
    private void HidupRenggang(float dt){
        float maks=1.6f*dt;
        foreach(var p in pemain){
            if(!p.Tubuh.Visible||Bergeming(p))continue;var geser=Vector2.Zero;
            foreach(var o in pemain)if(o!=p&&o.Tubuh.Visible&&o.Lantai==p.Lantai)Tolak(o.At,Bergeming(o)?1:.5f);
            if(p.Lantai==lantai)Tolak(feet,1);
            if(p.Lantai==0){foreach(var n in neighbours)if(n.Actor.Visible)Tolak(new(n.Actor.Position.X,n.Actor.Position.Z),1);
                // Porters, sweepers and children clear the wheels as well.
                foreach(var v in trafik)if(v.Active&&v.At.DistanceSquaredTo(p.At)<20){var c=Geometry2D.GetClosestPointToSegment(p.At,v.R,v.F+v.Arah*(v.Moncong+(v.Kini==Tahap.Jalan?Min(2.4f,v.Speed*1.1f):0)));var e=p.At-c;float l=e.Length(),ruang=v.Setengah+.30f;if(l<ruang)geser+=(l<.02f?v.Arah.Orthogonal():e/l)*(ruang-l);}}
            if(geser==Vector2.Zero)continue;var q=p.At+geser.LimitLength(maks);if(HidupBebas(q,p.Lantai))p.At=q;
            void Tolak(Vector2 di,float bagian){var e=p.At-di;float l=e.Length();if(l<BadanJarak)geser+=(l<.01f?Vector2.FromAngle(p.Id*2.4f):(e/l).Rotated(.35f))*(BadanJarak-l)*bagian;}
        }
    }
    private void HidupMain(Adegan a,float dt){
        a.T+=dt;a.Ganggu=Max(0,a.Ganggu-dt);
        // Has anything this scene stands on been knocked about?
        bool jatuh=false;foreach(var s in a.Slot)if(s.Kursi is {} k && (k.Tergeser||k.Hilang||k==pegang))jatuh=true;
        foreach(var b in a.Alat)if(!b.Hilang && brgData[b.Jenis].Massa>1.2f && b.Tergeser && b.Pemakai==null)jatuh=true;
        if(jatuh && !a.Rusak){a.Rusak=true;a.Ganggu=2.2f;var tempat=new List<Vector2>();foreach(var s in a.Slot)if(s.Isi is {} p&&s.Kursi==null)tempat.Add(p.At);foreach(var s in a.Slot)if(s.Isi is {} p){
            p.Kaget(walker.Position);p.Tahap=0;if(p.Bawa!=null){BrgLepas(p.Bawa);p.Bawa=null;}
            if(s.Kursi is {} k){BrgMuatan(k,0);if(k.Pemakai==p)k.Pemakai=null;var away=k.Di.DirectionTo(p.At+Vector2.FromAngle(p.Yaw+p.Id));p.Tuju=s.P;for(int c=0;c<24;c++){int r=c%8;var q=s.P+away.Rotated((r+1)/2*(r%2==0?1:-1)*PI/4)*(.5f+.22f*(c/8));if(tempat.All(o=>o.DistanceTo(q)>.6f)&&HidupBebas(q,a.Lantai)){p.Tuju=q;break;}}tempat.Add(p.Tuju);}else p.Tuju=p.At;}}
        if(a.Rusak){HidupBereskan(a,dt);return;}
        if(a.Slot.Any(s=>s.Isi==null))return;
        switch(a.Jenis){
            case Kegiatan.Catur:MainCatur(a,dt);break;case Kegiatan.Ngopi:MainNgopi(a);break;case Kegiatan.Santai:MainSantai(a);break;case Kegiatan.Cuci:MainCuci(a);break;
            case Kegiatan.Pilah:MainPilah(a,dt);break;case Kegiatan.Tukang:MainTukang(a);break;case Kegiatan.Siram:MainSiram(a);break;case Kegiatan.Masak:MainMasak(a);break;case Kegiatan.Jahit:MainJahit(a);break;
        }
    }
    // Stand clear, look, then put the furniture back and sit down again.
    private void HidupBereskan(Adegan a,float dt){
        var salah=a.Alat.Where(b=>brgData[b.Jenis].Massa>.5f).Concat(a.Slot.Where(s=>s.Kursi!=null).Select(s=>s.Kursi!)).Distinct().Where(b=>!b.Hilang && b.Tergeser).ToList();
        bool sibuk=false;
        for(int i=0;i<a.Slot.Count;i++){
            var s=a.Slot[i];if(s.Isi is not {} p)continue;
            if(a.Ganggu>0&&p.Bawa==null){Jalan(p,p.Tuju,dt,.9f);if(p.Berjalan)p.Tubuh.Melangkah(p.Fase);else p.Tubuh.Berdiri(0,.03f,idleTime+i);p.Tubuh.SembunyikanAlat();p.Tubuh.Lihat(walker.Position+Vector3.Up*1.4f,.8f);HidupPosisi(p);sibuk=true;continue;}
            if(p.Sasaran==null){p.Sasaran=salah.FirstOrDefault(b=>b!=pegang && b.Pemakai==null && b.Di.DistanceTo(a.Pusat)<9 && !a.Slot.Any(o=>o.Isi!=null && o.Isi!=p && o.Isi.Sasaran==b));p.Tahap=0;p.T=0;}
            if(p.Sasaran is {} b2){sibuk=true;if(Pindahkan(p,b2,b2.Rumah,dt)){p.Sasaran=null;hidupRapi++;}continue;}
            if(!Jalan(p,p.Tuju,dt,.9f)){p.Tubuh.Melangkah(p.Fase);sibuk=true;}else p.Tubuh.Berdiri(0,.03f,idleTime+i);HidupPosisi(p);
        }
        if(sibuk||salah.Any(b=>b!=pegang && b.Di.DistanceTo(a.Pusat)<9)||salah.Contains(pegang!))return;
        if(salah.Count>0){a.Tutup();return;} // carried off for good: they give up and leave
        a.Rusak=false;foreach(var s in a.Slot)if(s.Isi is {} p){p.Tahap=0;p.T=0;if(s.Kursi is {} k){k.Pemakai=p;BrgMuatan(k,k.Muatan+58);}else{p.At=s.P;p.Yaw=s.Yaw;}}
    }

    // ---- the scenes ------------------------------------------------------------
    // Morphy v. Duke Karl / Count Isouard, Paris 1858: every move is legal and real.
    private static readonly string[] CaturPartai="e2e4 e7e5 g1f3 d7d6 d2d4 c8g4 d4e5 g4f3 d1f3 d6e5 f1c4 g8f6 f3b3 d8e7 b1c3 c7c6 c1g5 b7b5 c3b5 c6b5 c4b5 b8d7 e1c1 a8d8 d1d7 d8d7 h1d1 e7e6 b5d7 f6d7 b3b8 d7b8 d1d8".Split(' ');
    private static Vector3 CaturPetak(int kotak)=>new(CaturX(kotak/8),.0270f,CaturZ(kotak%8));
    private static int CaturBaca(string s,int i)=>(s[i+1]-'1')*8+(s[i]-'a');
    private static void CaturSusun(Adegan a){
        a.Papan=Enumerable.Repeat(-1,64).ToArray();a.Seharusnya=new Vector3[32];a.Makan[0]=a.Makan[1]=0;a.Langkah=0;
        for(int i=0;i<32;i++){int f=i%8,rank=(i/8) switch{0=>0,1=>1,2=>6,_=>7};a.Papan[rank*8+f]=i;a.Seharusnya[i]=CaturPetak(rank*8+f);}
    }
    private static void CaturJalan(Adegan a){
        string m=CaturPartai[a.Langkah];int siapa=a.Langkah&1,from=CaturBaca(m,0),to=CaturBaca(m,2),own=a.Papan![from];
        if(own<0||(own>=16)!=(siapa==1))throw new InvalidOperationException($"Langkah catur {a.Langkah} tidak sah");
        if(a.Papan[to] is int hit and >=0){
            if((hit>=16)==(own>=16))throw new InvalidOperationException($"Catur {a.Langkah}: bidak sendiri dimakan");
            int n=a.Makan[siapa]++;var side=new Vector3((siapa==0?-1:1)*(.222f+.030f*(n%3)),.0005f,(siapa==0?1:-1)*(.17f-.032f*(n/3)));a.Antre.Enqueue((hit,side,siapa));
        }
        a.Papan[to]=own;a.Papan[from]=-1;a.Antre.Enqueue((own,CaturPetak(to),siapa));
        if(m=="e1c1"){a.Papan[3]=a.Papan[0];a.Papan[0]=-1;a.Antre.Enqueue((a.Papan[3],CaturPetak(3),siapa));}
        a.Langkah++;
    }
    private void MainCatur(Adegan a,float dt){
        if(a.Papan==null)CaturSusun(a);
        Benda meja=a.Alat[0],papan=a.Alat[1];var alas=papan.T;const int awal=4;
        // Pieces scattered by a bump are gathered before play goes on.
        if(a.Antre.Count==0){
            for(int i=0;i<32;i++){var b=a.Alat[awal+i];if(b.Hilang)continue;var e=alas*a.Seharusnya![i];if(b.T.Origin.DistanceTo(e)>.021f||b.T.Basis.Y.Y<.9f)a.Antre.Enqueue((i,a.Seharusnya[i],b.T.Origin.DistanceTo(a.Slot[0].Isi!.Tubuh.Position)<b.T.Origin.DistanceTo(a.Slot[1].Isi!.Tubuh.Position)?0:1));}
            if(a.Antre.Count>0)a.Hitung=1; // hurry
            else if(a.T>0){
                a.Hitung=0;
                if(a.Langkah<CaturPartai.Length){CaturJalan(a);hidupLangkahCatur++;}
                else{CaturSusun(a);a.T=-.5f;}
                a.T=a.Langkah==CaturPartai.Length?-7:-(1.6f+3.4f*Acak(a.Seed+a.Langkah,9));
            }
        }
        float cepat=a.Hitung>0?2.4f:1;int aktif=a.Antre.Count>0?a.Antre.Peek().Siapa:-1;
        for(int i=0;i<2;i++){
            var s=a.Slot[i];var p=s.Isi!;var f=p.Tubuh;var k=s.Kursi!;
            if(i!=aktif||a.Antre.Count==0){
                HidupDuduk(p,k,0,.14f);bool pikir=(a.Langkah&1)==i;f.Lihat(papan.T.Origin,.9f);
                if(pikir){var m=f.Mulut();f.Raih(1,m+f.GlobalBasis.Z*.035f-Vector3.Up*.075f*f.Tinggi/1.65f,.95f);}else f.Raih(1,meja.T*new Vector3((i==0?-1:1)*.24f,.62f,(i==0?1:-1)*.05f),.8f);
                f.Raih(0,meja.T*new Vector3((i==0?-1:1)*.27f,.615f,(i==0?1:-1)*.12f),.8f);continue;
            }
            var (idx,ke,_)=a.Antre.Peek();var b=a.Alat[awal+idx];float hi=brgData[Brg.Bidak].Tinggi;
            if(b.Hilang||b==pegang){a.Antre.Dequeue();p.T=0;p.Tahap=0;continue;}
            // A piece on the ground is out of reach from the chair.
            float jauh=new Vector2(b.T.Origin.X-p.Tubuh.Position.X,b.T.Origin.Z-p.Tubuh.Position.Z).Length();
            if(p.Tahap==0 && (b.T.Origin.Y<alas.Origin.Y-.2f||jauh>.95f)){
                if(jauh<1.3f){BrgLetak(b,alas*new Transform3D(Basis.Identity,ke));a.Antre.Dequeue();a.T=Min(a.T,-1.2f);}
                else a.Antre.Dequeue();
                continue;
            }
            if(p.Tahap==0){p.Tahap=1;p.T=0;p.Asal=b.T;b.Pemakai=p;}
            p.T+=dt*cepat;float t=p.T;var goal=new Transform3D(alas.Basis*new Basis(Vector3.Up,(idx>=16?-1:1)*PI/2),alas*ke);
            float w=t<.55f?t/.55f:t<1.35f?1:Max(0,1-(t-1.35f)/.45f);w=w*w*(3-2*w);
            if(t>=.55f && p.Tahap==1){p.Tahap=2;p.Bawa=b;}
            var kini=p.Tahap==2?Campur(p.Asal,goal,(t-.55f)/.8f,.075f):t<.55f?p.Asal:goal;
            float d=new Vector2(kini.Origin.X-p.At.X,kini.Origin.Z-p.At.Y).Length();
            HidupDuduk(p,k,0,.14f+w*Mathf.Clamp((d-.26f)*1.75f,0,.62f));
            f.Raih(1,meja.T*new Vector3((i==0?-1:1)*.25f,.615f,(i==0?1:-1)*.06f),.8f);f.Lihat(kini.Origin,.9f);
            float sisa=f.Raih(0,kini.Origin+Vector3.Up*hi*.95f,w);
            if(p.Tahap==2){hidupSisaRaih=Max(hidupSisaRaih,sisa);BrgTaruh(b,kini);
                if(t>=1.35f){BrgLetak(b,goal);p.Bawa=null;p.Tahap=3;a.Seharusnya![idx]=ke;}}
            if(t>=1.8f||a.Hitung>0&&p.Tahap==3){a.Antre.Dequeue();p.Tahap=0;p.T=0;}
        }
        for(int i=2;i<a.Slot.Count;i++){var p=a.Slot[i].Isi!;p.Tubuh.Berdiri(.03f,.20f,idleTime+i);HidupPosisi(p);p.Tubuh.Lihat(papan.T.Origin,.95f);p.Tubuh.Raih(1,p.Tubuh.Mulut()+p.Tubuh.GlobalBasis.Z*.03f-Vector3.Up*.09f,.95f);p.Tubuh.Raih(0,p.Tubuh.GlobalTransform*new Vector3(.02f,1.02f*p.Tubuh.Tinggi/1.65f,.17f),.9f);} // arms folded, chin on a hand
    }
    private void Minum(Pemain p,Benda gelas,Transform3D rumah,float c){
        var f=p.Tubuh;if(gelas.Hilang||gelas==pegang)return;
        if(p.Bawa!=gelas && (gelas.T.Origin.DistanceTo(rumah.Origin)>.09f||gelas.T.Basis.Y.Y<.9f||gelas.Pemakai!=null&&gelas.Pemakai!=p))return;
        if(c>4.4f){if(p.Bawa==gelas){BrgLetak(gelas,rumah);p.Bawa=null;}return;}
        float w=c<.7f?c/.7f:c<3.6f?1:Max(0,1-(c-3.6f)/.7f);w=w*w*(3-2*w);
        if(c>=.7f && c<3.6f){
            if(p.Bawa!=gelas){p.Bawa=gelas;gelas.Pemakai=p;}
            var mulut=f.Mulut();var z=f.GlobalBasis.Z;float tilt=c>1.6f&&c<2.7f?Sin((c-1.6f)/1.1f*PI)*.75f:0;var dekat=new Transform3D(new Basis(f.GlobalBasis.X,-tilt)*new Basis(Vector3.Up,p.Yaw),mulut+z*.045f-Vector3.Up*.112f);
            BrgTaruh(gelas,c<1.6f?Campur(rumah,dekat,(c-.7f)/.9f,.03f):c<2.7f?dekat:Campur(dekat,rumah,(c-2.7f)/.9f,.03f));
        }else if(p.Bawa==gelas){BrgLetak(gelas,rumah);p.Bawa=null;}
        f.Raih(0,gelas.T*new Vector3(0,.055f,0)-f.GlobalBasis.Z*.030f-f.GlobalBasis.X*.018f,w);
    }
    private void Bicara(Pemain p,float t){var f=p.Tubuh;float g=Max(0,Sin(t*.8f+p.Id));for(int i=0;i<2;i++){var o=f.Bahu(i);float s=i*2-1;f.Raih(i,o+f.GlobalBasis.Z*(.27f+.06f*Sin(t*3.1f+i))+f.GlobalBasis.X*s*.05f-Vector3.Up*(.24f-.10f*Sin(t*2.3f+i*1.3f)),g*.8f);}}
    private void MainNgopi(Adegan a){
        for(int i=0;i<a.Slot.Count;i++){
            var p=a.Slot[i].Isi!;HidupDuduk(p,a.Slot[i].Kursi!,0,.10f);var g=a.Alat[1+i%2];var rumah=a.Alat[0].T*(a.Alat[0].Rumah.AffineInverse()*g.Rumah);
            float c=Mathf.PosMod(a.T+i*5.2f,10.4f);p.Tubuh.Lihat(a.Slot[(i+1)%a.Slot.Count].Isi!.Tubuh.Mulut(),.7f);if(c>4.6f)Bicara(p,a.T);
            else if(c<.8f||c>3.4f)HidupDuduk(p,a.Slot[i].Kursi!,0,.10f+.32f*(c<.8f?c/.8f:Max(0,1-(c-3.4f)/.9f)));else HidupDuduk(p,a.Slot[i].Kursi!,0,.10f+.32f*(c<1.6f?1-(c-.8f)/.8f:c>2.7f?(c-2.7f)/.7f:0));
            Minum(p,g,rumah,c);
        }
    }
    private void MainSantai(Adegan a){
        var koran=a.Alat.FirstOrDefault(b=>b.Jenis==Brg.Koran);
        for(int i=0;i<a.Slot.Count;i++){
            var s=a.Slot[i];var p=s.Isi!;var f=p.Tubuh;int gaya=(a.Seed+i*3)%4;
            if(koran!=null && !koran.Hilang && koran!=pegang && i==0 && (koran.Pemakai==null||koran.Pemakai==p) && (p.Bawa==koran||!koran.Tergeser)){
                HidupDuduk(p,s.Kursi!,s.Geser,.12f);koran.Pemakai=p;p.Bawa=koran;var c=f.Position+f.GlobalBasis.Z*.36f+Vector3.Up*(brgData[s.Kursi!.Jenis].Duduk+.40f);
                BrgTaruh(koran,new(new Basis(Vector3.Up,p.Yaw)*new Basis(Vector3.Right,1.05f+.03f*Sin(a.T)),c));f.Lihat(c,.9f);for(int h=0;h<2;h++)f.Raih(h,c+f.GlobalBasis.X*(h*2-1)*.145f-Vector3.Up*.02f);continue;}
            if(gaya==0){HidupDuduk(p,s.Kursi!,s.Geser,.22f+.05f*Sin(a.T*.7f));f.Lihat(f.Position+f.GlobalBasis.Z*.6f,.8f);} // dozing off
            else if(gaya==1&&a.Slot.Count>1){HidupDuduk(p,s.Kursi!,s.Geser,.06f);f.Lihat(a.Slot[(i+1)%a.Slot.Count].Isi!.Tubuh.Mulut(),.8f);Bicara(p,a.T+i*2);}
            else{HidupDuduk(p,s.Kursi!,s.Geser,.04f);var lewat=neighbours.Where(n=>n.Actor.Visible&&!n.Stationary).MinBy(n=>n.Actor.Position.DistanceSquaredTo(f.Position));if(lewat!=null&&lewat.Actor.Position.DistanceTo(f.Position)<6)f.Lihat(lewat.Actor.Position+Vector3.Up*1.4f,.8f);
                if(gaya==2){float q=Mathf.PosMod(a.T+i,6);f.Raih(0,f.Mulut()+f.GlobalBasis.Z*.03f,q<1.6f?Sin(q/1.6f*PI):0);}}
        }
    }
    private void MainCuci(Adegan a){
        var p=a.Slot[0].Isi!;var f=p.Tubuh;var w=a.Alat[0];var kain=a.Alat[1];p.At=a.Slot[0].P;p.Yaw=a.Slot[0].Yaw;
        float c=Mathf.PosMod(a.T,9);bool peras=c>6.4f;float u=peras?Sin(Min(1,(c-6.4f)/2.6f)*PI):0;f.Berdiri(.96f-.10f*u,.50f-.22f*u,idleTime);HidupPosisi(p);
        var mid=w.T*new Vector3(.03f*Sin(a.T*5.5f),.115f,-.03f+.035f*Cos(a.T*5.5f))+Vector3.Up*.30f*u;
        if(!kain.Hilang && kain!=pegang && (kain.Pemakai==p||!kain.Tergeser)){kain.Pemakai=p;p.Bawa=kain;BrgTaruh(kain,new(new Basis(Vector3.Up,p.Yaw+.25f*Sin(a.T*5.5f))*new Basis(Vector3.Right,.6f*u),mid-Vector3.Up*.01f));}
        for(int i=0;i<2;i++){float s=i*2-1;f.Raih(i,mid+f.GlobalBasis.X*s*(.075f+.03f*u)+f.GlobalBasis.Z*s*(1-u)*.045f*Sin(a.T*5.5f)+Vector3.Up*(.025f+.03f*s*u*Sin(a.T*7)));}
        f.Lihat(mid,.9f);
    }
    private void MainPilah(Adegan a,float dt){
        var p=a.Slot[0].Isi!;var f=p.Tubuh;var karung=a.Alat[0];p.At=a.Slot[0].P;f.Berdiri(1,.46f,idleTime);
        var mulut=karung.T*new Vector3(0,.66f,0);p.T+=dt;
        if(p.Sasaran==null){
            p.Sasaran=a.Alat.Skip(1).FirstOrDefault(b=>!b.Hilang && b!=pegang && b.Pemakai==null && b.Di.DistanceTo(p.At)<.82f);p.T=0;
            if(p.Sasaran==null){ // sack is full; the next load has been tipped out once nobody looks
                f.Berdiri(.96f,.2f,idleTime);HidupPosisi(p);f.Lihat(karung.T.Origin,.7f);return;}
            p.Sasaran.Pemakai=p;p.Asal=p.Sasaran.T;
        }
        var b2=p.Sasaran;if(b2==pegang||b2.Hilang){p.Sasaran=null;p.Bawa=null;return;}
        var tuju=p.T<.95f?b2.T.Origin:mulut;float want=Atan2(tuju.X-p.At.X,tuju.Z-p.At.Y);p.Yaw=Mathf.LerpAngle(p.Yaw,want,Min(1,dt*5));HidupPosisi(p);
        float t=p.T;int tangan=0;float d=brgData[b2.Jenis].Tinggi;
        if(t>=.7f){p.Bawa=b2;BrgTaruh(b2,Campur(p.Asal,new(new Basis(Vector3.Up,t)*new Basis(Vector3.Right,1.1f),mulut+Vector3.Up*.05f),(t-.7f)/.8f,.10f));}
        f.Lihat(b2.T.Origin,.8f);f.Raih(tangan,b2.T.Origin+b2.T.Basis.Y*d*.5f+Vector3.Up*.02f,t<.7f?t/.7f:t<1.5f?1:Max(0,1-(t-1.5f)/.3f));f.Raih(1,karung.T*new Vector3(0,.56f,.0f)-f.GlobalBasis.X*0,.55f);
        if(t>=1.5f && p.Bawa!=null){p.Bawa=null;b2.Hilang=true;if(b2.Badan!=null)BrgMatikan(b2);b2.Rupa?.QueueFree();b2.Rupa=null;b2.Pemakai=null;a.Hitung++;}
        if(t>=1.8f)p.Sasaran=null;
    }
    private static Transform3D Genggam(Figure f,Vector3 at,float ayun)=>new(f.GlobalBasis.Orthonormalized()*new Basis(Vector3.Right,ayun),at);
    private void MainTukang(Adegan a){
        var p=a.Slot[0].Isi!;var f=p.Tubuh;var o=a.Alat[0];var palu=a.Alat[1];p.At=a.Slot[0].P;p.Yaw=a.Slot[0].Yaw;f.Berdiri(.94f,.40f,idleTime);HidupPosisi(p);
        var top=o.T*new Vector3(0,BrgTumpuk(o.Jenis) is var h && h>.55f?.30f:h,0);float c=Mathf.PosMod(a.T,5.2f);bool pukul=c<3.4f;
        f.Raih(1,top-f.GlobalBasis.X*-.12f-Vector3.Up*.05f,.95f);f.Lihat(top,.9f);
        if(palu.Hilang||palu==pegang||palu.Pemakai!=null&&palu.Pemakai!=p||palu.Tergeser&&p.Bawa!=palu)return;
        palu.Pemakai=p;p.Bawa=palu;float ph=Mathf.PosMod(c*1.55f,1),up=pukul?(ph<.62f?Sin(ph/.62f*PI*.5f):1-(ph-.62f)/.38f):.25f+.05f*Sin(a.T*2);
        var kepala=top+Vector3.Up*(.03f+.21f*up)-f.GlobalBasis.Z*.05f*up;float ayun=-.05f-.95f*up;var g=Genggam(f,Vector3.Zero,ayun);var origin=kepala-g.Basis*new Vector3(0,.02f,.14f);
        BrgTaruh(palu,new(g.Basis,origin));hidupSisaRaih=Max(hidupSisaRaih,f.Raih(0,origin+g.Basis*new Vector3(0,.016f,-.10f)));
        int ke=(int)(c*1.55f);if(pukul && ke!=a.Hitung && ph<.2f){a.Hitung=ke;if(f.Position.DistanceTo(walker.Position)<14)BrgBunyi(palu,top,2.2f);}
    }
    private void MainSiram(Adegan a){
        var p=a.Slot[0].Isi!;var f=p.Tubuh;var ember=a.Alat[0];var g=a.Alat[1];var pots=a.Alat.Skip(2).Where(b=>!b.Hilang&&!b.Tergeser).ToArray();p.At=a.Slot[0].P;
        if(pots.Length==0||g.Hilang||g==pegang||g.Pemakai!=null&&g.Pemakai!=p||g.Tergeser&&p.Bawa!=g||ember.Hilang||ember==pegang){f.Berdiri(0,.05f,idleTime);HidupPosisi(p);if(a.Air!=null)a.Air.Visible=false;return;}
        g.Pemakai=p;p.Bawa=g;int n=(int)(a.T/5.2f)%pots.Length;float c=a.T%5.2f;var pot=pots[n];
        var air=ember.T*new Vector3(0,.16f,0);var atas=pot.T.Origin+Vector3.Up*Max(.52f,brgData[pot.Jenis].Tinggi*.95f);
        float jong=c<1.6f?Sin(Min(1,c/1.6f)*PI):0;var ke=c<1.6f?air:atas;float yaw=Atan2(ke.X-p.At.X,ke.Z-p.At.Y);p.Yaw=Mathf.LerpAngle(p.Yaw,yaw,.10f);
        f.Berdiri(.72f*jong,.12f+.36f*jong+(c>1.6f?.16f:0),idleTime);HidupPosisi(p);
        var tahan=f.Bahu(0)+f.GlobalBasis.Z*.33f-Vector3.Up*.30f;Vector3 at=c<.8f?tahan.Lerp(air,Mathf.SmoothStep(0,.8f,c)):c<1.6f?air.Lerp(tahan,Mathf.SmoothStep(.8f,1.6f,c)):c<2.4f?tahan.Lerp(atas,Mathf.SmoothStep(1.6f,2.4f,c)):c<4.2f?atas:atas.Lerp(tahan,Mathf.SmoothStep(4.2f,5,c));
        float miring=Mathf.SmoothStep(2.4f,2.9f,c)*(1-Mathf.SmoothStep(3.9f,4.3f,c))*1.15f;
        var dir=ke-f.Bahu(0);dir.Y=0;var b=Basis.LookingAt(dir.Normalized(),Vector3.Up)*new Basis(Vector3.Right,-miring); // handle points back at the arm
        var pegangan=b*new Vector3(0,.093f,.20f);var pos=at-b*new Vector3(0,.05f,0);BrgTaruh(g,new(b,pos));hidupSisaRaih=Max(hidupSisaRaih,f.Raih(0,pos+pegangan));f.Lihat(pos,.9f);
        bool tuang=miring>.7f;if(a.Air==null){a.Air=new MeshInstance3D{Mesh=new CylinderMesh{TopRadius=.008f,BottomRadius=.013f,Height=1,RadialSegments=6,Rings=1},MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color(.62f,.72f,.76f,.62f),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,Roughness=.1f},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};world.AddChild(a.Air);}
        a.Air.Visible=tuang;if(tuang){var bibir=pos+b*new Vector3(0,.095f,-.072f);float tanah=pot.T.Origin.Y+.2f;a.Air.Position=new(bibir.X,(bibir.Y+tanah)/2,bibir.Z);a.Air.Scale=new(1+.2f*Sin(a.T*31),Max(.05f,bibir.Y-tanah),1);}
    }
    private void MainMasak(Adegan a){
        var p=a.Slot[0].Isi!;var f=p.Tubuh;var wajan=a.Alat[1];var su=a.Alat[2];p.At=a.Slot[0].P;p.Yaw=a.Slot[0].Yaw;f.Berdiri(0,.17f,idleTime);HidupPosisi(p);var c=wajan.T*new Vector3(0,.05f,0);f.Lihat(c,.85f);
        f.Raih(1,wajan.T*new Vector3(0,.10f,0)+f.GlobalBasis.X*.17f-f.GlobalBasis.Z*.08f,.9f);
        if(su.Hilang||su==pegang||su.Pemakai!=null&&su.Pemakai!=p||su.Tergeser&&p.Bawa!=su)return;su.Pemakai=p;p.Bawa=su;
        float t=a.T*2.6f;var tip=c+new Vector3(.065f*Cos(t),.0f,.065f*Sin(t));var arah=(f.Bahu(0)+f.GlobalBasis.Z*.12f-Vector3.Up*.12f-tip).Normalized();var x=arah.Cross(f.GlobalBasis.Z).Normalized();if(x.LengthSquared()<.1f)x=f.GlobalBasis.X;
        BrgTaruh(su,new(new Basis(x,arah,x.Cross(arah)),tip));hidupSisaRaih=Max(hidupSisaRaih,f.Raih(0,tip+arah*.27f));
    }
    private void MainJahit(Adegan a){
        var s=a.Slot[0];var p=s.Isi!;var f=p.Tubuh;var m=a.Alat[0];var kain=a.Alat[1];HidupDuduk(p,s.Kursi!,0,.34f);float g=.03f*Sin(a.T*1.7f);var c=m.T*new Vector3(-.10f,.775f,.10f)+f.GlobalBasis.Z*g;f.Lihat(c,.9f);
        if(!kain.Hilang&&kain!=pegang&&(kain.Pemakai==p||!kain.Tergeser)){kain.Pemakai=p;p.Bawa=kain;BrgTaruh(kain,new(m.T.Basis,c-Vector3.Up*.012f));}
        for(int i=0;i<2;i++)f.Raih(i,c+f.GlobalBasis.X*(i*2-1)*.10f-f.GlobalBasis.Z*.05f+Vector3.Up*.03f);
    }

    // ---- porters: move stock, and return what was knocked away ---------------
    private void HidupKuli(Pemain p,float dt){
        if(p.Tubuh.Visible && p.At.DistanceTo(feet)>30 && (p.At.DistanceTo(feet)>76||!Tampak(p.At,true)))p.Bebas();
        if(p.Sasaran is {} b){
            if(b==pegang||b.Hilang){p.Sasaran=null;p.Bawa=null;p.Tahap=0;return;}
            if(!Pindahkan(p,b,p.Akhir2,dt))return;
            if(p.Ke!=null&&p.Dari!=null){p.Dari.Lowong.Add(p.Rumah0);p.Ke.Lowong.Remove(p.Akhir2);b.Rumah=p.Akhir2;}else hidupRapi++;
            p.Sasaran=null;p.Tunggu=.6f;p.Dari=p.Ke=null;return;
        }
        p.Tunggu-=dt;if(p.Tubuh.Visible){p.Tubuh.Berdiri(0,.02f,idleTime+p.Id);HidupPosisi(p);}
        if(p.Tunggu>0&&dt>0)return;p.Tunggu=.7f+.1f*(p.Id%5);bool baru=!p.Tubuh.Visible;
        bool Dapat(Vector2 at)=>baru?at.DistanceTo(feet)<26 && (dt==0||!Tampak(at,true)):at.DistanceTo(p.At)<13 && HidupLurus(p.At,at,0);
        bool Mulai(Benda q,Transform3D tuju){
            if(baru){int i=0;var dir=Vector2.FromAngle(p.Id);Vector2 at=default;for(;i<8;i++){at=q.Di+dir.Rotated(i*.8f)*.8f;if(HidupBebas(at,0)&&(dt==0||!Tampak(at,true)))break;}if(i==8)return false;p.Lantai=0;p.At=at;}
            p.Sasaran=q;p.Akhir2=tuju;p.Tahap=0;p.T=0;if(baru)HidupPosisi(p);return true;}
        foreach(var petak in brgDekat)foreach(var q in petak.Isi){
            if(q.Lantai!=0||q.Sementara||q.Paku!=null||q.Pemakai!=null||q==pegang||q.Hilang||!q.Tergeser||brgData[q.Jenis].Massa is >27 or <.5f||idleTime-q.Umur<5||q.Di.DistanceTo(feet)<1.4f||BrgDiKali(q.Di)||!Dapat(q.Di))continue;
            if(pemain.Any(o=>o!=p&&o.Sasaran==q)||!HidupLurus(q.Di,new(q.Rumah.Origin.X,q.Rumah.Origin.Z),0)&&q.Di.DistanceTo(new(q.Rumah.Origin.X,q.Rumah.Origin.Z))>1)continue;
            if(Mulai(q,q.Rumah))return;
        }
        var stok=HidupAdegan(2).Where(a=>a.Jenis==Kegiatan.Tumpukan&&a.Lantai==0).ToArray();
        foreach(var a in stok.OrderBy(a=>Acak(a.Seed,(int)(idleTime/3)+p.Id))){
            // Only the top of a stack can be taken.
            var q=a.Alat.Where(q=>!q.Hilang&&!q.Tergeser&&q.Pemakai==null&&q!=pegang&&!a.Alat.Any(o=>o!=q&&!o.Hilang&&o.Di.DistanceTo(q.Di)<.12f&&o.T.Origin.Y>q.T.Origin.Y+.05f)).FirstOrDefault(q=>Dapat(q.Di)&&!pemain.Any(o=>o.Sasaran==q));
            if(q==null)continue;
            foreach(var z in stok){if(z==a||z.Lowong.Count==0||z.Pusat.DistanceTo(a.Pusat)>15||z.Alat[0].Jenis!=a.Alat[0].Jenis&&brgData[a.Alat[0].Jenis].R>brgData[z.Alat[0].Jenis].R+.02f||!HidupLurus(a.Pusat,z.Pusat,0))continue;
                var slot=z.Lowong[0];if(pemain.Any(o=>o.Sasaran!=null&&o.Akhir2.Origin.IsEqualApprox(slot.Origin)))continue;
                if(!Mulai(q,slot))break;p.Dari=a;p.Ke=z;p.Rumah0=q.Rumah;return;}
            // Restack within the same pile when the lane offers no second one.
            if(a.Lowong.Count>0 && !pemain.Any(o=>o.Sasaran!=null&&o.Akhir2.Origin.IsEqualApprox(a.Lowong[0].Origin))){if(!Mulai(q,a.Lowong[0]))continue;p.Dari=p.Ke=a;p.Rumah0=q.Rumah;return;}
        }
    }
    // ---- sweeping: the broom tip pushes real litter ----------------------------
    private void HidupMenyapu(Pemain p,float dt){
        if(p.Tubuh.Visible && p.At.DistanceTo(feet)>30 && (p.At.DistanceTo(feet)>76||!Tampak(p.At,true)))p.Bebas();
        p.Tunggu-=dt;
        if(!p.Tubuh.Visible||p.Tunggu<=0){
            bool baru=!p.Tubuh.Visible;Benda? best=null;int most=2;
            foreach(var petak in brgDekat){int n=0;foreach(var b in petak.Isi){if(b.Lantai!=0||!brgData[b.Jenis].Sampah||b.Pemakai!=null||b.Hilang||n++%7!=p.Id%7)continue;
                float d=b.Di.DistanceTo(feet);if(d<2.2f||d>20||!HidupBebas(b.Di,0)||pemain.Any(o=>o!=p&&o.Peran==Peran.Sapu&&o.Tubuh.Visible&&o.Tuju.DistanceTo(b.Di)<4)||(baru?dt>0&&HidupTerlihat(b.T.Origin):b.Di.DistanceTo(p.At)>9||!HidupLurus(p.At,b.Di,0)))continue;
                int near=petak.Isi.Count(o=>brgData[o.Jenis].Sampah&&!o.Hilang&&o.Di.DistanceSquaredTo(b.Di)<1.4f);if(near>most){most=near;best=b;}}}
            p.Tunggu=best==null?1.5f:11;if(best==null){if(!baru){p.Tubuh.Menyapu(idleTime);HidupPosisi(p);}return;}
            p.Tuju=best.Di;if(baru){p.At=best.Di+Vector2.FromAngle(p.Id)*.6f;if(!HidupBebas(p.At,0))p.At=best.Di;p.Yaw=p.Id;p.Lantai=0;}
        }
        float jauh=p.At.DistanceTo(p.Tuju);
        if(jauh>.75f){Jalan(p,p.Tuju,dt,.8f,.7f);p.Tubuh.Melangkah(p.Fase);p.Tubuh.SembunyikanAlat();HidupPosisi(p);return;}
        float t=idleTime+p.Id;p.Yaw+=dt*.16f;p.Tubuh.Menyapu(t);HidupPosisi(p);
        float lama=p.Fase;p.Fase=Sin(t*2.7f);if(!(lama<.2f&&p.Fase>=.2f)||dt==0)return;hidupSapuan++;
        var maju=new Vector2(Sin(p.Yaw),Cos(p.Yaw));var ujung=p.At+maju*.48f;
        foreach(var petak in brgDekat)foreach(var b in petak.Isi){
            if(b.Hilang||b.Pemakai!=null||b.Lantai!=0||brgData[b.Jenis].Massa>.5f||!brgData[b.Jenis].Sampah&&b.Jenis!=Brg.Sandal||b.Di.DistanceSquaredTo(ujung)>.30f)continue;
            var arah=(maju+maju.Orthogonal()*.5f).Normalized();
            if(b.Badan is {} body){body.Sleeping=false;body.LinearVelocity=new(arah.X*1.35f,.25f,arah.Y*1.35f);b.Laju=body.LinearVelocity;}
            else{var q=b.Di+arah*.22f;if(HidupBebas(q,0))BrgTaruh(b,new(b.T.Basis,new(q.X,BrgPijak(q)+.002f,q.Y)));}
        }
    }
    // ---- children and a ball ------------------------------------------------------
    private Benda? bola;private Vector2 bolaPusat,bolaSumbu=Vector2.Right;
    // Lanes are long and thin, so the game is too.
    private Vector2 BolaPos(int k)=>bolaPusat+bolaSumbu*(k==0?1.5f:k==1?-1.5f:.9f)+bolaSumbu.Orthogonal()*(k==2?.48f:0);
    private float bolaJeda;private Pemain? bolaGiliran;
    private void HidupBola(float dt){
        var anak=pemain.Where(p=>p.Peran==Peran.Anak).ToArray();if(anak.Length<2)return;
        if(bola!=null && (bola.Hilang||bolaPusat.DistanceTo(feet) is var jauh&&jauh>19&&(dt==0||jauh>60||!anak.Any(p=>Tampak(p.At,true))))){if(bola!=pegang){BrgHapus(bola);bola=null;foreach(var p in anak)p.Bebas();}}
        if(bola==null){
            bolaJeda-=dt;if(bolaJeda>0&&dt>0)return;bolaJeda=1.2f;
            for(int i=0;i<60;i++){
                var q=feet+Vector2.FromAngle(Acak((int)(idleTime*7)+i,3)*Tau)*(6.5f+4.5f*Acak((int)(idleTime*5)+i,4));
                if(dt>0&&Tampak(q,true))continue;bool luas=false;for(int k=0;k<6&&!luas;k++){var u=Vector2.FromAngle(k*PI/6);luas=true;for(float r=-1.6f;r<=1.6f&&luas;r+=.4f)foreach(float e in new[]{-.42f,0,.42f})if(!CanWalkLuar(q+u*r+u.Orthogonal()*e))luas=false;if(luas)bolaSumbu=u;}if(!luas)continue;
                bolaPusat=q;if(dt>0&&Enumerable.Range(0,anak.Length).Any(k=>Tampak(BolaPos(k),true)))continue; // every child starts out of sight, not only the ball
                if(HidupAdegan(2).Any(a=>a.Pusat.DistanceTo(q)<1.7f))continue;
                bolaPusat=q;bola=new Benda(Brg.Bola,(int)(idleTime)%3,new(Basis.Identity,new(q.X,BrgPijak(q)+.01f,q.Y)),0){Sementara=true};BrgHidupkan(bola,false);
                for(int k=0;k<anak.Length;k++){anak[k].At=BolaPos(k);anak[k].Lantai=0;anak[k].Tahap=0;anak[k].Yaw=0;}bolaGiliran=anak[0];break;
            }
            if(bola==null)return;
        }
        if(bola.Badan==null)BrgHidupkan(bola,false);var b=bola.Di;bool dipegang=bola==pegang;
        if(bolaGiliran==null||bolaGiliran.Tahap==0)bolaGiliran=anak.MinBy(p=>p.At.DistanceTo(b)+(p==bolaGiliran?.25f:0));
        foreach(var p in anak){
            var f=p.Tubuh;bool main=p==bolaGiliran&&!dipegang;var arah=b-p.At;float d=arah.Length(),yaw=Atan2(arah.X,arah.Y);
            if(p.Tahap==1){
                p.T+=dt/.62f;p.Yaw=Mathf.LerpAngle(p.Yaw,Atan2(p.Tuju.X-p.At.X,p.Tuju.Y-p.At.Y),Min(1,dt*12));f.Menendang(p.T,idleTime);HidupPosisi(p);
                if(p.T>=.60f&&p.Tunggu==0&&d<.75f){p.Tunggu=1;var ke=p.Tuju-b;float l=ke.Length();var v=ke.Normalized()*Min(6,1.6f+l*1.35f);bola.Badan!.Sleeping=false;bola.Badan.LinearVelocity=new(v.X,1.1f+.25f*l,v.Y);bola.Badan.AngularVelocity=new Vector3(v.Y,0,-v.X)/.11f*.7f;bola.Laju=bola.Badan.LinearVelocity;hidupTendang++;BrgBunyi(bola,bola.T.Origin,2);}
                if(p.T>=1){p.Tahap=0;p.T=0;p.Tunggu=.5f;bolaGiliran=null;}continue;
            }
            if(main&&d>.36f&&b.DistanceTo(bolaPusat)<6){
                var to=p.At+arah/d*Min(d-.30f,2.6f*dt);if(HidupBebas(to,0)&&CanWalkLuar(to)){p.At=to;p.Fase+=dt;f.Melangkah(p.Fase,true);}else f.Berdiri(0,.1f,idleTime);p.Yaw=Mathf.LerpAngle(p.Yaw,yaw,Min(1,dt*10));}
            else if(main&&d<=.42f){var mate=anak.Where(o=>o!=p).MaxBy(o=>o.At.DistanceTo(p.At))!;p.Tuju=mate.At;p.Tahap=1;p.T=0;p.Tunggu=0;f.Berdiri(.05f,.1f,idleTime);}
            else{var post=BolaPos(Array.IndexOf(anak,p));if(p.At.DistanceTo(post)>.5f&&!dipegang){Jalan(p,post,dt,1.5f,.3f);f.Melangkah(p.Fase*1.2f);}else{f.Berdiri(.10f+.06f*Sin(idleTime*5+p.Id),.14f,idleTime);p.Yaw=Mathf.LerpAngle(p.Yaw,yaw,Min(1,dt*6));}}
            f.SembunyikanAlat();HidupPosisi(p);f.Lihat(bola.T.Origin,.7f);
        }
    }
    private void HidupReset(){foreach(var p in pemain)p.Bebas();if(bola!=null&&bola!=pegang){BrgHapus(bola);bola=null;}hidupAtur=0;bolaJeda=0;}
}
