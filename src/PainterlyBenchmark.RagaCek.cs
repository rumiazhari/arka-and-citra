using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.MathF;
namespace ArkaAndCitra;

// --cek-raga: Arka as a body. Outlines are compared with a point-by-point
// overlay, machines are driven past at a hand's breadth and into him at three
// speeds, he walks through a crowd without ever sharing its space, and going
// indoors changes nothing of what stands outside.
public partial class PainterlyBenchmark
{
    private async void RagaPeriksa(){
        static void Harus(bool ok,string apa){if(!ok)throw new InvalidOperationException("RAGA: "+apa);}
        try{
            const float dt=1/60f;for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);SetPhysicsProcess(false);
            async Task Tik(int n,Action? tiap=null){for(int i=0;i<n;i++){KotaStep(dt);tiap?.Invoke();await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}}
            var f=(Figure)walker;Harus(firstPerson,"permainan tidak dimulai dari mata Arka");

            // --- outlines: every verdict against a 4 mm grid of points
            {var acak=new Random(5);float U(float a,float b)=>a+(b-a)*(float)acak.NextDouble();int salahKena=0,salahLuput=0,kena=0;const int kali=600;
                bool Isi(in Garis g,Vector2 p){var d=p-g.P;float a=Abs(d.Dot(g.U)),b=Abs(d.Dot(g.U.Orthogonal()));if(g.Lonjong)return a*a/(g.A*g.A)+b*b/(g.B*g.B)<=1;float x=Max(0,a-g.A+g.Bulat),y=Max(0,b-g.B+g.Bulat);return a<=g.A&&b<=g.B&&x*x+y*y<=g.Bulat*g.Bulat;}
                for(int k=0;k<kali;k++){var orang=new Garis(Vector2.Zero,Vector2.FromAngle(U(0,Tau)),.19f,.11f,true);
                    var lain=k%2==0?new Garis(Vector2.FromAngle(U(0,Tau))*U(.1f,.45f),Vector2.FromAngle(U(0,Tau)),.20f,.12f,true):new Garis(Vector2.FromAngle(U(0,Tau))*U(.3f,1.3f),Vector2.FromAngle(U(0,Tau)),.95f,.26f,false,.12f);
                    float g=RagaCelah(orang,lain,out _);bool ada=false;for(float x=-.2f;x<=.2f&&!ada;x+=.004f)for(float y=-.2f;y<=.2f&&!ada;y+=.004f){var p=new Vector2(x,y);ada=Isi(orang,p)&&Isi(lain,p);}
                    if(ada)kena++;if(g<-.006f&&!ada)salahKena++;if(g>.004f&&ada)salahLuput++;}
                GD.Print($"RAGA_GARIS uji={kali} bersentuhan={kena} salah_kena={salahKena} salah_luput={salahLuput}");Harus(kena>100&&salahKena==0&&salahLuput==0,"garis badan tidak tepat");}

            // --- pace, posture and eye on an open street
            Arrive(4);cekSepi=true;await Tik(5);float mataMaks=0;
            void Mata(){var leher=f.Leher();var q=camera.GlobalPosition-leher;mataMaks=Max(mataMaks,q.Length());}
            var ruas=nearbyStreets.Select(q=>(a:junctions[q.from].Point,b:junctions[q.to].Point)).Where(q=>q.a.DistanceTo(feet)<50&&q.a.DistanceTo(q.b)>5.5f).OrderBy(q=>q.a.DistanceTo(feet)).ToArray();float laju=0;
            foreach(var (a,b) in ruas.Take(14)){
                CekPindah(a.Lerp(b,.1f),0);var u=a.DirectionTo(b);if(!CanWalk(feet))continue;lookYaw=Atan2(-u.X,-u.Y);cekArah=u;var di=feet;await Tik(180,Mata);cekArah=null;laju=Max(laju,feet.DistanceTo(di)/3);if(laju>1.1f)break;}
            var tampak=walker.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().Where(m=>m.Name=="Shirt"||m.Name=="LegsAndShoes").ToArray();
            float pesat=neighbours.Max(n=>.86f+.084f*6);GD.Print($"RAGA_JALAN arka={laju:F2} m/s warga_tercepat={pesat:F2} mata_ke_leher_maks={mataMaks*100:F0}cm badan={tampak.Length}");
            Harus(laju>1.0f&&laju<=pesat+.01f,"Arka tidak berjalan setara warga");Harus(mataMaks<.30f,"mata lepas dari kepala");
            Harus(tampak.Length==2&&tampak.All(m=>m.CastShadow!=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly&&m.IsVisibleInTree()),"badan Arka tidak terlihat");
            cekSepi=false;

            // --- a machine driven past, then into him
            foreach(var jenis in new[]{Roda.Bebek,Roda.Angkot}){
                foreach(int stop in new[]{4,7,2,5}){Arrive(stop);llJedaInsiden=999;await Tik(30);if(trafik.Any(v=>v.Jenis==jenis&&v.Active))break;}
                var v=trafik.First(v=>v.Jenis==jenis&&v.Active);var F0=v.F;var R0=v.R;v.Kini=Tahap.Jalan;var u=v.Arah;var o=u.Orthogonal();
                // Slide his outline sideways until the measured gap is two centimetres.
                float Celah(Vector2 p){feet=p;float best=9;for(float s=0;s<6;s+=.05f)best=Min(best,RagaCelahRoda(v,F0+u*s,R0+u*s,RagaSaya(feet),out _));return best;}
                float lo=0,hi=2.5f;for(int i=0;i<30;i++){float m=(lo+hi)/2;if(Celah(F0+u*2.5f+o*m)<.02f)lo=m;else hi=m;}
                bool Lewat(float geser){feet=F0+u*2.5f+o*(hi+geser);for(float s=0;s<6;s+=.05f){v.F=F0+u*s;v.R=R0+u*s;v.At=(v.F+v.R)*.5f;if(RagaKena(v,v.F+u*.05f,v.R+u*.05f))return true;}return false;}
                bool luput=!Lewat(0),serempet=Lewat(-.04f);GD.Print($"RAGA_CELAH {jenis} jarak_samping={hi:F2}m lewat_2cm_kena={!luput} masuk_2cm_kena={serempet}");Harus(luput,"nyaris dihitung kena");Harus(serempet,"serempetan tidak terasa");
                foreach(float kecepatan in new[]{1.0f,2.6f,4.8f}){
                    pemainKebal=pemainJatuh=0;pemainDorong=ragaV=Vector2.Zero;v.F=F0;v.R=R0;v.At=(F0+R0)*.5f;v.Speed=kecepatan;float g=1;for(float s=.2f;s<3&&g>-.01f;s+=0){float x=s;feet=F0+u*(3-x);g=RagaCelahRoda(v,v.F,v.R,RagaSaya(feet),out _);s+=.01f;}
                    int a0=ragaSenggol,b0=ragaRebah,c0=ragaLempar;bool kena=LlTabrakPemain(v);string akibat=ragaLempar>c0?"terlempar":ragaRebah>b0?"jatuh":ragaSenggol>a0?"terhuyung":"-";
                    GD.Print($"RAGA_TABRAK {jenis} {kecepatan:F1} m/s dv={ragaBenturAkhir:F2} m/s {akibat} (batas {RagaGoyah:F2}/{RagaRebahBatas:F2}/{RagaLemparBatas:F2})");
                    Harus(kena&&akibat==(kecepatan<1.5f?"terhuyung":kecepatan<3?"jatuh":"terlempar"),$"akibat {jenis} {kecepatan} = {akibat}");
                    pemainJatuh=0;pemainDorong=Vector2.Zero;}
                LlMatikan(v);
            }
            // Down and up again, with the eye on the neck all the way.
            {Arrive(4);await Tik(10);pemainJatuh=0;RagaPukul(Vector2.Right*2.4f);float rendah=9;mataMaks=0;string saat="";int n=0;while(PemainTerganggu&&n++<400){await Tik(1,()=>{rendah=Min(rendah,camera.Position.Y-WalkingPoint().Y);float m0=mataMaks;if(n>12)Mata();if(mataMaks>m0)saat=$"t={(1-pemainJatuh)*ragaLama:F2} {camera.Position-f.Leher():F2}";});}
                await Tik(60);float tinggi=camera.Position.Y-WalkingPoint().Y;GD.Print($"RAGA_JATUH mata_terendah={rendah:F2}m bangun={n/60f:F1}s mata_akhir={tinggi:F2}m mata_ke_leher={mataMaks*100:F0}cm {saat}");Harus(rendah<.45f&&tinggi>1.2f&&n<260&&mataMaks<.45f,"jatuh atau bangun tidak utuh");}

            // --- the crowd: walk head on into people, never into their space
            {float dalam=0;string siapa="";int bertemu=0;ragaSenggol=0;foreach(int stop in new[]{4,0,7}){Arrive(stop);llJedaInsiden=999;await Tik(20);
                for(int k=0;k<14;k++){
                    var p=neighbours.Where(n=>n.Actor.Visible&&!n.Stationary&&n.Kendali==null&&n.Laju.Length()>.6f&&LlDi(n).DistanceTo(feet) is >1.5f and <26).OrderBy(n=>LlDi(n).DistanceTo(feet)).Skip(k%4).FirstOrDefault();if(p==null){await Tik(20);continue;}
                    var q=LlDi(p)+p.Laju.Normalized()*1.3f;if(!CanWalk(q)||LlAdaKendaraan(q,.5f)!=null||RagaCek0(q))continue;feet=q;pemainJatuh=0;pemainDorong=Vector2.Zero;bertemu++;
                    for(int i=0;i<110;i++){var d=feet.DirectionTo(LlDi(p));cekArah=i<70?d:null;lookYaw=Atan2(-d.X,-d.Y);var sebelum=feet;await Tik(1);
                        foreach(var x in RagaDekat()){float g=RagaCelah(RagaSaya(feet),RagaOrang(x.F,x.At,x.Yaw),out _);if(x.N!=null&&g<dalam&&ragaDesak<2.4f){dalam=g;siapa=$"{x.F.Name} diam={x.N.Stationary} kendali={x.N.Kendali?.GetType().Name}";}}}
                    cekArah=null;}}
                GD.Print($"RAGA_ORANG bertemu={bertemu} senggol={ragaSenggol} jatuh={ragaRebah} tembus_maks={-dalam*100:F1}cm {siapa}");Harus(bertemu>=12&&ragaSenggol>=3,"tidak pernah bersenggolan");Harus(dalam>-.10f,"Arka menembus orang "+siapa);}

            // --- through a door and back: the street stays as it is
            {Arrive(4);llJedaInsiden=999;await Tik(60);var h=around.Where(x=>x.Entry!=null&&x.Door.DistanceTo(feet)<30&&x.RoadWidth>1.5f&&CanWalk(x.Door+x.Out*.5f)).OrderBy(x=>x.Door.DistanceTo(feet)).First();
                CekPindah(h.Door+h.Out*.55f,0);lookYaw=Atan2(h.Out.X,h.Out.Y);await Tik(30);UseLeaf();await Tik(70);Harus(visitPlan?.Home==h,"pintu tidak terbuka");
                var ada=new HashSet<Node3D>();HashSet<Node3D> Luar(){var s=new HashSet<Node3D>();foreach(var n in neighbours)if(n.Actor.Visible)s.Add(n.Actor);foreach(var p in pemain)if(p.Tubuh.Visible)s.Add(p.Tubuh);foreach(var v in trafik)if(v.Active&&v.Root.Visible)s.Add(v.Root);foreach(var w in tkWarga)if(w.Actor.Visible)s.Add(w.Actor);foreach(var x in around)if(x.Shell is {Visible:true} c)s.Add(c);foreach(var g in llKantongRupa.Values)if(g.Visible)s.Add(g);return s;}
                int hilang=0,muncul=0,jumlah=0;string contoh="";
                foreach(bool masuk in new[]{true,false}){bool dulu=Indoors;cekArah=masuk?-h.Out:h.Out;ada=Luar();for(int i=0;i<150;i++){await Tik(1);var kini=Luar();if(Indoors!=dulu){dulu=Indoors;jumlah=kini.Count;foreach(var x in ada)if(!kini.Contains(x)){hilang++;contoh+=x.Name+" ";}foreach(var x in kini)if(!ada.Contains(x)){muncul++;contoh+=x.Name+" ";}}ada=kini;}
                    cekArah=null;Harus(Indoors==masuk,masuk?"tidak masuk rumah":"tidak keluar rumah");
                    if(masuk){float gerak=0;var di=trafik.Where(v=>v.Active).ToDictionary(v=>v,v=>v.At);await Tik(120);foreach(var (v,p) in di)if(v.Active)gerak+=v.At.DistanceTo(p);Harus(gerak>2,"lalu lintas berhenti saat Arka di dalam");}}
                GD.Print($"RAGA_AMBANG rumah={h.Key} luar={jumlah} hilang={hilang} muncul={muncul} {contoh}");Harus(jumlah>20&&hilang<=1&&muncul<=1,"bagian luar berubah saat melewati pintu");}
            GD.Print("RAGA PASS");GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    private bool RagaCek0(Vector2 q)=>neighbours.Any(n=>n.Actor.Visible&&LlDi(n).DistanceSquaredTo(q)<.5f)||pemain.Any(p=>p.Tubuh.Visible&&p.At.DistanceSquaredTo(q)<.5f);
}
