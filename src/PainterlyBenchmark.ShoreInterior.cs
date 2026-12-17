using Godot;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private const float PilotRailX=.62f, PilotRailOpening=PilotRailX+.044f, PilotHead=2.10f, PilotLandingZ=.30f;
    private sealed record ShoreInteriorSpec(string Id,int Side,int Serial,bool Compact,float? Depth,float? Lift,int? Yaw,
        float DoorX,float DoorWidth,float ToeZ);
    private readonly record struct ShoreGate(ShoreInteriorSpec Spec,ShorePlacement Site);

    // Stable authored IDs. Serial is only the original visual slot binding; it is
    // never used as the persistence or interaction key.
    private static readonly ShoreInteriorSpec[] AuthoredShoreInteriors=[
        new("Kali-1-19",1,19,true,2.24f,.10f,6,.64f,.96f,.98f),
        new("Kali-1-20",1,20,false,null,null,null,0,1.06f,1.06f),
        new("Kali-2-37",2,37,true,null,.12f,null,.70f,.96f,1.52f)
    ];

    private sealed record ShorePilotInterior(
        string Id,Node3D Plan,Node3D Door,Node3D Cap,Node3D RearWall,
        Vector3 Open,Vector3 Closed,Vector3 Lane,Vector3 Toe,Vector3 Landing,
        Vector3 Entry,Vector3 Bedside,Vector3 TableSide,float Width,float Depth,float WallHeight);

    private readonly Dictionary<string,ShorePilotInterior> shoreInteriors=new();
    private IReadOnlyDictionary<string,ShorePilotInterior> ShoreInteriorRoutes=>shoreInteriors;
    private ShorePilotInterior? shorePilot=>shoreInteriors.GetValueOrDefault("Kali-1-20");

    private static ShoreInteriorSpec? ShoreSpec(int side,int serial)=>
        System.Array.Find(AuthoredShoreInteriors,s=>s.Side==side&&s.Serial==serial);

    private static ShoreBay RealizeShoreBay(ShoreBay bay,ShoreInteriorSpec? spec)=>
        spec is null?bay:bay with {Depth=spec.Depth??bay.Depth,Lift=spec.Lift??bay.Lift,Yaw=spec.Yaw??bay.Yaw};

    private static float ShoreDoorX(ShoreInteriorSpec spec,float width)=>spec.Compact?spec.DoorX:width/2;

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
        var open=closed+Vector3.Right*(opening+.072f);
        var door=Group("PintuGeser",open,plan);
        var leaf=new Joinery();var track=new Joinery();
        for(int j=0;j<8;j++)
            leaf.Plank(((j+.5f)/8-.5f)*opening,1.049f,0,opening/8-.002f,2.052f,.061f,
                j==2?"#816c51":"#5f7169");
        foreach(float z in new[]{-.046f,.044f}){
            leaf.Beam(new(-.342f,.93f,z),new(-.342f,1.12f,z),.023f,"#aa9677");
            leaf.Plank(0,.34f,z,opening,.054f,.025f,"#554c3d");
        }
        track.Plank(x+(open.X-closed.X)/2,2.125f,-.12f,opening+(open.X-closed.X)+.088f,.053f,.096f,"#71634f");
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

        if(spec.Compact)DressCompactShoreHome(plan,w,d,seed,spec.Id);
        else DressFamilyShoreHome(plan,w,seed);

        var bedside=spec.Compact?new Vector3(w<2.4f?.94f:1.12f,0,-1.17f):new Vector3(1.65f,0,-1.98f);
        var tableSide=spec.Compact?new Vector3(w<2.4f?.73f:.88f,0,-1.68f):new Vector3(2.78f,0,-2.55f);
        float laneZ=spec.Compact?toe+.34f:1.40f;
        shoreInteriors.Add(spec.Id,new(spec.Id,plan,door,cap,rear,open,closed,
            new(x,-lift,laneZ),new(x,-lift,toe),new(x,0,PilotLandingZ),
            new(x,0,-.60f),bedside,tableSide,w,d,height));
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
        float half=(room.Open.X-room.Closed.X-.072f)/2;
        bool sweptX=actor.X>=room.Closed.X-half-capsuleRadius &&
            actor.X<=room.Open.X+half+capsuleRadius;
        if(sweptX&&Abs(actor.Z-room.Closed.Z)<capsuleRadius+.041f+.025f)return true;
        SetShoreInteriorDoor(room.Id,room.Door.Position!=room.Open);
        return true;
    }
}
