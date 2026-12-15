using ArkaAndCitra.Population;
using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private NavigationRegion3D region=null!;
    private bool checking;
    private ulong sampleStart;
    private int ticks,failures,shot=-1;
    private float viewSize=11;
    private Vector3 viewAxis;
    private readonly string[] views={"overhead","street","interior","unlit","terrace","road","gate","district","aerial","portrait","stride"};
    private readonly System.Collections.Generic.List<Figure> residents=new();
    private float idleTime,walkPhase;

    private Figure ResidentAt(int id,Vector3 position,float yaw=0){
        var figure=Figure.Create(Resident.All[id]);
        figure.Position=position;
        figure.Rotation=new(0,yaw,0);
        // Ambient cast retain the original walk-through behaviour.
        if(id!=0)figure.CollisionLayer=figure.CollisionMask=0;
        world.AddChild(figure);
        foreach(var mesh in figure.Rig.GetChildren().OfType<MeshInstance3D>())
            if(mesh.MaterialOverride is ShaderMaterial m)m.SetShaderParameter("sky_access",skyMap);
        residents.Add(figure);
        figure.Pose(Activity.Stand,id*.37f);
        return figure;
    }

    private void Explore(string[] args)
    {
        checking=args.Contains("--p03-test");
        if(args.Contains("--p03-qa"))shot=0;
        viewAxis=camera.Position.Normalized();
        region=new NavigationRegion3D{
            NavigationMesh=new NavigationMesh{
                GeometryParsedGeometryType=NavigationMesh.ParsedGeometryType.StaticColliders,
                CellSize=.1f,CellHeight=.05f,AgentHeight=1.7f,AgentRadius=.3f,
                AgentMaxClimb=.2f,AgentMaxSlope=44,RegionMinSize=2,
                FilterWalkableLowHeightSpans=true,FilterLedgeSpans=true
            }
        };
        AddChild(region);
        world.Reparent(region);
        NavigationServer3D.MapSetCellSize(GetWorld3D().NavigationMap,.1f);
        NavigationServer3D.MapSetCellHeight(GetWorld3D().NavigationMap,.05f);
        region.BakeNavigationMesh(false);
        walker=ResidentAt(0,new(-4.48f,.02f,.35f));
        walker.FloorSnapLength=.28f;
        walker.FloorMaxAngle=.79f;
        walker.FloorConstantSpeed=true;
        var capsule=walker.GetChildren().OfType<CollisionShape3D>().Single();
        capsule.Position=Vector3.Up*.86f;
        capsule.Shape=new CapsuleShape3D{Radius=.265f,Height=1.72f};
        ResidentAt(1,new(-2.47f,.01f,-5.7f),-1.13f);
        ResidentAt(2,new(-4.39f,.01f,-5.24f),1.72f);
        ResidentAt(3,new(.32f,0,11.53f),-1.15f);
        ResidentAt(6,new(2.56f,.01f,-4.1f));
        ResidentAt(9,new(8.1f,0,-.9f),-.58f);
        ResidentAt(14,new(16.42f,.01f,8.63f),.64f);
        ResidentAt(5,new(8.42f,0,10.32f),.34f);
        FrameWalk();
        if(shot>=0)Compose();
        StartMeter(args); if(args.Contains("--fps-showcase-export")) { CallDeferred(nameof(ExportFpsShowcase)); return; }
        if(args.Contains("--p05-inspect")){inspection=0;shot=0;}
        interiorReview=args.Contains("--interior-review");
        if(interiorReview || args.Contains("--world-review")){
            if(DisplayServer.GetName()=="headless"){GetTree().Quit(1);return;}
            isoNear=camera.Near; shot=0; worldShot=0; frames=0;
        }
        SetupView(args);
    }

    private void KampungInput(InputEvent ev)
    {
        if(shot>=0||checking)return;
        if(ViewInput(ev))return;
        if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.R}){Window();return;}
        if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.F}){Nudge();return;}
        if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.E}){SlideDoor();return;}
        if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.F3}){
            if(firstPerson)SetFirstPerson(false);
            GetTree().SetMeta("visit",false);
            GetTree().ReloadCurrentScene();
        }
        if(ev is InputEventMouseButton {Pressed:true} mouse){
            if(mouse.ButtonIndex==MouseButton.WheelUp)viewSize=Max(6,viewSize-1);
            if(mouse.ButtonIndex==MouseButton.WheelDown)viewSize=Min(30,viewSize+1);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if(!kampung||shot>=0)return;
        EnvironmentalPhysics(delta);
        Vector3 dir=Vector3.Zero;
        if(recordVisit)dir=VisitInput();
        else if(checking){
            // The enlarged region can still be synchronizing as the fixed-fps
            // headless runner consumes its frame budget. Yield at both gates.
            var map=GetWorld3D().NavigationMap;
            if(NavigationServer3D.RegionGetIterationId(region.GetRid())==0 ||
                NavigationServer3D.MapGetIterationId(map)==0 ||
                (ticks==0 && NavigationServer3D.MapGetClosestPoint(map,walker.Position)==Vector3.Zero)){
                OS.DelayMsec(2);
                return;
            }
            if(ticks==0)GD.Print($"P03 navigation ready at physics frame {Engine.GetPhysicsFrames()}");
            ticks++;
            if(ticks<6)return;
            dir=CheckWalk();
            if(IsQueuedForDeletion())return;
        }else if(firstPerson){
            if(Input.MouseMode==Input.MouseModeEnum.Captured){
                float f=(Input.IsKeyPressed(Key.W)||Input.IsKeyPressed(Key.Up)?1:0)-(Input.IsKeyPressed(Key.S)||Input.IsKeyPressed(Key.Down)?1:0);
                float r=(Input.IsKeyPressed(Key.D)||Input.IsKeyPressed(Key.Right)?1:0)-(Input.IsKeyPressed(Key.A)||Input.IsKeyPressed(Key.Left)?1:0);
                dir=FirstPersonDirection(f,r);
            }
        }else{
            if(Input.IsKeyPressed(Key.W))dir-=camera.Basis.Z;
            if(Input.IsKeyPressed(Key.S))dir+=camera.Basis.Z;
            dir.Y=0;
            dir=dir.Normalized();
            if(Input.IsKeyPressed(Key.A))dir-=camera.Basis.X;
            if(Input.IsKeyPressed(Key.D))dir+=camera.Basis.X;
            dir.X+= (Input.IsKeyPressed(Key.Right)?1:0)-(Input.IsKeyPressed(Key.Left)?1:0);
            dir.Z+= (Input.IsKeyPressed(Key.Down)?1:0)-(Input.IsKeyPressed(Key.Up)?1:0);
        }
        if(firstPerson)walker.Rotation=new(0,lookYaw+Mathf.Pi,0);
        else if(dir.LengthSquared()>.01f)walker.Rotation=new(0,Atan2(dir.X,dir.Z),0);
        walker.Velocity=dir.Normalized()*2.65f+Vector3.Up*(walker.IsOnFloor()?-.1f:walker.Velocity.Y-18*(float)delta);
        var before=walker.Position;
        walker.MoveAndSlide();
        Adapt((float)delta);
        idleTime+=(float)delta;
        var motion=walker.Position-before;
        float distance=new Vector2(motion.X,motion.Z).Length();
        walkPhase+=distance*.72f;
        foreach(var actor in residents){
            if(actor==walker && distance>.0001f)actor.Pose(Activity.Walk,walkPhase);
            else actor.Pose(Activity.Stand,idleTime+actor.Person.Id*.37f);
        }
        FrameWalk();
    }

    private void FrameWalk()
    {
        if(firstPerson){FirstPersonFrame();return;}
        var p=walker.Position;
        camera.Size=viewSize;
        camera.Position=p+viewAxis*34;
        camera.LookAt(p);
        Cutaway(p);
    }

    private void Cutaway(Vector3 p,bool overview=false)
    {
        RiverCutaway(p,overview);
        DenseCutaway(p,overview);
        InformalCutaway(p,overview);
        RoomCutaway(p,overview);
        foreach(var panel in perimeter){
            var delta=panel.GlobalPosition-p;
            panel.Visible=overview||delta.Length()>5.4f||delta.Dot(viewAxis)<0;
        }
        bool indoors=!overview && lots.Concat(riverLots).Any(l=>{
            var pos=l.Root.ToLocal(p);
            return pos.X>0&&pos.X<l.W&&pos.Z<0&&pos.Z>-l.D&&pos.Y<l.Floors*Rise-.1f;
        });
        foreach(var lot in lots.Concat(riverLots)){
            var q=lot.Root.ToLocal(p);
            bool inside=q.X>0&&q.X<lot.W&&q.Z<0&&q.Z>-lot.D;
            // Trace from head and shoulders toward the orthographic eye.
            // Only remove the obstructing storeys. Keep the collision active.
            int visible=lot.Floors;
            if(!overview && inside)visible=Mathf.Clamp((int)((q.Y+.09f)/Rise),0,lot.Floors);
            else if(!overview){
                var dir=lot.Root.Basis.Inverse()*viewAxis;
                for(float t=.25f;t<13;t+=.25f){
                    var r=q+dir*t;
                    if(r.X<-.65f||r.X>lot.W+.65f||r.Z>1.13f||r.Z<-lot.D-.58f)continue;
                    if(r.Y<lot.Floors*Rise+1.5f)visible=Mathf.Clamp((int)(r.Y/Rise)-1,-1,lot.Floors-1);
                    break;
                }
            }
            if(indoors&&!inside&&q.X> -4.6f&&q.X<lot.W+4.6f&&q.Z> -lot.D-4.6f&&q.Z<4.6f&&
                (lot.Point(lot.W/2,0,-lot.D/2)-p).Dot(new Vector3(1,0,1))>0){
                visible=System.Math.Min(visible,Mathf.FloorToInt(q.Y/Rise+.03f));
            }
            lot.Cap.Visible=visible>=lot.Floors;
            for(int i=0;i<lot.Floors;i++){
                var (slab,walls,near,items)=lot.Levels[i];
                slab.Visible=i<=Max(visible,0);
                walls.Visible=i<visible||inside&&i==visible;
                items.Visible=walls.Visible || (indoors&&i==visible);
                near.Visible=i<visible;
            }
        }
    }

    private void Compose()
    {
        var p=new Vector3(-4.48f,0,.35f);
        var target=p;var offset=viewAxis*34;
        camera.Size=11;
        camera.Near=.05f;
        camera.Projection=Camera3D.ProjectionType.Orthogonal;
        switch(views[shot]){
            case "overhead": target=new(0,2,0);offset=new(13,30,14);camera.Size=34;break;
            case "stride":
                residents[0].Pose(Activity.Walk,.195f);
                walker.RotateY(1.26f);
                goto case "portrait";
            case "portrait": camera.Near=1.85f; target=p+Vector3.Up*.97f;offset=new(.42f,.18f,2.4f);camera.Size=2.35f;break;
            case "street": target=new(1.3f,1.86f,-1);offset=new(3.26f,-.13f,2.62f);
                camera.Projection=Camera3D.ProjectionType.Perspective;camera.Fov=63;break;
            case "unlit":
                var home=lots.First(l=>l.Id=="Kulsum");
                home.Root.GetNode<OmniLight3D>("Pendant").Visible=false;
                home.Levels[0].fittings.GetNode<MeshInstance3D>("Bulb").MaterialOverride=new StandardMaterial3D();
                goto case "interior";
            case "interior": p=new(-4.65f,0,-4.6f);target=new(-3.8f,.7f,-5.1f);camera.Size=9;break;
            case "terrace":
                lots.First(l=>l.Id=="Kulsum").Root.GetNode<OmniLight3D>("Pendant").Visible=true;
                p=new(-4.2f,6,-6);target=p;camera.Size=10;break;
            case "gate": target=new(28,1.5f,14);offset=new(-3.9f,1.3f,.4f);camera.Size=5.5f;camera.Near=.7f;break;
            case "district": target=new(0,2,0);offset=new(0,52,10);camera.Size=59;
                GetChildren().OfType<WorldEnvironment>().First().Environment.FogEnabled=false;
                GetChildren().OfType<WorldEnvironment>().First().Environment.VolumetricFogEnabled=false;
                break;
            case "aerial": target=new(0,2,0);offset=new(22,33,39);camera.Size=51;break;
            case "road": target=new(6,1,12.85f);offset=new(1,6,4);camera.Size=16;camera.Near=.9f;break;
        }
        walker.Position=p;
        Adapt(0,true);
        camera.Position=target+offset;
        camera.LookAt(target);
        Cutaway(p,views[shot] is not ("interior" or "unlit" or "terrace"));
    }

    private void KampungFrame()
    {
        if(worldShot>=0){WorldReview();return;}
        if(inspection>=0){InspectFrame();return;}
        if(recordVisit){RecordVisit();return;}
        if(shot<0)return;
        if(passes.Length>0){MeterFrame();return;}
        if(++frames==12) sampleStart=Time.GetTicksUsec();
        if(frames<72)return;
        GD.Print($"P04_MS {views[shot]} {(Time.GetTicksUsec()-sampleStart)/60000.0:F2}");
        frames=0;
        using var image=GetViewport().GetTexture().GetImage();
        var file=ReviewFile($"p03-{views[shot]}.png");
        var error=image.SavePng(file);
        GD.Print($"P03_CAPTURE {views[shot]} {error} {image.GetWidth()}x{image.GetHeight()}");
        if(error!=Error.Ok){GetTree().Quit(1);return;}
        if(++shot==views.Length){shot=-1;GetTree().Quit();return;}
        Compose();
    }
}

