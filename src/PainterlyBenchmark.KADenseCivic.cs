using Godot;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Dress real reserved fixtures and wall faces rather than filling the gang,
    // stair landing, prayer carpet or clinical approach with fake obstructions.
    private void KADenseCivic(HousePlan plan,Space b,int floor,KitRoom k,Node3D baseNode,Node3D full)
    {
        if(floor!=0)return;
        float w=b.W-.04f,l=b.L-.04f;
        if(plan.Home.Use==13 && b.Kind=="Usaha")KADenseWarung(k,baseNode,w,l);
        else if(plan.Home.Use==19 && b.Kind=="Daftar")KADenseLoket(k,baseNode,w,l);
        else if(plan.Home.Use==19 && b.Kind=="Periksa")KADenseExam(k,b);
        else if(plan.Home.Use==16 && b.Kind=="Wudu"){
            KADenseWudu(k,b);
            var wall=LocalRoom(full,"Rak mukena dan sarung",b.C,b.D);
            KADenseDryMusala(new KitRoom(this,wall),wall,b);
        }
    }

    private static void KADenseCaption(Node3D root,string words,Vector3 at,float height,string ink)
    {
        root.AddChild(new Label3D{
            Text=words,Position=at,Rotation=new(0,PI,0),FontSize=48,
            PixelSize=height/48,Modulate=new Color(ink),OutlineSize=0
        });
    }

    private static void KADenseWarung(KitRoom k,Node3D node,float w,float l)
    {
        // Clip the shelves to the existing case footprint, above its sachet rail.
        // Tiny fallback stalls keep an unencumbered top and just one stock tray.
        const string teak="#794e36",creamy="#efd5a0",ink="#425354";
        const FinishKind paper=FinishKind.Paint,metal=FinishKind.Iron,glass=FinishKind.Glass;
        float z=l*.27f,d=l*.42f;
        int levels=w<.8f?1:2;
        for(int j=0;j<levels;j++){
            float h=1.974f+.306f*j;
            k.Box(0,h,z,w*.94f,.043f,d,teak);
            k.Box(0,h+.042f,z-d*.48f,w*.94f,.038f,.027f,"#b38353");
            k.Box(0,h+.079f,z+d*.48f,w*.89f,.101f,.025f,"#946545");
        }
        float top=1.974f+.306f*(levels-1);
        foreach(int s in new[]{-1,1})
            k.Box(s*w*.458f,(1.855f+top)*.5f,l*.41f,.041f,top-1.855f,.041f,teak);

        // Open carton of tea packs, glass candy jar and a lidded biscuit tin.
        float x=-w*.30f;
        k.Box(x,2.068f,z,w*.22f,.142f,d*.84f,"#ac8053",paper);
        k.Box(x,2.126f,z,w*.176f,.027f,d*.66f,"#604836",paper);
        for(int i=0;i<3;i++){
            float a=x+(i-1)*w*.052f;
            k.Box(a,2.170f,z-d*.05f,w*.041f,.112f,d*.51f,i==1?"#caa247":"#5b8454",paper);
        }
        float r=Min(w*.082f,d*.33f);
        k.Rod(new(0,1.996f,z),new(0,2.145f,z),r,"#aa7956",glass);
        k.Rod(new(0,2.145f,z),new(0,2.179f,z),r*1.07f,"#dfba64",metal);
        k.Rod(new(w*.29f,1.996f,z),new(w*.29f,2.154f,z),r,"#9c503b",metal);
        k.Rod(new(w*.29f,2.154f,z),new(w*.29f,2.176f,z),r*1.08f,creamy,metal);

        if(levels==2){
            // Dry food/upkeep stock: noodle cartons, cup sleeves, wrapping sheets,
            // plastic bag roll, and a tea canister. Products use original marks.
            for(int i=0;i<2;i++){
                float a=(i==0?-.335f:-.105f)*w;
                k.Box(a,2.398f,z,w*.197f,.188f,d*.82f,i==0?"#a77b53":"#c29365",paper);
                k.Box(a,2.404f,z-d*.424f,w*.111f,.051f,.012f,creamy,paper);
                k.Box(a,2.404f,z-d*.432f,w*.073f,.014f,.008f,ink,paper);
            }
            for(int j=0;j<2;j++)
                k.Box(w*.10f,2.331f+.037f*j,z,w*.152f,.028f,d*.67f,j==0?"#ad9272":creamy,paper);
            float s=Min(w*.055f,d*.24f);
            k.Rod(new(w*.24f,2.302f,z),new(w*.24f,2.498f,z),s,"#e1c39b",paper);
            foreach(float y in new[]{2.344f,2.390f,2.436f})
                k.Rod(new(w*.24f,y,z),new(w*.24f,y+.008f,z),s*1.04f,"#bc9d77",paper);
            k.Rod(new(w*.38f,2.302f,z),new(w*.38f,2.442f,z),s,"#577869",metal);
            k.Rod(new(w*.38f,2.443f,z),new(w*.38f,2.459f,z),s*1.07f,creamy,metal);
            k.Rod(new(w*.012f,2.34f,z+d*.16f),new(w*.157f,2.34f,z+d*.16f),
                Min(.028f,d*.14f),"#cbad7a",paper);
            k.Box(0,1.947f,z-d*.46f,w*.65f,.089f,.025f,ink,paper);
            KADenseCaption(node,"TEH  ·  BISKUIT",new(0,1.947f,z-d*.46f-.017f),Min(.054f,w*.052f),creamy);
        }
    }

    private static void KADenseLoket(KitRoom k,Node3D node,float w,float l)
    {
        const FinishKind metal=FinishKind.Iron,paint=FinishKind.Paint;
        const string blue="#417473",white="#e4e7d6",ink="#293e48",olive="#91a27c";
        // Sits on existing rear board; no floor legs or stanchions in the queue.
        float z=l*.326f,d=l*.214f;
        foreach(float y in new[]{1.99f,2.274f})k.Box(0,y,z,w*.97f,.035f,d,blue,metal);
        foreach(int sign in new[]{-1,1})k.Box(sign*w*.46f,2.133f,z,.036f,.29f,d,blue,metal);
        for(int i=0;i<4;i++){
            float x=(i-1.5f)*w*.195f,ht=.137f+.025f*(i%3);
            k.Box(x,2.008f+ht*.5f,z,w*.157f,ht,d*.83f,i==1?olive:i==2?"#ab8e70":white,paint);
            k.Box(x,2.031f+ht*.72f,z-d*.424f,w*.109f,.036f,.005f,blue,paint);
        }
        k.Box(w*.297f,2.383f,z,w*.28f,.191f,d*.8f,ink,metal);
        k.Box(w*.297f,2.384f,z-d*.425f,w*.22f,.122f,.008f,"#284c48",FinishKind.Glass);
        KADenseCaption(node,"A-04",new(w*.297f,2.384f,z-d*.428f-.010f),Min(.078f,w*.073f),"#bde5b9");
        k.Box(-w*.195f,2.378f,z,w*.57f,.145f,.041f,blue,paint);
        KADenseCaption(node,"PENDAFTARAN",new(-w*.195f,2.378f,z-.026f),Min(.073f,w*.065f),white);
        // Side of existing desk opposite the clipboard, not the centre or aisle.
        float a=w*.365f,r=Min(.045f,w*.064f),t=-l*.265f;
        k.Rod(new(a,.866f,t),new(a,1.008f,t),r,"#afc8ba",FinishKind.Glass);
        k.Rod(new(a,1.008f,t),new(a,1.065f,t),r*.32f,white,metal);
        k.Box(a,1.071f,t-.018f,r*.83f,.02f,.043f,blue,paint);
        float jx=w*.229f;
        k.Box(jx,.881f,l*.101f,w*.193f,.051f,l*.14f,blue,paint);
        k.Box(jx,.911f,l*.102f,w*.141f,.013f,l*.10f,white,paint);
        KADenseCaption(node,"AMBIL NOMOR",new(jx,.907f,l*.029f),Min(.027f,w*.034f),ink);
    }

    private static void KADenseExam(KitRoom k,Space b)
    {
        // Glass-front supplies on the actual reserved desk when it exists;
        // wrapped linen and a lidded tray on the actual lower couch shelf.
        float w=b.W-.19f,cz=b.L/2-.66f,cx=-w*.5f+1.04f;
        const FinishKind metal=FinishKind.Iron,linen=FinishKind.Fabric;
        k.Box(cx-.48f,.353f,cz,.42f,.092f,.32f,"#d9e5da",linen);
        k.Box(cx-.455f,.428f,cz,.36f,.057f,.27f,"#c2d8cc",linen);
        k.Box(cx+.19f,.355f,cz,.41f,.096f,.30f,"#587d7a",metal);
        k.Box(cx+.19f,.407f,cz,.427f,.018f,.316f,"#b7d0cc",metal);
        k.Box(cx+.52f,.356f,cz,.196f,.105f,.197f,"#d0b88e",FinishKind.Paint);
        if(w<=3.35f)return;
        float x=w/2-.5f;
        k.Box(x+.35f,.943f,cz+.207f,.152f,.219f,.153f,"#43776d",FinishKind.Glass);
        k.Box(x+.35f,1.066f,cz+.207f,.085f,.023f,.089f,"#bbd4bd",metal);
        k.Box(x-.375f,.858f,cz-.178f,.206f,.07f,.194f,"#c4bba5",FinishKind.Paint);
        k.Box(x-.375f,.899f,cz-.177f,.154f,.012f,.141f,"#ede8d5",linen);
    }

    private static void KADenseWudu(KitRoom k,Space b)
    {
        float w=b.W-.23f,z=b.L/2-.11f;
        const FinishKind metal=FinishKind.Iron,tile=FinishKind.Ceramic,paint=FinishKind.Paint;
        // Two places for feet by the two open taps. The third stays over the bak.
        for(int i=1;i<=2;i++){
            float x=w*(.242f-i*.29f),a=Min(.46f,w*.235f);
            k.Box(x,.020f,z-.48f,a,.007f,.32f,"#3c726f",tile);
            for(int j=0;j<4;j++)k.Box(x,.025f,z-.575f+.063f*j,a*.86f,.004f,.010f,"#769c8c",tile);
        }
        // Wash supply ledge above the bak: refill, soap bottle, bar tray and clip.
        // It is mounted into the wet wall, not on the path through the door.
        float bx=w*.242f,s=Min(.52f,w*.29f);
        k.Box(bx,1.495f,z-.076f,s,.038f,.148f,"#64898b",tile);
        k.Box(bx,1.53f,z-.141f,s,.050f,.018f,"#a1c0ad",tile);
        float rr=Min(.052f,s*.106f);
        k.Rod(new(bx-s*.269f,1.515f,z-.082f),new(bx-s*.269f,1.729f,z-.082f),rr,"#c99a5c",paint);
        k.Rod(new(bx,1.515f,z-.075f),new(bx,1.658f,z-.075f),rr,"#6d9b8c",paint);
        k.Box(bx,1.676f,z-.088f,.069f,.022f,.056f,"#c4d7c8",metal);
        k.Box(bx+s*.293f,1.533f,z-.084f,s*.26f,.032f,.096f,"#d8cfad",tile);
        k.Box(bx+s*.293f,1.555f,z-.084f,s*.173f,.012f,.065f,"#c1a65b",paint);
        k.Box(bx+s*.46f,1.395f,z-.021f,.024f,.067f,.041f,"#a8b6ac",metal);
    }

    private static void KADenseDryMusala(KitRoom k,Node3D wall,Space b)
    {
        float side=(b.W-b.Gap)*.5f,s=Min(.89f,side-.115f);
        if(s<.32f)return;
        // On the dry, prayer-facing side of the Wudu wall, outside the door swing:
        // storage is above head height, with folded clothing and a labelled rail.
        float x=(b.W+b.Gap)*.25f,z=-b.L*.5f-.097f;
        const FinishKind fabric=FinishKind.Fabric,paint=FinishKind.Paint;
        k.Box(x,2.178f,z,s,.044f,.23f,"#896446");
        foreach(int i in new[]{-1,1})
            k.Rod(new(x+i*s*.36f,2.056f,z+.093f),new(x+i*s*.36f,2.155f,z-.094f),.017f,"#566963");
        for(int bank=0;bank<2;bank++)for(int fold=0;fold<2+bank;fold++){
            float a=x+s*(bank==0?-.235f:.235f),y=2.221f+.044f*fold;
            k.Box(a,y,z,s*.39f,.041f,.172f,bank==0?(fold==0?"#dedacf":"#eee4cb"):
                (fold==0?"#7b8a63":fold==1?"#587d74":"#bb975f"),fabric);
            k.Box(a,y,z-.086f,s*.34f,.009f,.007f,bank==0?"#b3aa9a":"#eee1b9",fabric);
        }
        k.Box(x,2.14f,z-.10f,s*.77f,.058f,.02f,"#4b675b",paint);
        KADenseCaption(wall,"MUKENA · SARUNG",new(x,2.14f,z-.112f),Min(.039f,s*.062f),"#f2e7c7");
        k.Finish();
    }
}
