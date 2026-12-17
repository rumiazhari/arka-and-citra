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
            for(int k=0;k<3;k++)Lane(-55,55,z-2.25f+.31f*k,y,k);
            for(int k=0;k<2;k++)Lane(-55,55,z+6.14f+.31f*k,y+Mid,k);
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
        OrganicYards();
        Place(handrails,"#988671",districtRoot,.65f,FinishKind.Iron);
        Place(revetment,"#b7ad97",districtRoot,.79f,FinishKind.Concrete);
        Place(riverPaving,"#c3b79b",districtRoot,.65f,FinishKind.Asphalt);
    }
    private void Lane(float x,float end,float z,float y,int row){
        const float approachX=13f;
        for(float u=x+.28f*(row%2);u<end;u+=.61f){
            int seed=(int)(u*10);
            float noise=Fr(seed,row,(int)z);
            float f=Mathf.Clamp((Abs(u-approachX)-3f)/5f,0f,1f);
            float weight=z>=57f?1f-f*f*(3f-2f*f):0f;
            if(noise<=.25f+.11f*weight)continue;
            if(weight<=0f){
                riverPaving.Plank(u,y+.004f,z,.605f,.014f,.305f,Sin(u*31+row)>.4f?"#999887":"#afaa96");
                continue;
            }
            float drift=weight*(.23f*Sin((u-approachX)*.69f)+.035f*(2f*Fr(seed,7,row)-1f));
            float length=.605f-weight*(.05f+.19f*Fr(seed,8,row));
            float depth=.305f-weight*(.045f+.08f*Fr(seed,9,row));
            string tone=noise>.78f?"#8f8977":noise>.54f?"#99917d":"#827963";
            riverPaving.Plank(u,y+.004f,z+drift,length,.014f,depth,tone);
        }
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
            RoughRail(lip+Vector3.Right*start,lip+Vector3.Right*(s.Top[0]-s.Width/2));
            start=s.Top[0]+s.Width/2;
        }
        RoughRail(lip+Vector3.Right*start,lip+Vector3.Right*39.45f);
        RoughRail(lip+Vector3.Right*41,lip+Vector3.Right*56);
        var soil=new Joinery();
        for(int i=-56;i<56;i++){
            // Distinct eroded sections and local household repairs, rather than
            // repeating municipal stonework. Foundations remain at surveyed datum.
            bool repair=Fr(i,(int)z,4)>.72f;
            for(int k=0;k<6;k++){
                float ya=y-k*2.8f/6,yb=y-(k+1)*2.8f/6;
                float D(float x,int j)=>z+.023f+.12f*Fr((int)x,j,(int)z);
                soil.Shape.FlatQuad(new(i,ya,D(i,k)),new(i+1,ya,D(i+1,k)),
                    new(i+1,yb,D(i+1,k+1)),new(i,yb,D(i,k+1)),
                    new Color(repair?"#85786a":k<2?"#8f7b5c":"#6d5942").Darkened(.12f*Fr(i,k,6)));
            }
            if(repair){
                for(int k=0;k<4;k++)revetment.Plank(i+.5f,y-1.55f-k*.25f,z+.12f,.94f,.23f,.08f,k%2==0?"#8d6c52":"#a08a6e");
            }else if(i%3==0){
                revetment.Beam(new(i,y-.04f,z+.12f),new(i+.14f,y-1.2f,z+.20f),.043f,"#71634b",5);
            }
        }
        Place(soil,"#ac9475",districtRoot,.8f,FinishKind.Asphalt);
    }
    // Local +Z descends. Rotate the thickness offset with the slab so
    // both collider end points touch the corresponding level landing.
    private static void Slope(Node3D n,Vector3 top,float width,float run,float fall){
        float pitch=Atan(fall/run);
        Solid(n,top+new Vector3(0,-fall/2,run/2)+new Basis(Vector3.Right,pitch)*Vector3.Down*.06f,
            new(width,.12f,Sqrt(run*run+fall*fall)),pitch);
    }
    // Informally worn earthen inclines. Existing surveyed endpoints are
    // retained; the physical walk plane is now one continuous slope.
    private void Stair(Act1Survey.Flight f){
        var a=Act1Survey.Point(f.Top);
        var n=Group(f.Id,a,districtRoot);
        Slope(n,Vector3.Zero,f.Width,6,2.8f);
        var dirt=new Joinery();var timber=new Joinery();
        Vector3 P(float x,float z)=>new(a.X+x,a.Y-z*2.8f/6+.007f,a.Z+z);
        for(int j=0;j<24;j++){
            float z=j*.25f;
            for(int k=0;k<5;k++){
                float x=-f.Width/2+k*f.Width/5;
                var c=new Color(k==0||k==4?"#756047":Fr(j,k,(int)a.X)>.6f?"#96836a":"#82705a");
                dirt.Shape.FlatQuad(P(x,z),P(x+f.Width/5,z),P(x+f.Width/5,z+.25f),P(x,z+.25f),c);
            }
            if(j%4==1){
                float x=(Fr(j,3,(int)a.X)-.5f)*f.Width*.38f;
                var p=P(x,z);
                timber.Beam(p-Vector3.Right*f.Width*.27f,p+Vector3.Right*f.Width*.27f,.025f,"#61503d",5);
            }
        }
        // Soil fill below the ramp, with rough stone and timber at the edges.
        foreach(float side in new[]{-1f,1f}){
            float x=side*f.Width/2;
            for(int j=0;j<12;j++){
                float z=j*.5f;
                var p=P(x,z);var q=P(x,z+.5f);
                dirt.Shape.FlatQuad(p,q,new(q.X,a.Y-2.8f,q.Z),new(p.X,a.Y-2.8f,p.Z),new Color(j%3==0?"#665744":"#796650"));
            }
            // Retain the actual edge protection, but use irregular reused poles.
            var p0=a+Vector3.Right*x;var p1=p0+new Vector3(0,-2.8f,6);
            RoughRail(p0,p1,.91f);
        }
        Place(dirt,"#a18b72",districtRoot,.78f,FinishKind.Asphalt);
        Place(timber,"#9c8262",districtRoot,.55f,FinishKind.Wood);
    }
    private void RoughRail(Vector3 a,Vector3 b,float high=.91f){
        int n=RailBays(a.DistanceTo(b));
        for(int i=0;i<=n;i++){
            var p=a.Lerp(b,i/(float)n);
            float h=high+.13f*(Fr(i,(int)a.X,5)-.5f);
            handrails.Beam(p,p+new Vector3(.035f*Sin(i*3),h,.027f*Cos(i*7)),.045f+.02f*Fr(i,6,(int)a.Z),"#6e5740",5);
        }
        for(int i=0;i<n;i++){
            var p=a.Lerp(b,i/(float)n)+Vector3.Up*(high*.83f);
            var q=a.Lerp(b,(i+1)/(float)n)+Vector3.Up*(high*.83f+.06f*Sin(i*9));
            handrails.Beam(p,q,.037f,"#82704f",5);
        }
        var span=b-a;var guard=Group("RoughGuard",(a+b)/2,districtRoot);
        guard.RotateY(-Atan2(span.Z,span.X));
        Solid(guard,new(0,high*.5f,0),new(new Vector2(span.X,span.Z).Length()+.075f,high+Abs(span.Y),.075f));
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
