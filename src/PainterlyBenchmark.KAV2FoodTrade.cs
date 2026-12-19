using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private static bool V2FoodShop(Persil h)=>h.People==0 && h.Families==0 && h.Use is 1 or 3 or 8 or 12;
    private static string? V2FoodKind(Persil h,Space b)=>!V2FoodShop(h)?null:(h.Use,b.Kind) switch{
        (1,"Usaha")=>"etalase-lauk",(3,"Usaha")=>"seduh-kopi",(8,"Usaha")=>"gerobak-mi",(12,"Usaha")=>"etalase-kue",
        (_,"Racik")=>"racik-masakan",(_,"Makan")=>"makan-pelanggan",(_,"CuciPiring")=>"cuci-piring",
        (_,"Pangan")=>"stok-pangan",_=>null
    };
    private delegate bool V2Place(string kind,float weight,params (int w,int d)[] sizes);
    private static void V2PlanFood(Persil h,int f,float area,V2Place put,Func<bool> wc){
        if(f==0){
            if(!put("Usaha",-1f,(10,6),(8,4),(6,4),(4,2),(2,2)))
                throw new InvalidOperationException("Food counter cannot be reached "+h.Key);
            // The food seller works at the prep line; the customer has a
            // separate waiting/seating edge in the larger eating houses.
            put("Racik",.90f,(8,4),(6,4),(4,2),(2,2));
            if(area>23 && h.Use!=12)put("Makan",-.51f,(8,4),(6,4),(4,2));
            if(area>31)wc();
            put("CuciPiring",.81f,(4,4),(4,2),(2,2));
        }else{
            string main=f==1 && h.Use is 3 or 8?"Makan":"Pangan";
            if(!put(main,.25f,(10,6),(8,4),(6,4),(4,2),(2,2)))throw new InvalidOperationException("Service floor cannot be used "+h.Key);
            put(main=="Makan"?"CuciPiring":"Racik",.65f,(6,4),(4,4),(4,2),(2,2));
            if(area>28)put("Pangan",.83f,(6,4),(4,2));
        }
    }
    private ShaderMaterial? v2CounterGlass;
    private Material V2CounterGlass(){
        if(v2CounterGlass!=null)return v2CounterGlass;
        var sh=GD.Load<Shader>("res://assets/window.gdshader");
        v2CounterGlass=new ShaderMaterial{Shader=sh};
        v2CounterGlass.SetShaderParameter("pigment",new Color("#b1c8b9"));
        v2CounterGlass.SetShaderParameter("stock",GD.Load<Texture2D>("res://assets/surfaces/Glass.webp"));
        return v2CounterGlass;
    }
    private static bool V2MakeFood(Persil h,Space b,int f,Node3D node,KitRoom k,string wood,string dye){
        string? kind=V2FoodKind(h,b);if(kind==null)return false;
        float w=b.W-.08f,d=b.L-.08f;uint seed=KABaySeed(h,b,f);
        switch(kind){
            case "etalase-lauk":case "etalase-kue":V2FoodCase(k,w,d,wood,seed,kind=="etalase-kue");break;
            case "seduh-kopi":V2Coffee(k,w,d,wood,dye);break;
            case "gerobak-mi":V2Noodles(k,w,d,wood,dye);break;
            case "racik-masakan":if(h.Use==8)V2Noodles(k,w,d,wood,dye);else V2PrepMeals(k,w,d,wood,h.Use,seed);break;
            case "makan-pelanggan":V2Dine(k,w,d,wood,dye);break;
            case "cuci-piring":V2DishStation(k,w,d,wood,dye);break;
            default:V2DryFood(k,w,d,wood,dye,seed);break;
        }
        node.SetMeta("kav2_piece",kind);
        node.SetMeta("ka_den_groups",kind switch{
            "etalase-lauk"=>"etalase kaca bening;baki lauk;sendok saji;stok piring",
            "etalase-kue"=>"rak kaca;daun pembungkus;kue kukus;penjepit",
            "seduh-kopi"=>"teko bercerat;saringan;rak cangkir;toples kopi",
            "gerobak-mi"=>"panci air;keranjang rebus;untaian mi;rak mangkuk",
            "racik-masakan"=>"meja racik;alat kukus atau panci;baki;rak kerja",
            "makan-pelanggan"=>"bangku pelanggan;meja;gelas;wadah sendok",
            "cuci-piring"=>"bak terbuka;keran;rak tiris;lap kerja",
            _=>"rak pangan kering;wadah bertutup;persediaan kertas"
        });return true;
    }
    // Open service side, real thin transparent display pane on the customer's
    // side. We do not use the opaque weathered 'glass' finish as a solid cube.
    private static void V2FoodCase(KitRoom k,float w,float d,string wood,uint seed,bool cakes){
        float sw=w*.94f,sd=d*.80f,top=.77f;
        V2ServiceTable(k,0,top,0,sw,sd,wood);
        float lx=-sw*.46f,rx=-lx,zf=-sd*.43f,zb=sd*.39f,y0=top+.024f,
            y1=cakes?1.24f:1.34f,offset=Min(.07f,d*.10f);
        var rail=k.Part(KAMetal);var pane=k.ClearPane.Shape;
        foreach(float x in new[]{lx,rx}){
            rail.Beam(new(x,y0,zf),new(x,y1,zf+offset),.009f,V2Steel,5);
            rail.Beam(new(x,y0,zb),new(x,y1,zb),.011f,"#8a968b",5);
            rail.Beam(new(x,y1,zf+offset),new(x,y1,zb),.011f,"#87988d",5);
            pane.FlatQuad(new(x,y0,zf),new(x,y0,zb),new(x,y1,zb),new(x,y1,zf+offset),Colors.White);
        }
        rail.Beam(new(lx,y1,zf+offset),new(rx,y1,zf+offset),.012f,V2Steel,5);
        rail.Beam(new(lx,y1,zb),new(rx,y1,zb),.010f,V2Steel,5);
        pane.FlatQuad(new(lx,y0,zf),new(rx,y0,zf),new(rx,y1,zf+offset),new(lx,y1,zf+offset),Colors.White);
        pane.FlatQuad(new(lx,y1,zf+offset),new(rx,y1,zf+offset),new(rx,y1,zb),new(lx,y1,zb),Colors.White);
        int n=sw>1.28f?4:sw>.81f?3:sw>.46f?2:1;float slot=sw*.87f/n,td=sd*.62f;
        for(int i=0;i<n;i++){
            float x=sw*.87f*((i+.5f)/n-.5f);string tint=i%2==0?"#a09a70":"#9f7964";
            V2ServingTray(k,x,y0+.008f,0,slot*.90f,td,cakes?"#66846b":"#aeb9ab");
            if(cakes){
                // Rounded little steamed cakes on leaf portions, not an
                // identical cuboid assortment in every commercial window.
                for(int j=0;j<2;j++)for(int q=0;q<2;q++){
                    float xx=x+slot*(j-.5f)*.36f,zz=td*(q-.5f)*.41f,rr=Min(slot*.138f,td*.145f);
                    k.Box(xx,y0+.036f,zz,rr*2.17f,.004f,rr*2.04f,"#72835a",KACloth);
                    Spin(k.Part(KAPaint),new(xx,y0+.039f,zz),i%2==0?"#c4b888":"#b8a079",
                      (0,0),(rr*.79f,0),(rr,.03f),(rr*.93f,.045f),(rr*.60f,.053f),(0,.055f));
                }
            }else{
                int portions=slot>.26f?4:2;
                for(int j=0;j<portions;j++){
                    float xx=x+slot*((j%2)-.5f)*.32f,zz=td*((j/2)-.5f)*.32f,rr=Min(.059f,Min(slot*.145f,td*.16f));
                    var c=new Vector3(xx,y0+.034f,zz);
                    Spin(k.Part(KAPaint),c,tint,(0,0),(rr*.71f,0),(rr,.012f),(rr*.77f,.029f),(rr*.31f,.038f),(0,.039f));
                }
            }
        }
        var t=new Vector3(rx-sw*.098f,y0+.067f,sd*.04f);
        rail.Beam(t,t+new Vector3(-sw*.06f,.11f,.069f),.006f,V2Steel,5);
        if(cakes)rail.Beam(t+new Vector3(-.021f,0,-.019f),t+new Vector3(-sw*.06f,.11f,.069f),.006f,V2Steel,5);
        k.Box(0,.16f,0,sw*.84f,.031f,sd*.73f,wood);
        float pr=Min(.104f,Min(sw*.158f,sd*.237f));
        for(int j=0;j<4;j++)Spin(k.Part(KATile),new(sw*.2f,.181f+j*.018f,0),"#d9d2b9",
            (0,0),(pr*.45f,0),(pr,.016f),(pr*.98f,.019f),(0,.01f));
    }
    private static void V2ServingTray(KitRoom k,float x,float y,float z,float w,float d,string color){
        float lip=.027f,t=Min(.012f,Min(w,d)*.08f);
        k.Box(x,y,z,w,.014f,d,color,KAMetal);
        foreach(int side in new[]{-1,1}){
            k.Box(x+side*(w-t)*.5f,y+lip*.5f,z,t,lip,d,color,KAMetal);
            k.Box(x,y+lip*.5f,z+side*(d-t)*.5f,w-t*2,lip,t,color,KAMetal);
        }
    }
    private static void V2Pot(KitRoom k,float x,float y,float z,float r,float height,string coat,bool lid){
        var metal=k.Part(KAMetal);
        Spin(metal,new(x,y,z),coat,(0,0),(r*.81f,0),(r,.024f),(r,height),(r*.94f,height+.004f),
            (r*.88f,height*.18f),(0,height*.12f));
        foreach(int s in new[]{-1,1})metal.Beam(new(x+s*r*.91f,y+height*.7f,z),new(x+s*r*1.21f,y+height*.73f,z),.008f,V2Ink,5);
        if(!lid)return;
        Spin(metal,new(x,y+height,z),"#a6b1a4",(0,.004f),(r*.99f,.004f),(r*.97f,.015f),(r*.44f,.044f),(0,.048f));
        k.Rod(new(x,y+height+.047f,z),new(x,y+height+.077f,z),Min(.026f,r*.2f),V2Ink,KAPaint);
    }
    private static void V2Coffee(KitRoom k,float w,float d,string wood,string dye){
        float sw=w*.93f,sd=d*.78f,top=.79f;
        V2ServiceTable(k,0,top,0,sw,sd,wood);
        float r=Min(.087f,Min(sw*.153f,sd*.238f)),y=top+.023f,x=-sw*.216f,z=sd*.026f;
        Spin(k.Part(KAMetal),new(x,y,z),"#788c81",(0,0),(r*.83f,0),(r,r*.79f),(r*.82f,r*1.52f),(r*.57f,r*1.73f),(0,r*1.78f));
        // Long taper and arch attach both ends to the kettle.
        k.Rod(new(x+r*.67f,y+r*.62f,z),new(x+r*1.35f,y+r*1.12f,z),r*.16f,V2Steel);
        k.Rod(new(x+r*1.35f,y+r*1.12f,z),new(x+r*1.39f,y+r*1.46f,z),r*.093f,V2Steel);
        Vector3 P(int i){float a=i*Mathf.Pi/10;return new(x+r*.64f*Cos(a),y+r*1.59f+r*1.14f*Sin(a),z);}
        for(int i=0;i<10;i++)k.Rod(P(i),P(i+1),.009f,V2Ink,KAPaint);
        V2Cup(k,sw*.185f,y,-sd*.12f,Min(.041f,Min(sw*.077f,sd*.13f)),dye);
        float br=Min(.063f,Min(sw*.105f,sd*.17f));
        Spin(k.Part(KATile),new(sw*.30f,y,sd*.20f),"#97816a",(0,0),(br,0),(br,br*1.8f),(br*.84f,br*1.88f),(0,br*1.88f));
        k.Box(-sw*.11f,.18f,sd*.08f,sw*.44f,.024f,sd*.59f,wood);
    }
    private static void V2Noodles(KitRoom k,float w,float d,string wood,string dye){
        float sw=w*.94f,sd=d*.81f,top=.79f;
        V2ServiceTable(k,0,top,0,sw,sd,wood);
        float r=Min(.17f,Min(sw*.205f,sd*.34f)),cx=-sw*.18f,cy=top+.024f,hh=Min(.215f,r*1.46f);
        V2Pot(k,cx,cy,0,r,hh,"#9fa99c",false);
        float bx=cx+r*.17f,by=cy+hh,rr=r*.56f;
        Spin(k.Part(KAMetal),new(bx,by-.045f,0),"#b2b9a7",(0,0),(rr*.67f,.006f),(rr,.046f),(rr*.88f,.048f),(0,.010f));
        k.Rod(new(bx,by+.010f,-rr*.87f),new(bx,by+.13f,-sd*.396f),.011f,wood,FinishKind.Wood);
        for(int j=0;j<4;j++){float x=bx+rr*((j-1.5f)*.29f);k.Rod(new(x,by-.002f,rr*.32f),new(x+rr*.112f,by+.014f,-rr*.26f),.004f,"#c7b77e",KACloth);}
        float bowl=Min(.101f,Min(sw*.139f,sd*.24f));
        for(int j=0;j<3;j++)Spin(k.Part(KATile),new(sw*.267f,cy+.024f*j,sd*.09f),j==2?dye:"#c5cabb",
            (0,0),(bowl*.38f,0),(bowl*.72f,.035f),(bowl,.064f),(bowl*.94f,.069f),(bowl*.45f,.017f),(0,.012f));
    }
    private static void V2PrepMeals(KitRoom k,float w,float d,string wood,int use,uint seed){
        float sw=w*.94f,sd=d*.8f,top=.78f,y=top+.022f;V2ServiceTable(k,0,top,0,sw,sd,wood);
        float r=Min(.137f,Min(sw*.185f,sd*.312f));
        V2Pot(k,-sw*.21f,y,0,r,Min(.21f,r*1.53f),use==12?"#b5a17c":"#9ea59b",true);
        k.Box(sw*.214f,y+.012f,0,sw*.36f,.017f,sd*.69f,wood);
        for(int i=0;i<3;i++){
            float len=Min(.145f,Min(sw*.173f,sd*.26f));float x=sw*.214f+(i-1)*sw*.064f;
            k.Rod(new(x,y+.029f,-len*.44f),new(x+len*.21f,y+.034f,len*.44f),.012f,
                use==12?"#93a17b":i==2?"#a68867":"#899676",KACloth);
        }
    }
    private static void V2Dine(KitRoom k,float w,float d,string wood,string dye){
        float sw=w*.91f,sd=Min(.53f,d*.52f),z=d*.19f,y=.687f;
        V2ServiceTable(k,0,y,z,sw,sd,wood);
        float sz=-d*.317f,seat=Min(.28f,d*.242f);
        k.Box(0,.407f,sz,sw*.86f,.046f,seat,wood);
        foreach(int t in new[]{-1,1})k.Box(t*sw*.35f,.195f,sz,Min(.048f,sw*.1f),.381f,seat*.84f,wood);
        float r=Min(.039f,Min(sw*.075f,sd*.19f));V2Cup(k,-sw*.15f,y+.024f,z,r,dye);
        if(sw>.73f)V2Cup(k,sw*.23f,y+.024f,z+sd*.06f,r,"#ccc8ad");
    }
    private static void V2DishStation(KitRoom k,float w,float d,string wood,string dye){
        V2WashTrough(k,w,d,wood,dye);
        float bar=w*.78f,z=d*.33f,y=1.50f;
        foreach(float x in new[]{-bar*.47f,bar*.47f})k.Rod(new(x,y-.08f,z+.018f),new(x,y,z-.033f),.009f,V2Steel);
        k.Rod(new(-bar*.5f,y,z-.03f),new(bar*.5f,y,z-.03f),.011f,V2Steel);
        V2OverRail(k,bar*.10f,y+.013f,z-.03f,bar*.54f,.29f,"#bab59a",dye);
    }
    private static void V2DryFood(KitRoom k,float w,float d,string wood,string dye,uint seed){
        float sw=w*.92f,sd=d*.76f;
        foreach(int s in new[]{-1,1})k.Box(s*sw*.464f,.76f,0,.036f,1.52f,sd,wood);
        foreach(float y in new[]{.17f,.71f,1.26f})k.Box(0,y,0,sw,.037f,sd,wood);
        float r=Min(.104f,Min(sw*.154f,sd*.339f));
        for(int i=0;i<2;i++)for(int j=0;j<2;j++){
            float x=(j-.5f)*sw*.39f,y=(i==0?.19f:.73f);float hh=Min(.33f,r*2.75f);
            Spin(k.Part(KATile),new(x,y,0),i==0?"#b2b4a6":dye,(0,0),(r*.74f,0),(r*.96f,.029f),(r,hh),(r*.95f,hh+.014f),(0,hh+.014f));
        }
    }

    private V2ProofRoom[] V2FoodViews(){
        var picked=new System.Collections.Generic.List<V2ProofRoom>();
        foreach(var (use,label) in new[]{(1,"warteg"),(3,"kopi"),(8,"mi"),(12,"kue")}){
            var h=parcels.Where(h=>h.Use==use&&V2FoodShop(h)&&h.Floors==2&&h.Width>=3.42f).
                OrderBy(x=>x.Key).First(x=>FitPersil(x).Levels[0].Any(b=>b.Kind=="Usaha"&&b.W>=1.6f-.002f&&b.L>=.79f));
            var bb=FitPersil(h).Levels[0].First(b=>b.Kind=="Usaha");
            picked.Add(new(h.Key,"Usaha",V2FoodKind(h,bb)!,"v2-kuliner-"+label+"-dekat"));
        }
        return picked.ToArray();
    }
}
