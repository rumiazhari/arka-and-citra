using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

// Arka has a body. The eye sits on its neck, the feet carry it at the pace of
// the other people in the lane, and it touches things exactly where it is:
// seen from above it is an ellipse, wide at the shoulders and shallow at the
// chest, and a machine is the set of boxes its parts really fill. Two outlines
// touch when no direction separates them, so a near miss is never a hit.
public partial class PainterlyBenchmark
{
    // ---- outlines -----------------------------------------------------------
    // Half sizes along U and across it; Bulat rounds the corners of a box.
    private readonly record struct Garis(Vector2 P,Vector2 U,float A,float B,bool Lonjong,float Bulat=0){
        // How far the outline reaches in direction n.
        public float Jangkau(Vector2 n){float a=n.Dot(U),b=n.Dot(U.Orthogonal());return Lonjong?Sqrt(A*A*a*a+B*B*b*b):Abs(a)*(A-Bulat)+Abs(b)*(B-Bulat)+Bulat;}
    }
    // Signed gap: the greatest clearance over all directions. Positive is the
    // distance apart, negative how deep the outlines overlap. n points from a to b.
    private static float RagaCelah(in Garis a,in Garis b,out Vector2 n){
        var d=b.P-a.P;n=d.LengthSquared()<1e-8f?Vector2.Right:d.Normalized();float best=-99,sudut=0;const int N=32;Span<float> tepi=stackalloc float[2];
        for(int i=0;i<N;i++){float s=i*Tau/N;var u=Vector2.FromAngle(s);float g=d.Dot(u)-a.Jangkau(u)-b.Jangkau(u);if(g>best){best=g;sudut=s;}}
        for(float h=Tau/N*.5f;h>.002f;h*=.5f){tepi[0]=sudut-h;tepi[1]=sudut+h;foreach(float s in tepi){var u=Vector2.FromAngle(s);float g=d.Dot(u)-a.Jangkau(u)-b.Jangkau(u);if(g>best){best=g;sudut=s;}}}
        n=Vector2.FromAngle(sudut);return best;
    }
    private static Garis RagaOrang(Figure f,Vector2 at,float yaw){var t=f.Penampang;return new(at,new(Cos(yaw),-Sin(yaw)),t.X,t.Y,true);}
    private Garis RagaSaya(Vector2 di)=>RagaOrang((Figure)walker,di,walker.Rotation.Y);
    // Parts of a machine along its own axis: from, to, half width.
    private static readonly Dictionary<Roda,(float Z0,float Z1,float W)[]> ragaRoda=new();
    private static (float Z0,float Z1,float W)[] RagaBagian(Kendaraan v){
        float depan=v.Zf+v.Moncong,belakang=v.Zr-v.Buntut;
        if(v.Mobil)return [(belakang+.07f,depan-.08f,v.Setengah-.01f)];
        if(ragaRoda.TryGetValue(v.Jenis,out var b))return b;
        return ragaRoda[v.Jenis]=v.Jenis switch{
            Roda.Becak=>[(-.12f,depan-.02f,v.Setengah-.02f),(belakang+.02f,-.10f,.21f)],
            Roda.Gerobak=>[(-.76f,depan-.02f,v.Setengah-.03f),(-1.44f,-.74f,.21f)],
            // Wheels are thin; only the bars, the knees and the shoulders are wide.
            Roda.Sepeda=>[(v.Zr-.33f,v.Zf+.33f,.05f),(-.30f,.40f,v.Setengah-.02f)],
            Roda.Ojol=>[(v.Zr-.29f,v.Zf+.29f,.07f),(-.34f,.44f,v.Setengah-.02f),(-.80f,-.30f,.19f)],
            _=>[(v.Zr-.29f,v.Zf+.29f,.07f),(-.34f,.44f,v.Setengah-.02f),(-.72f,-.30f,.15f)]};
    }
    private static float RagaCelahRoda(Kendaraan v,Vector2 F,Vector2 R,in Garis orang,out Vector2 n){
        var u=R.DirectionTo(F);float best=99;n=u;
        foreach(var (z0,z1,w) in RagaBagian(v)){var k=new Garis(R+u*((z0+z1)*.5f-v.Zr),u,(z1-z0)*.5f,w,false,Min(.12f,w*.5f));float g=RagaCelah(k,orang,out var m);if(g<best){best=g;n=m;}}
        return best;
    }
    // Would this pose of the machine press into Arka more than it does now?
    private bool RagaKena(Kendaraan v,Vector2 F,Vector2 R){
        var saya=RagaSaya(feet);float g=RagaCelahRoda(v,F,R,saya,out _);return g<0&&g<RagaCelahRoda(v,v.F,v.R,saya,out _)-1e-4f;
    }

    // ---- what a blow does ---------------------------------------------------
    // A standing body is an inverted pendulum. It keeps its feet while its
    // extrapolated centre of mass x + v/w0 stays over the support (Hof, Gazendam
    // and Sinke 2005, J. Biomech. 38:1-8); one quick step moves that limit out by
    // the length of the step. Past it the body goes down, and well past it the
    // slide on the ground is longer than the body is tall.
    private float RagaTinggi=>((Figure)walker).Person.Height;
    private float RagaMassa=>19.5f*RagaTinggi*RagaTinggi;
    private float RagaOmega=>Sqrt(9.81f/(.57f*RagaTinggi));
    private float RagaGoyah=>.075f*RagaTinggi*RagaOmega;          // no step needed below this
    private float RagaRebahBatas=>(.075f+.30f)*RagaTinggi*RagaOmega;  // one step saves him below this
    private float RagaLemparBatas=>1.7f*RagaRebahBatas;
    private int ragaSenggol,ragaRebah,ragaLempar;private float ragaBenturAkhir;
    private float ragaJeda,ragaLama=1.9f,ragaRebahT;private float ragaYawAwal;private Vector2 ragaKe;private bool ragaTelungkup,ragaBangkit;
    // dv: the change of velocity Arka takes, m/s.
    private void RagaPukul(Vector2 dv){
        float v=dv.Length();ragaBenturAkhir=v;if(v<RagaGoyah)return;
        pemainGoyang=Min(1,.25f+v*.20f);pemainDorong=dv;
        if(v<RagaRebahBatas){ragaSenggol++;ragaTersentak=.45f;return;}
        bool lempar=v>=RagaLemparBatas;if(lempar)ragaLempar++;else ragaRebah++;
        if(pegang!=null)BrgTurunkan(pegang,new Vector3(dv.X,.6f,dv.Y)*.5f);BrgBangun(); // hands go to the ground, not to the load
        pemainJatuh=1;ragaLama=lempar?3.0f:2.1f;ragaKe=RagaRuang(dv/v,v*v/(.9f*9.81f),out ragaSempit);ragaRebahT=lempar?.30f:.13f;
        float yaw=ragaYawAwal=walker.Rotation.Y;ragaTelungkup=new Vector2(Sin(yaw),Cos(yaw)).Dot(ragaKe)>0;
    }
    // Where the body finds room to lie: along the push if a wall allows it, else
    // turned towards the open side; with no room at all he only folds up.
    // The front of the house he is in would brick up its own windows from inside.
    // It leaves only once it is behind his back, so nothing changes in view.
    private Persil? ragaDalam;
    private bool RagaMuka(Persil h){
        if(ragaDalam!=h&&(level>0||new Vector2(-Sin(lookYaw),-Cos(lookYaw)).Dot(h.Out)<-.6f))ragaDalam=h;
        return ragaDalam!=h;
    }
    private bool ragaSempit;
    private Vector2 RagaRuang(Vector2 arah,float luncur,out bool sempit){
        sempit=false;var ujung=feet;for(float s=.15f;s<Min(luncur,2.5f)&&CanWalk(feet+arah*s);s+=.15f)ujung=feet+arah*s;
        for(int i=0;i<16;i++){var u=arah.Rotated((i%2==0?1:-1)*((i+1)/2)*PI/8);bool muat=true;
            for(float s=.3f;s<RagaTinggi+.05f&&muat;s+=.22f)muat=CanWalk(ujung+u*s)&&(s>1||CanWalk(feet+u*s));if(muat)return u;}
        sempit=true;return arah;
    }
    private float ragaTersentak;
    // The machine meets Arka: momentum shared by mass, with a little spring.
    private bool LlTabrakPemain(Kendaraan v,Vector2? gerakSaya=null){
        if(pemainKebal>0||pemainJatuh>0||naikDi!=null||Indoors||DiAtas||EpTahan)return false;
        RagaCelahRoda(v,v.F,v.R,RagaSaya(feet),out var n);
        var rel=v.Arah*v.Speed-(gerakSaya??ragaV);float vn=rel.Dot(n);if(vn<.35f)return false;
        float M=v.M.Massa,m=RagaMassa,J=(1+.15f)*vn*M*m/(M+m);
        // Friction of cloth on paint drags him along the side, up to .3 of the blow.
        var singgung=rel-n*vn;var dv=n*(J/m)+singgung.LimitLength(.3f*J/m);float beda=dv.Length();
        RagaPukul(dv);pemainKebal=beda>RagaRebahBatas?1.2f:.6f;
        v.Speed=Max(0,v.Speed-J/M*Max(0,n.Dot(v.Arah)));if(v.Speed>0)v.Akses=-v.M.RemMaks;v.Diam=0;bool parah=beda>=RagaRebahBatas;if(v.Speed>.3f||parah)v.Tahan=Max(v.Tahan,parah?3.4f:1.2f);if(v.RodaDua)v.Oleng=Min(.14f,J/M*.25f);
        llHitungTabrakPemain++;LlBunyi(v);
        LlUcap(v.Awak[0].F,parah?Pilih(["Astaga! Nggak apa-apa, Dek?","Waduh! Sakit nggak?","Ya ampun, maaf, maaf!"],v.Trip,91):Pilih(["Eh, awas dong!","Hati-hati, Dek!","Jangan di tengah jalan!"],v.Trip,92),2.8f);
        if(parah)foreach(var p in neighbours)if(p.Actor.Visible&&LlDi(p).DistanceSquaredTo(feet)<20&&p.Lompat<=0&&p.Kendali==null){LlUcap(p.Actor,"Eh, ketabrak!",1.6f);break;}
        return true;
    }
    // Shoulder against shoulder. vn is how fast the two outlines close in, n
    // points from Arka to the other. Both take their share.
    private void RagaSenggol(Figure f,Passer? o,Vector2 n,float vn){
        if(vn<.45f||ragaJeda>0||pemainJatuh>0||EpTahan)return;ragaJeda=.7f;
        float tinggi=f.Person.Height,m=RagaMassa,m2=21*tinggi*tinggi,J=(1+.1f)*vn*m*m2/(m+m2);
        RagaPukul(-n*(J/m));pemainKebal=Max(pemainKebal,0);float dv=J/m2;
        if(o!=null&&o.Kendali==null){o.Terdorong=n*dv;o.Oyong=Min(1,.35f+dv*.5f);if(dv>.9f)o.Sakit=Max(o.Sakit,1.5f);}
        foreach(var p in pemain)if(p.Tubuh==f)p.Kaget(walker.Position);
        if(idleTime>ragaUcap){ragaUcap=idleTime+2.2f;LlUcap(f,vn>2.2f?Pilih(["Aduh! Jangan lari-lari!","Woi! Sakit, tau!","Astaga, pelan-pelan!"],ragaSenggol+ragaRebah,93):Pilih(["Eh, maaf, maaf.","Aduh, liat-liat dong.","Permisi, Dek.","Eits, awas."],ragaSenggol+ragaRebah,94),1.8f);}
    }
    private float ragaUcap;

    // ---- Arka's own step ----------------------------------------------------
    private IEnumerable<(Figure F,Vector2 At,float Yaw,Vector2 V,Passer? N)> RagaDekat(){
        static Vector2 D(Node3D a)=>new(a.Position.X,a.Position.Z);
        foreach(var n in neighbours)if(n.Actor.Visible&&LlDi(n).DistanceSquaredTo(feet)<2.3f)yield return (n.Actor,LlDi(n),n.Actor.Rotation.Y,n.Laju,n);
        foreach(var p in pemain)if(p.Tubuh.Visible&&p.Lantai==0&&p.At.DistanceSquaredTo(feet)<2.3f)yield return (p.Tubuh,p.At,p.Yaw,Vector2.Zero,null);
        foreach(var l in lintas)if(l.K.At.DistanceSquaredTo(feet)<2.3f)yield return (l.K.F,l.K.At,l.K.Yaw,Vector2.Zero,null);
        foreach(var v in trafik)if(v.Active)foreach(var a in v.Awak)if(a.Darat&&a.K.At.DistanceSquaredTo(feet)<2.3f)yield return (a.F,a.K.At,a.K.Yaw,Vector2.Zero,null);
        if(ep!=null)foreach(var (nama,f) in epOrang)if(f.Visible&&nama!="Citra"&&D(f).DistanceSquaredTo(feet)<2.3f)yield return (f,D(f),f.Rotation.Y,Vector2.Zero,null);
    }
    private float ragaDesak; // how long he has been leaning on somebody
    private Vector2 RagaHalang(Vector2 step,float dt){
        ragaJeda=Max(0,ragaJeda-dt);if(step==Vector2.Zero||dt<=0||DiAtas||Indoors||naikDi!=null){ragaDesak=Max(0,ragaDesak-dt);return step;}
        var laju=step/dt;bool tertahan=false;
        for(int pass=0;pass<3;pass++){
            var kini=RagaSaya(feet);var nanti=RagaSaya(feet+step);float dalam=-1e-4f;Vector2 arah=default;Kendaraan? k=null;(Figure F,Vector2 At,float Yaw,Vector2 V,Passer? N)? o=null;
            foreach(var v in trafik){
                if(!v.Active||v.At.DistanceSquaredTo(feet)>16)continue;float g=RagaCelahRoda(v,v.F,v.R,nanti,out var n);
                if(g<dalam&&g<RagaCelahRoda(v,v.F,v.R,kini,out _)-1e-5f){dalam=g;arah=-n;k=v;o=null;}}
            if(ragaDesak<2.5f)foreach(var p in RagaDekat()){ // squeezed for long, he turns sideways and slips by
                var dia=RagaOrang(p.F,p.At,p.Yaw);float g=RagaCelah(nanti,dia,out var n);
                if(g<dalam&&g<RagaCelah(kini,dia,out _)-1e-5f){dalam=g;arah=n;o=p;k=null;}}
            if(k==null&&o==null)break;
            if(pass==0){
                if(k!=null&&LlTabrakPemain(k,laju))return Vector2.Zero;
                if(o is {} p){tertahan=true;RagaSenggol(p.F,p.N,arah,(laju-p.V).Dot(arah));if(pemainDorong!=Vector2.Zero)return Vector2.Zero;
                    if(ragaDesak>.7f&&p.N is {} n){if(n.Stationary){if(n.Station!=null){n.Station=null;LlGabung(n);}else RagaBeriJalan(n);}else n.NextWalkProbe=0;}}
            }
            step-=arah*Max(0,step.Dot(arah));
        }
        ragaDesak=tertahan?ragaDesak+dt:Max(0,ragaDesak-dt*2);
        return step;
    }
    // Somebody standing in the way steps aside for him.
    private void RagaBeriJalan(Passer p){
        if(p.Geser!=null||p.Kendali!=null)return;var at=LlDi(p);var u=feet.DirectionTo(at);var o=u.Orthogonal();
        foreach(float d in stackalloc float[]{.5f,-.5f,.8f,-.8f,1.2f,-1.2f}){var q=at+o*d;if(!CanWalkLuar(q)||!LlKosong(q,at))continue;p.Geser=q;p.Kaki??=new(p.Actor);p.Kaki.At=at;p.Kaki.Yaw=p.Actor.Rotation.Y;return;}
    }
    // The other side of it: a walker whose next step would press into Arka.
    private Vector2 RagaTahan(Passer p,Vector2 lama,Vector2 ke,float dt){
        if(dt<=0||DiAtas||Indoors||naikDi!=null||ke.DistanceSquaredTo(feet)>1)return ke;
        var saya=RagaSaya(feet);float yaw=p.Actor.Rotation.Y;float g=RagaCelah(saya,RagaOrang(p.Actor,ke,yaw),out var n);
        if(g>=0||g>=RagaCelah(saya,RagaOrang(p.Actor,lama,yaw),out _)-1e-5f)return ke;
        RagaSenggol(p.Actor,p,n,(ragaV-(ke-lama)/dt).Dot(n));
        var s=ke-lama;return lama+s-n*Min(0,s.Dot(n));
    }

    // ---- posture ------------------------------------------------------------
    private const float JalanArka=1.30f,LariArka=2.30f; // the lane's own walkers do .86-1.36, its running children 2.3
    private Vector2 ragaV;private float ragaFase,ragaBlend,ragaPutar;private int ragaSikap=-1;
    // Legs follow the ground really covered; the trunk follows the eyes.
    private void RagaPose(float dt,Vector2 dir,bool lari,Vector2 awal){
        var f=(Figure)walker;var geser=feet-awal;float tempuh=geser.Length();ragaV=dt>0&&tempuh<.5f?geser/dt:Vector2.Zero;
        if(pemainJatuh>0){RagaRebahkan(f);ragaSikap=2;return;}
        bool jalan=dir!=Vector2.Zero&&tempuh>.12f*dt;float mundur=1;
        if(firstPerson){
            float mata=Mathf.Wrap(lookYaw+PI,-PI,PI),selisih=0;
            if(dir!=Vector2.Zero){selisih=Mathf.AngleDifference(mata,Atan2(dir.X,dir.Y));if(Abs(selisih)>1.75f){mundur=-1;selisih=Mathf.Wrap(selisih+PI,-PI,PI);}selisih=Mathf.Clamp(selisih,-.75f,.75f);}
            float kini=walker.Rotation.Y,beda=Mathf.AngleDifference(kini,mata+selisih);
            // Standing still the feet stay put until the neck has turned far enough.
            if(dir==Vector2.Zero){if(Abs(beda)>.95f)ragaPutar=1;else if(Abs(beda)<.12f)ragaPutar=0;}else ragaPutar=1;
            if(ragaPutar>0)kini+=beda*Min(1,dt*(dir==Vector2.Zero?5:9));
            float leher=Mathf.AngleDifference(kini,mata);if(Abs(leher)>1.25f)kini=mata-Mathf.Sign(leher)*1.25f;
            walker.Rotation=new(0,kini,0);
        }else if(dir!=Vector2.Zero)walker.Rotation=new(0,Atan2(dir.X,dir.Y),0);
        int sikap=jalan?lari?3:1:0;if(sikap!=ragaSikap){f.IngatSikap();ragaBlend=1;ragaSikap=sikap;}
        ragaFase+=mundur*tempuh/f.LangkahMeter;walkPhase=Abs(ragaFase);
        f.Pose(jalan?lari?Activity.Run:Activity.Walk:Activity.Stand,jalan?ragaFase:idleTime);
        if(!jalan&&ragaPutar>0&&dir==Vector2.Zero){ragaFase+=dt*.25f;f.Melangkah(ragaFase);}
        if(ragaTersentak>0){ragaTersentak=Max(0,ragaTersentak-dt);f.Terkejut(Sin(PI*Min(1,ragaTersentak/.45f))*.7f);}
        if(ragaBlend>0){ragaBlend=Max(0,ragaBlend-dt/.22f);f.SisaSikap(ragaBlend);}
        if(firstPerson)f.Menoleh(Mathf.AngleDifference(walker.Rotation.Y,lookYaw+PI),-lookPitch);
    }
    // Down along the push, a moment on the ground, up again over the knees.
    private void RagaRebahkan(Figure f){
        float t=(1-pemainJatuh)*ragaLama,jatuh=.42f,bangun=ragaLama-1.05f,tinggi=WalkingPoint().Y,s=ragaTelungkup?1:-1,u;float yaw=ragaTelungkup?Atan2(ragaKe.X,ragaKe.Y):Atan2(-ragaKe.X,-ragaKe.Y);
        yaw=Mathf.LerpAngle(ragaYawAwal,yaw,Halus(0,.22f,t));
        if(t<bangun){u=Halus(0,jatuh,t);if(ragaSempit){f.Berdiri(u,.35f*u,idleTime);u=0;}else{f.Terkapar(idleTime);if(u<1)f.Terkejut(1-u);}}
        else{float b=(t-bangun)/1.05f;if(!ragaBangkit){ragaBangkit=true;f.IngatSikap();}if(b<.5f){f.Meringkuk(idleTime);u=ragaSempit?0:1-Halus(0,.5f,b);}else{u=0;f.Berdiri(1-Halus(.5f,1,b),.30f*(1-Halus(.6f,1,b)),idleTime);if(firstPerson)yaw=Mathf.LerpAngle(yaw,lookYaw+PI,Halus(.5f,1,b));}}
        if(t<bangun)ragaBangkit=false;else f.SisaSikap(1-Halus(0,.45f,t-bangun));
        float lompat=t<jatuh?ragaRebahT*Sin(PI*t/jatuh):0;
        walker.Transform=new(new Basis(Vector3.Up,yaw)*new Basis(Vector3.Right,s*u*1.52f),new(feet.X,tinggi+.115f*u+lompat,feet.Y));
    }

    // ---- the eye ------------------------------------------------------------
    private Vector3 ragaLeher;private bool ragaLeherAda;private Quaternion ragaMiring=Quaternion.Identity;
    private void RagaLeher(float dt){
        var f=(Figure)walker;var ke=f.Leher()-walker.Position;bool jatuh=pemainJatuh>0;
        // The head is held steadier than the hips: most of the bounce is damped.
        ragaLeher=ragaLeherAda?ragaLeher.Lerp(ke,1-Exp(-dt/(jatuh?.03f:.11f))):ke;ragaLeherAda=true;
        var tegak=walker.Basis.Y.Normalized();var q=tegak.Y>.9999f?Quaternion.Identity:new Quaternion(Vector3.Up,tegak);
        ragaMiring=Quaternion.Identity.Slerp(q,jatuh?.55f:1).Normalized();
    }
    private Vector3 RagaMata(){
        float h=RagaTinggi;var leher=ragaLeherAda?ragaLeher:Vector3.Up*(.848f*h);
        // The skull turns on the neck, so looking down carries the eye forward.
        var o=new Basis(Vector3.Up,lookYaw)*(new Basis(Vector3.Right,lookPitch*.62f)*new Vector3(0,.087f*h,-.082f*h));
        var p=walker.Position+leher+ragaMiring*o;float lantaiY=walker.Position.Y+.13f;if(p.Y<lantaiY)p.Y=lantaiY;return p;
    }
}
