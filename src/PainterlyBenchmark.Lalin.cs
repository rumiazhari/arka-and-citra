using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Wheels with errands. A vehicle plans a trip to a real door, follows the lane
// with its front axle while the rear axle trails, keeps a braking gap to every
// person and vehicle in its path, squeezes past, waits or turns round, parks,
// and its rider gets off to do what the trip was for.
public partial class PainterlyBenchmark
{
    private enum Tahap{Jalan,Rapikan,Turun,Urus,Naik,Celaka}
    private enum Urusan{Lewat,Antar,Belanja,Bertamu,Turunkan,Jemput,Jualan,Ngetem}
    private sealed class Parkiran{public int I,J;public float T,Lat;public Vector2 P,U;public bool Resmi,Mobil;public Kendaraan? Isi;}
    private sealed class Tujuan(Urusan apa,Persil? rumah,Vector2 depan,Parkiran? slot){public readonly Urusan Apa=apa;public readonly Persil? Rumah=rumah;public readonly Vector2 Depan=depan;public readonly Parkiran? Slot=slot;public float Henti,Lat;public int Gi,Gj;public bool Sembarang;}
    private sealed partial class Kendaraan{
        public Node3D? Stang,Engkol,Paket,Kemudi,Pintu;public Node3D[] Poros=[];
        public Vector3[] Pegang=[],Pijakan=[],Sadel=[];public float Setengah=.28f,Moncong=.36f,Zf=.68f,Zr=-.58f;
        public float Panjang=>Zf-Zr;public bool Mobil=>Need>3.5f;public bool RodaDua=>Jenis<=Roda.Sepeda;public bool Kecil=>Need<3;
        public Tahap Kini;public float Waktu,S,Setir,Diam,Klakson,Roll,Rebah,Berhenti,Maju;public Vector2 F,R;public int Dari=-1;public readonly List<int> Sisa=new();
        public Tujuan? Tuju;public Awak[] Awak=[];public Parkiran? Slot;public bool Sembarang,Dipanggil,Penumpang=true,Menyala=true;
        public Passer? Buta;public float Lalai,JedaPutar;public int Putaran,Trip;public float Putar;public Protes? Protes;public Kendaraan? Penghalang;
        public int Ri=-1;public Rintang Depan;public Vector2 Arah=>new(Sin(Heading),Cos(Heading));
    }
    private struct Rintang{public Vector2 P,V;public float R;public Kendaraan? K;public Passer? N;public bool Orang,Main;public Benda? B;}
    private readonly List<Rintang> llRintang=new();
    private readonly Dictionary<Vector2I,List<Parkiran>> llSelParkir=new();
    private readonly List<(Vector2 P,Vector2 U,Vector2 N,List<Parkiran> Isi)> llKantong=new();
    private readonly Dictionary<int,Node3D> llKantongRupa=new();
    private int llHitungAntar,llHitungParkir,llHitungSalah,llHitungHindar,llHitungKlakson,llHitungPutar,llHitungPapasan,llHitungLompat,llAnggaran;

    // ---- parking bays -------------------------------------------------------
    // Bays are painted where a lane is wide enough to keep 1.2 m open, and the
    // clutter generator is told to leave them empty.
    private void LlParkirMulai(){
        for(int i=0;i<junctions.Count;i++)foreach(int j in junctions[i].Next){
            if(j<=i)continue;var a=junctions[i].Point;var b=junctions[j].Point;float len=a.DistanceTo(b);int key=i*7+j;
            if(len<5.2f||Acak(key,611)>.62f)continue;float w=LebarRuas(i,j);if(w<2.4f)continue;
            bool mobil=w>=5.2f&&Acak(key,612)<.45f;float half=mobil?.80f:.28f,free=BrgSisa(w),lat=mobil?w*.5f-half-.22f:free+Min(.10f,w*.5f-free-.42f)-half;
            if(!mobil&&free+Abs(lat)-half<.80f)continue;
            var u=a.DirectionTo(b);var o=u.Orthogonal();float pitch=mobil?4.7f:2.12f;// Take the side and the stretch where most bikes fit in a row.
            var isi=new List<Parkiran>();float tepi=mobil?2.6f:1.3f;
            foreach(int s in Acak(key,613)<.5f?new[]{1,-1}:new[]{-1,1}){var coba=new List<Parkiran>();for(float t=tepi;t<=len-tepi&&coba.Count<(mobil?1:4);){var p=a+u*t+o*(lat*s);if(LlMuat(p,u,mobil?1.95f:.92f,half)){coba.Add(new(){I=i,J=j,T=t,Lat=lat*s,P=p,U=u,Resmi=true,Mobil=mobil});t+=pitch;}else t+=.4f;}if(coba.Count>isi.Count)isi=coba;}
            if(isi.Count==0||!mobil&&isi.Count<2)continue;lat=isi[0].Lat;
            llKantong.Add((isi.Aggregate(Vector2.Zero,(s,q)=>s+q.P)/isi.Count,u,o*Sign(lat),isi));
            foreach(var q in isi){var c=BrgSel(q.P);for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){var s=c+new Vector2I(x,y);if(!llSelParkir.TryGetValue(s,out var l))llSelParkir[s]=l=new();l.Add(q);}}
        }
        static float Sign(float x)=>x<0?-1:1;
    }
    private bool LlMuat(Vector2 p,Vector2 u,float half,float w,float ambang=1.15f){
        var o=u.Orthogonal();
        for(float t=-half;t<=half+.01f;t+=half*.5f)foreach(float s in new[]{-w,0,w}){var q=p+u*t+o*s;if(!CanWalkBebas(q))return false;
            if(brgPintu.TryGetValue(TkSel(q),out var homes))foreach(var h in homes){var v=q-h.Door;if(v.Dot(h.Out) is var z&&z>-.05f&&z<ambang&&Abs(v.Dot(h.Out.Orthogonal()))<h.EntryWidth*.5f+.12f||BrgDagangan(h,q))return false;}}
        return true;
    }
    private bool LlParkirDi(Vector2 p){
        if(!llSelParkir.TryGetValue(BrgSel(p),out var l))return false;
        foreach(var q in l){var v=p-q.P;if(Abs(v.Dot(q.U))<(q.Mobil?2.2f:1.02f)&&Abs(v.Dot(q.U.Orthogonal()))<(q.Mobil?.95f:.46f))return true;}return false;
    }
    private void LlLukis(){
        for(int i=0;i<llKantong.Count;i++){
            var g=llKantong[i];float d=g.P.DistanceSquaredTo(feet);
            if(d<40*40){
                if(llKantongRupa.TryGetValue(i,out var ada)){ada.Visible=!Indoors;continue;}
                var root=Group("Parkir",Vector3.Zero);llKantongRupa[i]=root;var cat=new Joinery();var tiang=new Joinery();
                foreach(var q in g.Isi){
                    float L=q.Mobil?2.2f:1.02f,W=q.Mobil?.93f:.40f;var o=q.U.Orthogonal();
                    void Garis(Vector2 a,Vector2 b,int salt){int n=Math.Max(1,(int)(a.DistanceTo(b)/.35f));var u=a.DirectionTo(b);var m=u.Orthogonal()*.032f;
                        for(int k=0;k<n;k++){if(Acak(i*57+k,salt)<.16f)continue;var p=a.Lerp(b,k/(float)n);var r=a.Lerp(b,(k+1f)/n);
                            Vector3 V(Vector2 x)=>new(x.X,BrgPijak(x)+.012f,x.Y);cat.Shape.FlatQuad(V(p-m),V(p+m),V(r+m),V(r-m),new Color("#e4dfcd").Darkened(.22f*Acak(i*31+k,salt+1)));}}
                    Garis(q.P-q.U*L-o*W,q.P-q.U*L+o*W,1);Garis(q.P+q.U*L-o*W,q.P+q.U*L+o*W,2);Garis(q.P-q.U*L-g.N*W,q.P+q.U*L-g.N*W,3);
                }
                var ujung=g.Isi[^1];var at=ujung.P+ujung.U*(ujung.Mobil?2.35f:1.16f)+g.N*.24f;
                if(CanWalkBebas(at)){
                    float y=BrgPijak(at);tiang.Beam(new(at.X,y,at.Y),new(at.X,y+1.92f,at.Y),.020f,"#77756e",6);var muka=Group("Papan",new(at.X,y+1.78f,at.Y),root);muka.Rotation=new(0,Atan2(-ujung.U.X,-ujung.U.Y),0);
                    var papan=new Joinery();papan.Plank(0,0,.03f,.40f,.40f,.014f,"#1d5aa0");BodyOf(muka,(papan,"#1d5aa0",FinishKind.Paint,.3f));
                    var rambu=new Cetakan();foreach(int s in new[]{-1,1})rambu.Lembar("rambu2",new(-.17f*s,-.12f,.045f*s),new(.17f*s,-.12f,.045f*s),new(.17f*s,.22f,.045f*s),new(-.17f*s,.22f,.045f*s),Bh2.Enamel,.3f,.4f);CetakPasang(rambu,muka,"Rambu",false);
                    muka.AddChild(new Label3D{Text=ujung.Mobil?"MOBIL":"MOTOR",Position=new(0,-.13f,.042f),PixelSize=.0016f,FontSize=48,OutlineSize=0,Modulate=new Color("#f4f1e6")});
                }
                BodyOf(root,(cat,"#d9d4c2",FinishKind.Paint,.8f),(tiang,"#77756e",FinishKind.Iron,.5f));
            }else if(d>62*62&&llKantongRupa.Remove(i,out var jauh))jauh.QueueFree();
        }
    }

    // ---- maps and trips -----------------------------------------------------
    private readonly Dictionary<int,(float D,int Dari)> llJarak=new();private readonly PriorityQueue<int,float> llAntre=new();
    private void LlJangkau(float need,int mulai,int dari){
        llJarak.Clear();llAntre.Clear();llJarak[mulai]=(0,-1);llAntre.Enqueue(mulai,0);
        while(llAntre.TryDequeue(out int n,out float d)){
            if(d>llJarak[n].D+.001f)continue;var p=junctions[n].Point;
            foreach(int m in junctions[n].Next){
                float w=LebarRuas(n,m);if(w<need)continue;var q=junctions[m].Point;if(q.DistanceSquaredTo(feet)>66*66)continue;
                // Narrow lanes cost more, and so does turning straight back.
                float c=d+p.DistanceTo(q)*(1+.55f*Max(0,need+1.1f-w))+(n==mulai&&m==dari?500:0);
                if(llJarak.TryGetValue(m,out var lama)&&lama.D<=c)continue;llJarak[m]=(c,n);llAntre.Enqueue(m,c);
            }
        }
    }
    private List<int>? LlJalur(int ke){if(!llJarak.ContainsKey(ke))return null;var r=new List<int>();for(int n=ke;n>=0;n=llJarak[n].Dari)r.Add(n);r.Reverse();return r;}
    private bool LlSlotKosong(Parkiran q,Kendaraan v){
        if(q.Isi!=null&&q.Isi!=v)return false;
        foreach(var o in trafik){if(o==v||!o.Active)continue;if(Kena(o.At)&&(o.Kini!=Tahap.Jalan||o.Speed<.1f)||o.Tuju?.Slot is {} s&&Kena(s.P))return false;
            bool Kena(Vector2 p){var e=p-q.P;return Abs(e.Dot(q.U))<(v.Panjang+o.Panjang)*.5f+v.Moncong+.35f&&Abs(e.Dot(q.U.Orthogonal()))<v.Setengah+o.Setengah+.12f;}}
        return true;
    }
    // Nearest legal place to a door, or a careless one in the middle of the way.
    private Parkiran? LlCariSlot(Kendaraan v,Vector2 pintu,bool sembarang){
        Parkiran? best=null;float nilai=99;float setengah=v.Setengah;
        if(!sembarang)foreach(var g in llKantong)if(g.P.DistanceSquaredTo(pintu)<13*13)foreach(var q in g.Isi){
            if(q.Mobil!=v.Mobil||!v.Kecil&&!v.Mobil||LebarRuas(q.I,q.J)<v.Need||!LlSlotKosong(q,v))continue;float d=q.P.DistanceTo(pintu)*.55f;if(d<nilai&&LlTembus(q.P,pintu)){nilai=d;best=q;}}
        foreach(var (i,j) in nearbyStreets){
            var a=junctions[i].Point;var b=junctions[j].Point;if(Geometry2D.GetClosestPointToSegment(pintu,a,b).DistanceSquaredTo(pintu)>(v.Mobil?170:64))continue;float w=LebarRuas(i,j);if(w<v.Need)continue;
            float len=a.DistanceTo(b),free=BrgSisa(w);if(len<v.Panjang+1.2f)continue;var u=a.DirectionTo(b);var o=u.Orthogonal();
            for(float t=v.Panjang*.5f+.5f;t<len-v.Panjang*.5f-.4f;t+=.9f)foreach(int s in new[]{-1,1}){
                float lat=sembarang?s*Min(.12f,free-setengah):s*(free-setengah);var p=a+u*t+o*lat;float d=p.DistanceTo(pintu)+(sembarang?0:1.1f*Max(0,1.05f-(free+Abs(lat)-setengah))*3);
                if(d>=nilai||!sembarang&&free+Abs(lat)-setengah<(v.Mobil?.75f:.66f))continue;var q=new Parkiran{I=i,J=j,T=t,Lat=lat,P=p,U=u,Mobil=v.Mobil};
                if(LlParkirDi(p)||!LlSlotKosong(q,v)||!LlMuat(p,u,v.Panjang*.5f+.25f,Min(setengah,.5f),v.Mobil?.62f:1.15f)||!LlTembus(p,pintu))continue;nilai=d;best=q;
            }
        }
        return best;
    }
    private bool LlTembus(Vector2 a,Vector2 b){int n=(int)(a.DistanceTo(b)/.35f)+1;for(int i=0;i<=n;i++)if(!CanWalkBebas(a.Lerp(b,i/(float)n)))return false;return true;}
    private Vector2 LlDepan(Persil h)=>h.Door+h.Out*(h.RoadWidth>3?.95f:.64f);
    private readonly List<Persil> llRumah=new();private Vector2 llRumahDi=new(-999,-999);
    private Persil? LlRumah(Kendaraan v,bool toko,int coba){
        if(llRumahDi.DistanceSquaredTo(feet)>64||llRumah.Count==0){llRumahDi=feet;llRumah.Clear();llRumah.AddRange(around.Where(h=>h.Door.DistanceTo(feet)<33));}
        Persil? best=null;float n=-1;
        for(int k=0;k<coba*4&&llRumah.Count>0&&(best==null||k<coba);k++){var h=llRumah[rng.Next(llRumah.Count)];float d=h.Door.DistanceTo(feet);if(d<3||toko&&h.Use==0)continue;
            float x=R(0,1)+(h.Use>0?.5f:0)-d*.012f;if(x>n){n=x;best=h;}}
        return best;
    }
    private Urusan LlMaksud(Kendaraan v)=>v.Jenis switch{
        Roda.Ojol=>v.Penumpang?Urusan.Turunkan:Urusan.Jemput,Roda.Becak=>v.Penumpang?Urusan.Turunkan:Urusan.Jemput,Roda.Gerobak=>Urusan.Jualan,Roda.Angkot=>Urusan.Ngetem,Roda.Pikap=>v.Terkirim?Urusan.Lewat:Urusan.Antar,
        _=>v.Paket!=null&&!v.Terkirim?Urusan.Antar:R(0,1)<.6f?Urusan.Belanja:Urusan.Bertamu};
    private bool LlRencana(Kendaraan v,Persil? pasti=null,bool tertib=false){
        v.Trip++;v.Sisa.Clear();v.Tuju=null;if(v.Slot!=null){if(v.Slot.Isi==v)v.Slot.Isi=null;}
        LlJangkau(v.Need,v.To,v.From);
        if(pasti!=null||v.Trip%4!=0)for(int k=0;k<7;k++){
            var apa=LlMaksud(v);if(apa==Urusan.Lewat)break;var h=pasti??LlRumah(v,apa==Urusan.Belanja,12);if(h==null)break;var depan=LlDepan(h);if(!CanWalkBebas(depan)){LlCatat("x-depan");if(pasti!=null)break;continue;}
            bool sembarang=!tertib&&v.RodaDua&&apa is not (Urusan.Turunkan or Urusan.Jemput)&&trafik.Count(o=>o.Sembarang||o.Tuju is{Sembarang:true})<2&&R(0,1)<.34f;
            var slot=LlCariSlot(v,depan,sembarang);if(slot==null){LlCatat("x-slot"+(v.Mobil?"M":v.Kecil?"K":"B"));if(pasti!=null)break;continue;}
            float len=junctions[slot.I].Point.DistanceTo(junctions[slot.J].Point),henti=v.Panjang*.5f;
            // Either end of the bay's street will do; take the shorter way in.
            float di=llJarak.TryGetValue(slot.I,out var x)?x.D+slot.T:999,dj=llJarak.TryGetValue(slot.J,out var y)?y.D+len-slot.T:999;if(Min(di,dj)>(v.Kecil&&k>2||pasti!=null?900:400)){LlCatat("x-jalur");if(pasti!=null)break;continue;}LlCatat("rencana"+(v.Mobil?"M":""));
            bool maju=di<=dj;int gi=maju?slot.I:slot.J,gj=maju?slot.J:slot.I;
            var t=new Tujuan(apa,h,depan,slot){Gi=gi,Gj=gj,Henti=(maju?slot.T:len-slot.T)+henti,Lat=maju?slot.Lat:-slot.Lat,Sembarang=sembarang};
            if(v.From==gi&&v.To==gj&&t.Henti>v.Distance+(v.Mobil?5:2)){v.Tuju=t;slot.Isi=v;return true;}
            var jalur=LlJalur(gi)!;jalur.RemoveAt(0);v.Sisa.AddRange(jalur);v.Sisa.Add(gj);v.Tuju=t;slot.Isi=v;return true;
        }
        if(pasti!=null)return false;LlCatat("lewat");
        // Passing through: some far junction, usually out of the block.
        int ke=-1;float jauh=0;foreach(var (n,(d,_)) in llJarak){float x=junctions[n].Point.DistanceTo(feet)*R(.5f,1)*(d>400?.01f:1);if(x>jauh&&n!=v.To){jauh=x;ke=n;}}
        if(ke>=0){var r=LlJalur(ke)!;r.RemoveAt(0);v.Sisa.AddRange(r);}
        return ke>=0;
    }
    private int LlLanjut(Kendaraan v){
        if(v.Sisa.Count>0)return v.Sisa[0];
        if(v.Tuju!=null&&v.From==v.Tuju.Gi&&v.To==v.Tuju.Gj)return -1;
        var buka=junctions[v.To].Next.Where(n=>n!=v.From&&LebarRuas(v.To,n)>=v.Need).ToArray();
        int next=buka.Length>0?buka[rng.Next(buka.Length)]:v.From;v.Sisa.Add(next);return next;
    }

    // ---- the path the front axle follows ------------------------------------
    private Vector2 LlTitik(Kendaraan v,float d,float s,out Vector2 arah){
        int i=v.From,j=v.To,lalu=v.Dari,k=0;var a=junctions[i].Point;var b=junctions[j].Point;float len=a.DistanceTo(b);
        while(d>len&&k<v.Sisa.Count){d-=len;lalu=i;i=j;j=v.Sisa[k++];a=b;b=junctions[j].Point;len=a.DistanceTo(b);}
        arah=a.DirectionTo(b);var o=arah.Orthogonal();float r=Min(1.3f,len*.5f);
        if(d<r&&lalu>=0&&lalu!=j){var p=junctions[lalu].Point.DirectionTo(a);o=o.Lerp(p.Orthogonal(),.5f-.5f*Max(0,d)/r);}
        int next=k<v.Sisa.Count?v.Sisa[k]:-1;
        if(d>len-r&&next>=0&&next!=i){var p=b.DirectionTo(junctions[next].Point);o=o.Lerp(p.Orthogonal(),.5f*Mathf.Clamp((d-len+r)/r,0,1));}
        return a+arah*d+o*s;
    }
    // Where is q along the way ahead? f from the front axle, lat to the left.
    private bool LlLihat(Kendaraan v,Vector2 q,out float f,out float lat,out Vector2 arah){
        var a=junctions[v.From].Point;var b=junctions[v.To].Point;arah=a.DirectionTo(b);float len=a.DistanceTo(b);var e=q-a;float t=e.Dot(arah);
        if(t<=len+.2f||v.Sisa.Count==0){f=t-v.Distance;lat=e.Dot(arah.Orthogonal());return true;}
        var c=junctions[v.Sisa[0]].Point;var u=b.DirectionTo(c);var g=q-b;float t2=g.Dot(u);
        if(t2>0){arah=u;f=len-v.Distance+t2;lat=g.Dot(u.Orthogonal());return t2<b.DistanceTo(c)+1;}
        f=t-v.Distance;lat=e.Dot(arah.Orthogonal());return true;
    }
    private void LlKumpulkan(){
        llRintang.Clear();
        foreach(var n in neighbours)if(n.Actor.Visible){var p=n.Actor.Position;var q=new Vector2(p.X,p.Z);if(q.DistanceSquaredTo(feet)<44*44)llRintang.Add(new(){P=q,V=n.Laju,R=.21f,N=n,Orang=true});}
        foreach(var p in pemain)if(p.Tubuh.Visible&&p.Lantai==0)llRintang.Add(new(){P=p.At,R=.21f,Orang=true});
        foreach(var l in lintas)llRintang.Add(new(){P=l.K.At,R=.21f,Orang=true});
        if(!DiAtas&&!Indoors&&naikDi==null)llRintang.Add(new(){P=feet,R=pemainKebal>0?.25f:.44f,Orang=true,Main=true});
        foreach(var x in llInsiden)if(x.Diusung){var u=new Vector2(x.Tandu!.Basis.Z.X,x.Tandu.Basis.Z.Z).Normalized();for(int i=-1;i<=1;i++)llRintang.Add(new(){P=x.Pusat+u*(.75f*i),R=.34f,Orang=true});}
        foreach(var b in brgRintang)llRintang.Add(new(){P=b.Di,R=brgData[b.Jenis].R,B=b});
        foreach(var v in trafik){if(!v.Active)continue;v.Ri=llRintang.Count;LlCakram(v,v.F,v.R,(p,r)=>llRintang.Add(new(){P=p,V=v.Arah*v.Speed,R=r,K=v}));
            foreach(var a in v.Awak)if(a.Darat)llRintang.Add(new(){P=a.K.At,R=.20f,Orang=true,K=v});}
    }
    private void LlSegarkan(Kendaraan v){int i=v.Ri;if(i<0||i>=llRintang.Count||llRintang[i].K!=v)return;LlCakram(v,v.F,v.R,(p,r)=>{if(i<llRintang.Count&&llRintang[i].K==v&&!llRintang[i].Orang){var o=llRintang[i];o.P=p;llRintang[i]=o;}i++;});}
    private static void LlCakram(Kendaraan v,Vector2 f,Vector2 r,Action<Vector2,float> isi){
        var u=r.DirectionTo(f);float R=v.Setengah;int n=v.Mobil?4:v.Jenis is Roda.Becak or Roda.Gerobak?3:3;
        var a=f+u*(v.Moncong-R);var b=r-u*(v.Buntut-R);for(int i=0;i<n;i++)isi(a.Lerp(b,i/(n-1f)),R);
    }
    // Would this pose press deeper into somebody or something?
    private bool LlBentur(Kendaraan v,Vector2 f,Vector2 r,out Rintang kena){
        Rintang hit=default;bool ada=false;var F0=v.F;var R0=v.R;var u0=R0.DirectionTo(F0);var u1=r.DirectionTo(f);
        foreach(var o in llRintang){
            if(o.K==v||o.B is {Hilang:true}||o.P.DistanceSquaredTo(f)>34)continue;
            float Dekat(Vector2 x,Vector2 y,Vector2 u){var a=x+u*(v.Moncong-v.Setengah);var b=y-u*(v.Buntut-v.Setengah);return Geometry2D.GetClosestPointToSegment(o.P,a,b).DistanceTo(o.P);}
            float d=Dekat(f,r,u1);if(d<v.Setengah+o.R-(o.Orang&&!o.Main?.03f:.015f)&&d<Dekat(F0,R0,u0)-1e-4f){hit=o;ada=true;if(o.Orang)break;}
        }
        kena=hit;return ada;
    }

    private void LlTin(Kendaraan v,string? kata=null){
        if(v.Klakson>0)return;v.Klakson=1.5f+.8f*Acak(v.Trip*13+llHitungKlakson,7);llHitungKlakson++;LlBunyi(v);
        if(v.At.DistanceSquaredTo(feet)<14*14)LlUcap(v.Root,kata??(v.Jenis is Roda.Sepeda or Roda.Becak?"Kring kring!":v.Jenis==Roda.Gerobak?"Awas, gerobak lewat!":v.Mobil?"TIIIN!":"Tin tin!"),1.1f,v.Mobil?2.15f:1.95f);
    }

    // ---- one step -----------------------------------------------------------
    private bool Lepaskan(Kendaraan v){
        if(llRuas.Length==0)return false;
        for(int attempt=0;attempt<18;attempt++){
            // Streets are drawn by length, width and shop fronts: wide busy ones fill first.
            var (i,j,_)=LlRuasAcak(v.Mobil?1:0);if(LebarRuas(i,j)<v.Need)continue;if(rng.Next(2)==0)(i,j)=(j,i);
            var a=junctions[i].Point;var b=junctions[j].Point;float len=a.DistanceTo(b);if(len<v.Panjang+1)continue;float t=R(v.Panjang+.3f,len-.3f);var u=a.DirectionTo(b);var p=a+u*(t-v.Panjang*.5f);
            float d=p.DistanceTo(feet);if(d<(v.Mobil?8:5.5f)||d>38||llJeda0>0&&LlTampakBadan(v,p,u,true))continue;
            if(trafik.Any(o=>o!=v&&o.Active&&o.At.DistanceSquaredTo(p)<(v.Mobil||o.Mobil?46:10)))continue;
            v.Dari=-1;v.From=i;v.To=j;v.Distance=t;v.S=Min(LebarRuas(i,j)*.21f,LlTepi(v,i,j));v.Heading=Atan2(u.X,u.Y);v.F=LlTitik(v,t,v.S,out _);v.R=v.F-u*v.Panjang;v.At=(v.F+v.R)*.5f;
            if(neighbours.Any(n=>n.Actor.Visible&&Geometry2D.GetClosestPointToSegment(new(n.Actor.Position.X,n.Actor.Position.Z),v.F,v.R).DistanceTo(new(n.Actor.Position.X,n.Actor.Position.Z))<v.Setengah+.5f))continue;
            v.Speed=v.Pace*.5f;v.Active=true;v.Akses=v.Setir=v.Mundur=v.JedaMundur=v.Tahan=v.Oleng=v.Ganti=0;v.Tengah=0;v.Cuts=0;v.Angkat=v.Nyasar=v.Rem=false;v.Sein=0;v.Root.Visible=true;v.Kini=Tahap.Jalan;v.Waktu=v.Diam=v.Lalai=v.Miring=v.Buka=v.Rebah=v.Roll=v.Putar=v.Berhenti=0;v.Buta=null;v.Jatuh=v.Sembarang=v.Dipanggil=false;v.Protes=null;v.Penghalang=null;v.Sisa.Clear();v.Trip=rng.Next(4);v.Penumpang=rng.Next(4)!=0;
            foreach(var w in v.Awak)LlKembali(v,w);LlRencana(v);
            // Life did not begin with the player: a third already stand at a door.
            if(llJeda0<=0&&v.Tuju is {Slot:{} q} tj&&rng.Next(100)<45&&q.P.DistanceTo(feet)>3.5f&&trafik.All(o=>o==v||!o.Active||o.At.DistanceTo(q.P)>(o.Panjang+v.Panjang)*.5f+1)){
                v.Dari=-1;v.From=tj.Gi;v.To=tj.Gj;v.Sisa.Clear();v.Distance=tj.Henti;v.S=tj.Lat;var e=junctions[v.From].Point.DirectionTo(junctions[v.To].Point);v.F=q.P+e*v.Panjang*.5f;v.R=q.P-e*v.Panjang*.5f;v.At=q.P;v.Heading=Atan2(e.X,e.Y);v.Speed=0;
                LlTampil(v,0);LlTiba(v);v.Waktu=2;} // the body must stand there before anyone gets off
            return true;
        }
        return false;
    }
    private float LlTepi(Kendaraan v,int i,int j)=>Max(0,BrgSisa(LebarRuas(i,j))-v.Setengah-.02f);
    private bool LlTampakV(Kendaraan v)=>LlTampakBadan(v,v.At,v.Arah,true);
    // Any corner of the body counts: a gap between two houses is enough to be seen through.
    private bool LlTampakBadan(Kendaraan v,Vector2 p,Vector2 u,bool luas){
        float l=v.Panjang*.6f+1,s=v.Mobil?.95f:.45f;var o=u.Orthogonal();
        for(int i=-2;i<=2;i++)for(int j=-1;j<=1;j++)if(Tampak(p+u*(i*.5f*l)+o*(j*s),luas))return true;return false;
    }
    private void LlMatikan(Kendaraan v){if(v==naikDi)NaikLepas();LlKosongkanBangku(v);if(v.Tuju?.Rumah is {} tujuan)foreach(var a in v.Awak)HuniTamuLupa(tujuan,ref a.Pintu);v.Active=false;v.Root.Visible=false;if(v.Slot?.Isi==v)v.Slot.Isi=null;if(v.Tuju?.Slot?.Isi==v)v.Tuju.Slot.Isi=null;v.Slot=null;v.Tuju=null;v.Protes=null;v.Sembarang=false;foreach(var a in v.Awak)LlKembali(v,a);}
    private void LlReset(){
        foreach(var x in llInsiden.ToArray())LlTutup(x);foreach(var p in llProtes)LlLepas(p.P);llProtes.Clear();
        foreach(var v in trafik)LlMatikan(v);llJeda0=0;llJedaInsiden=22;foreach(var u in llUcapan)u.L.Visible=false;
    }
    private float llJeda0,llJedaInsiden=22;
    private void KotaTrafik(float dt){
        if(Indoors){foreach(var v in trafik)v.Root.Visible=false;return;}
        LlUcapLangkah(dt);LlLukis();if(dt>0)LlIsiBangku(dt);llAnggaran=dt==0?999:3;
        LlKumpulkan();
        foreach(var v in trafik){
            if(v.Active&&v.Kini!=Tahap.Celaka&&v.At.DistanceTo(feet) is var jauh&&jauh>46&&(jauh>80||!LlTampakV(v)))LlMatikan(v);
            if(!v.Active){if(llAnggaran--<=0||!Lepaskan(v))continue;}
            v.Root.Visible=true;v.Klakson=Max(0,v.Klakson-dt);v.JedaPutar=Max(0,v.JedaPutar-dt);v.Waktu+=dt;v.Lalai=Max(0,v.Lalai-dt);if(v.Lalai<=0||v.Buta!=null&&!IsInstanceValid(v.Buta.Actor))v.Buta=null;
            switch(v.Kini){
                case Tahap.Jalan:LlJalan(v,dt);break;
                case Tahap.Rapikan:LlRapikan(v,dt);break;
                case Tahap.Celaka:LlRem(v,dt);break;
                default:v.Speed=0;break;
            }
            LlUrus(v,dt);LlTampil(v,dt);
        }
        llJeda0=1;
        if(dt>0){LlProtesLangkah(dt);LlInsidenLangkah(dt);LlSutradara(dt);}
    }
    private void LlJalan(Kendaraan v,float dt){
        if(v.Putar>0){LlBalik(v,dt);return;}
        LlLanjut(v);if(v.Mundur<=0&&v.Diam<.1f)v.Lm=0;v.JedaMundur=Max(0,v.JedaMundur-dt);v.Tahan=Max(0,v.Tahan-dt);
        var a=junctions[v.From].Point;var b=junctions[v.To].Point;float len=a.DistanceTo(b),lebar=LebarRuas(v.From,v.To);
        if(v.Mundur>0){LlMundurkan(v,dt);return;}
        if(v.Sisa.Count>0&&v.Sisa[0]==v.From&&v.Distance>len-(v.Mobil?2.2f:.6f)){if(v.Speed>.5f)LlPedal(v,-v.M.Rem,dt);else{LlMulaiBalik(v,"rute");return;}}
        float tepi=LlTepi(v,v.From,v.To);if(v.Sisa.Count>0&&len-v.Distance<2.4f)tepi=Min(tepi,LlTepi(v,v.To,v.Sisa[0]));
        float suka=Min(lebar*.21f,tepi),pandang=2.2f+v.Speed*2.0f+(v.Mobil?1.5f:0),sisa=999;bool parkir=false;
        if(v.Tuju is {} t&&v.From==t.Gi&&v.To==t.Gj&&v.Sisa.Count==0){sisa=t.Henti-v.Distance;if(sisa<(v.Mobil?6.5f:v.Kecil?2.6f:4)){suka=t.Lat;tepi=Max(tepi,Abs(t.Lat));parkir=true;}}
        // Free road for each sideways position; oncoming ones close the gap too.
        Span<float> pilih=stackalloc float[7];pilih[0]=suka;pilih[1]=tepi;pilih[2]=tepi*.5f;pilih[3]=0;pilih[4]=-tepi*.45f;pilih[5]=-tepi;pilih[6]=Mathf.Clamp(v.S,-tepi,tepi); // from outside the lane the only way is back in
        Span<float> lega=stackalloc float[7];lega.Fill(pandang);float samping=9,sampingArka=9,kiniLega=pandang,kiniV=0;Kendaraan? hadapK=null;bool orang=false;Rintang penghalang=default;
        foreach(var o in llRintang){
            if(o.K==v&&!o.Orang||o.N!=null&&o.N==v.Buta||o.P.DistanceSquaredTo(v.F)>(pandang+2)*(pandang+2))continue;
            if(o.K==v&&o.Orang&&v.Kini==Tahap.Jalan)continue;
            if(o.B is {} ringan&&LlRingan(v,ringan)&&v.Diam>.6f)continue; // light things are nudged aside
            if(!LlLihat(v,o.P,out float f,out float lat,out var arah))continue;float g=f-v.Moncong-o.R,along=o.V.Dot(arah);
            if(o.Main&&f>-v.Panjang&&g<1.6f)sampingArka=Abs(lat-v.S)-v.Setengah-o.R;
            if(f<-.1f){if(f>-v.Panjang)samping=Min(samping,Abs(lat-v.S)-v.Setengah-o.R);continue;}if(g>pandang)continue;
            float buka=v.Setengah+o.R+(o.Orang?.09f:o.K!=null?.015f:.05f);if(o.K is{} m&&along<-.2f&&hadapK==null)hadapK=m;
            float eff=Max(0,g+Min(0,along)*Min(1.2f,Max(0,g)/(v.Speed+.6f)));
            for(int i=0;i<7;i++)if(Abs(lat-pilih[i])<buka)lega[i]=Min(lega[i],eff);
            if(Abs(lat-v.S)<buka){float x=Max(0,g);if(x<kiniLega){kiniLega=x;kiniV=along;penghalang=o;orang=o.Orang;}}
            else if(g<2.2f)samping=Min(samping,Abs(lat-v.S)-v.Setengah-o.R);
        }
        // Everyone pulls in for a stretcher.
        bool usung=llInsiden.Any(x=>x.Diusung&&x.Pusat.DistanceSquaredTo(v.At)<49);if(usung&&!parkir)suka=tepi;
        int ambil=0;if(hadapK!=null&&!parkir&&lebar<4.5f)suka=tepi;if(!parkir){float top=-99;for(int i=0;i<7;i++){float n=Min(lega[i],pandang)-1.1f*Abs(pilih[i]-suka)-.7f*Abs(pilih[i]-v.S)-(pilih[i]<-.05f?.5f:0);if(hadapK!=null&&pilih[i]<suka-.05f)n-=1.5f;if(n>top){top=n;ambil=i;}}}
        float ke=pilih[ambil];if(v.Buta!=null&&LlLihat(v,LlDi(v.Buta),out float fb,out float lb,out _)&&fb is >0 and <9)ke=Mathf.Clamp(lb,-tepi,tepi);
        if(v.Tengah>0&&!parkir){v.Tengah-=dt;ke=Mathf.Clamp(ke,-tepi*.25f,tepi*.25f);} // the edge just scraped: hold the crown for a while
        // Intelligent-driver law on the tightest gap; margins shrink the desired speed.
        float celah=Min(kiniLega,Abs(ke-v.S)>.08f?Max(kiniLega,.25f):lega[ambil]);
        float v0=Min(v.Pace,.55f+1.25f*lebar);if(v.Mobil&&lebar>5.5f)v0+=1.2f;if(v.Jenis==Roda.Gerobak)v0=v.Pace;v0=Min(v0,Max(.55f,1.0f+5.0f*Max(0,samping)));if(sampingArka<.5f)v0=Min(v0,.5f+3.5f*Max(0,sampingArka));if(usung)v0=Min(v0,v.S>tepi-.12f?.25f:.7f);if(len-v.Distance<2.6f&&v.Sisa.Count>0){float belok=a.DirectionTo(b).Dot(b.DirectionTo(junctions[v.Sisa[0]].Point));v0=Min(v0,Mathf.Lerp(v.Kecil?1.1f:.9f,v0,Mathf.Clamp((belok+.2f)/1.2f,0,1)));}
        if(orang&&v.Diam>1.2f&&!penghalang.Main)celah+=.38f; // nose through a crowd that does not end
        const float Tg=.70f;float A=v.M.Gas,B=v.M.Rem,s0=v.Mobil?.75f:.42f,acc;
        // Corners are taken no faster than the wheels can come round, and grip allows.
        float tekuk=Abs(LlBidik(v,ke,LlPandang(v)+.35f*v.Speed));if(tekuk>.12f)v0=Min(v0,Max(v.Mobil?.75f:.6f,Sqrt(2.2f*v.Panjang/Max(.05f,Tan(Min(1.2f,tekuk))))));
        if(sisa<20){v0=Min(v0,Sqrt(Max(0,2*Min(1.3f,B)*(sisa-.02f)))+.06f);}
        if(v.Tahan>0)v0=.05f;
        {float vv=v.Speed,ss=s0+Max(0,vv*Tg+vv*(vv-Max(0,kiniV))/(2*Sqrt(A*B)));float bebas=1-Pow(vv/Max(.1f,v0),vv>v0?2:4);if(vv>v0)bebas=Max(bebas,-1.6f*B/A);acc=A*(bebas-(celah<pandang-.01f?Pow(ss/Max(.05f,celah),2):0));}
        if(celah<.10f)acc=-v.M.RemMaks;if(sisa<.05f){acc=-v.M.RemMaks;if(v.Speed<.3f)v.Speed=0;}
        LlPedal(v,acc,dt);if(v.Tahan>0&&v.Speed<.12f)v.Speed=0;
        v.Depan=penghalang;
        // Somebody in the way: horn, then a request, then another way round.
        bool tertahan=celah<1.7f&&v.Speed<.25f&&sisa>.08f&&v.Tahan<=0;v.Diam=tertahan?v.Diam+dt:Max(0,v.Diam-dt*2);
        if(kiniLega<pandang&&orang&&v.Speed>.8f&&kiniLega/Max(.3f,v.Speed-kiniV)<2.4f&&v.Lalai<=0)LlTin(v);
        if(v.Diam>.7f&&dt>0){
            if(penghalang.N is {} p){LlMinggir(p,v);if(v.Diam>1.6f&&!p.Stationary)LlSenggol(p,v);}
            if(v.Diam>1.4f)LlTin(v,penghalang.Main?"Permisi, permisi!":penghalang.N!=null?"Permisi, numpang lewat!":null);
            if(penghalang.K is {Kini:Tahap.Urus,Sembarang:true} s){v.Penghalang=s;LlAdukan(s,null,v);}
        }
        // Nose to nose in a narrow lane: the one that must yield paddles back.
        if(v.Diam>.9f&&dt>0&&v.Distance>.6f&&penghalang.K is {Kini:Tahap.Jalan} lawan&&!penghalang.Orang&&lawan.Arah.Dot(v.Arah)<-.2f&&LlMengalah(v,lawan)){
            float lama=v.Diam;if(LlUndur(v,.6f,dt)){v.Diam=Min(lama,3);return;}
        }
        // Room beside the obstacle but too close to swing out: back off a little first.
        if(v.Diam>(v.Mobil?1.8f:1.0f)&&v.JedaMundur<=0&&dt>0&&!penghalang.Main&&lega[ambil]>kiniLega+.5f&&Abs(ke-v.S)>.10f){v.Mundur=v.Mobil?1.5f:.55f;v.Speed=0;v.JedaMundur=5;v.Potong=ke>v.S?1:-1;llHitungMundur++;if(++v.Cuts>4){v.Cuts=0;v.Mundur=0;LlMulaiBalik(v,"samping");}return;}
        if((v.JedaPutar<=0||v.Diam>8)&&v.Diam>(penghalang.Main?7:penghalang.N?.Kendali is Insiden||penghalang.K is {Kini:Tahap.Celaka}?1.8f:(v.Mobil&&penghalang.N!=null?7f:3.2f)+1.3f*Acak(trafik.IndexOf(v),5))&&(penghalang.K==null||penghalang.K.Speed<.05f&&LlMengalah(v,penghalang.K)||v.Diam>9)){LlMulaiBalik(v,"macet"+(penghalang.Main?"Pemain":penghalang.K!=null?penghalang.K.Kini.ToString():penghalang.N!=null?"Orang":penghalang.Orang?"Warga":"Barang"));return;}
        if(sisa<.08f||sisa<.5f&&v.Diam>1){v.Kini=Tahap.Rapikan;v.Waktu=0;v.Speed=0;v.Maju=0;return;}
        v.Sein=LlSein(v,len,sisa,parkir);
        LlPutarSetir(v,LlBidik(v,ke,Min(LlPandang(v),Max(.3f,sisa))),dt);
        float maju=Min(v.Speed*dt,Max(0,sisa));if(maju<=1e-5f)return;
        LlGulirke(v,maju,v.Setir,out var F,out var R,out var hadap);
        bool lewat=!LlBentur(v,F,R,out var kena);
        if(!lewat){
            if(kena.N!=null&&v.Speed>1.05f&&LlTabrak(v,kena.N))return;
            if(kena.Main&&LlTabrakPemain(v))lewat=true;
            else if(kena.B is {} benda){lewat=LlTabrakBenda(v,benda);if(lewat){maju=v.Speed*dt;LlGulirke(v,maju,v.Setir,out F,out R,out hadap);}}
            else if(kena.N is {} n)LlSenggol(n,v);
            else if(kena.K!=null&&v.Speed>.9f){v.Oleng=.04f;if(v.At.DistanceSquaredTo(feet)<20*20)LlBunyi(v);}
        }
        bool tembokDepan=lewat&&LlDinding(v,F,R,maju);
        if(!lewat||tembokDepan){
            v.Speed=0;v.Akses=0;v.Diam+=dt*(tertahan?0:1);v.Depan=kena;
            // Nose against a wall or a corner cut too fine: straighten up in reverse.
            if(tembokDepan){v.Gores+=dt;if(v.Gores>.35f&&v.Mundur<=0){v.Gores=0;v.Potong=Abs(v.S)>.25f?-Mathf.Sign(v.S):Mathf.Sign(v.Setir);v.Mundur=v.Mobil?1.7f:.6f;v.Tengah=5;llHitungMundur++;v.Cuts++;if(v.Cuts>7){v.Cuts=0;LlMulaiBalik(v,"sudut");}}}
            return;}
        LlGerakkan(v,F,R,hadap,maju,dt);LlMiringkan(v,dt);LlUkurJalur(v);v.Tempuh+=maju;v.Gores=0;if(v.Tempuh>6){v.Tempuh=0;v.Cuts=0;}
        if(hadapK!=null&&v.Speed>.3f&&hadapK.At.DistanceSquaredTo(v.At)<2.2f)llHitungPapasan++;
        if(v.Sisa.Count==0&&v.Tuju==null&&llAnggaran-->0)LlRencana(v);
    }
    private int LlSein(Kendaraan v,float len,float sisa,bool parkir){
        if(parkir&&sisa<5)return v.Tuju!.Lat>=v.S?1:-1;if(v.Sisa.Count==0||len-v.Distance>6.5f)return 0;
        float b=junctions[v.From].Point.DirectionTo(junctions[v.To].Point).AngleTo(junctions[v.To].Point.DirectionTo(junctions[v.Sisa[0]].Point));return Abs(b)<.45f?0:b>0?1:-1;
    }
    // Back a short way with the wheels turned so that the nose swings clear.
    private void LlMundurkan(Kendaraan v,float dt){
        float awal=v.Lm*dt;bool jauh=v.Mundur>50;v.Sein=0;
        if(!LlUndur(v,jauh?1.1f:.6f,dt,jauh?null:(float?)(-v.Potong*v.M.Kunci))){v.Mundur=0;v.Lm=0;v.JedaMundur=3;return;}
        if(jauh){if(v.At.DistanceTo(feet)>9&&!LlTampakV(v)){LlMatikan(v);return;}
            // Past the crossing: turn there if it is wide, else keep reversing down the straightest street.
            var simpang=junctions[v.From].Point;var u=simpang.DirectionTo(junctions[v.To].Point);if((v.R-simpang).Dot(u)>-.2f)return;
            int ke=-1;float lurus=-.2f;foreach(int n in junctions[v.From].Next)if(n!=v.To&&LebarRuas(v.From,n)>=v.Need&&-simpang.DirectionTo(junctions[n].Point).Dot(u) is var x&&x>lurus){lurus=x;ke=n;}
            if(ke<0||LebarRuas(v.From,ke)>=5){v.Mundur=0;v.Nyasar=false;if(ke>=0){(v.From,v.To)=(ke,v.From);v.Dari=-1;v.Sisa.Clear();LlUkurJalur(v,false);}LlMulaiBalik(v,"mundur");return;}
            (v.From,v.To)=(ke,v.From);v.Dari=-1;v.Sisa.Clear();v.Tuju=null;LlUkurJalur(v,false);return;}
        v.Mundur-=Max(.004f,awal);if(v.Mundur<=0){v.Lm=0;v.JedaMundur=2.5f;v.Diam=Min(v.Diam,.4f);}
    }
    // The one with less to lose gives way: smaller first, then a fixed order.
    private bool LlMengalah(Kendaraan v,Kendaraan o)=>o.Kini!=Tahap.Jalan||(v.Need!=o.Need?v.Need<o.Need:trafik.IndexOf(v)>trafik.IndexOf(o));
    private readonly Dictionary<string,int> llCatat=new();private void LlCatat(string k)=>llCatat[k]=llCatat.GetValueOrDefault(k)+1;
    private void LlRapikan(Kendaraan v,float dt){
        if(v.Tuju?.Slot is not {} q){v.Kini=Tahap.Jalan;return;}
        float want=Atan2(q.U.X,q.U.Y);if(Abs(Mathf.AngleDifference(want,v.Heading))>PI/2)want+=PI;
        if(v.Kecil){v.Heading=Mathf.LerpAngle(v.Heading,want,Min(1,dt*2.2f));v.At=v.At.MoveToward(q.P,dt*.28f);}v.Speed=0;v.Akses=0;v.Rem=true;var u=v.Arah;v.F=v.At+u*v.Panjang*.5f;v.R=v.At-u*v.Panjang*.5f;v.Setir=Mathf.Lerp(v.Setir,0,Min(1,dt*4));v.Roll=Mathf.Lerp(v.Roll,0,Min(1,dt*6));v.Maju=0;
        if(v.Waktu>.7f)LlTiba(v);
    }
    private void LlTiba(Kendaraan v){
        var t=v.Tuju!;v.Slot=t.Slot;v.Sembarang=t.Sembarang;v.Dipanggil=false;v.Kini=Tahap.Turun;v.Waktu=0;v.Speed=0;v.S=t.Lat;llHitungParkir++;if(t.Sembarang)llHitungSalah++;
        v.Setir=v.RodaDua?.35f:0;
    }
    // Back in the saddle: the trip that follows starts from this very spot.
    private void LlBerangkat(Kendaraan v){
        var h=v.Tuju?.Rumah;bool ulang=v.Dipanggil;v.Kini=Tahap.Jalan;v.Waktu=0;v.Diam=0;v.Distance=(v.F-junctions[v.From].Point).Dot(junctions[v.From].Point.DirectionTo(junctions[v.To].Point));
        var o=junctions[v.From].Point.DirectionTo(junctions[v.To].Point);v.S=(v.F-junctions[v.From].Point).Dot(o.Orthogonal());v.Dari=-1;v.Sembarang=v.Dipanggil=false;
        if(v.Slot?.Isi==v)v.Slot.Isi=null;v.Slot=null;
        if(!(ulang&&h!=null&&LlRencana(v,h,true)))LlRencana(v);
    }
    private void LlRem(Kendaraan v,float dt){
        LlPedal(v,-v.M.RemMaks,dt);float maju=v.Speed*dt;v.Maju=maju;if(maju<=0)return;
        var u=v.Arah;var F=v.F+u*maju;var R=v.R+u*maju;if(LlBentur(v,F,R,out var k)&&!(k.N!=null&&k.N.Kendali!=null)){v.Speed=0;return;}
        v.F=F;v.R=R;v.At=(F+R)*.5f;v.Distance+=maju;
    }
}
