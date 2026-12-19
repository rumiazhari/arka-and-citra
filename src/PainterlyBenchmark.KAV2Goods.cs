using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // One counter, not a market made of tiny bottles: two low slatted bins
    // with mounded produce, a tall green bundle, and two returnable storage
    // crates on the lower shelf. All masses stay inside the fitted table.
    private static void KAV2PasarGoods(KAV2Front b,Joinery wood,Joinery paint,Joinery cloth,float top)
    {
        float w=b.W,d=b.D;
        float X(float lx)=>b.X+lx*w;
        float Z(float lz)=>b.Z+(lz-.5f)*d;
        void Slat(float x,float y,float z,float ww,float hh,float dd,string c)=>
            wood.Plank(X(x),y,Z(z),ww*w,hh,dd*d,c);
        void Bin(float u,float y,float z,float ww,float dd,float high,int levels){
            float thick=Min(.022f,d*.06f);
            Slat(u,y+.016f,z,ww,.032f,dd,"#766044");
            foreach(int s in new[]{-1,1}){
                for(int j=0;j<levels;j++){
                    float yy=y+.038f+.068f*j;
                    wood.Plank(X(u),yy,Z(z+s*dd*.5f),w*ww,.049f,thick,j==0?"#997e55":"#aa9167");
                    wood.Plank(X(u+s*ww*.5f),yy,Z(z),thick,.049f,d*dd,"#977b54");
                }
                foreach(int t in new[]{-1,1})
                    wood.Plank(X(u+s*ww*.45f),y+high*.5f,Z(z+t*dd*.42f),thick,high,thick,"#7b6649");
            }
        }
        float y=top+.059f;
        const float left=-.235f, right=.229f;
        Bin(left,y,.50f,.399f,.743f,.202f,2);
        Bin(right,y,.50f,.397f,.744f,.198f,2);
        // Fruit spheres are 55–86 mm actual diameter, not brick-shaped tier markers.
        float radius=Min(.044f,Min(w*.059f,d*.117f));
        for(int j=0;j<3;j++)for(int i=0;i<4;i++){
            float x=left+(i-1.5f)*.082f, z=.259f+j*.217f;
            var p=new Vector3(X(x),y+.049f,Z(z));
            string color=(i+2*j)%4==0?"#a97634":"#ce893f";
            Spin(paint,p,color,(0,0),(radius*.76f,.008f),(radius,radius*.78f),
                       (radius*.87f,radius*1.38f),(radius*.51f,radius*1.64f),(0,radius*1.69f));
            if(j<2 && i<3){
                p+=new Vector3(w*.04f,radius*1.32f,d*.092f);
                Spin(paint,p,(i+j)%3==0?"#ae7134":"#c98034",(0,0),(radius*.83f,radius*.30f),
                     (radius,radius*.87f),(radius*.74f,radius*1.49f),(0,radius*1.65f));
            }
        }
        // Bundles at right are taller than the fruit: a taper of pale stalks
        // and broad sagging greens pivots out of a partly filled back crate.
        for(int i=0;i<4;i++){
            float u=right+(i%2-.5f)*.170f,z=.36f+i/2*.255f;
            var stem=new Vector3(X(u),y+.057f,Z(z));
            for(int k=0;k<4;k++){
                float a=(i*1.7f+k*1.53f),ss=.35f+.10f*(k%3);
                var shoulder=stem+new Vector3(Cos(a)*.035f,.109f,Sin(a)*.026f);
                paint.Beam(stem,shoulder,.008f,"#abb281",4);
                var tip=shoulder+new Vector3(Cos(a)*.092f,ss*.31f,Sin(a)*.054f);
                cloth.Shape.Leaf(shoulder,tip,.061f+.009f*(i%2),
                    new Color(k%2==0?"#456b44":"#66854b"));
            }
        }
        // Spare empties sit below the top, in the seller's reach.
        float baseY=.262f;
        Bin(-.206f,baseY,.49f,.392f,.52f,.189f,2);
        Bin(.199f,baseY,.49f,.321f,.48f,.170f,2);
        // A scale sits on the between-bin rear lip; its face is upright.
        paint.Plank(X(.001f),y+.046f,Z(.831f),w*.078f,.076f,d*.142f,"#516b66");
        paint.Beam(new(X(.001f),y+.083f,Z(.831f)),new(X(.001f),y+.206f,Z(.811f)),.012f,"#697d70");
        paint.Plank(X(.001f),y+.143f,Z(.815f),w*.082f,.074f,.021f,"#c6bb8f");
    }
}
