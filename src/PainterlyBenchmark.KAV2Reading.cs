using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void KAV2ReadingCorner(KAV2Court c)
    {
        var host=KAV2MetricDisplay(c,"SudutBacaDanPengembalian");
        var wood=new Joinery();var paper=new Joinery();var cover=new Joinery();var metal=new Joinery();
        float r=c.Seed.Radius;
        Color[] jackets=[new("#a86457"),new("#557b81"),new("#b3925a"),new("#6a855e"),
                         new("#86799c"),new("#ad8066"),new("#658e87")];
        void P(Joinery j,float x,float y,float z,float w,float h,float d,string col)=>
             j.Plank(x,y,z,w,h,d,col);
        void Rack(float x,float y,float z,float w,float d){
            P(wood,x,y,z,w,.029f,d,"#a38a66");
            P(wood,x,y+.039f,z+d*.5f-.008f,w,.052f,.014f,"#827751");
        }
        // Shelf occupies the LEFT side, the writing surface returns along
        // the right. Their different heights and orientations make a nook,
        // unlike a bench with identical boxes stacked along the entire back.
        float x0=-.285f*r,z0=-.422f*r,sw=.728f*r,sd=.241f*r;
        foreach(float side in new[]{-1f,1f}){
            P(wood,x0+side*(sw/2-.015f),.86f,z0,.03f,1.67f,sd,"#8a7c62");
            P(wood,x0+side*(sw/2-.03f),.088f,z0,.061f,.135f,sd+.012f,"#796c58");
        }
        P(wood,x0,1.03f,z0-sd/2+.009f,sw-.03f,1.14f,.017f,"#779784");
        // Three heights: oversize picture books, pocket spines and the two
        // face-out illustrated books a child in the gang can actually see.
        float[] levels=[.47f,.825f,1.188f];
        for(int row=0;row<levels.Length;row++){
            float sy=levels[row];Rack(x0,sy,z0,sw,sd);
            if(row==2){
                int n=sw>1f?3:2;
                for(int j=0;j<n;j++){
                    var col=jackets[(j+row+c.Id)%jackets.Length];
                    float bw=Min(.193f,sw*.86f/n),h=(.241f+.024f*(j%2)),coverX=x0+(j-(n-1)*.5f)*sw*.83f/n;
                    float front=z0+.065f*r;
                    Vector3 Face(float u,float v,float o=0)=>new(coverX+u,sy+.018f+v,front-.18f*v+o);
                    cover.Shape.FlatQuad(Face(-bw*.5f,0),Face(bw*.5f,0),Face(bw*.5f,h),Face(-bw*.5f,h),col);
                    cover.Shape.FlatQuad(Face(-bw*.5f,0,-.021f),Face(-bw*.5f,h,-.021f),Face(-bw*.5f,h),Face(-bw*.5f,0),col.Darkened(.19f));
                    paper.Shape.FlatQuad(Face(-bw*.47f,h,-.018f),Face(bw*.47f,h,-.018f),Face(bw*.47f,h,-.002f),Face(-bw*.47f,h,-.002f),new("#d3cab1"));
                    // Original abstract kite and horizon, not counterfeit covers.
                    paper.Shape.FlatTri(Face(-bw*.323f,h*.42f,.002f),Face(bw*.29f,h*.44f,.002f),Face(.01f,h*.75f,.002f),new("#decf99"));
                    cover.Shape.FlatTri(Face(-bw*.25f,h*.401f,.003f),Face(bw*.32f,h*.409f,.003f),Face(bw*.23f,h*.30f,.003f),col.Lightened(.32f));
                    for(int line=0;line<2;line++){
                        float y=h*(.170f+.077f*line);
                        paper.Shape.FlatQuad(Face(-bw*.32f,y,.002f),Face(bw*(line==0?.26f:.09f),y,.002f),Face(bw*(line==0?.26f:.09f),y+.004f,.002f),Face(-bw*.32f,y+.004f,.002f),new("#d7d3bd"));
                    }
                }
            }else{
                int n=System.Math.Clamp((int)((sw-.16f)/.052f),8,20);
                float gap=.004f,x=x0-sw*.43f;
                for(int j=0;j<n;j++){
                    float w=.023f+.006f*((j*3+row+c.Id)%5),h=.165f+.015f*((j*7+row*4+c.Id)%7);
                    float d=.124f+.008f*((j+2*row)%4),z=z0-.018f*r+.010f*((j+c.Id)%3);
                    if(x+w>x0+sw*.42f)break;
                    string col="#"+jackets[(3*j+row+c.Id)%jackets.Length].ToHtml(false);
                    // Pages and front- and back-cover boards share a real
                    // bottom support. Thin pale stripe belongs on the spine.
                    P(paper,x+w/2,sy+h/2+.015f,z,w-.005f,h-.006f,d-.008f,"#cfc7af");
                    P(cover,x+.0016f,sy+h/2+.015f,z,.003f,h,d,col);
                    P(cover,x+w-.0016f,sy+h/2+.015f,z,.003f,h,d,col);
                    P(cover,x+w/2,sy+h/2+.015f,z+d/2,w,h,.007f,col);
                    if((j&1)==0)P(paper,x+w/2,sy+h*.63f,z+d/2+.004f,w*.58f,.021f,.002f,"#cecdb7");
                    x+=w+gap;
                }
            }
        }
        // Desk sits at a different height from the book rack. Its pale open
        // spread has a gutter and fan of curled pages, with the thin cover
        // at the same tilt underneath. No floating book in front of a desk.
        float dx=.344f*r,dz=-.245f*r,dw=.51f*r,dd=.284f*r;
        P(wood,dx,.729f,dz,dw,.043f,dd,"#b49770");
        foreach(float s in new[]{-.40f,.40f})P(wood,dx+s*dw,.361f,dz-dd*.29f,.048f,.726f,.047f,"#82745d");
        P(wood,dx,.404f,dz-dd*.34f,dw*.85f,.033f,.063f,"#8b7962");
        var origin=new Vector3(dx,.754f,dz+.01f);
        float bw2=Min(.168f,dw*.358f),bk=Min(.21f,dd*.80f);
        foreach(float sign in new[]{-1f,1f}){
            const int N=6;
            Vector3 Page(float t,float zz,float lift,bool top){
                float yy=.012f+.024f*Sin(t*PI*.85f)+t*.021f+(top?.006f:0);
                return origin+new Vector3(sign*bw2*t,yy+lift,.5f*bk*zz+.009f*Sin(t*PI));
            }
            for(int j=0;j<N;j++){
                float a=j/(float)N,b=(j+1)/(float)N;
                cover.Shape.FlatQuad(Page(a,-1.015f,-.010f,false),Page(b,-1.015f,-.010f,false),Page(b,1.015f,-.010f,false),Page(a,1.015f,-.010f,false),new("#69847b"));
                paper.Shape.FlatQuad(Page(a,-1,0,true),Page(b,-1,0,true),Page(b,1,0,true),Page(a,1,0,true),new(j<2?"#cbc8ad":"#ddd5bb"));
                paper.Shape.FlatQuad(Page(a,1,0,true),Page(b,1,0,true),Page(b,1,-.007f,false),Page(a,1,-.007f,false),new("#b4b39c"));
            }
            for(int k=0;k<5;k++){
                float z=k*.235f-.57f;
                cover.Shape.FlatQuad(Page(.19f,z,.0015f,true),Page(.79f,z,.0015f,true),
                    Page(.79f,z+.019f,.0015f,true),Page(.19f,z+.019f,.0015f,true),new("#94a092"));
            }
        }
        // A closed return chest stands on the ORIGINAL side parcel, where
        // players already walk around it. Add a dark real slot between leaves.
        float cx=.59f*r,cz=.26f*r,cw=.255f*r,cd=.271f*r;
        P(wood,cx,.202f,cz,cw,.38f,cd,"#8c9578");
        P(wood,cx,.413f,cz-cd*.22f,cw+.010f,.028f,cd*.47f,"#a6a78a");
        P(wood,cx,.413f,cz+cd*.331f,cw+.010f,.028f,cd*.29f,"#9ea086");
        P(metal,cx,.400f,cz+cd*.093f,cw*.94f,.007f,cd*.14f,"#444e48");
        P(cover,cx,.318f,cz+cd/2+.003f,cw*.52f,.069f,.004f,"#657e74");
        Place(wood,"#d6bf9a",host,.41f,FinishKind.Wood);
        Place(paper,"#ede6cf",host,.08f,FinishKind.Fabric);
        Place(cover,"#e7d8bb",host,.12f,FinishKind.Paint);
        Place(metal,"#c1c2b5",host,.42f,FinishKind.Iron);
    }

    private static void KAV2ReadAwning(Joinery frame,Joinery textile){
        // A cantilevered partial canopy over the shelf, not another vendor
        // pavilion. The desk at right keeps open headroom and a brighter sky.
        const float l=-.669f,r=.211f,back=-.588f,front=.143f;
        foreach(float x in new[]{-.56f,.13f}){
            frame.Beam(new(x,1.58f,-.524f),new(x,2.18f,-.525f),.017f,"#778170",5);
            frame.Beam(new(x,1.85f,-.525f),new(x,2.012f,front),.015f,"#8a8d70",5);
            frame.Beam(new(x,2.17f,-.52f),new(x,2.012f,front),.021f,"#768773",5);
        }
        for(int i=0;i<8;i++){
            float x=l+(r-l)*i/8f,b=l+(r-l)*(i+1)/8f;
            float y=2.159f-.016f*Sin(i*PI/8),yy=2.159f-.016f*Sin((i+1)*PI/8);
            textile.Shape.FlatQuad(new(x,y,back),new(b,yy,back),new(b,yy-.156f,front),new(x,y-.156f,front),
                                   new(i/2%2==0?"#879b83":"#a9b696"));
        }
        frame.Beam(new(l,2.002f,front),new(r,2.002f,front),.014f,"#819382",5);
    }
}
