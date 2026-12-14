using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void DenseIdentity(DenseSite p,Node3D n,int k){
        float w=p.W,d=p.D,h=p.Floors*2.72f;
        var iron=new Joinery();var wood=new Joinery();var goods=new Joinery();var lime=new Joinery();
        // Narrow, varied facade elements: the overhangs remain above head height.
        if(p.Floors>1){
            float x=w*(k%2==0?.31f:.68f),y=2.72f,span=Min(w*.62f,2.55f),depth=.48f;
            lime.Plank(x,y-.07f,depth*.5f,span,.14f,depth,"#a39681");
            for(int i=0;i<=(int)(span/.14f);i++){
                float u=x-span/2+i*.14f;
                iron.Plank(u,y+.43f,depth,.023f,.86f,.027f,"#4e5c58");
            }
            iron.Plank(x,y+.89f,depth,span,.06f,.04f,"#586b64");
            foreach(float u in new[]{x-span*.5f,x+span*.5f}){
                iron.Beam(new(u,y-.05f,depth),new(u,y-.52f,.03f),.035f);
                iron.Plank(u,y+.42f,depth/2,.045f,.84f,depth,"#69706a");
            }
            if(k%3!=0){
                iron.Beam(new(x-span*.4f,y+1.58f,.43f),new(x+span*.4f,y+1.58f,.43f),.012f);
                for(int i=0;i<4;i++){
                    float u=x-span*.35f+i*span*.22f, len=.39f+.21f*Abs(Sin(k+i));
                    wood.Plank(u,y+1.56f-len/2,.44f,span*.17f,len,.014f,new[]{"#b6a18b","#687f7e","#aa6250","#b4ab7c"}[(i+k)%4]);
                }
            }
            if(k%2==1){
                float u=w*.20f;
                iron.Plank(u,y+1.63f,.24f,.69f,.41f,.39f,"#a4a49a");
                for(int i=0;i<7;i++)iron.Plank(u,y+1.48f+i*.052f,.45f,.59f,.022f,.027f,"#56605e");
                iron.Beam(new(u,y+1.48f,.07f),new(u,y+1.43f,.42f),.026f);
            }
        }
        // Side and back facades read as homes from stairs and the river.
        for(int f=0;f<p.Floors;f++){
            float y=f*2.72f;
            for(int j=0;j<2;j++){
                float x=w*(j+.5f)/2,ww=Min(.94f,w*.32f);
                lime.Plank(x,y+1.60f,-d-.016f,ww+.12f,.92f,.068f,"#8b8370");
                wood.Plank(x,y+1.60f,-d-.059f,ww,.80f,.029f,"#455a56");
                for(int l=1;l<=4;l++)iron.Plank(x-ww/2+l*ww/5,y+1.60f,-d-.084f,.025f,.79f,.032f,"#7b8175");
                lime.Plank(x,y+1.13f,-d-.10f,ww+.16f,.075f,.19f,"#a39a82");
            }
            if((k+f)%2==0){
                float yy=y+.20f;
                for(int i=0;i<7;i++){
                    float z=-d*.25f-i*.19f;
                    if(z<-d+.15f)break;
                    lime.Plank(-.035f,yy+.09f*(i%3),z,.035f,.18f,.17f,"#9c664e");
                }
            }
        }
        // Exterior electricity and pipe service, painted onto no walking surfaces.
        foreach(float x in new[]{.20f,w-.20f}){
            iron.Beam(new(x,.28f,.066f),new(x,2.16f,.066f),.025f,"#676c62");
            iron.Plank(x,1.72f,.105f,.20f,.27f,.10f,"#909184");
        }
        iron.Beam(new(.20f,2.16f,.076f),new(w-.20f,2.16f,.076f),.015f,"#4a4640");
        if(p.Signage.Length>0){
            // Recessed-display signage, vent and folded shutter edges.
            lime.Plank(w*.18f,1.40f,.077f,.24f,.45f,.035f,"#c0b398");
            for(int i=0;i<4;i++)wood.Plank(w*.18f,1.25f+i*.08f,.103f,.19f,.025f,.009f,"#6d6a59");
            iron.Plank(w*.83f,2.12f,.13f,.39f,.085f,.23f,"#b3a988");
        }else{
            // Domestic details near the closed door (wall-hung objects only).
            float x=w*.23f;
            wood.Plank(x,1.91f,.12f,.42f,.19f,.05f,"#a2a28e");
            Sign(n,("0"+(k+31)),new(x,1.91f,.16f),.105f);
            wood.Plank(x,.82f,.09f,.29f,.42f,.035f,"#a79378");
            goods.Plank(x,1.12f,.14f,.33f,.08f,.15f,"#a77346");
        }
        // Two distinct roof-top water storage arrangements on flat roofs only.
        if(p.Roof==2){
            float x=w*.20f,z=-d*.27f;
            lime.Plank(x,h+.20f,z,.92f,.27f,.92f,"#9d9380");
            Spin(goods,new(x,h+.34f,z),k%2==0?"#71888b":"#a7884b",(0,0),(.36f,0),(.39f,.12f),(.39f,.88f),(.33f,.99f),(0,.99f));
            iron.Beam(new(x+.33f,h+.36f,z),new(x+.33f,h+.18f,z+.41f),.025f);
        }
        Place(lime,"#c7b9a1",n,.35f,FinishKind.Concrete);
        Place(wood,"#b0a58f",n,.43f,FinishKind.Wood);
        Place(iron,"#969d91",n,.42f,FinishKind.Iron);
        Place(goods,"#b1aa8d",n,.38f,FinishKind.Paint);
    }
}
