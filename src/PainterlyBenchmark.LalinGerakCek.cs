using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.MathF;
namespace ArkaAndCitra;

// --cek-lalin --bagian=3: the machines as machines. No side-slip, no steering
// past the lock, no jump, throttle and brakes within their limits; goods are
// knocked away or broken, the player is knocked over and gets up again; an
// angkot is hailed, boarded, ridden and left.
public partial class PainterlyBenchmark
{
    private async Task LlPeriksaGerak(Action<bool,string> harus){
        const float dt=1/60f;
        async Task Tik(int n,Action? tiap=null){for(int i=0;i<n;i++){KotaStep(dt);tiap?.Invoke();await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}}
        // --- rolling
        var dulu=new Dictionary<Kendaraan,(Vector2 F,float H,Tahap K,bool A,float V)>();float loncat=0,putarDiam=0,gas=0,rem=0,jarak=0,mundur=0;int belok=0,mentok=0,kali=0;string siapa="";llSelipMaks=llTekukMaks=0;
        void Catat(float h){foreach(var v in trafik){
            if(v.Active&&dulu.TryGetValue(v,out var d)&&d.A&&d.K==Tahap.Jalan&&v.Kini==Tahap.Jalan){
                float geser=v.F.DistanceTo(d.F);if(geser>5){dulu[v]=(v.F,v.Heading,v.Kini,v.Active,v.Speed);continue;} // left the district and came back elsewhere
                float sudut=Abs(Mathf.AngleDifference(d.H,v.Heading));jarak+=geser;if(v.Lm>.05f||v.Putar>0&&v.Gigi<0)mundur+=geser;
                if(!v.Angkat){if(geser>loncat){loncat=geser;siapa=$"{v.Jenis} {geser:F3} m v={d.V:F2}";}if(geser<1e-4f)putarDiam=Max(putarDiam,sudut);if(Abs(v.Setir)>.3f&&geser>.01f)belok++;float a=(v.Speed-d.V)/h;if(d.V>0&&v.Speed>0){gas=Max(gas,a);rem=Max(rem,-a);if(-a>v.M.RemMaks+.3f)mentok++;}else if(d.V>1)mentok++;kali++;}}
            dulu[v]=(v.F,v.Heading,v.Kini,v.Active,v.Speed);}}
        foreach(int stop in new[]{4,7}){Arrive(stop);dulu.Clear();llJedaInsiden=999;for(int k=0;k<60;k++)LlLaju(1,()=>Catat(1/30f));}
        GD.Print($"LALIN_GERAK tempuh={jarak:F0}m mundur={mundur:F0}m belok={belok} geser_samping={llSelipMaks*1000:F2}mm lewat_kunci={llTekukMaks:F3} loncat_maks={siapa} putar_di_tempat={putarDiam:F4} gas_maks={gas:F2} mentok={mentok}/{kali} mundur_kali={llHitungMundur}");
        harus(jarak>1500&&belok>200&&mundur>5,"kendaraan jarang bergerak, berbelok atau mundur");harus(llSelipMaks<.004f,"roda belakang bergeser ke samping");harus(llTekukMaks<=.0001f,"setir melewati batas");
        harus(loncat<.26f,"kendaraan melompat "+siapa);harus(putarDiam<.0005f,"kendaraan berputar di tempat");harus(gas<4.6f,$"akselerasi {gas:F1}");harus(mentok<kali*.0012f,$"berhenti mendadak {mentok} kali");

        // Somebody who is taken away in mid-sentence must not stop the street.
        {var hilang=new Node3D();world.AddChild(hilang);LlUcap(hilang,"Eh…",9);hilang.Free();LlUcapLangkah(dt);harus(llUcapan.All(u=>u.Siapa==null||IsInstanceValid(u.Siapa)),"ucapan menempel pada orang yang sudah pergi");}

        // --- goods in the way
        Kendaraan? Laju(Predicate<Kendaraan> f)=>trafik.Where(v=>v.Active&&v.Kini==Tahap.Jalan&&v.Putar<=0&&v.Mundur<=0&&v.Speed>1.5f&&v.At.DistanceTo(feet) is >3 and <9&&f(v)&&v.Distance+4<junctions[v.From].Point.DistanceTo(junctions[v.To].Point)).FirstOrDefault();
        async Task<Kendaraan?> Tunggu(Predicate<Kendaraan> f,int detik){foreach(int stop in new[]{4,7,2,5,0}){Arrive(stop);llJedaInsiden=999;for(int i=0;i<detik*60;i+=10){await Tik(10);if(Laju(f) is {} v)return v;}}return null;}
        int terpental=0,rusak=0;
        foreach(var (jenis,pecah) in new[]{(Brg.Kardus,true),(Brg.PotTanah,true),(Brg.Ember,false),(Brg.Kardus,true)}){
            var v=await Tunggu(o=>o.M.Massa>200,14);harus(v!=null,"tidak ada kendaraan melaju untuk uji benda");
            var di=v!.F+v.Arah*(v.Moncong+.42f);var b=new Benda(jenis,0,new(Basis.Identity,GroundAt(di,.08f)),0){Sementara=true};BrgHidupkan(b,false);b.Rumah=b.T with{Origin=b.T.Origin+Vector3.Up*2};float laju=v.Speed;int p0=brgPecahJumlah;
            float jauh=0;var awal=b.Di;await Tik(90,()=>{if(!b.Hilang)jauh=Max(jauh,b.Di.DistanceTo(awal));});
            GD.Print($"LALIN_BENDA {v.Jenis} {laju:F1}m/s {jenis} pindah={jauh:F2}m pecah={brgPecahJumlah-p0} lagi={v.Speed:F1}");if(jauh>.15f||b.Hilang)terpental++;rusak+=brgPecahJumlah-p0;if(!b.Hilang)BrgHapus(b);
        }
        harus(terpental>=3&&rusak>=1,$"benda tertabrak tidak terpental/pecah ({terpental},{rusak})");

        // --- the player steps out too late, then early
        {int kena=0;float pental=0;
            for(int coba=0;coba<8&&kena<2;coba++){
                var v=await Tunggu(o=>o.RodaDua&&o.Speed>1.9f,14);if(v==null)break;var di=v.F+v.Arah*(v.Moncong+.50f);if(!CanWalk(di))continue;pemainKebal=0;feet=di;int n0=llHitungTabrakPemain;var awal=feet;await Tik(40);if(llHitungTabrakPemain==n0)continue;kena++;pental=Max(pental,feet.DistanceTo(awal));
                bool bebas=false;for(int i=0;i<240&&!bebas;i++){await Tik(1);bebas=!PemainTerganggu;}harus(bebas,"pemain tidak bangun lagi");harus(CanWalk(feet),"pemain terpental ke dalam tembok");}
            GD.Print($"LALIN_PEMAIN tertabrak={kena} terdorong={pental:F2}m");harus(kena>0&&pental is >.02f and <3.5f,"tabrakan dengan pemain"); // a rider who brakes in time only nudges; --cek-raga checks each severity
            // With three metres and more to spare nobody is hit.
            int aman=0,uji=0;for(int coba=0;coba<4;coba++){var v=await Tunggu(o=>o.Need>1,14);if(v==null)break;var di=v.F+v.Arah*(v.Moncong+Max(3.2f,v.Speed*1.6f));if(!CanWalk(di))continue;uji++;float lajuAwal=v.Speed,jauhAwal=di.DistanceTo(v.F);pemainKebal=0;feet=di;int n0=llHitungTabrakPemain;await Tik(300);if(llHitungTabrakPemain==n0)aman++;else GD.Print($"LALIN_AWAS_KENA {v.Jenis} mulai v={lajuAwal:F2} jarak={jauhAwal:F1} kini={v.Kini} v={v.Speed:F2} putar={v.Putar:F1} mundur={v.Mundur:F1} dekat={string.Join(",",trafik.Where(o=>o.Active&&o.At.DistanceTo(feet)<3).Select(o=>$"{o.Jenis}/{o.Kini}/{o.Speed:F1}/p{o.Putar:F1}/m{o.Mundur:F1}"))}");}
            GD.Print($"LALIN_AWAS mengerem={aman}/{uji}");harus(uji>0&&aman==uji,"pengemudi tidak mengerem untuk pemain");}

        // --- a ride
        // Like a player: any spot within reach of the door will do, and an
        // angkot wedged against a wall is left for the next one.
        {Kendaraan? a=null;bool naik=false;int penumpang=0,dicoba=0;foreach(int stop in new[]{4,7,2,5,0,11}){Arrive(stop);llJedaInsiden=999;a=null;for(int i=0;i<40&&a==null;i++){await Tik(30);a=trafik.FirstOrDefault(v=>v.Jenis==Roda.Angkot&&v.Active&&v.Kini==Tahap.Jalan&&v.Putar<=0&&v.Mundur<=0&&v.At.DistanceTo(feet)<26&&CanWalk(NaikPintu(v)));}if(a==null)continue;
                dicoba++;penumpang=a.Bangku.Count(k=>k.F!=null);a.Tahan=12;
                for(int i=0;i<900&&!naik&&a.Active;i++){await Tik(1);if(a.Speed<.05f){a.Tahan=Max(a.Tahan,2);var p=NaikPintu(a);bool ada=false;foreach(float d in new[]{0f,-.5f,.6f,-1.1f,1.1f}){var q=p+a.Arah*d;if(!CanWalk(q))continue;ada=true;feet=q;if(naik=NaikDekat(out bool dekat)==a&&dekat&&NaikTombol()&&naikDi==a)break;}if(!ada)a.Tahan=0;}else if(a.Tahan<=0)a.Tahan=6;}
                if(naik)break;GD.Print($"LALIN_NAIK_GAGAL titik={stop} kini={a.Kini} v={a.Speed:F2} mundur={a.Mundur:F1} diam={a.Diam:F1}");}
            harus(a!=null,"tidak ada angkot");harus(dicoba<=2,"terlalu sering gagal naik angkot");
            harus(naik,"tidak bisa naik angkot");var dari=feet;float jalan=0;await Tik(60*25,()=>{jalan+=a!.Speed*dt;harus(naikDi==a,"terlempar dari angkot");});float selisih=feet.DistanceTo(a!.At);NaikTombol();bool turun=false;for(int i=0;i<60*40&&!turun;i++){await Tik(1);turun=naikDi==null;}
            GD.Print($"LALIN_NAIK penumpang={penumpang} tempuh={jalan:F1}m pindah={feet.DistanceTo(dari):F1}m turun={turun} naik_warga={llHitungNaik} turun_warga={llHitungTurunTamu}");harus(turun&&CanWalk(feet)&&selisih<1.5f,"tidak bisa turun dari angkot");harus(jalan>4,"angkot tidak berjalan");}
        // --- the public does the same
        {const int n0=0,t0=0;foreach(int stop in new[]{4,7,2,5}){if(llHitungNaik>n0&&llHitungTurunTamu>t0)break; // the whole run counts
            Arrive(stop);for(int k=0;k<150&&(llHitungNaik==n0||llHitungTurunTamu==t0);k++)LlLaju(1);}
            GD.Print($"LALIN_PENUMPANG naik={llHitungNaik-n0} turun={llHitungTurunTamu-t0}");harus(llHitungNaik>n0&&llHitungTurunTamu>t0,"penumpang tidak naik turun");}
    }
}
