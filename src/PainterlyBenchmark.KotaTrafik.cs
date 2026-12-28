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
    private sealed class Kendaraan(Roda jenis,Node3D root,Node3D[] wheels,Figure[] crew,float need,float pace,float radius){
        public readonly Roda Jenis=jenis;public readonly Node3D Root=root;public readonly Node3D[] Wheels=wheels;
        public readonly Figure[] Crew=crew;public readonly float Need=need,Pace=pace,Radius=radius;
        public int From,To;public float Distance,Speed,Heading,Macet;public Vector2 At;public bool Active;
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
        string dye=jenis==Roda.Ojol?"#1f2023":Pilih(["#a8201c","#1d3f86","#22242a","#c9c6bd","#7d1f49","#d1601d"],id,501);
        var paint=new Color(dye);
        bool matic=jenis!=Roda.Bebek;
        // Leg shield, spine (or footboard) and tail: the step-through outline.
        Badan(body,paint,(-.86f,.05f,.70f,.80f),(-.55f,.13f,.52f,.76f),(-.12f,.12f,.40f,.70f),(.08f,.09f,matic?.24f:.40f,matic?.34f:.58f),(.34f,.13f,.30f,matic?.42f:.66f),(.46f,.15f,.46f,.98f),(.55f,.07f,.62f,1.02f));
        dark.Plank(0,.80f,-.36f,.25f,.09f,.74f,"#141415");
        Badan(body,paint.Darkened(.18f),(.50f,.045f,.56f,.60f),(.66f,.055f,.60f,.65f),(.82f,.045f,.50f,.55f));
        body.Plank(0,1.02f,.50f,.26f,.13f,.15f,dye);dark.Plank(0,1.02f,.585f,.15f,.085f,.02f,"#e6dfbd");
        dark.Beam(new(-.34f,1.08f,.36f),new(.34f,1.08f,.36f),.019f,"#19191a",6);
        foreach(int s in new[]{-1,1}){
            metal.Beam(new(s*.065f,.30f,.66f),new(s*.045f,.92f,.45f),.022f,"#8d8b85",5);
            metal.Beam(new(s*.09f,.30f,-.58f),new(s*.10f,.68f,-.42f),.024f,"#6f6d67",5);
            metal.Beam(new(s*.30f,1.08f,.38f),new(s*.33f,1.27f,.44f),.008f,"#1b1b1c",3);
            dark.Plank(s*.33f,1.29f,.44f,.11f,.065f,.02f,"#54606a");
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
        var wheels=new[]{Wheel(root,new(0,.29f,.68f),.29f,.09f,!matic),Wheel(root,new(0,.29f,-.58f),.29f,.10f,!matic)};
        var crew=new List<Figure>();
        var rider=Resident.All[new[]{8,14,17,23,25,30,10,16}[id%8]] with{Dye=Pilih(["2b2c31","6b2a26","24406e","39512f","8a6a2c"],id,502)};
        crew.Add(Pengendara(root,rider,jenis==Roda.Ojol?Busana.Ojol:id%4==1?Busana.Jaket:Busana.Helm,-.14f,.86f));
        if(id%3!=2 && id%5!=2){
            var pass=Resident.All[new[]{6,18,29,26,20,13}[id%6]] with{Bottom=Lower.Jeans};
            crew.Add(Pengendara(root,pass,jenis==Roda.Ojol?Busana.Helm:Busana.Biasa,-.55f,.89f));
        }
        return new(jenis,root,wheels,crew.ToArray(),1.5f,3.0f+1.5f*Acak(id,503),.29f);
    }
    private Figure Pengendara(Node3D root,Resident who,Busana wear,float z,float seat){
        var f=Figure.Create(who,Kit.Everyday,Condition.Well,wear);f.CollisionLayer=f.CollisionMask=0;
        root.AddChild(f);f.Beraksi(Gerak.Berkendara,0);
        // Pose() lowers the pelvis to one shin above the floor.
        float pelvis=who.Height*((who.Age is >0 and <13?.475f:.509f)+.045f)*.5f;
        f.Position=new(0,seat-pelvis+.03f,z);
        return f;
    }
    private Kendaraan Sepeda(int id){
        var root=Group("Sepeda"+id,Vector3.Zero);var frame=new Joinery();var dark=new Joinery();var load=new Joinery();
        string dye=Pilih(["#1c5a3a","#8b2320","#25436f","#2a2a2a"],id,511);
        Vector3 back=new(0,.33f,-.52f),front=new(0,.33f,.54f),crank=new(0,.30f,-.06f),seat=new(0,.82f,-.22f),neck=new(0,.84f,.36f);
        foreach(var (a,b) in new[]{(back,crank),(back,seat+Vector3.Down*.1f),(crank,seat),(crank,neck),(seat+Vector3.Down*.15f,neck),(front,neck+Vector3.Up*.06f)})frame.Beam(a,b,.017f,dye,5);
        frame.Beam(new(-.27f,.97f,.27f),new(.27f,.97f,.27f),.012f,"#a8a69e",5);frame.Beam(neck,new(0,.97f,.31f),.014f,"#a8a69e",5);
        dark.Plank(0,.85f,-.24f,.16f,.06f,.25f,"#2a1d15");
        dark.Beam(crank+new Vector3(.11f,.14f,0),crank+new Vector3(.19f,.14f,0),.013f,"#1b1b1b",4);
        load.Plank(0,.72f,-.60f,.24f,.03f,.40f,"#6d665a");
        if(id%2==0)for(int s=-1;s<=1;s+=2){load.Plank(s*.23f,.55f,-.56f,.22f,.38f,.40f,"#9a7a4a");for(int i=0;i<5;i++)load.Beam(new(s*.23f+.05f*(i%2),.74f,-.70f+.07f*i),new(s*.23f,.82f+.04f*(i%3),-.70f+.07f*i),.045f,i%2==0?"#4d7f3b":"#c5842e",6);}
        BodyOf(root,(frame,dye,FinishKind.Iron,.4f),(dark,"#1d1917",FinishKind.Rubber,.4f),(load,"#8a724c",FinishKind.Wood,.4f));
        var wheels=new[]{Wheel(root,front,.33f,.04f,true),Wheel(root,back,.33f,.04f,true)};
        var who=Resident.All[new[]{12,21,10,31}[id%4]];
        return new(Roda.Sepeda,root,wheels,[Pengendara(root,who,id%4 is 0 or 3?Busana.Seragam:Busana.Caping,-.20f,.88f)],1.55f,2.0f+.7f*Acak(id,513),.33f);
    }
    private Kendaraan Dorongan(Roda jenis,int id){
        bool becak=jenis==Roda.Becak;
        var root=Group((becak?"Becak":"GerobakJalan")+id,Vector3.Zero);var body=new Joinery();var wood=new Joinery();var iron=new Joinery();var cloth=new Joinery();
        Node3D[] wheels;Figure man;
        if(becak){
            var dye=new Color(Pilih(["#1d5f8f","#a3271f","#1f7a4d"],id,521));
            Badan(body,dye,(.10f,.46f,.42f,.92f),(.42f,.50f,.36f,.62f),(.95f,.48f,.34f,.50f));
            for(int s=-1;s<=1;s+=2)body.Shape.FlatQuad(new(s*.50f,.42f,.12f),new(s*.50f,.42f,.92f),new(s*.50f,.72f,.80f),new(s*.50f,.98f,.12f),dye.Lightened(.12f));
            for(int i=0;i<6;i++){
                Vector3 H(float x,int k){float a=.15f+k*.34f;return new(x,.96f+.72f*Sin(a),.44f-.62f*Cos(a));}
                cloth.Shape.FlatQuad(H(-.5f,i),H(.5f,i),H(.5f,i+1),H(-.5f,i+1),dye.Darkened(.35f+.06f*(i%2)));
            }
            iron.Beam(new(0,.42f,.1f),new(0,.36f,-.92f),.024f,"#5a5854",5);iron.Beam(new(0,.40f,-.55f),new(0,.86f,-.62f),.021f,"#5a5854",5);
            iron.Plank(0,.89f,-.62f,.17f,.07f,.24f,"#231a15");iron.Beam(new(-.42f,1.02f,-.03f),new(.42f,1.02f,-.03f),.016f,"#a8a69e",5);
            wheels=[Wheel(root,new(-.58f,.33f,.52f),.33f,.05f,true),Wheel(root,new(.58f,.33f,.52f),.33f,.05f,true),Wheel(root,new(0,.33f,-.92f),.33f,.05f,true)];
            man=Pengendara(root,Resident.All[30] with{Bottom=Lower.Shorts,Dye="7d2b24"},Busana.Caping,-.60f,.92f);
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
        return new(jenis,root,wheels,[man],becak?3.0f:2.0f,becak?1.9f:.82f,.33f);
    }
    private Kendaraan Mobil(Roda jenis,int id){
        var root=Group(jenis.ToString()+id,Vector3.Zero);var body=new Joinery();var glass=new Joinery();var dark=new Joinery();var trim=new Joinery();
        string dye=jenis==Roda.Angkot?(id%2==0?"#2f7fb8":"#b3261d"):jenis==Roda.Pikap?"#2a2f36":Pilih(["#b9b8b2","#1f2124","#7a1d1d","#8f8d84"],id,531);
        var c=new Color(dye);float hw=.78f;
        if(jenis==Roda.Pikap){
            Badan(body,c,(.28f,hw,.36f,1.02f),(.60f,hw,.36f,1.74f),(1.10f,hw*.96f,.36f,1.78f),(1.52f,hw*.97f,.36f,1.08f),(1.86f,hw*.9f,.38f,.94f));
            foreach(int s in new[]{-1,1})body.Plank(s*hw,.90f,-.82f,.05f,.36f,2.16f,dye);
            body.Plank(0,.90f,-1.90f,hw*2,.36f,.05f,dye);dark.Plank(0,.70f,-.82f,hw*2,.08f,2.16f,"#2a2826");
            for(int i=0;i<9;i++){float x=-.48f+.48f*(i%3),z=-1.55f+.55f*(i/3);trim.Plank(x,.98f+.10f*(i%2),z,.44f,.44f,.50f,Pilih(["#a98452","#c7b995","#35659a","#8b5a36","#d5cfbd"],id*9+i,532));}
        }else if(jenis==Roda.Angkot){
            Badan(body,c,(-1.72f,hw,.34f,1.66f),(-1.60f,hw,.34f,1.80f),(1.05f,hw,.34f,1.80f),(1.46f,hw*.97f,.34f,1.12f),(1.74f,hw*.92f,.36f,.98f));
            Badan(body,c.Lightened(.25f),(-1.60f,.60f,1.78f,1.83f),(.85f,.60f,1.78f,1.83f));
        }else Badan(body,c,(-1.98f,hw*.94f,.36f,1.02f),(-1.86f,hw,.34f,1.62f),(-1.2f,hw,.34f,1.70f),(.38f,hw,.34f,1.68f),(1.02f,hw,.34f,1.05f),(1.78f,hw*.95f,.34f,.93f),(1.98f,hw*.86f,.38f,.76f));
        float zf=jenis==Roda.Pikap?.62f:jenis==Roda.Angkot?-1.45f:-1.72f,zr=jenis==Roda.Pikap?1.15f:jenis==Roda.Angkot?1.02f:.42f,top=jenis==Roda.Minibus?1.54f:1.62f;
        int panes=jenis==Roda.Pikap?1:3;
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
        void Screen(float z0,float y0,float z1,float y1)=>glass.Shape.FlatQuad(new(-hw*.86f,y0,z0),new(hw*.86f,y0,z0),new(hw*.80f,y1,z1),new(-hw*.80f,y1,z1),new("#202b30"));
        if(jenis==Roda.Pikap)Screen(1.50f,1.13f,1.135f,1.72f);else if(jenis==Roda.Angkot){Screen(1.45f,1.17f,1.085f,1.74f);Screen(-1.735f,1.10f,-1.68f,1.62f);}
        else{Screen(1.0f,1.10f,.425f,1.63f);Screen(-1.965f,1.08f,-1.885f,1.56f);}
        float nose=jenis==Roda.Pikap?1.87f:jenis==Roda.Angkot?1.75f:1.97f,tail=jenis==Roda.Pikap?-1.94f:jenis==Roda.Angkot?-1.74f:-1.99f;
        foreach(float z in new[]{nose,tail}){dark.Plank(0,.45f,z,hw*1.9f,.17f,.10f,"#242424");trim.Plank(0,.52f,z+Mathf.Sign(z)*.06f,.42f,.12f,.012f,jenis==Roda.Angkot?"#d9b22c":"#d9d6c8");}
        BodyOf(root,(body,dye,FinishKind.Paint,.35f),(glass,"#1f2a2e",FinishKind.Glass,.2f),(dark,"#1c1c1c",FinishKind.Rubber,.4f),(trim,"#c0b9a6",FinishKind.Paint,.3f));
        if(jenis==Roda.Angkot){var route=Group("Trayek",new(0,1.90f,1.0f),root);Sign(route,"KALI ANYAR – PASAR",Vector3.Zero,.13f);}
        float wz=jenis==Roda.Minibus?1.30f:1.22f;
        var wheels=new[]{Wheel(root,new(-hw+.06f,.30f,wz),.30f,.19f,false),Wheel(root,new(hw-.06f,.30f,wz),.30f,.19f,false),Wheel(root,new(-hw+.06f,.30f,-1.22f),.30f,.19f,false),Wheel(root,new(hw-.06f,.30f,-1.22f),.30f,.19f,false)};
        return new(jenis,root,wheels,[],3.7f,2.7f+.9f*Acak(id,533),.30f);
    }

    private void KotaLaluLintas(){
        for(int i=0;i<(tier==Tier.Low?9:14);i++)trafik.Add(Motor(i%3==0?Roda.Ojol:i%3==1?Roda.Bebek:Roda.Matic,i));
        for(int i=0;i<4;i++)trafik.Add(Sepeda(i));
        for(int i=0;i<3;i++)trafik.Add(Dorongan(Roda.Gerobak,i));
        trafik.Add(Dorongan(Roda.Becak,1));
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
        int moving=0;float closest=float.MaxValue,worst=float.MinValue,travelled=0;var kinds=new HashSet<Roda>();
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
                    worst=Max(worst,off);
                }
            }
        }
        if(worst>.35f)throw new InvalidOperationException($"Kendaraan keluar badan jalan {worst:F2} m");
        if(closest<.05f)throw new InvalidOperationException($"Kendaraan menembus pemain {closest:F2} m");
        if(kinds.Count<7 || moving<4000)throw new InvalidOperationException($"Lalu lintas mati: jenis={kinds.Count} gerak={moving}");
        GD.Print($"KUMUH_TRAFIK unit={trafik.Count} jenis={kinds.Count} tempuh_m={travelled:F0} tepi_maks={worst:F2} jarak_pemain_min={closest:F2}");
    }
    private void KotaTrafikReset(){foreach(var v in trafik){v.Active=false;v.Root.Visible=false;}KotaTrafik(0);}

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
    private bool Lepaskan(Kendaraan v){
        for(int attempt=0;attempt<26 && nearbyStreets.Count>0;attempt++){
            var (i,j)=nearbyStreets[rng.Next(nearbyStreets.Count)];
            if(LebarRuas(i,j)<v.Need)continue;
            if(rng.Next(2)==0)(i,j)=(j,i);
            var a=junctions[i].Point;var b=junctions[j].Point;float t=R(.1f,.9f);var p=a.Lerp(b,t);
            float d=p.DistanceTo(feet);
            if(d<(v.Need>3?6.5f:4f) || d>38)continue;
            if(trafik.Any(o=>o!=v && o.Active && o.At.DistanceSquaredTo(p)<20))continue;
            v.From=i;v.To=j;v.Distance=a.DistanceTo(b)*t;v.At=p;v.Speed=v.Pace*.6f;v.Heading=Atan2(b.X-a.X,b.Y-a.Y);v.Active=true;v.Root.Visible=true;
            return true;
        }
        return false;
    }
    private void KotaTrafik(float dt){
        foreach(var v in trafik){
            if(Indoors){v.Root.Visible=false;continue;}
            if(v.Active && v.At.DistanceTo(feet)>46){v.Active=false;v.Root.Visible=false;}
            if(!v.Active && !Lepaskan(v))continue;
            v.Root.Visible=true;
            var a=junctions[v.From].Point;var b=junctions[v.To].Point;
            var axis=a.DirectionTo(b);
            // Yield to whatever stands inside the braking corridor ahead.
            float look=1.3f+v.Speed*.9f+(v.Need>3?1.7f:.4f),half=v.Need>3?1.25f:.72f,want=v.Pace;
            bool Blocks(Vector2 q){var e=q-v.At;float f=e.Dot(axis);return f>.15f && f<look && Abs(e.Dot(axis.Orthogonal()))<half;}
            var near=feet-v.At;float bubble=v.Need>3?2.5f:1.15f;
            // A body swinging through a corner has no useful "ahead" yet.
            if(!DiAtas && (Blocks(feet) || near.Length()<bubble && near.Dot(axis)>-bubble*.6f))want=0;
            else if(trafik.Any(o=>o!=v && o.Active && Blocks(o.At) && o.At.DistanceSquaredTo(v.At)>.04f))want=.25f;
            else foreach(var n in neighbours)if(n.Actor.Visible && Blocks(new(n.Actor.Position.X,n.Actor.Position.Z))){want=Min(want,.55f);break;}
            foreach(var o in brgRintang)if(Blocks(o.Di)){want=0;break;}
            // Something heavy lies across the road: wait, then turn round.
            v.Macet=brgRintang.Count>0&&want<=0&&v.Speed<.05f?v.Macet+dt:0;
            if(v.Macet>3.5f){v.Macet=0;(v.From,v.To)=(v.To,v.From);v.Distance=a.DistanceTo(b)-v.Distance;(a,b)=(b,a);axis=-axis;}
            float remain=a.DistanceTo(b)-v.Distance;
            if(remain<3)want=Min(want,Max(.7f,v.Pace*.55f));
            v.Speed=Mathf.MoveToward(v.Speed,want,dt*(want<=0?14f:want<v.Speed?5.5f:1.5f));
            v.Distance+=v.Speed*dt;
            for(int hop=0;hop<4 && v.Distance>=a.DistanceTo(b);hop++){
                v.Distance-=a.DistanceTo(b);
                var open=junctions[v.To].Next.Where(n=>n!=v.From && LebarRuas(v.To,n)>=v.Need).ToArray();
                int next=open.Length>0?open[rng.Next(open.Length)]:v.From;
                v.From=v.To;v.To=next;a=b;b=junctions[next].Point;
            }
            axis=a.DirectionTo(b);
            float side=Min(LebarRuas(v.From,v.To)*.21f,1.25f);
            float ease=Min(1,Min(v.Distance,Max(0,a.DistanceTo(b)-v.Distance))/2.2f);
            // Indonesia keeps left.
            var target=a+axis*v.Distance-axis.Orthogonal()*side*ease;
            float old=v.Heading,wantYaw=Atan2(axis.X,axis.Y);
            v.At=dt==0?target:v.At.Lerp(target,Min(1,dt*6));
            v.Heading=dt==0?wantYaw:Mathf.LerpAngle(v.Heading,wantYaw,Min(1,dt*4.2f));
            float lean=v.Crew.Length>0 && v.Jenis<=Roda.Sepeda && dt>0?Mathf.Clamp(Mathf.AngleDifference(old,v.Heading)/dt*v.Speed*.05f,-.3f,.3f):0;
            // Broken surface: two incommensurate bumps, scaled by speed.
            float s=v.Distance+v.From*1.7f,jolt=(.010f*Sin(s*5.1f)+.007f*Sin(s*11.3f))*Min(1,v.Speed*.6f);
            v.Root.Position=GroundAt(v.At,.055f+Max(0,jolt));
            v.Root.Rotation=new(jolt*1.6f,v.Heading,-lean);
            foreach(var w in v.Wheels)w.RotateX(v.Speed*dt/v.Radius);
            foreach(var f in v.Crew){
                if(v.Jenis==Roda.Gerobak){if(v.Speed>.15f)f.Beraksi(Gerak.Dorong,idleTime*.8f+v.From);else f.Beraksi(Gerak.Ngobrol,idleTime);}
                else if(firstPerson?v.At.DistanceSquaredTo(feet)<900:true)f.Beraksi(Gerak.Berkendara,idleTime+v.Pace*7);
            }
        }
    }
}
