using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // These are allocated furniture volumes, not decor drawn over circulation.
    private static void KADenseWallFurniture(KitRoom k,Space b,int seed,string dye,string wood){
        const FinishKind metal=FinishKind.Iron,cloth=FinishKind.Fabric,paint=FinishKind.Paint,tile=FinishKind.Ceramic;
        const string frame="#634e44",cream="#e4d6b7",jade="#72948b",orange="#b96c41";
        float w=b.W-.07f,l=b.L-.07f,z=l*.14f;
        if(b.Kind=="RakDinding"){
            k.Box(0,.88f,l*.45f,w,1.76f,.036f,wood);
            foreach(int s in new[]{-1,1})k.Box(s*(w*.5f-.023f),.88f,0,.043f,1.76f,l,wood);
            k.Box(0,.29f,0,w-.08f,.53f,l-.035f,frame);
            foreach(int s in new[]{-1,1}){
                k.Box(s*w*.232f,.29f,-l*.469f,w*.438f,.47f,.029f,s==1?dye:wood);
                k.Box(s*w*.125f,.32f,-l*.506f,.025f,.13f,.026f,cream,metal);
            }
            for(int row=0;row<3;row++){
                float y=.584f+row*.374f;
                k.Box(0,y,0,w,.046f,l,wood);
                for(int j=0;j<4;j++){
                    float px=(j-1.5f)*w*.204f,ht=.11f+(seed+row*7+j*13)%5*.036f;
                    if(row==0){
                        k.Box(px,y+.023f+ht*.5f,z,w*.169f,ht,l*.56f,j%2==0?orange:cream,cloth);
                        k.Box(px,y+.041f+ht*.5f,z-l*.286f,w*.112f,.025f,.012f,frame,paint);
                    }else{
                        float r=Min(w*.069f,l*.145f);
                        k.Rod(new(px,y+.023f,z),new(px,y+.023f+ht,z),r,j%2==0?jade:dye,tile);
                        k.Rod(new(px,y+.023f+ht,z),new(px,y+.042f+ht,z),r*1.08f,cream,tile);
                    }
                }
            }
            k.Box(0,1.751f,0,w,.058f,l,wood);
            k.Box(-w*.22f,1.891f,z,w*.38f,.22f,l*.68f,dye,cloth);
            k.Box(w*.24f,1.924f,z,w*.34f,.29f,l*.60f,orange,cloth);
        }else if(b.Kind=="BangkuDinding"){
            k.Box(0,.439f,0,w,.068f,l*.88f,wood);
            foreach(int s in new[]{-1,1}){
                k.Box(s*w*.366f,.205f,0,.066f,.41f,l*.75f,frame);
                k.Box(s*w*.35f,.69f,l*.38f,.047f,.45f,.064f,frame);
            }
            k.Box(0,.818f,l*.39f,w*.92f,.16f,.061f,wood);
            for(int i=0;i<3;i++){
                float x=(i-1)*w*.304f;
                k.Box(x,.513f,0,w*.25f,.082f,l*.53f,i%2==0?dye:jade,cloth);
                k.Box(x,.125f,0,w*.22f,.23f,l*.59f,i%2==0?cream:orange,cloth);
            }
            // Narrow hooks and tote bags directly above the reserved bench.
            k.Box(0,1.52f,l*.418f,w*.91f,.075f,.056f,wood);
            for(int i=0;i<3;i++){
                float x=(i-1)*w*.263f;
                k.Box(x,1.47f,l*.30f,.031f,.091f,.077f,cream,metal);
                k.Box(x,1.29f,l*.312f,w*.173f,.246f,l*.212f,i%2==0?dye:orange,cloth);
            }
        }else{
            k.Box(0,.808f,0,w,.057f,l,wood);
            foreach(int s in new[]{-1,1})k.Box(s*w*.431f,.40f,0,.085f,.79f,l*.86f,frame);
            k.Box(0,.294f,0,w*.89f,.052f,l*.81f,wood);
            for(int i=0;i<3;i++){
                float x=(i-1)*w*.273f;
                k.Box(x,.46f,0,w*.20f,.27f,l*.61f,i%2==0?dye:cream,cloth);
                k.Box(x,.608f,0,w*.21f,.03f,l*.65f,frame);
                k.Box(x,1.22f,l*.35f,w*.15f,.21f,.068f,i%2==0?orange:jade,paint);
            }
            k.Box(-w*.253f,.86f,0,w*.34f,.043f,l*.81f,cream);
            k.Box(w*.190f,.887f,-l*.014f,w*.30f,.11f,l*.59f,jade,paint);
            k.Rod(new(0,.842f,z),new(0,.986f,z),Min(.062f,l*.15f),orange,metal);
            k.Box(0,1.38f,l*.43f,w*.89f,.09f,.051f,wood);
        }
    }
}
