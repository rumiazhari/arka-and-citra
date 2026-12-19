using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // These two important close-ups are different working arrangements,
    // not the same rectangular table re-dressed with another set of colors.
    private static void V2FloorDesk(KitRoom k,float w,float d,uint seed,string wood,string dye){
        const string iv="#e4d8b5",ink="#434b47",reed="#9c8059";
        float tw=Min(.80f,w*.58f),td=Min(.38f,d*.52f),x=-w*.154f,z=d*.16f,y=.345f;
        k.Box(x,y,z,tw,.048f,td,wood);
        foreach(int side in new[]{-1,1}){
            k.Box(x+side*tw*.403f,y*.48f,z,.041f,y*.94f,td*.83f,wood);
            k.Box(x+side*tw*.403f,.057f,z,tw*.17f,.043f,td*.88f,ink);
        }
        float top=y+.024f,bx=x-tw*.062f,bz=z-td*.025f;
        foreach(int side in new[]{-1,1}){
            k.Box(bx+side*tw*.108f,top+.006f,bz,tw*.212f,.012f,td*.68f,iv,KACloth);
            for(int j=0;j<5;j++)k.Box(bx+side*tw*.108f,top+.015f,bz+td*(-.21f+j*.10f),tw*.147f,.003f,.007f,"#978f78",KAPaint);
        }
        k.Box(x+tw*.267f,top+.010f,z-td*.12f,.014f,.015f,td*.53f,dye);
        k.Box(x+tw*.341f,top+.009f,z-td*.11f,.026f,.013f,td*.54f,"#c6ac68");
        // Angled gooseneck reading light rooted on the writing surface.
        float lx=x-tw*.342f,lz=z+td*.255f;
        k.Rod(new(lx,top,lz),new(lx,top+.021f,lz),.037f,ink);
        k.Rod(new(lx,top+.022f,lz),new(lx,top+.184f,lz),.009f,ink);
        k.Rod(new(lx,top+.184f,lz),new(lx+.055f,top+.226f,lz-.018f),.01f,ink);
        Spin(k.Part(KAPaint),new(lx+.062f,top+.193f,lz-.019f),dye,(.036f,0),(.025f,.032f),(0,.036f));
        // A short open bookcase is perpendicular to the desk, not across
        // the end of the mat. Supported books have nonidentical spines.
        float hx=w*.316f,sw=w*.257f,sd=d*.39f,sz=d*.171f;
        foreach(float ht in new[]{.07f,.31f,.56f})k.Box(hx,ht,sz,sw,.034f,sd,wood);
        foreach(int side in new[]{-1,1})k.Box(hx+side*sw*.46f,.30f,sz,sw*.073f,.54f,sd,wood);
        for(int i=0;i<5;i++){
            float px=hx+sw*(-.30f+i*.15f),hh=.14f+(i%3)*.024f;
            k.Box(px,.328f+hh*.5f,sz,sw*.11f,hh,sd*.8f,KATint(seed,i),KACloth);
            k.Box(px,.354f,sz-sd*.405f,sw*.09f,.013f,.007f,iv);
        }
        k.Box(hx,.153f,sz,sw*.66f,.131f,sd*.70f,reed,KACloth);
        k.Box(hx,.225f,sz,sw*.70f,.029f,sd*.76f,dye,KACloth);
        // School satchel and zabuton-like square sit on opposite edge.
        k.Box(-w*.33f,.15f,-d*.302f,w*.17f,.232f,d*.23f,KATint(seed,3),KACloth);
        k.Box(-w*.33f,.222f,-d*.277f,w*.154f,.073f,d*.226f,dye,KACloth);
        k.Box(w*.002f,.079f,-d*.288f,w*.375f,.087f,d*.24f,KATint(seed,1),KACloth);
    }

    private static void V2MealCircle(KitRoom k,float w,float d,uint seed,string wood,string dye){
        const string milk="#e5d9b9",reed="#bea471",dark="#6c5941";
        // Deliberately round, shared serving tray on a short stand rather than
        // another squared school desk. Allow space around it for sitting.
        float r=Min(.36f,Min(w*.284f,d*.325f)),cx=-w*.095f,cz=d*.08f,top=.266f;
        Spin(k.Part(FinishKind.Wood),new(cx,.027f,cz),wood,(0,0),(r*.45f,0),(r*.38f,.17f),
            (r*.75f,.19f),(r,.212f),(r,.239f),(0,.239f));
        float hood=r*.507f;
        Spin(k.Part(KACloth),new(cx-r*.17f,top,cz+r*.085f),reed,(hood,0),(hood,.018f),
            (hood*.85f,.059f),(hood*.30f,.129f),(0,.146f));
        k.Rod(new(cx-r*.17f,top+.142f,cz+r*.085f),new(cx-r*.17f,top+.162f,cz+r*.085f),.011f,dark);
        foreach(int side in new[]{-1,1}){
            float xp=cx+r*.42f,zp=cz+side*r*.46f,pr=r*.235f;
            Spin(k.Part(KATile),new(xp,top,zp),milk,(0,0),(pr*.67f,0),(pr,.019f),(pr*.91f,.021f),(0,.011f));
        }
        float cr=r*.108f;
        k.Rod(new(cx-r*.62f,top,cz-r*.35f),new(cx-r*.62f,top+.073f,cz-r*.35f),cr,"#7d978f",KATile);
        // Compact enamel rice cooker on a side crate, lid and a top handle
        // in view; two stacks of nested plates sit on its lower shelf.
        float x=w*.354f,z=d*.224f,rice=Min(.111f,Min(w*.091f,d*.119f)),sw=w*.245f,sd=d*.401f;
        k.Box(x,.228f,z,sw,.035f,sd,wood);
        k.Box(x,.066f,z,sw,.035f,sd,wood);
        foreach(int side in new[]{-1,1})k.Box(x+side*sw*.433f,.147f,z,.028f,.194f,sd,wood);
        Spin(k.Part(KAPaint),new(x,.247f,z),V2Green,(0,0),(rice*.82f,0),(rice,.043f),(rice,.151f),(rice*.89f,.167f),(0,.167f));
        Spin(k.Part(KAMetal),new(x,.413f,z),milk,(0,0),(rice*.93f,0),(rice*.86f,.021f),(rice*.42f,.039f),(0,.04f));
        k.Box(x,.463f,z,rice*.72f,.023f,rice*.25f,dark);
        for(int i=0;i<3;i++)k.Rod(new(x,.085f+i*.019f,z),new(x,.101f+i*.019f,z),rice*.81f,milk,KATile);
        foreach(int s in new[]{-1,1})
            k.Box(s*w*.206f,.066f,-d*.335f,w*.247f,.066f,d*.194f,KATint(seed,s+2),KACloth);
    }
}
