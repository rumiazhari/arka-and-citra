using Godot;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private const float PilotRailX=.62f, PilotRailOpening=PilotRailX+.044f, PilotHead=2.10f, PilotLandingZ=.30f;
    private enum ShoreFitProfile { Standard, PocketCompact, PocketFamily, ShallowTransverse }
    private sealed record ShoreInteriorSpec(string Id,int Side,int Serial,bool Compact,float? Depth,float? Lift,int? Yaw,
        float DoorX,float DoorWidth,float ToeZ,float PocketExtra=.072f,bool Adaptive=false,
        ShoreFitProfile Fit=ShoreFitProfile.Standard,float LaneExtra=.34f,int PocketDirection=1,bool ReserveFarYard=false);
    private readonly record struct ShoreGate(ShoreInteriorSpec Spec,ShorePlacement Site);

    // Stable authored IDs. Serial is only the original visual slot binding; it is
    // never used as the persistence or interaction key.
    private static readonly ShoreInteriorSpec[] AuthoredShoreInteriors=[
        new("Kali-1-19",1,19,true,2.24f,.10f,6,.64f,.96f,.98f),
        new("Kali-1-20",1,20,false,null,null,null,0,1.06f,1.06f),
        new("Kali-2-37",2,37,true,null,.12f,null,.70f,.96f,1.52f),
        // Cohort A: protected rail/terrain candidates, kept separate from B/C/D.
        new("Kali-1-02",1,2,true,2.235f,null,10,0.69f,0.96f,0.94f,.05f,true),
        new("Kali-1-04",1,4,true,null,0.06f,null,0.69f,0.96f,1.14f,.05f,true),
        new("Kali-1-07",1,7,true,2.235f,0.06f,10,0.69f,0.96f,1.14f,.05f,true),
        new("Kali-1-10",1,10,true,null,null,null,0.69f,0.96f,1.26f,.05f,true),
        new("Kali-1-11",1,11,false,null,0.06f,null,1.8411f,1.06f,1.14f,.05f,true),
        new("Kali-1-15",1,15,false,null,null,null,2.0907f,1.06f,0.72f,.05f,true),
        new("Kali-1-22",1,22,true,2.235f,null,13,0.69f,0.96f,1.16f,.05f,true),
        new("Kali-1-23",1,23,false,null,0.06f,null,1.7169f,1.06f,0.7f,.05f,true),
        new("Kali-1-25",1,25,false,null,null,null,1.9488f,1.06f,1.22f,.05f,true),
        new("Kali-1-26",1,26,true,null,0.06f,null,0.69f,1.06f,1.4f,.05f,true),
        new("Kali-1-27",1,27,true,null,null,null,0.69f,1.06f,1f,.05f,true),
        new("Kali-2-31",2,31,true,2.235f,0.06f,-6,0.69f,0.96f,1.34f,.05f,true),
        new("Kali-2-34",2,34,true,null,null,null,0.69f,1.06f,1.36f,.05f,true),
        new("Kali-2-36",2,36,true,null,null,null,0.69f,1.06f,1.28f,.05f,true),
        new("Kali-2-38",2,38,false,null,null,null,2.1491f,1.06f,1f,.05f,true),
        new("Kali-2-40",2,40,true,null,null,null,0.69f,0.96f,1.1f,.05f,true),
        new("Kali-2-46",2,46,false,null,null,null,1.9584f,1.06f,1.32f,.05f,true),
        new("Kali-2-47",2,47,true,null,null,null,0.69f,1.06f,0.98f,.05f,true),
        new("Kali-2-48",2,48,true,null,0.06f,null,0.69f,0.96f,1.44f,.05f,true),
        new("Kali-2-49",2,49,true,null,null,null,0.69f,1.06f,1.24f,.05f,true),
        new("Kali-2-51",2,51,false,null,null,null,1.6309f,1.06f,1.3f,.05f,true),
        new("Kali-2-54",2,54,true,null,0.06f,null,0.69f,1.06f,0.88f,.05f,true),
        // Cohort B: measured sliding-leaf pockets and tight living circulation.
        new("Kali-1-01",1,1,false,null,null,null,1.3751f,1.06f,0.92f,0.05f,true,ShoreFitProfile.PocketFamily),
        new("Kali-1-05",1,5,true,2.515f,null,-5,0.6797f,0.92f,0.84f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-1-06",1,6,true,2.24f,null,4,0.6544f,0.92f,1.34f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-1-12",1,12,true,2.585f,null,-2,0.6466f,0.92f,1.28f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-1-14",1,14,true,2.235f,null,-2,0.6588f,0.92f,1.42f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-1-16",1,16,true,null,null,null,0.6298f,0.92f,1.28f,0.028f,true,ShoreFitProfile.PocketCompact),
        new("Kali-1-17",1,17,true,2.235f,0.06f,4,0.6615f,0.96f,1.14f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-1-21",1,21,true,null,null,null,0.6367f,0.92f,1.36f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-1-24",1,24,true,null,null,null,0.5945f,0.92f,1.64f,0.028f,true,ShoreFitProfile.PocketCompact),
        new("Kali-2-32",2,32,false,null,null,null,1.1516f,1.06f,0.82f,0.05f,true,ShoreFitProfile.PocketFamily),
        new("Kali-2-33",2,33,true,2.235f,null,2,0.6588f,0.92f,1.2f,0.05f,true,ShoreFitProfile.PocketCompact,.25f),
        new("Kali-2-35",2,35,true,2.235f,null,4,0.6548f,0.92f,1.14f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-2-39",2,39,true,2.235f,null,-9,0.65f,0.96f,1.36f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-2-45",2,45,true,2.235f,0.06f,-3,0.6813f,0.92f,1.12f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-2-50",2,50,true,2.235f,null,-11,0.6671f,0.96f,0.74f,0.05f,true,ShoreFitProfile.PocketCompact),
        new("Kali-2-52",2,52,false,null,null,null,1.3821f,1.06f,1.16f,0.05f,true,ShoreFitProfile.PocketFamily),
        new("Kali-2-53",2,53,false,null,null,null,0.9728f,0.96f,1.14f,0.05f,true,ShoreFitProfile.PocketFamily),
        // Cohort C: two shallow residences plus three bench-aware approaches.
        new("Kali-1-03",1,3,false,null,null,null,3.3252f,1.06f,1.94f,.05f,true,ShoreFitProfile.Standard,.34f,-1),
        new("Kali-1-08",1,8,true,null,null,null,1.8175f,1.06f,1.4f,.05f,true,ShoreFitProfile.ShallowTransverse),
        new("Kali-1-09",1,9,true,1.99f,null,-6,1.1232f,1.06f,1.46f,.05f,true,ShoreFitProfile.ShallowTransverse),
        new("Kali-1-13",1,13,true,null,null,null,0.69f,0.96f,1.48f,.05f,true),
        new("Kali-1-18",1,18,true,null,null,null,0.72f,1.06f,1.08f,.05f,true),
        // Cohort D: keep seven approach envelopes free before far yards are distributed.
        new("Kali-2-28",2,28,true,2.235f,null,-7,0.6453f,0.96f,1.14f,0.05f,true,ShoreFitProfile.PocketCompact,.34f,1,true),
        new("Kali-2-29",2,29,false,null,null,null,1.8503f,1.06f,1.52f,0.05f,true,ShoreFitProfile.PocketFamily,.34f,1,true),
        new("Kali-2-30",2,30,true,null,null,null,0.6794f,0.96f,1.48f,0.05f,true,ShoreFitProfile.PocketCompact,.34f,1,true),
        new("Kali-2-41",2,41,true,null,null,null,0.69f,1.06f,1.66f,0.05f,true,ShoreFitProfile.PocketCompact,.34f,1,true),
        new("Kali-2-42",2,42,true,null,0.06f,null,0.69f,0.96f,1.96f,0.05f,true,ShoreFitProfile.PocketCompact,.34f,1,true),
        new("Kali-2-43",2,43,false,null,null,null,1.0965f,1.06f,1.6f,0.05f,true,ShoreFitProfile.PocketFamily,.34f,1,true),
        new("Kali-2-44",2,44,true,2.235f,null,0,0.666f,0.92f,1.94f,0.05f,true,ShoreFitProfile.PocketCompact,.34f,1,true),
    ];

    private sealed record ShorePilotInterior(
        string Id,Node3D Plan,Node3D Door,Node3D Cap,Node3D RearWall,
        Vector3 Open,Vector3 Closed,Vector3 Lane,Vector3 Toe,Vector3 Landing,
        Vector3 Entry,Vector3 Bedside,Vector3 TableSide,float Width,float Depth,float WallHeight,Vector3 Hall,float DoorWidth);

    private readonly Dictionary<string,ShorePilotInterior> shoreInteriors=new();
    private IReadOnlyDictionary<string,ShorePilotInterior> ShoreInteriorRoutes=>shoreInteriors;
    private ShorePilotInterior? shorePilot=>shoreInteriors.GetValueOrDefault("Kali-1-20");

    private static ShoreInteriorSpec? ShoreSpec(int side,int serial)=>
        System.Array.Find(AuthoredShoreInteriors,s=>s.Side==side&&s.Serial==serial);

    private static ShoreBay RealizeShoreBay(ShoreBay bay,ShoreInteriorSpec? spec)=>
        spec is null?bay:bay with {Depth=spec.Depth??bay.Depth,Lift=spec.Lift??bay.Lift,Yaw=spec.Yaw??bay.Yaw};

    private static float ShoreDoorX(ShoreInteriorSpec spec,float width)=>(spec.Adaptive||spec.Compact)?spec.DoorX:width/2;

    // Reserved land-side work is part of the same transform as the real gate.
    // Returning plot-local XZ rectangles keeps procedural yards independent
    // of Nodes, construction order and cutaway state.
    private IReadOnlyList<Rect2> ShoreFarApproachYards()
    {
        var reserved=new List<Rect2>();
        foreach(var (spec,site) in ShoreHomeGates()){
            if(spec.Side!=2||!spec.ReserveFarYard)continue;
            float x=ShoreDoorX(spec,site.W);
            var low=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            var high=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            foreach(float side in new[]{-.85f,.85f})foreach(float along in new[]{.30f,spec.ToeZ+.70f}){
                Vector3 p=site.Origin+site.Basis*new Vector3(site.W-x-side,0,-site.D-along);
                low=new Vector2(Min(low.X,p.X),Min(low.Y,p.Z));
                high=new Vector2(Max(high.X,p.X),Max(high.Y,p.Z));
            }
            reserved.Add(new Rect2(low,high-low));
        }
        return reserved;
    }

    // Clip only intervals for protected paths from the land. In the plan frame
    // the opening lies on local X, so this also works for the mirrored far bank.
    private void RailAtShoreHomes(Vector3 from,Vector3 to,int side,ShoreGate[] gates){
        var clipped=new List<(float Start,float End)>(1);
        foreach(var (spec,site) in gates){
            if(spec.Side!=side)continue;
            float SignedX(Vector3 p)=>site.W-(site.Basis.Inverse()*(p-site.Origin)).X-ShoreDoorX(spec,site.W);
            float a=SignedX(from),b=SignedX(to),dx=b-a;
            if(Abs(dx)<1e-5f){
                if(Abs(a)<=PilotRailOpening)clipped.Add((0,1));
                continue;
            }
            float lo=(-PilotRailOpening-a)/dx,hi=(PilotRailOpening-a)/dx;
            if(dx<0)(lo,hi)=(hi,lo);
            if(hi>0&&lo<1)clipped.Add((Max(0,lo),Min(1,hi)));
        }
        if(clipped.Count==0){
            Rail(from,to,.91f);
            return;
        }
        clipped.Sort((a,b)=>a.Start.CompareTo(b.Start));
        float cursor=0;
        foreach(var (start,end) in clipped){
            if(start-cursor>.012f)Rail(from.Lerp(to,cursor),from.Lerp(to,start),.91f);
            cursor=Max(cursor,end);
        }
        if(cursor<.988f)Rail(from.Lerp(to,cursor),to,.91f);
    }

    private void BuildShoreInterior(Node3D shell,Node3D cap,ShorePlacement site,ShoreInteriorSpec spec,float height,int seed)
    {
        float w=site.W,d=site.D,x=ShoreDoorX(spec,w),lift=site.Lift,opening=spec.DoorWidth,toe=spec.ToeZ;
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

        float half=opening/2;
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
        frame.Plank(x,PilotHead+.033f,.012f,opening+.18f,.069f,.145f,"#6a5545");
        float window=spec.Compact?(x+half+w)*.5f:x-.5f*(x+half);
        facing.Plank(window,1.40f,.061f,.63f,.55f,.028f,"#3b3e37");
        foreach(float y in new[]{1.10f,1.69f})frame.Plank(window,y,.076f,.75f,.058f,.087f,"#74634f");
        for(int j=0;j<6;j++)
            frame.Plank(window,1.16f+.094f*j,.078f,.63f,.068f,.052f,Pick(ScrapWood,seed+j));
        Place(facing,"#c2ad90",rear,.55f,FinishKind.Wood);
        Place(frame,"#b6a48c",rear,.53f,FinishKind.Wood);

        var closed=new Vector3(x,0,-.115f);
        var open=closed+Vector3.Right*(spec.PocketDirection*(opening+spec.PocketExtra));
        var door=Group("PintuGeser",open,plan);
        var leaf=new Joinery();var track=new Joinery();
        for(int j=0;j<8;j++)
            leaf.Plank(((j+.5f)/8-.5f)*opening,1.049f,0,opening/8-.002f,2.052f,.061f,
                j==2?"#816c51":"#5f7169");
        foreach(float z in new[]{-.046f,.044f}){
            leaf.Beam(new(-.342f,.93f,z),new(-.342f,1.12f,z),.023f,"#aa9677");
            leaf.Plank(0,.34f,z,opening,.054f,.025f,"#554c3d");
        }
        track.Plank(x+(open.X-closed.X)/2,2.125f,-.12f,opening+Abs(open.X-closed.X)+.088f,.053f,.096f,"#71634f");
        Place(leaf,"#c7bda3",door,.43f,FinishKind.Wood);
        Place(track,"#ada18c",plan,.53f,FinishKind.Wood);
        Solid(door,new(0,1.049f,0),new(opening,2.052f,.081f));
        // A visible threshold and a physically continuous hoist-free step/ramp.
        var access=Group("GuardedStoop",Vector3.Zero,plan);
        var timber=new Joinery();
        float run=toe-PilotLandingZ;
        float pitch=Atan2(lift,run),len=Sqrt(run*run+lift*lift);
        float Y(float z)=>z<=PilotLandingZ?0:-lift*Mathf.Clamp((z-PilotLandingZ)/run,0,1);
        var ramp=Group("Slope",new(x,-lift*.5f,(toe+PilotLandingZ)*.5f),access);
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
            Rail(plan.ToGlobal(new(u,Y(toe),toe)),plan.ToGlobal(new(u,0,PilotLandingZ)),.94f);
            Rail(plan.ToGlobal(new(u,0,PilotLandingZ)),plan.ToGlobal(new(u,0,0)),.94f);
            foreach(float z in new[]{.12f,.57f}){
                var p=new Vector3(u,Y(z)-.05f,z);
                timber.Beam(p,p-Vector3.Up*(lift+.51f),.084f,Pick(ScrapWood,seed+3));
            }
        }
        Place(timber,"#b4a688",access,.62f,FinishKind.Wood);

        var entry=new Vector3(x,0,-.60f);
        Vector3 hall=entry,bedside,tableSide;
        if(spec.Fit==ShoreFitProfile.ShallowTransverse){
            (hall,bedside,tableSide)=DressTransverseShoreHome(plan,w,d,x,spec,seed);
        }else if(spec.Adaptive){
            (hall,bedside,tableSide)=DressAdaptedShoreHome(plan,w,d,x,spec,seed);
        }else{
            if(spec.Compact)DressCompactShoreHome(plan,w,d,seed,spec.Id);
            else DressFamilyShoreHome(plan,w,seed);
            bedside=spec.Compact?new Vector3(w<2.4f?.94f:1.12f,0,-1.17f):new Vector3(1.65f,0,-1.98f);
            tableSide=spec.Compact?new Vector3(w<2.4f?.73f:.88f,0,-1.68f):new Vector3(2.78f,0,-2.55f);
        }
        float laneZ=spec.Adaptive||spec.Compact?toe+spec.LaneExtra:1.40f;
        shoreInteriors.Add(spec.Id,new(spec.Id,plan,door,cap,rear,open,closed,
            new(x,-lift,laneZ),new(x,-lift,toe),new(x,0,PilotLandingZ),
            entry,bedside,tableSide,w,d,height,hall,spec.DoorWidth));
    }

    private (Vector3 Hall,Vector3 Bedside,Vector3 TableSide) DressTransverseShoreHome(
        Node3D plan,float w,float d,float entryX,ShoreInteriorSpec spec,int seed)
    {
        var room=Group("Furnishings",Vector3.Zero,plan);
        var timber=new Joinery();var fabric=new Joinery();var crockery=new Joinery();
        const float bedLength=1.91f,bedWidth=.89f,bedTop=.415f;
        float bx=w-.105f-bedLength*.5f,bz=-d+.122f+bedWidth*.5f;
        foreach(float dx in new[]{-.5f,.5f})foreach(float dz in new[]{-.5f,.5f})
            timber.Plank(bx+dx*(bedLength-.14f),.136f,bz+dz*(bedWidth-.13f),.064f,.272f,.067f,"#80684d");
        timber.Plank(bx,.275f,bz,bedLength,.126f,bedWidth,Pick(ScrapWood,seed+3));
        fabric.Plank(bx,.372f,bz,bedLength-.018f,.09f,bedWidth-.022f,"#c6ba9d");
        fabric.Plank(bx+.665f,.446f,bz,.266f,.064f,.60f,"#ccb897");
        string cover=spec.Serial==8?"#808666":"#9d6257";
        fabric.Plank(bx-.20f,.425f,bz,1.25f,.022f,bedWidth-.018f,cover);
        for(int j=0;j<8;j++)
            fabric.Plank(bx-.72f+j*.149f,.438f,bz,.024f,.008f,bedWidth-.042f,
                j%3==0?"#b48f68":cover);
        Solid(room,new(bx,.242f,bz),new(bedLength,.484f,bedWidth));

        // The writing desk sits forward and left, outside the open leaf pocket.
        const float tx=.265f,td=.54f,tw=.35f,tz=-.34f,th=.746f;
        timber.Plank(tx,th-.038f,tz,tw,.076f,td,Pick(ScrapWood,seed+7));
        foreach(float z in new[]{tz-.195f,tz+.195f})
            timber.Beam(new(.088f,.495f,z),new(tx+.141f,th-.066f,z),.037f,"#79654d");
        Solid(room,new(tx,th/2,tz),new(tw,th,td));
        var lamp=new Vector3(.22f,2.113f,tz);
        crockery.Beam(lamp,lamp+Vector3.Up*.12f,.010f,"#5a5549");
        Spin(crockery,lamp,"#84938a",(.083f,0),(.081f,.029f),(.035f,.082f),(0,.085f));
        room.AddChild(new OmniLight3D{Name="TableLamp",Position=lamp-Vector3.Up*.09f,
            LightColor=new Color("#f8d6a5"),LightEnergy=.46f,OmniRange=2.64f});
        Place(timber,"#b5a790",room,.54f,FinishKind.Wood);
        Place(fabric,"#c7bea8",room,.40f,FinishKind.Paint);
        Place(crockery,"#b3b4a3",room,.45f,FinishKind.Iron);
        ShoreDomesticDetail(room,spec.Id,new(tx,th,tz),new(tw,td));

        float bedside=spec.Serial==8?2.62f:1.61f;
        return (new(entryX,0,-.66f),new(bedside,0,-.61f),new(.86f,0,-.44f));
    }

    private (Vector3 Hall,Vector3 Bedside,Vector3 TableSide) DressAdaptedShoreHome(
        Node3D plan,float w,float d,float entryX,ShoreInteriorSpec spec,int seed)
    {
        var room=Group("Furnishings",Vector3.Zero,plan);
        var timber=new Joinery();var fabric=new Joinery();var ware=new Joinery();
        bool family=!spec.Compact;
        int pattern=(spec.Serial+spec.Side*2)%3;
        bool tight=spec.Fit!=ShoreFitProfile.Standard;
        float bedW=tight?(family?.90f:.84f):family?.93f:w<2.43f?.84f:.88f;
        float bedL=family?1.96f:1.90f,bedH=pattern==0?.375f:pattern==1?.465f:.425f;
        float bx=w-.09f-bedW*.5f,bz=-d+.126f+bedL*.5f;
        float edge=bx-bedW*.5f;
        foreach(float sx in new[]{-.5f,.5f})foreach(float sz in new[]{-.5f,.5f})
            timber.Plank(bx+sx*(bedW-.13f),(bedH-.11f)*.47f,bz+sz*(bedL-.14f),.065f,(bedH-.11f)*.94f,.073f,Pick(ScrapWood,seed+5));
        timber.Plank(bx,bedH-.155f,bz,bedW,.11f,bedL,Pick(ScrapWood,seed+11));
        fabric.Plank(bx,bedH-.048f,bz,bedW-.02f,.096f,bedL-.02f,"#b9b59d");
        var quilt=Pick(new[]{"#95816a","#536f74","#8b5e53","#807453","#64796a"},seed);
        fabric.Plank(bx,bedH+.007f,bz+.21f,bedW-.016f,.023f,bedL*.62f,quilt);
        fabric.Plank(bx,bedH+.042f,bz-bedL*.35f,bedW*.69f,.054f,.29f,"#c6b699");
        for(int j=0;j<7;j++)
            fabric.Plank(bx,bedH+.024f,bz-.24f+j*.142f,bedW-.042f,.008f,.025f,
                j%2==0?"#b3a486":quilt);
        Solid(room,new(bx,bedH*.54f,bz),new(bedW,bedH*1.08f,bedL));

        // An elongated wall worktop gives the narrow rooms usable domestic
        // frontage without consuming the entire return aisle. No chair/cupboard.
        float tw=tight?(family?Min(.48f,w*.161f):Mathf.Clamp(w-1.81f,.235f,.283f)):
            family?.54f:w<2.43f?.31f:.42f;
        float td=tight?(family?.75f:.78f):family?.72f:pattern==0?.59f:.66f;
        float th=family&&pattern==0?.42f:pattern==1?.73f:.77f;
        float tx=.085f+tw*.5f,tz=Max(-d+.45f,-1.69f-(pattern==2?.21f:0));
        float tableEdge=tx+tw*.5f;
        timber.Plank(tx,th-.035f,tz,tw,.07f,td,Pick(ScrapWood,seed+2));
        // Compact rooms use either braced side tables or raised two-leg desks;
        // larger rooms get a low tikar table or four-leg shared work surface.
        foreach(float sign in new[]{-1f,1f}){
            float z=tz+sign*(td*.5f-.059f);
            if(!family&&pattern==2)
                timber.Beam(new(.09f,th*.56f,z),new(tableEdge-.03f,th-.059f,z),.034f,Pick(ScrapWood,seed+4));
            else for(int j=0;j<(family?2:1);j++)
                timber.Plank(j==0?tableEdge-.06f:.13f,th*.5f,z,.051f,th,.055f,Pick(ScrapWood,seed+2));
        }
        Solid(room,new(tx,th*.5f,tz),new(tw,th,td));

        float right=tableEdge+.35f,left=edge-.35f;
        float middle=(right+left)*.5f;
        if(family){
            fabric.Plank(middle,.012f,-1.02f,Min(.83f,edge-tableEdge-.13f),.016f,1.08f,"#918460");
            timber.Plank(.18f,1.37f,-2.48f,.225f,.077f,.74f,Pick(ScrapWood,seed+13));
            Spin(ware,new(.17f,1.408f,-2.62f),"#8a9c8f",(.060f,0),(.068f,.035f),(.063f,.087f),(.045f,.09f));
        }
        var lamp=new Vector3(.19f,2.122f,tz);
        ware.Beam(lamp,lamp+Vector3.Up*.11f,.011f,"#61523f");
        Spin(ware,lamp,"#81948b",(.087f,0),(.085f,.029f),(.033f,.076f),(0,.079f));
        room.AddChild(new OmniLight3D{Name="TaskLamp",Position=lamp-Vector3.Up*.083f,
            LightColor=new Color("#f9d7ab"),LightEnergy=.47f,OmniRange=2.71f});
        Place(timber,"#b8ab92",room,.55f,FinishKind.Wood);
        Place(fabric,"#c2b8a2",room,.38f,FinishKind.Paint);
        Place(ware,"#b5aa8b",room,.47f,FinishKind.Iron);
        ShoreDomesticDetail(room,spec.Id,new(tx,th,tz),new(tw,td));
        // Turn while still between room front and fixed furniture.
        float hallX=Mathf.Lerp(entryX,middle,.74f);
        return (new(hallX,0,-.92f),new(left,0,bz),new(right,0,tz));
    }

    private void DressFamilyShoreHome(Node3D plan,float w,int seed)
    {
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
        fabric.Plank(w/2,.013f,-1.67f,.94f,.018f,1.34f,"#887750");
        foreach(float offset in new[]{-.441f,.441f})
            fabric.Plank(w/2+offset,.025f,-1.67f,.024f,.006f,1.32f,"#597a70");
        var lamp=new Vector3(3.43f,2.13f,-2.46f);
        metal.Beam(lamp,lamp+Vector3.Up*.12f,.010f,"#4d4c43");
        Spin(metal,lamp,"#80908a",(.116f,0),(.115f,.028f),(.037f,.084f),(0,.086f));
        furnishings.AddChild(new OmniLight3D{Name="TableLamp",Position=lamp-Vector3.Up*.10f,
            LightColor=new Color("#ffd4a3"),LightEnergy=.63f,OmniRange=3.46f});
        Place(wood,"#b4a28d",furnishings,.55f,FinishKind.Wood);
        Place(fabric,"#d0c2aa",furnishings,.37f,FinishKind.Paint);
        Place(metal,"#c4b597",furnishings,.39f,FinishKind.Iron);

    }

    private void DressCompactShoreHome(Node3D plan,float w,float d,int seed,string id)
    {
        var furnishings=Group("Furnishings",Vector3.Zero,plan);
        var wood=new Joinery();var fabric=new Joinery();var crockery=new Joinery();
        bool shallow=w<2.4f;
        float bedWidth=shallow?.84f:.885f,bedX=w-.53f,bedZ=-d+.12f+.955f;
        const float bedLength=1.91f;
        foreach(int dx in new[]{-1,1})foreach(int dz in new[]{-1,1})
            wood.Plank(bedX+dx*(bedWidth/2-.06f),.126f,bedZ+dz*.865f,.064f,.252f,.066f,"#77654d");
        wood.Plank(bedX,.244f,bedZ,bedWidth,.114f,bedLength,"#a38e70");
        fabric.Plank(bedX,.345f,bedZ,bedWidth-.026f,.11f,bedLength-.044f,"#c4bea0");
        fabric.Plank(bedX,.431f,bedZ-.667f,bedWidth*.71f,.061f,.302f,"#d3bba3");
        fabric.Plank(bedX,.413f,bedZ+.25f,bedWidth-.014f,.019f,1.18f,
            id=="Kali-2-37"?"#577885":"#8b5348");
        for(int j=0;j<8;j++)
            fabric.Plank(bedX,.428f,bedZ-.19f+j*.122f,bedWidth-.038f,.008f,.018f,j%3==1?"#bd9a72":"#858875");
        Solid(furnishings,new(bedX,.236f,bedZ),new(bedWidth,.472f,bedLength));

        float tableX=shallow?.2295f:.29f,tableZ=shallow?-1.68f:-1.72f;
        float tableWidth=shallow?.299f:.42f;
        const float tableDepth=.68f,tableHeight=.75f;
        wood.Plank(tableX,tableHeight-.038f,tableZ,tableWidth,.076f,tableDepth,"#a68c6e");
        // Wall-mounted desk: no extra chair collider in the narrow return lane.
        foreach(float z in new[]{tableZ-.22f,tableZ+.22f}){
            wood.Beam(new(.084f,.45f,z),new(tableX+tableWidth*.43f,.705f,z),.030f,"#837358");
            wood.Plank(.084f,.58f,z,.059f,.296f,.062f,"#786951");
        }
        Solid(furnishings,new(tableX,tableHeight/2,tableZ),new(tableWidth,tableHeight,tableDepth));
        var lampPoint=new Vector3(.21f,2.126f,tableZ);
        crockery.Beam(lampPoint,lampPoint+Vector3.Up*.11f,.010f,"#585144");
        Spin(crockery,lampPoint,"#87958d",(.083f,0),(.082f,.034f),(.032f,.077f),(0,.079f));
        furnishings.AddChild(new OmniLight3D{Name="DeskLamp",Position=lampPoint-Vector3.Up*.09f,
            LightColor=new Color("#ffd4a3"),LightEnergy=.50f,OmniRange=2.98f});
        Place(wood,"#b1a28d",furnishings,.56f,FinishKind.Wood);
        Place(fabric,"#c8beaa",furnishings,.42f,FinishKind.Paint);
        Place(crockery,"#9d9d8c",furnishings,.43f,FinishKind.Iron);
        ShoreDomesticDetail(furnishings,id,new(tableX,tableHeight,tableZ),new(tableWidth,tableDepth));
    }

    // Kept for the original integration and its fixed camera/test entry point.
    private void SetShorePilotDoor(bool open)=>SetShoreInteriorDoor("Kali-1-20",open);

    private bool SetShoreInteriorDoor(string id,bool open){
        if(!shoreInteriors.TryGetValue(id,out var room))return false;
        room.Door.Position=open?room.Open:room.Closed;
        return true;
    }

    private bool TrySlideShorePilotDoor()
    {
        ShorePilotInterior? candidate=null;
        Vector3 actor=default;
        float best=float.PositiveInfinity;
        foreach(var p in shoreInteriors.Values){
            var q=p.Plan.ToLocal(walker.GlobalPosition);
            if(Abs(q.X-p.Closed.X)>.78f||Abs(q.Y)>.32f||Abs(q.Z-p.Closed.Z)>1.06f)continue;
            float distance=q.DistanceSquaredTo(p.Closed);
            if(distance>=best)continue;
            best=distance;candidate=p;actor=q;
        }
        if(candidate is not {} room)return false;
        const float capsuleRadius=.265f;
        float half=room.DoorWidth/2;
        bool sweptX=actor.X>=Min(room.Closed.X,room.Open.X)-half-capsuleRadius &&
            actor.X<=Max(room.Closed.X,room.Open.X)+half+capsuleRadius;
        if(sweptX&&Abs(actor.Z-room.Closed.Z)<capsuleRadius+.041f+.025f)return true;
        SetShoreInteriorDoor(room.Id,room.Door.Position!=room.Open);
        return true;
    }
}
