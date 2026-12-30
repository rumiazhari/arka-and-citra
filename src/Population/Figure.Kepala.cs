using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

// The head is a smooth union of volumes, sampled by rays onto one fixed grid.
// Hair, hats and hijab reuse those rays: each is the surface below plus its
// own thickness, so nothing underneath can come through. Head units: chin
// -0.5, crown +0.5, eyes 0, z forward.
public partial class Figure
{
    private static readonly string[] NamaBentuk={"kedip","buka","senyum","marah","sedih","kaget"};
    private MeshInstance3D? wajahPart,kainPart;private readonly List<ShaderMaterial> longgarPart=new();
    private float dagu,tinggiKepala,tengah;
    private readonly List<(int Awal,int Jenis)> bagian=new();private readonly Dictionary<int,Vector3> kelopak=new();
    private Jaring wadah=null!;

    private static float Gabung(float a,float b,float k){float x=Max(k-Abs(a-b),0)/k;return Min(a,b)-x*x*k*.25f;}
    private static float Potong(float a,float b,float k)=>-Gabung(-a,-b,k);
    private static float Elipsoid(Vector3 p,Vector3 r){float a=(p/r).Length();return a<1e-5f?-Min(r.X,Min(r.Y,r.Z)):a*(a-1)/(p/(r*r)).Length();}
    private static float Kapsul(Vector3 p,Vector3 a,Vector3 b,float ra,float rb){var d=b-a;float t=Clamp((p-a).Dot(d)/d.LengthSquared(),0,1);return (p-a-d*t).Length()-Lerp(ra,rb,t);}
    private Vector3 PusatMata(int s)=>new(s*XMata*Rupa.JarakMata*Rupa.Lebar,0,.247f);
    private const float XMata=.166f,LMulut=.120f;
    private float JariMata=>.076f*Rupa.Mata;
    // Face proportions stretch the whole head, so painted and moving features
    // are always placed in the unstretched frame.
    private float Lar(float y)=>y<-.05f?-.05f+(y+.05f)*Rupa.Lonjong:y;
    private float Baku(float y)=>y<-.05f?-.05f+(y+.05f)/Rupa.Lonjong:y;
    private float Bentuk(Vector3 p)
    {
        var r=Rupa;p=new(p.X/r.Lebar,Baku(p.Y),p.Z);var q=new Vector3(Abs(p.X),p.Y,p.Z);float w=r.Wanita?1:0,g=r.Gemuk;
        float d=Elipsoid(p-new Vector3(0,.125f,-.060f),new(.338f,.362f+.012f*r.Muda,.418f+.018f*r.Muda));
        d=Gabung(d,Elipsoid(p-new Vector3(0,-.115f,.078f),new(.266f*(.35f+.65f*r.Rahang)+.35f*r.PipiIsi,.345f*(.6f+.4f*r.Dagu),.300f)),.10f);
        d=Gabung(d,(q-new Vector3(.186f*r.Rahang,-.245f+r.RahangY,.010f)).Length()-(.078f-.012f*w*(1-r.Muda)+.016f*Max(0,g)-.012f*r.Muda),.11f);
        // Age lowers the cheek towards the jaw line; youth keeps it high and full.
        if(r.Kerut>0)d=Gabung(d,(q-new Vector3(.158f,-.318f,.150f)).Length()-(.050f+.030f*r.Kerut),.09f);
        d=Gabung(d,(q-new Vector3(.034f*r.DaguL,-.405f*(.7f+.3f*r.Dagu),.276f-.022f*r.Muda)).Length()-(.070f-.010f*w-.010f*r.Muda),.09f);
        d=Gabung(d,(q-new Vector3(.185f,-.085f,.222f)).Length()-(.080f+.012f*r.Pipi+.5f*r.PipiIsi+r.PipiTulang),.08f);
        d=Gabung(d,(q-new Vector3(.170f,-.215f,.190f)).Length()-(.080f+1.5f*r.PipiIsi),.09f);
        d=Gabung(d,Kapsul(q,new(.05f,.080f,.340f),new(.215f,.078f,.240f),.040f-.008f*w-(r.Anak?.006f:0),.034f),.05f);
        d=Potong(d,-((q-new Vector3((XMata+.003f)*r.JarakMata,-.004f,.418f)).Length()-.098f),.07f);
        float hx=.368f+.050f*r.HidungP-.026f*r.Muda,lh=r.HidungL*(1-.14f*r.Muda);
        d=Gabung(d,Kapsul(p,new(0,.055f,.335f+.018f*r.HidungT-.012f*r.Muda),new(0,-.128f,hx),.022f,.037f*(.5f+.5f*lh)),.045f);
        d=Gabung(d,(p-new Vector3(0,-.150f,hx+.004f)).Length()-.042f*(.5f+.5f*lh),.03f);
        d=Gabung(d,(q-new Vector3(.064f*lh,-.160f,.356f)).Length()-.034f*lh,.026f);
        float bw=LMulut*r.Mulut,naik=r.SudutMulut*Min(1.3f,q.X*q.X/(bw*bw)),z=.352f-.20f*q.X*q.X/.05f*.5f;
        d=Gabung(d,Elipsoid(q-new Vector3(0,-.266f+naik,z),new(bw,.025f*r.Bibir*r.BibirAtas,.040f)),.030f);
        d=Gabung(d,Elipsoid(q-new Vector3(0,-.317f+naik,z-.004f),new(bw*.86f,.031f*r.Bibir*r.BibirBawah,.042f)),.030f);
        d=Potong(d,-(Kapsul(q,new(0,-.287f,.402f),new(bw*1.05f,-.287f+r.SudutMulut,.350f-.03f),.008f,.008f)),.022f);
        return d;
    }
    // Face landmarks in millimetres on the neutral head, read from the traced
    // surface: cheek span, nasal root to chin, pupils, inner and outer eye
    // corners, nose wings, mouth.
    public float[] UkurMuka()
    {
        float X(float y,float z0,float z1){float m=0;for(float z=z0;z<=z1;z+=.02f)for(float x=.60f;x>.01f;x-=.002f)if(Bentuk(new(x,y,z))<=0){m=Max(m,x);break;}return m;}
        float zy=0;for(float y=-.16f;y<.021f;y+=.03f)zy=Max(zy,X(y,.02f,.22f));
        float gn=-.62f;while(gn<-.3f){bool ada=false;for(float z=.12f;z<.36f&&!ada;z+=.02f)ada=Bentuk(new(0,gn,z))<=0;if(ada)break;gn+=.003f;}
        float al=X(-.160f,.355f,.375f);var o=PusatMata(1);float mata=JariMata*1.085f*Sin(1.42f),mm=tinggiKepala*h*1000;
        return [2*zy*mm,(.050f-gn)*mm,2*o.X*mm,2*(o.X-mata)*mm,2*(o.X+mata)*mm,2*al*mm,2*LMulut*Rupa.Mulut*Rupa.Lebar*mm];
    }
    private float Sinar(Vector3 o,Vector3 d,float awal=.72f)
    {
        float t=awal;for(int i=0;i<18;i++){float e=Bentuk(o+d*t);if(e<.0006f){if(i==0&&e<0&&awal<.72f)return Sinar(o,d);break;}t-=e*.92f;if(t<.02f)return .02f;}return t;
    }
    // One continuous level v covers chin underside, face and crown.
    private static (Vector3 O,Vector3 D) Garis(float f,float v)
    {
        float e=v>.20f?(v-.20f)/.30f*Pi/2:v<-.36f?(v+.36f)/.14f*Pi/2:0,y=Clamp(v,-.36f,.20f);
        return(new(0,y,0),new(Sin(f)*Cos(e),Sin(e),Cos(f)*Cos(e)));
    }
    // The head is symmetric: only one half is traced, each ray starting from
    // the depth its neighbour found.
    private const int TV=56,TF=72;private float[] tabel=null!,tabelJilbab=null!;
    private float[] Tabel(Func<float,float,(Vector3 O,Vector3 D)> garis)
    {
        var t=new float[(TV+1)*(TF+1)];
        System.Threading.Tasks.Parallel.For(0,TV+1,q=>{float lalu=.72f;for(int k=TF/2;k<=TF;k++){var(o,d)=garis(Lerp(-Pi,Pi,k/(float)TF),q/(float)TV);lalu=Sinar(o,d,Min(.72f,lalu+.05f));t[q*(TF+1)+k]=t[q*(TF+1)+TF-k]=lalu;}});
        return t;
    }
    private void Tabelkan()
    {
        tabel=Tabel((f,u)=>Garis(f,u-.5f));
        if(Rupa.Kerudung!=Kerudung.Tanpa)tabelJilbab=Tabel((f,u)=>{float e=Lerp(-Pi/2,Pi/2,u);return(Vector3.Zero,new(Sin(f)*Cos(e),Sin(e),Cos(f)*Cos(e)));});
    }
    private static float Baca(float[] t,float f,float u)
    {
        f=PosMod(f+Pi,Tau)/Tau*TF;u=Clamp(u,0,1)*TV;int k=Min((int)f,TF-1),q=Min((int)u,TV-1);float a=f-k,b=u-q;int i=q*(TF+1)+k;
        return Lerp(Lerp(t[i],t[i+1],a),Lerp(t[i+TF+1],t[i+TF+2],a),b);
    }
    private Vector3 Kulit(float f,float v,float tebal=0){var(o,d)=Garis(f,v);return o+d*(Baca(tabel,f,v+.5f)+tebal);}
    private Vector3 KeBadan(Vector3 q)=>new(q.X*tinggiKepala,tengah+q.Y*tinggiKepala,q.Z*tinggiKepala+.004f);
    private Vector3 KeKepala(Vector3 b)=>new(b.X/tinggiKepala,(b.Y-tengah)/tinggiKepala,(b.Z-.004f)/tinggiKepala);
    private static readonly float[] Tingkat={-.5f,-.478f,-.456f,-.436f,-.416f,-.396f,-.376f,-.358f,-.336f,-.316f,-.302f,-.2925f,-.2815f,-.270f,-.255f,-.238f,-.219f,-.200f,-.180f,-.160f,-.140f,-.115f,-.090f,-.065f,-.040f,-.012f,.018f,.050f,.080f,.110f,.140f,.170f,.200f,.236f,.272f,.308f,.344f,.380f,.416f,.458f,.5f};
    private static float Sudut(int k,int n){float t=k*2f/n-1;return Pi*(.55f*t+.45f*t*t*t);}
    private void Mulai(int jenis)=>bagian.Add((wadah.Jumlah,jenis));

    // Thickness of the hair at azimuth a and level v; the hairline is its zero.
    private readonly Profil garisDepan=new(new(0,.335f,0),new(.55f,.325f,0),new(.88f,.205f,0),new(1.12f,.130f,0),new(1.30f,-.015f,0),new(1.46f,-.045f,0),new(1.62f,.075f,0),new(1.95f,.070f,0),new(2.2f,-.10f,0),new(2.55f,-.245f,0),new(Pi,-.265f,0));
    private float BatasRambut(float f)
    {
        float a=Abs(f),v=garisDepan.Di(a).W*(a<1.2f?Rupa.Dahi:1);
        if(Rupa.Wanita&&a>1.12f&&a<1.6f)v+=.03f;
        if(!Rupa.Wanita&&Rupa.Umur>48)v+=.045f*Exp(-Pow((a-.62f)/.3f,2))*Rupa.Kerut;
        if(Rupa.Gaya==Hair.Bowl)v=a<1.2f?.19f:Min(v,.02f);
        return v;
    }
    private bool TopiMenekan=>Rupa.Topi is Topi.Peci or Topi.PeciPutih or Topi.Pet or Topi.Udeng or Topi.Helm or Topi.HelmOjol or Topi.Caping;
    private float TebalRambut(float f,float v)
    {
        var g=Rupa.Gaya;if(g==Hair.Bald)return 0;float a=Abs(f),atas=Halus(.05f,.40f,v),t=g switch
        {
            Hair.Buzz=>.016f,Hair.Crop or Hair.Peci or Hair.Cap=>Lerp(.018f,.062f,atas),Hair.Wave=>Lerp(.028f,.085f,atas),Hair.Curl=>Lerp(.045f,.100f,atas),Hair.Spikes=>Lerp(.022f,.060f,atas),
            Hair.Bowl=>.055f,Hair.Pixie=>Lerp(.030f,.070f,atas),Hair.Bob or Hair.Long or Hair.Fringe=>Lerp(.050f,.060f,atas),_=>.032f
        };
        float klm=g switch{Hair.Buzz=>0,Hair.Curl=>.30f*Sin(f*11+Sin(v*31)*2)*Cos(v*37+f*3),Hair.Wave=>.26f*Sin(f*7+v*16),Hair.Crop or Hair.Pixie or Hair.Spikes=>.20f*Sin(f*9+v*9),_=>.10f*Sin(f*13+v*3)};
        t*=1+klm;if(g is Hair.Crop or Hair.Wave&&!Rupa.Wanita)t+=.030f*Halus(.28f,.40f,v)*Exp(-Pow((a-.15f)/.7f,2));
        if(TopiMenekan)t=Min(t,.022f);return t;
    }
    // Outermost surface under any headgear.
    private float hoodTebal;
    private Vector3 Luar(float f,float v,float tambah)
    {
        if(Rupa.Kerudung!=Kerudung.Tanpa){var(o,d)=Garis(f,v);var p=o+d*(Baca(tabel,f,v+.5f)+.03f);var n=p.Normalized();return n*(JariJilbab(n,1)+tambah);}
        return Kulit(f,v,(v>BatasRambut(f)?TebalRambut(f,v):0)+tambah);
    }

    private void Kepala(Jaring j)
    {
        var r=Rupa;wadah=j;dagu=shoulder+.040f+.014f*Min(1,r.Muda*2);tinggiKepala=.990f-dagu;tengah=dagu+tinggiKepala*.5f;
        var ik=new Ikat(head);bool jilbab=r.Kerudung!=Kerudung.Tanpa;var kulit=r.Kulit;
        // Skin. Behind a hijab only the front is needed.
        Tabelkan();Mulai(1);j.Bahan=BMuka;int kol=jilbab?40:56;var muka=new Vector3[41*(kol+1)];
        System.Threading.Tasks.Parallel.For(0,41,q=>{float lalu=.72f;for(int k=kol/2;k<=kol;k++){var(o,d)=Garis(jilbab?(k/(float)kol*2-1)*1.62f:Sudut(k,kol),Max(-.5f,Lar(Tingkat[q])));lalu=Sinar(o,d,Min(.72f,lalu+.05f));var p=o+d*lalu;muka[q*(kol+1)+k]=p;muka[q*(kol+1)+kol-k]=new(-p.X,p.Y,p.Z);}});
        j.Kisi(40,kol,!jilbab,(q,k)=>{
            float f=jilbab?(k/(float)kol*2-1)*1.62f:Sudut(k,kol),v=Tingkat[q];var p=muka[q*(kol+1)+k];var pb=new Vector3(p.X/r.Lebar,Baku(p.Y),p.Z);
            float cekung=1-.55f*Exp(-Pow((Abs(pb.X)-XMata)/.075f,2)-Pow((p.Y-.045f)/.045f,2))*Halus(.1f,.25f,p.Z)-.45f*Halus(-.42f,-.5f,p.Y);
            return new(KeBadan(p),Ruang(kulit,cekung),new(pb.X,pb.Y),ik,p.Z>.02f?1:0);},KeBadan(Vector3.Zero));
        Mata(j,ik);
        if(!jilbab)Telinga(j,ik);
        if(r.Kacamata)Kacamata(j,ik);
        if(jilbab)Jilbab(j);else{Rambut(j,ik);JanggutKumis(j,ik);}
        Tudung(j,ik);
    }

    private void Mata(Jaring j,Ikat ik)
    {
        var r=Rupa;float rr=JariMata;
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;var o=PusatMata(s);Mulai(0);j.Bahan=BMata;
            j.Kisi(10,12,false,(q,k)=>{float a=Lerp(-1.35f,1.35f,k/12f),e=Lerp(-1.1f,1.1f,q/10f);return new(KeBadan(o+new Vector3(Sin(a)*Cos(e),Sin(e),Cos(a)*Cos(e))*rr),Ruang(Colors.White,1),new(a+s*.03f,e),ik);},KeBadan(o));
            j.Bahan=BLid;
            for(int atas=1;atas>=0;atas--)
            {
                Mulai(atas==1?2:3);int up=atas;
                j.Kisi(6,16,false,(q,k)=>{float a=Lerp(-1.42f,1.42f,k/16f),v=q/6f;kelopak[j.Jumlah]=new(s,a,v);
                    return new(KeBadan(Kelopak(s,up==1,a,v,0)),Ruang(r.Kulit.Darkened(r.Wanita?.10f:.05f),up==1?1:.85f),new(a,up==1?v*(r.Wanita?.62f:.95f):1.2f+v),ik);},KeBadan(o));
            }
        }
    }
    // Lid shell round the eyeball; v runs from the lash edge into the socket.
    private Vector3 Kelopak(int s,bool atas,float a,float v,float tutup)
    {
        float luar=a*s,sudut=Cos(Clamp(a,-1.42f,1.42f)*1.06f),buka=(.40f*(.4f+.6f*Rupa.Mata)*Rupa.BukaMata-.12f*Rupa.Kerut*(1+Max(0,luar)*.5f))*Pow(Max(0,sudut),.6f),miring=.10f*luar+Rupa.Miring*.5f*luar;
        float ea=buka+miring-.02f,eb=-.40f*Pow(Max(0,sudut),.75f)+miring;
        float e0=atas?Lerp(ea,eb+.05f,tutup):Lerp(eb,eb+.06f,tutup),e=atas?Lerp(e0,1.45f,v):Lerp(e0,-1.40f,v);
        float r=JariMata*(1.085f+(v<.05f?-.03f:.02f*Sin(Min(1,v*3)*Pi)));
        return PusatMata(s)+new Vector3(Sin(a)*Cos(e),Sin(e),Cos(a)*Cos(e))*r;
    }
    private void Telinga(Jaring j,Ikat ik)
    {
        Mulai(0);foreach(int s in new[]{-1,1})
        {
            var o=new Vector3(s*.322f*Rupa.Lebar,-.030f,-.030f);var b=new Basis(Vector3.Up,s*.42f)*new Basis(Vector3.Right,-.16f);
            j.Bahan=BKulit;
            // Dish with a rolled rim: the depth rises to the rim and falls behind it.
            j.Kisi(8,20,true,(q,k)=>{float t=q/8f,a=Tau*k/20,cy=Sin(a),cz=Cos(a),lob=cy<0?1-.28f*-cy:1;float rad=t<.75f?t/.75f:1-(t-.75f)*.9f,x=t<.75f?.012f+.034f*Halus(.45f,1,t/.75f)-.010f*Exp(-Pow((t-.35f)/.12f,2)):.046f-.05f*(t-.75f)/.25f;
                return new(KeBadan(o+b*new Vector3(s*x,cy*.098f*rad,cz*.056f*rad*lob-.02f)),Ruang(Rupa.Kulit,t<.55f?.25f+.5f*t:1),default,ik);},KeBadan(o-new Vector3(s*.05f,0,0)));
        }
    }
    private void Kacamata(Jaring j,Ikat ik)
    {
        Mulai(0);j.Bahan=BKulitSepatu;var c=new Color(Rupa.U(Rupa.Benih,601)<.5f?"1c1a1c":"6b4526");float z=.392f,L=Rupa.Lebar;bool jil=Rupa.Kerudung!=Kerudung.Tanpa;
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;var p=new Vector3[17];var w=new float[17];for(int k=0;k<17;k++){float a=Tau*k/16;p[k]=KeBadan(new(s*XMata*L+.098f*Kain.Superelips(Cos(a),2.6f),-.008f+.072f*Kain.Superelips(Sin(a),2.6f),z-.16f*Pow(.158f+s*.098f*Cos(a)*1,2)));w[k]=.0011f;}
            j.Pipa(p,w,c,ik,6);
            j.Pipa([KeBadan(new(s*(.158f*L+.098f),.012f,z-.02f)),KeBadan(new(s*.318f*L,.012f,.26f)),KeBadan(new(s*L*(jil?.31f:.362f),.012f,jil?.12f:-.02f))],[.0011f,.0011f,.0010f],c,ik,5);
        }
        j.Pipa([KeBadan(new(.101f-XMata*L,.004f,z)),KeBadan(new(0,.014f,z+.012f)),KeBadan(new(XMata*L-.101f,.004f,z))],[.0011f,.0011f,.0011f],c,ik,5);
    }

    private static float U(int b,int k)=>Population.Rupa.U(b,k);
    private void Rambut(Jaring j,Ikat ik)
    {
        var r=Rupa;var g=r.Gaya;if(g==Hair.Bald)return;Mulai(0);j.Bahan=BRambut;var c=r.Rambut;
        j.Kisi(16,56,true,(q,k)=>{
            float f=Sudut(k,56),v0=BatasRambut(f)-.012f,u=q/16f,v=Lerp(v0,.5f,u*u*.45f+u*.55f),e=(v-v0),tepi=Clamp(e/.055f,0,1),t=TebalRambut(f,v);
            float isi=q==0?-.014f:t*Sqrt(1-(1-tepi)*(1-tepi));
            return new(KeBadan(Kulit(f,v,isi)),Ruang(c,Lerp(.55f,1,tepi)*(.78f+.22f*Sin(f*13+v*9))),new(f*.35f,v),ik);},KeBadan(new(0,.1f,0)));
        void Helai(Vector3 a,Vector3 b,Vector3 d,float w,float pipih=.45f,Vector3? datar=null)=>j.Pipa([KeBadan(a),KeBadan(a.Lerp(b,.5f)+(b-a).Length()*.12f*d),KeBadan(b),KeBadan(b+(b-a)*.25f-d*.02f)],[w*.8f,w,w*.62f,.0004f],Ruang(c,.95f),ik,6,pipih,6,datar);
        if(!TopiMenekan)
        {
            int n=g switch{Hair.Spikes=>34,Hair.Wave=>26,Hair.Curl=>58,Hair.Crop=>15,Hair.Pixie=>16,Hair.Fringe or Hair.Bowl=>11,_=>0};
            for(int i=0;i<n;i++)
            {
                float a=U(r.Benih,610+i),b=U(r.Benih,650+i);
                if(g is Hair.Fringe or Hair.Bowl){float f=Lerp(-.78f,.78f,i/(n-1f));var p=Kulit(f,.375f,.052f);var q=Kulit(f*1.05f+.05f,.155f+.03f*b,.022f);Helai(p,q,new(Sin(f),.15f,Cos(f)),.0125f,.40f,new(Cos(f),0,-Sin(f)));}
                else if(g==Hair.Curl){float f=(a*2-1)*Pi,v=Lerp(Max(.16f,BatasRambut(f)+.05f),.495f,Sqrt(b));j.Bola(KeBadan(Kulit(f,v,TebalRambut(f,v)*.9f)),new Vector3(1,1,1)*(.0070f+.0035f*a),Ruang(c,.9f+.1f*b),ik,5,8);}
                else if(g is Hair.Crop or Hair.Wave or Hair.Pixie)
                {
                    // A flat lock combed over the scalp from the crown to the hairline.
                    float x=(i+.5f+.5f*(a-.5f))/n*2-1,belah=(U(r.Benih,640)-.5f)*.5f,depan=x*(g==Hair.Pixie?1.05f:.74f);var d0=new Vector3(x*.55f,1,-.42f+.25f*b).Normalized();
                    float v1=BatasRambut(depan)+(g==Hair.Pixie?-.035f:.018f)+.03f*b,cv=Cos(v1*Pi);var d1=new Vector3(Sin(depan+belah*.4f)*cv,Sin(v1*Pi),Cos(depan+belah*.4f)*cv);
                    var jalur=new Vector3[6];for(int k=0;k<6;k++){float t=k/5f;var d=d0.Lerp(d1,t);d.X+=belah*.35f*Sin(t*Pi)+(g==Hair.Wave?.07f*Sin(t*7+a*6):0);d=d.Normalized();float f=Atan2(d.X,d.Z),v=Asin(d.Y)/Pi;
                        jalur[k]=KeBadan(Kulit(f,v,TebalRambut(f,Max(v,BatasRambut(f)+.02f))*Lerp(.80f,g==Hair.Pixie?.55f:.95f,t)+.012f*Sin(t*Pi)*(.4f+a)));}
                    j.Pipa(jalur,[.003f,.0085f,.0105f,.0100f,.0070f,.0006f],Ruang(c,.80f+.2f*b),ik,8,.42f,10,new(Cos(depan),0,-Sin(depan)));
                }
                else{float f=(a*2-1)*(g==Hair.Spikes?Pi:1.25f),v=Lerp(.30f,.47f,b);float t=TebalRambut(f,v);var p=Kulit(f,v,t*.6f);var arah=g==Hair.Spikes?(p*new Vector3(1,1.1f,1)).Normalized()*.13f+new Vector3(0,.03f,.03f):new Vector3(Sin(f)*.03f+.05f*(a-.3f),.045f+.03f*b,.10f);Helai(p,p+arah,Vector3.Up,g==Hair.Spikes?.0088f:.0090f,.6f);}
            }
        }
        Ikat Turun(float y)=>new(head,chest,Halus(shoulder+.085f,shoulder-.01f,y));
        if(g is Hair.Bob or Hair.Long||g==Hair.Fringe&&r.Wanita)
        {
            // A curtain that leaves the head and stays outside neck and back.
            float bawah=g==Hair.Bob?dagu+.006f:shoulder-.075f;
            j.Kisi(14,36,false,(q,k)=>{float t=q/14f,f=Lerp(1.28f,Tau-1.28f,k/36f),fz=f>Pi?f-Tau:f;float sisi=Pow(Abs(Sin(f)),2.5f);if(Cos(f)>0)sisi=1;float akhir=g==Hair.Bob?bawah+.010f*(1-sisi):Lerp(bawah,shoulder+.034f,sisi)+.006f*Sin(f*9);
                var p0=KeBadan(Kulit(fz,.10f,TebalRambut(fz,.12f)*.92f));float y=Lerp(p0.Y,akhir,t);var h2=new Vector2(p0.X,p0.Z);float len=h2.Length()*(1+.05f*Sin(t*Pi)-(g==Hair.Bob?.10f*t*t:.02f*t));
                if(y<shoulder+.03f){var e=baju.Di(y);len=Max(len,(e.D-e.Z)*Abs(Cos(f))+.010f);}
                len+=.0028f*Sin(f*21+t*2)*t;return new(new(Sin(f)*len,y,Cos(f)*len),Ruang(c,.70f+.30f*Sin(f*21+t*2)),new(f*.35f,-t),Turun(y));},new(0,dagu,0));
        }
        if(g is Hair.Bun or Hair.Pony or Hair.Braid or Hair.Braids)
        {
            bool dua=g==Hair.Braids;
            foreach(int s in dua?new[]{-1,1}:new[]{0})
            {
                var akar=Kulit(dua?s*2.35f:Pi,g==Hair.Bun?.17f:dua?-.05f:.20f,.03f);var n=new Vector3(dua?s*.5f:0,.1f,-1).Normalized();
                if(g==Hair.Bun){j.Bola(KeBadan(akar+n*.075f),new Vector3(.118f,.110f,.095f)*tinggiKepala,Ruang(c,1),ik,8,14);j.Pipa([KeBadan(akar+new Vector3(-.10f,.02f,-.02f)),KeBadan(akar+new Vector3(0,.11f,-.085f)),KeBadan(akar+new Vector3(.10f,.02f,-.02f)),KeBadan(akar+new Vector3(.02f,-.09f,-.11f))],[.006f,.010f,.009f,.003f],Ruang(c,.8f),ik,7);continue;}
                float pjg=g==Hair.Pony?.62f:.78f;var jalur=new Vector3[9];var w=new float[9];
                for(int k=0;k<9;k++){float t=k/8f;var p=akar+n*(.02f+.13f*Sin(Min(1,t*1.8f)*Pi*.5f)+.02f*t)+Vector3.Down*(pjg*t*t*.75f+pjg*.25f*t);if(dua)p+=new Vector3(s*.05f*t,0,0);jalur[k]=KeBadan(p);
                    if(jalur[k].Y<shoulder+.03f){var e=baju.Di(jalur[k].Y);jalur[k].Z=Min(jalur[k].Z,-(e.D-e.Z)-.020f);}
                    w[k]=g==Hair.Pony?.0165f*Pow(Sin(Pi*Min(1,.18f+t*.80f)),.7f):.0112f*(1-.45f*t)*(k%2==0?1.12f:.86f);}
                w[8]=.0008f;j.Pipa(jalur,w,Ruang(c,1),new(head,chest,.35f),10,.85f,16);
                j.Bahan=1;j.Bola(jalur[1]*.7f+jalur[0]*.3f,new(.0105f,.0065f,.0105f),r.CAtas.Lightened(.2f),ik,5,10);j.Bahan=BRambut;
            }
        }
    }
    private void JanggutKumis(Jaring j,Ikat ik)
    {
        var r=Rupa;j.Bahan=BRambut;var c=r.Rambut;
        if(r.Kumis){Mulai(1);foreach(int s in new[]{-1,1}){Vector3 P(float x,float y){float f=Atan2(x*r.Lebar,.40f);var q=Kulit(f,Lar(y),.003f);return KeBadan(q);}
            j.Pipa([P(s*.001f,-.233f),P(s*.036f,-.238f),P(s*.072f,-.250f),P(s*.100f,-.268f)],[.0022f,.0032f,.0026f,.0005f],Ruang(c,1),ik,7,.55f,8);}}
        if(r.Janggut)
        {
            Mulai(1);
            j.Kisi(8,20,false,(q,k)=>{float x=k/20f*2-1,f=x*1.05f,t=q/8f,atas=Lerp(-.335f,-.13f,Pow(Abs(x),1.8f)),v=Lerp(Max(-.495f,Lar(-.49f)),Lar(atas),t),tepi=Sin(Pi*Clamp(t,0,1))*Pow(1-x*x,.3f);
                var p=Kulit(f,v,q is 0 or 8||k is 0 or 20?-.008f:.026f*Sqrt(tepi));p.Y-=.03f*(1-t)*(1-x*x)*(r.Iman==Iman.Islam?1.6f:.6f);return new(KeBadan(p),Ruang(c,.7f+.3f*Sin(f*40)),new(f*.35f,v),ik);},KeBadan(Vector3.Zero));
        }
    }

    // ---- hijab --------------------------------------------------------------
    private float JariJilbab(Vector3 n,float t)
    {
        float s=Baca(tabelJilbab,Atan2(n.X,n.Z),Asin(Clamp(n.Y,-1,1))/Pi+.5f);var e=new Vector3(.372f,.468f,.455f);float a=1/(n/e).Length();
        return Lerp(s+.010f,Max(s+.032f,a),Halus(0,.30f,t));
    }
    private readonly List<Vector3[]> kolomJilbab=new();
    private Ikat IkatJilbab(Vector3 p,float f,float ikut=0)
    {
        float kep=Max(ikut,Halus(shoulder+.018f,shoulder+.070f,p.Y)),sisi=Halus(.50f,.93f,Abs(Sin(f)))*Halus(shoulder+.006f,shoulder-.055f,p.Y);
        return kep>0?new(chest,head,kep):new(chest,arms[Sin(f)>0?1:0],sisi*.30f);
    }
    // Voile and pashmina keep a soft crease above the middle of the brow.
    private float Lengkung(float a)
    {
        if(Rupa.Kerudung is not (Kerudung.SegiEmpat or Kerudung.Pashmina))return 0;
        float d=Abs(a>Pi?Tau-a:a)/.34f;return .030f*Exp(-d*Sqrt(d+.02f));
    }
    // Cloth pinned at a point hangs in folds that fan out from the pin and widen
    // with distance; their number round it follows Cerda et al. 2004, eq. 9:
    // n ~ (R/lg)^(3/4) / ln(R/R*)^(1/4), about 16 for a 75 cm triangle of voile.
    private float LipitJilbab(float f,float y,out float lip)
    {
        var k=Rupa.Kerudung;float x=f*.105f,z=shoulder+.034f-y,jauh=Sqrt(x*x+z*z),depan=Halus(1.25f,.45f,Abs(f)),fase=Acak(20)*6;
        float tegak=Pow(Abs(Sin((k is Kerudung.Khimar or Kerudung.Niqab?5.5f:7f)*f+fase+.5f*Sin(3*f+fase))),.8f);
        // Round crests and round valleys here: a sharp valley would fall between two columns.
        float kipas=.5f+.5f*Cos(11*Atan2(x,Max(.010f,z))+.5f*Sin(jauh*26+fase));
        // An instant khimar has no pin: soft hammock folds sag under the chin.
        if(k is Kerudung.Khimar or Kerudung.Niqab){float ayun=.5f+.5f*Sin((z+.55f*x*x/.105f)*150+fase);kipas=Lerp(tegak,ayun,Halus(.095f,.045f,jauh)*.8f);}
        lip=Lerp(tegak,kipas,depan);return Min(k is Kerudung.Khimar or Kerudung.Niqab?.0105f+.0065f*Halus(.10f,.22f,z):.0118f,.105f*Max(0,jauh))*lip;
    }
    public enum Gantung { Ujung2, Segitiga, Silang, Sport, Khimar, Prancis }
    public Gantung GayaJilbab
    {
        get
        {
            var r=Rupa;float a=Acak(23);if(r.Seragam)return Gantung.Khimar;
            return r.Kerudung switch{Kerudung.Pashmina=>Gantung.Silang,Kerudung.SegiEmpat=>a<.34f?Gantung.Ujung2:a<.68f?Gantung.Segitiga:Gantung.Silang,
                Kerudung.Khimar=>r.Atasan!=Atasan.Gamis&&r.Umur<45&&a<.26f?Gantung.Sport:a<.62f?Gantung.Prancis:Gantung.Khimar,_=>a<.5f?Gantung.Prancis:Gantung.Khimar};
        }
    }
    private Vector3[] KolomJilbab(float a)
    {
        // a = 0 above the brow, Pi under the chin. Every column runs from the
        // face opening over the head to its own place on the hem.
        var r=Rupa;bool niqab=r.Kerudung==Kerudung.Niqab;float atas=niqab?.118f:.262f,bawah=Max(-.488f,Lar(-.478f));
        float f0=1.06f*Sin(a),v0=(atas+bawah)*.5f+(atas-bawah)*.5f*Cos(a)+Lengkung(a);var d0=Kulit(f0,v0).Normalized();
        float f=a<=Pi?Pi-a:-(a-Pi);float sn=Sin(f),cs=Cos(f),sisi=sn*sn;
        float turun=Lerp(cs>0?1.12f:.47f,.66f,sisi);var d1=new Vector3(sn*Cos(turun),-Sin(turun),cs*Cos(turun));
        var p=new List<Vector3>();float ubun=Halus(-.75f,.8f,Cos(a));var lewat=((d0+d1)*.5f).Lerp(new(0,1.15f,-.10f),ubun);
        for(int i=0;i<=12;i++){float t=i/12f;var d=(d0*((1-t)*(1-t))+lewat*(2*t*(1-t))+d1*(t*t)).Normalized();p.Add(KeBadan(d*JariJilbab(d,t)));}
        // Free fall: neck slope, shoulder support, hem.
        // Lengths at front, back and side follow how each kind is worn: a scarf to
        // the chest or waist, a khimar to elbow or hip, a sports bergo to the collar.
        var g=GayaJilbab;float ujung=Exp(-Pow((Abs(f)-.34f)/.30f,2)),runcing=Exp(-Pow(f/.46f,2)),lurus=Halus(.12f,.80f,sisi),belakang=Pow(Max(0,-cs),Acak(30)<.5f?7:2.5f);
        float pjg=(g switch{
            Gantung.Ujung2=>Lerp(cs>0?.150f+.050f*ujung:.150f+.095f*belakang,.098f,lurus),
            Gantung.Segitiga=>Lerp(cs>0?.120f+.120f*runcing:.145f+.110f*belakang,.080f,lurus),
            Gantung.Silang=>Lerp(cs>0?.100f:.150f+.060f*belakang,.082f,lurus),
            Gantung.Sport=>Lerp(.094f,.074f,lurus),
            Gantung.Prancis=>Lerp(cs>0?.205f+.055f*runcing:.235f+.050f*belakang,.150f,lurus),
            _=>Lerp(cs>0?.215f:.225f+.055f*belakang,.150f,lurus)})*(r.Anak?.80f:r.Seragam?.72f:1);
        float dada=0;for(float y=shoulder-.02f;y>shoulder-pjg-.012f;y-=.012f){var e=baju.Di(y);dada=Max(dada,cs>0?e.D+e.Z:e.D-e.Z);}
        float w=armX+lenganBaju.Di(shoulder-.018f).W+.010f,dd=dada+.010f;
        float rs=Pow(Pow(Abs(sn)/w,2.5f)+Pow(Abs(cs)/dd,2.5f),-1/2.5f),bh=shoulder;
        Vector3 K(float rad,float y)=>new(sn*rad,y,cs*rad+(cs>0?0:0));
        var akhir=p[^1];float ra=new Vector2(akhir.X,akhir.Z).Length();
        // A khimar or niqab falls like a tent from cheek to shoulder and hides the neck.
        bool tenda=g is Gantung.Khimar or Gantung.Prancis;
        // Behind, every long cloth hangs plumb from the crown rather than following the nape.
        float jatuh=cs<0&&g!=Gantung.Sport?.60f:tenda?.35f:0,rl=lenganBaju.Di(shoulder-.018f).W,xb=armX+.0225f;
        // The slope runs on from the neck into the round of the deltoid, so the
        // shoulder has neither shelf nor corner.
        float puncak=shoulder-.030f+Sqrt(Max(0,rl*rl-.0225f*.0225f))+.0065f;
        float r1=Lerp(Lerp(Max(leher+.026f,ra*.95f),dd,jatuh),armX*(tenda?.76f:.80f),sisi),y1=Lerp(shoulder+(cs<0?.030f:tenda?.020f:.026f),shoulder+(tenda?.050f:.041f),sisi),r2=Lerp(rs*.90f,xb,sisi),y2=Lerp(shoulder-.004f,puncak,sisi);
        var kendali=new List<Vector3>{p[^2],akhir,K(r1,y1),K(r2,y2),K(rs,shoulder-Min(Lerp(.040f,.034f,sisi),pjg*.38f)),K(rs*1.02f+.003f,bh-pjg*.66f),K(rs*(tenda?1.09f:1.05f)+.005f,bh-pjg)};
        for(int s=1;s<kendali.Count-1;s++)for(int k=1;k<=4;k++)
        {
            float u=k/4f;var a0=kendali[s-1];var b=kendali[s];var c=kendali[s+1];var d=kendali[Min(s+2,kendali.Count-1)];
            var q=.5f*(2*b+(c-a0)*u+(2*a0-5*b+4*c-d)*u*u+(3*b-a0-3*c+d)*u*u*u);
            float t=(s-1+u)/(kendali.Count-2);q+=new Vector3(sn,0,cs)*(LipitJilbab(f,q.Y,out _)*Halus(.08f,.45f,t));p.Add(q);
        }
        return p.ToArray();
    }
    private float LuarJilbab(float f,float y)
    {
        // Radius of the finished hijab at an azimuth and height.
        float a=f>=0?Pi-f:Pi-f;a=PosMod(a,Tau);float x=a/Tau*KOL;int i=(int)x%KOL;float u=x-(int)x,best=0;
        foreach(int q in new[]{i,(i+1)%KOL}){var c=kolomJilbab[q];float b=0;if(y<c[^1].Y)b=new Vector2(c[^1].X,c[^1].Z).Length();for(int k=1;k<c.Length;k++){var p=c[k-1];var n=c[k];if((p.Y-y)*(n.Y-y)<=0){float t=Abs(n.Y-p.Y)<1e-6f?0:(y-p.Y)/(n.Y-p.Y);b=Max(b,new Vector2(Lerp(p.X,n.X,t),Lerp(p.Z,n.Z,t)).Length());}}best=Max(best,b);}
        return best;
    }
    public const int KOL=96;public int TudungAwal,TudungAkhir;public int TulangPanggul=>root;public float SendiLengan=>armX;public float SendiBahu=>shoulder;
    private void Jilbab(Jaring j)
    {
        var r=Rupa;var c=r.CKerudung;Mulai(1);j.Bahan=1.25f+(int)r.MKerudung;kolomJilbab.Clear();TudungAwal=j.Jumlah;
        for(int k=0;k<KOL;k++)kolomJilbab.Add(KolomJilbab(Tau*k/KOL));int n=kolomJilbab[0].Length-1;
        j.Kisi(n,KOL,true,(q,k)=>{var p=kolomJilbab[k%KOL][q];float a=Tau*k/KOL,f=a<=Pi?Pi-a:Pi-a;float baris=q<=12?q:12+(q-12)*.75f,t=baris/27;LipitJilbab(f,p.Y,out float lip);
            return new(p,Ruang(q>=n-1?c.Darkened(.13f):c,q<=12?Lerp(.72f,1,Halus(0,.12f,t)):Lerp(1,.12f+.88f*lip,Halus(.45f,.62f,t))),new(a*.095f*h,(baris*.012f+.3f)*h),q<=11?new(head):IkatJilbab(p,f,1-Halus(11,17,q)),q>16?.5f*Halus(.6f,1,t):0);},KeBadan(new(0,-.1f,0)),k=>k>=KOL/2);
        TudungAkhir=j.Jumlah;
        // Rolled edge round the face, and the cap band just inside it.
        var tepi=new Vector3[KOL+1];var tw=new float[KOL+1];for(int k=0;k<=KOL;k++){tepi[k]=kolomJilbab[k%KOL][0];tw[k]=.0030f;}
        j.Bahan=1;j.Pipa(tepi,tw,Ruang(c.Darkened(.10f),1),new(head),6,1,KOL);
        if(r.Kerudung is Kerudung.SegiEmpat or Kerudung.Pashmina)
        {
            var dalam=r.CAtas.Darkened(.25f);
            j.Kisi(2,20,false,(q,k)=>{float f=Lerp(-.98f,.98f,k/20f),v0=.262f*1;float a=Asin(Clamp(f/1.06f,-1,1));{float bw=Max(-.488f,Lar(-.478f));v0=(bw+.262f)*.5f+(.262f-bw)*.5f*Cos(a)+Lengkung(a);}var p=Kulit(f,v0-.030f+.030f*q,.004f+.004f*q);return new(KeBadan(p),Ruang(dalam,.9f),default,new(head));},KeBadan(Vector3.Zero));
        }
        // A second, longer tier shows below the hem.
        var gaya=GayaJilbab;if(gaya is Gantung.Khimar or Gantung.Prancis&&!r.Seragam&&Acak(26)<(r.Kerudung==Kerudung.Niqab?.35f:.50f))
        {
            j.Bahan=1.25f+(int)r.MKerudung;var cb=Acak(27)<.25f?c.Lightened(.16f):c.Darkened(.07f);
            j.Kisi(4,KOL,true,(q,k)=>{var w=kolomJilbab[k%KOL];float a=Tau*k/KOL,f=a<=Pi?Pi-a:Pi-a,t=q/4f;var atas=w[n-3];var bawah=w[n]+Vector3.Down*.034f;var p=atas.Lerp(bawah,t);float rr=new Vector2(p.X,p.Z).Length(),lip=.5f+.5f*Sin(f*13+Acak(20)*9);
                var o=new Vector3(p.X,0,p.Z)/rr*(-.0085f*(1-t)-.0020f+.0045f*(lip-.6f)*Halus(.6f,1,t));return new(p+o,Ruang(q==4?cb.Darkened(.12f):cb,Lerp(.35f,.55f+.45f*lip,Halus(.55f,1,t))),new(a*.095f*h,p.Y*h),IkatJilbab(p,f),.5f);},KeBadan(new(0,-.1f,0)),k=>k>=KOL/2);
        }
        if(r.Kerudung==Kerudung.Khimar&&!r.Seragam&&Acak(21)<.6f) // stiff visor of an instant khimar
            j.Kisi(4,20,false,(q,k)=>{float x=k/20f*2-1,f=x*.92f,u=q/4f;var p=Kulit(f,.262f-.055f*x*x,.018f);p+=new Vector3(Sin(f)*.3f,-.10f,1).Normalized()*(.034f*u*(1-x*x));return new(KeBadan(p),Ruang(c.Darkened(.06f),1),default,new(head));},KeBadan(new(0,.1f,0)));
        int sis=Acak(22)<.5f?-1:1;bool sampir=gaya==Gantung.Silang;
        if(sampir)Selendang(j,sis,r.Kerudung==Kerudung.Pashmina);
        else if(r.Kerudung==Kerudung.SegiEmpat){j.Bahan=BKulitSepatu;var pin=kolomJilbab[KOL/2][15];j.Bola(pin+new Vector3(0,0,.003f),new(.0042f,.0042f,.0026f),new("d9b45a"),new(chest,head,.6f),4,8);}
        if(r.Kerudung==Kerudung.Niqab)Cadar(j);
        // French khimar tied at the nape: a knot and two flat ends.
        if(gaya==Gantung.Prancis&&!r.Seragam&&Acak(31)<.45f)
        {
            j.Bahan=1.25f;var ct=c.Darkened(.06f);Vector3 B(float x,float y,float u)=>new(x,y,-LuarJilbab(Pi,y)-u);float yk=shoulder+.052f;var ik=new Ikat(chest,head,.55f);
            foreach(int s in new[]{-1,1})
            {
                float l=.115f+.03f*Acak(32+s);j.Pipa([B(s*.002f,yk,.004f),B(s*.010f,yk-.012f,.010f),B(s*.017f,yk-l*.55f,.005f),B(s*.021f,yk-l,.004f),B(s*.0215f,yk-l-.002f,.004f)],[.0045f,.0075f,.0098f,.0120f,.0004f],Ruang(ct,1),ik,8,.24f,10,Vector3.Right);
                j.Pipa([B(s*.002f,yk,.003f),B(s*.030f,yk+.010f,-.003f),B(s*.046f,yk+.018f,-.016f)],[.0050f,.0050f,.0030f],Ruang(ct,.8f),new(head),8,.45f,6,Vector3.Up);
            }
            j.Bola(B(0,yk,.007f),new(.0095f,.0085f,.0075f),Ruang(ct,1),ik,6,10);
        }
    }
    // The long end: from under one cheek, spread over the chest, gathered on the
    // other shoulder and let down behind it. Its folds run along the cloth and
    // crowd together where the shoulder carries it.
    private void Selendang(Jaring j,int sis,bool panjang)
    {
        var c=Rupa.CKerudung;const int R=40,K=14;float kecil=Rupa.Anak?.85f:1;j.Bahan=1.25f+(int)Rupa.MKerudung;
        static float Lewat(float u,params (float U,float V)[] k){for(int i=1;i<k.Length;i++)if(u<=k[i].U){float t=(u-k[i-1].U)/(k[i].U-k[i-1].U);return Lerp(k[i-1].V,k[i].V,t*t*(3-2*t));}return k[^1].V;}
        float sejajar=Acak(24)*.012f,jatuh=panjang?-.215f:-.165f;
        (float F,float Y) Di(float u,float v)
        {
            float f=sis*Lewat(u,(0,-1.30f),(.70f,1.34f),(1,2.55f)),a=Lewat(u,(0,.060f),(.32f,.036f+sejajar),(.70f,.047f),(1,.026f)),b=Lewat(u,(0,-.030f),(.52f,jatuh),(.70f,jatuh*.70f),(1,panjang?-.150f:-.100f));
            return(f,shoulder+Lerp(a,b*kecil,v));
        }
        Vector3 P(float u,float v,out float lip)
        {
            var (f,y)=Di(u,v);lip=Pow(Abs(Sin(Pi*(4.5f*Pow(v,.75f)+.35f*Sin(u*5+Acak(20)*6)))),.75f);float lebar=Abs(Di(u,0).Y-Di(u,1).Y);
            float ff=PosMod(f+Pi,Tau)-Pi,rad=LuarJilbab(ff,y)+Lerp(-.005f,.0040f,Halus(0,.10f,u))*Halus(-.02f,.10f,v)+Min(.0110f,lebar*.090f)*lip*Halus(0,.12f,u)*(1-.62f*Halus(.55f,.95f,Abs(Sin(f))));
            return new(Sin(f)*rad,y,Cos(f)*rad);
        }
        j.Kisi(R,K,false,(q,k)=>{float u=q/(float)R,v=k/(float)K;var p=P(u,v,out float lip);var (f,_)=Di(u,v);
            return new(p,Ruang(k==K||q==R?c.Darkened(.10f):c,.15f+.85f*lip),new(u*.42f*h,v*.12f*h),IkatJilbab(p,PosMod(f+Pi,Tau)-Pi),.3f*Halus(.75f,1,u));},new(0,shoulder-.05f,0));
        if(Acak(25)<.55f){var p=P(.56f,.14f,out _);j.Bahan=BKulitSepatu;j.Bola(p+new Vector3(p.X,0,p.Z).Normalized()*.002f,new(.0048f,.0048f,.0048f),new("d8c7a0"),IkatJilbab(p,sis*.8f),5,8);j.Bahan=1.25f+(int)Rupa.MKerudung;}
    }
    private void Cadar(Jaring j)
    {
        var c=Acak(29)<.14f?new Color(Rupa.CAtas.Luminance<.12f?"3a3436":"1b1b1f"):Rupa.CKerudung;
        // The headband that carries it, low on the brow.
        j.Bahan=1.25f;j.Kisi(4,48,true,(q,k)=>{float f=Tau*k/48,t=q/4f;if(f>Pi)f-=Tau;var p=Luar(f,Lerp(.092f,.222f,t)-.035f*(.5f-.5f*Cos(f)),.014f*Pow(Sin(Pi*Clamp(t,.04f,.96f)),.5f));return new(KeBadan(p),Ruang(c,q is 0 or 4?.6f:1),new(f*.1f*h,t*.05f*h),new(head));},KeBadan(new(0,.1f,0)));const int K=32,R=22;float y0=KeBadan(new(0,-.052f,0)).Y,y1=shoulder-(.165f+.05f*Acak(28));var rad=new float[R+1,K+1];
        // Cloth about 30 cm wide: ear to ear above, hanging before the chest below.
        float A(int q,int k)=>(2*k/(float)K-1)*Lerp(1.42f,.78f,Halus(.10f,.62f,q/(float)R));
        for(int q=0;q<=R;q++)
        {
            float y=Lerp(y0,y1,q/(float)R);var pt=new Vector2[K+1];
            for(int k=0;k<=K;k++)
            {
                float f=A(q,k),v=KeKepala(new(0,y,0)).Y,rr=0;if(v>-.47f){var ku=Kulit(f,v);rr=new Vector2(ku.X,ku.Z).Length()*tinggiKepala+.0055f+.0065f*Exp(-Pow(f/.30f,2))*Halus(-.30f,-.16f,v);}
                rr=Max(rr,LuarJilbab(f,y)+.0062f);if(q>0)rr=Max(rr,rad[q-1,k]-.0012f);pt[k]=new(Sin(f)*rr,Cos(f)*rr);
            }
            // Cloth spans hollows: take the convex outline of the section.
            for(int k=0;k<=K;k++){float f=A(q,k);var u=new Vector2(Sin(f),Cos(f));float best=pt[k].Length();
                for(int a=0;a<k;a++)for(int b=k+1;b<=K;b++){var e=pt[b]-pt[a];float det=u.Cross(e);if(Abs(det)<1e-7f)continue;float t=pt[a].Cross(e)/det;best=Max(best,t);}rad[q,k]=best;}
        }
        j.Bahan=1.25f;
        j.Kisi(R,K,false,(q,k)=>{float f=A(q,k),y=Lerp(y0,y1,q/(float)R),t=q/(float)R,lip=.5f+.5f*Sin(f*12),rr=rad[q,k]+.004f*lip*Halus(.45f,1,t);float yy=y+0;
            return new(new(Sin(f)*rr,yy,Cos(f)*rr+(yy>dagu?.004f*0:0)),Ruang(q>=R-1?c.Darkened(.12f):c,Lerp(1,.45f+.55f*lip,Halus(.45f,.9f,t))),new(f*.1f*h,t*.3f*h),new(chest,head,Halus(shoulder+.006f,shoulder+.062f,y)),.45f*Halus(.6f,1,t));},new(0,dagu,0));
    }

    // ---- headgear -----------------------------------------------------------
    private void Tudung(Jaring j,Ikat ik)
    {
        var r=Rupa;if(r.Topi==Topi.Tanpa)return;Mulai(0);var c=r.CTopi;j.Bahan=1;const int K=40;
        float[] Rim(float v0,float ease){var o=new float[K];for(int k=0;k<K;k++){float f=Tau*k/K;if(f>Pi)f-=Tau;float m=0;for(float v=v0;v<.40f;v+=.03f){var p=Luar(f,v,0);m=Max(m,new Vector2(p.X,p.Z).Length());}o[k]=m+ease;}return o;}
        void Kubah(Func<float,float> garis,float tebal,Color w,int bahan,Func<float,float,float>? hias=null)
        {
            j.Bahan=bahan;j.Kisi(18,K,true,(q,k)=>{float f=Tau*k/K;if(f>Pi)f-=Tau;float v0=garis(f),u=q<3?0:(q-2)/16f,v=Lerp(v0,.5f,u),t=q==0?.004f:q==1?tebal*.8f:tebal;return new(KeBadan(Luar(f,v,t+(hias?.Invoke(f,v)??0))+(q==0?Vector3.Zero:default)),Ruang(q<2?w.Darkened(.3f):w,q<2?.7f:1),new(f*.09f*h,v*.13f*h),ik);},KeBadan(new(0,.1f,0)));
        }
        switch(r.Topi)
        {
            case Topi.Peci:
                var rim=Rim(.235f,.014f);float puncak=Max(.585f,Luar(0,.5f,0).Y+.03f);
                j.Kisi(9,K,true,(q,k)=>{float f=Tau*k/K;var dir=new Vector3(Sin(f),0,Cos(f));float y0=.235f-.02f*Cos(f),t=Clamp(q/6f,0,1),rr=rim[k%K]*Lerp(1,.93f,t)*(q>6?new[]{.965f,.55f,0}[q-7]:1),y=q<=6?Lerp(y0,puncak,t):puncak+(q==7?.012f:q==8?.004f:0);return new(KeBadan(dir*rr+Vector3.Up*y),Ruang(c,q==0?.6f:q>7?.85f:1),new(f*.08f*h,y*.13f*h),ik);},KeBadan(new(0,.35f,0)));break;
            case Topi.PeciPutih:Kubah(f=>.235f-.02f*Cos(f),.016f,new("dedacb"),1+(int)Motif.Kawung);break;
            case Topi.Pet:
                Kubah(f=>.225f-.015f*Cos(f),.022f,c,1);
                j.Kisi(8,20,false,(q,k)=>{float x=k/20f*2-1,f=x*.98f,u=q<=4?q/4f:(8-q)/4f,bawah=q>4?-.012f:0;var p=Luar(f,.232f,.020f);p.Y+=bawah;p+=new Vector3(0,-.16f*x*x*u-.045f*u,1)*(.235f*u*Sqrt(Max(0,1-x*x*.82f)))+new Vector3(0,0,0);return new(KeBadan(p),Ruang(c.Darkened(q>4?.35f:.08f),1),default,ik);},KeBadan(new(0,.28f,.45f)));
                j.Bola(KeBadan(Luar(0,.5f,.026f)),new(.0028f,.0018f,.0028f),c.Darkened(.2f),ik,4,8);break;
            case Topi.Udeng:
                j.Bahan=1+(int)Motif.Kawung;var ru=Rim(.20f,.012f);
                j.Kisi(8,K,true,(q,k)=>{float f=Tau*k/K,b=Tau*q/8;float y=.285f+.05f*Cos(f)*(.5f+.5f*Cos(f)),t=.052f+.06f*Pow(.5f+.5f*Cos(f-.35f),6);return new(KeBadan(new Vector3(Sin(f)*(ru[k%K]+.018f+.018f*Cos(b)),y+Sin(b)*t,Cos(f)*(ru[k%K]+.018f+.018f*Cos(b)))),Ruang(c,1),new(f*.08f,b*.02f),ik);},KeBadan(new(0,.28f,0)));break;
            case Topi.Caping:
                j.Bahan=1+(int)Motif.Tenun;float pc=Luar(0,.5f,0).Y+.17f;
                j.Kisi(10,K,true,(q,k)=>{float f=Tau*k/K,t=q<=6?q/6f:(10-q)/4f,rr=1.28f*t,y=pc-(pc-.27f)*Pow(t,1.12f)-(q>6?.022f:0);return new(KeBadan(new Vector3(Sin(f)*rr,y,Cos(f)*rr*.98f)),Ruang(q>6?c.Darkened(.35f):t>.95f?c.Darkened(.25f):c,1),new(f*.1f*h,t*.2f*h),ik);},KeBadan(new(0,pc-.25f,0)));
                j.Bahan=BKulitSepatu;var rc=Rim(.24f,.012f);j.Kisi(2,K,true,(q,k)=>{float f=Tau*k/K;return new(KeBadan(new Vector3(Sin(f)*rc[k%K],.27f+.12f*q,Cos(f)*rc[k%K])),Ruang(c.Darkened(.3f),1),default,ik);});break;
            case Topi.Helm:case Topi.HelmOjol:
            {
                j.Bahan=BKulitSepatu;var batas=new Profil(new(0,.205f,0),new(.75f,.185f,0),new(1.05f,.06f,0),new(1.30f,-.20f,0),new(1.8f,-.25f,0),new(2.4f,-.24f,0),new(Pi,-.24f,0));
                Kubah(f=>batas.Di(Abs(f)).W,.088f,c,BKulitSepatu,(f,v)=>.012f*Exp(-Pow(Abs(f)/.14f,2))*Halus(.2f,.32f,v));
                j.Kisi(6,24,false,(q,k)=>{float x=k/24f*2-1,f=x*1.12f,v=Lerp(.165f,.335f,q/6f);var p=Luar(f,v,.100f+.02f*Sin(q/6f*Pi)*(1-x*x*.5f));return new(KeBadan(p),Ruang(new("20262b"),1),default,ik);},KeBadan(new(0,.1f,0)));
                foreach(int s in new[]{-1,1}){var p=new Vector3[6];var w=new float[6];for(int k=0;k<6;k++){float t=k/5f;p[k]=KeBadan(Luar(s*Lerp(1.38f,.0f,t*t),Lerp(-.12f,-.485f,Sqrt(t)),.016f));w[k]=.0042f;}j.Pipa(p,w,new("1a1a1b"),ik,6,.45f,10);}
                if(r.Topi==Topi.HelmOjol)j.Kisi(2,24,false,(q,k)=>{float f=Lerp(1.5f,Tau-1.5f,k/24f);if(f>Pi)f-=Tau;var p=Luar(f,-.03f+.05f*q,.0925f);return new(KeBadan(p),Ruang(new("e9e8dc"),1),default,ik);},KeBadan(Vector3.Zero));
                break;
            }
            case Topi.Nampan:
            {
                float pn=Luar(0,.5f,0).Y+.012f;j.Bahan=1+(int)Motif.Garis;
                j.Kisi(8,24,true,(q,k)=>{float f=Tau*k/24,b=Tau*q/8;return new(KeBadan(new Vector3(Sin(f)*(.17f+.055f*Cos(b)),pn+.02f+.05f*Sin(b),Cos(f)*(.17f+.055f*Cos(b)))),Ruang(new("b7a27a"),.75f+.25f*Cos(b*2+f*5)),new(f*.05f,b*.01f),ik);},KeBadan(new(0,pn+.02f,0)));
                j.Bahan=1+(int)Motif.Tenun;float[] rn={0,.95f,1.12f,1.16f,1.08f,.92f,0},yn={.07f,.07f,.16f,.235f,.225f,.10f,.10f};
                j.Kisi(6,32,true,(q,k)=>{float f=Tau*k/32;return new(KeBadan(new Vector3(Sin(f)*rn[q],pn+yn[q],Cos(f)*rn[q])),Ruang(c.Darkened(q>4?.2f:0),1),new(f*.16f*h,yn[q]*.3f*h),ik);},KeBadan(new(0,pn+.12f,0)));
                j.Bahan=BKulitSepatu;for(int i=0;i<13;i++){float f=i*2.4f,rr=.80f*Sqrt(i/13f);j.Bola(KeBadan(new(Sin(f)*rr,pn+.17f+.02f*(i%3),Cos(f)*rr)),new Vector3(.020f,.013f,.020f),new Color(new[]{"cf8a2f","5c8f4a","e4d9bf","9a3f2b"}[i%4]),ik,5,8);}
                break;
            }
        }
    }

    // ---- expression ---------------------------------------------------------
    private static float Puncak(float a,float b,float w){float x=(a-b)/w;return Exp(-x*x);}
    private Vector3 Raut(int s,Vector3 p,int i)
    {
        int jenis=0,lo=0,hi=bagian.Count-1;while(lo<=hi){int m=(lo+hi)/2;if(bagian[m].Awal<=i){jenis=bagian[m].Jenis;lo=m+1;}else hi=m-1;}
        if(jenis==0)return p;
        if(jenis>=2)
        {
            var k=kelopak[i];float tutup=s==0?1:s==2?.16f:s==3?.26f:s==4?.20f:s==5&&jenis==2?-.22f:0;
            return tutup==0?p:KeBadan(Kelopak((int)k.X,jenis==2,k.Y,k.Z,tutup))*h;
        }
        var q=KeKepala(p/h);if(q.Z<.0f)return p;q=new(q.X/Rupa.Lebar,Baku(q.Y),q.Z);float ax=Abs(q.X),sg=q.X<0?-1:1,m0=Halus(0,.10f,q.Z);var d=Vector3.Zero;
        float alis=Puncak(q.Y,.09f,.055f)*Halus(.33f,.25f,ax);
        switch(s)
        {
            case 1:{float b=Halus(-.2855f,-.289f,q.Y)*Halus(.30f,.10f,ax)*Halus(-.02f,.18f,q.Z);d=new Vector3(0,-.075f,-.018f)*b;d.Y+=.008f*Puncak(q.Y,-.27f,.02f)*Halus(.1f,.03f,ax);break;}
            case 2:{float u=Puncak(ax,LMulut*1.06f*Rupa.Mulut,.055f)*Puncak(q.Y,-.285f,.055f);d=new Vector3(sg*.022f,.034f,-.006f)*u;d+=new Vector3(sg*.004f,.014f,.012f)*Puncak(ax,.17f,.07f)*Puncak(q.Y,-.12f,.07f);break;}
            case 3:{d=new Vector3(-sg*.012f,-.036f*Halus(.22f,.05f,ax)+.010f*Halus(.16f,.26f,ax),.006f)*alis;d+=new Vector3(0,-.012f,0)*Puncak(ax,.10f,.05f)*Puncak(q.Y,-.285f,.05f);break;}
            case 4:{d=new Vector3(0,.034f*Halus(.20f,.05f,ax)-.012f*Halus(.16f,.26f,ax),0)*alis;d+=new Vector3(0,-.026f,0)*Puncak(ax,.105f,.05f)*Puncak(q.Y,-.285f,.05f);break;}
            case 5:d=new Vector3(0,.036f,0)*alis;break;
        }
        return p+d*(m0*tinggiKepala*h);
    }
    private readonly float[] nilai={0,0,0,0,0,0},raut={0,0,0,0,0,0};
    private void Rautkan(int i,float v){if(wajahPart==null||Abs(nilai[i]-v)<.015f&&(v!=0||nilai[i]==0))return;nilai[i]=v;wajahPart.SetBlendShapeValue(i,v);}
    public void Expression(Mood mood)
    {
        Array.Clear(raut);
        switch(mood)
        {
            case Mood.Happy:raut[2]=1;break;case Mood.Exhausted:raut[0]=.42f;raut[4]=.5f;break;case Mood.Anxious:raut[4]=.8f;break;
            case Mood.Angry:raut[3]=1;raut[1]=.12f;break;case Mood.Grieving:raut[4]=1;raut[0]=.3f;break;case Mood.Frightened:raut[5]=1;raut[1]=.45f;break;
        }
        for(int i=0;i<6;i++)Rautkan(i,raut[i]);
    }
    // A feeling that fades by itself unless the scene keeps renewing it.
    private Mood rasa;private double rasaHabis=-1;
    public void Rasa(Mood mood,float detik=.6f)
    {
        rasaHabis=Time.GetTicksMsec()*.001+detik;if(mood==rasa)return;rasa=mood;Expression(mood);
    }
    // Blink every few seconds; a speaker's jaw follows two uneven rhythms.
    private bool bicara;
    private void Hidupkan(double t)
    {
        if(rasaHabis>0&&t>rasaHabis){rasaHabis=-1;rasa=Mood.Neutral;Expression(rasa);}
        double p=3.1+(Person.Id%7)*.45,u=(t+Person.Id*1.37)%p;float kedip=u<.16?Sin((float)(u/.16)*Pi):0;
        Rautkan(0,Max(raut[0],kedip));if(raut[1]>0||bicara||nilai[1]>0)Rautkan(1,bicara?.12f+.40f*Max(0,Sin((float)t*11)*Sin((float)t*3.7f+Person.Id)):raut[1]);
    }

    // ---- hanging cloth ------------------------------------------------------
    private Vector3 ayunan,laju,dulu;private double waktuKain=-1;
    private Kerangka KerangkaDiam()=>new(){H0=joints[thighs[0]],H1=joints[thighs[1]],K0=joints[shins[0]],K1=joints[shins[1]],A0=joints[feet[0]],A1=joints[feet[1]],X=Vector3.Right,Y=Vector3.Up,Tinggi=h,Jarak=2*legX};
    public Kerangka KerangkaKini()
    {
        var p=Rig.GetBoneGlobalPose(root);
        return new(){H0=p*(joints[thighs[0]]-joints[root]),H1=p*(joints[thighs[1]]-joints[root]),K0=Rig.GetBoneGlobalPose(shins[0]).Origin,K1=Rig.GetBoneGlobalPose(shins[1]).Origin,
            A0=Rig.GetBoneGlobalPose(feet[0]).Origin,A1=Rig.GetBoneGlobalPose(feet[1]).Origin,X=p.Basis.X.Normalized(),Y=p.Basis.Y.Normalized(),Ayun=ayunan,Tinggi=h,Jarak=2*legX};
    }
    public Vector4[] LenganKini()
    {
        var o=new Vector4[8];float r=(lenganBaju.Di(shoulder-.10f).W*1.08f+.0072f)*h,rl=0;for(float y=shoulder-.20f;y>shoulder-.32f;y-=.02f)rl=Max(rl,lenganBaju.Di(y).W);rl=(rl*1.08f+.0072f)*h;
        for(int i=0;i<2;i++){var a=Rig.GetBoneGlobalPose(arms[i]).Origin;var b=Rig.GetBoneGlobalPose(elbows[i]).Origin;o[i*2]=new(a.X,a.Y,a.Z,r);o[i*2+1]=new(b.X,b.Y,b.Z,r);var t=Rig.GetBoneGlobalPose(hands[i]).Origin;o[i*2+4]=new(b.X,b.Y,b.Z,rl);o[i*2+5]=new(t.X,t.Y,t.Z,rl);}
        return o;
    }
    // CPU twin of manusia-lengan.gdshaderinc. Cloth facing down, under the jaw, stays.
    public static Vector3 Sampir(Vector4[] lengan,Vector3 p,Vector3 u)
    {
        for(int i=0;i<4;i++)
        {
            var q=lengan[i*2];var g=lengan[i*2+1];var a=new Vector3(q.X,q.Y,q.Z);var b=new Vector3(g.X,g.Y,g.Z);float r=q.W,l=(b-a).Length();
            // An upper arm pushes cloth out along its normal; a forearm carries it, so
            // whatever hangs across it is gathered on top.
            bool bawah=i>1;var m=bawah?(u*.35f+Vector3.Up).Normalized():u;
            var n=(b-a)/l;var v=p-a;var up=m-n*m.Dot(n);var pp=v-n*v.Dot(n);float A=up.Dot(up);if(A<.04f)continue;
            float atasnya=Max(0,.07f*l-v.Dot(n)),R=r;r=Sqrt(Max(0,r*r-atasnya*atasnya));if(r<.15f*R)continue; // the end is a dome
            float t0=-pp.Dot(up)/A,d=(pp+up*t0).Length(),x=Sqrt(Max(0,r*r-d*d)/A),t=t0+x,s=(v+m*t).Dot(n)/l;
            float w=(1-Halus(r,1.35f*r,d))*Halus(.15f*R,.45f*R,r)*(1-Halus(1.15f,1.45f,s));
            w*=bawah?Halus(.10f,.35f,A)*(1-Halus(2.4f*r,3.4f*r,t0-x)):Halus(-.70f,-.35f,u.Y);
            p+=m*(Clamp(t,0,(bawah?5:2.6f)*r)*w);
        }
        return p;
    }
    public IReadOnlyList<Lapis> Lapisan=>lapisan;
    // A string literal makes a new StringName on every call; people do this each step.
    private static readonly StringName sAyun="ayun",sLengan="lengan",sKaki="kaki";
    private void Jatuhkan()
    {
        if(kainPart==null||IsInsideTree()&&!IsVisibleInTree())return;
        double t=Time.GetTicksMsec()*.001;float dt=waktuKain<0?0:(float)Min(t-waktuKain,.05);waktuKain=t;
        if(IsInsideTree()&&dt>0)
        {
            // Damped pendulum of the hem, driven by drag against the walk.
            var at=GlobalPosition;var v=(at-dulu)/dt;dulu=at;if(v.LengthSquared()>100)v=Vector3.Zero;
            var tarik=GlobalBasis.Orthonormalized().Transposed()*(-v)*.040f;tarik=tarik.LimitLength(.07f*h);
            float w=Sqrt(1.5f*9.81f/(.50f*h)),z=.38f;laju+=((tarik-ayunan)*w*w-laju*2*z*w)*dt;ayunan+=laju*dt;ayunan=ayunan.LimitLength(.09f*h);
            foreach(var m in longgarPart){m.SetShaderParameter(sAyun,ayunan*.35f);((ShaderMaterial)m.NextPass).SetShaderParameter(sAyun,ayunan*.35f);}
        }
        if(Rupa.Kerudung!=Kerudung.Tanpa&&wajahPart!=null){var l=LenganKini();var w=(ShaderMaterial)wajahPart.MaterialOverride;w.SetShaderParameter(sLengan,l);((ShaderMaterial)w.NextPass).SetShaderParameter(sLengan,l);}
        var paket=KerangkaKini().Paket();var a=(ShaderMaterial)kainPart.MaterialOverride;a.SetShaderParameter(sKaki,paket);((ShaderMaterial)a.NextPass).SetShaderParameter(sKaki,paket);
        Hidupkan(t);
    }
}
