using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// How the machines move. The front axle is the steered point of a kinematic
// bicycle: it rolls along heading + steer, the rear axle rolls along heading,
// so nothing slides sideways and nothing turns on the spot unless it is lifted
// by hand. Throttle and brake have limits and take a moment to build up.
public partial class PainterlyBenchmark
{
    private readonly record struct Mesin(float Massa,float Gas,float Rem,float RemMaks,float Kunci,float Putar);
    // Mass with crew (kg), pull and comfortable / hardest braking (m/s2), full
    // lock (rad) and how fast the bars or the wheel come round (rad/s).
    private static Mesin LlMesin(Roda j)=>j switch{
        Roda.Sepeda=>new(82,.9f,1.9f,3.6f,.72f,2.6f),Roda.Gerobak=>new(150,.55f,1.2f,2.4f,.9f,1.6f),Roda.Becak=>new(215,.6f,1.5f,2.8f,.80f,1.5f),
        Roda.Angkot=>new(1210,1.35f,2.4f,6.8f,.59f,.95f),Roda.Pikap=>new(1180,1.3f,2.4f,6.6f,.59f,.95f),Roda.Minibus=>new(1240,1.5f,2.5f,7f,.66f,.95f),_=>new(225,2.1f,2.7f,6.2f,.70f,2.4f)};
    private sealed partial class Kendaraan{
        public Mesin M;public float Akses,Buntut=.34f,Mundur,JedaMundur,Tahan,Oleng;public int Gigi=1,Potong,Cuts;public bool Angkat,Rem,Nyasar;public float Lm,Tengah,Gores;public float Ganti,Tempuh,LamaPutar;public int Sein;
        public Vector2 Ekor=>R-Arah*(Buntut-Setengah); // centre of the last body disc
    }
    private int llHitungMundur,llHitungSenggolBenda,llHitungTabrakBenda,llHitungTabrakPemain;private float llTekukMaks,llSelipMaks,llAksesMaks,llRemMaks;

    private static void LlPedal(Kendaraan v,float acc,float dt){
        acc=Mathf.Clamp(acc,-v.M.RemMaks,v.M.Gas);
        // Easing on is slow, a stamp on the brake is not.
        v.Akses=Mathf.MoveToward(v.Akses,acc,dt*(acc<-v.M.Rem*1.3f?45:acc<v.Akses?11:4.5f));
        float lama=v.Speed;v.Speed=Max(0,v.Speed+v.Akses*dt);if(v.Speed<.035f&&acc<=.02f)v.Speed=0;if(v.Speed==0&&v.Akses<0)v.Akses=0;
        v.Rem=v.Speed<lama-.35f*dt||v.Speed==0;
    }
    // One roll of ds metres (negative: backwards) at the steer now held.
    private static void LlGulirke(Kendaraan v,float ds,float setir,out Vector2 F,out Vector2 R,out float hadap){
        float n=4,h=v.Heading;F=v.F;for(int i=0;i<n;i++){h+=Sin(setir)*ds/n*.5f/v.Panjang;F+=new Vector2(Sin(h+setir),Cos(h+setir))*(ds/n);h+=Sin(setir)*ds/n*.5f/v.Panjang;}
        hadap=h;R=F-new Vector2(Sin(h),Cos(h))*v.Panjang;
    }
    private void LlGerakkan(Kendaraan v,Vector2 F,Vector2 R,float hadap,float ds,float dt){
        if(dt>0&&v.Kini==Tahap.Jalan&&!v.Angkat){ // what the check reads: sideways slip of the rear axle
            var geser=(R-v.R).Dot(v.Arah.Orthogonal());llSelipMaks=Max(llSelipMaks,Abs(geser)-Abs(ds)*Abs(Mathf.AngleDifference(v.Heading,hadap)));llTekukMaks=Max(llTekukMaks,Abs(v.Setir)-v.M.Kunci);}
        v.F=F;v.R=R;v.At=(F+R)*.5f;v.Heading=Mathf.Wrap(hadap,-PI,PI);v.Maju+=ds;LlSegarkan(v);
    }
    private static void LlPutarSetir(Kendaraan v,float ke,float dt)=>v.Setir=Mathf.MoveToward(v.Setir,Mathf.Clamp(ke,-v.M.Kunci,v.M.Kunci),v.M.Putar*dt);
    private void LlMiringkan(Kendaraan v,float dt){
        float samping=v.Speed*v.Speed*Tan(v.Setir)/v.Panjang/9.81f,ke=v.RodaDua?Mathf.Clamp(samping,-.32f,.32f):0;
        v.Oleng=Mathf.MoveToward(v.Oleng,0,dt*.35f);v.Roll=Mathf.Lerp(v.Roll,ke+v.Oleng*Sin(idleTime*17),Min(1,dt*6));
    }
    // Corners of a body against walls and fixed goods; a pose is refused only
    // when it presses further in than the one now held.
    private bool LlDinding(Kendaraan v,Vector2 F,Vector2 R,float ds){
        var u=R.DirectionTo(F);var o=u.Orthogonal();float w=v.Setengah-(v.Mobil?.16f:.12f),depan=v.Moncong-.18f,belakang=v.Buntut-.18f;
        var u0=v.Arah;var o0=u0.Orthogonal();
        foreach(int s in new[]{-1,1})for(int k=0;k<2;k++){
            bool muka=k==0;if(muka!=ds>0&&!v.Mobil)continue;
            var q=muka?F+u*depan+o*(s*w):R-u*belakang+o*(s*w);if(CanWalkBebas(q))continue;
            var q0=muka?v.F+u0*depan+o0*(s*w):v.R-u0*belakang+o0*(s*w);if(!CanWalkBebas(q0)&&CanWalkBebas(q0+(q0-q)*4)==false)continue;return true;}
        return false;
    }
    private bool LlBolehPose(Kendaraan v,Vector2 F,Vector2 R,float ds,out Rintang kena,out bool dinding){dinding=false;if(LlBentur(v,F,R,out kena))return false;dinding=LlDinding(v,F,R,ds);return !dinding;}

    // Sideways direction of the lane at d, turning gradually through a bend.
    private Vector2 LlNormal(Kendaraan v,float d){
        var a=junctions[v.From].Point;var b=junctions[v.To].Point;float len=a.DistanceTo(b);var o=a.DirectionTo(b).Orthogonal();float r=Min(1.3f,len*.5f);
        if(d<r&&v.Dari>=0&&v.Dari!=v.To)o=o.Lerp(junctions[v.Dari].Point.DirectionTo(a).Orthogonal(),.5f-.5f*Max(0,d)/r);
        int next=v.Sisa.Count>0?v.Sisa[0]:-1;if(d>len-r&&next>=0&&next!=v.From)o=o.Lerp(b.DirectionTo(junctions[next].Point).Orthogonal(),.5f*Mathf.Clamp((d-len+r)/r,0,1));
        return o;
    }
    // Distance and offset from where the front axle really is.
    private void LlUkurJalur(Kendaraan v,bool pindah=true){
        for(int hop=0;hop<4;hop++){
            var a=junctions[v.From].Point;var b=junctions[v.To].Point;var u=a.DirectionTo(b);float len=a.DistanceTo(b);var e=v.F-a;float d=e.Dot(u);
            for(int i=0;i<2;i++){var o=LlNormal(v,d);float s=e.Dot(u.Orthogonal())/Max(.35f,o.Dot(u.Orthogonal()));d=e.Dot(u)-s*o.Dot(u);v.S=s;}
            v.Distance=d;if(!pindah||d<len||v.Sisa.Count==0||v.Sisa[0]==v.From)break;
            v.Dari=v.From;v.From=v.To;v.To=v.Sisa[0];v.Sisa.RemoveAt(0);
        }
        v.S=Mathf.Clamp(v.S,-6,6);
    }
    // Aim the front wheels at a point of the lane a little way ahead.
    private float LlBidik(Kendaraan v,float ke,float jauh){
        float d=v.Distance+jauh,s=Mathf.MoveToward(v.S,ke,jauh*(v.Mobil?.42f:.55f));
        var arah=v.F.DirectionTo(LlTitik(v,d,s,out _));return Mathf.AngleDifference(v.Heading,Atan2(arah.X,arah.Y));
    }
    private static float LlPandang(Kendaraan v)=>v.Mobil?1.55f+.40f*v.Speed:v.Kecil?.62f+.32f*v.Speed:.85f+.35f*v.Speed;

    // ---- reversing ----------------------------------------------------------
    // Rear axle back along the lane line: heading is asked to lean against the offset.
    private bool LlUndur(Kendaraan v,float laju,float dt,float? setir=null){
        v.Lm=Mathf.MoveToward(v.Lm,laju,dt*1.1f);v.Speed=0;v.Rem=false;float ds=-v.Lm*dt;
        if(setir is {} st)LlPutarSetir(v,st,dt);
        else{var a=junctions[v.From].Point;var u=a.DirectionTo(junctions[v.To].Point);float y=(v.R-a).Dot(u.Orthogonal()),mau=Atan2(u.X,u.Y),lat=Mathf.Clamp(v.S,-LlTepi(v,v.From,v.To),LlTepi(v,v.From,v.To));
            float psi=Mathf.AngleDifference(mau,v.Heading),target=Mathf.Clamp((y-lat)*.55f,-.45f,.45f);LlPutarSetir(v,Atan((psi-target)*1.6f*v.Panjang),dt);}
        LlGulirke(v,ds,v.Setir,out var F,out var R,out var h);
        if(!LlBolehPose(v,F,R,ds,out _,out _)){v.Lm=0;return false;}
        LlGerakkan(v,F,R,h,ds,dt);LlUkurJalur(v,false);return true;
    }

    // ---- turning round ------------------------------------------------------
    private void LlMulaiBalik(Kendaraan v,string sebab){
        // A lane narrower than the car is long leaves no way round: reverse out of it.
        if(v.Mobil&&sebab!="mundur"&&LebarRuas(v.From,v.To)<4.7f){LlCatat("mundur-keluar");v.Diam=0;v.Nyasar=true;v.Mundur=99;v.Lm=0;return;}
        LlCatat("putar-"+sebab);v.Diam=0;v.Putar=PI;v.Gigi=1;v.Ganti=0;v.Cuts=0;v.Tempuh=0;v.LamaPutar=0;v.Angkat=false;v.Mundur=0;llHitungPutar++;
        // Swing towards the wider side: away from the edge one is keeping to.
        v.Putaran=v.S>=0?-1:1;var u=junctions[v.From].Point.DirectionTo(junctions[v.To].Point);if(v.Arah.Orthogonal().Dot(u.Orthogonal())<0)v.Putaran=-v.Putaran;
    }
    private float LlLuarJalan(Vector2 p){float off=9;foreach(var (a,b,w) in KAV2StreetEdges(p))off=Min(off,Geometry2D.GetClosestPointToSegment(p,a,b).DistanceTo(p)-w*.5f);return off;}
    private void LlBalik(Kendaraan v,float dt){
        if(dt<=0)return;v.LamaPutar+=dt;
        var u=junctions[v.To].Point.DirectionTo(junctions[v.From].Point);float sisa=Mathf.AngleDifference(v.Heading,Atan2(u.X,u.Y));
        // Keep to the chosen hand until the last quarter.
        float arah=Abs(sisa)<1.2f&&!v.Angkat||Abs(sisa)<.6f?(sisa<0?-1:1):v.Putaran;v.Putar=Max(.01f,arah*sisa<0?2*PI-Abs(sisa):Abs(sisa));
        if(Abs(sisa)<(v.Mobil?.42f:.36f)&&v.Gigi>0||Abs(sisa)<.10f){LlSelesaiBalik(v);return;}
        if(v.Angkat){LlAngkatPutar(v,arah,sisa,dt);return;}
        if(v.Ganti>0){ // stopped between gears: the wheels are wound over first
            v.Ganti-=dt;v.Speed=0;v.Rem=true;LlPutarSetir(v,arah*v.Gigi*v.M.Kunci,dt);return;}
        LlPutarSetir(v,arah*v.Gigi*v.M.Kunci,dt);
        float laju=v.Mobil?.85f:v.Kecil?.95f:.7f;v.Speed=Mathf.MoveToward(v.Speed,laju,dt*1.2f);v.Rem=false;
        float ds=v.Gigi*v.Speed*dt;LlGulirke(v,ds,v.Setir,out var F,out var R,out var h);
        bool boleh=LlBolehPose(v,F,R,ds,out var k,out _);
        // Open ground beside the lane is somebody's yard: change gear at its edge.
        if(boleh){float luar=LlLuarJalan((F+R)*.5f);if(luar>.15f&&luar>LlLuarJalan(v.At)+1e-4f)boleh=false;}
        // Room to spare matters for the next cut, so no gear is held for ever.
        if(boleh&&v.Tempuh<(v.Gigi>0?6:v.Panjang*1.15f)){v.Tempuh+=Abs(ds);LlGerakkan(v,F,R,h,ds,dt);LlMiringkan(v,dt);v.Diam=Max(0,v.Diam-dt*.3f);return;}
        v.Speed=0;v.Rem=true;
        if(!boleh&&k.Orang){ // somebody stands there: ask, and wait
            v.Diam+=dt;if(k.N is {} n){if(v.Diam>.5f)LlMinggir(n,v);LlSenggol(n,v);}if(v.Diam>1.2f)LlTin(v,k.Main?"Permisi, mau putar balik!":null);if(v.Diam<(k.Main?9:3))return;}
        else if(!boleh&&k.K is {} o){v.Diam+=dt;LlBeriRuang(o,v);if(v.Diam<(o.Speed>.1f||o.Lm>.1f?5:2))return;}
        if(v.Tempuh<.12f)v.Cuts+=2;v.Cuts++;v.Gigi=-v.Gigi;v.Ganti=v.Mobil?.7f:.35f;v.Tempuh=0;v.Diam=0;
        if(v.Cuts>(v.Mobil?10:v.Kecil?5:7)||v.LamaPutar>45){
            LlCatat("putar-buntu"+(v.Mobil?"M":""));
            if(!v.Mobil){v.Angkat=true;v.Waktu=0;}
            else if(v.At.DistanceTo(feet)>9&&!LlTampakV(v))LlMatikan(v);
            else{v.Nyasar=true;v.Cuts=0;v.LamaPutar=0;v.Putar=0;v.Mundur=99;} // too tight: back out the way it came
        }
    }
    // Riders who cannot turn in a gang lift or drag the machine round by hand.
    private void LlAngkatPutar(Kendaraan v,float arah,float sisa,float dt){
        float laju=(v.Jenis==Roda.Gerobak?.9f:v.Kecil?1.25f:.8f)*Min(1,v.Waktu*1.6f)*Min(1,.25f+Abs(sisa)),w=arah*laju*dt;v.Speed=0;v.Waktu+=dt;LlPutarSetir(v,arah*.5f,dt);
        // A handcart swings about its own axle, the others about the rear wheel's footprint.
        float zp=v.Jenis==Roda.Gerobak?.10f:(v.Zf+v.Zr)*.5f;var poros=v.R+v.Arah*(zp-v.Zr);poros=poros.MoveToward(Geometry2D.GetClosestPointToSegment(poros,junctions[v.From].Point,junctions[v.To].Point),.35f*dt);
        float h=v.Heading+w;var u=new Vector2(Sin(h),Cos(h));var R=poros-u*(zp-v.Zr);var F=R+u*v.Panjang;
        if(LlBentur(v,F,R,out var k)){v.Diam+=dt;if(k.N!=null){LlSenggol(k.N,v);if(v.Diam>.8f)LlMinggir(k.N,v);}if(k.K is {} o&&!k.Orang){LlBeriRuang(o,v);if(v.Diam>4){v.Putaran=-v.Putaran;v.Diam=0;if(v.At.DistanceTo(feet)>9&&!LlTampakV(v))LlMatikan(v);}return;}
            if(v.Diam<(k.Main?30:3))return;}
        v.Diam=Max(0,v.Diam-dt);v.F=F;v.R=R;v.At=(F+R)*.5f;v.Heading=Mathf.Wrap(h,-PI,PI);v.Maju=Abs(w)*v.Panjang*.4f;v.Roll=Mathf.Lerp(v.Roll,0,Min(1,dt*5));LlSegarkan(v);
    }
    // Whoever stands in the swing of a turning machine rolls back a little.
    private static void LlBeriRuang(Kendaraan o,Kendaraan v){if(o.Kini==Tahap.Jalan&&o.Putar<=0&&o.Mundur<=0&&o.JedaMundur<=0&&o.Speed<.3f&&o.Arah.Dot(v.At-o.At)>0){o.Mundur=o.Mobil?1.4f:1.0f;o.Potong=0;o.Lm=0;}}
    private void LlSelesaiBalik(Kendaraan v){
        v.Putar=0;v.Diam=0;v.JedaPutar=14;v.Angkat=false;v.Speed*=.6f;(v.From,v.To)=(v.To,v.From);v.Dari=-1;v.Sisa.Clear();if(v.Tuju?.Slot is {} q&&q.Isi==v)q.Isi=null;
        LlUkurJalur(v,false);LlRencana(v);
    }

    // ---- contact ------------------------------------------------------------
    // Loose goods give way according to their mass: the machine loses the
    // momentum they gain, and what is brittle or hollow does not survive it.
    private bool LlRingan(Kendaraan v,Benda b)=>(brgData[b.Jenis].Massa+b.Muatan)<v.M.Massa*(v.Mobil?.035f:.030f);
    private bool LlTabrakBenda(Kendaraan v,Benda b){
        float m=brgData[b.Jenis].Massa+b.Muatan,M=v.M.Massa,laju=v.Speed;var u=v.Arah;
        // Coulomb: pushing on takes more grip than a light machine has.
        bool sanggup=.55f*m<.30f*M;if(!sanggup||laju<.02f&&v.Diam<.3f){if(laju>.6f){v.Oleng=.05f;LlDentum(v,b,laju);b.Badan?.ApplyCentralImpulse(new Vector3(u.X,.1f,u.Y)*M*laju*.25f);}v.Speed=0;v.Akses=0;return false;}
        if(b.Badan is {} badan){
            var arah=new Vector2(b.Di.X-v.F.X,b.Di.Y-v.F.Y).Normalized();arah=(arah+u*1.4f).Normalized();float kena=badan.LinearVelocity.Dot(new(arah.X,0,arah.Y)),beda=laju*1.15f-kena;
            if(beda>.05f){badan.Sleeping=false;badan.CollisionMask|=FsKendaraan;badan.ApplyImpulse(new Vector3(arah.X,.16f,arah.Y)*Min(m*beda,m*4.5f),Vector3.Up*brgData[b.Jenis].Tinggi*.3f);v.Speed=Max(.25f,laju-m*beda/(M+m)*1.2f);
                if(beda>.8f){llHitungTabrakBenda++;LlDentum(v,b,beda);if(v.RodaDua)v.Oleng=Max(v.Oleng,Min(.12f,m/M*beda*.8f));
                    if(beda>1.7f&&LlRapuh(b)&&!b.Hilang)LlHancurkan(b,new Vector3(u.X,0,u.Y)*laju);}}
            else v.Speed=Max(0,v.Speed-.55f*9.81f*m/M*.016f);
        }
        llHitungSenggolBenda++;return true;
    }
    private void LlDentum(Kendaraan v,Benda b,float beda){if(v.At.DistanceSquaredTo(feet)<26*26)BrgBunyi(b,b.T.Origin,Min(4,1+beda));}
    private static bool LlRapuh(Benda b)=>brgData[b.Jenis].Pecah||b.Jenis is Brg.Kardus or Brg.KursiPlastik or Brg.BangkuPlastik or Brg.MejaPlastik or Brg.KursiKayu or Brg.RakKayu or Brg.KratBotol or Brg.Keranjang or Brg.TongSampah or Brg.KantongSampah or Brg.Ember;
    // Boxes burst into flaps, timber into boards, sacks and bins spill.
    private void LlHancurkan(Benda b,Vector3 v){
        if(b.Badan==null||b==pegang||b.Pemakai!=null)return;if(brgData[b.Jenis].Pecah){b.Laju=v;BrgPecahkan(b);return;}
        var at=b.T.Origin+Vector3.Up*.15f;var petak=b.Petak;int lantai=b.Lantai;brgPecahJumlah++;
        Brg[] isi=b.Jenis switch{Brg.KursiKayu=>[Brg.Papan,Brg.Papan],Brg.RakKayu=>[Brg.Papan,Brg.Papan,Brg.Balok],Brg.KratBotol=>[Brg.PecahanKaca,Brg.BotolKaca,Brg.PecahanKaca,Brg.BotolKaca],
            Brg.Kardus=>[Brg.Koran,Brg.Bungkus,Brg.Koran],Brg.TongSampah or Brg.KantongSampah=>[Brg.Bungkus,Brg.BotolPlastik,Brg.Kaleng,Brg.KulitPisang],_=>[]};
        if(b.Jenis is Brg.Kardus or Brg.KursiKayu or Brg.RakKayu or Brg.KantongSampah)BrgHapus(b); // plastic only tumbles, bins roll on
        for(int i=0;i<isi.Length;i++){float a=i*Tau/isi.Length+.4f;var bit=new Benda(isi[i],i,new(new Basis(Vector3.Up,a),at+new Vector3(Cos(a),.1f,Sin(a))*.14f),lantai){Sementara=true,Petak=petak};petak?.Isi.Add(bit);BrgHidupkan(bit,false);bit.Badan!.LinearVelocity=v*.5f+new Vector3(Cos(a),1.0f,Sin(a))*.9f;bit.Laju=bit.Badan.LinearVelocity;}
    }

    // ---- the player in the way ----------------------------------------------
    private Vector2 pemainDorong;private float pemainJatuh,pemainKebal,pemainGoyang;
    private bool LlTabrakPemain(Kendaraan v){
        if(pemainKebal>0||naikDi!=null||Indoors||EpTahan)return false;float laju=v.Speed,M=v.M.Massa;if(laju<.7f)return false;
        // One-dimensional impact with a 62 kg walker, then friction stops the slide.
        var arah=(v.Arah*1.5f+(feet-v.F).Normalized()).Normalized();float ke=Min(4.6f,(1+.15f)*M/(M+62)*laju);pemainDorong=arah*ke;pemainKebal=3.5f;pemainGoyang=Min(1,.35f+laju*.16f);
        if(laju>2.2f)pemainJatuh=1;v.Speed*=(M-.15f*62)/(M+62);v.Akses=-v.M.RemMaks;v.Diam=0;v.Tahan=Max(v.Tahan,laju>2.2f?3.2f:1.2f);if(v.RodaDua)v.Oleng=.12f;
        llHitungTabrakPemain++;LlBunyi(v);LlUcap(v.Awak[0].F,laju>2.2f?Pilih(["Astaga! Nggak apa-apa, Dek?","Waduh! Sakit nggak?","Ya ampun, maaf, maaf!"],v.Trip,91):Pilih(["Eh, awas dong!","Hati-hati, Dek!","Jangan di tengah jalan!"],v.Trip,92),2.8f);
        foreach(var n in neighbours)if(n.Actor.Visible&&LlDi(n).DistanceSquaredTo(feet)<20&&n.Lompat<=0&&n.Kendali==null){LlUcap(n.Actor,"Eh, ketabrak!",1.6f);break;}
        return true;
    }
    // Slide, tumble, get up. The eye drops and rolls; nothing worse follows.
    private void LlPemainLangkah(float dt){
        pemainKebal=Max(0,pemainKebal-dt);pemainGoyang=Mathf.MoveToward(pemainGoyang,0,dt*.7f);if(pemainJatuh>0)pemainJatuh=Max(0,pemainJatuh-dt/1.9f);
        if(pemainDorong==Vector2.Zero)return;var s=pemainDorong*dt;if(!StrideKota(s)&&!StrideKota(new(s.X,0)))StrideKota(new(0,s.Y));StreamKota();
        pemainDorong=pemainDorong.MoveToward(Vector2.Zero,(pemainJatuh>0?.45f:.65f)*9.81f*dt);
    }
    private bool PemainTerganggu=>pemainDorong!=Vector2.Zero||pemainJatuh>.12f;
    private void LlKamera(){
        if(naikDi!=null){if(firstPerson)NaikKamera();return;}if(pemainJatuh<=0&&pemainGoyang<=0||!firstPerson)return;float u=1-pemainJatuh,turun=pemainJatuh>0?Halus(0,.16f,u)*(1-Halus(.55f,1,u)):0;
        camera.Position+=Vector3.Down*(1.02f*turun);camera.Rotation+=new Vector3(.22f*turun+.05f*pemainGoyang*Sin(idleTime*31),.03f*pemainGoyang*Sin(idleTime*23),.62f*turun+.06f*pemainGoyang*Sin(idleTime*19));
    }
}
