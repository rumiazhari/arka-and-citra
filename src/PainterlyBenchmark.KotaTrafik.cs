using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

// Wheels share the pedestrian graph of the survey, each on roads its own body
// fits. One prototype per vehicle family is meshed once and instanced.
public partial class PainterlyBenchmark
{
    private enum Roda { Bebek, Matic, Ojol, Sepeda, Gerobak, Becak, Angkot, Minibus, Pikap }
    private sealed partial class Kendaraan(Roda jenis,Node3D root,Node3D[] wheels,Figure[] crew,float need,float pace,float radius){
        public readonly Roda Jenis=jenis;public readonly Node3D Root=root;public readonly Node3D[] Wheels=wheels;
        public readonly Figure[] Crew=crew;public readonly float Need=need,Pace=pace,Radius=radius;
        public int From,To;public float Distance,Speed,Heading;public Vector2 At;public bool Active;
    }
    private readonly List<Kendaraan> trafik=new();
    private readonly Dictionary<(int,int),float> kotaLebar=new();
    private int KotaWarga=>tier==Tier.Low?72:tier==Tier.Medium?92:116;

    // Face sheets stay with their identity; street clothes vary by role.
    private static (Resident who,Kit kit,Busana wear) KotaSosok(int i){
        var p=Resident.All[6+i%(Resident.All.Length-6)];
        if(i>=26)p=p with{Dye=(i*7%12) switch{0=>"b5322b",1=>"1f4f8a",2=>"d6a12c",3=>"2c2b2e",4=>"3f7d54",5=>"8a3a6d",6=>"c9c1ae",7=>"d46a33",8=>"4d8fa8",9=>"6a2f27",10=>"566b35",_=>"cf7d95"},
            Bottom=p.Age>=20 && p.Hair is not Hair.Hijab && i%6==2?Lower.Sarong:p.Bottom,
            Top=p.Hair==Hair.Hijab?(i%3==0?Shirt.Daster:p.Top):p.Top is Shirt.Daster or Shirt.Blouse?p.Top:i%2==0?Shirt.Tee:p.Top};
        var wear=Busana.Biasa;
        if(p.Age is >0 and <17)wear=i%2==0?Busana.Seragam:Busana.Kaos;
        else if(p.Top is Shirt.Tee or Shirt.Work or Shirt.Polo)wear=(i%9) switch{0=>Busana.Singlet,1=>Busana.Kuli,3=>Busana.Koko,5=>Busana.Jaket,7=>Busana.Caping,_=>Busana.Biasa};
        else if(p.Top is Shirt.Daster or Shirt.Blouse && i%8==4)wear=Busana.Bakul;
        return(p,i%11==5 && wear==Busana.Biasa?Kit.Satchel:Kit.Everyday,wear);
    }

    private MeshInstance3D[] BodyOf(Node3D root,params (Joinery batch,string dye,FinishKind kind,float wear)[] parts){
        foreach(var (batch,dye,kind,wear) in parts)Place(batch,dye,root,wear,kind);
        return root.GetChildren().OfType<MeshInstance3D>().ToArray();
    }
    private Node3D Wheel(Node3D body,Vector3 at,float r,float width,bool spokes){
        var hub=Group("Roda",at,body);var tyre=new Joinery();var rim=new Joinery();
        int n=18;
        for(int side=-1;side<=1;side+=2)for(int i=0;i<n;i++){
            Vector3 P(int k,float q,float x)=>new(x,q*Sin(k*Tau/n),q*Cos(k*Tau/n));
            tyre.Shape.Quad(P(i,r,side*width*.36f),P(i+1,r,side*width*.36f),P(i+1,r*.80f,side*width*.5f),P(i,r*.80f,side*width*.5f),new("#1b1b1c"));
            tyre.Shape.Quad(P(i,r*.80f,side*width*.5f),P(i+1,r*.80f,side*width*.5f),P(i+1,r*(spokes?.77f:.62f),side*width*.4f),P(i,r*(spokes?.77f:.62f),side*width*.4f),new("#242424"));
            if(side==1)tyre.Shape.Quad(P(i,r,-width*.36f),P(i+1,r,-width*.36f),P(i+1,r,width*.36f),P(i,r,width*.36f),new("#161617"));
            if(!spokes)rim.Shape.Tri(new(side*width*.30f,0,0),P(i,r*.63f,side*width*.40f),P(i+1,r*.63f,side*width*.40f),new(i%3==0?"#55534f":"#a7a49b"));
        }
        if(spokes)for(int i=0;i<10;i++)rim.Beam(new((i%2-.5f)*width*.5f,0,0),new(0,r*.8f*Sin(i*Tau/10),r*.8f*Cos(i*Tau/10)),.0055f,"#b0aea6",3);
        rim.Beam(new(-width*.6f,0,0),new(width*.6f,0,0),r*.13f,"#76746e",7);
        Place(tyre,"#1c1c1d",hub,.4f,FinishKind.Rubber);Place(rim,"#a09d94",hub,.4f,FinishKind.Iron);
        return hub;
    }

    // Skin of a curved body from cross-sections (z, half width, y low, y high).
    private static void Badan(Joinery j,Color dye,params (float Z,float W,float Lo,float Hi)[] s){
        for(int i=1;i<s.Length;i++){
            var a=s[i-1];var b=s[i];
            Vector3[] R((float Z,float W,float Lo,float Hi) q){
                float c=Min(.10f,(q.Hi-q.Lo)*.3f);
                return [new(-q.W,q.Lo,q.Z),new(-q.W,q.Hi-c,q.Z),new(-q.W+c,q.Hi,q.Z),new(q.W-c,q.Hi,q.Z),new(q.W,q.Hi-c,q.Z),new(q.W,q.Lo,q.Z)];
            }
            var A=R(a);var B=R(b);
            for(int k=0;k<6;k++)j.Shape.FlatQuad(A[k],B[k],B[(k+1)%6],A[(k+1)%6],k==5?dye.Darkened(.6f):dye);
        }
        foreach(var q in new[]{s[0],s[^1]})j.Shape.FlatQuad(new(-q.W,q.Lo,q.Z),new(q.W,q.Lo,q.Z),new(q.W,q.Hi-.02f,q.Z),new(-q.W,q.Hi-.02f,q.Z),dye.Darkened(.08f));
    }

    private Kendaraan Motor(Roda jenis,int id){
        var root=Group("Motor"+id,Vector3.Zero);var body=new Joinery();var dark=new Joinery();var metal=new Joinery();var extra=new Joinery();
        var stang=Group("Stang",new(0,0,.50f),root);var setir=new Joinery();var garpu=new Joinery();
        string dye=jenis==Roda.Ojol?"#1f2023":Pilih(["#a8201c","#1d3f86","#22242a","#c9c6bd","#7d1f49","#d1601d"],id,501);
        var paint=new Color(dye);
        bool matic=jenis!=Roda.Bebek;
        // Leg shield, spine (or footboard) and tail: the step-through outline.
        Badan(body,paint,(-.86f,.05f,.70f,.80f),(-.55f,.13f,.52f,.76f),(-.12f,.12f,.40f,.70f),(.08f,.09f,matic?.24f:.40f,matic?.34f:.58f),(.34f,.13f,.30f,matic?.42f:.66f),(.46f,.15f,.46f,.98f),(.55f,.07f,.62f,1.02f));
        dark.Plank(0,.80f,-.36f,.25f,.09f,.74f,"#141415");
        Badan(setir,paint.Darkened(.18f),(.0f,.045f,.56f,.60f),(.16f,.055f,.60f,.65f),(.32f,.045f,.50f,.55f));
        setir.Plank(0,1.02f,.02f,.26f,.13f,.15f,dye);garpu.Plank(0,1.02f,.105f,.15f,.085f,.02f,"#e6dfbd");
        garpu.Beam(new(-.34f,1.08f,-.14f),new(.34f,1.08f,-.14f),.019f,"#19191a",6);garpu.Beam(new(0,.90f,-.02f),new(0,1.06f,-.10f),.022f,"#2a2a2b",6);
        foreach(int s in new[]{-1,1}){
            garpu.Beam(new(s*.065f,.30f,.16f),new(s*.045f,.92f,-.05f),.022f,"#8d8b85",5);
            metal.Beam(new(s*.09f,.30f,-.58f),new(s*.10f,.68f,-.42f),.024f,"#6f6d67",5);
            garpu.Beam(new(s*.30f,1.08f,-.12f),new(s*.33f,1.27f,-.06f),.008f,"#1b1b1c",3);
            garpu.Plank(s*.33f,1.29f,-.06f,.11f,.065f,.02f,"#54606a");
            dark.Beam(new(s*.10f,.33f,-.05f),new(s*.24f,.32f,-.05f),.018f,"#1a1a1a",5);
        }
        metal.Plank(0,.34f,-.12f,.18f,.22f,.36f,"#4c4a46");
        metal.Beam(new(.13f,.27f,.02f),new(.17f,.38f,-.78f),.047f,"#706c64",7);
        extra.Plank(0,.63f,-.93f,.17f,.10f,.012f,"#1a1a1a");extra.Plank(0,.63f,-.94f,.14f,.07f,.006f,"#d9d6c8");
        extra.Plank(0,.79f,-.89f,.13f,.05f,.03f,"#a3201a");
        if(id%5==2){ // gas cylinders and a gallon: the usual delivery load
            foreach(int s in new[]{-1,1})Spin(extra,new(s*.30f,.50f,-.52f),"#3f8a49",(.09f,0),(.145f,.05f),(.145f,.24f),(.08f,.31f),(.08f,.37f),(0,.37f));
        }
        BodyOf(root,(body,dye,FinishKind.Paint,.3f),(dark,"#1a1a1b",FinishKind.Rubber,.3f),(metal,"#7a7770",FinishKind.Iron,.5f),(extra,"#b9b3a2",FinishKind.Paint,.4f));
        BodyOf(stang,(setir,dye,FinishKind.Paint,.3f),(garpu,"#1a1a1b",FinishKind.Rubber,.3f));
        var wheels=new[]{Wheel(stang,new(0,.29f,.18f),.29f,.09f,!matic),Wheel(root,new(0,.29f,-.58f),.29f,.10f,!matic)};
        var crew=new List<Figure>();
        var rider=Resident.All[new[]{8,14,17,23,25,30,10,16}[id%8]] with{Dye=Pilih(["2b2c31","6b2a26","24406e","39512f","8a6a2c"],id,502)};
        crew.Add(Pengendara(root,rider,jenis==Roda.Ojol?Busana.Ojol:id%4==1?Busana.Jaket:Busana.Helm,-.14f,.86f));
        Node3D? paket=null;
        if(jenis==Roda.Ojol||id%3!=2 && id%5!=2 && id%4!=3){
            var pass=Resident.All[new[]{6,18,29,26,20,13}[id%6]] with{Bottom=Lower.Jeans};
            crew.Add(Pengendara(root,pass,jenis==Roda.Ojol?Busana.Helm:Busana.Biasa,-.55f,.89f));
        }else paket=Paket(root,new(0,.845f,-.62f),id);
        return new Kendaraan(jenis,root,wheels,crew.ToArray(),1.5f,3.0f+1.5f*Acak(id,503),.29f){Stang=stang,Paket=paket,Setengah=.28f,Moncong=.36f,Zf=.68f,Zr=-.58f,
            Pegang=[new(-.29f,1.10f,-.14f),new(.29f,1.10f,-.14f)],Pijakan=[new(-.21f,.345f,-.05f),new(.21f,.345f,-.05f)],Sadel=[new(0,.80f,-.18f),new(0,.80f,-.52f)]};
    }
    private Figure Pengendara(Node3D root,Resident who,Busana wear,float z,float seat){
        var f=Figure.Create(who,Kit.Everyday,Condition.Well,wear);f.CollisionLayer=f.CollisionMask=0;
        root.AddChild(f);f.Pose(Activity.Sit,0);
        // Pose() lowers the pelvis to one shin above the floor.
        float pelvis=who.Height*((who.Age is >0 and <13?.475f:.509f)+.045f)*.5f;
        f.Position=new(0,seat-pelvis+.03f,z);
        return f;
    }
    // What a courier brings: carton, water gallon or sack, carried in both hands.
    private Node3D Paket(Node3D root,Vector3 at,int id){
        var g=Group("Paket",at,root);var j=new Joinery();int k=id%3;
        if(k==0){j.Plank(0,.13f,0,.34f,.26f,.28f,"#b18a58");j.Plank(0,.262f,0,.05f,.006f,.282f,"#d9cfae");}
        else if(k==1)Spin(j,Vector3.Zero,"#6fa6c4",(.12f,0),(.135f,.04f),(.135f,.25f),(.05f,.33f),(.05f,.37f),(0,.37f));
        else Spin(j,Vector3.Zero,"#c9bb98",(.12f,0),(.17f,.08f),(.16f,.24f),(.06f,.31f),(.09f,.35f),(0,.35f));
        BodyOf(g,(j,"#b18a58",k==1?FinishKind.Paint:FinishKind.Fabric,.3f));return g;
    }
    private Kendaraan Sepeda(int id){
        var root=Group("Sepeda"+id,Vector3.Zero);var frame=new Joinery();var dark=new Joinery();var load=new Joinery();
        string dye=Pilih(["#1c5a3a","#8b2320","#25436f","#2a2a2a"],id,511);
        var who=Resident.All[new[]{12,21,10,31}[id%4]];float duduk=Min(.88f,.13f+.440f*who.Height),mundur=Mathf.Lerp(-.10f,-.22f,Mathf.Clamp((who.Height-1.2f)/.4f,0,1)); // saddle set to the rider
        Vector3 back=new(0,.33f,-.52f),front=new(0,.33f,.54f),crank=new(0,.30f,-.06f),seat=new(0,duduk-.06f,mundur),neck=new(0,.84f,.36f);
        foreach(var (a,b) in new[]{(back,crank),(back,seat+Vector3.Down*.1f),(crank,seat),(crank,neck),(seat+Vector3.Down*.15f,neck)})frame.Beam(a,b,.017f,dye,5);
        var stang=Group("Stang",new(0,0,.37f),root);var setir=new Joinery();
        setir.Beam(new(0,.33f,.17f),new(0,.90f,-.01f),.017f,dye,5);
        setir.Beam(new(-.27f,.97f,-.10f),new(.27f,.97f,-.10f),.012f,"#a8a69e",5);setir.Beam(new(0,.84f,-.01f),new(0,.97f,-.06f),.014f,"#a8a69e",5);
        foreach(int q in new[]{-1,1})setir.Beam(new(q*.19f,.97f,-.10f),new(q*.28f,.97f,-.11f),.018f,"#1c1b1a",6);
        dark.Plank(0,duduk-.03f,mundur-.02f,.16f,.06f,.25f,"#2a1d15");
        var engkol=Engkol(root,crank);
        load.Plank(0,.72f,-.60f,.24f,.03f,.40f,"#6d665a");
        if(id%2==0)for(int s=-1;s<=1;s+=2){load.Plank(s*.23f,.55f,-.56f,.22f,.38f,.40f,"#9a7a4a");for(int i=0;i<5;i++)load.Beam(new(s*.23f+.05f*(i%2),.74f,-.70f+.07f*i),new(s*.23f,.82f+.04f*(i%3),-.70f+.07f*i),.045f,i%2==0?"#4d7f3b":"#c5842e",6);}
        BodyOf(root,(frame,dye,FinishKind.Iron,.4f),(dark,"#1d1917",FinishKind.Rubber,.4f),(load,"#8a724c",FinishKind.Wood,.4f));
        BodyOf(stang,(setir,dye,FinishKind.Iron,.4f));
        var wheels=new[]{Wheel(stang,new(0,.33f,.17f),.33f,.04f,true),Wheel(root,back,.33f,.04f,true)};
        return new Kendaraan(Roda.Sepeda,root,wheels,[Pengendara(root,who,id%4 is 0 or 3?Busana.Seragam:Busana.Caping,-.20f,.88f)],1.55f,2.0f+.7f*Acak(id,513),.33f){Stang=stang,Engkol=engkol,Setengah=.26f,Moncong=.36f,Zf=.54f,Zr=-.52f,
            Pegang=[new(-.24f,.985f,-.11f),new(.24f,.985f,-.11f)],Pijakan=[new(-.13f,.17f,0),new(.13f,.17f,0)],Sadel=[new(0,duduk,mundur)]};
    }
    // Two opposed cranks with pedals; turns with the rear wheel through the chain.
    private Node3D Engkol(Node3D root,Vector3 at){
        var g=Group("Engkol",at,root);var j=new Joinery();
        j.Beam(new(-.085f,0,0),new(.085f,0,0),.022f,"#77746c",7);
        for(int i=0;i<16;i++)j.Beam(new(-.055f,.085f*Sin(i*Tau/16),.085f*Cos(i*Tau/16)),new(-.055f,.085f*Sin((i+1)*Tau/16),.085f*Cos((i+1)*Tau/16)),.007f,"#8f8c84",3);
        foreach(int s in new[]{-1,1}){j.Beam(new(s*.08f,0,0),new(s*.09f,s*-.17f,0),.011f,"#8f8c84",4);j.Beam(new(s*.09f,s*-.17f,0),new(s*.18f,s*-.17f,0),.014f,"#1b1b1b",4);}
        BodyOf(g,(j,"#77746c",FinishKind.Iron,.4f));return g;
    }
    private Kendaraan Dorongan(Roda jenis,int id){
        bool becak=jenis==Roda.Becak;
        var root=Group((becak?"Becak":"GerobakJalan")+id,Vector3.Zero);var body=new Joinery();var wood=new Joinery();var iron=new Joinery();var cloth=new Joinery();
        Node3D[] wheels;Figure man;Node3D? engkol=null;Figure? tamu=null;
        if(becak){
            var dye=new Color(Pilih(["#1d5f8f","#a3271f","#1f7a4d"],id,521));
            Badan(body,dye,(.10f,.46f,.42f,.92f),(.42f,.50f,.36f,.62f),(.95f,.48f,.34f,.50f));
            for(int s=-1;s<=1;s+=2)body.Shape.FlatQuad(new(s*.50f,.42f,.12f),new(s*.50f,.42f,.92f),new(s*.50f,.72f,.80f),new(s*.50f,.98f,.12f),dye.Lightened(.12f));
            for(int i=0;i<6;i++){
                Vector3 H(float x,int k){float a=.15f+k*.34f;return new(x,.96f+.72f*Sin(a),.44f-.62f*Cos(a));}
                cloth.Shape.FlatQuad(H(-.5f,i),H(.5f,i),H(.5f,i+1),H(-.5f,i+1),dye.Darkened(.35f+.06f*(i%2)));
            }
            iron.Beam(new(0,.42f,.1f),new(0,.36f,-.92f),.024f,"#5a5854",5);iron.Beam(new(0,.40f,-.55f),new(0,.86f,-.62f),.021f,"#5a5854",5);
            iron.Plank(0,.89f,-.62f,.17f,.07f,.24f,"#231a15");iron.Beam(new(-.42f,1.02f,-.03f),new(.42f,1.02f,-.03f),.016f,"#a8a69e",5);iron.Beam(new(0,.36f,-.42f),new(0,.42f,.05f),.022f,"#5a5854",5);engkol=Engkol(root,new(0,.40f,-.42f));
            cloth.Plank(0,.60f,.36f,.84f,.10f,.44f,"#7c2f28");
            wheels=[Wheel(root,new(-.58f,.33f,.52f),.33f,.05f,true),Wheel(root,new(.58f,.33f,.52f),.33f,.05f,true),Wheel(root,new(0,.33f,-.92f),.33f,.05f,true)];
            man=Pengendara(root,Resident.All[30] with{Bottom=Lower.Shorts,Dye="7d2b24"},Busana.Caping,-.60f,.92f);
            tamu=Pengendara(root,Resident.All[new[]{18,29,26}[id%3]],Busana.Biasa,.36f,.65f);
        }else{
            string dye=Pilih(["#1e6a8c","#b63324","#2d7a49","#d59a24"],id,522);
            wood.Plank(0,.66f,.15f,.74f,.52f,1.25f,dye);wood.Plank(0,.95f,.15f,.82f,.05f,1.36f,"#8a6238");
            foreach(int s in new[]{-1,1})foreach(float z in new[]{-.42f,.72f})wood.Plank(s*.35f,1.36f,z,.045f,.80f,.045f,"#6d4b2c");
            foreach(int s in new[]{-1,1}){
                body.Shape.FlatQuad(new(s*.33f,.98f,-.38f),new(s*.33f,.98f,.68f),new(s*.33f,1.42f,.68f),new(s*.33f,1.42f,-.38f),new("#5f7a80"));
                iron.Beam(new(s*.30f,.92f,-.45f),new(s*.30f,1.0f,-1.0f),.022f,"#7a5531",5);
            }
            for(int i=0;i<6;i++){float z=-.62f+.26f*i;cloth.Shape.FlatQuad(new(-.56f,1.70f,z),new(.56f,1.70f,z),new(.56f,1.72f,z+.26f),new(-.56f,1.72f,z+.26f),new(i%2==0?"#c43227":"#e0d6be"));
                foreach(int s in new[]{-1,1})cloth.Shape.FlatQuad(new(s*.56f,1.70f,z),new(s*.56f,1.70f,z+.26f),new(s*.58f,1.54f,z+.26f),new(s*.58f,1.54f,z),new(i%2==0?"#c43227":"#e0d6be"));}
            for(int i=0;i<4;i++)Spin(body,new(-.20f+.13f*i,.98f,.42f),i%2==0?"#d6a94c":"#b4452c",(.05f,0),(.055f,.15f),(.03f,.19f),(0,.19f));
            Spin(iron,new(0,.98f,-.08f),"#a7a59d",(.20f,0),(.22f,.24f),(.23f,.25f),(.05f,.31f),(0,.33f));
            string kind=Pilih(["BAKSO","MIE AYAM","GORENGAN","ES CENDOL","SIOMAY"],id,523);
            foreach(int s in new[]{-1,1}){var plate=Group("Merek",new(s*.378f,.67f,.15f),root);plate.Rotation=new(0,s*PI/2,0);Sign(plate,kind,Vector3.Zero,.20f);}
            wheels=[Wheel(root,new(-.42f,.34f,.10f),.34f,.06f,true),Wheel(root,new(.42f,.34f,.10f),.34f,.06f,true)];
            man=Figure.Create(Resident.All[new[]{30,17,14}[id%3]],Kit.Everyday,Condition.Well,id%2==0?Busana.Kuli:Busana.Caping);
            man.CollisionLayer=man.CollisionMask=0;root.AddChild(man);man.Position=new(0,0,-1.32f);
            KumuhAsap(root,new(0,1.32f,-.08f),id);
        }
        BodyOf(root,(body,"#7b7a72",FinishKind.Paint,.4f),(wood,"#8b6741",FinishKind.Wood,.4f),(iron,"#77736b",FinishKind.Iron,.5f),(cloth,"#b0a48d",FinishKind.Fabric,.4f));
        return becak?new Kendaraan(jenis,root,wheels,[man,tamu!],3.0f,1.9f,.33f){Engkol=engkol,Setengah=.62f,Moncong=.45f,Zf=.52f,Zr=-.92f,
                Pegang=[new(-.36f,1.035f,-.03f),new(.36f,1.035f,-.03f)],Pijakan=[new(-.13f,.17f,0),new(.13f,.17f,0)],Sadel=[new(0,.925f,-.62f),new(0,.65f,.34f)]}
            :new Kendaraan(jenis,root,wheels,[man],2.0f,.82f,.33f){Setengah=.42f,Moncong=.36f,Zf=.50f,Zr=-1.10f,Pegang=[new(-.30f,1.02f,-.97f),new(.30f,1.02f,-.97f)],Sadel=[new(0,0,-1.36f)]};
    }
    private Kendaraan Mobil(Roda jenis,int id){
        var root=Group(jenis.ToString()+id,Vector3.Zero);var body=new Joinery();var glass=new Joinery();var dark=new Joinery();var trim=new Joinery();
        string dye=jenis==Roda.Angkot?(id%2==0?"#2f7fb8":"#b3261d"):jenis==Roda.Pikap?"#2a2f36":Pilih(["#b9b8b2","#1f2124","#7a1d1d","#8f8d84"],id,531);
        var c=new Color(dye);float hw=.78f,kursi=0,engsel=0;
        // Open-window cabin: roof, pillars, dark lining, seat backs and a wheel.
        void Kabin(float z0,float z1,float kaca){
            Badan(body,c,(z0,hw*.95f,1.69f,1.79f),(z1,hw*.92f,1.69f,1.77f));kursi=z0+.30f;engsel=Min(z1+.04f,z0+.92f);
            foreach(int s in new[]{-1,1}){body.Beam(new(s*hw*.92f,1.72f,z1),new(s*hw*.93f,1.04f,kaca),.030f,dye,5);body.Beam(new(s*hw*.95f,1.04f,z0+.03f),new(s*hw*.95f,1.72f,z0+.03f),.032f,dye,5);
                dark.Plank(s*.36f,.92f,z0+.10f,.44f,.62f,.09f,"#2d2a27");dark.Plank(s*.36f,1.30f,z0+.10f,.24f,.17f,.07f,"#26231f");}
            dark.Shape.FlatQuad(new(-hw*.95f,1.045f,z0+.02f),new(hw*.95f,1.045f,z0+.02f),new(hw*.95f,1.045f,z1+.05f),new(-hw*.95f,1.045f,z1+.05f),new("#191715"));
            dark.Plank(0,1.10f,Mathf.Lerp(z1,kaca,.45f),hw*1.7f,.09f,.20f,"#1d1c1b");
        }
        if(jenis==Roda.Pikap){
            Badan(body,c,(.28f,hw,.36f,1.04f),(1.10f,hw*.98f,.36f,1.04f),(1.52f,hw*.97f,.36f,1.06f),(1.86f,hw*.9f,.38f,.94f));
            Badan(body,c,(.28f,hw*.96f,1.02f,1.76f),(.36f,hw*.96f,1.02f,1.78f));Kabin(.36f,1.06f,1.48f);
            foreach(int s in new[]{-1,1})body.Plank(s*hw,.90f,-.82f,.05f,.36f,2.16f,dye);
            body.Plank(0,.90f,-1.90f,hw*2,.36f,.05f,dye);dark.Plank(0,.70f,-.82f,hw*2,.08f,2.16f,"#2a2826");
            for(int i=0;i<9;i++){float x=-.48f+.48f*(i%3),z=-1.55f+.55f*(i/3);trim.Plank(x,.98f+.10f*(i%2),z,.44f,.44f,.50f,Pilih(["#a98452","#c7b995","#35659a","#8b5a36","#d5cfbd"],id*9+i,532));}
        }else if(jenis==Roda.Angkot){
            Badan(body,c,(-1.72f,hw,.34f,1.66f),(-1.60f,hw,.34f,1.80f),(.14f,hw,.34f,1.80f));
            Badan(body,c,(.14f,hw,.34f,1.06f),(1.05f,hw,.34f,1.06f),(1.46f,hw*.97f,.34f,1.10f),(1.74f,hw*.92f,.36f,.98f));Kabin(.14f,1.02f,1.43f);
            Badan(body,c.Lightened(.25f),(-1.60f,.60f,1.78f,1.83f),(.85f,.60f,1.78f,1.83f));
        }else Badan(body,c,(-1.98f,hw*.94f,.36f,1.02f),(-1.86f,hw,.34f,1.62f),(-1.2f,hw,.34f,1.70f),(-.52f,hw,.34f,1.70f));
        if(jenis==Roda.Minibus){Badan(body,c,(-.52f,hw,.34f,1.03f),(.38f,hw,.34f,1.03f),(1.02f,hw,.34f,1.05f),(1.78f,hw*.95f,.34f,.93f),(1.98f,hw*.86f,.38f,.76f));Kabin(-.52f,.42f,1.0f);}
        float zf=jenis==Roda.Pikap?.62f:jenis==Roda.Angkot?-1.45f:-1.72f,zr=jenis==Roda.Pikap?1.15f:jenis==Roda.Angkot?1.02f:.42f,top=jenis==Roda.Minibus?1.54f:1.62f;
        zr=jenis==Roda.Angkot?.12f:-.54f;int panes=jenis==Roda.Pikap?0:2;
        foreach(int s in new[]{-1,1}){
            for(int i=0;i<panes;i++){
                float a=Mathf.Lerp(zf,zr,i/(float)panes)+.04f,b=Mathf.Lerp(zf,zr,(i+1f)/panes)-.04f;
                bool door=jenis==Roda.Angkot && s==1 && i==1;
                if(door)dark.Shape.FlatQuad(new(s*(hw+.008f),.44f,a),new(s*(hw+.008f),.44f,b),new(s*(hw+.008f),top,b),new(s*(hw+.008f),top,a),new("#0f0e0d"));
                else glass.Shape.FlatQuad(new(s*(hw+.008f),1.08f,a),new(s*(hw+.008f),1.08f,b),new(s*(hw+.008f),top,b-(i==panes-1?.12f:0)),new(s*(hw+.008f),top,a),new("#1c262a"));
            }
            trim.Plank(s*.60f,.72f,jenis==Roda.Pikap?1.87f:jenis==Roda.Angkot?1.76f:1.96f,.26f,.13f,.03f,"#e8e0c0");
            trim.Plank(s*.66f,.80f,jenis==Roda.Pikap?-1.94f:jenis==Roda.Angkot?-1.735f:-1.99f,.14f,.22f,.03f,"#9c1c16");
            dark.Plank(s*(hw+.10f),1.12f,jenis==Roda.Minibus?.82f:1.22f,.16f,.11f,.05f,"#1c1c1c");
        }
        // Sloped screens lie just outside the body cross-section.
        if(jenis!=Roda.Pikap&&jenis!=Roda.Angkot)Screen(-1.965f,1.08f,-1.885f,1.56f);else if(jenis==Roda.Angkot)Screen(-1.735f,1.10f,-1.68f,1.62f);
        void Screen(float z0,float y0,float z1,float y1)=>glass.Shape.FlatQuad(new(-hw*.86f,y0,z0),new(hw*.86f,y0,z0),new(hw*.80f,y1,z1),new(-hw*.80f,y1,z1),new("#202b30"));
        float nose=jenis==Roda.Pikap?1.87f:jenis==Roda.Angkot?1.75f:1.97f,tail=jenis==Roda.Pikap?-1.94f:jenis==Roda.Angkot?-1.74f:-1.99f;
        foreach(float z in new[]{nose,tail}){dark.Plank(0,.45f,z,hw*1.9f,.17f,.10f,"#242424");trim.Plank(0,.52f,z+Mathf.Sign(z)*.06f,.42f,.12f,.012f,jenis==Roda.Angkot?"#d9b22c":"#d9d6c8");}
        BodyOf(root,(body,dye,FinishKind.Paint,.35f),(glass,"#1f2a2e",FinishKind.Glass,.2f),(dark,"#1c1c1c",FinishKind.Rubber,.4f),(trim,"#c0b9a6",FinishKind.Paint,.3f));
        if(jenis==Roda.Angkot){var route=Group("Trayek",new(0,1.90f,1.0f),root);Sign(route,"KALI ANYAR – PASAR",Vector3.Zero,.13f);}
        float wz=jenis==Roda.Minibus?1.30f:1.22f;
        // Right-hand drive: wheel, driver's door on its hinge, front wheels on pivots.
        var kemudi=Group("Kemudi",new(-.36f,1.13f,kursi+.40f),root);kemudi.RotationDegrees=new(-28,0,0);var ring=new Joinery();
        for(int i=0;i<16;i++)ring.Beam(new(.17f*Cos(i*Tau/16),.17f*Sin(i*Tau/16),0),new(.17f*Cos((i+1)*Tau/16),.17f*Sin((i+1)*Tau/16),0),.013f,"#171615",5);
        ring.Beam(new(-.17f,0,0),new(.17f,0,0),.011f,"#171615",4);ring.Beam(new(0,0,0),new(0,-.12f,.16f),.018f,"#22201e",5);BodyOf(kemudi,(ring,"#171615",FinishKind.Rubber,.3f));
        var pintu=Group("Pintu",new(-hw-.014f,0,engsel),root);var daun=new Joinery();float lebarPintu=Min(.80f,engsel-(kursi-.26f));
        daun.Plank(0,.72f,-lebarPintu*.5f,.026f,.62f,lebarPintu,dye);daun.Plank(-.02f,.86f,-lebarPintu+.10f,.02f,.03f,.12f,"#22211f");BodyOf(pintu,(daun,dye,FinishKind.Paint,.35f));
        var poros=new[]{Group("Poros",new(-hw+.06f,0,wz),root),Group("Poros",new(hw-.06f,0,wz),root)};
        var sopir=Pengendara(root,Resident.All[new[]{17,30,14,23}[id%4]],id%2==0?Busana.Biasa:Busana.Koko,kursi,.62f);
        var wheels=new[]{Wheel(poros[0],new(0,.30f,0),.30f,.19f,false),Wheel(poros[1],new(0,.30f,0),.30f,.19f,false),Wheel(root,new(-hw+.06f,.30f,-1.22f),.30f,.19f,false),Wheel(root,new(hw-.06f,.30f,-1.22f),.30f,.19f,false)};
        return new Kendaraan(jenis,root,wheels,[sopir],3.7f,3.4f+1.4f*Acak(id,533),.30f){Setengah=.80f,Moncong=.76f,Zf=wz,Zr=-1.22f,Kemudi=kemudi,Pintu=pintu,Poros=poros,Paket=jenis==Roda.Pikap?Paket(root,new(.20f,1.22f,-1.62f),0):null,
            Pegang=[new(-.15f,.06f,0),new(.15f,.06f,0)],Pijakan=[new(-.44f,.44f,kursi+.62f),new(-.26f,.44f,kursi+.62f)],Sadel=[new(-.36f,.66f,kursi)]};
    }

    private void KotaLaluLintas(){
        for(int i=0;i<(tier==Tier.Low?11:17);i++)trafik.Add(Motor(i%3==0?Roda.Ojol:i%3==1?Roda.Bebek:Roda.Matic,i));
        for(int i=0;i<5;i++)trafik.Add(Sepeda(i));
        for(int i=0;i<4;i++)trafik.Add(Dorongan(Roda.Gerobak,i));
        trafik.Add(Dorongan(Roda.Becak,1));trafik.Add(Dorongan(Roda.Becak,2));
        trafik.Add(Mobil(Roda.Angkot,0));trafik.Add(Mobil(Roda.Minibus,1));trafik.Add(Mobil(Roda.Pikap,2));trafik.Add(Mobil(Roda.Angkot,3));
        var worn=new Dictionary<Material,ShaderMaterial>();
        foreach(var v in trafik){
            v.Root.Visible=false;
            foreach(var m in v.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()){
                if(m.MaterialOverride is not ShaderMaterial old || old.Shader!=shader)continue;
                if(!worn.TryGetValue(old,out var own)){
                    own=(ShaderMaterial)old.Duplicate();own.SetShaderParameter("carried",true);own.SetShaderParameter("parallax",false);
                    worn.Add(old,own);
                }
                m.MaterialOverride=own;
            }
        }
    }
    // Part of --cek-kelurahan. Integrates one minute of traffic at five stops
    // against a standing player: wheels stay on a carriageway wide enough for
    // the body, and nothing drives through the person.
    private void KotaCekTrafik(){
        int moving=0;float closest=float.MaxValue,worst=float.MinValue,travelled=0;string siapa="";var kinds=new HashSet<Roda>();
        foreach(int stop in new[]{0,2,4,7,10}){
            Arrive(stop);
            for(int i=0;i<720;i++){
                KotaTrafik(1/12f);
                foreach(var v in trafik){
                    if(!v.Active)continue;
                    kinds.Add(v.Jenis);travelled+=v.Speed/12f;if(v.Speed>.3f)moving++;
                    var ahead=new Vector2(Sin(v.Heading),Cos(v.Heading));var gap=feet-v.At;
                    float l=Abs(gap.Dot(ahead))-(v.Need>3?1.95f:.90f),s=Abs(gap.Dot(ahead.Orthogonal()))-(v.Need>3?.80f:.34f);
                    closest=Min(closest,Max(l,s));
                    if(LebarRuas(v.From,v.To)<v.Need)throw new InvalidOperationException($"{v.Jenis} masuk jalan yang terlalu sempit");
                    if(i%24!=0)continue;
                    float off=float.MaxValue;
                    foreach(var (a,b,w) in KAV2StreetEdges(v.At))off=Min(off,Geometry2D.GetClosestPointToSegment(v.At,a,b).DistanceTo(v.At)-w*.5f);
                    if(off>worst){worst=off;siapa=$"{v.Jenis}/{v.Kini} S={v.S:F2} lebar={LebarRuas(v.From,v.To):F1} t={v.Distance:F1}/{junctions[v.From].Point.DistanceTo(junctions[v.To].Point):F1} putar={v.Putar:F1} lat={v.Tuju?.Lat:F2}";}
                }
            }
        }
        if(worst>.35f)throw new InvalidOperationException($"Kendaraan keluar badan jalan {worst:F2} m: {siapa}");
        if(closest<.05f)throw new InvalidOperationException($"Kendaraan menembus pemain {closest:F2} m");
        if(kinds.Count<7 || moving<4000)throw new InvalidOperationException($"Lalu lintas mati: jenis={kinds.Count} gerak={moving}");
        GD.Print($"KUMUH_TRAFIK unit={trafik.Count} jenis={kinds.Count} tempuh_m={travelled:F0} tepi_maks={worst:F2} jarak_pemain_min={closest:F2}");
    }
    private void KotaTrafikReset(){LlReset();KotaTrafik(0);}

    private float LebarRuas(int a,int b){
        var key=a<b?(a,b):(b,a);
        if(!kotaLebar.TryGetValue(key,out float width)){
            var p=junctions[a].Point;var q=junctions[b].Point;
            // Narrowest of three probes: a car must not enter a tapering lane.
            width=Min(KAV2RoadWidthAt(p.Lerp(q,.5f)),Min(KAV2RoadWidthAt(p.Lerp(q,.2f)),KAV2RoadWidthAt(p.Lerp(q,.8f))));
            if(Min(Abs(p.Y-KAFirstBridge),Abs(p.Y-KASecondBridge))<6 && p.X<Kali(p.Y)+4)width=Min(width,2.4f);
            kotaLebar[key]=width;
        }
        return width;
    }
}
