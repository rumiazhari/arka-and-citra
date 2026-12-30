using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Passengers one can see: each bench place holds a person who climbed in from
// the street and climbs out onto it again, and one place is the player's.
public partial class PainterlyBenchmark
{
    private int llHitungNaik,llHitungTurunTamu;
    // u = 1 seated, u = 0 standing on the road at the door.
    private void LlDudukTamu(Kendaraan v,Kursi k,float dt){
        if(k.F is not {} f)return;float t=idleTime+k.Di.Z*3+k.Di.X;var duduk=new Vector3(k.Di.X,v.Lantai,k.Di.Z);
        if(k.Gerak==0){f.Position=duduk;f.Rotation=new(0,k.Yaw,0);f.DudukPada(k.Di.Y-v.Lantai,.05f+.04f*Clamp1(-v.Akses*.4f),t);
            // Some look out, some talk, one holds the rail while it moves.
            float s=Sin(t*.21f+k.Di.Z*5);if(Abs(s)>.35f)f.Lihat(v.Root.GlobalTransform*new Vector3(-k.Di.X*2,1.35f,k.Di.Z+(s>0?1.4f:-1.2f)),.7f);
            if(v.Speed>.4f&&k.Di.Z<-1.2f&&v.Bangku.Count>3)f.Raih(k.Di.X>0?0:1,v.Root.GlobalTransform*new Vector3(-.02f,1.66f,k.Di.Z+.12f),Halus(.4f,1.2f,v.Speed));
            if(f.Person.Age is >0 and <17&&f.Wear==Busana.Seragam&&s<-.2f)f.Lihat(v.Root.GlobalTransform*new Vector3(k.Di.X*2.2f,1.2f,k.Di.Z+.5f),.8f);
            return;}
        float u=k.U;var pintu=v.PintuTamu;var ambang=new Vector3(pintu.X*.47f,v.Lantai,pintu.Z);var lorong=new Vector3(0,v.Lantai,k.Di.Z);Vector3 at;float yaw,jongkok,condong;
        float masuk=-Mathf.Sign(pintu.X)*PI/2; // facing into the cabin
        if(u<.38f){float w=u/.38f;at=pintu.Lerp(ambang,w)+Vector3.Up*(.10f*Sin(PI*w));at.Y=Mathf.Lerp(0,v.Lantai,Halus(.15f,.75f,w));yaw=masuk;jongkok=.42f*Halus(.2f,1,w);condong=.55f*Halus(.1f,.8f,w);}
        else if(u<.78f){float w=(u-.38f)/.40f;at=ambang.Lerp(lorong,Halus(0,1,w));var d=lorong-ambang;yaw=Mathf.LerpAngle(masuk,k.Gerak>0?Atan2(d.X,d.Z):masuk,Halus(0,.4f,w));yaw=Mathf.LerpAngle(yaw,k.Yaw,Halus(.55f,1,w));jongkok=.42f;condong=.55f;}
        else{float w=(u-.78f)/.22f;at=lorong.Lerp(duduk,Halus(0,1,w));yaw=k.Yaw;f.Position=at;f.Rotation=new(0,yaw,0);
            f.Berdiri(.42f,.55f*(1-w)+.1f,t);f.IngatSikap();f.DudukPada(k.Di.Y-v.Lantai,.08f,t);f.SisaSikap(1-Halus(.1f,1,w));return;}
        f.Position=at;f.Rotation=new(0,yaw,0);f.Berdiri(jongkok,condong,t);
        // One foot after the other, a hand on the door post and then the rail.
        float langkah=Sin(u*42);if(u is >.05f and <.78f)for(int i=0;i<2;i++){float s=i*2-1,ay=Max(0,s*langkah);f.Pijak(i,f.GlobalTransform*new Vector3(s*.09f,.12f*ay,.10f*s*Cos(u*42)),.3f*ay);}
        var X=v.Root.GlobalTransform;if(u<.40f)f.Raih(pintu.X>0?1:0,X*new Vector3(pintu.X*.60f,1.32f,pintu.Z+.40f),Halus(.02f,.15f,u)*(1-Halus(.32f,.40f,u)));else if(v.Bangku.Count>3)f.Raih(0,X*new Vector3(-.02f,1.66f,at.Z+.2f),1);
        static float Clamp1(float x)=>Mathf.Clamp(x,-1,1);
    }
    private void LlBangkuTampil(Kendaraan v,float dt){
        if(v.Bangku.Count==0)return;float d2=v.At.DistanceSquaredTo(feet);bool tampak=d2<48*48,gerak=dt==0||d2<15*15||(Engine.GetPhysicsFrames()+(ulong)v.GetHashCode()&7)==0;
        foreach(var k in v.Bangku){if(k.F==null)continue;k.F.Visible=tampak;if(tampak&&(gerak||k.Gerak!=0))LlDudukTamu(v,k,dt);}
    }
    private Kursi? LlKursiKosong(Kendaraan v)=>v.Bangku.Where(k=>k.F==null).OrderBy(k=>k.Di.Z).FirstOrDefault();
    // Hand-over between street and bench: the same body, never a copy.
    private void LlDudukkan(Kendaraan v,Kursi k,Passer p){
        neighbours.Remove(p);p.Kaki=null;var f=p.Actor;f.GetParent().RemoveChild(f);v.Root.AddChild(f);f.TopLevel=false;k.F=f;k.P=p;k.U=0;k.Gerak=1;f.SembunyikanAlat();llHitungNaik++;LlDudukTamu(v,k,0);
    }
    private Passer LlTurunkanTamu(Kendaraan v,Kursi k){
        var f=k.F!;var g=v.Root.GlobalTransform*v.PintuTamu;v.Root.RemoveChild(f);world.AddChild(f);k.F=null;var p=k.P??new Passer(f){Sementara=true,StandingPose=Activity.Stand};k.P=null;k.Gerak=0;
        var kaki=new Kaki(f){At=new(g.X,g.Z),Yaw=v.Heading+Mathf.Sign(v.PintuTamu.X)*PI/2};p.Kendali=this;p.Kaki=kaki;LlTaruhOrang(kaki);f.Berdiri(0,.03f,idleTime);neighbours.Add(p);LlLepas(p);llHitungTurunTamu++;return p;
    }
    // The vehicle leaves the scene: borrowed people go back to the pool unseen.
    private void LlKosongkanBangku(Kendaraan v){
        foreach(var k in v.Bangku){if(k.Gerak!=0)k.Gerak=0;k.U=1;if(k.P is not {} p||k.F is not {} f)continue;v.Root.RemoveChild(f);world.AddChild(f);f.Visible=false;p.Kendali=null;p.Kaki=null;p.Stationary=false;neighbours.Add(p);k.F=null;k.P=null;}
    }
    // Empty places fill up while the vehicle is out of the district, one at a time.
    private float mbIsiTunggu;private void LlIsiBangku(float dt){
        if((mbIsiTunggu-=dt)>0)return;mbIsiTunggu=.8f;
        foreach(var v in trafik)if(!v.Active&&v.Bangku.Count>3&&v.Bangku.Count(k=>k.F!=null)<v.Bangku.Count-2){MbIsi(v,v.Bangku.First(k=>k.F==null),rng.Next(1,9000));return;}
    }

    // An angkot at the kerb: somebody gets out, somebody gets in, off it goes.
    private void LlNgetem(Kendaraan v,Awak a,float dt,Action selesai){
        var g=v.Root.GlobalTransform*v.PintuTamu;var pintu=new Vector2(g.X,g.Z);bool lega=CanWalkBebas(pintu);
        var jalan=v.Bangku.FirstOrDefault(k=>k.Gerak!=0);
        if(jalan!=null){
            if(jalan.Gerak<0){jalan.U=Max(0,jalan.U-dt/2.3f);if(jalan.U<=0)LlTurunkanTamu(v,jalan);}
            else{jalan.U=Min(1,jalan.U+dt/2.4f);if(jalan.U>=1)jalan.Gerak=0;}
            a.T=Min(a.T,7);return;}
        if(a.Langkah==0&&a.T>.8f){
            a.Langkah=1;if(lega&&v.Bangku.Where(k=>k.F!=null).OrderByDescending(k=>k.Di.Z).FirstOrDefault() is {} turun&&Acak(v.Trip,78)<.75f){turun.Gerak=-1;turun.U=1;LlUcap(turun.F!,"Kiri, Bang!",1.6f,1.2f);}return;}
        if(a.Langkah==1){a.Langkah=2;a.T=0;LlUcap(v.Root,Pilih(kataNgetem,v.Trip,77),2.4f,2.2f);if(lega&&LlKursiKosong(v)!=null)a.P=LlAjak(v.At,11,v);return;}
        if(a.P is {} p){
            if(p.Kendali!=v||!p.Actor.Visible){a.P=null;return;}
            if(LlPergi(p.Kaki!,pintu,dt,1.3f)){a.P=null;if(LlKursiKosong(v) is {} k)LlDudukkan(v,k,p);else LlLepas(p);a.T=3;}
            else if(a.T>14){LlLepas(p);a.P=null;}
            return;}
        if(a.T>(v.Bangku.Any(k=>k.F==null)&&a.Langkah==2&&v.Trip%2==0?9:5))selesai();
    }

    // ---- the player's place, beside the driver --------------------------------
    private Kendaraan? naikDi;private float naikT,naikArah;private bool naikTurun;private int naikJumlah;
    private static readonly Vector3 kursiPemain=new(.36f,.66f,.52f);
    private Vector2 NaikPintu(Kendaraan v){var p=v.Root.GlobalTransform*new Vector3(1.24f,0,kursiPemain.Z+.12f);return new(p.X,p.Z);}
    private Kendaraan? NaikDekat(out bool pintu){
        pintu=false;if(Indoors||DiAtas||EpTahan||pegang!=null||dudukDi!=null||naikDi!=null)return null;Kendaraan? v=null;float n=11*11;
        foreach(var o in trafik){if(o.Jenis!=Roda.Angkot||!o.Active||!o.Root.Visible||o.Putar>0||o.Kini is not (Tahap.Jalan or Tahap.Urus or Tahap.Turun or Tahap.Naik))continue;float d=o.At.DistanceSquaredTo(feet);if(d<n){n=d;v=o;}}
        if(v==null)return null;pintu=v.Speed<.15f&&NaikPintu(v).DistanceTo(feet)<1.35f;
        if(!pintu&&(v.Kini!=Tahap.Jalan||v.Tahan>1||!Tampak(v.At)))return null;return v;
    }
    private string NaikPetunjuk(){
        if(naikDi is {} w)return naikTurun?"   •   Angkot sedang menepi…":"   •   E  Turun dari angkot";
        return NaikDekat(out bool pintu)==null?"":pintu?"   •   E  Naik angkot":"   •   E  Panggil angkot";
    }
    private bool NaikTombol(){
        if(naikDi is {} v){if(!naikTurun){naikTurun=true;naikMenunggu=0;LlUcap(v.Awak[0].F,"Kiri ya, Dek.",1.8f);}return true;}
        if(NaikDekat(out bool pintu) is not {} a)return false;
        if(!pintu){a.Tahan=16;LlUcap(a.Awak[0].F,"Naik, Dek? Ayo!",2.2f,1.9f);LlTin(a,"Tin!");return true;}
        naikDi=a;naikT=0;naikTurun=false;naikArah=a.Heading;a.Tahan=2.4f;naikJumlah++;LlUcap(a.Awak[0].F,"Pegangan ya!",2);return true;
    }
    private void NaikLepas(){naikDi=null;naikTurun=false;naikT=0;}
    // Carried along: the feet follow the seat, and the view turns with the car.
    private void NaikLangkah(float dt){
        if(naikDi is not {} v)return;if(!v.Active){NaikLepas();return;}
        lookYaw=Mathf.Wrap(lookYaw+Mathf.AngleDifference(naikArah,v.Heading),-PI,PI);naikArah=v.Heading;
        if(naikTurun){v.Tahan=Max(v.Tahan,.6f);naikMenunggu+=dt;
            if(v.Speed<.03f&&naikT>=1){foreach(var p in NaikTempatTurun(v)){if(!CanWalk(p)||LlAdaKendaraan(p,.24f) is {} o&&o!=v)continue;naikT=.999f;feet=p;v.Tahan=2.2f;NaikLepas();walker.Position=WalkingPoint();StreamKota();return;}
                v.Tahan=0;v.JedaMundur=Max(v.JedaMundur,.5f);naikMencari+=dt;if(naikMencari<1.2f)v.Tahan=0;else naikMencari=0;}} // no room here: roll on a little
        naikT=Min(1,naikT+dt/1.1f);feet=v.At+v.Arah*.4f;StreamKota();
        var kursi=v.Root.GlobalTransform*new Vector3(kursiPemain.X,v.Lantai,kursiPemain.Z);var pintu=NaikPintu(v);var luar=new Vector3(pintu.X,v.Root.Position.Y+.05f,pintu.Y);float u=Halus(0,1,naikT);
        walker.Position=luar.Lerp(kursi,u);walker.Rotation=new(0,v.Heading,0);var f=(Figure)walker;if(u<1)f.Berdiri(.45f*u,.4f*Sin(PI*u),idleTime);else f.DudukPada(kursiPemain.Y-v.Lantai,.03f,idleTime);
    }
    private float naikMencari,naikMenunggu;
    // The door side first. Boxed in for long, he squeezes out wherever there is
    // room around the car: nobody is ever kept inside.
    private IEnumerable<Vector2> NaikTempatTurun(Kendaraan v){
        var p=NaikPintu(v);yield return p;yield return p-v.Arah*.5f;yield return p+v.Arah*.6f;yield return p-v.Arah*2.9f;
        if(naikMenunggu>4)foreach(float r in new[]{1.3f,1.7f,2.3f,3.0f,3.8f})for(int i=0;i<16;i++)yield return v.At+v.Arah.Orthogonal().Rotated(i*Tau/16)*r;
    }
    private void NaikKamera(){
        if(naikDi is not {} v)return;float u=Halus(0,1,naikT);var mata=v.Root.GlobalTransform*new Vector3(kursiPemain.X,1.50f,kursiPemain.Z+.10f);var berdiri=walker.Position+Vector3.Up*((Figure)walker).Person.Height*.93f;
        camera.Position=berdiri.Lerp(mata,u);camera.Rotation=new(lookPitch+(v.Rangka?.Rotation.X??0)*.8f,lookYaw,-(v.Rangka?.Rotation.Z??0)*.6f);
    }
}
