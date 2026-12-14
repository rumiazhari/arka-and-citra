using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static ArkaAndCitra.RiverCatalogue;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly List<(int index,string mode)> plates=new();
    private int selected,plate,waitFrames;
    private bool testingRiver,recordRiver;
    private float heading,tilt;
    private string perspective="front";
    private Label? legend;
    protected void AtlasStart(){
        var args=OS.GetCmdlineUserArgs();
        testingRiver=args.Contains("--river-test");
        recordRiver=args.Contains("--river-capture");
        kampung=true;
        mobileBudget=RenderingServer.GetCurrentRenderingMethod()=="mobile"||args.Contains("--mobile-budget");
        shader=GD.Load<Shader>("res://assets/settlement.gdshader");
        world=new Node3D{Name="Library"};AddChild(world);
        SetLighting();Daylight();
        GD.Print($"RIVER {RenderingServer.GetVideoAdapterName()} {RenderingServer.GetCurrentRenderingMethod()}");
        foreach(var p in Modules){
            int j=p.Number-1;
            var center=new Vector3((j%7-3)*(testingRiver?18:8.7f),testingRiver?(j%5-2)*.57f:0,
                (j/7-1.5f)*(testingRiver?18:14));
            var t=new Transform3D(new Basis(Vector3.Up,testingRiver?j%4*PI/2:0),center).TranslatedLocal(new(-p.W/2,0,p.D/2));
            var site=InstallRiverPlot(p,world,t);
            var floor=new Vector3(p.W/2+(p.Flight?.85f:0),-.08f,(-p.D+p.Front)/2);
            var dim=new Vector3(p.W+1.68f+(p.Flight?1.7f:0),.16f,p.D+p.Front+3.34f);
            var plinth=new Joinery();
            plinth.Plank(floor.X,floor.Y,floor.Z,dim.X,dim.Y,dim.Z);
            Place(plinth,"#857e70",site,kind:FinishKind.Concrete);
            Solid(site,floor,dim);
            plates.Add((j,"front"));
            if(p.District==Zone.Bank||p.Number==5)plates.Add((j,"rear"));
            if(p.Open){
                for(int f=0;f<p.Storeys;f++)plates.Add((j,"plan"+f));
                plates.Add((j,"inside"));
            }
            if(p.Number is 1 or 8 or 17 or 23 or 24 or 25)plates.Add((j,"street"));
        }
        lots.AddRange(riverLots);
        walker=new CharacterBody3D{FloorSnapLength=.28f,FloorMaxAngle=.8f,CollisionLayer=2};
        AddChild(walker);
        walker.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.265f,Height=1.72f},Position=Vector3.Up*.86f});
        BuildSkyField();Quality(args);Monsoon(args);
        if(!recordRiver&&!testingRiver){
            legend=new Label{Position=new(12,10)};
            legend.AddThemeConstantOverride("outline_size",5);
            AddChild(legend);
        }
        ShowPlate(0,"front");
    }
    private void ShowPlate(int j,string mode){
        selected=(j+28)%28;
        var p=Modules[selected];var l=lots[selected];
        foreach(var q in lots)q.Root.GetParent<Node3D>().Visible=l==q;
        bool plan=mode.StartsWith("plan")&&p.Open;
        int f=plan?int.Parse(mode[4..])%p.Storeys:0;
        l.Cap.Visible=!plan;
        for(int i=0;i<p.Storeys;i++){
            var s=l.Levels[i];
            s.near.Visible=!plan;
            s.fittings.Visible=s.slab.Visible=s.walls.Visible=!plan||i<=f;
        }
        perspective=mode;
        firstPerson=mode is "inside" or "street";
        bool inside=mode=="inside";
        walker.Position=l.Point(p.Entry,inside?.03f:.02f-p.Lift,inside?-1.03f:p.Toe.Z+1.42f);
        walker.Velocity=Vector3.Zero;
        camera.Projection=firstPerson?Camera3D.ProjectionType.Perspective:Camera3D.ProjectionType.Orthogonal;
        camera.Fov=75;
        heading=inside?-.38f:mode=="rear"?PI+.54f:plan?-.19f:firstPerson?-.14f:.48f;
        tilt=inside?-.21f:firstPerson?.184f:plan?1.21f:.41f;
        if(!recordRiver&&!testingRiver)Input.MouseMode=firstPerson?Input.MouseModeEnum.Captured:Input.MouseModeEnum.Visible;
        if(legend!=null)legend.Text=$"{p.Id}   {p.Title}   {p.District}   {p.Beds} places   {(p.Open?"open":"sealed")}\n← → browse   Q/R turn   F floor   B rear   V walk   WASD + mouse   E door   Esc overview";
        FrameRiver();
        if(plan)walker.Position=l.Point(p.W*.5f,f*3,-p.D*.52f);
        Adapt(0,true);
        waitFrames=0;
    }
    private void FrameRiver(){
        if(firstPerson){
            camera.Position=walker.Position+Vector3.Up*1.56f;
            camera.Rotation=new(tilt,heading,0);return;
        }
        var p=Modules[selected];var l=lots[selected];
        bool plan=perspective.StartsWith("plan")&&p.Open;
        float h=p.Storeys*3+p.Lift+1.46f;
        float y=plan?int.Parse(perspective[4..])%p.Storeys*3+.94f:h*.49f-p.Lift;
        var aim=l.Point(p.W/2,y,-p.D*.46f);
        camera.Size=plan?p.D+2.21f:h*.94f+5.63f;
        camera.Position=aim+new Vector3(Sin(heading)*Cos(tilt),Sin(tilt),Cos(heading)*Cos(tilt))*25;
        camera.LookAt(aim);
    }
    protected void AtlasPhysics(float dt){
        if(testingRiver){
            if(++frames==5){
                try{CheckRiver();GetTree().Quit();}
                catch(Exception ex){GD.PrintErr(ex);GetTree().Quit(1);}
            }
            return;
        }
        if(recordRiver||!firstPerson)return;
        float KeyAxis(Key a,Key b)=>(Input.IsKeyPressed(a)?1:0)-(Input.IsKeyPressed(b)?1:0);
        var dir=new Vector3(KeyAxis(Key.D,Key.A),0,KeyAxis(Key.S,Key.W)).Normalized().Rotated(Vector3.Up,heading);
        walker.Velocity=dir*2.44f+Vector3.Up*(walker.IsOnFloor()?-.1f:walker.Velocity.Y-dt*14);
        walker.MoveAndSlide();
        if(walker.Position.Y<-2)ShowPlate(selected,"street");
    }
    protected void AtlasFrame(float dt){
        if(testingRiver)return;
        if(!recordRiver){FrameRiver();Adapt(dt);return;}
        if(++waitFrames<5||plate>=plates.Count)return;
        var (j,name)=plates[plate++];
        using var img=GetViewport().GetTexture().GetImage();
        string file=Modules[j].Id+"-"+name+".jpg";
        if(img.SaveJpg(ReviewFile(file),.94f)!=Error.Ok){GetTree().Quit(1);return;}
        GD.Print(file);
        if(plate==plates.Count)GetTree().Quit();
        else ShowPlate(plates[plate].index,plates[plate].mode);
    }
    protected void AtlasKey(InputEvent ev){
        if(testingRiver||recordRiver)return;
        if(firstPerson&&ev is InputEventMouseMotion m){heading-=m.Relative.X*.003f;tilt=Mathf.Clamp(tilt-m.Relative.Y*.003f,-1.36f,1.36f);}
        if(ev is not InputEventKey{Pressed:true,Echo:false} k)return;
        switch(k.Keycode){
            case Key.Right:ShowPlate(selected+1,"front");break;
            case Key.Left:ShowPlate(selected-1,"front");break;
            case Key.V:ShowPlate(selected,"street");break;
            case Key.Escape:ShowPlate(selected,"front");break;
            case Key.B:ShowPlate(selected,"rear");break;
            case Key.Q:heading-=.33f;break;
            case Key.R:heading+=.33f;break;
            case Key.E:if(firstPerson)SlideDoor();break;
            case Key.F:if(Modules[selected].Open)ShowPlate(selected,"plan"+(perspective.StartsWith("plan")?(int.Parse(perspective[4..])+1)%Modules[selected].Storeys:0));break;
        }
    }
}
