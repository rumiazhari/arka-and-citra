using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark {
    // Fictional activities keyed to verified neighbouring frontages.
    private static bool KAInteriorDress(Persil h,Space b,int f,KitRoom k,string dye,string wood){
        if(h.Use!=0)return false;
        int family=h.Key switch {511549 or 850435 or 568194 => 1,456705 or 263117 or 784395 => 2,_ => 0};
        if(family==0)return false;
        const FinishKind cloth=FinishKind.Fabric,metal=FinishKind.Iron,tile=FinishKind.Ceramic;
        if(b.Kind is "Kamar" or "Tirai"){
            float inner=b.W-.19f,bed=Min(inner,1.98f),x=(bed-inner)*.5f,z=b.L*.5f-.09f-.40f;
            for(int i=0;i<(family==1?1:2);i++){
                float cx=x+(i==0?-.24f:.24f);
                k.Box(cx,.109f,z,.43f,.21f,.37f,family==1?"#926e46":"#698879");
                k.Box(cx,.217f,z,.436f,.016f,.373f,"#ae9473");
                k.Box(cx,.145f,z-.19f,.116f,.025f,.013f,"#493c32",metal);
            }
            return false; // Keep the original bed geometry above the boxes.
        }
        if(b.Kind!="Tamu")return false;
        float w=b.W-.04f,d=b.L-.04f;
        bool study=(family==1)!=(f>0);
        k.Box(0,.011f,0,w,.020f,d,study?"#b79a62":"#a08f61",cloth);
        foreach(int side in new[]{-1,1}){
            k.Box(side*w*.455f,.023f,0,.023f,.003f,d*.98f,dye,cloth);
            k.Box(0,.023f,side*d*.44f,w*.9f,.003f,.018f,dye,cloth);
        }
        if(w<.68f || d<.52f){
            float r=Min(.073f,d*.15f);
            k.Rod(new(-w*.33f,r+.024f,d*.28f),new(w*.33f,r+.024f,d*.28f),r,dye,cloth);
            return true;
        }
        float tw=Min(study ? .75f : .69f,w*.57f),td=Min(.43f,d*.68f),tx=-w*.12f,y=study ? .324f : .283f;
        k.Box(tx,y,0,tw,.043f,td,wood);
        foreach(int s in new[]{-1,1})k.Box(tx+s*tw*.41f,y*.5f,0,.044f,y,td*.79f,wood);
        k.Box(w*.335f,.055f,0,w*.18f,.064f,d*.51f,study?"#678a87":"#aa694e",cloth);
        float top=y+.0215f;
        if(study){
            float leaf=tw*.17f;
            foreach(int s in new[]{-1,1})k.Box(tx+s*leaf*.52f,top+.008f,-td*.11f,leaf,.016f,td*.58f,"#f2dfaf",cloth);
            k.Box(tx,top+.018f,-td*.11f,.009f,.003f,td*.54f,"#a7936f");
            k.Box(tx+tw*.325f,top+.013f,td*.18f,tw*.18f,.026f,td*.42f,"#478487",cloth);
        }else{
            float r=Min(tw*.145f,td*.27f);
            k.Rod(new(tx,top,0),new(tx,top+.035f,0),r*1.22f,"#adc2aa",tile);
            k.Rod(new(tx,top+.035f,0),new(tx,top+.087f,0),r,"#7b9a86",tile);
            k.Box(tx,top+.104f,0,.057f,.033f,.024f,"#445956",metal);
            foreach(int s in new[]{-1,1})k.Rod(new(tx+s*tw*.32f,top,-td*.12f),new(tx+s*tw*.32f,top+.018f,-td*.12f),r*.65f,"#e6d8ad",tile);
        }
        return true;
    }
}
