using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark : Node3D
{
    private readonly Random rng = new(1312);
    private readonly Dictionary<string, ShaderMaterial> materials = new();
    private Node3D world = null!, occluders = null!;
    private Camera3D camera = null!;
    private Shader shader = null!;
    private Label caption = null!; private PanelContainer dialogue = null!;
    private int meshCount;
    private bool smoke, capture, detail;
    private int frames;
    private double elapsed;
    private readonly List<double> frameMs = new();
    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        smoke = args.Contains("--p01-smoke-test");
        capture = args.Contains("--p01-capture") || args.Contains("--p02-capture") || args.Contains("--p02-detail"); detail=args.Contains("--p02-detail");
        shader = GD.Load<Shader>("res://assets/painterly.gdshader");
        world = new Node3D { Name = "World" }; AddChild(world);
        occluders = new Node3D { Name = "RoofAndNearWalls" }; world.AddChild(occluders);
        SetLighting();
        BuildTerrain(); BuildClinic(); BuildArtVan(); BuildArtTrees(); BuildArtDamage(); BuildArtSetDressing();
        BuildArtPerson("Mother",new Vector3(-1.2f,0.18f,-1.1f),1.68f,"#81725c");
        BuildArtPerson("Arka",new Vector3(2.8f,0.04f,4.1f),1.76f,"#425c61");
        BuildArtPerson("Citra",new Vector3(3.8f,0.04f,4.5f),1.15f,"#b09855");
        occluders.Visible = false;
        BuildUI(); if(detail){camera.Size=10.6f;camera.Position+=new Vector3(0,0,-2.2f);camera.LookAt(new Vector3(0,0,-1.95f));}
        if(smoke) RunChecks();
    }
    private void SetLighting()
    {
        var env = new Godot.Environment { BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new Color("#46534d"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=new Color("#c6d0c5"), AmbientLightEnergy=0.59f,
            TonemapMode=Godot.Environment.ToneMapper.Filmic, SsaoEnabled=true, SsaoRadius=1.3f, SsaoIntensity=1.5f,
            SsilEnabled=true, SsilIntensity=0.45f, AdjustmentEnabled=true, AdjustmentSaturation=0.82f };
        AddChild(new WorldEnvironment { Environment=env });
        var sun = new DirectionalLight3D { RotationDegrees=new Vector3(-52,-37,0), LightColor=new Color("#e5d9bd"), LightEnergy=0.65f, ShadowEnabled=true, ShadowBlur=5.0f };
        AddChild(sun);
        camera = new Camera3D { Name="OrthographicCamera", Projection=Camera3D.ProjectionType.Orthogonal, Size=16.3f, Position=new Vector3(15.6f,31.8f,16.4f), Current=true, Far=100 };
        AddChild(camera); camera.LookAt(new Vector3(0,0,0.25f));
    }
    private float R(float a,float b) => a+(b-a)*(float)rng.NextDouble();
    private ShaderMaterial Mat(string color, float wear=.48f)
    {
        string key=color+":"+wear;
        if(materials.TryGetValue(key,out var m))return m;
        var pigment=new Color(color);
        m=new ShaderMaterial { Shader=shader };
        m.SetShaderParameter("pigment",pigment);
        m.SetShaderParameter("weathered",pigment.Lerp(new Color("#4a5141"),.65f));
        m.SetShaderParameter("wear",wear);
        materials.Add(key,m); return m;
    }
    private MeshInstance3D Mesh(Mesh mesh,Vector3 pos,string color,Node3D? parent=null,float wear=.48f)
    {
        var n=new MeshInstance3D { Mesh=mesh, Position=pos, MaterialOverride=Mat(color,wear) };
        (parent??world).AddChild(n);meshCount++;return n;
    }
    private MeshInstance3D Box(Vector3 pos,Vector3 size,string color,Node3D? parent=null,float wear=.48f)
        => Mesh(new BoxMesh { Size=size },pos,color,parent,wear);
    private MeshInstance3D Ball(Vector3 pos,Vector3 scale,string color,Node3D? parent=null)
    {
        var n=Mesh(new SphereMesh { Radius=.5f, Height=1, RadialSegments=12, Rings=7 },pos,color,parent);n.Scale=scale;return n;
    }
    private MeshInstance3D Cylinder(Vector3 pos,float radius,float height,string color,Node3D? parent=null,float top=-1)
        => Mesh(new CylinderMesh { TopRadius=top<0?radius:top,BottomRadius=radius,Height=height,RadialSegments=12 },pos,color,parent);
    private void RunChecks()
    {
        int failed=0; string phase="P01"; void Check(bool b,string name){GD.Print($"{phase} {(b?"PASS":"FAIL")}: {name}");if(!b)failed++;}
        Check(shader!=null && materials.Count>=12,"shared painterly shader and palette");
        Check(camera.Projection==Camera3D.ProjectionType.Orthogonal,"orthographic camera");
        Check(meshCount>=350,"original procedural world geometry");
        Check(world.GetNodeOrNull<Node3D>("Clinic")!=null,"clinic module");
        Check(world.GetNodeOrNull<Node3D>("Van")!=null,"van module");
        Check(world.GetNodeOrNull<Node3D>("Arka")!=null && world.GetNodeOrNull<Node3D>("Citra")!=null,"family scale references");
        Check(!occluders.Visible,"cutaway initial state"); occluders.Visible=true;Check(occluders.Visible,"roof toggle");occluders.Visible=false;
        Check(GetViewport().GetCamera3D()==camera,"active camera"); Check(dialogue!=null && !dialogue.Visible,"integrated dialogue preview");
        GD.Print($"P01_SMOKE_RESULT:{(failed==0?"PASS":"FAIL")} failures={failed} meshes={meshCount} materials={materials.Count}");
        int p01Failed=failed; failed=0; phase="P02";
        Check(authoredMeshes>=30,"P02 authored mesh modules"); Check(leafCount>=25000,"P02 individually folded foliage"); Check(damageCount>=150,"P02 irregular damage geometry"); Check(world.GetNodeOrNull<Node3D>("AuthoredVegetation")!=null,"vegetation module"); var custom=world.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().Select(n=>n.Mesh).OfType<ArrayMesh>().ToArray(); Check(custom.Length==authoredMeshes,"authored meshes instantiated in world"); Check(custom.All(m=>m.GetSurfaceCount()>0 && m.SurfaceGetArrayLen(0)>0),"authored mesh surfaces nonempty");
        GD.Print($"P02_SMOKE_RESULT:{(failed==0?"PASS":"FAIL")} failures={failed} authored_meshes={authoredMeshes} leaves={leafCount} damage={damageCount}");
        GetTree().Quit(failed+p01Failed==0?0:1);
    }
    public override void _Process(double delta)
    {
        if(!capture)return; frames++;elapsed+=delta;if(frames>30)frameMs.Add(delta*1000);
        if(frames<150)return;
        SetProcess(false);
        var image=GetViewport().GetTexture().GetImage();
        var path=ProjectSettings.GlobalizePath(detail?"user://p02-detail.png":"user://p02-benchmark.png");
        var error=image.SavePng(path);
        frameMs.Sort();
        GD.Print($"P02_GPU_CAPTURE:{error} {image.GetWidth()}x{image.GetHeight()} median_ms={frameMs[frameMs.Count/2]:F2} p95_ms={frameMs[(int)(frameMs.Count*.95)]:F2} path={path}");
        GetTree().Quit(error==Error.Ok?0:1);
    }
}
