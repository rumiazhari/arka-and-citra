using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private Node3D districtRoot=null!;
    private readonly List<(Node3D shell,Aabb bounds)> reviewBlocks=new();
    private readonly Joinery riverPaving=new(), handrails=new(), revetment=new();
    private const float Mid=-2.8f, Low=-5.6f;

    // Foundation datum, excluding walking surfaces over the foundation.
    public float SiteElevation(float x,float z){
        if(z<27)return GroundY(x,z);
        if(z<41)return 0;
        if(z<60)return Mid;
        return z>District.Bank(x)&&z<District.Bank(x,2)?District.WaterY:Low;
    }
    private void RiverDistrict(){
        districtRoot=Group("Act1River",Vector3.Zero);
        void Terrace(float z,float end,float y,float width){
            float h=y+9;
            var p=new Vector3(0,y-h/2,(end+z)/2);
            var size=new Vector3(width,h,end-z);
            Mesh(new BoxMesh{Size=size},p,"#796f5b",districtRoot,.77f,FinishKind.Asphalt);
            Solid(districtRoot,p,size);
        }
        Terrace(27,41,0,156);
        Terrace(41,60,Mid,156);
        Terrace(60,76,Low,156);
        foreach(float s in new[]{-1f,1f}){
            Solid(districtRoot,new(56*s,-1,51),new(.24f,14,50));
            Solid(districtRoot,new(43.5f*s,1.2f,27),new(25,2.6f,.24f));
        }
        foreach(var (z,y) in new[]{(41f,0f),(60f,Mid)}){
            Retaining(z,y);
            for(int k=0;k<6;k++)Lane(-55,55,z-2.68f+.31f*k,y,k);
            for(int k=0;k<4;k++)Lane(-55,55,z+6.14f+.31f*k,y+Mid,k);
        }
        foreach(var flight in District.Stairs)Stair(flight);
        foreach(var ramp in District.Ramps)Switchback(ramp);
        var production=Group("ProductionHouses",Vector3.Zero,districtRoot);
        foreach(var plot in District.Plots.Skip(32)){
            var model=RiverCatalogue.Modules.Single(p=>p.Id==plot.Id);
            var o=plot.Footprint[0];
            var grade=new Transform3D(new Basis(Vector3.Up,Mathf.DegToRad(plot.Yaw)),new Vector3(o.X,plot.Ground,o.Y));
            InstallRiverPlot(model,production,grade);
        }
        DenseDistrict();
        RiverReach();
        InformalBank();
        RiverDrainage();
        RiverGardens();
        AlleyServices();
        Place(handrails,"#988671",districtRoot,.65f,FinishKind.Iron);
        Place(revetment,"#b7ad97",districtRoot,.79f,FinishKind.Concrete);
        Place(riverPaving,"#c3b79b",districtRoot,.65f,FinishKind.Asphalt);
    }
    private void Lane(float x,float end,float z,float y,int row){
        for(float u=x+.28f*(row%2);u<end;u+=.61f)
            riverPaving.Plank(u,y+.004f,z,.605f,.014f,.305f,Sin(u*31+row)>.4f?"#999887":"#afaa96");
    }
    private static int RailBays(float length)=>(int)Ceiling(length/1.35f);
    private void Rail(Vector3 a,Vector3 b,float high=.94f){
        int n=RailBays(a.DistanceTo(b));
        for(int i=0;i<=n;i++){
            var p=a.Lerp(b,i/(float)n);
            handrails.Beam(p,p+Vector3.Up*high,.03f,"#705443",5);
        }
        foreach(float h in new[]{high,high*.47f}){
            var d=Vector3.Up*h;
            handrails.Beam(a+d,b+d,.033f,"#80928c");
        }
        var span=b-a;
        var wall=Group("Guard",(a+b)/2,districtRoot);
        wall.RotateY(-Atan2(span.Z,span.X));
        Solid(wall,new(0,high*.5f,0),new(new Vector2(span.X,span.Z).Length()+.075f,high+Abs(span.Y),.075f));
    }
    private void Retaining(float z,float y){
        var lip=new Vector3(0,y,z-.1f);
        float start=-56;
        foreach(var s in District.Stairs.Where(s=>s.Top[2]==z)){
            Rail(lip+Vector3.Right*start,lip+Vector3.Right*(s.Top[0]-s.Width/2));
            start=s.Top[0]+s.Width/2;
        }
        Rail(lip+Vector3.Right*start,lip+Vector3.Right*39.45f);
        Rail(lip+Vector3.Right*41,lip+Vector3.Right*56);
        for(int i=-56;i<56;i++){
            revetment.Plank(i+.5f,y-.13f,z+.018f,.996f,.25f,.085f,"#807662");
            for(int k=0;k<7;k++)for(int u=0;u<2;u++){
                float x=i+u*.5f+.25f*(k%2);
                revetment.Plank(x,y-.43f-.363f*k,z+.015f,.493f,.355f,.074f,
                    Sin(k*61+x*10)>.1f?"#817767":"#645d50");
            }
            if(i%4==0)revetment.Plank(i,y-1.4f,z+.046f,.21f,2.8f,.16f,"#97927e");
        }
    }
    // Local +Z descends. Rotate the thickness offset with the slab so
    // both collider end points touch the corresponding level landing.
    private static void Slope(Node3D n,Vector3 top,float width,float run,float fall){
        float pitch=Atan(fall/run);
        Solid(n,top+new Vector3(0,-fall/2,run/2)+new Basis(Vector3.Right,pitch)*Vector3.Down*.06f,
            new(width,.12f,Sqrt(run*run+fall*fall)),pitch);
    }
    private void Stair(Act1Survey.Flight f){
        var a=Act1Survey.Point(f.Top);
        var n=Group(f.Id,a,districtRoot);
        for(int j=0;j<2;j++){
            var top=new Vector3(0,-1.4f*j,3.52f*j);
            Slope(n,top,f.Width,2.48f,1.4f);
            for(int k=0;k<8;k++){
                float h=2.8f+top.Y-.175f*(k+.5f);
                float z=a.Z+top.Z+.31f*(k+.5f);
                riverPaving.Plank(a.X,a.Y-2.8f+h/2,z,f.Width,h,.311f,k%3==0?"#98917f":"#bbb398");
                riverPaving.Plank(a.X,a.Y-2.8f+h,z+.125f,f.Width,.016f,.042f,"#d4c8a6");
            }
            foreach(float side in new[]{-1,1}){
                var p=a+top+Vector3.Right*(side*f.Width/2);
                Rail(p,p+new Vector3(0,-1.4f,2.48f));
                if(j==0)Rail(p+new Vector3(0,-1.4f,2.48f),p+new Vector3(0,-1.4f,3.52f));
            }
        }
        riverPaving.Plank(a.X,a.Y-2.1f,a.Z+3,f.Width,1.4f,1.04f,"#aca694");
        Solid(n,new(0,-2.1f,3),new(f.Width,1.4f,1.04f));
    }
    private void Switchback(float[][] points){
        var a=Act1Survey.Point(points[0]);
        void Landing(Vector3 p,Vector3 size){
            Mesh(new BoxMesh{Size=size},p-size.Y*Vector3.Up/2,"#827769",districtRoot,.64f,FinishKind.Concrete);
            Solid(districtRoot,p-size.Y*Vector3.Up/2,size);
        }
        Landing(a+new Vector3(-.775f,0,-.375f),new(1.55f,2.8f,2.25f));
        Landing(a+new Vector3(11.8f,-1.4f,1.5f),new(1.6f,1.4f,4.5f));
        for(int i=0;i<=2;i+=2){
            var p=Act1Survey.Point(points[i]);var q=Act1Survey.Point(points[i+1]);
            var ramp=Group("Ramp",p,districtRoot);
            ramp.RotateY(i==0?Mathf.Pi/2:-Mathf.Pi/2);
            Slope(ramp,Vector3.Zero,1.5f,11,1.4f);
            var edge=Vector3.Back*.75f;
            riverPaving.Shape.FlatQuad(p-edge,q-edge,q+edge,p+edge,new("#aaa08a"));
            foreach(float side in new[]{-1,1}){
                Rail(p+side*edge,q+side*edge);
                var l=p+side*edge;var r=q+side*edge;
                revetment.Shape.FlatQuad(l,r,new(r.X,a.Y-2.8f,r.Z),new(l.X,a.Y-2.8f,l.Z),new("#66594b"));
            }
        }
        Rail(a+Vector3.Forward*1.6f,a+Vector3.Forward*.75f);
        Rail(a+new Vector3(-1.55f,0,-1.5f),a+new Vector3(-1.55f,0,.75f));
        Rail(a+new Vector3(-1.55f,0,.75f),a+Vector3.Back*.75f);
        Rail(a+new Vector3(12.6f,-1.4f,-.75f),a+new Vector3(12.6f,-1.4f,3.75f));
        foreach(float z in new[]{-.75f,3.75f})Rail(a+new Vector3(11,-1.4f,z),a+new Vector3(12.6f,-1.4f,z));
    }
}
