using Godot;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private const string V2Grout="#b6ada1",V2Steel="#8c9c9b",V2Ink="#3f4645",V2Green="#6f9e88",
        V2Milk="#e2ded0",V2Earth="#aa7f64";
    // Four real sidewalls and a recessed bottom; no opaque "water" lid.
    private static void V2Sink(KitRoom k,float x,float z,float bw,float bd,float rim,float depth,string glaze){
        float wall=Min(.035f,Min(bw,bd)*.113f);
        k.Box(x,rim-depth+wall*.5f,z,bw,wall,bd,glaze,KATile);
        k.Box(x,rim-depth+wall+.003f,z,bw-wall*2,.006f,bd-wall*2,"#729290",KATile);
        foreach(int n in new[]{-1,1}){
            k.Box(x+n*(bw-wall)*.5f,rim-depth*.5f,z,wall,depth,bd,glaze,KATile);
            k.Box(x,rim-depth*.5f,z+n*(bd-wall)*.5f,bw-2*wall,depth,wall,glaze,KATile);
        }
        float r=Min(bw,bd)*.078f,yy=rim-depth+wall+.006f;
        k.Rod(new(x,yy,z),new(x,yy+.006f,z),r,V2Ink,KAMetal);
    }
    private static void V2Tap(KitRoom k,float x,float z,float y,float spout,string valve){
        float r=Min(.014f,spout*.16f);
        k.Rod(new(x,y-.22f,z),new(x,y+.025f,z),r,V2Steel);
        k.Rod(new(x,y,z),new(x,y,z-spout),r*1.14f,V2Steel);
        k.Rod(new(x,y,z-spout),new(x,y-.046f,z-spout),r*1.16f,V2Steel);
        k.Rod(new(x-.047f,y+.045f,z),new(x+.047f,y+.045f,z),r*.74f,valve);
        k.Box(x,y+.03f,z,.025f,.032f,.027f,V2Steel,KAMetal);
    }

    private static void V2CookingLine(KitRoom k,float w,float d,bool low,uint seed,string wood,string dye){
        bool wide=w>=1.11f;
        float back=d*.438f,top=low?.515f:.835f,sw=w*.388f,sx=-w*.279f;
        // Standing or seated preparation line. Different plinth heights and
        // shapes make the kitchen identifiable from the entrance/cutaway.
        // Never place a whole counter under the hollow basin.
        float bz=.014f*d,bw=wide?w*.329f:w*.398f,bd=d*.72f,bx=w*.251f;
        float dep=Min(.185f,bd*.49f);
        k.Box(sx,top-.042f,bz,sw,.075f,d*.81f,low?V2Earth:V2Milk,low?FinishKind.Limewash:KATile);
        float workW=Min(.20f,w*.162f);
        k.Box(-w*.016f,top-.043f,bz,workW,.074f,d*.81f,wood);
        foreach(float x in new[]{-w*.448f,w*.448f})
            k.Box(x,(top-.065f)*.5f,bz,Min(.055f,w*.05f),top-.065f,d*.73f,wood);
        k.Box(0,.067f,bz,w*.94f,.061f,d*.78f,wood);
        // Rear rail and dish drainer have visible supporting steel brackets.
        k.Box(0,top+.06f,back,w*.96f,.21f,.036f,V2Green,KATile);
        V2Sink(k,bx,bz,bw,bd,top+.010f,dep,V2Milk);
        V2Tap(k,bx,back-.02f,top+.223f,Min(.18f,d*.283f),dye);

        float rr=Min(sw*.267f,d*.267f),hob=top+.034f;
        k.Box(sx,hob,bz,sw*.96f,.059f,d*.66f,"#536963",KAMetal);
        // Large concave wok with two side handles; clear working corner.
        Spin(k.Part(KAMetal),new(sx,hob+.031f,bz),V2Ink,
            (0,0),(rr*.35f,0),(rr*.69f,rr*.20f),(rr,rr*.54f),(rr*.94f,rr*.56f),(rr*.45f,rr*.12f),(0,rr*.057f));
        foreach(int s in new[]{-1,1}){
            float hh=hob+.030f+rr*.47f;
            k.Rod(new(sx+s*.92f*rr,hh,bz-.027f),new(sx+s*(rr*1.10f),hh+rr*.12f,bz),.008f,V2Steel);
            k.Rod(new(sx+s*(rr*1.10f),hh+rr*.12f,bz),new(sx+s*.92f*rr,hh,bz+.027f),.008f,V2Steel);
        }
        k.Box(sx,hob,bz-d*.344f,sw*.21f,.027f,.018f,V2Ink,KAMetal);
        // Gas cylinder and hose between bottle and underside of hob. Heavily
        // modulated minimum height for the low cooking bench.
        float gr=Min(.112f,Min(w*.118f,d*.247f)),gy=.101f,gx=sx*.89f,gh=low?.267f:.403f;
        Spin(k.Part(KAPaint),new(gx,gy,bz),V2Green,(0,0),(gr*.77f,0),(gr,gh*.19f),(gr,gh*.73f),
            (gr*.81f,gh*.88f),(gr*.39f,gh*.99f),(0,gh));
        k.Box(gx,gy+gh+.025f,bz,gr*.53f,.046f,gr*.49f,V2Steel,KAMetal);
        k.Rod(new(gx,gy+gh+.031f,bz),new(gx+gr*.61f,gy+gh+.033f,bz+.03f),.01f,"#76563d",KACloth);
        k.Rod(new(gx+gr*.61f,gy+gh+.033f,bz+.03f),new(sx+sw*.37f,top-.065f,bz+d*.13f),.01f,"#76563d",KACloth);
        // Stock lives on the opposite half under the sink, not in the path.
        k.Box(bx,.101f+(top-dep-.14f)*.31f,bz,bw*.68f,(top-dep-.14f)*.60f,bd*.59f,V2Earth,KACloth);
        float ry=low?1.245f:1.475f,rz=back-Min(.119f,d*.23f),md=Min(.182f,d*.35f);
        foreach(int i in new[]{-1,1}){
            k.Rod(new(bx+i*bw*.39f,top+.14f,back),new(bx+i*bw*.39f,ry+.035f,back),.012f,V2Steel);
            k.Rod(new(bx+i*bw*.39f,ry,back),new(bx+i*bw*.39f,ry,rz-md*.38f),.012f,V2Steel);
        }
        foreach(int i in new[]{-1,1})k.Rod(new(bx-bw*.45f,ry,rz+i*md*.36f),new(bx+bw*.45f,ry,rz+i*md*.36f),.012f,V2Steel);
        for(int i=0;i<4;i++){
            float x=bx+(i-1.5f)*bw*.165f,pr=Min(.092f,md*.60f);
            // Vertically racked plates with a visible rim; axis across the rack.
            var start=new Vector3(x,ry+pr*.82f,rz);
            k.Rod(start,start+new Vector3(.012f,.016f,0),pr,V2Milk,KATile);
            k.Rod(start+new Vector3(.005f,.015f,0),start+new Vector3(.015f,.021f,0),pr*.77f,i%2==0?V2Green:dye,KATile);
        }
        // A shallow standalone spice shelf with dowels; small countertop bay
        // still has a legible combined cooking + washing use at full scale.
        float sz=back-md*.47f,sy=low?1.40f:1.66f;
        k.Box(sx,sy,sz,sw*.99f,.037f,md,wood);
        foreach(int i in new[]{-1,1})k.Box(sx+i*sw*.37f,sy-.081f,back-.032f,.031f,.147f,.066f,wood);
        for(int j=0;j<(wide?4:3);j++){
            int count=wide?4:3;float x=sx+sw*((j+.5f)/count-.5f)*.88f;
            float r=Min(.04f,sw*.31f/count),hh=.087f+(j%2)*.045f;
            k.Rod(new(x,sy+.022f,sz),new(x,sy+.022f+hh,sz),r,j%2==0?V2Milk:KAReed,KATile);
            k.Rod(new(x,sy+.022f+hh,sz),new(x,sy+.037f+hh,sz),r*1.1f,KATint(seed,j),KAPaint);
        }
    }

    private static void V2WashTrough(KitRoom k,float w,float d,string wood,string dye){
        float wide=Min(w*.95f,1.03f),deep=Min(d*.83f,.54f),z=-d*.02f,top=.62f;
        // One-sided splashback for an actual wet work zone, completely
        // inside the already non-walkable Cuci footprint.
        foreach(int s in new[]{-1,1})k.Box(s*wide*.35f,.212f,z,wide*.12f,.42f,deep*.78f,V2Grout,FinishKind.Limewash);
        V2Sink(k,0,z,wide,deep,top,.218f,V2Green);
        float pz=d*.437f;
        k.Rod(new(0,.034f,pz),new(0,1.02f,pz),.019f,V2Milk,KAPaint);
        V2Tap(k,0,pz,1.01f,Min(.18f,d*.323f),dye);
        float sw=Min(w*.45f,.32f);
        k.Box(-w*.249f,1.29f,pz-deep*.12f,sw,.039f,deep*.21f,wood);
        k.Box(-w*.245f,1.33f,pz-deep*.12f,sw*.57f,.047f,deep*.132f,KAPaper,KATile);
        k.Box(0,.028f,z,wide,.036f,deep*.96f,V2Grout,KATile);
    }
}
