using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static int V2StallOrder(HousePlan p,Space b,int f)=>Array.IndexOf(
        p.Levels[f].Where(q=>q.Kind=="Lapak").OrderBy(q=>-(q.C-p.Home.Door).Dot(p.Home.Out)).
        ThenBy(q=>(q.C-p.Home.Door).Dot(p.Home.Out.Orthogonal())).ToArray(),b);

    private static readonly string[] V2Vendors=["sayur","ikan","beras","jamu","buah","kain","kemas"];
    private static void V2MarketBay(HousePlan p,Space b,int f,Node3D bay,KitRoom k){
        int n=(V2StallOrder(p,b,f)+(f==0?0:3))%V2Vendors.Length;
        string type=V2Vendors[n];
        bay.SetMeta("kav2_stall",type);
        float w=b.W-.105f,d=b.L-.11f,z=d*.04f;
        float h= n switch {0=>.585f,1=>.77f,2=>.255f,3=>.79f,4=>.63f,5=>.705f,_=>.72f};
        const string wood="#8c6c50",dark="#51473b",bamboo="#b49562",green="#566d50",metal="#9ca7a2",pale="#ddd1ad";
        uint seed=KABaySeed(p.Home,b,f);float top=h+.032f;
        // Crisp open sightline across the floor. Interior stalls do not need
        // a pitched corrugated shop roof inside an enclosed two-storey hall.
        float deck=d*.86f;
        foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1})
            k.Box(side*w*.44f,h*.48f,z+end*deck*.413f,.057f,h*.96f,.057f,dark);
        k.Box(0,h,z,w,.062f,deck,n==1?metal:wood,n==1?KAMetal:FinishKind.Wood);
        k.Box(0,h*.31f,z,w*.87f,.048f,deck*.747f,wood);
        if(n==0 || n==4){
            // Parallel low angled crates, not a row of jars. One holds leafy
            // greens, another squash/tomatoes; an empty corner is for weighing.
            int bins=w>1.6f?3:2;float bw=w*.90f/bins,bd=Min(deck*.79f,.52f);
            for(int i=0;i<bins;i++){
                float x=w*(-.447f+(i+.5f)*.89f/bins),cz=z-.036f;
                k.Box(x,top+.034f,cz,bw*.93f,.045f,bd,wood);
                foreach(int s in new[]{-1,1}){
                    k.Box(x+s*bw*.44f,top+.122f,cz,bw*.055f,.17f,bd,bamboo);
                    k.Box(x,top+(s>0?.16f:.086f),cz+s*bd*.46f,bw*.91f,s>0?.105f:.075f,.030f,bamboo);
                }
                float r=Min(Min(.061f,bd*.165f),bw*.129f);
                for(int row=0;row<2;row++)for(int col=0;col<3;col++){
                    float xx=x+(col-1)*bw*.235f,zz=cz+(row-.5f)*bd*.40f,y=top+.064f;
                    if(n==0 && i==0){
                        k.Rod(new(xx,y,zz),new(xx+.008f,y+.137f,zz+.026f),.014f,"#a5a877",KACloth);
                        for(int leaf=0;leaf<3;leaf++){
                            float a=leaf*Mathf.Tau/3+col*.5f;
                            k.Part(KACloth).Shape.Leaf(new(xx,y+.061f,zz),
                                new Vector3(xx+Cos(a)*r*1.7f,y+.205f,zz+Sin(a)*r*1.7f),
                                .024f,new Color(leaf%2==0?"#5b774d":"#7a985f"));
                        }
                    }else{
                        string c=n==4?(i%2==0?"#baa714":"#c98241"):(i%2==0?"#9472a2":"#b76546");
                        Spin(k.Part(KACloth),new(xx,y,zz),c,(r*.45f,0),(r,.037f),(r*.91f,r*1.16f),(r*.25f,r*1.45f),(0,r*1.48f));
                    }
                }
            }
        }else if(n==1){
            // Empty edge for hands, low drainage lip, metal tray, curved fish
            // profiles over four angular ice blocks. No fake whole counter roof.
            float tw=Min(w*.9f,1.62f),td=Min(deck*.77f,.56f),yy=top+.026f;
            k.Box(0,yy,z,tw,.042f,td,"#9db2b2",KAMetal);
            foreach(int s in new[]{-1,1}){
                k.Box(0,yy+.054f,z+s*td*.46f,tw,.088f,.024f,metal,KAMetal);
                k.Box(s*tw*.489f,yy+.054f,z,.026f,.085f,td,metal,KAMetal);
            }
            for(int i=0;i<4;i++)k.Box(tw*(-.32f+.211f*i),yy+.053f,z+(i%2==0?.1f:-.1f)*td,tw*.143f,.058f,td*.41f,"#c3d1ce",KATile);
            float fl=Min(tw*.255f,.38f);
            for(int i=0;i<3;i++){
                float x=tw*(i-1)*.256f,zf=z+td*(i%2==0?-.09f:.16f),fy=yy+.096f;
                k.Part(KAMetal).Shape.Tube([new(x-fl*.47f,fy,zf),new(x-fl*.32f,fy+.009f,zf),
                    new(x+fl*.07f,fy+.01f,zf),new(x+fl*.32f,fy,zf),new(x+fl*.47f,fy,zf)],
                    [.008f,.029f,.047f,.022f,.008f],new Color(i%2==0?"#667f82":"#87958e"),7,.018f);
                k.Box(x+fl*.415f,fy+.002f,zf,.061f,.015f,.082f,"#748b8b",KAMetal);
            }
        }else if(n==2){
            int count=w>1.55f?3:2;float radius=Min(Min(deck*.317f,w*.414f/count),.273f);
            for(int i=0;i<count;i++){
                float x=w*((i+.5f)/count-.5f)*.89f,j=.31f+(i%2)*.064f;
                Spin(k.Part(KACloth),new(x,top,z),i%2==0?pale:bamboo,
                   (0,0),(radius*.66f,0),(radius,.12f),(radius*.93f,j),(radius*1.02f,j+.036f),(radius*.83f,j+.049f),(radius*.83f,j-.043f));
                Spin(k.Part(KACloth),new(x,top+j-.048f,z),i==1?"#bc7950":"#e1d6ab",
                    (0,0),(radius*.84f,0),(radius*.67f,.046f),(0,.083f));
                if(i==0){k.Rod(new(x,top+j+.057f,z),new(x+.079f,top+j+.172f,z+.032f),.012f,wood);}
            }
        }else if(n==3){
            float bw=Min(w*.87f,1.27f);
            for(int i=0;i<4;i++){
                float x=bw*(i-1.5f)*.207f,r=Min(.061f,deck*.118f),tall=.24f+(i%3)*.05f;
                Spin(k.Part(KATile),new(x,top,z),i%2==0?"#aa7c45":"#85593e",(0,0),(r*.75f,0),(r,.026f),(r,tall*.69f),
                    (r*.48f,tall*.85f),(r*.43f,tall),(0,tall));
                k.Rod(new(x,top+tall,z),new(x,top+tall+.021f,z),r*.51f,green,KAMetal);
            }
            float z1=z-deck*.27f;foreach(float cx in new[]{-bw*.19f,bw*.18f})
                Spin(k.Part(KATile),new(cx,top,z1),pale,(0,0),(.055f,0),(.071f,.085f),(.06f,.085f),(.048f,.015f),(0,.015f));
        }else if(n==5){
            // Folded cloth bolts lie horizontally and leave a work ledge clear.
            for(int i=0;i<4;i++){
                float x=w*(-.27f+(i%2)*.53f),y=top+.075f+(i/2)*.139f,z1=z+.03f;
                k.Rod(new(x-w*.205f,y,z1),new(x+w*.205f,y,z1),.071f,KATint(seed,i),KACloth);
                k.Rod(new(x+w*.205f,y,z1),new(x+w*.213f,y,z1),.037f,bamboo);
            }
        }else{
            for(int i=0;i<3;i++){
                float x=w*(i-1)*.27f,ww=w*.22f,hh=.156f+(i%2)*.06f;
                k.Box(x,top+hh*.5f,z,ww,hh,deck*.49f,i==1?bamboo:pale,KACloth);
                k.Box(x,top+hh+.005f,z,ww*.133f,.009f,deck*.49f,wood,KACloth);
            }
        }
        // Shallow stack below the counter keeps working and storage levels distinct.
        float rr=Min(.115f,deck*.18f);
        k.Box(-w*.19f,h*.31f+.106f,z,w*.46f,.15f,deck*.51f,bamboo,KACloth);
        k.Rod(new(w*.276f,h*.31f+.026f,z),new(w*.276f,h*.31f+Min(.205f,h*.43f),z),rr,green,KAPaint);
    }
}
