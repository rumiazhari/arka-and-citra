using Godot;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // This is a domestic service ledge on the house side of S08's existing
    // guard, not a second walkable path. Its width is the residual space
    // between that guard and the surveyed west wall of the old kiosk.
    private void PlaceUphillVariation()
    {
        var n=Group("S08_WashLedge",new(9.99f,Low,61.05f),districtRoot);
        var wall=new Joinery();
        var plank=new Joinery();
        var metal=new Joinery();
        var wash=new Joinery();

        // The uphill pots stand on one patched plinth, while an old drain
        // and timber bin sit lower on their own little stacks of blocks.
        void Plinth(float from,float end,float high,int seed){
            wall.Plank(.203f,high*.5f,(from+end)*.5f,.389f,high,end-from,"#72634f");
            for(int k=0;k<3;k++){
                float y=high-.24f-.20f*k;
                if(y<.10f)continue;
                for(int j=0;j<3;j++){
                    float z=from+(j+.5f)*(end-from)/3;
                    float c=.044f*Sin(seed+j*4+k*2);
                    float d=(end-from)*(.31f-.022f*Fr(seed,j,k));
                    wall.Plank(.026f,y+.031f*Sin(k+j),z+c,.048f,.144f,d,
                        (j+2*k)%4==0?"#8d6a51":"#9a8c75");
                }
            }
            for(int j=0;j<4;j++){
                float z=from+(j+.5f)*(end-from)/4;
                plank.Plank(.202f,high+.024f,z,.368f,.048f,(end-from)*.242f,
                    j%3==0?"#8e7a5f":"#735f46");
            }
        }
        Plinth(.25f,1.66f,1.28f,83);
        Plinth(1.67f,2.51f,.88f,251);

        // A single blue enamel basin with its own repaired feed, towel and
        // a shallower drip tray. All silhouettes stay east of the ramp.
        Spin(wash,new(.204f,1.33f,.88f),"#4f7580",
            (.109f,0),(.126f,.027f),(.145f,.111f),(.144f,.135f),
            (.127f,.133f),(.111f,.041f),(.109f,0));
        Spin(wash,new(.245f,1.33f,1.40f),"#886a51",
            (.066f,0),(.075f,.029f),(.089f,.135f),(.066f,.155f),(.063f,.14f),(.057f,0));
        metal.Beam(new(.382f,1.36f,.88f),new(.382f,1.96f,.88f),.019f,"#5f635b",7);
        metal.Beam(new(.382f,1.96f,.88f),new(.258f,1.96f,.88f),.018f,"#777c73",7);
        metal.Beam(new(.258f,1.96f,.88f),new(.258f,1.89f,.88f),.016f,"#777c73",7);
        metal.Beam(new(.373f,.28f,1.65f),new(.371f,1.22f,1.64f),.022f,"#5c6157",6);
        metal.Beam(new(.371f,.28f,1.65f),new(.367f,.13f,2.36f),.020f,"#5c6157",6);

        var towel=new Joinery();
        metal.Beam(new(.351f,1.86f,.34f),new(.354f,1.86f,.69f),.012f,"#75634c",6);
        var tint=new Color("#918172");
        for(int i=0;i<6;i++){
            float a=.36f+.048f*i,b=a+.048f;
            Vector3 Fall(float z,int k)=>new(.338f-.027f*Sin(k*2.4f),1.48f+.038f*Cos(k*.95f),z);
            var p=new Vector3(.340f,1.87f,a);
            var q=new Vector3(.341f,1.87f,b);
            towel.Shape.FlatQuad(p,q,Fall(b,i+1),Fall(a,i),tint.Darkened(.12f*(i%2)));
            towel.Shape.FlatQuad(q,p,Fall(a,i),Fall(b,i+1),tint.Darkened(.16f));
        }
        plank.Beam(new(.072f,.29f,2.49f),new(.361f,.83f,2.04f),.031f,"#715941",6);
        plank.Plank(.196f,.974f,2.19f,.288f,.14f,.41f,"#90795b");
        Place(wall,"#a39075",n,.83f,FinishKind.Concrete);
        Place(plank,"#b39a77",n,.65f,FinishKind.Wood);
        Place(metal,"#8a9389",n,.70f,FinishKind.Iron);
        Place(wash,"#a8ac9d",n,.50f,FinishKind.Paint);
        Place(towel,"#c6b4a0",n,.46f,FinishKind.Fabric);
    }
}
