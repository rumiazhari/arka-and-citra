using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

// Body and clothes. One rule keeps every combination free of clipping:
//   garment radius = max(radius of the layer below + ease, what hangs from above)
// and layers that touch share the same joint weights. Skin that is covered is
// simply not built. Units are fractions of stature.
public partial class Figure
{
    public Rupa Rupa { get; private set; }=null!;
    private Profil raga=null!,baju=null!,lenganKulit=null!,lenganBaju=null!,tungkai=null!;
    private readonly List<Lapis> lapisan=new();
    private float lapang,bawahBaju,ujungLengan,leher;
    private const int BKulit=20,BMuka=21,BMata=22,BRambut=23,BKulitSepatu=24,BLid=25;
    private static float Halus(float a,float b,float x)=>SmoothStep(a,b,x);
    private static Color Ruang(Color c,float a)=>new(c.R,c.G,c.B,a);
    private float Acak(int k)=>Population.Rupa.U(Rupa.Benih,500+k);

    private Ikat IkatBadan(float y){float w=Halus(hip+.02f,hip+.125f,y);return new(root,chest,w);}
    private Ikat IkatLengan(int i,float y,float sendi=.026f){float e=shoulder-.187f;return new(arms[i],elbows[i],1-Halus(e-sendi,e+sendi,y));}
    private Ikat IkatKaki(int i,float y)
    {
        float k=hip-stride;if(y>k+.05f)return new(thighs[i],root,.55f*Halus(hip-.05f,hip+.03f,y));
        return y>k-.05f?new(thighs[i],shins[i],1-Halus(k-.034f,k+.034f,y)):new(shins[i]);
    }
    private Vector3 Lengan(int i,float y,float a,float r,float pipih=1.08f)
    {
        int s=i*2-1;float t=Clamp((shoulder-.018f-y)/.169f,0,1);
        return new(s*(armX+.02f*t)+Sin(a)*r,y,Cos(a)*r*pipih);
    }
    private static Vector3 Elips(in Cincin c,float a,float lebih=0)
        =>new((c.W+lebih)*Kain.Superelips(Sin(a),c.N),c.Y,(c.D+lebih)*Kain.Superelips(Cos(a),c.N)+c.Z);
    // Point on the outside of the shirt, for pockets, buttons and straps.
    private Vector3 DiBaju(float a,float y,float keluar)=>Elips(baju.Di(y),a,keluar+KerutBaju(a,y,out _));
    private float KerutBaju(float a,float y,out float lip)
    {
        float t=Halus(hip+.004f,hip+.05f,y)*Halus(shoulder-.03f,shoulder-.10f,y),fase=Acak(4)*6;
        // Diagonal pulls from the armpits and slack gathering above the hips.
        float sisi=Abs(Sin(a)),g=.5f+.5f*Sin(y*95+Cos(a)*4.5f+fase+1.3f*Sin(a*3+fase));lip=g*Sqrt(g);
        return .0062f*t*lip*(.35f+.65f*sisi)*(.7f+.3f*Sin(a*4+fase));
    }

    private void Ukur()
    {
        var r=Rupa;float b=breadth,t0=r.Isi,w=r.Wanita&&!r.Anak?1:0,a0=r.Anak?1:0,d=r.Dada*(1+1.2f*Clamp(t0,-.4f,.5f)),tl=r.Tulang;
        float P(float pria,float wanita,float anak)=>a0>0?anak:w>0?wanita:pria;
        // Waist and belly take up weight fastest, then hips and chest, bone least.
        float pinggul=P(.0860f,.0935f,.0800f)*tl*(1+.045f*r.ZPinggul)*Exp(.44f*t0),pinggang=P(.0765f,.0665f,.0725f)*tl*(1+.05f*r.ZPinggang)*Exp(.66f*t0),dada=P(.0875f,.0765f,.0775f)*tl*(1+.025f*r.ZBahu)*Exp(.42f*t0);
        float tebal=tl*Exp(.45f*t0),bel=Max(0,t0)*.050f+Max(0,r.Umur-40)*.00022f*(1-w*.4f)+(r.Anak?.005f:0);
        leher=(r.Wanita||r.Anak?.0290f:.0350f)*tl*Exp(.30f*t0);
        raga=new(new(hip-.01f,pinggul*1.02f,P(.066f,.069f,.060f)*tebal,-.006f,2.3f),new(hip+.05f,Lerp(pinggul,pinggang,.42f),P(.060f,.061f,.056f)*tebal+bel*.6f,-.003f+bel*.5f,2.3f),
            new(hip+.105f,pinggang,P(.055f,.051f,.052f)*tebal+bel*.8f,bel*.6f,2.2f),new(shoulder-.098f,dada,P(.061f,.055f,.053f)*tebal+.012f*d+bel*.25f,.003f+.008f*d+bel*.15f,2.4f),
            new(shoulder-.055f,Max(dada,armX*.90f),P(.059f,.053f,.050f)*tebal+.003f*d,.002f+.002f*d,2.5f),new(shoulder-.022f,armX*.93f,P(.051f,.046f,.044f)*tebal,0,2.4f),new(shoulder-.004f,armX*.91f,P(.043f,.040f,.038f)*tebal,-.002f,2.2f),
            new(shoulder+.0095f,armX*.745f,.037f*tebal,-.003f,2.1f),new(shoulder+.021f,armX*.51f,.036f*tebal,-.004f,2),new(shoulder+.031f,leher+.006f,leher+.003f,-.004f,2),new(shoulder+.05f,leher,leher,-.003f,2));
        // Garment: rest on the body, then hang from its widest support.
        float ease=r.Longgar;var ring=new List<Cincin>();const int n=22;float y1=shoulder+.026f,y0=hip-.0001f,hw=0,hd=0,hz=0;
        for(int i=0;i<=n;i++)
        {
            float y=Lerp(y1,y0,i/(float)n),e=Lerp(.0035f,ease,Halus(shoulder+.03f,shoulder-.05f,y)),turun=(y1-y0)/n*(r.Atasan is Atasan.Gamis or Atasan.Daster?.07f:.17f);
            var c=raga.Di(y);float depan=c.D+c.Z+e,belakang=c.D-c.Z+e;
            hw=Max(c.W+e,hw-turun);hd=Max(depan,hd-turun);hz=Max(belakang,hz-turun);
            ring.Add(new(y,hw,(hd+hz)*.5f,(hd-hz)*.5f,c.N));
        }
        baju=new(ring.ToArray());
        float m=b*P(.94f,.83f,.86f),sy=shoulder-.018f;
        lenganKulit=new(new(shoulder-.345f,.0165f*m,0),new(shoulder-.318f,.0168f*m,0),new(shoulder-.225f,.0255f*m,0),new(shoulder-.187f,.0228f*m,0),new(shoulder-.10f,.0285f*m,0),new(sy,.0305f*m,0),new(sy+.03f,.0275f*m,0));
        float ls=r.Panjang?shoulder-.322f:shoulder-(r.Atasan is Atasan.Kaos or Atasan.Jersey or Atasan.Polo or Atasan.Kemeja or Atasan.Kerja?.128f:.105f);ujungLengan=ls;
        float lebar=r.Atasan==Atasan.Gamis?.015f:r.Kerudung!=Kerudung.Tanpa?.011f:r.Panjang?.006f:.007f;
        var lc=new List<Cincin>();
        for(int i=0;i<=10;i++){float y=Lerp(ls,sy+.03f,i/10f),t=Clamp((sy-y)/.30f,0,1);lc.Add(new(y,lenganKulit.Di(y).W+Lerp(ease*.34f,lebar,Halus(0,.45f,t))+(r.Atasan is Atasan.Jaket or Atasan.Hoodie?.002f:0),0));}
        lenganBaju=new(lc.ToArray());
        float k=hip-stride,lm=b*P(.93f,.95f,.86f);
        tungkai=new(new(.045f,.0195f*lm,.021f*lm,-.004f),new(.085f,.0215f*lm,.025f*lm,-.007f),new(k-.075f,.0325f*lm,.037f*lm,-.009f),new(k-.02f,.0285f*lm,.031f*lm,-.003f),
            new(k+.02f,.0315f*lm,.035f*lm,.003f),new(k+.11f,.0425f*lm,.047f*lm,.002f),new(hip-.04f,.048f*lm,.052f*lm,-.002f),new(hip+.03f,.044f*lm,.048f*lm,-.004f));
        // Arms rest just clear of whatever hangs beside them.
        lapang=.02f;
        for(float y=shoulder-.150f;y>shoulder-.40f;y-=.02f)
        {
            float t=Clamp((sy-y)/.169f,0,1),luar=y>hip?baju.Di(y).W:SisiKain((hip-y)/(2*stride)),dalam=armX+.02f*t-(y>=ls?lenganBaju.Di(Max(y,ls)).W:y>shoulder-.33f?lenganKulit.Di(y).W:.016f);
            lapang=Max(lapang,(luar*.985f+.003f-dalam)/(sy-y));
        }
        lapang=Min(lapang,.17f);
    }
    private float JariCelana(float y)
    {
        var c=tungkai.Di(y);float t=Clamp((hip-y)/(2*stride),0,1),r=Max(c.W,c.D-.003f);
        return Rupa.Bawahan switch
        {
            Bawahan.Jeans=>Max(r+.0045f,.031f*breadth*(1+.1f*t)),Bawahan.Kulot=>Lerp(r+.007f,.062f,Halus(.05f,.8f,t)),
            Bawahan.Pendek=>r+.008f+.007f*t,_=>Max(r+.006f,.038f*breadth)
        };
    }
    private float SisiKain(float s)
    {
        float r=0;for(int i=0;i<2;i++){var l=Susun(i);if(l is {} q&&s<=q.Ujung)r=Max(r,Kain.Jari(q,s)+Kain.Tonjol(q,s)+legX);}
        return Max(r,s<.95f&&!Rupa.RokPanjang?legX+JariCelana(hip-s*2*stride):0);
    }
    // Layer 0 is the skirt or sarong, layer 1 the hem of the shirt over it.
    private Lapis? Susun(int i)
    {
        var r=Rupa;var c=baju.Di(hip);bool rok=r.RokPanjang,terusan=r.Atasan is Atasan.Gamis or Atasan.Daster;float g=tungkai.Di(hip-.04f).D-.005f;
        if(i==0)
        {
            if(!rok)return null;
            bool sarung=r.Bawahan==Bawahan.Sarung&&!terusan;
            float ujung=r.Atasan==Atasan.Daster?.72f:r.Seragam&&r.Kerudung==Kerudung.Tanpa?.60f:sarung?.90f:r.Kerudung!=Kerudung.Tanpa?.965f:.80f;
            float e=terusan?0:.007f,hem=(sarung?.046f:Max(.056f,r.Mekar*.86f))*(r.Anak?.9f:1);
            // A straight flare: the radius at the hip continues the hip itself.
            float r0s=Max(g+.0075f,c.W-e-legX),rh=Max(hem,r0s+(sarung?-.002f:.004f));
            // Folds fall free below the shirt that lies over them. A sarong is a
            // tube of about 2 m folded flat at the front; a gamis hem is wider.
            float mulai=terusan?.05f:Max(.05f,r.Ekor-.02f),penuh=Min(ujung,mulai+(terusan?.62f:.42f));
            // Natural wavelength 6.3 lg^(3/4) L^(1/4) (same paper; prefactor from its
            // curtain, 25 cm at L=250 cm, lg=1 cm). lg: woven cotton 1.8 cm, crepe 1.2 cm.
            float cm=h*100,lg=sarung?1.8f:1.1f+.3f*Acak(1),panjang=(ujung-mulai)*2*stride*cm,lambda=6.3f*Pow(lg,.75f)*Pow(panjang,.25f);
            int n=Clamp(2*RoundToInt((sarung?1.20f:1.55f)*cm/lambda*.5f),6,16);
            return new(c.W-e,c.D-e,c.Z,c.N,r0s,Lerp(r0s,rh,.48f),rh,ujung,sarung?.010f:.021f,n,Acak(2)*Tau,mulai,penuh,sarung?1.10f:.85f,sarung?1.20f:1.55f,sarung?.0065f:0,g+.009f+(sarung?.0065f:0));
        }
        if(terusan)return null;
        float pj=r.Ekor;
        float R(float s){float y=hip-s*2*stride;float o=rok&&Susun(0) is {} q?Kain.Jari(q,s)+(s<=pj+.01f?Kain.Tonjol(q,s):0):JariCelana(y);return o+(rok?.0050f:.0065f+r.Longgar*.25f);}
        float r0=Max(R(0),c.W-legX*.93f),rk=Max(R(.5f),R(.35f)),ru=R(Min(1,pj));
        // Over a skirt each knot of the radius clears the same knot below it,
        // so the tunic follows the hip instead of ballooning at once.
        if(rok){float wi=Susun(0) is {} q0?q0.Wiru:0;return new(c.W,c.D,c.Z,c.N,Max(R(0)+wi*.6f,c.W-legX),R(.5f)+.001f+wi,R(1)+.001f+wi,pj,pj>.3f?.012f:.005f,pj>.3f?14:10,Acak(3)*Tau,.04f,pj>.3f?pj*1.05f:.30f,.9f,1.4f,0,g+.0135f+wi);}
        return new(c.W,c.D,c.Z,c.N,Max(r0,ru),Max(rk,ru),Max(rk,ru)+.004f,pj,pj>.3f?.010f:.005f,10,Acak(3)*Tau,.02f,.30f,.9f,1.2f,0,JariCelana(hip-.05f)+.0055f);
    }

    private static readonly Dictionary<int,Shader> naungan=new();
    private static Shader Naung(int i)=>naungan.TryGetValue(i,out var s)&&IsInstanceValid(s)?s:naungan[i]=GD.Load<Shader>("res://assets/population/"+new[]{"manusia","manusia-kain","manusia-garis","manusia-kain-garis"}[i]+".gdshader");
    private ShaderMaterial Cat(bool kain)
    {
        var m=new ShaderMaterial{Shader=Naung(kain?1:0)};var o=new ShaderMaterial{Shader=Naung(kain?3:2)};m.NextPass=o;var r=Rupa;float s=Rupa.Benih%997;
        m.SetShaderParameter("benih",s);o.SetShaderParameter("benih",s);
        if(!kain)
        {
            m.SetShaderParameter("wajah",new Vector4(r.Mulut,r.Bibir,r.Alis,r.Kerut));
            m.SetShaderParameter("wajah3",new Vector4(r.Lipat,r.SudutMulut,r.BibirAtas,r.BibirBawah));
            m.SetShaderParameter("wajah2",new Vector4(r.Wanita?1:0,r.Wanita||r.Umur is >0 and <17?0:.25f+.6f*Acak(9),r.JarakMata,r.Miring*4));
            m.SetShaderParameter("rambut",r.Rambut);m.SetShaderParameter("iris",r.Iris);m.SetShaderParameter("hias",r.Atasan is Atasan.Kaos&&!r.Seragam?r.Hias:0);
            m.SetShaderParameter("dada",new Vector4((shoulder-.085f)*h,h,1,0));
        }
        ApplyCondition(m,Health);return m;
    }
    private MeshInstance3D Pasang(string nama,Jaring j,bool kain=false,Func<int,Vector3,int,Vector3>? bentuk=null)
    {
        var mesh=j.Jadi(bentuk,bentuk==null?null:NamaBentuk);var m=Cat(kain);
        var part=new MeshInstance3D{Name=nama,Mesh=mesh,MaterialOverride=m};mesh.Dispose();
        if(kain){part.CustomAabb=new Aabb(new Vector3(-.62f,-.25f,-.62f)*h,new Vector3(1.24f,1.1f,1.24f)*h);kainPart=part;m.SetShaderParameter("lapis",PaketLapis());((ShaderMaterial)m.NextPass).SetShaderParameter("lapis",PaketLapis());}
        else{part.ExtraCullMargin=h*.6f;if(j.Jumlah>0)longgarPart.Add(m);}
        Rig.AddChild(part);if(!kain){part.Skeleton="..";part.Skin=Rig.CreateSkinFromRestTransforms();}
        Vertices+=j.Jumlah;return part;
    }
    private Vector4[] PaketLapis(){var o=new Vector4[8];for(int i=0;i<Min(2,lapisan.Count);i++)lapisan[i].Paket().CopyTo(o,i*4);return o;}

    // Build cost by part, for the population check.
    private static readonly double[] waktu=new double[5];public static string Waktu=>string.Join(" ",System.Linq.Enumerable.Select(waktu,(t,i)=>$"{new[]{"atas","bawah","kain","kepala","raut"}[i]}={t:F0}"));
    private void Kenakan()
    {
        var r=Rupa;Ukur();var jam=System.Diagnostics.Stopwatch.StartNew();void Catat(int i){waktu[i]+=jam.Elapsed.TotalMilliseconds;jam.Restart();}
        var j=new Jaring(h);TubuhAtas(j);Pernik(j);Pasang("Shirt",j);Catat(0);
        j=new Jaring(h);TubuhBawah(j);Pasang("LegsAndShoes",j);Catat(1);
        for(int i=0;i<2;i++)if(Susun(i) is {} l)lapisan.Add(l);
        if(lapisan.Count>0)
        {
            j=new Jaring(h);var diam=KerangkaDiam();
            for(int q=0;q<lapisan.Count;q++)
            {
                var l=lapisan[q];bool atas=!(r.RokPanjang&&q==0)||r.Atasan is Atasan.Gamis or Atasan.Daster;
                var c=atas?r.CAtas:r.CBawah;j.Bahan=1+(int)(atas?r.MAtas:r.MBawah);int baris=l.Ujung>.3f?22:8,kol=l.Ujung>.3f?96:60,qq=q;
                j.Kisi(baris,kol,true,(a,k)=>{float s=l.Ujung*a/baris,t=Tau*k/kol-Pi;var warna=a>=baris-(baris>8?1:0)?c.Darkened(.16f):c;
                    return new(Kain.Titik(diam,l,t,s)/h,Ruang(warna,1),new(t,s),new(root),qq);});
            }
            Pasang("Drape",j,true);Rig.SkeletonUpdated+=Jatuhkan;Jatuhkan();
        }
        Catat(2);j=new Jaring(h);Kepala(j);Catat(3);wajahPart=Pasang("Likeness",j,false,Raut);Catat(4);
    }

    // ---- shoulder ------------------------------------------------------------
    // The shoulder is one form: the trapezius runs down to the acromion, and the
    // deltoid springs from there and wraps the head of the humerus, whose centre
    // lies below and inside the acromion. So chest and arm are not two shells side
    // by side but one level set, a smooth union of both volumes. Every vertex near
    // the joint is laid on it, takes its normal, and takes joint weights that
    // depend on place alone, so both sides of the seam move as one.
    private const float Lebur=.040f;
    private static float JarakCincin(Profil b,Vector3 p)
    {
        static float G(in Cincin c,float x,float z,out float gx,out float gz)
        {
            float a=Abs(x)/c.W+1e-6f,d=(z-c.Z)/c.D,e=Abs(d)+1e-6f,pa=Pow(a,c.N-1),pe=Pow(e,c.N-1),jml=a*pa+e*pe,g=Pow(jml,1/c.N),q=g/jml;
            gx=q*pa/c.W;gz=q*pe/c.D;return g-1;
        }
        const float h=.002f;var c0=b.Di(p.Y);var c1=b.Di(p.Y+h);float g=G(c0,p.X,p.Z,out float gx,out float gz),gy=(G(c1,p.X,p.Z,out _,out _)-g)/h;
        return g/Max(4,Sqrt(gx*gx+gy*gy+gz*gz));
    }
    // Upper arm: round shaft under a full dome, widest a little below the acromion.
    private float JarakLengan(Profil l,int s,Vector3 p)
    {
        float yc=shoulder-.030f,y=Min(p.Y,shoulder-.018f),t=Clamp((shoulder-.018f-y)/.169f,0,1);var q=new Vector3(p.X-s*(armX+.02f*t),Max(0,p.Y-yc),p.Z/1.08f);
        return q.Length()-l.Di(y).W;
    }
    private void PaduBahu(Jaring j,int dari,int sisi,Profil badan,Profil lengan)
    {
        float Padu(Vector3 p,int s,out float a,out float b)
        {
            a=JarakCincin(badan,p);b=JarakLengan(lengan,s,p);float k=Lebur*Halus(shoulder-.125f,shoulder-.060f,p.Y)+1e-4f,m=Max(k-Abs(a-b),0)/k;return Min(a,b)-m*m*k*.25f;
        }
        j.Ubah(dari,(p,n)=>{
            if(p.Y<shoulder-.125f)return null;int s=sisi!=0?sisi:p.X<0?-1:1;
            Padu(p,s,out float a,out float b);float lain=sisi==0?b:a;if(lain>Lebur*1.3f)return null;
            var g=n;
            if(lain>-Lebur*.6f)for(int i=0;i<3;i++)
            {
                const float e=.0012f;float f=Padu(p,s,out a,out b);
                g=new Vector3(Padu(p+new Vector3(e,0,0),s,out _,out _)-f,Padu(p+new Vector3(0,e,0),s,out _,out _)-f,Padu(p+new Vector3(0,0,e),s,out _,out _)-f).Normalized();
                p-=g*Clamp(f,-.012f,.012f);
            }
            float beda=a-b,naik=Halus(shoulder-.104f,shoulder-.058f,p.Y),w=Lerp(sisi==0?0:1,Halus(-.030f,.026f,beda),naik);
            // The half that belongs to the other shell slips just under it.
            p-=g*(.0016f*Halus(0,.004f,sisi==0?beda:-beda));
            var bawah=IkatBadan(p.Y);int l=arms[(s+1)/2];
            return(p,n.Lerp(g,Halus(Lebur*1.3f,Lebur*.8f,lain)).Normalized(),new(l,bawah.B,(1-w)*bawah.Wb,bawah.A,(1-w)*(1-bawah.Wb)),(sisi==0?beda:-beda)<-.004f);
        });
    }
    private void TubuhAtas(Jaring j)
    {
        var r=Rupa;var c=r.CAtas;j.Bahan=1+(int)r.MAtas;bool singlet=r.Atasan==Atasan.Singlet;
        float atas=singlet?shoulder-.012f:shoulder+.0255f,fase=Acak(4)*6;
        int awal=j.Jumlah;
        // Torso shell with soft creases at the waist and across the back.
        j.Kisi(28,40,true,(q,k)=>{
            float y=Lerp(hip,atas,q/28f),a=Tau*k/40-Pi,t=Halus(hip+.004f,hip+.05f,y)*Halus(shoulder-.03f,shoulder-.10f,y)*(.35f+.65f*Abs(Sin(a)));float e=KerutBaju(a,y,out float lip);
            return new(Elips(baju.Di(y),a,e),Ruang(q==28?c.Darkened(.2f):c,Lerp(1,.15f+.85f*lip,t*.85f)),new(a*.105f*h,y*h),IkatBadan(y),r.RokPanjang&&r.Atasan is Atasan.Gamis or Atasan.Daster&&q<4?-.2f:r.RokPanjang?.2f:.35f);
        });
        if(!singlet)PaduBahu(j,awal,0,baju,lenganBaju);
        // Neck, unless a hijab encloses it.
        if(r.Kerudung==Kerudung.Tanpa)
        {
            j.Bahan=BKulit;float ny=singlet?shoulder-.02f:shoulder+.012f;
            j.Kisi(8,20,true,(q,k)=>{float y=Lerp(ny,shoulder+.088f,q/8f),a=Tau*k/20;var e=raga.Di(Min(y,shoulder+.05f)) with{Y=y};
                var o=Elips(e,a,-.0015f);o.Z+=Halus(shoulder+.03f,shoulder+.09f,y)*.006f;return new(o,Ruang(r.Kulit,Lerp(1,.45f,Halus(shoulder+.03f,shoulder+.075f,y))),default,new(chest,head,Halus(shoulder+.022f,shoulder+.075f,y)));});
            if(singlet) // bare shoulders and the two straps
            {
                awal=j.Jumlah;j.Kisi(14,40,true,(q,k)=>{float y=Lerp(shoulder-.11f,shoulder+.03f,q/14f),a=Tau*k/40;return new(Elips(raga.Di(y),a,.0004f),Ruang(r.Kulit,1),default,new(chest));});PaduBahu(j,awal,0,raga,lenganKulit);
                j.Bahan=1;foreach(int s in new[]{-1,1})j.Kisi(10,4,false,(q,k)=>{float u=q/10f*Pi-Pi/2,x=s*(.052f+.008f*(k-2))*breadth;float ty=shoulder-.02f+.034f*Cos(u);var e=baju.Di(ty);float zz=Sin(u)*(e.D+.003f);return new(new(x,ty+.003f,zz+e.Z),Ruang(c,1),new(x*h+.6f,ty*h),new(chest));},new(s*.052f,shoulder-.05f,0));
            }
        }
        for(int i=0;i<2;i++)
        {
            int ii=i,s=i*2-1;float sy=shoulder-.018f,wrist=shoulder-.328f;
            Titik T(float y,float a,float rad,Color w,float ruang,float lg)=>new(Lengan(ii,y,a,rad),Ruang(w,ruang),new((a*.045f+1.2f+ii)*h,y*h),IkatLengan(ii,y),lg);
            // Closed cap: a body of revolution about the shoulder axis stays put when the arm swings.
            void Pangkal(float rad,Color w){j.Kisi(8,24,true,(q,k)=>{float e=q/8f*Pi/2,a=Tau*k/24,x=Sin(e)*rad*.66f;return new(new(s*(armX-rad*.90f*(1-Cos(e)))+Sin(a)*Cos(e)*rad,sy+x*.92f,Cos(a)*Cos(e)*rad*1.08f),Ruang(w,1),new((a*.045f+1.2f+ii)*h,(sy+x)*h),new(arms[ii],chest,.35f*Sin(e)));},new(s*armX,sy,0));}
            if(!singlet)
            {
                j.Bahan=1+(int)r.MAtas;awal=j.Jumlah;float r0=lenganBaju.Di(sy).W;Pangkal(r0,c);int n=r.Panjang?24:12;
                j.Kisi(n,24,true,(q,k)=>{float y=Lerp(ujungLengan,sy,q/(float)n),a=Tau*k/24;
                    float e=shoulder-.187f,kr=Exp(-Pow((y-e)/.035f,2))+.5f*Exp(-Pow((y-ujungLengan)/.05f,2)),lip=.5f+.5f*Sin(y*135+a*2+fase);
                    return T(y,a,lenganBaju.Di(y).W+(r.Panjang?.0028f*kr*lip:0),q<=1&&r.Atasan is Atasan.Jaket or Atasan.Hoodie or Atasan.Kemeja&&q==0?c.Darkened(.22f):c,Lerp(1,.4f+.6f*lip,r.Panjang?kr*.8f:0),r.Panjang?.12f:.3f);});
                PaduBahu(j,awal,s,baju,lenganBaju);
                // Hem turned inward so that the opening has thickness.
                j.Kisi(2,20,true,(q,k)=>{float a=Tau*k/20;float w=lenganBaju.Di(ujungLengan).W;return T(ujungLengan+(q==2?.012f:0),a,q==0?w:w-.0035f,c.Darkened(.3f),.5f,0);},new(s*armX,ujungLengan-.05f,0));
            }
            else{j.Bahan=BKulit;awal=j.Jumlah;Pangkal(lenganKulit.Di(sy).W,r.Kulit);}
            j.Bahan=BKulit;float dari=singlet?sy:Min(sy,ujungLengan+.010f);int nn=dari>shoulder-.2f?14:4;
            j.Kisi(nn,16,true,(q,k)=>{float y=Lerp(wrist-.004f,dari,q/(float)nn);return T(y,Tau*k/16,lenganKulit.Di(y).W,r.Kulit,1,0);});if(singlet)PaduBahu(j,awal,s,raga,lenganKulit);
            Tangan(j,i,wrist);
        }
    }

    private void Tangan(Jaring j,int i,float w)
    {
        var r=Rupa;int s=i*2-1,b=hands[i];float x0=s*(armX+.02f),z=r.Anak?1.06f:r.Wanita?1:1.1f;
        bool sarung=Outfit==Kit.WorkGloves;var c=sarung?new Color("6a4f38"):r.Kulit;j.Bahan=sarung?BKulitSepatu:BKulit;var ik=new Ikat(b);
        Vector3 L(float x,float y,float zz)=>new(x0+s*x*z,w+y*z,zz*z);
        var telapak=new Profil(new(-.0535f,.0062f,.0185f),new(-.044f,.0098f,.0215f,.0005f,2.6f),new(-.024f,.0115f,.0205f,.001f,2.5f),new(-.006f,.0125f,.0165f),new(.012f,.0150f,.0165f));
        j.Kisi(8,16,true,(q,k)=>{float y=Lerp(-.0535f,.012f,q/8f);var e=telapak.Di(y);float a=Tau*k/16;return new(L(e.W*Kain.Superelips(Sin(a),e.N),y,e.D*Kain.Superelips(Cos(a),e.N)+e.Z),Ruang(c,1),default,ik);});
        j.Kisi(1,16,true,(q,k)=>{var e=telapak.Di(-.0535f);float a=Tau*k/16;return new(L(e.W*q*Kain.Superelips(Sin(a),e.N),-.0535f-(q==0?.002f:0),e.D*q*Kain.Superelips(Cos(a),e.N)),Ruang(c,.6f),default,ik);},L(0,-.03f,0));
        float[] zf={.0150f,.0052f,-.0050f,-.0146f},pj={.034f,.039f,.036f,.028f};
        for(int f=0;f<4;f++)
        {
            float l=pj[f],lk=1+.16f*f;
            j.Pipa([L(.001f,-.045f,zf[f]),L(-.0025f*lk,-.052f-.36f*l,zf[f]*1.03f),L(-.011f*lk,-.052f-.70f*l,zf[f]*1.0f),L(-.0215f*lk,-.052f-.92f*l,zf[f]*.96f),L(-.0235f*lk,-.052f-.95f*l,zf[f]*.95f)],
                [.0060f*z,.0059f*z,.0054f*z,.0042f*z,.0004f],Ruang(c,1),ik,8,1,8,new(0,0,1));
        }
        j.Pipa([L(-.001f,-.010f,.010f),L(-.007f,-.024f,.0235f),L(-.0125f,-.040f,.0295f),L(-.0165f,-.053f,.0290f),L(-.0170f,-.0545f,.0288f)],[.0085f*z,.0078f*z,.0064f*z,.0050f*z,.0004f],Ruang(c,1),ik,8,1,8,new(0,0,1));
    }

    private void TubuhBawah(Jaring j)
    {
        var r=Rupa;float k=hip-stride,ujungRok=r.RokPanjang&&Susun(0) is {} l0?hip-l0.Ujung*2*stride:9;
        bool pendek=r.Bawahan==Bawahan.Pendek&&!r.RokPanjang;
        for(int i=0;i<2;i++)
        {
            int ii=i,s=i*2-1;float x=s*legX;
            float Geser(float y)=>x-s*.007f*Halus(hip-.12f,hip,y);
            void Selongsong(float y0,float y1,int n,Func<float,float,Vector2> jari,Color c,float kerut,int cols=20)
                =>j.Kisi(n,cols,true,(q,a)=>{float y=Lerp(y0,y1,q/(float)n),t=Tau*a/cols;var g=jari(y,t);float ku=kerut*(Exp(-Pow((y-k)/.03f,2))+Exp(-Pow((y-y0)/.035f,2))),lip=.5f+.5f*Sin(y*170+t*2+ii*2);
                    return new(new(Geser(y)+Sin(t)*(g.X+.0035f*ku*lip),y,Cos(t)*(g.Y+.0035f*ku*lip)+tungkai.Di(y).Z),Ruang(q==0?c.Darkened(.2f):c,Lerp(1,.35f+.65f*lip,Min(1,ku))),new((t*.05f+ii)*h,y*h),IkatKaki(ii,y));});
            bool celana=!r.RokPanjang;float bawah=pendek?k+(r.Anak?.018f:-.012f):.052f;
            if(celana)
            {
                j.Bahan=1;Selongsong(bawah,hip-.010f,pendek?14:26,(y,t)=>{float q=JariCelana(y);return new(q,q+.002f);},r.CBawah,pendek?.3f:1);
                j.Kisi(2,20,true,(q,a)=>{float t=Tau*a/20,g=JariCelana(bawah)-(q==0?0:.004f);return new(new(x+Sin(t)*g,bawah+(q==2?.012f:0),Cos(t)*(g+.002f)+tungkai.Di(bawah).Z),Ruang(r.CBawah.Darkened(.35f),.4f),default,IkatKaki(ii,bawah));},new(x,bawah-.05f,0));
            }
            // Bare or stockinged calf only where the hem leaves it visible.
            float sampai=celana?pendek?bawah+.03f:.075f:Min(k+.09f,ujungRok+.12f);
            j.Bahan=r.Kaus?1:BKulit;var kc=r.Kaus?new Color(r.Seragam?"e8e6de":r.Kerudung==Kerudung.Niqab?"1c1c20":"b79a7c"):r.Kulit;
            float batas=r.Kaus&&r.Kerudung==Kerudung.Tanpa?.13f:9;
            Selongsong(.030f,Min(sampai,batas),8,(y,t)=>{var g=tungkai.Di(y);return new(g.W+(r.Kaus?.0012f:0),g.D+(r.Kaus?.0012f:0));},kc,0,16);
            if(sampai>batas){j.Bahan=BKulit;Selongsong(batas-.008f,sampai,8,(y,t)=>{var g=tungkai.Di(y);return new(g.W,g.D);},r.Kulit,0,16);}
            Kaki(j,ii,x,kc);
        }
        if(!r.RokPanjang){j.Bahan=1;j.Bola(new(0,hip-.022f,-.004f),new Vector3(legX*1.35f,.052f,.056f*breadth),r.CBawah,new(root),8,16);}
    }

    private void Kaki(Jaring j,int i,float x,Color kulit)
    {
        var r=Rupa;int s=i*2-1;var ik=new Ikat(feet[i]);bool buka=r.Alas is Alas.Jepit or Alas.Selop;float z=r.Anak?1.08f:r.Wanita?.93f:1;
        // z along the foot: half width, instep height, inward lean.
        var bentuk=new Profil(new(-.036f,.010f,.020f),new(-.030f,.0185f,.036f),new(-.010f,.0210f,.050f),new(.012f,.0205f,.050f),new(.040f,.0245f,.0345f),new(.066f,.0275f,.0245f,.001f),new(.088f,.0265f,.0195f,.002f),new(.104f,.0170f,.0155f,.003f),new(.110f,.004f,.009f,.003f));
        float tebal=r.Alas==Alas.Pantofel?.006f:.009f,gemuk=buka?0:.0028f;
        void Badan(float dasar,float lebih,Color c,int bahan)=>j.Kisi(16,16,true,(q,k)=>{float u=q/16f,zz=Lerp(-.036f,.110f,u);var e=bentuk.Di(zz);float a=Tau*k/16,cs=Cos(a),sn=Sin(a);
            float t=e.D+lebih;return new(new(x+(s*-e.Z+(e.W+lebih)*Kain.Superelips(cs,2.4f))*z,dasar+(t-dasar)*(.5f+.5f*Kain.Superelips(sn,2.2f)),(zz+(u<.1f?-lebih:u>.9f?lebih:0))*z),Ruang(c,Lerp(.45f,1,Halus(-.6f,.5f,sn))),default,ik);},new(x,.02f,.03f));
        void Sol(Color c,float lebar,float t0,float t1){j.Bahan=BKulitSepatu;float[] yy={t0,t0,t1,t1};j.Kisi(3,32,true,(q,k)=>{float a=Tau*k/32,zz=.037f+.076f*Sin(a),e=0;var p=bentuk.Di(Clamp(zz,-.034f,.106f));
                float w=(.0235f+.0045f*Halus(-.02f,.07f,zz)-(zz<.0f?.002f:0))*Kain.Superelips(Cos(a),2.5f)*lebar;_=e;float f=q is 0 or 3?0:1;return new(new(x+(s*-p.Z+w*f)*z,yy[q],(Lerp(.037f,zz,f)+(f>0?Sign(Sin(a))*.002f*(lebar-1)*10:0))*z),Ruang(c,1),default,ik);},new(x,(t0+t1)/2,.037f));}
        if(buka)
        {
            Sol(r.CAlas,1.12f,.001f,tebal);
            j.Bahan=r.Kaus?1:BKulit;Badan(tebal-.0005f,0,kulit,j.Bahan>10?BKulit:1);
            if(!r.Kaus)for(int t=0;t<5;t++)j.Bola(new(x+s*(-.0205f+.0098f*t)*z,tebal+.0065f,(.1075f-.0032f*t*t*.62f)*z),new(t==0?.0062f:.0044f,.0062f,.0095f),Ruang(kulit,.9f),ik,4,6);
            j.Bahan=BKulitSepatu;var tali=r.CAlas.Darkened(.25f);float ty(float zz)=>bentuk.Di(zz).D;
            if(r.Alas==Alas.Jepit)foreach(int q in new[]{-1,1})j.Pipa([new(x-s*.010f*z,tebal+.012f,.092f*z),new(x+(-s*.004f+q*.012f)*z,ty(.07f)+.003f,.070f*z),new(x+q*.0225f*z,ty(.045f)*.72f+.004f,.044f*z),new(x+q*.0255f*z,tebal,.024f*z)],[.0032f,.0042f,.0042f,.0036f],tali,ik,6,.7f);
            else j.Kisi(4,12,false,(q,k)=>{float zz=Lerp(.040f,.082f,q/4f);var e=bentuk.Di(zz);float a=Pi*k/12;return new(new(x+(s*-e.Z+(e.W+.0035f)*Kain.Superelips(Cos(a),2.4f))*z,tebal*.6f+(e.D+.003f-tebal*.6f)*Kain.Superelips(Sin(a),2.2f),zz*z),Ruang(tali,1),default,ik);},new(x,.0f,.06f));
        }
        else
        {
            var c=r.CAlas;Sol(r.Alas==Alas.Sneaker?new("cfcabc"):c.Darkened(.4f),1.16f,.001f,.012f);
            j.Bahan=BKulitSepatu;Badan(.008f,gemuk,c,BKulitSepatu);
            j.Kisi(3,16,true,(q,k)=>{float a=Tau*k/16,y=.040f+.006f*q;return new(new(x+Sin(a)*(.0235f+(q==3?-.003f:0))*z,y,(-.004f+Cos(a)*(.027f+(q==3?-.003f:0)))*z),Ruang(c.Darkened(.2f),.8f),default,ik);});
            if(r.Alas==Alas.Sneaker)for(int t=0;t<3;t++){float zz=.026f+.014f*t,y=bentuk.Di(zz).D+gemuk+.001f;j.Pipa([new(x-.011f*z,y-.003f,zz*z),new(x,y+.001f,(zz+.002f)*z),new(x+.011f*z,y-.003f,zz*z)],[.0018f,.0022f,.0018f],new("dedacd"),ik,5,1,0,Vector3.Up);}
        }
    }

    // Collars, buttons, pockets and loads sit on the finished shirt surface.
    private void Pernik(Jaring j)
    {
        var r=Rupa;var c=r.CAtas;bool hijab=r.Kerudung!=Kerudung.Tanpa;var dadaIkat=new Ikat(chest);float yl=shoulder+.025f;
        void Tempel(float a0,float a1,float y0,float y1,float naik,Color w,int bahan,int kol=4,int baris=6)
        {
            j.Bahan=bahan;int R=baris+2,C=kol+2; // border rows fold down to the cloth
            j.Kisi(R,C,false,(q,k)=>{float u=Clamp((k-1)/(float)kol,0,1),v=Clamp((q-1)/(float)baris,0,1);bool tepi=q==0||q==R||k==0||k==C;float y=Lerp(y0,y1,v),a=Lerp(a0,a1,u);return new(DiBaju(a,y,tepi?.0005f:naik),Ruang(w,tepi?.4f:1),new(a*.105f*h,y*h),IkatBadan(y));},new(0,(y0+y1)*.5f,0));
        }
        void Kancing(float y,float a=0){j.Bahan=BKulitSepatu;j.Bola(DiBaju(a,y,.0065f),new(.0042f,.0042f,.0022f),r.CAtas.Lerp(new("eee6d2"),.7f),IkatBadan(y),4,8);}
        if(!hijab&&r.Atasan!=Atasan.Singlet)
        {
            var e=baju.Di(yl);
            if(r.Kerah)
            {
                j.Bahan=1+(int)r.MAtas;var w=c.Darkened(.08f);
                // Stand, then a leaf folded over it and split at the throat.
                j.Kisi(8,32,false,(q,k)=>{float a=Lerp(.16f,Tau-.16f,k/32f),t=q/8f,naik=Sin(Min(t*1.35f,1)*Pi/2),jatuh=Halus(.45f,1,t);
                    float ujung=Exp(-Pow(Min(a,Tau-a)/.55f,2)),y=yl-.004f+.026f*naik-(.027f+.020f*ujung)*jatuh,rr=leher+.0055f+.0045f*Halus(.4f,.55f,t)+(.010f+.017f*ujung)*jatuh;
                    var b=baju.Di(Min(y,shoulder+.024f));var alas=Elips(b,a,.003f);var o=new Vector3(Sin(a)*rr*1.05f,y,Cos(a)*rr-.003f);
                    if(jatuh>.02f&&y<shoulder+.022f){float la=new Vector2(alas.X,alas.Z).Length(),lo=new Vector2(o.X,o.Z).Length();if(lo<la){o.X=alas.X;o.Z=alas.Z;}}
                    return new(o,Ruang(w,t<.5f?.6f:1),new(a*.05f*h,t*.05f*h),dadaIkat);},new(0,yl,0));
            }
            else if(r.Atasan is Atasan.Hoodie)
                j.Kisi(8,24,true,(q,k)=>{float a=Tau*k/24,b=Tau*q/8;float bel=.5f-.5f*Cos(a),rr=.013f+.014f*bel;return new(new(Sin(a)*(leher+.014f+Cos(b)*rr),yl+.004f-.012f*bel+Sin(b)*rr*1.1f,Cos(a)*(leher+.012f+Cos(b)*rr)-.004f-.016f*bel),Ruang(c.Darkened(.06f),.75f+.25f*Sin(b)),new(a*.1f,b*.02f),dadaIkat);});
            else
            {
                j.Bahan=1;var w=r.Atasan is Atasan.Jersey?new Color("e6e1d6"):c.Darkened(.18f);float tinggi=r.Atasan==Atasan.Koko?.018f:.005f;
                j.Kisi(4,28,true,(q,k)=>{float a=Tau*k/28,t=q/4f;return new(new(Sin(a)*(e.W*Lerp(1,leher*1.12f/e.W,t)+.003f*Sin(t*Pi)+.001f),yl-.004f+tinggi*Sin(t*Pi/2)+.004f*t,Cos(a)*(e.D*Lerp(1,leher*1.12f/e.D,t)+.003f*Sin(t*Pi)+.001f)+e.Z),Ruang(w,1),default,dadaIkat);});
            }
        }
        if(r.Kancing)
        {
            float b0=r.Atasan==Atasan.Koko?shoulder-.15f:hip+.004f;Tempel(-.085f,.085f,b0,shoulder+.008f,.0025f,r.Atasan==Atasan.Koko?c.Lerp(new("b99a55"),.45f):c.Darkened(.10f),1+(int)(r.Atasan==Atasan.Koko?Motif.Tenun:r.MAtas),4,12);
            if(!hijab)for(int i=0;i<5;i++){float y=shoulder-.018f-i*(r.Atasan==Atasan.Koko?.030f:.052f);if(y>b0)Kancing(y);}
        }
        if(r.Atasan==Atasan.Polo&&!hijab){Tempel(-.07f,.07f,shoulder-.06f,shoulder+.01f,.002f,c.Darkened(.1f),1);Kancing(shoulder-.022f);Kancing(shoulder-.045f);}
        if(r.Atasan is Atasan.Kerja or Atasan.Kemeja&&!hijab)Tempel(.38f,.82f,shoulder-.118f,shoulder-.066f,.0035f,r.Atasan==Atasan.Kerja?c.Lightened(.10f):c.Darkened(.05f),1+(int)r.MAtas,6,6);
        if(r.Atasan==Atasan.Jaket)foreach(int s in new[]{-1,1})Tempel(s*.55f,s*.62f,hip+.03f,hip+.085f,.002f,c.Darkened(.45f),1,2,6);
        if(r.Atasan==Atasan.Hoodie){Tempel(-.62f,.62f,hip+.02f,hip+.085f,.006f,c.Darkened(.06f),1,10,6);foreach(int s in new[]{-1,1})j.Pipa([new(s*.018f,yl-.002f,leher+.022f),DiBaju(s*.2f,shoulder-.03f,.006f),DiBaju(s*.2f,shoulder-.075f,.006f)],[.0022f,.0022f,.0024f],new("ddd6c4"),dadaIkat,5);}
        if(r.Atasan==Atasan.Jaket&&r.Hias==9)Tempel(-1.25f,1.25f,shoulder-.105f,shoulder-.092f,.0015f,new("d8d7c8"),1,16,2);
        if(r.Seragam&&!hijab)Tempel(-.10f,.10f,shoulder-.15f,shoulder+.004f,.0045f,r.CBawah,1,4,8);
        if(r.Salib)
        {
            j.Bahan=BKulitSepatu;var emas=new Color("c9a552");foreach(int s in new[]{-1,1})j.Pipa([new(s*leher*1.02f,yl+.010f,.004f),DiBaju(s*.34f,shoulder-.012f,.002f),DiBaju(0,shoulder-.052f,.003f)],[.0011f,.0011f,.0011f],emas,dadaIkat,4);
            var o=DiBaju(0,shoulder-.062f,.0035f);j.Bola(o,new(.0022f,.0105f,.0018f),emas,dadaIkat,4,6);j.Bola(o+new Vector3(0,.003f,0),new(.0068f,.0021f,.0018f),emas,dadaIkat,4,6);
        }
        if(r.Handuk)
        {
            j.Bahan=1+(int)Motif.Garis;foreach(int s in new[]{-1,1})j.Kisi(12,4,false,(q,k)=>{float u=q/12f,y,z;float x=s*(.040f+.010f*(k-2)*.9f+.010f*u);
                if(u<.35f){float t=u/.35f;y=yl+.012f-.022f*t+.004f;z=Lerp(-.044f,.052f,t);}else{y=Lerp(shoulder+.008f,shoulder-.135f,(u-.35f)/.65f);float a=Asin(Clamp(x/baju.Di(y).W,-.9f,.9f));z=DiBaju(a,y,.006f).Z;}
                return new(new(x,y,z),Ruang(new("d6cbb0"),k%2==0?1:.75f),new(x*h,u*.25f*h),dadaIkat);},new(0,shoulder-.05f,0));
            j.Kisi(4,12,false,(q,k)=>{float a=Lerp(Pi-1.5f,Pi+1.5f,k/12f),t=q/4f;return new(new(Sin(a)*(leher+.018f+.006f*Sin(t*Pi)),yl+.024f-.030f*t,Cos(a)*(leher+.016f+.006f*Sin(t*Pi))-.004f),Ruang(new("d6cbb0"),1),new(a*.05f,t*.03f),dadaIkat);},new(0,yl,0));
        }
        if(r.Tas)
        {
            // The pack hangs below a khimar, never through it.
            float ty=shoulder-(hijab?.150f:.045f),tb=ty-.175f,zb=-(baju.Di(tb+.05f).D-baju.Di(tb+.05f).Z)-.004f;zb=Min(zb,-(baju.Di(ty-.05f).D-baju.Di(ty-.05f).Z)-.004f);var tc=r.Seragam?new Color(new[]{"2c4a83","9c2c4a","20603f","3a3a40"}[(int)(Acak(6)*4)]):new("73583c");j.Bahan=BKulitSepatu;
            void Kotak(Vector3 o,Vector3 u,Color w)=>j.Kisi(8,16,true,(q,k)=>{float e=Pi*q/8-Pi/2,a=Tau*k/16;float ce=Kain.Superelips(Cos(e),3.4f);return new(o+new Vector3(u.X*ce*Kain.Superelips(Sin(a),3.4f),u.Y*Kain.Superelips(Sin(e),3.4f),u.Z*ce*Kain.Superelips(Cos(a),3.4f)),Ruang(w,1),default,new(chest,root,.15f));},o);
            Kotak(new(0,(ty+tb)/2,zb-.036f),new(.083f,.0875f,.036f),tc);Kotak(new(0,tb+.052f,zb-.078f),new(.060f,.040f,.014f),tc.Darkened(.18f));
            if(!hijab)foreach(int s in new[]{-1,1})
            {
                var jalur=new List<Vector3>{new(s*.050f,ty-.012f,zb-.004f)};float top=shoulder+.014f;
                for(int q=0;q<=6;q++){float u=q/6f*Pi-Pi/2,x=s*.062f*breadth;float y=top-.018f+.026f*Cos(u);var e=baju.Di(Min(y,shoulder+.012f));jalur.Add(new(x,y+.002f,Sin(u)*(e.D*.95f+.004f)+e.Z));}
                foreach(float y in new[]{shoulder-.07f,shoulder-.12f}){var p=DiBaju(s*Lerp(.74f,1.15f,(shoulder-.07f-y)/.05f),y,.0045f);jalur.Add(p);}
                jalur.Add(DiBaju(s*1.75f,shoulder-.145f,.004f));jalur.Add(DiBaju(s*2.4f,shoulder-.155f,.003f));var jr=new float[jalur.Count];Array.Fill(jr,.0085f);
                j.Pipa(jalur.ToArray(),jr,tc.Darkened(.3f),dadaIkat,8,.34f,0,new(s,0,.2f));
            }
        }
    }
}
