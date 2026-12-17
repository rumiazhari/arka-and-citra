using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Survey grid. Gravity runs from the north-west gardens to Jalan and east.
    private const int East=31, South=27;
    private const int NX=East*4,NZ=South*4;
    private readonly float[,] levels=new float[NX+1,NZ+1];
    private readonly List<(Vector3 inlet,Vector3 outlet)> drains=new();
    private readonly List<(Transform3D inverse,float w,float d)> pads=new();
    private float PadClearance(float x,float z,float front)
    {
        float distance=100;
        foreach(var (inverse,w,d) in pads){
            var p=inverse*new Vector3(x,0,z);
            distance=Min(distance,Max(Max(-p.X,p.X-w),Max(-p.Z-d,p.Z-front)));
        }
        return distance;
    }

    private float Jalan(float x)
    {
        for(int i=1;i<carriageway.Length;i++){
            var b=carriageway[i];var a=carriageway[i-1];
            if(x<=b.X)return Mathf.Lerp(a.Z,b.Z,(x-a.X)/(b.X-a.X));
        }
        return carriageway[^1].Z;
    }
    private static float BasinGrade(float x,float z)=>-.005f*x-.009f*z;
    private float PathMargin(float x,float z)
    {
        // Keep the existing running bond and threshold slabs on their bench.
        float lane=Abs(z-(x< -12?(x+12)*.205f+.19f:x<4?.53f:.53f-(x-4)*.045f))-1;
        if(z<1)lane=Min(lane,Abs(x-5.72f-.27f*Sin(z*.44f))-.87f);
        if(z>0)lane=Min(lane,Min(Abs(x-5.59f-.18f*Sin(z*.7f)),Abs(x+12.55f-.12f*Cos(z)))-.78f);
        return lane;
    }
    private float Relief(float x,float z)
    {
        float road=Abs(z-Jalan(x));
        float edge=Min(East-Abs(x),South-Abs(z));
        float free=Min(PadClearance(x,z,.83f),Min(PathMargin(x,z),road-2.25f));
        float fade=Mathf.SmoothStep(.56f,2.25f,Min(free,edge));
        // Incised seasonal rill and low spoil ridge along the eastern garden strip.
        float rill=x-24.35f-.62f*Sin(.61f*z);
        float bank=Exp(-.34f*Pow(rill-1.64f,2))*.43f-Exp(-1.4f*rill*rill)*.21f;
        float hummock=.042f*Sin(x*1.6f+.7f*z)*Cos(z*1.25f)+.018f*Sin(x*4+z*2);
        return fade*(BasinGrade(x,z)+bank+hummock+.23f*Exp(-.07f*Pow(x+23,2)));
    }
    // Same diagonal as the two triangles in the collider and the rendered mesh.
    private float GroundY(float x,float z)
    {
        if(Abs(x)>=East||Abs(z)>=South)return 0;
        float a=(x+East)*2,b=(z+South)*2;
        int i=(int)a,j=(int)b;
        float u=a-i,v=b-j;
        return levels[i,j]*(1-Max(u,v))+levels[i+1,j+1]*Min(u,v)+
            levels[i+1,j]*Max(0,u-v)+levels[i,j+1]*Max(0,v-u);
    }
    private float Moisture(float x,float z)
    {
        float depression=BasinGrade(x,z)-GroundY(x,z);
        return Mathf.Clamp(.42f+depression*1.8f+.18f*Cos(z*.95f+x*.63f)
            +.24f*Exp(-Abs(Abs(z-Jalan(x))-2.58f)),0,1);
    }
    private void Catchment()
    {
        foreach(var lot in lots)pads.Add((lot.Root.GlobalTransform.AffineInverse(),lot.W,lot.D));
        var land=new Sculpt();var grass=new Sculpt();var mud=new Sculpt();var blades=new Sculpt();
        var faces=new List<Vector3>(NX*NZ*6);
        for(int i=0;i<=NX;i++)for(int j=0;j<=NZ;j++)
            levels[i,j]=Relief(i*.5f-East,j*.5f-South);
        Vector3 Point(int i,int j)=>new(i*.5f-East,levels[i,j],j*.5f-South);
        for(int i=0;i<NX;i++)for(int j=0;j<NZ;j++){
            var a=Point(i,j);var b=Point(i+1,j);var c=Point(i+1,j+1);var d=Point(i,j+1);
            float x=a.X+.25f,z=a.Z+.25f,wet=Moisture(x,z);
            float verge=Abs(z-Jalan(x))-2.12f;
            float noise=.15f*Sin(7*x+3*z)+.12f*Cos(11*z-2*x);
            float path=Min(PathMargin(x,z),PadClearance(x,z,.45f));
            var earth=new Color("#ae8963").Lerp(new("#625144"),wet);
            var turf=earth.Lerp(new("#777d41"),Mathf.SmoothStep(.3f,1.45f,path+noise)*(.5f+noise));
            var gravel=new Color("#777168").Lerp(new("#b3a58b"),.45f+noise);
            var tint=gravel.Lerp(turf,Mathf.SmoothStep(.07f,.87f,Min(verge,path)+noise));
            bool northGarden=x>6.50f&&x<7.95f&&z>-21.30f&&z<-15.25f;
            bool fringe=(x>25.05f&&x<27.65f&&z>-19.2f&&z<7.7f)||
                (x>-27.7f&&x<-24.7f&&z>-19.4f&&z<5.9f);
            bool grassCell=(northGarden||fringe)&&path>.22f&&verge>.82f;
            float rill=x-24.35f-.62f*Sin(.61f*z);
            bool wetPocket=!grassCell&&wet>.71f&&Abs(rill)<.30f&&path>.28f&&verge>1.1f&&
                z>-.9f&&z<7.1f&&BasinGrade(x,z)-GroundY(x,z)>.028f;
            var bed=grassCell?grass:wetPocket?mud:land;
            var shade=grassCell?tint.Lerp(new Color("#829161"),.31f):wetPocket?tint.Darkened(.18f):tint;
            bed.Quad(a,b,c,d,shade);
            if(grassCell&&(i*17+j*19)%7==0){
                float xx=x+.13f*(Fr(i,j,2)-.5f),zz=z+.13f*(Fr(i,j,3)-.5f);
                var root=new Vector3(xx,GroundY(xx,zz)-.004f,zz);
                for(int k=0;k<6;k++){
                    float angle=k*2.4f+Fr(i,j,k)*.7f;
                    float stem=.057f+.081f*Fr(i,j,k+10);
                    var tip=root+new Vector3(.086f*Cos(angle),stem,.086f*Sin(angle));
                    blades.Leaf(root,tip,.019f,new Color(k%3==0?"#9a9360":"#728556"));
                }
            }
            faces.AddRange([a,b,c,a,c,d]);
        }
        void FinishGround(Sculpt mesh,string name,GroundKind kind,string tint,float bias){
            if(mesh.Triangles==0)return;
            var part=Authored(mesh,Vector3.Down*.009f,"#f6edd5",world,.78f,FinishKind.Concrete);
            part.Name=name;
            GroundSurface(part,kind,tint,bias);
        }
        FinishGround(land,"LaneBase",GroundKind.Dirt,"#947b61",-.24f);
        FinishGround(grass,"UpperGroundGrass",GroundKind.Grass,"#788958",-.04f);
        FinishGround(mud,"UpperGroundRillMud",GroundKind.Mud,"#66564a",.73f);
        if(blades.Triangles>0){
            var growth=Authored(blades,Vector3.Zero,"#a6a580",world,.25f,FinishKind.Leaf);
            growth.Name="NorthGardenGrassBlades";
            growth.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        var ground=new StaticBody3D{Name="SurveyGround"};
        world.AddChild(ground);
        ground.AddChild(new CollisionShape3D{Shape=new ConcavePolygonShape3D{Data=faces.ToArray()}});
        // Continue level support to the ends of the existing skyline strips.
        foreach(int side in new[]{-1,1}){
            if(side<0)Box(new(0,-.135f,side*49),new(156,.25f,44),"#988f79",world,.68f);
            Box(new(side*54.5f,-.135f,0),new(47,.25f,54),"#988f79",world,.68f);
        }
        RoadShoulders();
    }

    private void RoadShoulders()
    {
        var stone=new Joinery();
        var seed=new System.Random(117);
        for(int s=-1;s<=1;s+=2)for(int i=0;i<880;i++){
            float x=seed.NextSingle()*54-27;
            float z=Jalan(x)+s*(2.25f+.63f*seed.NextSingle());
            if(PadClearance(x,z,.92f)<.22f)continue;
            float r=.018f+.052f*seed.NextSingle();
            stone.Plank(x,GroundY(x,z),z,r*1.7f,r*.43f,r,i%3==0?"#beb297":"#766b5d");
        }
        // Mortared fieldstone toe, restricted to the far bank.
        for(int i=0;i<46;i++){
            float z=-18+i*.41f,x=25.83f+.17f*Sin(z*.8f);
            if(PadClearance(x,z,1)<.62f)continue;
            float y=GroundY(x,z);
            for(int row=0;row<2;row++)
                stone.Plank(x,y-.065f+row*.13f,z+row*.09f,.22f,.129f,.406f,row==1?"#99917b":"#706853");
        }
        Place(stone,"#bab09d",world,.75f,FinishKind.Concrete);
    }

    // The crossing plates bridge a graded open drain. Its low end drops to
    // a buried lateral and then to the eastbound collector beneath Jalan.
    private void FrontDrain(Lot lot)
    {
        var a=lot.Point(0,0,.35f);var b=lot.Point(lot.W,0,.35f);
        bool left=BasinGrade(a.X,a.Z)<BasinGrade(b.X,b.Z);
        float start=left?0:lot.W,finish=lot.W-start;
        float top=.004f+lot.W*.0022f;
        var low=lot.Point(start,.004f,.35f);
        var high=lot.Point(finish,top,.35f);
        drains.Add((high,low));
        var tie=new Vector3(low.X,-.84f-low.X*.008f,Jalan(low.X));
        drains.Add((low,tie));
    }

    private void CheckCatchment()
    {
        float steep=0;
        for(int i=0;i<NX;i++)for(int j=0;j<NZ;j++){
            float y=levels[i,j];
            steep=Max(steep,2*Max(Abs(y-levels[i+1,j]),Abs(y-levels[i,j+1])));
        }
        var heights=levels.Cast<float>().ToArray();
        Expect(heights.Max()-heights.Min()>.35f && steep<.74f,
            $"continuous grades {heights.Min():F2}..{heights.Max():F2} m peak axis slope {steep:F3}");
        bool Seated(Lot l){
            for(int i=0;i<=10;i++)for(int j=0;j<=10;j++){
                var p=l.Point(l.W*i/10,0,-l.D*j/10);
                if(Abs(GroundY(p.X,p.Z))>.001f)return false;
            }
            return true;
        }
        Expect(lots.All(Seated) &&
            bridges.All(b=>{var p=b.lot.Point(b.lot.Entry(0),0,.6f);return Abs(GroundY(p.X,p.Z))<.001f;}),
            "level foundations and bridge seats");
        Expect(drains.Count==bridges.Count*2 && drains.All(d=>d.inlet.Y>d.outlet.Y),
            $"downhill frontage and lateral segments {drains.Count}");
    }
}
