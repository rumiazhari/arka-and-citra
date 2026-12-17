using Godot;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private const int ShorePilotSerial=20, ShorePilotSide=1;
    private const float PilotRailX=.62f, PilotRailOpening=PilotRailX+.044f, PilotHead=2.10f;
    private const float PilotOpening=1.06f, PilotToeZ=1.06f, PilotLandingZ=.30f;

    private sealed record ShorePilotInterior(
        Node3D Plan,Node3D Door,Node3D Cap,Node3D RearWall,
        Vector3 Open,Vector3 Closed,Vector3 Lane,Vector3 Toe,Vector3 Landing,
        Vector3 Entry,Vector3 Bedside,Vector3 TableSide,float Width,float Depth,float WallHeight);

    private ShorePilotInterior? shorePilot;

    // Preserve the exact transformed shell and cut only the corresponding opening
    // in the surveyed guard. This is calculated before the building is instantiated.
    private void RailAtShorePilot(Vector3 from,Vector3 to,int side,ShorePlacement pilot){
        if(side!=ShorePilotSide || Max(from.X,to.X)<pilot.Origin.X-1 ||
           Min(from.X,to.X)>pilot.Origin.X+pilot.W+1){
            Rail(from,to,.91f);
            return;
        }
        float LocalX(Vector3 p)=>(pilot.Basis.Inverse()*(p-pilot.Origin)).X-pilot.W/2;
        float a=LocalX(from),b=LocalX(to),dx=b-a;
        if(Abs(dx)<1e-5f){
            if(Abs(a)>PilotRailOpening)Rail(from,to,.91f);
            return;
        }
        float lo=(-PilotRailOpening-a)/dx,hi=(PilotRailOpening-a)/dx;
        if(dx<0)(lo,hi)=(hi,lo);
        if(hi<=0||lo>=1){
            Rail(from,to,.91f);
            return;
        }
        if(lo>.012f)Rail(from,from.Lerp(to,lo),.91f);
        if(hi<.988f)Rail(from.Lerp(to,hi),to,.91f);
    }

    private void BuildShorePilotInterior(Node3D shell,Node3D cap,ShorePlacement site,float height,int seed)
    {
        float w=site.W,d=site.D,x=w/2,lift=site.Lift;
        var plan=Group("LandwardPlan",new(w,0,-d),shell);
        plan.RotateY(Mathf.Pi);
        var rear=Group("LandwardWall",Vector3.Zero,plan);
        var floor=Group("DryDeck",Vector3.Zero,plan);

        // Floor and collision remain present when the camera cuts the roof.
        Solid(floor,new(w/2,-.062f,-d/2),new(w,.124f,d));
        Solid(plan,new(w/2,height/2,-d+.062f),new(w,height,.116f));
        var boarding=new Joinery();var studs=new Joinery();
        foreach(float wallX in new[]{.037f,w-.037f}){
            Solid(plan,new(wallX,height/2,-d/2),new(.081f,height,d));
            for(int j=0;j<(int)Ceiling(d/.205f);j++){
                int count=(int)Ceiling(d/.205f);
                float v=-d*(j+.5f)/count;
                boarding.Plank(wallX,height/2,v,.064f,height,d/count-.005f,Pick(ScrapWood,seed+j+(wallX<1?0:5)));
            }
            foreach(float h in new[]{.24f,1.16f,height-.14f})
                studs.Beam(new(wallX,h,-.04f),new(wallX,h,-d+.04f),.049f,Pick(ScrapWood,seed+2));
        }
        Place(boarding,"#b6a68e",plan,.55f,FinishKind.Wood);
        Place(studs,"#a7977a",plan,.54f,FinishKind.Wood);

        const float half=PilotOpening/2;
        var facing=new Joinery();var frame=new Joinery();
        void Wall(float a,float b,float bottom,float top){
            float span=b-a,h=top-bottom;
            Solid(rear,new((a+b)/2,bottom+h/2,0),new(span,h,.103f));
            int count=System.Math.Max(1,(int)Ceiling(span/.214f));
            for(int j=0;j<count;j++){
                float u=a+(j+.5f)*span/count;
                facing.Plank(u,bottom+h/2,0,span/count-.004f,h,.10f,Pick(ScrapWood,seed+j+(a>1?3:1)));
            }
        }
        Wall(0,x-half,0,height);
        Wall(x+half,w,0,height);
        Wall(x-half,x+half,PilotHead,height);
        foreach(float u in new[]{x-half-.035f,x+half+.035f})
            frame.Plank(u,PilotHead/2,.011f,.067f,PilotHead,.14f,Pick(ScrapWood,seed+3));
        frame.Plank(x,PilotHead+.033f,.012f,PilotOpening+.18f,.069f,.145f,"#6a5545");
        float window=x-.5f*(x+half);
        facing.Plank(window,1.40f,.061f,.63f,.55f,.028f,"#3b3e37");
        foreach(float y in new[]{1.10f,1.69f})frame.Plank(window,y,.076f,.75f,.058f,.087f,"#74634f");
        for(int j=0;j<6;j++)
            frame.Plank(window,1.16f+.094f*j,.078f,.63f,.068f,.052f,Pick(ScrapWood,seed+j));
        Place(facing,"#c2ad90",rear,.55f,FinishKind.Wood);
        Place(frame,"#b6a48c",rear,.53f,FinishKind.Wood);

        var closed=new Vector3(x,0,-.115f);
        var open=closed+Vector3.Right*(PilotOpening+.072f);
        var door=Group("PintuGeser",open,plan);
        var leaf=new Joinery();var track=new Joinery();
        for(int j=0;j<8;j++)
            leaf.Plank(((j+.5f)/8-.5f)*PilotOpening,1.049f,0,PilotOpening/8-.002f,2.052f,.061f,
                j==2?"#816c51":"#5f7169");
        foreach(float z in new[]{-.046f,.044f}){
            leaf.Beam(new(-.342f,.93f,z),new(-.342f,1.12f,z),.023f,"#aa9677");
            leaf.Plank(0,.34f,z,PilotOpening,.054f,.025f,"#554c3d");
        }
        track.Plank(x+.53f,2.125f,-.12f,2.28f,.053f,.096f,"#71634f");
        Place(leaf,"#c7bda3",door,.43f,FinishKind.Wood);
        Place(track,"#ada18c",plan,.53f,FinishKind.Wood);
        Solid(door,new(0,1.049f,0),new(PilotOpening,2.052f,.081f));
        // A visible threshold and a physically continuous hoist-free step/ramp.
        var access=Group("GuardedStoop",Vector3.Zero,plan);
        var timber=new Joinery();
        float run=PilotToeZ-PilotLandingZ;
        float pitch=Atan2(lift,run),len=Sqrt(run*run+lift*lift);
        float Y(float z)=>z<=PilotLandingZ?0:-lift*Mathf.Clamp((z-PilotLandingZ)/run,0,1);
        var ramp=Group("Slope",new(x,-lift*.5f,(PilotToeZ+PilotLandingZ)*.5f),access);
        ramp.RotateX(pitch);
        Solid(ramp,new(0,-.045f,0),new(2*PilotRailX+.077f,.09f,len+.018f));
        Solid(access,new(x,-.055f,PilotLandingZ*.5f),new(2*PilotRailX+.077f,.11f,PilotLandingZ+.018f));
        for(int j=0;j<5;j++){
            float z=PilotLandingZ*(j+.5f)/5;
            timber.Plank(x,-.042f,z,2*PilotRailX+.076f,.083f,PilotLandingZ/5-.003f,
                Pick(ScrapWood,seed+j));
        }
        for(int j=0;j<8;j++){
            float a=PilotLandingZ+run*j/8,b=PilotLandingZ+run*(j+1f)/8-.002f;
            float left=x-PilotRailX-.038f,right=x+PilotRailX+.038f;
            timber.Shape.FlatQuad(new(left,Y(a),a),new(right,Y(a),a),
                new(right,Y(b),b),new(left,Y(b),b),new Color(Pick(ScrapWood,seed+j+5)));
        }
        foreach(float u in new[]{x-PilotRailX,x+PilotRailX}){
            Rail(plan.ToGlobal(new(u,Y(PilotToeZ),PilotToeZ)),plan.ToGlobal(new(u,0,PilotLandingZ)),.94f);
            Rail(plan.ToGlobal(new(u,0,PilotLandingZ)),plan.ToGlobal(new(u,0,0)),.94f);
            foreach(float z in new[]{.12f,.57f}){
                var p=new Vector3(u,Y(z)-.05f,z);
                timber.Beam(p,p-Vector3.Up*(lift+.51f),.084f,Pick(ScrapWood,seed+3));
            }
        }
        Place(timber,"#b4a688",access,.62f,FinishKind.Wood);

        var furnishings=Group("Furnishings",Vector3.Zero,plan);
        var wood=new Joinery();var fabric=new Joinery();var metal=new Joinery();
        const float bedX=.64f,bedZ=-1.96f,bedW=.88f,bedL=1.96f;
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
            wood.Plank(bedX+sx*.35f,.157f,bedZ+sz*.88f,.075f,.314f,.075f,"#7d654b");
        wood.Plank(bedX,.286f,bedZ,bedW,.133f,bedL,"#886d50");
        wood.Plank(bedX,.422f,bedZ-.927f,bedW,.334f,.068f,"#8e7152");
        fabric.Plank(bedX,.388f,bedZ,bedW-.04f,.125f,bedL-.08f,"#b4b8a4");
        fabric.Plank(bedX,.474f,bedZ-.708f,.575f,.061f,.275f,"#d5c7a8");
        fabric.Plank(bedX,.455f,bedZ+.26f,bedW-.027f,.021f,1.21f,"#697c79");
        for(int j=0;j<8;j++)fabric.Plank(bedX,.469f,bedZ-.19f+j*.125f,bedW-.05f,.008f,.029f,
            j%3==1?"#a58e74":"#48645f");
        Solid(furnishings,new(bedX,.261f,bedZ),new(bedW,.522f,bedL));

        const float tx=3.42f,tz=-2.55f,tw=.60f,td=.66f,th=.76f;
        wood.Plank(tx,th-.038f,tz,tw,.076f,td,"#9a7755");
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
            wood.Plank(tx+sx*(tw/2-.046f),th/2,tz+sz*(td/2-.046f),.052f,th,.052f,"#755c45");
        wood.Plank(tx,th-.14f,tz-.276f,tw-.04f,.081f,.047f,"#7d6044");
        fabric.Plank(tx-.053f,th+.012f,tz+.16f,.25f,.023f,.17f,"#ddcda0");
        Spin(metal,new(tx+.175f,th,tz-.17f),"#a58c63",(.069f,0),(.071f,.075f),(.066f,.084f),(.059f,.083f),(.058f,.07f));
        Solid(furnishings,new(tx,th/2,tz),new(tw,th,td));
        wood.Plank(3.91f,.401f,-2.09f,.273f,.063f,.291f,"#7d654e");
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
            wood.Plank(3.91f+sx*.10f,.196f,-2.09f+sz*.11f,.035f,.392f,.035f,"#6a583f");
        Solid(furnishings,new(3.91f,.212f,-2.09f),new(.273f,.424f,.291f));
        // Woven mat is flush decoration; the capsule sees only the timber floor.
        fabric.Plank(x,.013f,-1.67f,.94f,.018f,1.34f,"#887750");
        foreach(float offset in new[]{-.441f,.441f})
            fabric.Plank(x+offset,.025f,-1.67f,.024f,.006f,1.32f,"#597a70");
        var lamp=new Vector3(3.43f,2.13f,-2.46f);
        metal.Beam(lamp,lamp+Vector3.Up*.12f,.010f,"#4d4c43");
        Spin(metal,lamp,"#80908a",(.116f,0),(.115f,.028f),(.037f,.084f),(0,.086f));
        furnishings.AddChild(new OmniLight3D{Name="TableLamp",Position=lamp-Vector3.Up*.10f,
            LightColor=new Color("#ffd4a3"),LightEnergy=.63f,OmniRange=3.46f});
        Place(wood,"#b4a28d",furnishings,.55f,FinishKind.Wood);
        Place(fabric,"#d0c2aa",furnishings,.37f,FinishKind.Paint);
        Place(metal,"#c4b597",furnishings,.39f,FinishKind.Iron);

        shorePilot=new(plan,door,cap,rear,open,closed,
            new(x,-lift,1.40f),new(x,-lift,PilotToeZ),new(x,0,PilotLandingZ),
            new(x,0,-.60f),new(1.65f,0,-1.98f),new(2.78f,0,-2.55f),w,d,height);
    }

    private void SetShorePilotDoor(bool open)
    {
        if(shorePilot is {} p)p.Door.Position=open?p.Open:p.Closed;
    }

    private bool TrySlideShorePilotDoor()
    {
        if(shorePilot is not {} p)return false;
        var q=p.Plan.ToLocal(walker.GlobalPosition);
        // E uses the threshold as the focus on both sides, independent of cutaway.
        if(Abs(q.X-p.Closed.X)>.78f || Abs(q.Y)>.32f|| Abs(q.Z-p.Closed.Z)>1.06f)return false;
        const float capsuleRadius=.265f;
        bool sweptX=q.X>=p.Closed.X-PilotOpening/2-capsuleRadius &&
            q.X<=p.Open.X+PilotOpening/2+capsuleRadius;
        if(sweptX&&Abs(q.Z-p.Closed.Z)<capsuleRadius+.041f+.025f)return true;
        SetShorePilotDoor(p.Door.Position!=p.Open);
        return true;
    }
}
