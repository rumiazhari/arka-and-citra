using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private readonly List<Node3D> perimeter=new();
    private void Boundary()
    {
        void Wall(Node3D side,float start,float length)
        {
            Solid(side,new(start+length/2,1.5f,0),new(length,3,.32f));
            int count=(int)Ceiling(length/3.15f);
            float width=length/count;
            for(int i=0;i<count;i++){
                var n=Group("Bay",new(start+(i+.5f)*width,0,0),side);
                perimeter.Add(n);
                var stucco=new Joinery();var stone=new Joinery();
                stucco.Plank(0,1.49f,0,width,2.98f,.32f);
                stone.Plank(-width/2,1.56f,0,.29f,3.12f,.48f);
                stone.Plank(0,3,0,width,.14f,.45f);
                stone.Plank(0,.33f,0,width,.66f,.39f);
                for(int j=0;j<6;j++){
                    float x=width*(j-2.5f)/6;
                    stone.Plank(x,.75f+.06f*Sin(i+j),0,width/6-.014f,.22f,.362f);
                }
                Place(stucco,i%5==2?"#aea185":"#bcb49f",n,.88f,kind:i%5==2?FinishKind.Brick:FinishKind.Limewash);
                Place(stone,"#677368",n,.72f,kind:FinishKind.Concrete);
            }
        }
        // Follow the back boundaries of the plots, breaking at both portals.
        Vector2[] trace={new(-28,5.98f),new(-27.5f,1),new(-25,-5),new(-25,-12),
            new(-24.4f,-20.15f),new(3,-21.65f),new(8,-24.8f),new(22,-23.1f),
            new(27.6f,-20.4f),new(26.8f,-6),new(26.2f,4),new(28,11.68f),
            new(28,16.32f),new(25,25.6f),new(13,26.2f),new(-6,26.5f),
            new(-16,25.5f),new(-26.9f,21.7f),new(-28,10.62f)};
        for(int i=1;i<trace.Length;i++){
            if(i==12)continue;
            var a=trace[i-1];var delta=trace[i]-a;
            var segment=Group("Boundary",new(a.X,0,a.Y));
            segment.RotateY(-delta.Angle());
            // Break only the south rear wall, leaving both vehicle gates shut.
            float cursor=-.04f;
            if(i>=14)foreach(float x in new[]{16.3f,-4.65f,-25.16f}){
                if(x>=a.X || x<=trace[i].X)continue;
                float t=(x-a.X)/delta.X*delta.Length();
                if(t>cursor+1)Wall(segment,cursor,t-1-cursor);
                cursor=t+1;
            }
            if(cursor<delta.Length())Wall(segment,cursor,delta.Length()+.04f-cursor);
        }
        foreach(int side in new[]{-1,1}){
            var n=Group("RoadEnd",new(28*side,0,0));
            n.RotateY(-Mathf.Pi/2);
            float z=side==1?14:8.3f;
            var gate=Group("Portal",new(z,0,0),n);
            perimeter.Add(gate);
            Solid(gate,new(0,1.6f,0),new(4.64f,3.2f,.38f));
            var steel=new Joinery();var tin=new Joinery();var paint=new Joinery();
            foreach(int s in new[]{-1,1}){
                Box(new(2.32f*s,1.83f,0),new(.47f,3.66f,.63f),"#b8ac8e",gate);
                for(int j=0;j<14;j++){
                    float x=s*(.077f+j*.15f);
                    tin.Plank(x,1.52f,0,.151f,3,.115f+j%2*.042f);
                }
                foreach(float y in new[]{.14f,1.55f,2.95f})steel.Plank(1.05f*s,y,0,2.1f,.12f,.23f);
                steel.Plank(.058f*s,1.54f,0,.115f,3.08f,.23f);
                foreach(int face in new[]{-1,1}){
                    float t=.122f*face;
                    steel.Beam(new(.08f*s,.15f,t),new(2.08f*s,2.92f,t),.071f,"#ffffff",4);
                    for(int k=0;k<7;k++)paint.Plank(s*(.23f+k*.27f),1.55f,t,.135f,.104f,.019f);
                }
            }
            steel.Plank(0,3.32f,0,4.88f,.44f,.42f);
            for(int k=0;k<32;k++){
                float x=-2.72f+k*.17f;
                foreach(float s in new[]{-1f,1f})
                    paint.Shape.Quad(new(x,3.97f,0),new(x+.17f,3.97f,0),new(x+.17f,3.58f,s*.94f),new(x,3.58f,s*.94f),
                        new Color(k%2==0?"#b36544":"#894327"));
            }
            Place(steel,"#313b39",gate,kind:FinishKind.Iron);Place(tin,"#44746d",gate,.6f,kind:FinishKind.Iron);Place(paint,"#d0ab71",gate);
            var label=Group("Board",new(0,3.32f,.222f*side),gate);
            if(side<0)label.RotateY(Mathf.Pi);
            Sign(label,"PORTAL  •  RT 04",Vector3.Zero,.26f);
        }
    }
}
