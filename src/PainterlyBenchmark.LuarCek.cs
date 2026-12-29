using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.MathF;

namespace ArkaAndCitra;

// --cek-luar measures the street-front layer with the real update code;
// --gambar-luar [--bidik=0,1] takes close review plates of it.
public partial class PainterlyBenchmark
{
    private static void Yakin(bool ok,string what){if(!ok)throw new InvalidOperationException("LUAR: "+what);}
    private static float LkRegang(Cucian k){ // worst stretch along the weave
        float sx=k.L/LkX,sy=k.T/LkY,m=0;foreach(var (a,b,x,y,kaku) in LkIkat)if(kaku==1){float r=x*sx+y*sy;m=Max(m,k.Q[a].DistanceTo(k.Q[b])/r-1);}return m;
    }
    private void LuPergi(Vector2 p,Vector2 pandang){LeaveHouse();BrgBangun();feet=p;lastBlock=new(-500,-500);StreamKota();walker.Position=GroundAt(p,.08f);var d=p.DirectionTo(pandang);lookYaw=Atan2(-d.X,-d.Y);walker.Rotation=new(0,lookYaw+PI,0);BrgAlirkan(true);FsAlirkan(true);LuBersih();}
    private async void LuPeriksa(){
        try{
            // 1. Every stop is dressed, and the same house is dressed the same way twice.
            int tempel=0,ayun=0,kain=0;
            foreach(int s in Enumerable.Range(0,destinations.Count)){Arrive(s);LuBersih();tempel+=luSemua.Sum(r=>r.Tempelan.Count);ayun+=luSemua.Sum(r=>r.Ayun.Count);kain+=luSemua.Sum(r=>r.Jemuran.Sum(t=>t.Isi.Count));}
            GD.Print($"LUAR_ISI lokasi={destinations.Count} tempelan={tempel} ayunan={ayun} kain={kain} | {string.Join(" ",luHitung.OrderByDescending(p=>p.Value).Select(p=>p.Key.Replace(' ','_')+"="+p.Value))}");
            foreach(var perlu in new[]{"papan toko","papan gantung","papan menu","poster","kertas pengumuman","cat dinding","plat RT/RW","nomor rumah","lampu","lampu hias gang","umbul-umbul","teralis kotak","kawat jendela","kawat duri","pintu harmonika","lembar lepas","lembar terpaku","pijakan papan","pijakan pelat","pijakan triplek","pijakan ubin sisa","alas spanduk bekas","atap seng gang","atap terpal gang","atap spanduk bekas","cucian","baju di gantungan","tiang bertempel","reklame atap"})
                Yakin(luHitung.GetValueOrDefault(perlu)>0,$"tidak ada {perlu} di {destinations.Count} lokasi");
            Arrive(4);LuBersih();string Sidik(Persil h){DropHouse(h);h.Detail=true;RaiseHouse(h);return string.Join(";",luSemua.Where(r=>h.Shell!.IsAncestorOf(r.Akar)||r.Akar==h.Shell).SelectMany(r=>r.Tempelan.Select(t=>$"{t.Id},{t.Cetak},{t.A}").Concat(r.Ayun.Select(g=>$"{g.Nama}{g.Poros.Position}"))));}
            int sama=0;foreach(var h in around.Where(h=>h.Detail&&h.Shell!=null).Take(25).ToArray()){Yakin(Sidik(h)==Sidik(h),$"rumah {h.Key} berubah saat dibangun ulang");sama++;}
            LuBersih();foreach(var r in luSemua)foreach(var t in r.Tempelan)Yakin(cetakPeta.ContainsKey(t.Cetak),"cetakan hilang");

            // 2. Pendulum: small swings must keep the textbook period and die out.
            cekSepi=true;luUji=true;luAnginUji=0;foreach(var n in neighbours)n.Actor.Visible=false;foreach(var v in trafik){v.Active=false;v.Root.Visible=false;}HidupReset();
            var wadah=Group("UjiAyun",walker.Position+new Vector3(0,2.9f,0));var uji=new LuRumah(wadah);
            var g=LuAyun(uji,wadah,new(0,0,0),0,2,.40f,"uji",Bunyi.Kayu);g.Jari=.02f;g.Z=.20f;int silang=0;float mulai=0,akhir=0,lama=g.Z,puncak=0;
            for(int i=0;i<1200;i++){LuAyunLangkah(g,1/120f);if(lama>0&&g.Z<=0){silang++;if(silang==1)mulai=i/120f;akhir=i/120f;}lama=g.Z;if(i>900)puncak=Max(puncak,Abs(g.Z));if(silang==5)break;}
            float periode=(akhir-mulai)/4,teori=Tau*Sqrt(.40f/9.81f);GD.Print($"LUAR_AYUN periode={periode:F3}s teori={teori:F3}s sisa={puncak:F3}rad");Yakin(silang==5&&Abs(periode/teori-1)<.06f,"periode bandul meleset");

            // 3. A lamp: switch, memory after leaving, and a bottle thrown at it.
            LuLampu(uji,wadah,new(1.2f,0,0),0,-4242,.2f);var lampu=uji.Ayun[^1];bool semula=lampu.Nyala;LuSakelar(lampu);Yakin(lampu.Nyala!=semula&&luLampu[-4242].nyala==lampu.Nyala,"sakelar lampu");
            LuLampu(uji,wadah,new(1.2f,0,0),0,-4242,.2f);Yakin(uji.Ayun[^1].Nyala!=semula,"lampu lupa keadaannya");uji.Ayun.Remove(lampu);lampu=uji.Ayun[^1];
            var botol=new Benda(Brg.BotolPlastik,0,new(Basis.Identity,lampu.Pusat+new Vector3(0,-.1f,1.1f)),0){Sementara=true};BrgHidupkan(botol,false);botol.Badan!.LinearVelocity=new(0,1.0f,-7);luSemua.Add(uji);await Tik(40);
            GD.Print($"LUAR_LAMPU pecah={lampu.Pecah} ayun={Abs(lampu.X)+Abs(lampu.Z):F2}rad");Yakin(lampu.Pecah&&luLampu[-4242].pecah,"bohlam kena lempar tidak pecah");if(!botol.Hilang)BrgHapus(botol);

            // 4. Washing: does not stretch, moves with wind, yields to a body, can be taken down.
            async Task<(float gerak,float regang,float ms)> Angin(Cucian k,float s,int n){luAnginUji=s;float jalan=0,r=0;for(int i=0;i<60;i++)LkLangkah(k,1/60f);long t0=System.Diagnostics.Stopwatch.GetTimestamp();for(int i=0;i<n;i++){luJam+=1/60f;var p=k.Q[LkN-5];LkLangkah(k,1/60f);jalan+=k.Q[LkN-5].DistanceTo(p);r=Max(r,LkRegang(k));}float ms=(float)System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds/n;await Tik(1);return(jalan,r,ms);}
            string melar="";float regang=0,diam=0,berkibar=0,biaya=0;int macam=0;
            foreach(var p in LuPakaian){var c=cetakPeta["kain."+p.Id];var at=walker.Position+new Vector3(3,2.6f,3);var k=new Cucian{P=p,Id=-9000-macam,A=at,B=at+Vector3.Right*p.L,L=p.L,T=p.L*c.H/c.W,Seed=.3f,Pegang=p.Jepit.Select(_=>true).ToArray()};LkAwal(k);
                var a=await Angin(k,0,120);var b=await Angin(k,1.1f,240);if(Max(a.regang,b.regang)>regang){regang=Max(a.regang,b.regang);melar=$"{p.Id}({a.regang:P0},{b.regang:P0})";}diam+=a.gerak/2;berkibar+=b.gerak/4;biaya+=b.ms;macam++;Yakin(k.Q.All(v=>v.IsFinite()),$"{p.Nama} meledak");}
            GD.Print($"LUAR_KAIN jenis={macam} regang_maks={regang:P1} di={melar} gerak_tanpa_angin={diam/macam*100:F1}cm/s gerak_berangin={berkibar/macam*100:F1}cm/s biaya={biaya/macam:F3}ms/kain");
            Yakin(regang<.08f,"kain melar");Yakin(berkibar>diam*3&&berkibar/macam>.05f,"kain tidak menanggapi angin");
            {luAnginUji=0;var p=LuPakaian[0];var at=walker.Position+new Vector3(.4f,1.75f,.0f);var k=new Cucian{P=p,Id=-9999,A=at,B=at+Vector3.Right*p.L,L=p.L,T=.6f,Seed=.3f,Pegang=[true,true]};LkAwal(k);
                luTubuh.Clear();var badan=new Vector3(k.Pusat.X,walker.Position.Y,k.Pusat.Z);luTubuh.Add((badan,Vector3.Zero));for(int i=0;i<60;i++)LkLangkah(k,1/60f);
                int tembus=k.Q.Count(v=>v.Y-badan.Y<1.45f&&new Vector2(v.X-badan.X,v.Z-badan.Z).Length()<.235f);luTubuh.Clear();
                LkPakai(k);for(int i=0;i<60;i++)LkLangkah(k,1/60f);float satu=k.Pusat.Y;LkPakai(k);for(int i=0;i<150;i++)LkLangkah(k,1/60f);float tanah=k.Q.Max(v=>v.Y)-k.Lantai;int jatuh=k.Jatuh;LkPakai(k);
                GD.Print($"LUAR_JEMUR menembus_badan={tembus} titik jatuh={jatuh} tebal_di_tanah={tanah*100:F1}cm digantung_lagi={k.Jatuh==0}");Yakin(tembus==0,"kain menembus orang");Yakin(jatuh==2&&tanah<.25f&&k.Jatuh==0,"kain tidak bisa diturunkan dan dijemur lagi");luJemur.Remove(-9999);}

            // 5. Tearing a poster: three pulls take it off; the pieces glide down and stay.
            LuBersih();var t1=luSemua.SelectMany(r=>r.Tempelan).Where(t=>t.Usia<.4f&&t.Pusat.DistanceTo(walker.Position)<30).OrderBy(t=>t.Pusat.DistanceSquaredTo(walker.Position)).First();
            {var keluar=(t1.B-t1.A).Cross(t1.D-t1.A).Normalized();var dekat=t1.Pusat+keluar*.8f;LuPergi(new(dekat.X,dekat.Z),new(t1.Pusat.X,t1.Pusat.Z));await Tik(3);}
            var t2=luSemua.SelectMany(r=>r.Tempelan).First(t=>t.Id==t1.Id);luAnginUji=0;int n0=luSerpih.Count;LuSobek(t2);LuSobek(t2);LuSobek(t2);int potong=luSerpih.Count-n0;
            float cepat=0;int langkah=0;var baru=luSerpih.TakeLast(potong).ToArray();var y0=baru.Average(s=>s.P.Y);while(baru.Any(s=>s.Terbang)&&langkah<900){foreach(var s in baru)if(s.Terbang){LuSerpihLangkah(s,1/60f);if(s.Umur>.4f)cepat=Max(cepat,-s.V.Y);}langkah++;}
            GD.Print($"LUAR_SOBEK potongan={potong} mendarat={langkah/60f:F1}s dari={y0-GroundAt(feet).Y:F2}m laju_turun_maks={cepat:F2}m/s jatuh_bebas={Sqrt(2*9.81f*(y0-GroundAt(feet).Y)):F2}m/s ingat={luSobek[t2.Id]}");
            Yakin(potong==14&&luSobek[t2.Id]>=1&&baru.All(s=>!s.Terbang&&Abs(s.P.Y-BrgPijak(new(s.P.X,s.P.Z)))<.02f),"serpihan tidak mendarat");Yakin(cepat<3.5f&&langkah>25,"kertas jatuh seperti batu");

            // 6. Aim and keys reach the same objects a player sees.
            SetFirstPerson(true);var sasaran=new Dictionary<string,int>();
            foreach(var r in luSemua.ToArray())foreach(var q in r.Ayun.Where(q=>q.Lampu>0).Take(1)){if(sasaran.GetValueOrDefault("lampu")>5)break;var o=q.Pusat+q.Asal.Z*.7f;feet=new(o.X,o.Z);walker.Position=GroundAt(feet,.08f);camera.Position=o+Vector3.Down*.75f;camera.LookAt(q.Pusat);var l=LuIncar();sasaran["dicoba"]=sasaran.GetValueOrDefault("dicoba")+1;if(l==(object)q)sasaran["lampu"]=sasaran.GetValueOrDefault("lampu")+1;}
            GD.Print($"LUAR_BIDIK {string.Join(" ",sasaran.Select(p=>p.Key+"="+p.Value))}");Yakin(sasaran.GetValueOrDefault("lampu")>0,"lampu tidak bisa dibidik");

            // 7. Cost of a normal frame in a busy lane.
            luUji=false;wadah.QueueFree();cekSepi=false;Arrive(4);luMs=0;luMsN=0;await Tik(180);
            GD.Print($"LUAR_BIAYA {luMs/Math.Max(1,luMsN):F2}ms/bingkai kain_aktif={luKain.Count} serpihan={luDekat.Count+luSerpih.Count} bunyi={luBunyiJumlah}");
            GD.Print($"LUAR PASS rumah_tetap={sama}");GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }

    // ---- close plates --------------------------------------------------------
    private bool luPotret;private int luKe;
    private void LuPotretLangkah(){
        var picks=potretPilih??Enumerable.Range(0,10).ToArray();int shot=picks[luKe];
        if(frames++==0){
            SetFirstPerson(true);(string apa,int stop,float jauh,float miring,float tinggi)[] plan=[
                ("poster",4,1.9f,.35f,1.45f),("jemur",5,2.6f,.5f,1.6f),("lampu",1,1.7f,.6f,1.75f),("lembar lepas",7,2.0f,.5f,1.5f),("papan gantung",3,3.4f,.9f,1.7f),
                ("kanopi",5,3.2f,1.1f,1.6f),("reklame",0,13f,.7f,2.2f),("hanger",6,1.7f,.4f,1.5f),("papan menu",2,1.8f,.5f,1.5f),("teralis",8,2.2f,.5f,1.6f)];
            var p=plan[shot];Vector3 pusat=default,n=default;
            for(int coba=0;coba<destinations.Count;coba++){Arrive((p.stop+coba)%destinations.Count);LuBersih();if(Cari())break;}
            bool Cari(){
                float d(Vector3 v)=>v.DistanceTo(walker.Position);
                bool Bebas(Vector3 c,Vector3 k){var q=c+k*p.jauh;return CanWalk(new(q.X,q.Z))||p.jauh>5;}
                if(p.apa=="poster"){var r=luSemua.Where(r=>r.Tempelan.Count>3&&d(r.Tempelan[0].Pusat)<24).OrderByDescending(r=>r.Tempelan.Count(t=>t.Usia<.5f)).ToArray();foreach(var x in r){var t=x.Tempelan[x.Tempelan.Count/2];n=(t.B-t.A).Cross(t.D-t.A).Normalized();pusat=t.Pusat;if(Bebas(pusat,n))return true;}return false;}
                if(p.apa is "jemur" or "hanger"){foreach(var t in luSemua.SelectMany(r=>r.Jemuran).Where(t=>(p.apa=="hanger")==(t.Isi[0].TembokN!=Vector3.Zero)&&t.Isi.Count>=(p.apa=="hanger"?1:2)&&t.Tengah.Y-walker.Position.Y<4.2f).OrderBy(t=>d(t.Tengah))){pusat=t.Isi[t.Isi.Count/2].Pusat;n=p.apa=="hanger"?t.Isi[0].TembokN:(t.B-t.A).Cross(Vector3.Up).Normalized();foreach(var m in new[]{n,-n})if(Bebas(pusat,m)){n=m;return true;}}return false;}
                if(p.apa is "kanopi" or "reklame" or "teralis"){foreach(var h in around.Where(h=>h.Detail||p.apa=="reklame").OrderBy(h=>h.Door.DistanceTo(feet))){n=new(h.Out.X,0,h.Out.Y);pusat=GroundAt(h.Door,p.apa=="reklame"?h.Tingkat*3f+2:p.apa=="teralis"?1.5f:2.6f);
                    if(p.apa=="teralis"){if(h.Use!=0||h.Width<3.3f||!LuMilik(h.V[0],h.V[1])||Acak(h.Key,1221)>.66f)continue;pusat+=new Vector3(h.Out.Y,0,-h.Out.X)*0;}
                    if(p.apa=="reklame"&&(!LuPunyaReklame(h)||h.RoadWidth<3.6f||h.Teras))continue;if(p.apa=="kanopi"&&!(h.Use==0&&h.Selasar==0&&h.RoadWidth is >1.25f and <3.4f&&h.Width>1.9f&&Acak(h.Key,1260)<.24f&&TkDekat(h.Door+h.Out*h.RoadWidth*.5f,1.1f)==0))continue;p.jauh=p.apa=="teralis"?p.jauh:h.RoadWidth*(p.apa=="kanopi"?.5f:.7f);if(p.apa=="reklame"){var e=pusat+n*p.jauh+n.Cross(Vector3.Up).Normalized()*9.5f;if(!CanWalk(new(e.X,e.Z)))continue;}return true;}return false;}
                foreach(var g in luSemua.SelectMany(r=>r.Ayun).Where(g=>g.Nama==p.apa).OrderBy(g=>d(g.Pusat))){pusat=g.Pusat;n=g.Asal.Z;if(Bebas(pusat,n))return true;}return false;
            }
            if(n==default){GD.PrintErr($"tanpa {p.apa}");Lanjut();return;}
            var sisi=n.Cross(Vector3.Up).Normalized();var mata=pusat+(n+sisi*p.miring).Normalized()*p.jauh;if(p.apa is "kanopi" or "reklame")mata=pusat+n*p.jauh+sisi*(p.apa=="kanopi"?3.4f:9.5f);var kaki=new Vector2(mata.X,mata.Z);
            LuPergi(kaki,new(pusat.X,pusat.Z));foreach(var q in neighbours)q.Actor.Visible=false;StreetCrowd(0);
            var bidik=p.apa=="kanopi"?pusat+n*p.jauh:pusat;
            potretKamera=()=>{foreach(var q in neighbours)if(new Vector2(q.Actor.Position.X-kaki.X,q.Actor.Position.Z-kaki.Y).Length()<2.2f)q.Actor.Visible=false;foreach(var v in trafik)if(v.At.DistanceTo(kaki)<4){v.Active=false;v.Root.Visible=false;}foreach(var o in pemain)if(o.At.DistanceTo(kaki)<1.6f)o.Tubuh.Visible=false;
                guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;camera.Fov=60;camera.Position=GroundAt(kaki,p.tinggi);camera.LookAt(bidik);};
        }
        potretKamera?.Invoke();if(frames<8)return;
        using(var img=GetViewport().GetTexture().GetImage())img.SaveJpg(ReviewFile($"luar-{shot:00}.jpg"),.94f);Lanjut();
        void Lanjut(){frames=0;if(++luKe==picks.Length){luPotret=false;GetTree().Quit();}}
    }
}
