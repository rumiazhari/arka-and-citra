using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Keep the normal house's original entry, sill, cutaway, and register.
    // Only these two surveyed shelters get the loading/folding equipment.
    // Stock is on the fitted bay, not planted on either bridge's approach.
    private bool KAV2BridgeCounter(Persil h,KAV2Front b,Joinery wood,Joinery iron,Joinery paint,Joinery cloth)
    {
        if(h.Key!=254811 && h.Key!=547145)return false;
        float w=b.W,d=b.D;
        float X(float n)=>b.X+w*n;
        float Z(float n)=>b.Z+d*(n-.5f);
        void Box(Joinery j,float x,float y,float z,float ww,float hh,float dd,string c)=>
             j.Plank(X(x),y,Z(z),w*ww,hh,d*dd,c);
        if(h.Key==254811){
            // Low loading height and 2 ranks of sacks leave room above for a
            // 35 cm dial scale. No second generic full-height retail counter.
            foreach(float x in new[]{-.389f,.389f})foreach(float z in new[]{.20f,.80f})
                Box(iron,x,.101f,z,.047f,.199f,.074f,"#667469");
            for(int n=0;n<5;n++)Box(wood,0,.196f,.174f+n*.163f,.90f,.047f,.143f,
                (n%2==0?"#8d795c":"#aa9373"));
            Box(wood,0,.103f,.79f,.83f,.047f,.045f,"#7f7058");
            KAV2BerasSack(cloth,new(X(-.196f),.218f,Z(.32f)),w*.36f,d*.357f,.432f,"#bfac83",3);
            KAV2BerasSack(cloth,new(X(.217f),.218f,Z(.33f)),w*.335f,d*.367f,.451f,"#d4c6a0",6);
            KAV2BerasSack(cloth,new(X(-.2f),.219f,Z(.695f)),w*.367f,d*.328f,.347f,"#d1bf97",5);
            // Dial platform, indicator housing and face markings allow the
            // pickup counter to be read from the front, not as another crate.
            Box(iron,.222f,.262f,.70f,.321f,.084f,.29f,"#657b6b");
            Box(paint,.222f,.341f,.70f,.291f,.051f,.254f,"#a2ad95");
            Box(iron,.235f,.496f,.539f,.059f,.42f,.05f,"#688373");
            Vector3 Dial(float a,float r,float dz)=>new(X(.235f)+r*Cos(a),.652f+r*Sin(a),Z(.539f)+dz);
            float rad=Min(.121f,w*.133f);
            for(int i=0;i<18;i++){
                float a=i*Tau/18,aa=(i+1)*Tau/18;
                paint.Shape.Tri(Dial(0,0,.012f),Dial(aa,rad,.012f),Dial(a,rad,.012f),new("#d2c6a6"));
                iron.Beam(Dial(a,rad,.012f),Dial(aa,rad,.012f),.009f,"#687b6a",5);
                if(i%2==0)iron.Beam(Dial(a,rad*.72f,.017f),Dial(a,rad*.91f,.017f),.0029f,"#727668",4);
            }
            paint.Beam(Dial(0,0,.021f),Dial(.94f,rad*.78f,.021f),.0045f,"#9b664f",4);
        }else{
            // Laundry has an open folding ledge, a lower slatted basket and
            // separate completed bundles. Fabric edges fold over the counter
            // without a decorative cloth hanging across the customer line.
            foreach(float x in new[]{-.419f,.419f})foreach(float z in new[]{.138f,.849f})
                Box(iron,x,.409f,z,.039f,.819f,.062f,"#638278");
            Box(wood,0,.844f,.49f,.91f,.052f,.866f,"#aa9779");
            Box(wood,0,.258f,.49f,.87f,.039f,.746f,"#8d785a");
            for(int j=0;j<6;j++)Box(paint,-.275f+j*.114f,.386f,.788f,.032f,.226f,.04f,"#7f9e91");
            foreach(float x in new[]{-.32f,.348f})Box(paint,x,.386f,.49f,.028f,.225f,.56f,"#88a697");
            Box(paint,.014f,.502f,.79f,.71f,.036f,.055f,"#81a295");
            for(int j=0;j<3;j++){
                float y=.893f+j*.045f;string c=j==0?"#a8ac98":j==1?"#ba8b70":"#748d92";
                Box(cloth,-.192f+j*.014f,y,.43f,.345f,.049f,.50f,c);
                cloth.Beam(new(X(-.32f),y+.019f,Z(.669f)),new(X(-.059f),y+.019f,Z(.669f)),.0045f,"#d2c4ab",4);
            }
            Box(cloth,.222f,.892f,.46f,.266f,.051f,.411f,"#c1b89b");
            Box(cloth,.232f,.94f,.46f,.297f,.048f,.393f,"#80978e");
            foreach(float x in new[]{-.34f,.36f})iron.Beam(new(X(x),.87f,Z(.125f)),new(X(x),1.55f,Z(.125f)),.013f,"#758b7b",5);
            iron.Beam(new(X(-.356f),1.55f,Z(.125f)),new(X(.375f),1.55f,Z(.125f)),.012f,"#759284",5);
            // Flat reusable order tags clipped to the bundle rack, not a fake logo.
            foreach(float x in new[]{.024f,.171f})Box(cloth,x,1.421f,.126f,.098f,.191f,.021f,x<.1f?"#cfbd8e":"#9eaf99");
        }
        return true;
    }
}
