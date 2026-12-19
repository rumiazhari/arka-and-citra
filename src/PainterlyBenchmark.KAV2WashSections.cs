using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // The old form looked like a chest-high concrete skip. In section this
    // now reads as a front-access tiled basin and a ribbed return tilted
    // toward it. The dirty work face keeps the active spray local to the bowl.
    private void KAV2TileSink(KAV2Court c,Joinery slab,Joinery glaze,Joinery wet){
        float r=c.Seed.Radius,h=.65f;
        const float left=-.535f,mid=.110f,right=.535f,front=-.106f,back=-.536f;
        float Y(float x,float z)=>Grade(c.At(x,z))-Grade(c.Seed.P);
        Vector3 L(float x,float y,float z)=>new(x,Y(x,z)+y,z);
        void B(Joinery j,float x,float y,float z,float w,float ht,float d,string col)=>
            j.Plank(x,Y(x,z)+y,z,w,ht,d,col);
        // Instead of filling the entire plinth to ground, two short masonry
        // supports and a raised rear waste chase leave a visible toe space.
        foreach(float x in new[]{-.444f,.404f})B(slab,x,.204f,-.321f,.141f,.39f,.360f,"#a19985");
        B(slab,0,.278f,-.470f,.92f,.185f,.090f,"#a29e87");
        B(slab,0,.449f,-.32f,1.07f,.112f,.427f,"#a1a798");
        float w=mid-left,centre=(mid+left)*.5f;
        B(slab,centre,.565f,back+.020f,w,.208f,.039f,"#a4ae9e");
        foreach(float x in new[]{left+.020f,mid-.020f})B(slab,x,.566f,-.326f,.041f,.207f,.389f,"#a1ab97");
        // Lower front lip faces the player and prevents any camera trick
        // being needed to see the water line or the falling stream.
        B(slab,centre,.525f,front-.019f,w,.139f,.038f,"#a5ae9b");
        float gw=w/6;
        for(int i=0;i<6;i++){
            float x=left+gw*(i+.5f);
            B(glaze,x,.531f,front+.002f,gw-.003f,.12f,.009f,(i+c.Id)%4==0?"#8dafa4":"#acc2ad");
            B(glaze,x,.600f,front-.015f,gw-.004f,.018f,.052f,"#c3d0b7");
            B(glaze,x,.675f,back+.020f,gw-.004f,.015f,.049f,"#b0c4ac");
        }
        // Eight pronounced real ridges; tops are inclined and have 2–3 mm
        // gaps to drain into the common basin well rather than another bin.
        float wb=right-mid;
        for(int i=0;i<8;i++){
            float x0=mid+i*wb/8,x1=mid+(i+1)*wb/8,y0=h+.030f+(.125f*i/8),y1=y0+.125f/8;
            glaze.Shape.FlatQuad(L(x0+.0015f,y0,front-.003f),L(x0+.0015f,y0,back+.014f),
                L(x1-.001f,y1,back+.014f),L(x1-.001f,y1,front-.003f),new(i%3==0?"#85a194":"#acc2b4"));
            B(slab,(x0+x1)/2,(y0+.445f)*.5f,-.304f,x1-x0+.001f,y0-.445f,front-back-.056f,"#9fa894");
            B(glaze,(x0+x1)*.5f,y0+.012f,-.308f,(x1-x0)*.26f,.023f,front-back-.043f,"#bccaba");
            B(glaze,(x0+x1)*.5f,(y0+.42f)*.5f,front+.001f,x1-x0-.002f,y0-.42f,.009f,"#90aa9e");
        }
        // Always reserve the wet tag on the receiving surface itself; we must
        // not assign it to the metal frame, entire yard, or the book/food yard.
        wet.Shape.Runoff=KAV2ActiveTap(c.Id)?-.78f:.55f;
        foreach(float z in new[]{-.485f,-.156f})B(wet,centre,.538f,z,w-.090f,.042f,.009f,"#81968a");
        foreach(float x in new[]{left+.052f,mid-.045f})B(wet,x,.538f,-.32f,.009f,.044f,.334f,"#829787");
    }

    private void KAV2DryShirt(KAV2Court c,Joinery fabric,Joinery wood,Joinery trouser){
        // An actual short-sleeved garment is pegged at its two shoulders,
        // not just three rectangular towels of the same size. Cut collar
        // makes an opening; hem and sleeve ends receive most of the wind.
        float r=c.Seed.Radius;
        float Cx=.14f, z0=-.490f, ht=1.864f;
        float ybase=Grade(c.At(Cx,z0))-Grade(c.Seed.P);
        float scale=Min(1f,r/1.24f);
        Vector3 V(float x,float y,float fold=0f)=>
             new(Cx+x*scale/r,ybase+ht-y*scale,z0+(.001f+.019f*Sin(x*28f)+fold+.025f*y)*scale/r);
        var color=new Color(c.Id%3==0?"#8a9da1":c.Id%3==1?"#bd977d":"#7d9d8b");
        fabric.Shape.Flex=p=>Mathf.Clamp((ht+ybase-p.Y)/(.58f*scale),0,1)*.024f;
        void Q(float a,float ay,float b,float by,float d,float dy,float e,float ey,Color col)=>
            fabric.Shape.FlatQuad(V(a,ay),V(b,by),V(d,dy),V(e,ey),col);
        // Two separate chest panels meet *below* the neck notch; larger
        // sleeves and a shirt hem occupy the original behind-basin envelope.
        Q(-.166f,.017f,-.051f,.038f,-.003f,.126f,-.168f,.153f,color);
        Q(.002f,.126f,.055f,.038f,.164f,.018f,.167f,.153f,color.Lightened(.016f));
        Q(-.169f,.152f,-.003f,.125f,.167f,.152f,-.16f,.215f,color);
        Q(-.16f,.215f,.167f,.152f,.169f,.501f,-.167f,.507f,color);
        Q(-.167f,.507f,.169f,.501f,.165f,.533f,-.171f,.544f,color.Darkened(.09f));
        Q(-.165f,.018f,-.168f,.152f,-.291f,.248f,-.346f,.174f,color.Darkened(.065f));
        Q(.164f,.018f,.346f,.159f,.292f,.235f,.167f,.152f,color.Darkened(.035f));
        // Narrow sleeve band and one stitched chest pocket distinguish wet
        // cotton from a flat book or painted sign, even in a low-ink preset.
        Q(-.335f,.172f,-.284f,.231f,-.295f,.249f,-.347f,.175f,color.Darkened(.15f));
        Q(.285f,.219f,.337f,.155f,.346f,.161f,.291f,.236f,color.Darkened(.15f));
        fabric.Shape.FlatQuad(V(.054f,.164f,.004f),V(.128f,.164f,.004f),V(.129f,.240f,.005f),V(.077f,.249f,.007f),color.Darkened(.08f));
        fabric.Shape.Flex=null;
        foreach(float xx in new[]{-.157f,.157f}){
            var p=V(xx,.019f,.003f);
            wood.Plank(p.X,p.Y+.015f,p.Z,.014f/r,.061f,.017f/r,"#ba9a70");
            wood.Plank(p.X,p.Y+.024f,p.Z,.021f/r,.008f,.02f/r,"#746e58");
        }
        // The smaller cloth alongside has a real fold around the rail.
        float xc=-.275f,w=Min(.250f,.32f*r)/r;
        float hem=ht-.35f*scale;
        trouser.Shape.Flex=p=>Mathf.Clamp((ht+ybase-p.Y)/(.35f*scale),0,1)*.021f;
        for(int i=0;i<6;i++){
            float x=xc+w*(i/6f-.5f),b=xc+w*((i+1)/6f-.5f);
            float D(float q)=>.012f*Cos((q-xc)*r*78f)/r;
            Vector3 a=new Vector3(x,ht+ybase,z0-.015f),bb=new Vector3(b,ht+ybase,z0-.015f);
            trouser.Shape.FlatQuad(a,bb,new(b,hem+ybase+.006f*(i%2),z0+.024f+D(b)),
                                  new(x,hem+ybase,z0+.02f+D(x)),new(i%3==0?"#a6a58b":"#bcb89b"));
        }
        trouser.Shape.Flex=null;
    }
}
