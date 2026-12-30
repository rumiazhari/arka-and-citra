using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// People around the wheels: riders in contact with their machine, getting on
// and off, running the errand on foot; walkers who judge the time left before
// a vehicle reaches them and step aside, or are too late.
public partial class PainterlyBenchmark
{
    private sealed class Kaki(Figure f){public readonly Figure F=f;public Vector2 At;public float Yaw,Fase,Macet,Umur;public Vector2 Tuju=new(-999,-999);public readonly List<Vector2> Jalur=new();}
    private sealed class Awak(Figure f,int i){public readonly Figure F=f;public readonly int I=i;public readonly Kaki K=new(f);public bool Darat,Ada=true;public int Pintu;public float U,T;public Transform3D Asal;public int Langkah;public Passer? P;}
    private sealed class Ucapan(Label3D l){public readonly Label3D L=l;public Node3D? Siapa;public float Sisa,Tinggi;}
    private readonly List<Ucapan> llUcapan=new();private readonly List<AudioStreamPlayer3D> llCorong=new();private int llCorongKe;private readonly AudioStreamWav?[] llTin=new AudioStreamWav?[3];
    private (int I,int J,float W)[] llRuas=[],llRuasMobil=[];

    private void LlMulai(){
        foreach(var v in trafik)v.Awak=v.Crew.Select((f,i)=>new Awak(f,i)).ToArray();
        for(int i=0;i<9;i++){var l=new Label3D{Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,PixelSize=.0030f,FontSize=56,OutlineSize=16,Modulate=new Color("#fff6da"),OutlineModulate=new Color("#1a1410"),Visible=false,NoDepthTest=true,RenderPriority=8,OutlineRenderPriority=7};world.AddChild(l);llUcapan.Add(new(l));}
        LlParkirMulai();foreach(float need in trafik.Select(v=>v.Need).Distinct())LlJaring(need);
    }
    // Where people and wheels are drawn from: street area, weighted by shop fronts.
    private void LlHitungRuas(){
        var toko=around.Where(h=>h.Use>0).Select(h=>h.Door).ToArray();float s=0,c=0;var a=new List<(int,int,float)>();var b=new List<(int,int,float)>();
        foreach(var (i,j) in nearbyStreets){var p=junctions[i].Point;var q=junctions[j].Point;var m=(p+q)*.5f;float len=p.DistanceTo(q),w=LebarRuas(i,j);int n=0;foreach(var t in toko)if(t.DistanceSquaredTo(m)<81&&++n>5)break;
            s+=len*Pow(Mathf.Clamp(w,.8f,6),.8f)*(1+.45f*n);a.Add((i,j,s));if(w>=3.7f){c+=len;b.Add((i,j,c));}}
        llRuas=a.ToArray();llRuasMobil=b.ToArray();
    }
    private (int I,int J,float W) LlRuasAcak(int kelas){
        var r=kelas==1&&llRuasMobil.Length>0?llRuasMobil:llRuas;float x=(float)rng.NextDouble()*r[^1].W;int lo=0,hi=r.Length-1;while(lo<hi){int m=(lo+hi)/2;if(r[m].W<x)lo=m+1;else hi=m;}return r[lo];
    }
    private static Vector2 LlDi(Passer p)=>new(p.Actor.Position.X,p.Actor.Position.Z);

    // ---- words and horns ----------------------------------------------------
    private void LlUcap(Node3D siapa,string kata,float lama=2.2f,float tinggi=1.92f){
        if(siapa.GlobalPosition.DistanceSquaredTo(walker.Position)>19*19)return;
        var u=llUcapan.FirstOrDefault(x=>x.Siapa==siapa)??llUcapan.FirstOrDefault(x=>x.Siapa==null)??llUcapan.MinBy(x=>x.Sisa)!;u.Siapa=siapa;u.Sisa=lama;u.Tinggi=tinggi;u.L.Text=kata;
    }
    private void LlUcapLangkah(float dt){
        foreach(var u in llUcapan){if(u.Siapa==null)continue;u.Sisa-=dt;if(u.Sisa<=0||!IsInstanceValid(u.Siapa)||!u.Siapa.IsVisibleInTree()){u.Siapa=null;u.L.Visible=false;continue;}
            u.L.Position=u.Siapa.GlobalPosition+Vector3.Up*u.Tinggi;u.L.Visible=u.L.Position.DistanceSquaredTo(walker.Position)<17*17;var c=u.L.Modulate;c.A=Min(1,u.Sisa*3);u.L.Modulate=c;}
    }
    private void LlBunyi(Kendaraan v){
        if(v.At.DistanceSquaredTo(feet)>26*26||v.Jenis==Roda.Gerobak)return;int k=v.Mobil?1:v.Jenis is Roda.Sepeda or Roda.Becak?2:0;
        if(llTin[k]==null){const int rate=22050;int n=(int)(rate*(k==1?.42f:k==0?.24f:.7f));var d=new byte[n*2];
            for(int i=0;i<n;i++){float t=i/(float)rate,s;if(k==2){float u=t%.16f;s=(Sin(Tau*2350*t)+.6f*Sin(Tau*3890*t))*Exp(-u*22)*Exp(-t*3);}
                else{float f1=k==1?355:470,f2=k==1?440:560,e=Min(1,Min(t,n/(float)rate-t)*90);s=0;for(int h=1;h<6;h+=2)s+=(Sin(Tau*f1*h*t)+Sin(Tau*f2*h*t))/h;s*=.42f*e;}
                short q=(short)Mathf.Clamp(s*8000,-32000,32000);d[2*i]=(byte)q;d[2*i+1]=(byte)(q>>8);}
            llTin[k]=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=rate,Data=d};}
        if(llCorong.Count==0)for(int i=0;i<4;i++){var p=new AudioStreamPlayer3D{MaxDistance=32,UnitSize=3.2f,VolumeDb=-9};world.AddChild(p);llCorong.Add(p);}
        var c=llCorong[llCorongKe++%4];c.Position=GroundAt(v.At,1);c.Stream=llTin[k];c.PitchScale=.92f+.16f*Acak(trafik.IndexOf(v),61);c.Play();
    }

    // ---- walking on one's own feet -----------------------------------------
    private void LlTaruhOrang(Kaki k){k.F.Position=new(k.At.X,BrgAlas(k.At,0),k.At.Y);k.F.Rotation=new(0,k.Yaw,0);}
    private bool LlKosong(Vector2 q,Vector2 dari,bool rute=false){
        foreach(var o in llRintang){if(rute&&!o.Orang&&(o.K==null||o.K.Speed<.1f))continue;float a=o.P.DistanceSquaredTo(dari);if(a<.0025f&&o.Orang)continue;float r=o.R+(o.K!=null&&!o.Orang?.17f:.15f);float b=o.P.DistanceSquaredTo(q);if(b<r*r&&b<a)return false;}return true;
    }
    private static readonly float[] llBelok=[0,.5f,-.5f,1.0f,-1.0f,1.5f,-1.5f,2.1f,-2.1f];
    private bool LlPergi(Kaki k,Vector2 ke,float dt,float laju,bool pincang=false,bool bawa=false){
        float sisa=ke.DistanceTo(k.At);if(sisa<.07f){k.At=ke;k.Macet=0;k.Jalur.Clear();return true;}
        // Plan once around walls, machines and goods; again if the goal moves or progress stops.
        k.Umur+=dt;if(k.Tuju.DistanceSquaredTo(ke)>.09f||k.Jalur.Count==0||k.Macet>.8f&&k.Umur>1.2f){k.Tuju=ke;k.Umur=0;LlCariJalan(k,ke);}
        while(k.Jalur.Count>1&&k.Jalur[0].DistanceSquaredTo(k.At)<.035f)k.Jalur.RemoveAt(0);
        var d=k.Jalur[0]-k.At;float l=d.Length();if(l<1e-4f){k.Jalur.RemoveAt(0);return false;}
        d/=l;float langkah=Min(l,laju*dt);var arah=d;bool bebas=k.Macet>2.2f;
        if(!bebas)foreach(float s in llBelok){var u=d.Rotated(s);var q=k.At+u*Min(l,.30f);if((s==0||CanWalkBebas(q))&&LlKosong(q,k.At,s==0)){arah=u;bebas=true;break;}}
        var lama=k.At;if(bebas)k.At+=arah*langkah;
        // Time without getting closer along the route counts as stuck.
        if(k.Jalur[0].DistanceTo(k.At)<l-langkah*.5f)k.Macet=k.Macet>2.2f&&k.Macet<3.4f?k.Macet+dt:k.Macet>=3.4f?0:Max(0,k.Macet-dt);else k.Macet+=dt;
        k.Yaw=Mathf.LerpAngle(k.Yaw,Atan2(arah.X,arah.Y),Min(1,dt*8));LlTaruhOrang(k);
        if(bebas){k.Fase+=langkah/k.F.LangkahMeter;if(pincang)k.F.Pincang(k.Fase);else k.F.Melangkah(k.Fase);if(!bawa)k.F.SembunyikanAlat();}else k.F.Berdiri(0,.04f,idleTime);
        return false;
    }
    // A* on a 22 cm grid. Machines and goods cost dearly rather than block, so a
    // rider boxed in at the kerb still squeezes out; walls do block.
    private readonly Dictionary<Vector2I,(float G,Vector2I Dari)> llPetak=new();private readonly PriorityQueue<Vector2I,float> llPetakAntre=new();private readonly List<(Vector2 P,float R,float C)> llPetakHalang=new();
    private void LlCariJalan(Kaki k,Vector2 ke){
        const float g=.22f;k.Jalur.Clear();float jauh=k.At.DistanceTo(ke);
        if(jauh>.35f&&jauh<11){
            llPetak.Clear();llPetakAntre.Clear();llPetakHalang.Clear();var tengah=(k.At+ke)*.5f;float jari=jauh*.5f+2.2f;
            foreach(var o in llRintang)if(o.P.DistanceSquaredTo(tengah)<(jari+.6f)*(jari+.6f)&&!(o.Orang&&o.P.DistanceSquaredTo(k.At)<.0025f)&&(!o.Orang||o.V.LengthSquared()<.04f))llPetakHalang.Add((o.P,o.R+.19f,o.Orang?2.5f:9));
            foreach(var o in brgAktif)if(o.Lantai==0&&o.Paku==null&&!o.Hilang&&brgData[o.Jenis].R>.12f&&brgData[o.Jenis].Lapis!=FsHelai&&o.Di.DistanceSquaredTo(tengah)<(jari+.6f)*(jari+.6f))llPetakHalang.Add((o.Di,brgData[o.Jenis].R+.15f,6));
            Vector2I S(Vector2 p)=>new(Mathf.RoundToInt((p.X-k.At.X)/g),Mathf.RoundToInt((p.Y-k.At.Y)/g));Vector2 P(Vector2I c)=>k.At+new Vector2(c.X,c.Y)*g;
            var akhir=S(ke);llPetak[default]=(0,default);llPetakAntre.Enqueue(default,0);bool sampai=false;
            for(int n=0;n<1600&&llPetakAntre.TryDequeue(out var c,out _);n++){
                if(c==akhir){sampai=true;break;}var dari=llPetak[c];
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                    if(x==0&&y==0)continue;var m=c+new Vector2I(x,y);var p=P(m);if(p.DistanceSquaredTo(tengah)>jari*jari)continue;
                    float biaya=x!=0&&y!=0?1.414f:1;foreach(var h in llPetakHalang)if(h.P.DistanceSquaredTo(p)<h.R*h.R){biaya+=h.C;break;}
                    float nilai=dari.G+biaya;if(llPetak.TryGetValue(m,out var ada)&&ada.G<=nilai+.001f)continue;if(m!=akhir&&!CanWalkBebas(p))continue;
                    llPetak[m]=(nilai,c);llPetakAntre.Enqueue(m,nilai+(akhir-m).Length());
                }
            }
            if(sampai){
                for(var c=akhir;c!=default;c=llPetak[c].Dari)k.Jalur.Add(P(c));k.Jalur.Reverse();
                // Cut the corners the grid put in.
                for(int i=0;i+2<k.Jalur.Count;){var a=k.Jalur[i];var b=k.Jalur[i+2];bool lurus=true;int n=(int)(a.DistanceTo(b)/.12f)+1;for(int t=0;t<=n&&lurus;t++){var q=a.Lerp(b,t/(float)n);if(!CanWalkBebas(q))lurus=false;else foreach(var h in llPetakHalang)if(h.P.DistanceSquaredTo(q)<h.R*h.R){lurus=false;break;}}if(lurus)k.Jalur.RemoveAt(i+1);else i++;}
                k.Jalur[^1]=ke;return;
            }
        }
        k.Jalur.Add(ke);
    }
    private void LlHadap(Kaki k,Vector2 ke,float dt,float cepat=7){var d=ke-k.At;if(d.LengthSquared()>1e-4f)k.Yaw=Mathf.LerpAngle(k.Yaw,Atan2(d.X,d.Y),Min(1,dt*cepat));LlTaruhOrang(k);}
    private static Vector3 LlMuka(Figure f,float maju,float samping,float tinggi)=>f.GlobalTransform*new Vector3(samping,tinggi*f.Tinggi,maju);
    private void LlBicara(Kaki k,float t,Vector3 lihat){var f=k.F;f.Berdiri(0,.03f,t);f.Lihat(lihat,.8f);float g=Max(0,Sin(t*1.1f+f.Person.Id));for(int i=0;i<2;i++){float s=i*2-1;f.Raih(i,LlMuka(f,.30f+.05f*Sin(t*3+i),s*.14f,.66f+.05f*Sin(t*2.2f+i)),g*(i==0?.9f:.55f));}}
    // Quarrel: weight forward, one arm stabs at the other, the other hand opens.
    private void LlMarah(Kaki k,float t,Vector3 lihat,bool bicara){
        var f=k.F;f.Rasa(Mood.Angry);float s=Pow(Max(0,Sin(t*4.6f)),2);f.Berdiri(0,bicara?.13f+.05f*s:-.03f,t*1.6f);f.Lihat(lihat,.95f);
        if(bicara){f.Raih(0,LlMuka(f,.36f+.13f*s,-.07f,.74f+.05f*s),1);f.Raih(1,LlMuka(f,.20f,.30f+.05f*s,.62f+.05f*Sin(t*3)),.9f);}
        else{f.Raih(0,LlMuka(f,.10f,-.17f,.53f),1);f.Raih(1,LlMuka(f,.10f,.17f,.53f),1);} // hands on hips, waiting to answer
    }

    // ---- on the machine -----------------------------------------------------
    private static float Halus(float a,float b,float x){x=Mathf.Clamp((x-a)/(b-a),0,1);return x*x*(3-2*x);}
    private Vector3 LlInjakan(Kendaraan v,int i)=>v.Engkol!=null?v.Engkol.Transform*new Vector3(i==0?-.135f:.135f,i==0?.187f:-.153f,0):v.Pijakan[i];
    private Vector3 LlGagang(Kendaraan v,int i)=>(v.Stang?.Transform??v.Kemudi?.Transform??Transform3D.Identity)*v.Pegang[i];
    private void LlKembali(Kendaraan v,Awak a){
        a.F.TopLevel=false;a.Darat=false;a.U=0;a.T=0;a.Langkah=0;a.K.Macet=0;if(a.P!=null){LlLepas(a.P);a.P=null;}if(v.Paket!=null){v.Terkirim=false;v.Paket.TopLevel=false;v.Paket.Visible=true;v.Paket.Transform=new(Basis.Identity,v.Mobil?new(.20f,1.22f,-1.62f):new(0,.845f,-.62f));}
        a.Ada=a.I==0||v.Penumpang;a.F.Visible=a.Ada;a.F.Rotation=Vector3.Zero;LlDuduk(v,a,0);
    }
    private int LlSisi(Kendaraan v)=>v.Mobil?-1:v.Kini==Tahap.Celaka||v.Tuju==null?1:v.S>.02f?-1:1;
    // Pelvis and soles through seat -> astride one foot -> standing beside.
    private void LlDuduk(Kendaraan v,Awak a,float u){
        var f=a.F;var seat=v.Sadel[Math.Min(a.I,v.Sadel.Length-1)];var X=v.Root.GlobalTransform;float hip=f.Pinggul,t=idleTime+a.I*3;
        if(v.Jenis==Roda.Gerobak){
            f.Position=seat;f.Rotation=Vector3.Zero;a.K.Fase+=v.Maju/f.LangkahMeter;if(v.Speed>.05f||v.Putar>0)f.Melangkah(a.K.Fase);else f.Berdiri(.04f,.06f,t);f.Bungkuk(.12f+.12f*Min(1,v.Speed));
            for(int i=0;i<2;i++)f.Raih(i,X*v.Pegang[i]);return;}
        bool becakTamu=v.Jenis==Roda.Becak&&a.I==1;int sisi=becakTamu?0:LlSisi(v);
        float b=v.RodaDua&&a.I==0?v.Berhenti:0;
        var P0=seat+new Vector3(.05f*b,f.DudukTebal-.015f*b,.05f*b);Vector3 P1,P2;
        if(becakTamu){P1=new(0,hip*.93f,seat.Z+.50f);P2=new(0,hip,seat.Z+1.02f);}
        else if(v.Mobil){P1=new(-.80f,Lerp1(P0.Y,hip,.45f),seat.Z+.20f);P2=new(-1.22f,hip,seat.Z+.12f);}
        else{P1=new(sisi*.24f,Max(hip,seat.Y+.03f),seat.Z);P2=new(sisi*(v.Jenis==Roda.Becak?.62f:.56f),hip,seat.Z);}
        var pelvis=u<.5f?P0.Lerp(P1,Halus(0,.5f,u)):P1.Lerp(P2,Halus(.5f,1,u));
        f.Position=pelvis-Vector3.Up*hip;f.Rotation=Vector3.Zero;
        float gerak=Sin(PI*u);float condong=v.Mobil?-.06f:a.I>0?.10f:v.Jenis==Roda.Becak?.46f:(v.Engkol!=null?.34f:.20f)+.34f*Abs(v.Setir);
        // Short arms: the trunk leans just far enough for the farther hand to close.
        for(int n=0;n<4;n++){
            f.Menunggang(condong*(1-u)+(v.Mobil?.62f:.26f)*gerak,t,.20f*Sin(t*.37f)*Sin(t*.21f)*(1-u));
            if(a.I>0||u>0)break;float kurang=0;for(int i=0;i<2;i++)kurang=Max(kurang,f.Bahu(i).DistanceTo(X*LlGagang(v,i))-f.Jangkauan);
            if(kurang<=.004f)break;condong=Min(.95f,condong+(kurang+.004f)/(.26f*f.Tinggi));
        }
        for(int i=0;i<2;i++){
            float s=i*2-1;Vector3 awal=becakTamu?new(s*.10f,.43f,.80f):a.I==1?v.Pijakan[i]+new Vector3(0,.02f,-.30f):LlInjakan(v,i);float jinjit=0;
            if(b>0&&i==1){awal=awal.Lerp(new(.27f,.0f,seat.Z+.10f),b);jinjit=.55f*b;}
            Vector3 kaki;
            if(u<=0)kaki=awal;
            else if(becakTamu){float q=Halus(i==0?.05f:.45f,i==0?.5f:.95f,u);kaki=awal.Lerp(new(s*.10f,0,seat.Z+1.02f),q)+Vector3.Up*.12f*Sin(PI*q);}
            else if(v.Mobil){float q=Halus(i==0?.12f:.45f,i==0?.45f:.85f,u);kaki=awal.Lerp(new(i==0?-1.10f:-1.16f+.12f,0,seat.Z+.12f),q)+Vector3.Up*.16f*Sin(PI*q);if(u>.85f)kaki=kaki.Lerp(new(-1.22f+s*.09f,0,seat.Z+.12f),Halus(.85f,1,u));}
            else if(i==(sisi>0?1:0)){float q=Halus(0,.20f,u);kaki=awal.Lerp(new(sisi*.43f,0,seat.Z+.06f),q);jinjit*=1-q;float w=Halus(.74f,1,u);kaki=kaki.Lerp(new(P2.X+s*.09f,0,seat.Z),w)+Vector3.Up*.07f*Sin(PI*w);}
            else{ // the other leg swings back over the tail
                float q=Halus(.18f,.74f,u);Vector3 k1=new(-sisi*.20f,.72f,seat.Z-.42f),k2=new(sisi*.12f,seat.Y+.17f,seat.Z-.66f),k3=new(sisi*.29f,0,seat.Z-.02f);
                kaki=q<.35f?awal.Lerp(k1,q/.35f):q<.62f?k1.Lerp(k2,(q-.35f)/.27f):k2.Lerp(k3,(q-.62f)/.38f).Lerp(new(P2.X+s*.09f,0,seat.Z),Halus(.82f,1,u));jinjit=.35f*Sin(PI*q);}
            f.Pijak(i,X*kaki,jinjit);
        }
        for(int i=0;i<2;i++){
            float s=i*2-1;if(becakTamu){f.Raih(i,X*new Vector3(s*.13f,seat.Y+.19f,seat.Z+.20f),1-Halus(.1f,.4f,u));continue;}
            if(a.I==1){f.Raih(i,X*new Vector3(s*.17f,seat.Y+.20f,v.Sadel[0].Z+.02f),1-Halus(.25f,.55f,u));continue;}
            float lepas=v.Mobil?1-Halus(.05f,.3f,u):i==(sisi>0?0:1)?1-Halus(.50f,.80f,u):1-Halus(.82f,1,u);f.Raih(i,X*LlGagang(v,i),lepas);
        }
        static float Lerp1(float x,float y,float w)=>x+(y-x)*w;
    }
    private Vector2 LlTumpu(Kendaraan v,Awak a){var f=v.Sadel[Math.Min(a.I,v.Sadel.Length-1)];var p=v.Root.GlobalTransform*(v.Jenis==Roda.Becak&&a.I==1?new Vector3(0,0,f.Z+1.02f):v.Mobil?new(-1.22f,0,f.Z+.12f):v.Jenis==Roda.Gerobak?f:new(LlSisi(v)*(v.Jenis==Roda.Becak?.62f:.56f),0,f.Z));return new(p.X,p.Z);}
    private bool LlTurunkan(Kendaraan v,Awak a,float dt,float lama=1.35f){
        if(a.Darat)return true;a.U=Min(1,a.U+dt/lama);if(a.U<1&&v.Jenis!=Roda.Gerobak)return false;
        a.K.At=LlTumpu(v,a);a.K.Yaw=v.Heading;a.K.Macet=0;a.F.TopLevel=true;a.Darat=true;a.U=1;LlTaruhOrang(a.K);a.F.Berdiri(0,.03f,idleTime);return true;
    }
    private bool LlNaikkan(Kendaraan v,Awak a,float dt,float lama=1.3f){
        if(a.Darat){
            var ke=v.Rebah>.01f?LlTumpu(v,a)+v.Arah.Orthogonal()*.30f*v.Rebah:LlTumpu(v,a);if((v.Jatuh||v.Rebah<=.01f)&&!LlPergi(a.K,ke,dt,1.35f))return false;
            if(a.I==0&&(v.Jatuh||v.Rebah>.01f)){ // heave the fallen bike up by its bars
                v.Jatuh=false;a.K.At=ke;a.K.Yaw=Mathf.LerpAngle(a.K.Yaw,v.Heading-PI/2,Min(1,dt*8));LlTaruhOrang(a.K);a.F.Berdiri(.62f*v.Rebah,.18f+.50f*v.Rebah,idleTime);
                a.F.Raih(0,v.Root.GlobalTransform*new Vector3(.12f,.86f,-.30f),1);a.F.Raih(1,v.Root.GlobalTransform*LlGagang(v,1),1);return false;}
            a.K.Yaw=Mathf.LerpAngle(a.K.Yaw,v.Heading,Min(1,dt*9));LlTaruhOrang(a.K);a.F.Berdiri(0,.05f,idleTime);if(Abs(Mathf.AngleDifference(a.K.Yaw,v.Heading))>.10f)return false;
            a.Darat=false;a.F.TopLevel=false;a.U=v.Jenis==Roda.Gerobak?0:1;}
        a.U=Max(0,a.U-dt/lama);return a.U<=0;
    }
    private void LlTampil(Kendaraan v,float dt){
        float jauh=v.At.DistanceSquaredTo(feet);var u=v.R.DirectionTo(v.F);v.Berhenti=Mathf.MoveToward(v.Berhenti,v.Speed<.18f&&v.Putar<=0?1:0,dt*(v.Speed<.18f?3.2f:2.4f));
        float yf,yr;if(jauh<20*20){yf=BrgPijak(v.F);yr=BrgPijak(v.R);}else{yf=Grade(v.F)+.05f;yr=Grade(v.R)+.05f;}
        if(dt==0||Abs(v.Yf-yf)>.6f){v.Yf=yf;v.Yr=yr;}else{float c=dt*(1.0f+v.Speed*1.6f)*.35f;v.Yf=Mathf.MoveToward(v.Yf,yf,c);v.Yr=Mathf.MoveToward(v.Yr,yr,c);}
        float s=v.Distance+v.From*1.7f,jolt=(.010f*Sin(s*5.1f)+.007f*Sin(s*11.3f))*Min(1,v.Speed*.6f),anjak=Atan2(v.Yf-v.Yr,v.Panjang);
        bool standar=v.RodaDua&&(v.Kini is Tahap.Turun or Tahap.Urus or Tahap.Naik)&&v.Tuju?.Apa is not (Urusan.Turunkan or Urusan.Jemput)&&v.Protes is not {Dorong:true};
        v.Miring=Mathf.MoveToward(v.Miring,standar&&v.RodaDua?.12f:0,dt*.35f);v.Rebah=Mathf.MoveToward(v.Rebah,v.Jatuh?1:0,dt*(v.Jatuh?2.2f:.8f));
        var o=v.R-u*v.Zr;v.Root.Position=new(o.X,v.Yr+(v.Yf-v.Yr)*(-v.Zr/v.Panjang)+.006f+Max(0,jolt)+.10f*v.Rebah,o.Y);v.Root.Rotation=new(-anjak+jolt*1.2f,v.Heading,-(v.Roll+v.Miring+1.32f*v.Rebah*v.Rebah));
        foreach(var w in v.Wheels)w.RotateX(v.Maju/v.Radius);if(v.Stang!=null)v.Stang.Rotation=new(0,Mathf.Clamp(v.Setir,-.48f,.48f),0);foreach(var p in v.Poros)p.Rotation=new(0,v.Setir,0);
        // Springs: the body dips under braking and leans out of a bend while the wheels stay down.
        float angguk=Mathf.Clamp(-v.Akses*.0085f,-.022f,.036f),limbung=Mathf.Clamp(-v.Speed*v.Speed*Tan(v.Setir)/v.Panjang*.012f,-.03f,.03f);
        if(v.Rangka!=null){v.Rangka.Rotation=v.Rangka.Rotation.Lerp(new(angguk+jolt*.5f,0,limbung),Min(1,dt==0?1:dt*7));
            v.LampuRem!.Visible=v.Rem;v.LampuMundur!.Visible=v.Kini==Tahap.Jalan&&(v.Mundur>0||v.Lm>.02f||v.Putar>0&&v.Gigi<0);bool kedip=Mathf.PosMod(idleTime+v.Need,.72f)<.40f,henti=v.Kini is Tahap.Turun or Tahap.Urus or Tahap.Naik||v.Tahan>0;
            v.LampuSein[0]!.Visible=kedip&&(henti||v.Sein>0||v.Putar>0&&v.Putaran>0);v.LampuSein[1]!.Visible=kedip&&(henti&&v.Tahan<=0||v.Sein<0||v.Putar>0&&v.Putaran<0);}
        else if(v.RodaDua)v.Root.Rotation+=new Vector3(angguk*.7f,0,0);
        if(v.PintuKiri!=null){v.BukaKiri=Mathf.MoveToward(v.BukaKiri,naikDi==v&&naikT<1?1:0,dt*2.6f);v.PintuKiri.Rotation=new(0,1.1f*v.BukaKiri,0);}
        LlBangkuTampil(v,dt);
        v.Engkol?.RotateX(v.Maju/v.Radius*.42f);if(v.Kemudi!=null)v.Kemudi.Basis=new Basis(Vector3.Right,Mathf.DegToRad(-28))*new Basis(Vector3.Back,-v.Setir*2.2f);
        if(v.Pintu!=null){bool buka=v.Awak.Any(a=>!a.Darat&&a.U>0||a.Darat&&a.K.At.DistanceSquaredTo(LlTumpu(v,a))<.25f);v.Buka=Mathf.MoveToward(v.Buka,buka?1:0,dt*3.4f);v.Pintu.Rotation=new(0,-1.15f*v.Buka,0);}
        bool dekat=dt==0||!firstPerson||jauh<24*24;
        foreach(var a in v.Awak){a.F.Visible=a.Ada;if(a.Ada&&!a.Darat&&(dekat||a.U>0))LlDuduk(v,a,a.U);}
        v.Maju=0;
    }
    private sealed partial class Kendaraan{public float Yf,Yr,Miring,Buka;public bool Jatuh,Terkirim;}

    // ---- the errand itself --------------------------------------------------
    private static readonly string[] kataAntar=["Paket, Bu!","Permisi… kiriman!","Galon, Pak!","Barangnya di sini ya!"],kataBeli=["Bang, kopi satu!","Beras sekilo, Bu.","Ada pulsa, Bang?","Rokok sebungkus."],kataJual=["Baksoo… bakso!","Mari, masih anget!","Yang manis, yang manis!"],kataNgetem=["Pasar, pasar! Kosong!","Ayo naik, Neng, berangkat!","Kali Anyar–Pasar!"];
    private void LlUrus(Kendaraan v,float dt){
        if(v.Kini is Tahap.Jalan or Tahap.Rapikan or Tahap.Celaka)return;
        var sopir=v.Awak[0];var tamu=v.Awak.Length>1?v.Awak[1]:null;var t=v.Tuju;if(t==null){v.Kini=Tahap.Jalan;return;}
        var apa=t.Apa;bool sopirTurun=apa is Urusan.Antar or Urusan.Belanja or Urusan.Bertamu or Urusan.Jualan;
        if(v.Kini==Tahap.Turun){
            if(v.Waktu<.35f&&dt>0)return;bool beres=true;
            if(tamu is {Ada:true}&&(apa==Urusan.Turunkan||sopirTurun))beres=LlTurunkan(v,tamu,dt==0?9:dt);
            if(beres&&sopirTurun)beres=LlTurunkan(v,sopir,dt==0?9:dt);
            if(!beres)return;v.Kini=Tahap.Urus;v.Waktu=0;foreach(var a in v.Awak){a.T=0;a.Langkah=0;}
            if(apa==Urusan.Jemput&&tamu!=null&&dt>0&&Tampak(t.Depan)){tamu.Langkah=1;tamu.Pintu=0;}else if(apa==Urusan.Jemput&&tamu!=null){tamu.K.At=t.Depan;tamu.K.Yaw=Atan2(t.Rumah!.Out.X,t.Rumah.Out.Y);tamu.K.Macet=0;tamu.F.TopLevel=true;tamu.Darat=true;tamu.Ada=true;LlTaruhOrang(tamu.K);tamu.F.Berdiri(0,.03f,idleTime);LlUcap(tamu.F,"Bang, sini!",1.8f);}
            return;
        }
        if(v.Kini==Tahap.Naik){
            bool ok=!sopirTurun||LlNaikkan(v,sopir,dt);if(tamu is {Ada:true}&&(tamu.Darat||tamu.U>0)){if(sopirTurun&&!ok){if(tamu.Darat){tamu.K.F.Berdiri(0,.03f,idleTime);}}else ok&=LlNaikkan(v,tamu,dt);}
            if(ok){llHitungAntar++;LlBerangkat(v);}return;
        }
        var rumah=t.Rumah!;var pintu=rumah.Door-rumah.Out*.12f;foreach(var a in v.Awak)a.T+=dt;
        void Selesai(){v.Kini=Tahap.Naik;v.Waktu=0;}
        // Companions wait beside the bike.
        if(sopirTurun&&tamu is {Darat:true}){LlHadap(tamu.K,sopir.K.At,dt,3);LlBicara(tamu.K,idleTime*.7f,sopir.F.GlobalPosition+Vector3.Up*1.4f);}
        var k=sopir.K;
        switch(apa){
            case Urusan.Antar:case Urusan.Belanja:case Urusan.Bertamu:{
                if(v.Dipanggil&&sopir.Langkah==5)sopir.T=999;else if(v.Dipanggil&&sopir.Langkah<5){sopir.Langkah=8;sopir.T=0;LlUcap(sopir.F,Pilih(["Iya, iya, maaf Pak!","Sebentar, saya geser!","Maaf, Bu… buru-buru tadi!"],v.Trip,88),2.4f);}
                bool paket=apa==Urusan.Antar&&v.Paket!=null&&!v.Terkirim;
                switch(sopir.Langkah){
                    case 0:{ // round to the tail for the load
                        if(!paket){sopir.Langkah=3;break;}
                        var g=v.Root.GlobalTransform*(v.Mobil?new Vector3(-.10f,0,-2.38f):new(LlSisi(v)*.50f,0,-.72f));var p=new Vector2(g.X,g.Z);if(!LlPergi(k,p,dt,1.2f))break;LlHadap(k,new(v.Paket!.GlobalPosition.X,v.Paket.GlobalPosition.Z),dt);if(sopir.T<.3f)break;sopir.Langkah=1;sopir.T=0;sopir.Asal=v.Paket.GlobalTransform;break;}
                    case 1:{float u=Halus(.35f,1.1f,sopir.T);k.F.Berdiri(.10f*(1-u),.35f*(1-u)+.04f,idleTime);LlTaruhOrang(k);var ke=LlBawa(k.F);v.Paket!.TopLevel=true;v.Paket.GlobalTransform=sopir.Asal.InterpolateWith(ke,u);LlGenggam(k.F,v.Paket,Halus(0,.35f,sopir.T));if(sopir.T>1.15f){sopir.Langkah=3;sopir.T=0;}break;}
                    case 3:if(LlPergi(k,t.Depan,dt,paket?1.05f:1.25f)){sopir.Langkah=4;sopir.T=0;LlUcap(k.F,Pilih(paket?kataAntar:apa==Urusan.Belanja?kataBeli:["Assalamualaikum…","Permisi…"],v.Trip+trafik.IndexOf(v),71),2.4f);}if(paket){v.Paket!.GlobalTransform=LlBawa(k.F);LlGenggam(k.F,v.Paket,1);}break;
                    case 4:LlHadap(k,rumah.Door,dt);
                        if(apa==Urusan.Bertamu){k.F.Berdiri(0,.05f,idleTime);k.F.Raih(0,new(pintu.X,k.F.Position.Y+1.35f+.03f*Sin(idleTime*22),pintu.Y),sopir.T<1.3f?.85f:0);if(sopir.T>1.5f){if(HuniMinta(rumah)==null){if(sopir.T>9){sopir.Langkah=9;sopir.T=0;}break;}sopir.Langkah=6;sopir.Pintu=0;sopir.T=0;}break;}
                        if(paket){float u=Halus(.4f,1.3f,sopir.T);k.F.Berdiri(.75f*Sin(PI*Halus(.2f,2.0f,sopir.T)),.18f*Sin(PI*Halus(.2f,2.0f,sopir.T)),idleTime);var lantaiPaket=new Transform3D(new Basis(Vector3.Up,k.Yaw),new Vector3(k.At.X,BrgAlas(k.At,0),k.At.Y)+k.F.GlobalBasis.Z*.36f);
                            v.Paket!.GlobalTransform=LlBawa(k.F).InterpolateWith(lantaiPaket,u);LlGenggam(k.F,v.Paket,1-Halus(1.3f,1.7f,sopir.T));if(sopir.T<2)break;}
                        LlBicara(k,idleTime*1.3f+v.Trip,GroundAt(rumah.Door,1.45f));if(sopir.T>(apa==Urusan.Belanja?9:5)+(apa==Urusan.Belanja?14:4)*Acak(v.Trip,72)){sopir.Langkah=9;sopir.T=0;if(paket)v.Terkirim=true;}break;
                    case 6: // the household lets the guest in, and the door shuts
                        if(HuniTamuMasuk(rumah,k,ref sopir.Pintu,ref sopir.T,dt)&&(rumah.Buka<.02f||HuniDi(rumah)==null)){sopir.Ada=false;sopir.Langkah=5;sopir.T=0;}break;
                    case 5:HuniMinta(rumah);if(sopir.T>22+45*Acak(v.Trip,73)&&visitPlan?.Home!=rumah){sopir.Ada=true;sopir.Langkah=7;sopir.T=0;}break;
                    case 7:if(HuniTamuKeluar(rumah,k,t.Depan,ref sopir.Pintu,dt)){sopir.Langkah=9;sopir.T=0;}break;
                    case 8:if(paket){v.Paket!.TopLevel=false;v.Paket.Transform=new(Basis.Identity,v.Mobil?new(.20f,1.22f,-1.62f):new(0,.845f,-.62f));}goto case 9;
                    case 9:sopir.Ada=true;Selesai();break;
                }
                break;}
            case Urusan.Turunkan:
                if(tamu==null||!tamu.Ada){v.Penumpang=false;Selesai();break;}
                if(tamu.Langkah==0){LlHadap(tamu.K,new(sopir.F.GlobalPosition.X,sopir.F.GlobalPosition.Z),dt);tamu.F.Berdiri(0,.03f,idleTime);var temu=(tamu.F.Bahu(0)+sopir.F.Bahu(LlSisi(v)>0?1:0))*.5f-Vector3.Up*.18f;float g=Halus(.2f,.6f,tamu.T)-Halus(1.3f,1.7f,tamu.T);tamu.F.Raih(0,temu,g);sopir.F.Raih(LlSisi(v)>0?1:0,temu,g);
                    if(tamu.T>.2f&&tamu.T-dt<=.2f)LlUcap(tamu.F,"Makasih, Bang.",1.6f);if(tamu.T>1.8f)tamu.Langkah=1;break;}
                if(tamu.Langkah==1){if(LlPergi(tamu.K,t.Depan,dt,1.2f)){tamu.Langkah=2;tamu.T=0;}break;}
                if(tamu.Langkah==2){LlHadap(tamu.K,rumah.Door,dt);tamu.F.Berdiri(0,.04f,idleTime);tamu.F.Raih(0,new(pintu.X,tamu.F.Position.Y+1.3f+.03f*Sin(idleTime*22),pintu.Y),.8f);}if(tamu.Langkah==2){if(tamu.T>1.5f){tamu.Langkah=HuniMinta(rumah)==null?4:3;tamu.Pintu=0;tamu.T=0;}break;}
                if(tamu.Langkah==3&&(!HuniTamuMasuk(rumah,tamu.K,ref tamu.Pintu,ref tamu.T,dt)||rumah.Buka>.02f&&HuniDi(rumah)!=null)&&tamu.T<30)break;
                if(tamu.Langkah==4&&tamu.T<8&&Tampak(tamu.K.At)){tamu.F.Berdiri(0,.03f,idleTime);break;}
                HuniTamuLupa(rumah,ref tamu.Pintu);tamu.Ada=false;tamu.Darat=false;tamu.F.TopLevel=false;tamu.U=0;v.Penumpang=false;Selesai();break;
            case Urusan.Jemput:if(tamu==null){Selesai();break;}
                if(tamu.Langkah==1){ // waits behind the door until the ride is there
                    if(HuniMinta(t.Rumah!) is not {} hu){if(v.Waktu>9)Selesai();break;}if(!hu.Siap){if(v.Waktu>25)Selesai();break;}
                    if(!tamu.Ada){if(t.Rumah!.Buka>.02f&&!hu.Terbuka)break;if(hu.Terbuka&&t.Rumah.Buka>.02f){hu.Terbuka=false;break;}tamu.K.At=t.Rumah.Door-t.Rumah.Out*.80f;tamu.K.Yaw=Atan2(t.Rumah.Out.X,t.Rumah.Out.Y);tamu.K.Macet=0;tamu.F.TopLevel=true;tamu.Darat=true;tamu.Ada=true;tamu.F.Visible=true;HuniLapis(tamu.F,3);LlTaruhOrang(tamu.K);tamu.F.Berdiri(0,.03f,idleTime);break;} // already standing there when the door starts to open
                    if(!HuniTamuKeluar(t.Rumah!,tamu.K,t.Depan,ref tamu.Pintu,dt))break;tamu.Langkah=2;tamu.T=0;LlUcap(tamu.F,"Bang, sini!",1.8f);break;}
                v.Penumpang=true;if(tamu.T>.8f){v.Kini=Tahap.Naik;v.Waktu=0;}break;
            case Urusan.Jualan:LlJualan(v,sopir,dt,Selesai);break;
            case Urusan.Ngetem:LlNgetem(v,sopir,dt,Selesai);break;
        }
    }
    private Transform3D LlBawa(Figure f)=>new(f.GlobalBasis.Orthonormalized(),f.GlobalTransform*new Vector3(0,.545f*f.Tinggi,.30f));
    private void LlGenggam(Figure f,Node3D b,float w){for(int i=0;i<2;i++)f.Raih(i,b.GlobalTransform*new Vector3(i==0?-.165f:.165f,.10f,0),w);}
    // A cart parks, the seller comes round to the pot, somebody stops to eat.
    private void LlJualan(Kendaraan v,Awak a,float dt,Action selesai){
        var X=v.Root.GlobalTransform;int sisi=v.S>.02f?-1:1;Vector2 D(float x,float z){var p=X*new Vector3(x,0,z);return new(p.X,p.Z);}
        var k=a.K;var kerja=D(sisi*.70f,-.10f);var pembeli=D(sisi*.78f,.72f);var panci=X*new Vector3(sisi*.10f,1.28f,-.08f);
        if(a.Langkah==0){if(LlPergi(k,kerja,dt,.95f)){a.Langkah=1;a.T=0;LlUcap(v.Root,Pilih(kataJual,v.Trip,75),2.6f,2.05f);}return;}
        LlHadap(k,D(0,-.05f),dt);k.F.Berdiri(0,.12f,idleTime);k.F.Lihat(panci,.8f);k.F.Raih(0,panci+new Vector3(.07f*Cos(idleTime*3),.05f,.07f*Sin(idleTime*3)),1);k.F.Raih(1,X*new Vector3(sisi*.34f,1.02f,.10f),1);
        if(a.P==null&&a.T<10)a.P=LlAjak(v.At,9,v);
        if(a.P is {} p){
            if(p.Kendali!=v||!p.Actor.Visible){a.P=null;return;}var q=p.Kaki!;
            if(a.Langkah==1){if(LlPergi(q,pembeli,dt,1.15f)){a.Langkah=2;a.T=0;LlUcap(p.Actor,Pilih(["Bang, satu ya!","Pedes, Bang!","Berapaan, Bang?"],v.Trip,76),2);}else if(a.T>16){LlLepas(p);a.P=null;}return;}
            LlHadap(q,D(0,.45f),dt);q.F.Berdiri(0,.06f,idleTime);q.F.Lihat(panci,.7f);float g=Halus(2.6f,3.2f,a.T)-Halus(4.2f,4.8f,a.T);var temu=X*new Vector3(sisi*.55f,1.12f,.34f);q.F.Raih(0,temu,g);if(g>0)k.F.Raih(1,temu,g);
            if(a.T>4.8f){float s=Sin(idleTime*2.6f);q.F.Raih(1,LlMuka(q.F,.22f,.05f,.62f),1);q.F.Raih(0,q.F.Mulut()*(.5f+.5f*Max(0,s))+LlMuka(q.F,.22f,.02f,.66f)*(.5f-.5f*Max(0,s)),1);}
            if(a.T>12){LlLepas(p);a.P=null;selesai();}return;
        }
        if(a.T>13)selesai();
    }

    // ---- borrowed passers-by -------------------------------------------------
    private Passer? LlAjak(Vector2 dekat,float r,object siapa,bool anak=false){
        Passer? best=null;float n=r*r;foreach(var p in neighbours){if(!p.Actor.Visible||p.Kendali!=null||p.Station!=null||p.Lengah>0||!anak&&p.Actor.Person.Age is >0 and <17||p.Actor.Wear==Busana.Bakul)continue;float d=LlDi(p).DistanceSquaredTo(dekat);if(d<n){n=d;best=p;}}
        if(best!=null)LlPinjam(best,siapa);return best;
    }
    private void LlPinjam(Passer p,object siapa){p.Kendali=siapa;p.Geser=null;p.Kaki=new(p.Actor){At=LlDi(p),Yaw=p.Actor.Rotation.Y,Fase=p.Fase};p.Laju=Vector2.Zero;p.Hindar=p.Lompat=p.Lengah=0;if(p.Kawan!=null){p.Kawan.Kawan=null;p.Kawan=null;}p.Stationary=false;p.Kerja=null;p.Actor.SembunyikanAlat();}
    private void LlLepas(Passer p){
        if(p.Kendali==null)return;p.Kendali=null;p.Actor.Rotation=new(0,p.Kaki?.Yaw??0,0);p.Kaki=null;p.Geser=null;LlGabung(p);
    }
    // Same spot, told in terms of the lane now being walked.
    private void LlLurus(Passer p,Vector2 at){
        var a=junctions[p.From].Point;var b=junctions[p.To].Point;var u=a.DirectionTo(b);p.Distance=Mathf.Clamp((at-a).Dot(u),-1.5f,a.DistanceTo(b)-.01f);
        p.Samping=(at-a).Dot(u.Orthogonal())-Min(.16f,Min(p.Distance,(a+u*p.Distance).DistanceTo(b))*.45f);p.Ingin=0;
    }
    // Take up the walk along the nearest lane from wherever one stands.
    private void LlGabung(Passer p){
        var at=LlDi(p);p.Stationary=false;p.Kerja=null;var titik=at;float best=1e9f;
        foreach(var (i,j) in nearbyStreets){var q=Geometry2D.GetClosestPointToSegment(at,junctions[i].Point,junctions[j].Point);float d=q.DistanceSquaredTo(at);if(d<best){best=d;titik=q;(p.From,p.To)=rng.Next(2)==0?(i,j):(j,i);}}
        if(best>1.4f*1.4f&&!p.Gabung){p.Stationary=true;p.Kaki=new(p.Actor){At=at,Yaw=p.Actor.Rotation.Y,Fase=p.Fase};p.Geser=titik;p.Gabung=true;return;}
        p.Gabung=false;var a=junctions[p.From].Point;var u=a.DirectionTo(junctions[p.To].Point);p.Distance=Max(0,(at-a).Dot(u));p.Samping=(at-a).Dot(u.Orthogonal())-Min(.16f,Min(p.Distance,at.DistanceTo(junctions[p.To].Point))*.45f);p.Ingin=0;
    }

    // ---- judging the time left ----------------------------------------------
    // tau = gap / closing speed. Reaction takes a moment, longer from behind;
    // with less than .85 s left it is a jump rather than a step.
    private bool LlSadar(Passer p,int i,float dt,Vector2 a,Vector2 axis,float inset){
        p.Lengah=Max(0,p.Lengah-dt);p.Lompat=Max(0,p.Lompat-dt);var pos=LlDi(p);Kendaraan? dari=null;float tau=99,sisi=0;
        foreach(var v in trafik){
            if(!v.Active||v.Kini!=Tahap.Jalan||v.Speed<.3f&&v.Diam<.4f||v.At.DistanceSquaredTo(pos)>130)continue;
            if(!LlLihat(v,pos,out float f,out float lat,out var arah)||f<-v.Panjang-.25f)continue;float s=lat-v.S;if(Abs(s)>v.Setengah+.34f)continue;
            float dekat=Max(.25f,v.Speed-p.Laju.Dot(arah)),x=f<v.Moncong?0:(f-v.Moncong-.2f)/dekat;if(x>2.8f)continue;if(x<tau){tau=x;dari=v;sisi=s;}
        }
        if(dari==null){p.Ancam=0;p.Hindar=Max(0,p.Hindar-dt);return p.Hindar>0;}
        p.Ancam+=dt;float reaksi=.28f+.42f*Acak(i,71)+(axis.Dot(dari.Arah)>.3f&&dari.Klakson<=0?.35f:0);
        if(p.Lengah>0&&!(tau<.75f&&Acak(i*7+dari.Trip,72)<.30f))return false;if(p.Ancam<reaksi&&tau>.5f)return false;
        if(p.Hindar<=0){llHitungHindar++;p.TungguHindar=0;}p.Hindar=.55f;
        if(idleTime<p.TungguHindar)return true;p.TungguHindar=idleTime+.22f;
        float lebar=LebarRuas(p.From,p.To),maks=Max(.1f,lebar*.5f-.31f),kini=inset+p.Samping,butuh=dari.Setengah+.31f,nilai=1e9f,ke=kini;
        for(float s=-maks;s<=maks+.001f;s+=Max(.12f,maks/7)){
            var q=a+axis*p.Distance+axis.Orthogonal()*s;if(!LlLihat(dari,q,out _,out float l,out _))continue;float d=l-dari.S,c=Abs(s-kini)+(Abs(d)<butuh?6*(butuh-Abs(d)):0)+(d*sisi<0&&Abs(sisi)>.05f?(tau<1.2f?1.8f:.5f):0);
            foreach(var o in llRintang)if(o.P.DistanceSquaredTo(q)<(o.R+.19f)*(o.R+.19f)&&o.N!=p&&o.K!=dari)c+=o.Orang||o.K!=null?1.2f:5;if(c>=nilai||!CanWalkLuar(q))continue;nilai=c;ke=s;}
        p.Ingin=ke-inset;p.Cepat=tau<.85f?2.8f:1.5f;
        if(tau<.85f&&dari.Speed>1.3f&&Abs(ke-kini)>.12f&&p.Lompat<=0){p.Lompat=.45f;llHitungLompat++;if(llHitungLompat%3==0)LlUcap(p.Actor,Pilih(["Eits!","Astaga!","Pelan-pelan, Bang!","Awas!"],llHitungLompat,79),1.5f);}
        return true;
    }
    private void LlSenggol(Passer n,Kendaraan v){
        if(n.Kendali!=null)return;if(n.Stationary){LlMinggir(n,v);return;}n.Ancam=9;n.Hindar=.6f;if(n.Lompat<=0){n.Lompat=.4f;if(rng.Next(3)==0)LlUcap(n.Actor,"Woi, hati-hati!",1.6f);}
        n.Ingin=Mathf.Clamp(n.Ingin+(n.Samping>=0?.2f:-.2f),-.9f,.9f);n.Cepat=2;
    }
    private void LlMinggir(Passer p,Kendaraan v){
        if(p.Kendali!=null||p.Station!=null)return;if(!p.Stationary){p.Ancam=9;return;}if(p.Geser!=null)return;
        var at=LlDi(p);if(!LlLihat(v,at,out _,out float lat,out var u))return;var o=u.Orthogonal();float s=lat-v.S,terbaik=9;Vector2? ke=null;
        for(float d=-1.6f;d<=1.61f;d+=.2f){var q=at+o*d;if(Abs(s+d)<v.Setengah+.30f||!CanWalkLuar(q)||!LlKosong(q,at)&&Abs(d)>.1f)continue;if(Abs(d)<terbaik){terbaik=Abs(d);ke=q;}}
        if(ke==null)for(float d=.6f;d<2.6f;d+=.4f)foreach(int g in new[]{1,-1}){var q=at+u*d*g;if(ke==null&&CanWalkLuar(q)&&LlKosong(q,at))ke=q;}
        if(ke is {} y){p.Geser=y;p.Kaki??=new(p.Actor);p.Kaki.At=at;p.Kaki.Yaw=p.Actor.Rotation.Y;if(p.Kawan!=null){p.Kawan.Kawan=null;p.Kawan=null;}}
    }
    // Squeezed by a turning body: the shortest way out, at a hurried walk.
    private Vector2 LlTerdesak(Vector2 at,float dt){
        var geser=Vector2.Zero;foreach(var v in trafik){if(!v.Active||v.At.DistanceSquaredTo(at)>12)continue;var u=v.Arah;var c=Geometry2D.GetClosestPointToSegment(at,v.Ekor,v.F+u*(v.Moncong-v.Setengah));var e=at-c;float l=e.Length(),r=v.Setengah+.20f;if(l<r)geser+=(l<.02f?u.Orthogonal():e/l)*Min(r-l,2.4f*dt);}
        if(geser==Vector2.Zero)return at;bool Sepi(Vector2 q)=>CanWalkBebas(q)&&!BrgAda(q,.20f);var o=geser.Orthogonal();foreach(var g in new[]{geser,o,-o})if(Sepi(at+g))return at+g;if(CanWalkBebas(at+geser))return at+geser;return CanWalkBebas(at+o)?at+o:CanWalkBebas(at-o)?at-o:at;
    }
    // Shoulders do not merge: each walker gives half of any overlap.
    private Vector2 LlRenggang(Passer p,int i,Vector2 at,float dt){
        const float jarak=.40f;var geser=Vector2.Zero;
        void Dorong(Vector2 q,int j,bool tetap){var e=at-q;float l=e.Length();if(l>=jarak)return;geser+=(l<.03f?Vector2.FromAngle(i*2.4f+(i<j?0:PI)):e/l)*(jarak-l)*Min(tetap?1:.5f,dt*(tetap?14:9));}
        for(int j=0;j<neighbours.Count;j++){var o=neighbours[j];if(j!=i&&o.Actor.Visible)Dorong(LlDi(o),j,o.Stationary||o.Kendali!=null);}
        foreach(var o in pemain)if(o.Tubuh.Visible&&o.Lantai==0)Dorong(o.At,-1,true);
        return geser!=Vector2.Zero&&CanWalkBebas(at+geser)&&!BrgAda(at+geser,.20f)?at+geser:at;
    }
    private Kendaraan? LlAdaKendaraan(Vector2 q,float r=.20f){
        foreach(var v in trafik){if(!v.Active||v.At.DistanceSquaredTo(q)>12)continue;var u=v.Arah;var a=v.F+u*(v.Moncong-v.Setengah);if(Geometry2D.GetClosestPointToSegment(q,a,v.Ekor).DistanceTo(q)<v.Setengah+r)return v;}return null;
    }
}
