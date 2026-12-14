using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void Roof(Lot l,bool turned=false,float lift=0)
    {
        float w=l.W,d=l.D;
        var cover=new Joinery();
        var ridge=new Joinery();
        if(l.Roof=="kubah"){
            cover.Plank(w/2,.06f,-d/2,w+.28f,.18f,d+.52f);
            cover.Plank(w/2,.2f,-d/2,w-.25f,.14f,d-.25f);
            Place(cover,"#e3cf9e",l.Cap);
            Vector3 c=new(w/2,.25f,-d/2);
            ridge.Beam(c,c+Vector3.Up*.64f,2.04f,"#ffffff",32);
            for(int j=0;j<28;j++){
                float a=j*Mathf.Tau/28;
                var p=c+new Vector3(Cos(a)*2.04f,.31f,Sin(a)*2.04f);
                ridge.Beam(p-Vector3.Up*.24f,p+Vector3.Up*.24f,.102f,"#15332f");
            }
            ridge.Beam(c+Vector3.Up*2.52f,c+Vector3.Up*3.63f,.048f);
            Place(ridge,"#c5a461",l.Cap);
            var dome=new Sculpt();
            Vector3 Point(int i,int j){
                float a=i*Mathf.Tau/48,b=j*Mathf.Pi/32;
                return c+new Vector3(Cos(a)*Cos(b)*2.17f,.61f+2.07f*Sin(b),Sin(a)*Cos(b)*2.17f);
            }
            for(int i=0;i<48;i++){
                for(int j=0;j<15;j++)dome.Quad(Point(i,j),Point(i+1,j),Point(i+1,j+1),Point(i,j+1),new Color(i%4==0?"#91bda1":"#f9f7e5"));
                dome.Tri(Point(i,15),Point(i+1,15),Point(0,16),Colors.White);
            }
            Authored(dome,Vector3.Zero,"#267069",l.Cap);
            return;
        }
        bool metal=l.Roof=="seng";
        float height=metal?Min(.94f,d*.115f):Min(2.32f,d*(.232f+.018f*(l.Style%4)));
        float hip=l.Roof=="limas"?Min(w*.42f,d*.36f):0;
        var a0=new Vector3(.01f,.05f,turned?-.158f:.49f);
        var a1=new Vector3(w-.01f,.05f,turned?-.158f:.49f);
        var b0=new Vector3(.01f,.05f,turned?-d+.158f:-d-.18f);
        var b1=new Vector3(w-.01f,.05f,turned?-d+.158f:-d-.18f);
        var r0=new Vector3(.01f+hip,height,-d*(l.Style%2==0?.56f:.39f));
        var r1=new Vector3(w-.01f-hip,height,r0.Z);
        // Taper successive overlapping courses into the hip. Raised pans
        // catch the overcast light along each fired tile and folded sheet.
        void Pitch(Vector3 left,Vector3 right,Vector3 topLeft,Vector3 topRight){
            cover.Shape.HardFaces(true);
            if(topLeft==topRight)cover.Shape.Tri(left,right,topLeft,new Color("#754934"));
            else cover.Shape.Quad(left,right,topRight,topLeft,new Color("#825c4b"));
            cover.Shape.HardFaces(false);
            int rows=metal?2:(int)(left.DistanceTo(topLeft)/.34f);
            for(int j=0;j<rows;j++){
                float t=(float)j/rows,u=(j+1f)/rows;
                var a=left.Lerp(topLeft,t);var b=right.Lerp(topRight,t);
                var c=left.Lerp(topLeft,u);var e=right.Lerp(topRight,u);
                int count=System.Math.Max(1,(int)(a.DistanceTo(b)/(metal?.145f:.245f)));
                for(int i=0;i<count;i++){
                    // Replacement tiles arrive in lots, with isolated older pieces retained.
                    float bloom=2.55f*(Fleck(i/4,j/3,l.Style)-.5f)+1.27f*(Fleck(i,j,l.Style+11)-.5f);
                    bool mend=Fleck(i/6,j,l.Style)>.74f;
                    var color=Shade(metal?(mend?"#c9af98":"#f1f0e7"):(bloom<-.92f?"#735d4e":bloom>1.25f?"#ffc680":"#d79c6b"),metal?.08f:.27f);
                    if(!metal && elapsedDays>=90 && Upkeep(l.Id)==Care.Vacant && j>0 &&
                       Fleck(i,j,l.Style+31)<(elapsedDays==365?.073f:.018f))continue;
                    // Rounded ridge and shallow pan, rolled seam on sheet metal.
                    int slices=metal?3:5;
                    float Crown(int index){
                        float t=(float)index/slices;
                        return metal?.028f*Sin(Mathf.Pi*t):.052f*Pow(Sin(Mathf.Pi*t*.999f),3)-.009f*Sin(Mathf.Tau*t);
                    }
                    for(int k=0;k<slices;k++){
                        float m=(i+(float)k/slices)/count,n=(i+(k+1f)/slices)/count;
                        var lip=Vector3.Up*(metal?.009f:.024f);
                        var start=Vector3.Up*Crown(k);
                        var end=Vector3.Up*Crown(k+1);
                        var p=a.Lerp(b,m)+lip+start;
                        var q=a.Lerp(b,n)+lip+end;
                        var s=c.Lerp(e,m)+start;
                        var v=c.Lerp(e,n)+end;
                        if(c==e)cover.Shape.Tri(p,q,c,color);
                        else cover.Shape.Quad(p,q,v,s,color);
                        cover.Shape.HardFaces(true);
                        cover.Shape.Quad(p-lip,q-lip,q,p,color.Darkened(.36f));
                        cover.Shape.HardFaces(false);
                    }
                }
            }
            ridge.Beam(left,right,.085f);
        }
        Pitch(a0,a1,r0,r1);Pitch(b1,b0,r1,r0);
        if(hip>0){
            Pitch(a1,b1,r1,r1);Pitch(b0,a0,r0,r0);
        }else{
            var gables=new Sculpt();
            gables.Tri(a0,b0,r0,Colors.White);gables.Tri(b1,a1,r1,Colors.White);
            Authored(gables,Vector3.Zero,l.Paint,l.Cap,kind:FinishKind.Limewash);
        }
        EaveStructure(l,turned,lift,a0,a1,b0,b1,r0,r1);
        ridge.Beam(r0,r1,.13f);
        ridge.Beam(a0,r0,.084f);ridge.Beam(b0,r0,.084f);
        ridge.Beam(a1,r1,.084f);ridge.Beam(b1,r1,.084f);
        Place(ridge,metal?"#656960":"#9e4e34",l.Cap,kind:metal?FinishKind.Zinc:FinishKind.Clay);
        Place(cover,metal?(l.Style%3==0?"#788f9b":"#94948b"):
            new[]{"#dc784a","#c37357","#b66746","#e58a55"}[l.Style%4],l.Cap,.54f,kind:metal?FinishKind.Zinc:FinishKind.Clay);
    }

    private void Laundry(Node3D n,Vector3 a,Vector3 b)
    {
        var posts=new Joinery();
        var cloth=new Sculpt();
        foreach(var p in new[]{a,b})posts.Beam(p,p+Vector3.Up*1.83f,.028f);
        Vector3 Line(float t)=>a.Lerp(b,t)+Vector3.Up*(1.8f-.16f*Sin(t*Mathf.Pi));
        for(int j=0;j<12;j++)posts.Beam(Line(j/12f),Line((j+1)/12f),.009f);
        for(int j=0;j<5;j++){
            var col=new Color(new[]{"#cf6452","#f0ebcb","#8597be","#e2b953","#66988d"}[j]);
            float length=R(.47f,.88f);
            Vector3 P(int i,int k)=>Line(.04f+j*.19f+i*.016f)+new Vector3(.03f*k,-length*k*.25f,.044f*Sin(i*1.7f+k*.38f)+k*.024f)*(k==0?0:1);
            // Each row has a known vertical drop from the line.
            cloth.Flex=p=>{
                var span=b-a;
                float t=Mathf.Clamp((p-a).Dot(span)/span.LengthSquared(),0,1);
                float drop=Mathf.Clamp((Line(t).Y-p.Y)/length,0,1);
                return drop*drop*.16f;
            };
            for(int i=0;i<9;i++)for(int k=0;k<4;k++)
                cloth.Quad(P(i,k),P(i+1,k),P(i+1,k+1),P(i,k+1),k==2&&j%2==0?Colors.White:col);
        }
        Place(posts,"#514938",n);Authored(cloth,Vector3.Zero,"#d4d4c9",n,kind:FinishKind.Fabric);
    }
    private void Tank(Node3D n,float x,float z,float lift=0)
    {
        var tank=new Joinery();
        Vector3 P(float h)=>new(x,h+lift,z);
        tank.Shape.Tube(new[]{P(0),P(.14f),P(1.4f),P(1.58f),P(1.68f)},new[]{.54f,.67f,.67f,.53f,.25f},Colors.White,24,0);
        for(int j=0;j<5;j++)tank.Beam(P(.23f+j*.24f),P(.29f+j*.24f),.69f,"#e4b785",24);
        Place(tank,"#d77c39",n);
        Cylinder(P(1.72f),.28f,.095f,"#363d3b",n);
        Solid(n,P(.8f),new(1.31f,1.6f,1.31f));
    }
}
