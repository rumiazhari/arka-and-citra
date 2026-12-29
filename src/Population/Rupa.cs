using Godot;
using System;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

public enum Iman { Islam, Kristen, Hindu, Buddha }
public enum Kerudung { Tanpa, SegiEmpat, Pashmina, Khimar, Niqab }
public enum Topi { Tanpa, Peci, PeciPutih, Pet, Udeng, Caping, Helm, HelmOjol, Nampan }
public enum Atasan { Kaos, Jersey, Polo, Kemeja, Koko, Jaket, Hoodie, Singlet, Kerja, Blus, Tunik, Gamis, Daster, Hujan }
public enum Bawahan { Jeans, Bahan, Kulot, Pendek, Sarung, Rok }
public enum Alas { Jepit, Selop, Sneaker, Pantofel }
public enum Motif { Polos, Kawung, Parang, Kotak, Garis, Bunga, Mega, Jersey, Bintik, Tenun }

// One seed gives one person: face, body, faith, wardrobe and dyes. The same
// seed always returns the same person, so nothing has to be stored.
public sealed class Rupa
{
    public int Benih;public bool Wanita,Anak;public int Umur;public Iman Iman;
    public Color Kulit,Rambut,Iris=new("2b1a12");
    public float Rahang=1,Dagu=1,Pipi=1,HidungL=1,HidungP=1,HidungT=1,Mata=1,JarakMata=1,Miring,Bibir=1,Mulut=1,Alis=1,Dahi=1,Kerut,Gemuk,Dada;
    public float BukaMata=1,Lipat=.7f,SudutMulut=.008f,BibirAtas=1,BibirBawah=1,Muda; // lids, mouth line, childhood 1..0
    // Body: mass index and frame. Isi = ln(index / reference): soft tissue
    // thickens with it, bone hardly does.
    public float Imt=21.5f,Isi,Tulang=1,ZBahu,ZPinggang,ZPinggul;
    // Face outline: width, lower length, jaw height, chin width, cheek fill, cheekbone.
    public int Bentuk;public float Lebar=1,Lonjong=1,RahangY,DaguL=1,PipiIsi,PipiTulang;
    public Hair Gaya;public bool Kumis,Janggut,Kacamata,Salib,Kaus;
    public Kerudung Kerudung;public Topi Topi;public Atasan Atasan;public Bawahan Bawahan;public Alas Alas;
    public Color CAtas,CBawah,CKerudung,CTopi=new("1b1a1c"),CAlas;
    public Motif MAtas,MBawah,MKerudung;
    public float Longgar=.010f,Ekor=.16f,Mekar=.05f;public bool Panjang,Kerah,Kancing,Tas,Handuk,Seragam;public int Hias;
    public bool RokPanjang=>Atasan==Atasan.Gamis||Bawahan is Bawahan.Rok or Bawahan.Sarung||Atasan==Atasan.Daster;

    private static uint Aduk(uint x){x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;return x^x>>16;}
    // Independent uniform draw k of this seed.
    public static float U(int benih,int k)=>(Aduk((uint)benih*2654435761u+(uint)k*40503u+17u)>>8)/16777216f;
    private float U(int k)=>U(Benih,k);
    private float N(int k,float s)=>Clamp((U(k)+U(k+400)+U(k+800)-1.5f)*1.15f,-1,1)*s;
    private T P<T>(int k,params T[] a)=>a[Min(a.Length-1,(int)(U(k)*a.Length))];

    private static readonly string[] kulit={"d8ae8b","cb9b7a","b98664","a37151","8b5d43","744a35"};
    private static readonly string[] kain={"b0392f","274f86","d49a2c","3b3d45","3f7a55","86406e","cbbf9f","cc6a38","4b8ba3","6e3530","5d6f3a","c5788d","7a6fa8","2f6a6a","8f7c5c","d8c06a"};
    private static readonly string[] lembut={"5b4a63","6b2f3a","2f4f4f","3b4a6b","7c5a46","8c6f78","4f5b45","1f2226","9a7f63","60707c","7d3f56","b19a86"}; // gamis and khimar dyes
    private static readonly string[] jilbab={"ece4d6","cbb498","a98c70","c9a0a0","8fa08a","8d9db0","a79ab8","6d3b43","33435c","2b2c31","dcc9c0","b98a72"};

    public static Rupa Buat(int benih,int umur=-1,bool? wanita=null,Iman? iman=null)
    {
        var r=new Rupa{Benih=benih};
        r.Wanita=wanita??r.U(1)<.5f;
        r.Umur=umur>=0?umur:(int)(r.U(2)<.17f?6+r.U(3)*10:r.U(2)<.86f?18+r.U(3)*36:55+r.U(3)*23);
        // Mostly Muslim, some Christian households, few others.
        float q=r.U(4);r.Iman=iman??(q<.87f?Iman.Islam:q<.96f?Iman.Kristen:q<.985f?Iman.Buddha:Iman.Hindu);
        r.Badan();r.Busanakan();return r;
    }

    // Mean index by age and sex from the Indonesian Family Life Survey
    // (Liwin 2022, doi 10.1186/s12889-022-13379-3, table 3);
    // children aged 6-12 and the over-60s from Hartono 2018, doi
    // 10.1016/j.ergon.2018.01.004, table 4 (mean of its groups).
    public static float ImtRata(int umur,bool w)
    {
        if(umur<18)return umur<10?18f+(w?.5f:-.2f):umur<13?19.4f:19.4f+(umur-13)*.05f;
        float x=umur-20;return w?19.34f+.229f*x-.003f*x*x+.3f:19.22f+.162f*x-.002f*x*x+.5f;
    }
    private static float ImtAcuan(int umur)=>umur is >0 and <18?ImtRata(umur,false):21.5f;
    private static readonly float[][] raut=
    [ // width, length, jaw, jaw height, chin, cheek fill, cheekbone
        [1.055f,.935f,1.02f,.000f,1.25f,.024f,.000f], // round
        [1.030f,.965f,1.17f,-.030f,1.90f,.003f,.002f], // square
        [1.020f,.965f,.82f,.000f,.45f,-.004f,.010f], // heart
        [.975f,1.000f,.95f,.000f,.95f,.000f,.000f], // oval
        [.915f,1.060f,.99f,-.012f,1.15f,-.010f,.000f], // long
        [.965f,1.035f,.84f,.004f,.75f,-.024f,.018f], // diamond
    ];
    private void Tubuhkan(int usia,float imt)
    {
        Imt=imt;Isi=Log(Imt/ImtAcuan(usia));Gemuk=Clamp(Isi*2.6f,-1,1);
        Tulang=1+N(90,.045f);ZBahu=N(91,1);ZPinggang=N(92,1);ZPinggul=N(93,1);
        // Short faces are the most common, then long, then in between.
        float q=U(94);Bentuk=Wanita?q<.30f?0:q<.37f?1:q<.55f?2:q<.73f?3:q<.86f?4:5:q<.24f?0:q<.45f?1:q<.55f?2:q<.72f?3:q<.88f?4:5;
        var a=raut[Bentuk];var b=raut[(int)(U(95)*6)%6];float t=.30f*U(96);float C(int i)=>Lerp(a[i],b[i],t);
        Lebar=(C(0)+N(97,.030f)+Clamp(Isi*.07f,-.02f,.03f))*(Wanita?.955f:Lerp(.905f,.950f,Clamp((16-usia)/6f,0,1)));Muda=Clamp((16-usia)/14f,0,1);Lonjong=(C(1)+N(98,.024f))*(1-.11f*Muda)+(Wanita?-.012f:.022f)*(1-Muda);Rahang=Min(Anak?1.02f:1.13f,C(2)+N(13,.06f)+(Wanita?-.03f:.03f));RahangY=C(3);DaguL=C(4)*(1+N(99,.34f))*(Wanita?.85f:1);
        PipiIsi=C(5)+Clamp(Isi*.085f,-.024f,.034f)+.010f*Muda-.016f*Kerut;PipiTulang=C(6)+.006f*Kerut;
    }
    private void Badan()
    {
        Anak=Umur is >0 and <13;int usia=Umur==0?38:Umur;
        float t=Clamp(.42f+N(10,.42f)+(Wanita?-.06f:.06f),0,.999f)*(kulit.Length-1);
        Kulit=new Color(kulit[(int)t]).Lerp(new Color(kulit[(int)t+1]),t-(int)t);
        Rambut=new Color("17120f").Lerp(new Color("33211a"),U(11)*.8f);
        if(usia>44)Rambut=Rambut.Lerp(new Color("b9b4aa"),Clamp((usia-44)/26f+N(12,.2f),0,.95f));
        Dagu=1+N(14,.22f);Pipi=1+N(15,.3f);
        HidungL=1+N(16,.15f)+(Wanita?-.02f:.05f);HidungP=1+N(17,.28f);HidungT=1+N(18,.45f);
        Mata=1+N(19,.12f)+(Wanita?.07f:0)+(Anak?.04f:0);JarakMata=1+N(20,.085f);Miring=N(21,.15f)+.03f;BukaMata=1+N(2101,.30f);Lipat=U(2102)<.28f?0:.45f+.55f*U(2103);SudutMulut=.010f+N(2104,.015f);BibirAtas=(Wanita?1.03f:.88f)+N(2105,.30f);BibirBawah=1+N(2106,.24f);
        Bibir=1+N(22,.16f);Mulut=1+N(23,.19f);Alis=(Wanita?.72f:1.08f)+N(24,.25f);Dahi=1+N(25,.05f);
        Kerut=Clamp((usia-38)/34f,0,1);Bibir*=1-.22f*Kerut;{float z=(U(26)+U(426)+U(826)-1.5f)*2,sd=.135f;Tubuhkan(Umur==0?0:usia,Clamp(ImtRata(usia,Wanita)*Exp(sd*z-sd*sd*.5f),usia<18?13:16.2f,35));}
        Dada=Wanita&&usia>13?1:0;
        Kumis=!Wanita&&usia>19&&U(27)<.34f;Janggut=!Wanita&&usia>22&&U(28)<(Iman==Iman.Islam?.26f:.14f);Kacamata=usia>12&&U(29)<(usia>50?.34f:.13f);
        Gaya=Wanita?Anak?P(30,Hair.Pony,Hair.Bob,Hair.Braids,Hair.Fringe,Hair.Long):usia>58?P(30,Hair.Bun,Hair.Bun,Hair.Bob):P(30,Hair.Long,Hair.Pony,Hair.Bun,Hair.Bob,Hair.Fringe,Hair.Braid,Hair.Pixie,Hair.Curl)
            :usia>52&&U(31)<.35f?Hair.Bald:Anak?P(30,Hair.Buzz,Hair.Bowl,Hair.Crop,Hair.Fringe):P(30,Hair.Crop,Hair.Crop,Hair.Buzz,Hair.Wave,Hair.Wave,Hair.Crop,Hair.Fringe,U(32)<.25f?Hair.Curl:Hair.Crop);
    }

    private void Busanakan()
    {
        bool dewasa=Umur==0||Umur>=17,islam=Iman==Iman.Islam;
        CAtas=new(P(40,kain));CBawah=new(P(41,"3a4a5e","2b2d33","5b5245","6a5a44","41463c","22303f"));CAlas=new(P(42,"2b2622","5a3d2a","1f3350","5e3b34","b9b2a2"));
        Alas=P(43,Alas.Jepit,Alas.Jepit,Alas.Jepit,Alas.Selop,Alas.Sneaker);
        if(Wanita)
        {
            // Aurat: everything but face and hands from adolescence on.
            float j=U(44);
            if(islam&&(Umur is 0 or >=11||j<.45f))
            {
                bool balig=Umur is 0 or >=11;
                Kerudung=balig&&dewasa&&j<.20f?Kerudung.Niqab:!balig||j<.50f?Kerudung.Khimar:j<.78f?Kerudung.SegiEmpat:Kerudung.Pashmina;
                float g=U(45);
                Atasan=Kerudung==Kerudung.Niqab||g<.58f?Atasan.Gamis:g<.84f?Atasan.Tunik:Atasan.Blus;
                Bawahan=Bawahan.Rok;Panjang=Kaus=true;Longgar=.017f;Mekar=.075f+.03f*U(46);
                Ekor=Atasan==Atasan.Tunik?.40f+.12f*U(47):.17f;
                if(Kerudung==Kerudung.Niqab){CAtas=new(P(40,"17181c","17181c","1b1b22","17181c","4a3a3c","6e5a4c","8c6a5c","a5737c","7c3f50","566150","35506a","2a3452","8fa3b4"));CKerudung=U(48)<.7f?CAtas:CAtas.Lightened(.10f);}
                else if(Kerudung==Kerudung.Khimar){CAtas=new(P(40,lembut));CKerudung=U(48)<.6f?CAtas.Lightened(.05f):new(P(49,jilbab));}
                else{CAtas=new(U(48)<.55f?P(40,lembut):P(40,kain));CKerudung=new(P(49,jilbab));}
                CBawah=new(P(41,"24262c","3b3440","4a3a30","2b3b4a","51443a"));
                MAtas=Kerudung==Kerudung.Niqab?Motif.Polos:P(50,Motif.Polos,Motif.Polos,Motif.Bunga,Motif.Kawung,Motif.Bintik,Motif.Mega,Motif.Garis);
                // One busy piece at a time: a printed dress takes a plain hijab in a
                // paler tone of its own colour or a neutral; a plain dress may take a print.
                bool ramai=MAtas!=Motif.Polos;float w=U(51);
                if(Kerudung is Kerudung.SegiEmpat or Kerudung.Pashmina)
                {
                    MKerudung=ramai||w<.62f?Motif.Polos:w<.90f?Motif.Bunga:Motif.Bintik;
                    float pilih=U(49);CKerudung=pilih<.45f?CAtas.Lerp(new Color("eadfcd"),.42f+.25f*U(62)):new(P(63,jilbab));
                }
                Alas=P(43,Alas.Selop,Alas.Selop,Alas.Sneaker,Alas.Pantofel);Hias=(int)(U(52)*3);
            }
            else
            {
                Salib=Iman==Iman.Kristen&&U(53)<.45f;
                Atasan=Umur is >0 and <13?P(54,Atasan.Kaos,Atasan.Blus):P(54,Atasan.Blus,Atasan.Kaos,Atasan.Daster,Atasan.Kemeja,Atasan.Polo);
                Bawahan=Atasan==Atasan.Daster?Bawahan.Pendek:P(55,Bawahan.Jeans,Bawahan.Bahan,Bawahan.Rok,Bawahan.Kulot);
                Panjang=U(56)<.3f;MAtas=Atasan switch{Atasan.Daster=>P(50,Motif.Bunga,Motif.Kawung,Motif.Mega),Atasan.Blus=>P(50,Motif.Bunga,Motif.Polos,Motif.Bintik),Atasan.Kemeja=>P(50,Motif.Kotak,Motif.Polos,Motif.Garis),_=>Motif.Polos};
                Mekar=.05f;
            }
        }
        else
        {
            float a=U(44);
            Atasan=!dewasa?P(54,Atasan.Kaos,Atasan.Kaos,Atasan.Jersey):islam&&a<.24f?Atasan.Koko:P(54,Atasan.Kaos,Atasan.Kaos,Atasan.Jersey,Atasan.Polo,Atasan.Kemeja,Atasan.Kemeja,Atasan.Jaket,Atasan.Hoodie,Atasan.Kerja);
            Bawahan=!dewasa?Bawahan.Pendek:Atasan==Atasan.Koko?U(55)<.6f?Bawahan.Sarung:Bawahan.Bahan:U(55)<.14f?Bawahan.Sarung:P(57,Bawahan.Jeans,Bawahan.Jeans,Bawahan.Bahan,Bawahan.Bahan,Bawahan.Pendek);
            if(Atasan==Atasan.Koko){CAtas=new(P(40,"ddd8c8","cfd6d8","9fb0a2","46586a","6d5a4a","2c2f38"));Topi=U(58)<.62f?Topi.Peci:U(58)<.85f?Topi.PeciPutih:Topi.Tanpa;Ekor=.26f;}
            else if(U(58)<.15f){Topi=Topi.Pet;CTopi=new(P(59,"7a2f30","24324a","33363a","5d5a45"));}
            else if(Iman==Iman.Hindu&&dewasa&&U(58)<.6f){Topi=Topi.Udeng;CTopi=new("d9d0bd");}
            MAtas=Atasan switch{Atasan.Kemeja=>P(50,Motif.Kotak,Motif.Parang,Motif.Kawung,Motif.Mega,Motif.Polos,Motif.Garis),Atasan.Jersey=>Motif.Jersey,_=>Motif.Polos};
            Panjang=Atasan is Atasan.Koko or Atasan.Jaket or Atasan.Hoodie||Atasan==Atasan.Kerja&&U(60)<.6f;Mekar=.032f;
        }
        if(Bawahan==Bawahan.Sarung){MBawah=U(61)<.75f?Motif.Kotak:Motif.Tenun;CBawah=new(P(41,"5a2b2f","2e4a6e","35583c","6a4a26","3a3550","22252b"));}
        Hias=Hias==0?(int)(U(52)*5):Hias;
        Selesai();
    }
    // Consequences of a garment choice, wherever that choice came from.
    private void Selesai()
    {
        Kerah=Atasan is Atasan.Polo or Atasan.Kemeja or Atasan.Kerja or Atasan.Jaket or Atasan.Hujan;
        Kancing=Kerah&&Atasan!=Atasan.Polo||Atasan==Atasan.Koko;
        if(Atasan is Atasan.Jaket or Atasan.Hoodie or Atasan.Hujan)Longgar=Max(Longgar,.016f);
        if(Kerudung!=Kerudung.Tanpa){Panjang=Kaus=true;if(Bawahan is not (Bawahan.Kulot or Bawahan.Rok))Bawahan=Bawahan.Rok;Topi=Topi is Topi.Helm or Topi.HelmOjol or Topi.Nampan?Topi:Topi.Tanpa;}
        if(Atasan==Atasan.Hujan){CAtas=new("c2a63c");MAtas=Motif.Polos;Panjang=true;Ekor=.34f;}
    }

    // Astride a saddle a long skirt becomes loose culottes under a tunic.
    public Rupa Mengendara()
    {
        var r=(Rupa)MemberwiseClone();
        if(r.Atasan is Atasan.Gamis or Atasan.Daster){r.Atasan=r.Kerudung==Kerudung.Tanpa?Atasan.Blus:Atasan.Tunik;r.CBawah=r.CAtas.Darkened(.25f);r.MBawah=Motif.Polos;}
        if(r.Bawahan is Bawahan.Rok or Bawahan.Sarung){r.Bawahan=r.Wanita?Bawahan.Kulot:Bawahan.Bahan;if(!r.Wanita)r.CBawah=new("4a4438");r.MBawah=Motif.Polos;}
        r.Ekor=Min(r.Ekor,.20f);return r;
    }

    // The authored cast keeps its hair, dyes and garments; only the face detail
    // that the roster never specified is drawn from its identity.
    public static Rupa Dari(Resident p,Kit kit,Busana wear)
    {
        var r=p.Rupa!=null?(Rupa)p.Rupa.MemberwiseClone():new Rupa{Benih=9000+p.Id*37,Wanita=p.Wanita,Umur=p.Age,Iman=Iman.Islam};
        if(p.Rupa==null)
        {
            r.Badan();
            r.Kulit=new(new[]{"d0a27e","bd8867","a47152","8a5b42","6e4734"}[p.Tone]);
            r.Tubuhkan(p.Age,ImtAcuan(p.Age)*Exp((p.Build-1)*1.25f));r.Rahang=Lerp(r.Rahang,p.Jaw,.6f);r.Gaya=p.Hair;r.Kumis=p.Moustache;r.Janggut=p.Beard;r.Kacamata=p.Id is 21 or 20;
            r.Rambut=p.Age>=65?new("aaa598"):p.Age>=50?new("5a534d"):new("1d1613");
            r.CAtas=new(p.Dye);r.CBawah=new(p.Bottom==Lower.Jeans?"41596a":"564f45");r.CAlas=new("4a3a2c");
            r.Atasan=p.Top switch{Shirt.Blouse=>Atasan.Blus,Shirt.Jacket=>Atasan.Jaket,Shirt.Polo=>Atasan.Polo,Shirt.Batik=>Atasan.Kemeja,Shirt.Work=>Atasan.Kerja,Shirt.Daster=>Atasan.Daster,_=>Atasan.Kaos};
            r.Bawahan=p.Bottom switch{Lower.Jeans=>Bawahan.Jeans,Lower.Shorts=>Bawahan.Pendek,Lower.Sarong=>Bawahan.Sarung,_=>Bawahan.Bahan};
            r.MAtas=p.Top==Shirt.Batik?Motif.Kawung:p.Top==Shirt.Daster?Motif.Bunga:Motif.Polos;
            r.Panjang=p.Top is Shirt.Blouse or Shirt.Jacket or Shirt.Work;r.Alas=p.Sandals?Alas.Jepit:Alas.Sneaker;
            if(r.Bawahan==Bawahan.Sarung){r.MBawah=Motif.Kotak;r.CBawah=new(new[]{"5a2b2f","2e4a6e","35583c","6a4a26"}[p.Cm%4]);}
            if(p.Hair==Hair.Peci){r.Topi=Topi.Peci;r.Gaya=Hair.Crop;if(p.Id==28)r.Topi=Topi.PeciPutih;}
            if(p.Hair==Hair.Cap){r.Topi=Topi.Pet;r.CTopi=new("75373b");r.Gaya=Hair.Crop;}
            if(p.Hair==Hair.Hijab)
            {
                r.Gaya=Hair.Bun;r.Kerudung=p.Id%3==0?Kerudung.Khimar:p.Id%3==1?Kerudung.SegiEmpat:Kerudung.Pashmina;r.Panjang=r.Kaus=true;r.Longgar=.017f;r.Mekar=.085f;
                r.Atasan=p.Top==Shirt.Daster?Atasan.Gamis:Atasan.Tunik;r.Bawahan=Bawahan.Rok;r.Ekor=.42f;r.CKerudung=r.CAtas.Lerp(new("e4d9c6"),.45f);r.Alas=Alas.Selop;
            }
        }
        switch(wear)
        {
            case Busana.Ojol:r.Atasan=Atasan.Jaket;r.CAtas=new("1c7a40");r.MAtas=Motif.Polos;r.Panjang=true;r.Topi=Topi.HelmOjol;r.CTopi=new("1e8747");r.Hias=9;break;
            case Busana.Helm:r.Topi=Topi.Helm;r.CTopi=new(new[]{"2a2a2d","8f2320","c7c3b8","27466e"}[p.Cm%4]);break;
            case Busana.Seragam:
                r.Seragam=true;r.Atasan=Atasan.Kemeja;r.CAtas=new("e3dfd2");r.MAtas=r.MBawah=Motif.Polos;r.CBawah=new(p.Age<13?"8e2226":p.Age<16?"27386a":"7d8088");r.Tas=true;
                r.Bawahan=r.Wanita?Bawahan.Rok:p.Age<13?Bawahan.Pendek:Bawahan.Bahan;r.Panjang=r.Kerudung!=Kerudung.Tanpa;r.Mekar=.06f;r.Ekor=.12f;r.Alas=Alas.Sneaker;r.CAlas=new("1d1c1e");r.Kaus=true;r.Topi=Topi.Tanpa;
                if(r.Kerudung!=Kerudung.Tanpa){r.Kerudung=Kerudung.Khimar;r.CKerudung=new("e9e6dc");r.MKerudung=Motif.Polos;}break;
            case Busana.Singlet:if(!r.Wanita){r.Atasan=Atasan.Singlet;r.CAtas=new("d2cbb8");r.MAtas=Motif.Polos;r.Panjang=false;}break;
            case Busana.Kaos:if(r.Kerudung==Kerudung.Tanpa){r.Atasan=Atasan.Kaos;r.Panjang=false;}break;
            case Busana.Koko:if(!r.Wanita){r.Atasan=Atasan.Koko;r.CAtas=new("dcd8c9");r.MAtas=Motif.Polos;r.Panjang=true;r.Topi=Topi.Peci;r.CTopi=new("1b1a1c");r.Ekor=.26f;}break;
            case Busana.Jaket:if(r.Kerudung==Kerudung.Tanpa){r.Atasan=Atasan.Jaket;r.CAtas=r.CAtas.Darkened(.35f);r.MAtas=Motif.Polos;r.Panjang=true;}break;
            case Busana.Kuli:r.Handuk=true;if(!r.Wanita){r.Atasan=Atasan.Kaos;r.Panjang=false;}break;
            case Busana.Caping:r.Topi=Topi.Caping;r.CTopi=new("bb975b");break;
            case Busana.Bakul:r.Topi=Topi.Nampan;r.CTopi=new("9d7443");break;
        }
        if(kit==Kit.Raincoat)r.Atasan=Atasan.Hujan;
        if(kit==Kit.Satchel)r.Tas=true;
        r.Anak=p.Age is >0 and <13;r.Selesai();return r;
    }
}

public static class Warga
{
    private static readonly string[] pria={"Agus","Budi","Cahyo","Dedi","Eko","Feri","Gilang","Heri","Iwan","Jajang","Karyo","Lukman","Mahmud","Nanang","Oman","Pardi","Rahmat","Slamet","Tono","Usman","Yanto","Zainal"},
        wanita={"Aisyah","Bunga","Cici","Desi","Endang","Fitri","Gina","Halimah","Ita","Jumi","Kartini","Lina","Maryam","Nisa","Oneng","Puji","Rini","Siti","Titin","Umi","Wati","Zahra"};
    private static readonly string[] kelompok={"Bambu","Jati","Kenanga","Melati"};
    // A neighbour from a seed. Stature follows age and sex.
    public static Resident Buat(int benih,int umur=-1,bool? w=null,int cm=0)
    {
        var r=Rupa.Buat(benih,umur,w);int usia=r.Umur;
        float u=Rupa.U(benih,70)+Rupa.U(benih,71)-1;
        float tinggi=usia<18?Lerp(r.Wanita?113:114,r.Wanita?154:165,Clamp((usia-6)/11f,0,1))+u*7:(r.Wanita?154:166)+u*11-(usia>60?3:0);
        var nama=(r.Wanita?wanita:pria);
        return new(1000+benih,nama[(int)(Rupa.U(benih,72)*nama.Length)],usia,kelompok[benih&3]+" "+(1+benih%12),"Warga","",
            cm>0?cm:RoundToInt(tinggi),1+r.Isi*.45f,r.Rahang,2,r.Kerudung!=Kerudung.Tanpa?Hair.Hijab:r.Gaya,Shirt.Tee,Lower.Trousers,r.CAtas.ToHtml(false)){Rupa=r,Wanita=r.Wanita};
    }
    public static Resident Naik(Resident p)=>p with{Rupa=p.Rupa?.Mengendara()};
}
