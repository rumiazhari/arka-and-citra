using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private static readonly string[] ScrapMetal=["#857f70","#5b6969","#744a36","#9b6444","#b2a58c","#405d65","#69534a"];
    private static readonly string[] ScrapWood=["#796043","#927b59","#55483b","#a18b69","#685747","#b1a082"];
    private static readonly string[] ScrapCloth=["#365c89","#477fa5","#797e66","#a79d83","#785c51"];
    private static float Fr(int a,int b,int c)=>.5f+.5f*Sin(a*17.13f+b*71.79f+c*13.37f);
    private static string Pick(string[] a,int i)=>a[System.Math.Abs(i)%a.Length];

    // Individual sheet edges, seam ribs, bent corners and mismatched repair patches.
    private void SalvageRoof(Joinery sheets,Joinery wall,float w,float d,float h,int seed)
    {
        float ridge=.42f+.16f*Fr(seed,3,7), rise=.42f+d*(.07f+.06f*Fr(seed,1,3));
        float H(float x,float z)=>h+.12f+rise*(1-Abs((z+d*ridge)/(z>-d*ridge?d*ridge:d*(1-ridge))))+
            .12f*Sin(x*.73f+seed)+.08f*(x/w);
        float X(float x)=>Mathf.Clamp(x,0,w);
        float Z(float z)=>Mathf.Clamp(z,-d,0);
        int nx=(int)Ceiling(w/.62f);
        for(int i=0;i<nx;i++){
            float xa=w*i/nx-.08f,xb=w*(i+1)/nx+.06f;
            float extra=.12f+.16f*Fr(seed,i,9);
            float[] zs=[-d-extra,-d*ridge-.035f,-d*ridge+.035f,.23f+extra];
            for(int j=0;j<3;j+=2){
                float za=zs[j],zb=zs[j+1];
                var col=new Color(Pick(ScrapMetal,seed+i/2+j*3));
                float lift=.035f+.065f*Fr(seed,i,j);
                int ribs=8;
                Vector3 V(float x,float z,int r)=>new(x,H(X(x),Z(z))+lift+.023f*(r%2),z);
                for(int r=0;r<ribs;r++){
                    float a=Mathf.Lerp(xa,xb,r/(float)ribs),b=Mathf.Lerp(xa,xb,(r+1f)/ribs);
                    sheets.Shape.FlatQuad(V(a,za,r),V(b,za,r+1),V(b,zb,r+1),V(a,zb,r),col.Darkened(.08f*(r%2)));
                }
                if((i+seed+j)%5==0){
                    float z0=Mathf.Lerp(za,zb,.25f),z1=Mathf.Lerp(za,zb,.71f);
                    var patch=new Color(Pick(ScrapMetal,seed+i+j+4));
                    sheets.Shape.FlatQuad(V(xa+.02f,z0,0)+Vector3.Up*.065f,V(xb-.02f,z0,0)+Vector3.Up*.065f,
                        V(xb-.02f,z1,0)+Vector3.Up*.065f,V(xa+.02f,z1,0)+Vector3.Up*.065f,patch);
                }
            }
        }
        for(int i=0;i<16;i++){
            float x0=w*i/16,x1=w*(i+1)/16;
            foreach(float z in new[]{0f,-d})wall.Shape.FlatQuad(new(x0,h,z),new(x1,h,z),new(x1,H(x1,z),z),new(x0,H(x0,z),z),new Color(Pick(ScrapWood,seed+i)));
            float z0=-d*i/16,z1=-d*(i+1)/16;
            foreach(float x in new[]{0f,w})wall.Shape.FlatQuad(new(x,h,z0),new(x,h,z1),new(x,H(x,z1),z1),new(x,H(x,z0),z0),new Color(Pick(ScrapMetal,seed+i)));
        }
        for(int i=0;i<nx;i++){
            float a=w*i/nx,b=w*(i+1)/nx;
            sheets.Beam(new(a,H(a,-d*ridge)+.09f,-d*ridge),new(b,H(b,-d*ridge)+.09f,-d*ridge),.047f,Pick(ScrapMetal,i+seed));
        }
    }
    // Cladding restricted to solid side walls and rear masonry bands. Existing
    // doors, glazing, interior floor plans and collision geometry stay intact.
    private void SalvageSkin(Node3D n,float w,float d,float h,int seed,bool frontBand)
    {
        var wood=new Joinery();var tin=new Joinery();var fabric=new Joinery();
        for(int side=0;side<2;side++){
            float x=side==0?-.058f:w+.058f, sign=side==0?-1:1;
            for(float z=-.18f;z>-d+.14f;){
                float span=Min(.31f+.34f*Fr(seed,(int)(-z*17),side),z+d-.04f);
                if(span<.05f)break;
                int id=(int)(-z*31)+seed+side;
                float lo=.08f+.13f*Fr(seed,id,5),hi=h-.12f-.23f*Fr(seed,id,2);
                if(id%3==0){
                    wood.Plank(x, (lo+hi)/2,z-span/2,.055f,hi-lo,span-.018f,Pick(ScrapWood,id));
                    wood.Beam(new(x+sign*.03f,lo,z-.015f),new(x+sign*.03f,hi,z-.025f),.025f,Pick(ScrapWood,id+2));
                }else{
                    for(int r=0;r<5;r++)tin.Plank(x+sign*.014f*(r%2),(lo+hi)/2,z-(r+.5f)*span/5,.04f,hi-lo,span/5+.007f,Pick(ScrapMetal,id));
                }
                if(id%5==0){
                    float zz=z-span*.5f,y=h*.52f;
                    var c=new Color(Pick(ScrapCloth,id));
                    fabric.Shape.FlatQuad(new(x+sign*.065f,y+.45f,zz-.23f),new(x+sign*.065f,y+.39f,zz+.23f),
                        new(x+sign*.09f,y-.38f,zz+.18f),new(x+sign*.08f,y-.47f,zz-.20f),c);
                }
                z-=span;
            }
            foreach(float y in new[]{.24f,h*.53f,h-.19f})
                wood.Beam(new(x+sign*.04f,y,-.08f),new(x+sign*.04f,y+.06f,-d+.08f),.042f,Pick(ScrapWood,seed+side));
        }
        if(frontBand){
            for(float x=.13f;x<w-.14f;x+=.23f){
                float y=h-.27f-.04f*Fr(seed,(int)(x*20),2);
                tin.Plank(x,y,.075f,.22f,.36f,.036f,Pick(ScrapMetal,seed+(int)(x*3)));
            }
        }
        // Rear sill-level patches avoid covering windows and service doorway.
        for(float x=.15f;x<w*.56f;x+=.27f)
            wood.Plank(x,.34f,-d-.047f,.25f,.56f,.052f,Pick(ScrapWood,seed+(int)(x*20)));
        Place(wood,"#c6b69a",n,.47f,FinishKind.Wood);
        Place(tin,"#b5b1a4",n,.53f,FinishKind.Zinc);
        Place(fabric,"#cbc4b0",n,.34f,FinishKind.Paint);
    }
    private void SalvageTarp(Node3D n,float w,float h,int seed){
        var sheet=new Joinery();var ties=new Joinery();
        float a=.08f,b=Min(w-.08f,a+1.15f+1.3f*Fr(seed,2,9));
        float reach=.46f+.18f*Fr(seed,4,7);
        for(int i=0;i<12;i++){
            float x0=Mathf.Lerp(a,b,i/12f),x1=Mathf.Lerp(a,b,(i+1)/12f);
            Vector3 V(float x,float z)=>new(x,h-.21f*z/reach-.10f*Sin((x-a)/(b-a)*Mathf.Pi)*(z/reach),z);
            sheet.Shape.FlatQuad(V(x0,.05f),V(x1,.05f),V(x1,reach),V(x0,reach),new Color(Pick(ScrapCloth,seed)));
        }
        foreach(float x in new[]{a,b}){
            ties.Beam(new(x,h,.03f),new(x,h-.21f,reach),.024f,Pick(ScrapWood,seed));
            ties.Beam(new(x,h-.21f,reach),new(x,h+.3f,.02f),.009f,"#50483c");
        }
        Place(sheet,"#d2cbbd",n,.3f,FinishKind.Paint);
        Place(ties,"#b19f81",n,.45f,FinishKind.Wood);
    }
}
