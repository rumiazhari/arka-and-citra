using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // The real-space shelf is wide, but an egg, book or banana doesn't grow
    // larger with the yard. Display parent cancels only the horizontal yard
    // scale. Relative positions then use metres on the fixture surface.
    private Node3D KAV2MetricDisplay(KAV2Court c,string name){
        var result=Group(name,Vector3.Zero,c.Root!);
        result.Scale=new(1/c.Seed.Radius,1,1/c.Seed.Radius);
        return result;
    }
    private void KAV2FreshMarket(KAV2Court c, float top)
    {
        float r=c.Seed.Radius,span=r*1.17f,depth=r*.48f;
        var owner=KAV2MetricDisplay(c,"LapakSayurBertingkat");
        var basket=new Joinery();var produce=new Joinery();var leaf=new Joinery();var rig=new Joinery();
        float X(float n)=>r*n;
        float Z(float n)=>r*n;
        // Two different inclined shelves lift stock above the lip facing the
        // road. Woven rims are low at the customer's edge, high against the wall.
        void TiltedBin(float x,float z,float w,float d,float y,float tilt){
            Vector3 W(float u,float v,float yy)=>new(x+u,y+(d*.5f-v)*tilt+yy,z+v);
            var brown=new Color("#ac865b");
            basket.Shape.FlatQuad(W(-w/2,-d/2,0),W(w/2,-d/2,0),W(w/2,d/2,0),W(-w/2,d/2,0),brown);
            foreach(float s in new[]{-1f,1f}){
                basket.Beam(W(s*w*.48f,-d*.47f,-.016f),W(s*w*.48f,d*.47f,-.016f),.016f,"#806c4d",5);
                for(int i=0;i<3;i++){
                    float t=.023f+i*.028f;
                    basket.Beam(W(s*w/2,-d/2,t+.018f),W(s*w/2,d/2,t),.011f,"#b69569",5);
                    basket.Beam(W(-w/2,s*d/2,t),W(w/2,s*d/2,t),.011f,"#af9264",5);
                }
            }
            for(int n=0;n<7;n++){
                float xx=w*(n/6f-.5f);
                foreach(float sr in new[]{-1f,1f})basket.Beam(W(xx,sr*d/2,0),W(xx,sr*d/2,.10f),.008f,"#796747",4);
            }
        }
        float a=X(-.265f),b=X(.265f),ww=span*.43f,dd=depth*.70f,z0=Z(-.28f);
        TiltedBin(a,z0,ww,dd,top+.055f,.27f);
        TiltedBin(b,z0,ww,dd,top+.115f,.44f);
        foreach(float xx in new[]{a-ww*.36f,a+ww*.36f,b-ww*.36f,b+ww*.36f}){
            float raise=xx<0?.065f+dd*.27f:.121f+dd*.44f;
            basket.Plank(xx,top+.024f+raise*.5f,z0-dd*.39f,.024f,raise,.035f,"#866f53");
        }
        // Citrus mound in the lower left bin, real 68–81 mm diameter. The
        // number of fruit follows its usable area, not a static row of blocks.
        int cols=System.Math.Clamp((int)(ww/.098f),3,7),rows=System.Math.Clamp((int)(dd/.091f),2,5);
        for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
            float xx=ww*(i+.5f)/cols-ww/2,zz=dd*(j+.5f)/rows-dd/2;
            float rad=.035f+.003f*((i+j*3)%3),yy=top+.070f+(dd/2-zz)*.27f;
            var pos=new Vector3(a+xx,yy,z0+zz);
            string col=(i+2*j)%4==0?"#a88540":(i+j)%3==0?"#cb8839":"#d89947";
            Spin(produce,pos,col,(0,0),(rad*.84f,.012f),(rad,rad),
                 (rad*.89f,rad*1.57f),(rad*.32f,rad*1.88f),(0,rad*1.85f));
            if(j+1<rows && i+1<cols && ((i+j)&1)==0){
                var p=pos+new Vector3(ww/cols*.47f,.054f,dd/rows*.40f);
                Spin(produce,p,"#c89b45",(0,0),(rad*.89f,rad*.31f),(rad,rad),(rad*.72f,rad*1.7f),(0,rad*1.86f));
            }
        }
        // Long bunches with tied stems, waxed ribs and overlapping broad
        // leaves stand up over the right crate. An open band leaves the
        // activity visibly different from a shop wall lined in glass jars.
        int bundles=System.Math.Clamp((int)(ww/.12f),3,6);
        for(int i=0;i<bundles;i++){
            float xx=b+ww*((i+.5f)/bundles-.5f),zz=z0-dd*.11f+.028f*Sin(i*2.1f);
            float y=top+.117f+dd*.17f;var basep=new Vector3(xx,y,zz);
            for(int k=0;k<6;k++){
                float a1=Tau*k/6+i,hh=.238f+.026f*((k+i)%4);
                var branch=basep+new Vector3(Cos(a1)*.035f,.13f,Sin(a1)*.033f);
                produce.Beam(basep,branch,.008f,"#b6ba70",5);
                var tip=branch+new Vector3(Cos(a1)*.081f,hh,Sin(a1)*.071f);
                leaf.Shape.Leaf(branch,tip,.052f+(k%2)*.015f,new(k%3==0?"#739451":"#537e42"));
            }
            produce.Beam(basep+new Vector3(-.024f,.115f,0),basep+new Vector3(.024f,.115f,0),.007f,"#927556",5);
        }
        // A bunch of ripening bananas hangs from a real copper hook tied to
        // the fascia. The silhouette is curved, not cylinders hanging in a
        // line. All fruit stays above the counter, clear of walking space.
        var hook=new Vector3(X(-.40f),1.77f,Z(-.24f));
        rig.Beam(new(X(-.40f),2.27f,Z(-.54f)),new(X(-.40f),2.20f,Z(-.24f)),.014f,"#827360",5);
        rig.Beam(new(X(-.40f),2.20f,Z(-.24f)),hook+Vector3.Up*.042f,.005f,"#857458",4);
        rig.Beam(hook+Vector3.Up*.042f,hook,.009f,"#807353",5);
        produce.Beam(hook,hook-Vector3.Up*.234f,.013f,"#6c8251",6);
        for(int j=0;j<3;j++)for(int i=0;i<6-j;i++){
            float phi=i*Tau/(6-j)+j*.68f;var lateral=new Vector3(Cos(phi),0,Sin(phi));
            var p=hook-Vector3.Up*(.034f+j*.060f)+lateral*.019f;
            Vector3[] arc=[p,p+lateral*.064f+Vector3.Down*.052f,p+lateral*.116f+Vector3.Down*.077f,
                           p+lateral*.156f+Vector3.Down*.040f,p+lateral*.171f+Vector3.Down*.005f];
            produce.Shape.Tube(arc,[.007f,.018f,.023f,.017f,.006f],
                new((i+2*j)%3==0?"#a4a254":"#c8ac55"),6,.02f);
        }
        Place(basket,"#d7bd92",owner,.33f,FinishKind.Wood);
        Place(produce,"#f8e8c9",owner,.09f,FinishKind.Paint);
        Place(leaf,"#cde198",owner,.16f,FinishKind.Leaf);
        Place(rig,"#c1bc9d",owner,.31f,FinishKind.Iron);
    }

    private static void KAV2VendorRoof(KAV2Court c,bool greens,Joinery cloth,Joinery zinc,Joinery frame)
    {
        // A pitched rear pan takes runoff; an independent fabric visor folds
        // upward over the handover face. The unequal peak and open corner
        // break the four-post, perfectly flat pavilion silhouette.
        const float h=2.28f,w=.67f,back=-.58f,hinge=-.215f,front=.215f;
        float CanY(float u,float z){
            float slope=z<=hinge?Mathf.Lerp(h+.14f,h,(z-back)/(hinge-back)):Mathf.Lerp(h,h+.16f,(z-hinge)/(front-hinge));
            return slope-.079f*(u+.67f)/1.34f;
        }
        const int n=17;
        for(int j=0;j<n;j++){
            float a=-w+2*w*j/n,b=-w+2*w*(j+1)/n;
            float pa=j%2==0?.025f:.004f,pb=(j&1)==0?.004f:.025f;
            zinc.Shape.FlatQuad(new(a,CanY(a,back)+pa,back),new(b,CanY(b,back)+pb,back),
                              new(b,CanY(b,hinge)+pb,hinge),new(a,CanY(a,hinge)+pa,hinge),
                              new(j%3==0?"#829084":"#9b9d8a"));
            Color main=new(greens?(j/3%2==0?"#b2a06c":"#a68f5d"):(j/3%2==0?"#62867e":"#879b83"));
            float notch=greens?.045f*Sin(j*PI/n):.012f;
            cloth.Shape.FlatQuad(new(a,CanY(a,hinge),hinge),new(b,CanY(b,hinge),hinge),
                               new(b,CanY(b,front)-notch,front),new(a,CanY(a,front)-notch,front),main);
            float low=.105f+(j%3==0?.052f:0);
            cloth.Shape.FlatQuad(new(a,CanY(a,front)-notch,front),new(b,CanY(b,front)-notch,front),
                new(b,CanY(b,front)-notch-low,front+.008f),new(a,CanY(a,front)-notch-low,front+.008f),main.Darkened(.09f));
        }
        foreach(float x in new[]{-.56f,.56f}){
            frame.Beam(new(x,2.01f,-.53f),new(x,CanY(x,back),back),.020f,"#727b68",6);
            frame.Beam(new(x,CanY(x,back)-.014f,back),new(x,CanY(x,hinge)-.011f,hinge),.023f,"#7d816c",6);
            frame.Beam(new(x,CanY(x,hinge)-.011f,hinge),new(x,CanY(x,front)-.024f,front),.018f,"#7b806e",6);
            frame.Beam(new(x,1.94f,-.53f),new(x,CanY(x,front)-.023f,front),.015f,"#717b69",6);
        }
        frame.Beam(new(-.65f,CanY(-.65f,front)-.018f,front),new(.65f,CanY(.65f,front)-.018f,front),.014f,"#6e786a",6);
    }
}
