using Godot;
using System;
using System.Linq;

namespace ArkaAndCitra.Population;

public partial class CharacterAtlas : Node3D
{
    private Figure actor = null!;
    private readonly Camera3D camera = new() { Projection=Camera3D.ProjectionType.Orthogonal, Current=true };
    private readonly Node3D turntable = new();
    private int index;
    private float elapsed, zoom=1;
    private bool paused, elevated;
    private int reviewFrame;
    private bool capture, motion;
    private Activity activity;
    private Mood mood;
    private Kit kit;
    private Condition health;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        capture = args.Contains("--population-review");
        motion = args.Contains("--motion-review");
        if ((capture || motion || args.Contains("--warga-potret")) && DisplayServer.GetName()=="headless")
        {
            GD.PushError("Rendered review requires a display.");
            GetTree().Quit(1);
            return;
        }
        Lighting();
        if (args.Contains("--warga-potret")) { SetProcess(false); WargaPotret(args); return; }
        AddChild(turntable);
        AddChild(camera);
        BuildPanel();
        if (args.Contains("--population-test")) { TestPopulation(); return; }
        if (args.Contains("--cek-warga")) { SetProcess(false); CekWarga(); return; }
        benchmark=args.Contains("--kulsum-review");
        if(benchmark && args.Contains("--poses-only")) shot=System.Array.FindIndex(Views,v=>v.Clip==Activity.Walk);
        if (benchmark && DisplayServer.GetName()=="headless") { GetTree().Quit(1); return; }
        inspect=!benchmark && !motion && !capture && args.Contains("--kulsum-study");
        if(inspect)
        {
            left.Hide();
            for(int i=0;i<3;i++) settings[i].Hide();
        }
        Select(0);
        if(benchmark) SetupStudy();
        GetViewport().SizeChanged += Frame;
        GD.Print($"ATLAS_RENDERER {RenderingServer.GetVideoAdapterName()}");
    }

    private void Lighting()
    {
        // Integrated P02 overcast key, ambient and grade. Inspection distance is inside fog start.
        AddChild(new WorldEnvironment { Environment=new Godot.Environment {
            BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new Color("344247"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=new Color("bfd3e4"),
            AmbientLightEnergy=.69f, TonemapMode=Godot.Environment.ToneMapper.Filmic,
            SsaoEnabled=true, SsaoRadius=.92f, SsaoIntensity=1.24f, SsilEnabled=true, SsilIntensity=.45f,
            AdjustmentEnabled=true, AdjustmentSaturation=.92f, AdjustmentContrast=1.055f, TonemapExposure=1.12f } });
        AddChild(new DirectionalLight3D { RotationDegrees=new Vector3(-52,-37,0), LightColor=new Color("ffe4c1"),
            LightEnergy=.58f, ShadowEnabled=true, ShadowBlur=3, LightAngularDistance=4.2f });
        AddChild(new MeshInstance3D { Mesh=new PlaneMesh { Size=new Vector2(80,80) },
            MaterialOverride=new StandardMaterial3D { AlbedoColor=new Color("536560"), Roughness=1 } });
    }

    private void Select(int next)
    {
        index = (next+Resident.All.Length)%Resident.All.Length;
        if(actor!=null) { turntable.RemoveChild(actor); actor.QueueFree(); }
        actor=(benchmark && shot>0 || inspect && !original) ? Figure.KulsumStudy() : Figure.Create(Resident.All[index],kit,health);
        turntable.AddChild(actor);
        actor.Pose(activity,elapsed);
        actor.Expression(mood);
        UpdateCard();
        Frame();
    }

    private void Frame()
    {
        var size=GetViewport().GetVisibleRect().Size;
        if(size.Y<=0) return;
        float h=actor.Person.Height;
        camera.Size=h*1.29f*zoom;
        float shift = (right.Size.X-(left.Visible?left.Size.X:0))*camera.Size/(2*size.Y);
        Vector3 target=new(0,h*(.5f+Mathf.Clamp((1-zoom)*.64f,0,.37f)),0);
        camera.Position=target+(elevated ? new Vector3(15.2f,30.2f,17.9f) : new Vector3(0,2,10));
        camera.LookAt(target);
        camera.Position+=camera.Basis.X*shift;
    }

    public override void _Process(double delta)
    {
        if(actor==null) return;
        if(benchmark) { CaptureStudy(); return; }
        if(!paused && !capture && !motion) elapsed+=(float)delta;
        actor.Pose(activity,elapsed);
        if(!capture && !motion) return;
        if(++reviewFrame<3) return;
        reviewFrame=0;
        var image=GetViewport().GetTexture().GetImage();
        var label=motion?$"motion-{(int)activity}":$"resident-{index:D2}";
        if(image.SavePng($"user://{label}.png")!=Error.Ok) { GetTree().Quit(1); return; }
        GD.Print($"REVIEW {label} {image.GetSize()} vertices={actor.Vertices}");
        image.Dispose();
        if(motion)
        {
            if(activity==Activity.Fold) { GetTree().Quit(); return; }
            activity++;
            elapsed=.71f;
            kit=(Kit)((int)activity%4);
            mood=(Mood)((int)activity%7);
            health=(Condition)((int)activity%Enum.GetValues<Condition>().Length);
            elevated=activity==Activity.Fold;
            turntable.RotationDegrees=new Vector3(0,65,0);
            Select((int)activity);
        }
        else if(index==Resident.All.Length-1) GetTree().Quit();
        else Step(1);
    }
}
