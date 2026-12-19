using Godot;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static void KADenseService(Persil h,Space b,KitRoom k,float w,float l,string dye,string wood)
    {
        bool cooking=b.Kind=="Dapur";
        const FinishKind metal=FinishKind.Iron,tile=FinishKind.Ceramic,paint=FinishKind.Paint,cloth=FinishKind.Fabric;
        const string steel="#93a9a6",glaze="#e2d9bb",ink="#373e3b",jade="#4b7e77",red="#b96441";
        float dw=Min(.04f,w*.07f), back=l*.5f, y=.85f;
        // Same allocated worktop footprint, but with a genuinely open lower bay.
        foreach(int s in new[]{-1,1}){
            k.Box(s*(w*.5f-dw),.405f,0,dw,.81f,l-.02f,wood);
            for(int i=0;i<2;i++)k.Box(s*(w*.5f-dw),.11f+i*.60f,0,dw*1.25f,.05f,l-.018f,ink);
        }
        k.Box(0,.13f,0,w-2*dw,.05f,l-.03f,wood);
        k.Box(0,.83f,0,w,.068f,l,"#c4b99f",tile);
        float basinx=-w*.235f;
        k.Box(basinx,y+.022f,0,w*.43f,.026f,l*.67f,ink,metal);
        k.Box(basinx,y+.042f,0,w*.36f,.014f,l*.56f,steel,metal);
        k.Rod(new(basinx,y+.04f,back*.83f),new(basinx,y+.31f,back*.83f),.018f,steel,metal);
        k.Rod(new(basinx,y+.31f,back*.83f),new(basinx,y+.31f,back*.15f),.018f,steel,metal);
        k.Rod(new(basinx,y+.31f,back*.15f),new(basinx,y+.23f,back*.15f),.014f,steel,metal);

        float rr=Min(.115f,Min(w*.11f,l*.21f));
        if(cooking){
            float sx=w*.233f;
            k.Box(sx,y+.064f,0,w*.412f,.074f,l*.64f,"#424b50",metal);
            k.Rod(new(sx,y+.105f,0),new(sx,y+.137f,0),rr,ink,metal);
            k.Rod(new(sx,y+.137f,0),new(sx,y+.285f,0),rr*.91f,h.Key%2==0?red:jade,paint);
            k.Rod(new(sx,y+.286f,0),new(sx,y+.304f,0),rr*.99f,ink,metal);
            k.Box(sx,y+.32f,0,rr*.63f,.027f,rr*.40f,wood);
            k.Box(sx,y+.20f,-l*.245f,w*.19f,.035f,.044f,ink);
            // Propane bottle and grain container stored wholly under the worktop.
            k.Rod(new(w*.26f,.16f,0),new(w*.26f,.51f,0),rr*1.14f,"#4b924f",paint);
            k.Rod(new(w*.26f,.51f,0),new(w*.26f,.575f,0),rr*.60f,ink,metal);
            k.Box(-w*.25f,.29f,0,w*.27f,.27f,l*.54f,"#b69f6a");
            k.Box(-w*.25f,.432f,0,w*.28f,.03f,l*.57f,red,paint);
        }else{
            k.Rod(new(w*.23f,y+.02f,0),new(w*.23f,y+.15f,0),rr,jade,paint);
            k.Rod(new(w*.23f,y+.15f,0),new(w*.23f,y+.165f,0),rr*1.09f,steel,metal);
            k.Box(-w*.24f,.288f,0,w*.30f,.26f,l*.61f,dye,paint);
            for(int j=0;j<4;j++)k.Box(-w*.24f,.21f+j*.042f,-l*.316f,w*.24f,.012f,.014f,ink,paint);
            k.Box(w*.22f,.28f,0,w*.27f,.25f,l*.48f,glaze,paint);
            k.Box(w*.22f,.42f,0,w*.28f,.03f,l*.50f,jade,paint);
        }
        // The upper depth never extends beyond the existing sink/stove bay.
        float depth=Min(.22f,l*.42f), z=back-depth*.53f;
        k.Box(0,1.28f,z,w-.025f,.047f,depth,wood);
        k.Box(0,1.63f,z,w-.025f,.047f,depth,wood);
        foreach(int s in new[]{-1,1})
            k.Box(s*(w*.5f-.031f),1.46f,z,.035f,.39f,depth,wood);
        for(int j=0;j<5;j++){
            float x=(j-2)*w*.173f,pot=Min(.057f,Min(w*.072f,depth*.37f));
            float tall=(cooking?.075f:.108f)+((h.Key+j*7)%4)*.021f;
            string c=j%3==0?glaze:j%3==1?dye:jade;
            k.Rod(new(x,1.657f,z),new(x,1.657f+tall,z),pot,c,cooking?tile:paint);
            k.Rod(new(x,1.657f+tall,z),new(x,1.673f+tall,z),pot*1.07f,j%2==0?ink:red,paint);
        }
        for(int j=0;j<4;j++){
            float x=(j-1.5f)*w*.21f, span=w*.166f;
            float bot=1.309f+j%2*.014f;
            if(cooking){
                for(int n=0;n<3;n++)k.Box(x,bot+n*.027f,z,span,.018f,depth*.70f,n%2==0?glaze:jade,tile);
            }else for(int n=0;n<3;n++)k.Box(x,bot+n*.029f,z,span-n*.009f,.026f,depth*.74f,n%2==0?glaze:dye,cloth);
        }
        // Affixed utensil or wash cloth at the rear, inside the reserved height.
        float hook=back-.027f;
        k.Rod(new(-w*.43f,1.04f,hook),new(w*.43f,1.04f,hook),.016f,steel,metal);
        for(int j=0;j<4;j++){
            float x=(j-1.5f)*w*.18f;
            if(cooking){
                k.Rod(new(x,1.025f,hook-.016f),new(x,.928f,hook-.014f),.008f,wood);
                k.Box(x,.922f,hook-.022f,w*.062f,.041f,.019f,steel,metal);
            }else k.Box(x,.986f,hook-.015f,w*.115f,.094f,.029f,j%2==0?dye:glaze,cloth);
        }
    }

    private static void KADenseWashShelf(Persil h,KitRoom k,float w,float l,float back)
    {
        if(w<.55f||l<.3f)return;
        const FinishKind metal=FinishKind.Iron,paint=FinishKind.Paint,tile=FinishKind.Ceramic,cloth=FinishKind.Fabric;
        float x=w*.22f,z=back-.096f,span=Min(.44f,w*.43f),r=Min(.043f,span*.105f);
        k.Box(x,1.26f,z,span,.035f,.149f,"#586f71",metal);
        k.Box(x,1.28f,z-.069f,span,.022f,.018f,"#809293",metal);
        for(int j=0;j<3;j++){
            float px=x+(j-1)*span*.29f,hgt=.078f+j*.039f;
            k.Rod(new(px,1.281f,z),new(px,1.281f+hgt,z),r,j%2==0?"#889c82":"#da9870",paint);
            k.Box(px,1.293f+hgt,z,r*.75f,.018f,r*.84f,"#e3dbbc",tile);
        }
        k.Box(-w*.26f,1.36f,back-.04f,Min(.30f,w*.33f),.31f,.032f,h.Key%2==0?"#496e75":"#b17b50",cloth);
        k.Rod(new(-w*.39f,1.52f,back-.018f),new(-w*.11f,1.52f,back-.018f),.013f,"#8e9d98",metal);
    }
}
