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
    private readonly Joinery middleDirtLanes=new(), middleConcreteRepairs=new();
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
            {
                // Keep the original slab/collider. Only the walkable top gets
                // the surveyed earth material; the vertical embankment stays structural.
                var top=Mesh(new PlaneMesh{Size=new Vector2(width,end-z)},
                    new Vector3(0,y+.0028f,(end+z)/2),"#8d7c64",districtRoot,.79f,FinishKind.Asphalt);
                top.Name=y==0?"UpperCompactedEarth":y==Mid?"MiddleCompactedEarth":"LowerCompactedEarth";
                string tint=y==0?"#95816a":y==Mid?"#8d7c64":"#827254";
                GroundSurface(top,GroundKind.Dirt,tint,y==0?-.28f:y==Low?.10f:0);
            }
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
        PlaceFarWashVariation();
        PlaceAlleyForm();
        PlaceNearBankForm();
        PlaceCourtForm();
        Place(handrails,"#988671",districtRoot,.65f,FinishKind.Iron);
        Place(revetment,"#b7ad97",districtRoot,.79f,FinishKind.Concrete);
        Place(riverPaving,"#c3b79b",districtRoot,.65f,FinishKind.Asphalt);
        // At middle grade the repaired fragments are concrete, not a single
        // lane material painted over all other walks.
        MidGround(middleDirtLanes,GroundKind.Dirt,"#9a856b",.10f);
        MidGround(middleConcreteRepairs,GroundKind.Concrete,"#a59881",-.28f);
        PlaceS03RunoffGround();
    }
    private void MidGround(Joinery shape,GroundKind kind,string tint,float dampBias=0f){
        if(shape.Shape.Triangles==0)return;
        var part=Authored(shape.Shape,Vector3.Zero,tint,districtRoot,.74f,
            kind==GroundKind.Concrete?FinishKind.Concrete:FinishKind.Asphalt);
        GroundSurface(part,kind,tint,dampBias);
    }
    private void PlaceS03RunoffGround(){
        // S03's soil runout loses grade at this point. This restricted,
        // irregular pocket stays damp; the neighboring repaired slab does not.
        var wet=new Joinery();
        Vector3 center=new(-4.92f,Mid+.064f,48.22f);
        float[] edge=[1f,.95f,.81f,.91f,.83f,1f,.96f,.91f,.92f,.79f,.93f,.98f];
        Vector3 Rim(int i){
            float a=Mathf.Tau*(i%edge.Length)/edge.Length,f=edge[i%edge.Length];
            return center+new Vector3(.64f*Cos(a)*f+.10f*Sin(a),0,.86f*Sin(a)*f);
        }
        for(int i=0;i<edge.Length;i++){
            var c=new Color(i%4==1?"#786049":i%3==1?"#625141":"#6e5745");
            wet.Shape.FlatTri(center,Rim(i),Rim(i+1),c);
        }
        MidGround(wet,GroundKind.Mud,"#6e5947",.86f);

        var slab=new Joinery();
        Vector3 Q(float x,float z)=>new(x,Mid+.061f,z);
        var a=Q(-4.15f,47.66f);var b=Q(-3.27f,47.62f);
        var c1=Q(-3.08f,48.64f);var d=Q(-4.02f,48.72f);
        var seam=Q(-3.70f,48.14f);
        slab.Shape.FlatTri(a,b,seam,new Color("#a69c88"));
        slab.Shape.FlatTri(b,c1,seam,new Color("#b1aa97"));
        slab.Shape.FlatTri(c1,d,seam,new Color("#9b9381"));
        slab.Shape.FlatTri(d,a,seam,new Color("#a39d8a"));
        MidGround(slab,GroundKind.Concrete,"#aaa391",-.35f);
    }
    // Broad patches of compacted earth, not a continuous strip of paving.
    // Reuse this for the towpath so the two crossings wear differently.
    private void Lane(float x,float end,float z,float y,int row){
        int band=(int)Round(z-row*.30f);
        int seed=band*317+row*791;
        float Bend(float u)=>.26f*Sin(.29f*u+.77f*band)+.13f*Cos(.8f*u+.16f*band);
        if(row==0){
            float start=x;
            for(int i=0;x<end;i++){
                float next=Min(end,x+.58f+Fr(seed,i,1)*1.1f);
                Vector3 Edge(float u,int station,int side){
                    float b=z+.21f+Bend(u);
                    float width=.25f+.31f*Fr(station,seed,side+1)+.15f*Sin(u*.54f+band);
                    return new(u,y+.005f,b+side*width);
                }
                if(Sin(.43f*x+band)+.6f*Cos(.87f*x)>-.88f){
                    var compact=new Color("#9c927b").Darkened(.10f*Fr(i,seed,8));
                    (y==Mid?middleDirtLanes:riverPaving).Shape.FlatQuad(Edge(x,i,-1),Edge(next,i+1,-1),
                        Edge(next,i+1,1),Edge(x,i,1),compact);
                }
                x=next;
            }
            x=start;
        }
        // Group repairs around landings. Give each piece a skewed seam.
        int id=0;
        for(float u=x+.17f*row;u<end;){
            int n=id++;
            float len=.33f+.46f*Fr(seed,n,3);
            float v=Min(end,u+len);
            if(v-u<.14f)break;
            bool landing=District.Stairs.Any(s=>Abs(s.Top[0]-u)<1.76f &&
                (Abs(z-s.Top[2])<3f||Abs(z-s.Bottom[2])<1f)) ||
                (z>74 && District.Bridges.Any(b=>Abs(b.X-u)<b.Width));
            float cluster=.44f+.24f*Sin(u*.58f+band)+.20f*Cos(.96f*u+seed);
            if(Fr(seed,n,4)<(landing?.78f:cluster)){
                float centre=z+Bend(u)+.06f*(Fr(n,row,5)-.5f);
                float half=.08f+.048f*Fr(seed,n,6),d=.028f*Sin(seed+n);
                float h=y+.012f+.002f*row;
                var tint=new Color(landing?"#afa18a":"#9e967f").Darkened(.17f*Fr(seed,n,7));
                (y==Mid?middleConcreteRepairs:riverPaving).Shape.FlatQuad(new(u,h,centre-half),new(v-.025f,h,centre-half+d),
                    new(v-.05f,h,centre+half+d),new(u+.04f,h,centre+half),tint);
            }
            u=v+.02f;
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
    // Public survey widths describe the old tread, not the usable space
    // between the houses. The two earth shoulders now carry the player too.
    private static float CutWidth(Act1Survey.Flight f)=>
        f.Id switch {
            "S01"=>3.72f, "S02"=>3.82f, "S03"=>3.54f, "S04"=>3.74f,
            "S05"=>3.42f, "S06"=>3.66f, "S07"=>3.83f, "S08"=>3.71f, _=>2.60f
        };
    // S09 retains its old eastern edge: the tight gap to DI-33 is the
    // lower pedestrian connection to the switchback toe. Widen west only.
    private static float CutShift(Act1Survey.Flight f)=>f.Id=="S09"?-.44f:0f;
    private void Retaining(float z,float y){
        var soil=new Joinery();
        var lip=new Vector3(0,y,z-.1f);
        // Only backfill between cuts. No invisible guard or facing crosses
        // an entrance. The structural floor boxes remain behind the earth.
        void Shoulder(float from,float to){
            if(to-from<.05f)return;
            int key=(int)(from*37+z);
            RoughRail(lip+Vector3.Right*from,lip+Vector3.Right*to,.72f+.19f*Fr(key,2,5));
            int bays=(int)Ceiling((to-from)/.88f);
            Vector3 Edge(int i,int layer){
                float x=Mathf.Lerp(from,to,(i+.38f*(Fr(key,i,8)-.5f)*((i==0||i==bays)?0:1))/bays);
                float depth=layer switch {
                    0=>0f, 1=>.16f+.43f*Fr(key,i,5), 2=>.83f+.84f*Fr(key,i,6),
                    3=>1.91f+.53f*Fr(key,i,3), _=>-Mid
                };
                float toe=.21f+.14f*Sin(x*.63f+z)+.095f*Fr(key,i,7);
                return new(x,y-depth,z+(layer==0?0f:.037f+toe*depth/(-Mid)));
            }
            for(int i=0;i<bays;i++){
                float x=Edge(i,0).X;
                bool repair=Sin(.78f*x+key)+.42f*Cos(.34f*x)>.59f;
                for(int k=0;k<4;k++){
                    var c=new Color(k==0?"#867457":k==3?"#645644":repair?"#826e5e":"#78644e");
                    soil.Shape.FlatQuad(Edge(i,k),Edge(i+1,k),Edge(i+1,k+1),Edge(i,k+1),
                        c.Darkened(.13f*Fr(key,i,k)));
                }
                if(!repair)continue;
                // Salvaged masonry only at the damp toe, not a second high wall.
                float w=Edge(i+1,0).X-x;
                int rows=1+(int)(Fr(i,key,11)*3f);
                for(int j=0;j<rows;j++)
                    revetment.Plank(x+w/2,y+Mid+.10f+.20f*j,z+.19f-.024f*j,
                        w-.025f,.19f,.38f,j==0?"#675e4c":"#957b61");
            }
        }
        float start=-56;
        foreach(var s in District.Stairs.Where(s=>s.Top[2]==z)){
            float centre=s.Top[0]+CutShift(s);
            Shoulder(start,centre-CutWidth(s)/2);
            start=centre+CutWidth(s)/2;
        }
        Shoulder(start,39.45f);
        Shoulder(41,56);
        Place(soil,"#ac9475",districtRoot,.8f,FinishKind.Asphalt);
    }
    // Local +Z descends. Rotate the thickness offset with the slab so
    // both collider end points touch the corresponding level landing.
    private static void Slope(Node3D n,Vector3 top,float width,float run,float fall){
        float pitch=Atan(fall/run);
        Solid(n,top+new Vector3(0,-fall/2,run/2)+new Basis(Vector3.Right,pitch)*Vector3.Down*.06f,
            new(width,.12f,Sqrt(run*run+fall*fall)),pitch);
    }
    // Each descent has its own upper pitch, a gentler worn shelf and
    // a lower pitch. Mesh, side rails and all three solids share the knots.
    private void Stair(Act1Survey.Flight f){
        var shift=Vector3.Right*CutShift(f);
        var a=Act1Survey.Point(f.Top)+shift;
        var b=Act1Survey.Point(f.Bottom)+shift;
        var n=Group(f.Id,a,districtRoot);
        float width=CutWidth(f);
        int seed=(int)(a.X*17+a.Z);
        float run=b.Z-a.Z, drop=a.Y-b.Y;
        float upper=1.35f+1.45f*Fr(seed,4,1);
        float shelf=.92f+.55f*Fr(seed,4,2);
        float shallow=.17f+.10f*Fr(seed,4,3);
        float steep=(drop-shallow*shelf)/(run-shelf);
        float[] chain=[0,upper,upper+shelf,run];
        float[] depth=[0,upper*steep,upper*steep+shelf*shallow,drop];
        var dirt=new Joinery();
        var fill=new Joinery();
        var repairs=new Joinery();
        for(int i=0;i<3;i++){
            float start=chain[i],length=chain[i+1]-start,fall=depth[i+1]-depth[i];
            Slope(n,new Vector3(0,-depth[i],start),width,length,fall);
            Vector3 P(float x,float t)=>a+new Vector3(x,.007f-depth[i]-fall*t,start+length*t);
            int count=(int)Ceiling(length/.36f);
            // Share cross sections so the central tread bends without holes.
            Vector3 Seam(int j,int k){
                float t=j/(float)count;
                float s=start+length*t;
                float drift=.23f*Sin(s*1.24f+seed);
                float x=k switch {
                    0=>-width/2, 1=>drift-.96f-.21f*Cos(s*2+seed),
                    2=>drift-.44f+.09f*Sin(s+seed),3=>drift+.27f+.18f*Cos(s*.8f),
                    4=>drift+.91f+.13f*Sin(s*2.7f), _=>width/2
                };
                return P(k==0||k==5?x:x*Min(1f,width/3.2f),t);
            }
            for(int j=0;j<count;j++){
                for(int k=0;k<5;k++){
                    var color=new Color(k==0||k==4?"#76654e":k==2?"#a28c70":"#917c61");
                    dirt.Shape.FlatQuad(Seam(j,k),Seam(j,k+1),Seam(j+1,k+1),Seam(j+1,k),
                        color.Darkened(.12f*Fr(seed,j,k)));
                }
                if(i==1&&Fr(seed,j,3)>.3f){
                    var h=Vector3.Up*.009f;
                    float t=(j+.08f)/count,v=(j+.89f)/count;
                    float x=.6f*Sin(seed+j)-.55f;
                    repairs.Shape.FlatQuad(P(x,t)+h,P(x+1.06f,t)+h,P(x+.98f,v)+h,
                        P(x+.04f,v)+h,new Color("#918573"));
                }
            }
            foreach(float side in new[]{-1f,1f}){
                float x=side*width/2;
                var p=P(x,0);var q=P(x,1);
                fill.Shape.FlatQuad(p,q,new(q.X,b.Y,q.Z),new(p.X,b.Y,p.Z),new Color("#74614a"));
                RoughRail(p,q,.77f+.11f*Fr(seed,i,side>0?1:0));
            }
        }
        MidGround(dirt,GroundKind.Dirt,"#9d8269",.16f);
        MidGround(repairs,GroundKind.Concrete,"#918573",-.24f);
        Place(fill,"#ac977d",districtRoot,.78f,FinishKind.Asphalt);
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
        var walking=new Joinery();
        void Landing(Vector3 p,Vector3 size){
            Mesh(new BoxMesh{Size=size},p-size.Y*Vector3.Up/2,"#827769",districtRoot,.64f,FinishKind.Concrete);
            Solid(districtRoot,p-size.Y*Vector3.Up/2,size);
            var x=Vector3.Right*(size.X/2);var z=Vector3.Back*(size.Z/2);
            var c=p+Vector3.Up*.005f;
            walking.Shape.FlatQuad(c-x-z,c+x-z,c+x+z,c-x+z,new Color("#978b7a"));
        }
        Landing(a+new Vector3(-.775f,0,-.375f),new(1.55f,2.8f,2.25f));
        Landing(a+new Vector3(11.8f,-1.4f,1.5f),new(1.6f,1.4f,4.5f));
        for(int i=0;i<=2;i+=2){
            var p=Act1Survey.Point(points[i]);var q=Act1Survey.Point(points[i+1]);
            var ramp=Group("Ramp",p,districtRoot);
            ramp.RotateY(i==0?Mathf.Pi/2:-Mathf.Pi/2);
            Slope(ramp,Vector3.Zero,1.5f,11,1.4f);
            var edge=Vector3.Back*.75f;
            var lift=Vector3.Up*.006f;
            walking.Shape.FlatQuad(p-edge+lift,q-edge+lift,q+edge+lift,p+edge+lift,new("#aaa08a"));
            foreach(float side in new[]{-1,1}){
                Rail(p+side*edge,q+side*edge);
                var l=p+side*edge;var r=q+side*edge;
                revetment.Shape.FlatQuad(l,r,new(r.X,a.Y-2.8f,r.Z),new(l.X,a.Y-2.8f,l.Z),new("#66594b"));
            }
        }
        MidGround(walking,GroundKind.Concrete,"#9e9583",-.30f);
        Rail(a+Vector3.Forward*1.6f,a+Vector3.Forward*.75f);
        Rail(a+new Vector3(-1.55f,0,-1.5f),a+new Vector3(-1.55f,0,.75f));
        Rail(a+new Vector3(-1.55f,0,.75f),a+Vector3.Back*.75f);
        Rail(a+new Vector3(12.6f,-1.4f,-.75f),a+new Vector3(12.6f,-1.4f,3.75f));
        foreach(float z in new[]{-.75f,3.75f})Rail(a+new Vector3(11,-1.4f,z),a+new Vector3(12.6f,-1.4f,z));
    }
}
