using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using ArkaAndCitra.Population;
using static System.MathF;
namespace ArkaAndCitra;

// --cek-huni[=minutes]: watch every body for as long as the player strolls and
// stops. Nobody may appear, vanish or jump in plain view; nobody passes a
// front door that is not open; people settle on real furniture; and each
// household always adds up to its line in the register.
public partial class PainterlyBenchmark
{
    private async void HuniCek(float menit){
        try{
            for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            SetPhysicsProcess(false);if(!firstPerson)SetFirstPerson(true);
            Arrive(1);var salah=new Dictionary<string,int>();var contoh=new List<string>();int serah=0;
            void Salah(string jenis,string apa){salah[jenis]=salah.GetValueOrDefault(jenis)+1;if(salah[jenis]<=4)contoh.Add($"{jenis}: {apa}");}
            var lalu=new Dictionary<Figure,(Vector3 P,bool Ada,string Siapa,bool Dalam)>();var kini=new Dictionary<Figure,(Vector3 P,bool Ada,string Siapa,bool Dalam)>();
            var mulai=feet;int dari=Enumerable.Range(0,junctions.Count).MinBy(i=>junctions[i].Point.DistanceSquaredTo(feet)),ke=junctions[dari].Next[0];float s=0;var acak=new Random(11);
            const float dt=1/30f;int total=(int)(menit*60/dt),maksRumah=0;var laku=new HashSet<string>();float tungguBuka=0;
            for(int n=0;n<total;n++){
                // Stroll thirty seconds, stand and look for sixty.
                bool jalan=n/30%90<30&&n>900;var tadi=feet; 
                if(jalan){s+=1.5f*dt;while(s>=junctions[dari].Point.DistanceTo(junctions[ke].Point)){s-=junctions[dari].Point.DistanceTo(junctions[ke].Point);var next=junctions[ke].Next.Where(j=>j!=dari&&LebarRuas(ke,j)>1.2f).ToArray();int l=dari;dari=ke;ke=next.Length==0?l:next[acak.Next(next.Length)];}
                    feet=junctions[dari].Point.MoveToward(junctions[ke].Point,s);StreamKota();var u=junctions[dari].Point.DirectionTo(junctions[ke].Point);lookYaw=Atan2(-u.X,-u.Y);}
                else if(hunian.Where(x=>x.H.Buka>.5f).MinBy(x=>x.H.Door.DistanceTo(feet)) is {} dekat){var u=feet.DirectionTo(dekat.H.Door);lookYaw=Mathf.LerpAngle(lookYaw,Atan2(-u.X,-u.Y),.03f);}
                KotaStep(dt);if(n%3==0)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                kini.Clear(); // riders are only judged within 44 m: farther off they are left out behind the glass
                void Catat(Figure f,string siapa,bool dalam=false){if(IsInstanceValid(f)&&!f.IsQueuedForDeletion())kini[f]=(f.GlobalPosition,f.IsVisibleInTree(),siapa,dalam);}
                foreach(var x in neighbours)Catat(x.Actor,x.Sementara?"tetangga":$"pejalan{(x.Stationary?" diam":"")}{(x.Kendali!=null?" dipinjam":"")}");foreach(var x in pemain)Catat(x.Tubuh,"kegiatan "+x.Peran);
                foreach(var v in trafik)if(v.Active){foreach(var a in v.Awak)Catat(a.F,$"awak {v.Jenis} {v.Kini} {v.Tuju?.Apa} {a.I}/{a.Langkah}");foreach(var k in v.Bangku)if(k.F is {} duduk&&v.At.DistanceTo(feet)<44)Catat(duduk,$"penumpang {v.Jenis} gerak {k.Gerak}",v.At.DistanceTo(feet)>42);}foreach(var x in tkWarga)Catat(x.Actor,"selasar");
                foreach(var l in lintas){Catat(l.K.F,"lintas");serah++;float d=(l.K.At-l.U.H.Door).Dot(l.U.H.Out);if(Abs(d)<.28f&&l.K.At.DistanceTo(l.U.H.Door)<.6f&&l.U.H.Buka<.8f)Salah("tembus pintu",$"{l.U.H.Key} buka={l.U.H.Buka:F2} {(l.Masuk?"pulang":"pergi")} tahap {l.Tahap} d={d:F2} lewat={l.U.Lewat} t={n*dt:F1}");}
                maksRumah=Math.Max(maksRumah,hunian.Count(u=>u.Tahap>=4));if(hunian.Any(u=>u.H.Buka>.9f))tungguBuka+=dt;
                foreach(var u in hunian){if(u.Plan is not {} p||u.Tahap<4)continue;
                    foreach(var w in p.Warga){if(w.Tubuh is {} b&&!w.Pergi)Catat(b,"warga "+w.Laku,true);
                        if(w.Pergi||w.Tubuh==null)continue;if(wargaTerikat.Contains((u.H.Key,w.Benih)))Salah("warga ganda",$"{u.H.Key}/{w.Benih}");
                        if(!Geometry2D.IsPointInPolygon(w.At,u.H.V))Salah("di luar dinding",$"{u.H.Key} {w.Laku} tahap {w.Tahap} {w.At-u.H.Door}");
                        if(w.Tahap==0){laku.Add(w.Laku);if(w.Laku!="wc"&&w.Alas is {} a&&a.Local(w.Di).Abs() is var q&&(q.X>a.W/2+.75f||q.Y>a.L/2+.75f))Salah("jauh dari perabot",$"{w.Laku} {a.Kind} {q}");}}
                    if(u.H.Use==0&&p.Warga.Count!=u.H.People)Salah("jumlah keluarga",$"{u.H.Key} {p.Warga.Count}/{u.H.People}");}
                // The first stroll starts at the nearest corner: that one jump is the watcher's own.
                bool pindah=feet.DistanceTo(tadi)>.5f;
                if(n>30&&!pindah)foreach(var (f,a) in kini){
                    var at=new Vector2(a.P.X,a.P.Z);
                    if(!lalu.TryGetValue(f,out var b)||!b.Ada){if(a.Ada&&!a.Dalam&&!b.Dalam&&Tampak(at))Salah("muncul",$"{a.Siapa} jarak {at.DistanceTo(feet):F1} t={n*dt:F0}");continue;}
                    if(!a.Ada){if(!a.Dalam&&!b.Dalam&&Tampak(at))Salah("hilang",$"{b.Siapa}->{a.Siapa} jarak {at.DistanceTo(feet):F1} t={n*dt:F0}");continue;}
                    if(new Vector2(a.P.X-b.P.X,a.P.Z-b.P.Z).Length()>(a.Siapa.StartsWith("awak")?.75f:.45f)&&Tampak(at)&&Tampak(new(b.P.X,b.P.Z)))Salah("melompat",$"{b.Siapa}->{a.Siapa} {a.P.DistanceTo(b.P):F2} m jarak {at.DistanceTo(feet):F1} t={n*dt:F0}");
                }
                if(n>30&&!pindah)foreach(var (f,b) in lalu)if(b.Ada&&!b.Dalam&&!kini.ContainsKey(f)&&Tampak(new(b.P.X,b.P.Z)))Salah("hilang",$"{b.Siapa} (dilepas) jarak {new Vector2(b.P.X,b.P.Z).DistanceTo(feet):F1} t={n*dt:F0}");
                (lalu,kini)=(kini,lalu);
            }
            int terdaftar=parcels.Where(h=>h.Use==0).Sum(h=>h.People),luar=0;foreach(var h in parcels)if(h.Use==0&&h.People>0){var k=DnKeluarga(h);if(k.Count!=h.People)Salah("daftar",$"{h.Key}");DnPergi(h,k);luar+=k.Count(p=>p.Laku=="keluar");}
            GD.Print($"HUNI warga={terdaftar} sengaja_keluar={luar} terlihat_di_jalan={wargaTerikat.Count} rumah_terbuka_maks={maksRumah} pindah_kegiatan={huniPindah} pintu_dalam={huniPintuDalam} keluar={huniKeluar} pulang={huniPulang} terbuka={tungguBuka:F0}s laku={string.Join(",",laku.Order())}");
            foreach(var c in contoh)GD.Print("HUNI_CONTOH "+c);
            bool cukup=maksRumah>=2&&huniPindah>=6*menit&&huniKeluar+huniPulang>=menit&&luar>=wargaTerikat.Count;
            bool lulus=salah.Count==0&&cukup;GD.Print($"HUNI {(lulus?"PASS":"FAIL")} {string.Join(" ",salah.Select(x=>$"{x.Key}={x.Value}"))}{(cukup?"":" kurang kegiatan")}");GetTree().Quit(lulus?0:1);
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
