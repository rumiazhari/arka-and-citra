using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// What follows a contact. The impact speed decides how far the person is
// carried and how bad it is; people then stop, gather, argue, help, or carry
// the injured away. Nothing graphic: a death is a covered stretcher and
// bowed heads. Also the quarrel over a motorbike left in the way.
public partial class PainterlyBenchmark
{
    private enum Akibat{Ribut,Tolong,Gotong,Wafat}
    private sealed class Insiden(Kendaraan v,Passer korban,float laju,Vector2 arah,Akibat a){
        public readonly Kendaraan V=v;public readonly Passer Korban=korban;public readonly float Laju=laju;public readonly Vector2 Arah=arah;public readonly Akibat Akibat=a;
        public int Tahap,Kata;public float T,Total,Geser=laju*.85f,Rebah;public bool Telungkup;public readonly List<(Passer P,Vector2 Di)> Warga=new();public Node3D? Tandu,Kain;public List<Vector2> Jalur=new();public float Jauh,Tunggu;public bool Diusung=>Tahap is 4 or 5&&Tandu is {Visible:true};public Vector2 Pusat;
    }
    private sealed class Protes(Kendaraan v,Passer p,bool dorong){public readonly Kendaraan V=v;public readonly Passer P=p;public bool Dorong=dorong;public int Tahap;public float T,Total,Ke;public Vector2 Sisi;}
    private readonly List<Insiden> llInsiden=new();private readonly List<Protes> llProtes=new();
    private readonly int[] llHitungAkibat=new int[4];private int llHitungProtes,llHitungDorong,llHitungPanggil;private float llLajuTabrakMaks;private Akibat? llPaksa;

    // Logistic risk against impact speed, after Rosen & Sander (2009); the
    // slope is that of adult pedestrians, speed in km/h.
    private static float LlRisiko(float mps)=>1/(1+Exp(6.9f-.090f*3.6f*mps));
    private bool LlTabrak(Kendaraan v,Passer n){
        if(llInsiden.Count>0||llJedaInsiden>0&&v.Buta!=n||n.Kendali!=null||n.Station!=null||v.Jenis==Roda.Gerobak||n.Actor.Person.Age is >0 and <17||v.Awak[0].F.Person.Age is >0 and <17)return false;
        float r=(float)rng.NextDouble(),laju=v.Speed;var a=r<LlRisiko(laju)?Akibat.Wafat:rng.NextDouble()<Mathf.Clamp((laju-2.1f)*.16f,0,.45f)?Akibat.Gotong:laju<2.1f||rng.Next(2)==0?Akibat.Ribut:Akibat.Tolong;
        if(llPaksa is {} p)a=p;
        if(v.Tuju?.Slot?.Isi==v)v.Tuju.Slot.Isi=null;
        var x=new Insiden(v,n,laju,v.Arah,a);LlPinjam(n,x);var k=n.Kaki!;x.Telungkup=new Vector2(Sin(k.Yaw),Cos(k.Yaw)).Dot(v.Arah)>0;
        v.Kini=Tahap.Celaka;v.Waktu=0;v.Lalai=0;v.Buta=null;v.Tuju=null;v.Sisa.Clear();if(v.RodaDua&&laju>2.4f&&Acak(llHitungAkibat.Sum(),83)<.6f)v.Jatuh=true;
        llInsiden.Add(x);llHitungAkibat[(int)a]++;llLajuTabrakMaks=Max(llLajuTabrakMaks,laju);LlUcap(n.Actor,"ADUH!",1.4f,1.3f);LlBunyi(v);
        foreach(var p2 in pemain)if(p2.Tubuh.Visible&&p2.At.DistanceSquaredTo(k.At)<49)p2.Kaget(n.Actor.Position);
        return true;
    }
    // Tip the whole body about the heels; u=1 flat on the ground, head along d.
    private void LlBaring(Kaki k,Vector2 d,float u,bool telungkup,float tinggi=0){
        k.Yaw=telungkup?Atan2(d.X,d.Y):Atan2(-d.X,-d.Y);float s=telungkup?1:-1;
        k.F.Transform=new(new Basis(Vector3.Up,k.Yaw)*new Basis(Vector3.Right,s*u*1.52f),new(k.At.X,BrgAlas(k.At,0)+.115f*u+tinggi,k.At.Y));
    }
    private void LlBangkit(Kaki k,Vector2 d,float u,bool telungkup){ // roll up over the knees
        if(u<.5f){k.F.Meringkuk(idleTime);LlBaring(k,d,1-Halus(0,.5f,u),telungkup);}
        else{LlTaruhOrang(k);k.F.Berdiri(1-Halus(.5f,1,u),.30f*(1-Halus(.6f,1,u)),idleTime);}
    }
    private static readonly string[] kataPengemudi=["Lha, situ yang nyelonong!","Saya udah klakson, Pak!","Remnya blong, sumpah!","Jalan sempit begini!"],kataKorban=["Matanya di mana, Bang?!","Jangan ngebut di gang!","Kaki saya nih, lihat!","Tanggung jawab dong!"];
    private void LlKumpul(Insiden x,int n){
        var pusat=x.Pusat;var tempat=new List<Vector2>();
        for(int c=0;c<n;c++){
            var p=LlAjak(pusat,12,x);if(p==null)break;var at=p.Kaki!.At;Vector2? best=null;float nilai=1e9f;
            foreach(float r in new[]{1.45f,1.8f,2.2f,2.7f})for(int i=0;i<16;i++){var q=pusat+Vector2.FromAngle(i*Tau/16)*r;
                if(tempat.Any(o=>o.DistanceSquaredTo(q)<.42f)||LlAdaKendaraan(q)!=null||q.DistanceSquaredTo(x.V.Awak[0].K.At)<.4f)continue;float b=q.DistanceTo(at)*.4f+r;if(b<nilai&&CanWalkBebas(q)&&LlTembus(q,pusat)){nilai=b;best=q;}}
            if(best is not {} di){LlLepas(p);continue;}tempat.Add(di);x.Warga.Add((p,di));
        }
    }
    private void LlPenonton(Insiden x,float dt,int dari,bool tunduk){
        for(int i=dari;i<x.Warga.Count;i++){
            var (p,di)=x.Warga[i];if(p.Kendali!=x||!p.Actor.Visible)continue;var k=p.Kaki!;if(k.At.DistanceSquaredTo(di)>.02f&&!LlPergi(k,di,dt,1.7f))continue;
            LlHadap(k,x.Pusat,dt);p.Actor.Rasa(tunduk?Mood.Grieving:x.Akibat==Akibat.Ribut?Mood.Anxious:Mood.Frightened);if(tunduk){p.Actor.Menunduk(idleTime+i);for(int h=0;h<2;h++)p.Actor.Raih(h,LlMuka(p.Actor,.17f,(h*2-1)*.03f,.50f),1);continue;}
            var lihat=GroundAt(x.Pusat,x.Akibat==Akibat.Ribut?1.4f:.3f);if((i+(int)(x.Total*.35f))%3==0){LlBicara(k,idleTime*1.2f+i,lihat);}else{p.Actor.Berdiri(0,.06f+.05f*Sin(idleTime*.7f+i),idleTime+i);p.Actor.Lihat(lihat,.8f);if(i%2==0&&x.Akibat>=Akibat.Gotong)p.Actor.Raih(0,p.Actor.Mulut()+p.Actor.GlobalBasis.Z*.05f,1);}
        }
    }
    private void LlInsidenLangkah(float dt){
        for(int n=llInsiden.Count-1;n>=0;n--){
            var x=llInsiden[n];var v=x.V;var kp=x.Korban;x.T+=dt;x.Total+=dt;
            if(!v.Active||kp.Kendali!=x||x.Total>95||x.Pusat!=default&&x.Pusat.DistanceTo(feet)>44){LlTutup(x);continue;}
            var k=kp.Kaki!;var f=k.F;var sopir=v.Awak[0];var s=sopir.K;var d=x.Arah;void Lanjut(){x.Tahap++;x.T=0;}
            // 0: carried along by the blow, friction stops the slide: s = v0^2 / 2 mu g.
            if(x.Tahap==0){
                x.Geser=Max(0,x.Geser-.55f*9.81f*dt);var q=k.At+d*x.Geser*dt;if(CanWalkLuar(q))k.At=q;x.Rebah=Halus(0,.55f,x.T);
                f.Terkapar(idleTime,x.Rebah);f.Rasa(Mood.Frightened);if(x.Rebah<.7f)f.Terkejut(1-x.Rebah);LlBaring(k,d,x.Rebah,x.Telungkup,.18f*Sin(PI*x.Rebah));
                if(x.T>.9f&&v.Speed<=0){x.Pusat=k.At+d*f.Tinggi*.45f;Lanjut();LlUcap(sopir.F,x.Akibat==Akibat.Ribut?"Waduh!":"Astaghfirullah!",1.8f);LlKumpul(x,x.Akibat switch{Akibat.Ribut=>4,Akibat.Tolong=>3,_=>6});}
                continue;
            }
            bool digotong=x.Akibat>=Akibat.Gotong;
            if(x.Tahap<3||digotong&&x.Tahap<6){f.Terkapar(idleTime,x.Akibat==Akibat.Wafat?0:1);f.Rasa(Mood.Exhausted);LlBaring(k,d,1,x.Telungkup);}
            if(!(digotong&&x.Tahap>=4))LlPenonton(x,dt,digotong||x.Akibat==Akibat.Ribut&&x.Tahap>=3?x.Akibat==Akibat.Ribut?1:2:0,false);
            var samping=k.At+d*f.Tinggi*(digotong?.55f:.30f)+d.Orthogonal()*(((s.At-k.At).Dot(d.Orthogonal())>=0?1:-1)*.62f);
            if(v.Awak.Length>1&&v.Awak[1] is {Ada:true} tamu){if(LlTurunkan(v,tamu,dt)){LlHadap(tamu.K,x.Pusat,dt);tamu.F.Berdiri(0,.05f,idleTime);tamu.F.Lihat(GroundAt(x.Pusat,.6f),.7f);}else if(tamu.U<1)goto awakSelesai;}
            awakSelesai:
            switch(x.Tahap){
                case 1:if(x.T>.35f&&LlTurunkan(v,sopir,dt,1.1f)&&(v.Awak.Length<2||!v.Awak[1].Ada||v.Awak[1].Darat))Lanjut();break;
                case 2:if(LlPergi(s,samping,dt,1.9f)||x.T>6){Lanjut();if(x.Akibat!=Akibat.Ribut)LlUcap(sopir.F,x.Akibat==Akibat.Tolong?"Maaf, Pak… bisa berdiri?":"Tolong! Tolong, ada yang luka!",2.6f);}break;
                case 3 when x.Akibat==Akibat.Ribut:{
                    float u=x.T/1.7f;var ds=(s.At-k.At).Normalized();if(ds==Vector2.Zero)ds=d.Orthogonal();
                    if(u<1){LlBangkit(k,d,u,x.Telungkup);LlHadap(s,k.At,dt);s.F.Berdiri(0,.10f,idleTime);break;}
                    x.Pusat=(k.At+s.At)*.5f;float jarak=k.At.DistanceTo(s.At);var mau=k.At+ds*1.02f;if(Abs(jarak-1.02f)>.09f&&x.T<6)LlPergi(s,mau,dt,.8f);
                    int giliran=(int)((x.T-1.7f)/2.0f);bool korban=giliran%2==0;
                    if(x.Kata<=giliran&&giliran<4){x.Kata=giliran+1;var kata=korban?kataKorban:kataPengemudi;LlUcap(korban?f:s.F,kata[(giliran/2+v.Trip+llHitungAkibat[0])%kata.Length],2.0f);}
                    LlHadap(k,s.At,dt);LlHadap(s,k.At,dt);
                    // A neighbour steps between them with both palms up.
                    if(x.Warga.Count>0&&x.T>5.2f){var (w,_)=x.Warga[0];if(w.Kendali==x&&w.Actor.Visible){var kw=w.Kaki!;var o=ds.Orthogonal();if((kw.At-x.Pusat).Dot(o)<0)o=-o;if(LlPergi(kw,x.Pusat+o*.66f,dt,1.6f)||x.T>9){LlHadap(kw,x.Pusat,dt);w.Actor.Berdiri(0,.05f,idleTime);for(int i=0;i<2;i++)w.Actor.Raih(i,LlMuka(w.Actor,.36f,(i*2-1)*.27f,.69f+.02f*Sin(idleTime*5+i)),1);if(x.Kata==4){x.Kata=5;LlUcap(w.Actor,"Udah, udah! Malu dilihat orang.",2.8f);}}}}
                    else if(x.Warga.Count>0){var (w,di)=x.Warga[0];if(w.Kendali==x&&w.Actor.Visible&&(w.Kaki!.At.DistanceSquaredTo(di)<.02f||LlPergi(w.Kaki,di,dt,1.7f))){LlHadap(w.Kaki,x.Pusat,dt);w.Actor.Berdiri(0,.06f,idleTime);}}
                    if(x.T<11){LlMarah(k,idleTime,s.F.Mulut(),korban&&giliran<4);LlMarah(s,idleTime+2,f.Mulut(),!korban&&giliran<4);}
                    else{ // settled with a handshake
                        var temu=(f.Bahu(0)+s.F.Bahu(0))*.5f-Vector3.Up*(.30f+.025f*Sin(idleTime*9));float g=Halus(11,11.7f,x.T);if(x.Kata==5||x.Kata==4){x.Kata=6;LlUcap(s.F,"Iya, maaf ya, Pak.",2);}
                        k.F.Berdiri(0,.08f,idleTime);s.F.Berdiri(0,.12f,idleTime);f.Lihat(s.F.Mulut(),.8f);s.F.Lihat(f.Mulut(),.8f);f.Raih(0,temu,g);s.F.Raih(0,temu,g);if(x.T>13.6f)Lanjut();}
                    break;}
                case 3 when x.Akibat==Akibat.Tolong:{
                    LlHadap(s,k.At+d*f.Tinggi*.4f,dt);s.F.Berdiri(.85f,.35f,idleTime);for(int i=0;i<2;i++)s.F.Raih(i,f.Bahu(i==0?1:0),Halus(.4f,1,x.T));if(x.T>3.2f)Lanjut();break;}
                case 4 when x.Akibat==Akibat.Tolong:{ // pulled up hand in hand
                    float u=Min(1,x.T/2.4f);LlBangkit(k,d,u,x.Telungkup);LlHadap(s,k.At,dt);s.F.Berdiri(.80f*(1-Halus(.3f,1,u)),.30f*(1-Halus(.4f,1,u)),idleTime);var temu=(f.Bahu(0)+s.F.Bahu(1))*.5f-Vector3.Up*.12f;f.Raih(0,temu,Halus(.35f,.55f,u));s.F.Raih(1,temu,1);
                    if(x.T>2.6f&&x.Kata==0){x.Kata=1;LlUcap(f,"Aduh… nggak apa-apa, Bang.",2.4f);}if(x.T>4.6f){kp.Sakit=14;Lanjut();}else if(u>=1){LlHadap(k,s.At,dt);f.Berdiri(0,.14f,idleTime);f.Raih(0,temu,1);}break;}
                case 3:{ // serious: someone kneels with them, two others fetch a stretcher
                    LlHadap(s,x.Pusat,dt);s.F.Berdiri(.88f,.38f,idleTime);s.F.Raih(0,f.Bahu(1),Halus(.3f,.9f,x.T));s.F.Raih(1,f.GlobalTransform*new Vector3(0,.72f*f.Tinggi,.10f),Halus(.3f,.9f,x.T));
                    if(x.Kata==0&&x.T>2.4f&&x.Warga.Count>2){x.Kata=1;LlUcap(x.Warga[2].P.Actor,x.Akibat==Akibat.Wafat?"Innalillahi…":"Panggil ambulans! Cepat!",2.8f);}
                    if(x.Tandu==null){LlTandu(x);if(x.Warga.Count<2){LlTutup(x);goto habis;}}
                    float u=Halus(4.4f,5.6f,x.T);x.Tandu!.Visible=x.T>4.4f;x.Tandu.Transform=new(new Basis(Vector3.Up,Atan2(d.X,d.Y)).Scaled(new(Max(.05f,u),1,1)),GroundAt(x.Pusat,0) with{Y=BrgAlas(x.Pusat,0)+.05f});
                    if(x.Akibat==Akibat.Wafat){x.Kain!.Visible=x.T>5;x.Kain.Scale=new(1,1,Max(.03f,Halus(5,6.6f,x.T)));}
                    bool siap=true;for(int i=0;i<2;i++){var (w,_)=x.Warga[i];if(w.Kendali!=x)continue;var g=x.Pusat+d*(i==0?-1.27f:1.27f);if(!LlPergi(w.Kaki!,g,dt,1.6f)){siap=false;continue;}LlHadap(w.Kaki!,x.Pusat,dt);w.Actor.Berdiri(Halus(4.4f,5.2f,x.T)*.85f,.32f,idleTime);}
                    if(x.T>7.4f&&(siap||x.T>12)){x.Pusat=k.At+d*f.Tinggi*.45f;LlRuteTandu(x);Lanjut();}break;}
                case 4 or 5 when digotong:{
                    // Lift with the legs, then walk it down the lane in step.
                    float angkat=x.Tahap==4?Halus(.2f,1.7f,x.T):1;if(x.Tahap==4&&x.T>1.9f){Lanjut();LlUcap(x.Warga[0].P.Actor,x.Akibat==Akibat.Wafat?"Permisi… mohon jalannya.":"Awas, awas! Kasih jalan!",2.6f);}
                    var arah=x.Tahap==5&&x.Jalur.Count>1?LlSepanjang(x.Jalur,x.Jauh,out x.Pusat):d;
                    // Bearers wait for a machine to clear the way, though not for ever.
                    bool tahan=x.Tahap==5&&x.Tunggu<4&&LlAdaKendaraan(x.Pusat+arah*1.6f,.34f) is {} di&&di!=x.V;if(tahan)x.Tunggu+=dt;
                    if(x.Tahap==5&&!tahan)x.Jauh+=dt*(x.Akibat==Akibat.Wafat?.72f:1.15f)*Halus(0,1.2f,x.T);
                    var lama=x.Tandu!.Rotation.Y;float yaw=x.Tahap==5?Mathf.LerpAngle(lama,Atan2(arah.X,arah.Y),Min(1,dt*2.2f)):Atan2(d.X,d.Y);var u=new Vector2(Sin(yaw),Cos(yaw));
                    x.Tandu.Transform=new(new Basis(Vector3.Up,yaw),new(x.Pusat.X,BrgAlas(x.Pusat,0)+.05f+.60f*angkat,x.Pusat.Y));
                    f.Terkapar(idleTime,x.Akibat==Akibat.Wafat?0:1);f.Rasa(Mood.Exhausted);k.At=x.Pusat-u*f.Tinggi*.45f;LlBaring(k,u,1,false,0);f.Position=f.Position with{Y=x.Tandu.Position.Y+.09f};if(x.Akibat==Akibat.Wafat){for(int i=0;i<2;i++)f.Raih(i,LlMuka(f,.10f,(i*2-1)*.04f,.58f),1);}
                    for(int i=0;i<2;i++){var (w,_)=x.Warga[i];if(w.Kendali!=x)continue;var kw=w.Kaki!;float sisi=i==0?-1:1;var g=x.Pusat+u*sisi*1.27f;float geser=kw.At.DistanceTo(g);kw.At=x.Tahap==4?kw.At.Lerp(g,Min(1,dt*5)):g;
                        // The front bearer faces the way ahead, the rear one follows.
                        kw.Yaw=x.Tahap==4&&angkat<.95f?Atan2(-u.X*sisi,-u.Y*sisi):Mathf.LerpAngle(kw.Yaw,yaw,Min(1,dt*4));LlTaruhOrang(kw);if(x.Tahap==4)w.Actor.Berdiri(.85f*(1-angkat),.32f*(1-angkat)+.05f,idleTime);else{kw.Fase+=geser/w.Actor.LangkahMeter;w.Actor.Melangkah(kw.Fase);}
                        for(int h=0;h<2;h++){var a=x.Tandu.Transform*new Vector3(-.25f,0,sisi*1.02f);var b=x.Tandu.Transform*new Vector3(.25f,0,sisi*1.02f);bool tukar=w.Actor.ToLocal(a).X>w.Actor.ToLocal(b).X;w.Actor.Raih(h,h==0!=tukar?a:b,1);}}
                    // The rest stand aside with bowed heads, or follow a few steps.
                    LlPenonton(x,dt,2,x.Akibat==Akibat.Wafat);if(sopir.Darat){LlHadap(s,x.Pusat,dt);s.F.Menunduk(idleTime);s.F.Rasa(Mood.Grieving);}
                    if(x.Tahap==5&&x.T>14&&x.Warga.Count>2){for(int i=x.Warga.Count-1;i>=2;i--){LlLepas(x.Warga[i].P);x.Warga.RemoveAt(i);}}
                    if(x.Tahap==5&&(x.T>9&&x.Pusat.DistanceTo(feet)>15&&!HidupTerlihat(GroundAt(x.Pusat))||x.Pusat.DistanceTo(feet)>30||x.Jauh>=LlPanjang(x.Jalur)-.05f)){kp.Actor.Visible=false;for(int i=0;i<2;i++)x.Warga[i].P.Actor.Visible=false;x.Tahap=9;x.T=0;x.Tandu.Visible=false;}
                    break;}
                default: // people go their way, the rider picks the bike up
                    LlSudah(x);goto habis;
            }
            habis:;
        }
    }
    private void LlSudah(Insiden x){
        var v=x.V;llInsiden.Remove(x);foreach(var (w,_) in x.Warga)LlLepas(w);LlLepas(x.Korban);x.Tandu?.QueueFree();x.Tandu=null;llJedaInsiden=48+34*(float)rng.NextDouble();
        // The rider walks back and mounts through the ordinary route.
        v.Kini=Tahap.Naik;v.Waktu=0;v.Tuju=new(Urusan.Belanja,null,default,null);
    }
    private void LlTutup(Insiden x){llInsiden.Remove(x);x.V.Jatuh=false;foreach(var (w,_) in x.Warga)LlLepas(w);LlLepas(x.Korban);x.Tandu?.QueueFree();x.Tandu=null;llJedaInsiden=50;if(x.V.Active&&x.V.Kini==Tahap.Celaka){x.V.Kini=Tahap.Naik;x.V.Tuju=new(Urusan.Belanja,null,default,null);}}
    private void LlTandu(Insiden x){
        var g=x.Tandu=Group("Tandu",GroundAt(x.Pusat));g.Visible=false;var kayu=new Joinery();var kain=new Joinery();
        foreach(int s in new[]{-1,1})kayu.Beam(new(s*.25f,0,-1.14f),new(s*.25f,0,1.14f),.024f,"#b9975a",7);
        for(int i=0;i<8;i++){float a=-.86f+.215f*i,b=a+.215f;for(int j=0;j<4;j++){float p=-.25f+.125f*j,q=p+.125f;float Y(float u)=>-.055f*(1-u*u/.0625f);kain.Shape.FlatQuad(new(p,Y(p),a),new(q,Y(q),a),new(q,Y(q),b),new(p,Y(p),b),new((i+j)%2==0?"#7a4a2c":"#8c5a36"));kain.Shape.FlatQuad(new(q,Y(q)-.006f,a),new(p,Y(p)-.006f,a),new(p,Y(p)-.006f,b),new(q,Y(q)-.006f,b),new("#6a4026"));}}
        BodyOf(g,(kayu,"#b9975a",FinishKind.Wood,.4f),(kain,"#7a4a2c",FinishKind.Fabric,.3f));
        if(x.Akibat!=Akibat.Wafat)return;
        // A batik cloth laid over the whole body, highest at chest and feet.
        x.Kain=Group("Kain",new(0,0,-.94f),g);x.Kain.Visible=false;var j2=new Joinery();const int N=14,M=8;
        Vector3 K(int i,int j){float z=1.98f*i/N,w=j/(float)M*2-1,body=.34f+.06f*Sin(PI*z/1.98f)+(z is >.10f and <.30f?.05f:0)-(z>1.86f?.30f:z<.08f?.30f:0),h=body*Sqrt(Max(0,1-w*w*.98f));return new(w*.37f,h+.012f*Sin(i*2.3f+j*1.7f),z);}
        for(int i=0;i<N;i++)for(int j=0;j<M;j++)j2.Shape.Quad(K(i,j),K(i+1,j),K(i+1,j+1),K(i,j+1),new((i*3+j*5)%7<3?"#5c3a24":(i+j)%3==0?"#c9ab7a":"#7d5433"));
        BodyOf(x.Kain,(j2,"#7d5433",FinishKind.Fabric,.2f));
    }
    private void LlRuteTandu(Insiden x){
        int near=-1;float best=1e9f;foreach(var (i,j) in nearbyStreets){float d=Geometry2D.GetClosestPointToSegment(x.Pusat,junctions[i].Point,junctions[j].Point).DistanceSquaredTo(x.Pusat);if(d<best){best=d;near=junctions[i].Point.DistanceSquaredTo(feet)>junctions[j].Point.DistanceSquaredTo(feet)?i:j;}}
        x.Jalur.Add(x.Pusat);if(near<0)return;LlJangkau(1.25f,near,-1);int ke=near;float jauh=0;foreach(var (n,(d,_)) in llJarak){if(d<16)continue;float r=junctions[n].Point.DistanceTo(feet)-d*.35f;if(r>jauh){jauh=r;ke=n;}}
        x.Jalur.AddRange(LlJalur(ke)!.Select(n=>junctions[n].Point));
    }
    private static float LlPanjang(List<Vector2> p){float s=0;for(int i=1;i<p.Count;i++)s+=p[i-1].DistanceTo(p[i]);return s;}
    private static Vector2 LlSepanjang(List<Vector2> p,float s,out Vector2 di){for(int i=1;i<p.Count;i++){float l=p[i-1].DistanceTo(p[i]);if(s<=l||i==p.Count-1){var u=p[i-1].DirectionTo(p[i]);di=p[i-1]+u*Min(s,l);return u;}s-=l;}di=p[^1];return Vector2.Up;}

    // ---- a motorbike left in the way ----------------------------------------
    private void LlAdukan(Kendaraan v,Passer? p,Kendaraan? dari){
        if(v.Protes!=null||v.Dipanggil||v.Kini!=Tahap.Urus||!v.RodaDua||llProtes.Count>1)return;
        bool ada=v.Awak[0].Darat&&v.Awak[0].K.At.DistanceSquaredTo(v.At)<18*18;if(p==null&&dari!=null){LlTin(dari,v.Jenis==Roda.Sepeda?"Woi, sepedanya geser dong!":"Woi, motornya geser dong!");p=LlAjak(v.At,7,v);if(p==null){v.Dipanggil=ada;return;}p.Kendali=null;}
        if(p==null||p.Kendali!=null)return;var x=new Protes(v,p,!ada||Acak(v.Trip*17+p.From,85)<.45f);LlPinjam(p,x);v.Protes=x;llProtes.Add(x);llHitungProtes++;
    }
    private void LlProtesLangkah(float dt){
        for(int i=llProtes.Count-1;i>=0;i--){
            var x=llProtes[i];var v=x.V;var p=x.P;x.T+=dt;x.Total+=dt;void Usai(){LlLepas(p);llProtes.Remove(x);if(v.Protes==x)v.Protes=null;}
            if(p.Kendali!=x||!p.Actor.Visible||!v.Active||v.Kini!=Tahap.Urus&&x.Tahap<2&&!v.Dipanggil||x.Total>40){Usai();continue;}
            var k=p.Kaki!;var f=k.F;var o=v.Arah.Orthogonal();var mata=GroundAt(v.At,.7f);
            switch(x.Tahap){
                case 0:{ // walk up to it on this side
                    var e=k.At-v.At;var ke=v.At+(e.LengthSquared()<.01f?o:e.Normalized())*1.30f;if(!LlPergi(k,ke,dt,1.2f)&&x.T<4)break;x.Tahap=1;x.T=0;LlUcap(f,Pilih(["Woi! "+(v.Jenis==Roda.Sepeda?"Sepeda":"Motor")+" siapa nih?!","Parkir kok di tengah jalan!","Gimana orang mau lewat?!","Yang punya "+(v.Jenis==Roda.Sepeda?"sepeda":"motor")+", geser!"],v.Trip,86),2.6f);break;}
                case 1:
                    LlHadap(k,v.At,dt);LlMarah(k,idleTime,x.T<2.2f?mata:v.Awak[0].F.GlobalPosition+Vector3.Up*1.4f,x.T%3.4f<2.4f);if(x.T<2.8f)break;
                    if(x.Dorong){x.Tahap=2;x.T=0;v.Dipanggil=false;var a=junctions[v.From].Point;var u=a.DirectionTo(junctions[v.To].Point);var n=u.Orthogonal();float lat=(v.At-a).Dot(n),tepi=Max(.05f,BrgSisa(LebarRuas(v.From,v.To))-v.Setengah);float s=lat>=0?1:-1;
                        var ujung=v.At+n*(s*tepi-lat);if(!LlMuat(ujung,v.Arah,v.Panjang*.5f+.2f,.22f)){s=-s;}x.Sisi=n*s;x.Ke=Abs(s*tepi-lat);llHitungDorong++;LlUcap(f,"Dorong aja deh…",1.8f);}
                    else{v.Dipanggil=true;x.Tahap=4;x.T=0;llHitungPanggil++;}
                    break;
                case 2:{var ke=v.At-x.Sisi*.74f-v.Arah*.10f;if(LlPergi(k,ke,dt,1.2f)||x.T>4){x.Tahap=3;x.T=0;}break;}
                case 3:{ // shove it sideways, wheel by wheel
                    float g=Halus(.5f,.9f,x.T)*.30f*(.55f+.45f*Sin(x.T*5))*dt;g=Min(g,x.Ke);var pindah=x.Sisi*g;if(!LlBenturan(v,pindah)){v.At+=pindah;v.F+=pindah;v.R+=pindah;x.Ke-=g;}else x.Ke=0;
                    k.At=k.At.Lerp(v.At-x.Sisi*.66f-v.Arah*.10f,Min(1,dt*6));LlHadap(k,k.At+x.Sisi,dt,12);k.Fase+=g/f.LangkahMeter*1.6f;f.Melangkah(k.Fase);f.Bungkuk(.42f);
                    var X=v.Root.GlobalTransform;var seat=v.Sadel[0];float y=X.Origin.Y+seat.Y+.02f;foreach(int h in new[]{0,1}){var q=v.At+v.Arah*(h==(x.Sisi.Dot(v.Arah.Orthogonal())>0?1:0)?-.36f:.10f);f.Raih(h,new(q.X-x.Sisi.X*.10f,y,q.Y-x.Sisi.Y*.10f),Halus(0,.45f,x.T));}
                    if(x.Ke<=.004f&&x.T>1.2f){v.Sembarang=false;var a=junctions[v.From].Point;v.S=(v.F-a).Dot(a.DirectionTo(junctions[v.To].Point).Orthogonal());LlUcap(f,"Nah, gitu kan bisa lewat.",2);Usai();}break;}
                default: // hands on hips until the owner has moved it
                    if(k.At.DistanceSquaredTo(v.At)<.8f&&v.Kini==Tahap.Jalan){LlPergi(k,k.At+(k.At-v.At).Normalized()*.5f,dt,1.1f);break;}
                    LlHadap(k,v.Awak[0].Ada&&v.Awak[0].Darat?v.Awak[0].K.At:v.At,dt);LlMarah(k,idleTime,v.Awak[0].F.GlobalPosition+Vector3.Up*1.4f,x.T<5&&x.T%3<1.8f);if(v.Kini==Tahap.Jalan&&v.At.DistanceTo(k.At)>2.2f||x.T>26){v.Sembarang=false;Usai();}break;
            }
        }
    }
    private bool LlBenturan(Kendaraan v,Vector2 d){foreach(var o in llRintang)if(o.K!=v&&o.N!=v.Protes?.P&&o.P.DistanceSquaredTo(v.At)<4){float a=Geometry2D.GetClosestPointToSegment(o.P,v.F,v.R).DistanceTo(o.P),b=Geometry2D.GetClosestPointToSegment(o.P,v.F+d,v.R+d).DistanceTo(o.P);if(b<v.Setengah+o.R&&b<a)return true;}return !CanWalkBebas(v.At+d);}

    // Now and then a rider looks away while somebody is looking at a phone.
    // Whether they touch, and how hard, is left to the motion itself.
    private void LlSutradara(float dt){
        llJedaInsiden=Max(0,llJedaInsiden-dt);if(llJedaInsiden>0||llInsiden.Count>0||trafik.Any(v=>v.Active&&v.Lalai>0))return;
        foreach(var v in trafik){
            if(!v.Active||v.Kini!=Tahap.Jalan||v.Speed<1.7f||v.Jenis is Roda.Gerobak or Roda.Becak||v.Awak[0].F.Person.Age is >0 and <17||v.At.DistanceTo(feet) is <3.5f or >19)continue;
            foreach(var n in neighbours){
                if(!n.Actor.Visible||n.Stationary||n.Kendali!=null||n.Hindar>0||n.Actor.Person.Age is >0 and <17)continue;var at=LlDi(n);if(at.DistanceSquaredTo(v.At)>81||!LlLihat(v,at,out float f,out float lat,out _)||f is <2.6f or >7.5f||Abs(lat-v.S)>.75f)continue;
                if(llRintang.Any(o=>o.N!=n&&o.K!=v&&LlLihat(v,o.P,out float g,out float m,out _)&&g>0&&g<f+.4f&&Abs(m-lat)<v.Setengah+o.R+.1f))continue;
                v.Buta=n;v.Lalai=4.5f;n.Lengah=4.5f;return;
            }
        }
    }
}
