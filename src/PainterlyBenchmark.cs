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
    private int meshCount;
    private bool smoke, capture, detail; private string captureName = "";
    private int frames;
    private double elapsed;
    private readonly List<double> frameMs = new();
    // What players receive opens the game itself, whichever file they click. The
    // old clinic bench stays for developers. --rilis plays the shipped build here.
    private static bool Rilis => OS.HasFeature("template") || OS.GetCmdlineUserArgs().Contains("--rilis");
    private static string[] Argumen()
    {
        var a = OS.GetCmdlineUserArgs();
        return Rilis && a.All(x => x == "--rilis" || x.StartsWith("--quality=")) ? ["--episode1", "--quality=low", ..a] : a;
    }
    public override void _Ready()
    {
        var args = Argumen();
        smoke = args.Contains("--p01-smoke-test");
        capture = args.Contains("--p01-capture") || args.Contains("--p02-capture") || args.Contains("--p02-detail"); detail=args.Contains("--p02-detail");
        captureName = args.FirstOrDefault(a => a.StartsWith("--integrated-capture="))?.Substring("--integrated-capture=".Length) ?? "";
        if(captureName is "overview" or "detail" or "dialogue" or "roof"){capture=true;detail=captureName=="detail";} else captureName="";
        shader = GD.Load<Shader>("res://assets/painterly.gdshader");
        world = new Node3D { Name = "World" }; AddChild(world);
        occluders = new Node3D { Name = "RoofAndNearWalls" }; world.AddChild(occluders);
        SetLighting();
        if (GetTree().GetMeta("visit",args.Contains("--kelurahan") || args.Contains("--kampung") || args.Any(a=>a.EndsWith("-episode1") || a=="--episode1")).AsBool() && !args.Contains("--kampung-lama") && !args.Any(a=>a.EndsWith("-review") || a.StartsWith("--p03") || a.StartsWith("--p05"))){StartKelurahan(args);return;}
        if (GetTree().GetMeta("visit",args.Any(a=>a.StartsWith("--p03")||a.StartsWith("--p05")) || args.Contains("--kampung")).AsBool()) { StartKampung(args); return; }
        BuildTerrain(); BuildClinic(); BuildArtVan(); BuildArtTrees(); BuildArtDamage(); BuildArtSetDressing();
        BuildArtPerson("Mother",new Vector3(-1.2f,0.18f,-1.1f),1.68f,"#81725c");
        BuildArtPerson("Arka",new Vector3(2.8f,0.04f,4.1f),1.76f,"#425c61");
        BuildArtPerson("Citra",new Vector3(3.8f,0.04f,4.5f),1.15f,"#b09855");
        occluders.Visible = false;
        BuildUI();
        if (args.Contains("--kulsum-clinic"))
        {
            var previous=world.GetNode<Node3D>("Mother");
            previous.Hide();
            var study=Population.Figure.KulsumStudy();
            world.AddChild(study);
            study.Position=previous.Position;
            study.RotationDegrees=new Vector3(0,25,0);
            captureName="kulsum-clinic";
            capture=true;
        }
        if(captureName=="dialogue"){dialogue.Visible=true;Layout();UpdateFraming(2);}
        if(captureName=="roof")occluders.Visible=true;
        if(smoke) RunChecks();
    }
    private float R(float a,float b) => a+(b-a)*(float)rng.NextDouble();
    private MeshInstance3D Mesh(Mesh mesh,Vector3 pos,string color,Node3D? parent=null,float wear=.48f,FinishKind kind=FinishKind.Paint,bool titip=false)
    {
        var n=new MeshInstance3D { Mesh=mesh, Position=pos, MaterialOverride=Mat(color,wear,kind) };
        if(kind==FinishKind.Pane)n.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        (parent??world).AddChild(n);meshCount++;if(titip)mesh.Dispose();return n;
    }
    // A managed wrapper keeps its mesh alive, also in video memory, until the
    // garbage collector finds it. The city streams thousands of meshes a minute,
    // so the node must be the only owner: freeing the node then frees the mesh.
    internal static MeshInstance3D Titip(MeshInstance3D m,Mesh mesh){m.Mesh=mesh;mesh.Dispose();return m;}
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
        Check(authoredMeshes>=30,"P02 authored mesh modules"); Check(leafCount>=25000,"P02 individually folded foliage"); Check(damageCount>=150,"P02 irregular damage geometry"); Check(world.GetNodeOrNull<Node3D>("AuthoredVegetation")!=null,"vegetation module"); var custom=world.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().Where(n=>n.GetParent() is not Skeleton3D and not BoneAttachment3D).Select(n=>n.Mesh).OfType<ArrayMesh>().ToArray(); Check(custom.Length==authoredMeshes,"authored meshes instantiated in world"); Check(custom.All(m=>m.GetSurfaceCount()>0 && m.SurfaceGetArrayLen(0)>0),"authored mesh surfaces nonempty");
        GD.Print($"P02_SMOKE_RESULT:{(failed==0?"PASS":"FAIL")} failures={failed} authored_meshes={authoredMeshes} leaves={leafCount} damage={damageCount}");
        int p02Failed = failed;
        phase = "P02B";
        failed = 0;
        Check(portraits.GetWidth() == 3 * portraits.GetHeight(), "three square portrait regions");
        Check(Surface("#5b7174").Roughness < Surface("#777d5e").Roughness, "glass and ground finishes");
        var start = camera.Position;
        using var toggle = new InputEventKey { Keycode = Key.D, Pressed = true };
        _UnhandledInput(toggle);
        UpdateFraming(2);
        Check(dialogue!.Visible && !hints.Visible && camera.Position.DistanceTo(start) > 1, "conversation framing");
        _UnhandledInput(toggle);
        UpdateFraming(2);
        Check(!dialogue.Visible && camera.Position.IsEqualApprox(start), "exploration framing restored");
        GD.Print($"P02B_SMOKE_RESULT:{(failed==0?"PASS":"FAIL")} failures={failed}");
                int p02bFailed=failed; failed=0; phase="ARTINT";
        var terrain=world.GetNodeOrNull<MeshInstance3D>("TerrainSurface");
        Check(terrain?.Mesh is ArrayMesh,"explicit sculpted terrain, not road slab");
        if(terrain!=null){
            var footprint=TerrainFootprint(terrain);
            var half=edge.GetShaderParameter("half_extent").AsVector2();
            Check(footprint.Size.IsEqualApprox(new Vector2(38,38)),"terrain footprint 38 x 38 m");
            Check(half.IsEqualApprox(footprint.Size/2) && groundCenter.IsEqualApprox(footprint.GetCenter()),"shader bounds match actual terrain");
            Check(TerrainMargin(new Vector2(0,-1.8f))>3.2f && TerrainMargin(new Vector2(-2.6f,4.65f))>3.2f,"clinic and van outside fade band");
            Check(TerrainMargin(new Vector2(0,20))<0 && TerrainMargin(new Vector2(18,0))<3.2f,"outside and boundary fade preserved");
            var probe = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(2,1,4) }, Position = new Vector3(5,0,7), RotationDegrees = new Vector3(0,90,0) };
            world.AddChild(probe);
            var transformed=TerrainFootprint(probe);
            Check(transformed.Size.IsEqualApprox(new Vector2(4,2)) && transformed.GetCenter().IsEqualApprox(new Vector2(5,7)),"transformed bounds rotation and offset");
            probe.QueueFree();
        }
        GD.Print($"ARTINT_SMOKE_RESULT:{(failed==0?"PASS":"FAIL")} failures={failed}");
        GetTree().Quit(failed+p01Failed+p02Failed+p02bFailed==0?0:1);
    }
    public override void _Process(double delta)
    {
        if(kota){Breeze((float)delta);KotaCapture();return;}
        if (kampung) { Breeze((float)delta); KampungFrame(); return; }
        UpdateFraming((float)delta);
        if(!capture)return; frames++;elapsed+=delta;if(frames>30)frameMs.Add(delta*1000);
        if(captureName=="kulsum-clinic")
        {
            if(frames<8)return;
            using var still=GetViewport().GetTexture().GetImage();
            GetTree().Quit(still.SavePng("user://kulsum-clinic.png")==Error.Ok?0:1);
            SetProcess(false);
            return;
        }
        if(frames<150)return;
        SetProcess(false);
        var image=GetViewport().GetTexture().GetImage();
        var path=ProjectSettings.GlobalizePath(captureName!=""?$"user://integrated-{captureName}.png":detail?"user://p02-detail.png":"user://p02-benchmark.png");
        var error=image.SavePng(path);
        frameMs.Sort();
        GD.Print($"P02_GPU_CAPTURE:{error} {image.GetWidth()}x{image.GetHeight()} median_ms={frameMs[frameMs.Count/2]:F2} p95_ms={frameMs[(int)(frameMs.Count*.95)]:F2} path={path}");
        GetTree().Quit(error==Error.Ok?0:1);
    }
}
