using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool kampung;
    private CharacterBody3D walker = null!;
    private readonly List<Lot> lots = new();
    private sealed record Lot(string Id, Node3D Root, float W, float D, int Floors, string Roof, string Paint, int Style)
    {
        public readonly List<(Node3D slab, Node3D walls, Node3D near, Node3D fittings)> Levels = new();
        public Node3D Cap = null!;
        public bool Shop => Id is "Warung" or "Bengkel" or "TukangKayu" or "PosRonda" or "Mushola" or "TambalBan" or "Kios";
        public float Entry(int level)=>Id.StartsWith("ACT1-RB-")?RiverCatalogue.Modules.Single(p=>p.Id==Id).Entry:level==0&&Shop?W*.5f:W*(Style%3==1?.63f:.39f);
        public Vector2[] Plot=>new[]{Point(0,0,0),Point(W,0,0),Point(W,0,-D),Point(0,0,-D)}
            .Select(p=>new Vector2(p.X,p.Z)).ToArray();
        public bool Terrace => Roof=="dak";
        public Vector3 Point(float x,float y,float z)=>Root.ToGlobal(new(x,y,z));
    }
    private const float Rise=3, Run=4.2f, Start=1.35f;
    private void OpenKampung()
    {
        GetTree().SetMeta("visit",true);
        GetTree().ReloadCurrentScene();
    }
    private void Daylight()
    {
        var env=GetChildren().OfType<WorldEnvironment>().First().Environment;
        env.BackgroundColor=new Color("#c5d5e5");
        env.AmbientLightColor=new Color("#c4d8f2");
        env.AmbientLightEnergy=.32f;
        env.SsilIntensity=.83f;
        env.SsaoRadius=.52f;
        env.SsaoIntensity=1.42f;
        env.SsaoLightAffect=.09f;
        env.FogLightColor=new Color("#d6e2ec");
        env.VolumetricFogLength=61;
        env.VolumetricFogAlbedo=new Color("#e2eafb");
        var sun=GetChildren().OfType<DirectionalLight3D>().First();
        sun.RotationDegrees=new(-53,34,0);
        sun.ShadowEnabled=true;
        sun.LightEnergy=1.36f;
        sun.LightColor=SunTint;
        sun.LightVolumetricFogEnergy=1.35f;
        sun.DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel4Splits;
        GetViewport().ScreenSpaceAA=Viewport.ScreenSpaceAAEnum.Fxaa;
    }

    // Structural shadows must outlive the camera cutaway. Share the original
    // meshes so that windows, doorways and stair voids still admit sunlight.
    // House shell batches use lot axes. Preserve local grain under yaw and
    // world elevation for dampness. Keep movable props in their own frame.
    private static Vector3 MasonryOrigin(Lot lot, Node3D part)
    {
        var anchor=lot.Root.Position;
        return lot.Root.ToLocal(part.GlobalPosition)+new Vector3(
            .371f*anchor.X+.137f*anchor.Z,0,.271f*anchor.Z-.113f*anchor.X);
    }

    private void Shelter(Lot lot)
    {
        void Retain(Node3D group){
            foreach(var part in group.GetChildren().OfType<MeshInstance3D>()){
                if(part.MaterialOverride is ShaderMaterial mat && mat.Shader==shader &&
                    mat.GetShaderParameter("surface_id").AsInt32()==(int)FinishKind.Limewash)
                    part.SetInstanceShaderParameter("masonry_origin",MasonryOrigin(lot,part));
                if(part.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off)continue;
                part.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                lot.Root.AddChild(new MeshInstance3D{
                    Mesh=part.Mesh,Transform=lot.Root.GlobalTransform.AffineInverse()*part.GlobalTransform,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly
                });
            }
        }
        Retain(lot.Cap);
        // Sub-roofs are authored in rotated bay space. Keep them casting on cutaway.
        foreach(var child in lot.Cap.GetChildren())
            if(child is Node3D bay && child is not MeshInstance3D && child is not StaticBody3D)
                Retain(bay);
        foreach(var level in lot.Levels){
            Retain(level.slab);Retain(level.walls);Retain(level.near);
        }
        if(lot.Id is not ("Kulsum" or "Warung" or "Bengkel" or "Mushola"))return;
        var point=new Vector3(lot.W*.58f,2.59f,-lot.D*.49f);
        var bulb=new StandardMaterial3D{EmissionEnabled=true,Emission=new Color("#ffe1a4"),EmissionEnergyMultiplier=4};
        lot.Levels[0].fittings.AddChild(new MeshInstance3D{Name="Bulb",Position=point,Mesh=new SphereMesh{Radius=.085f,Height=.17f},
            MaterialOverride=bulb,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        Cylinder(point+Vector3.Up*.21f,.019f,.42f,"#443d32",lot.Levels[0].fittings);
        lot.Root.AddChild(new OmniLight3D{Name="Pendant",Position=point,LightColor=LampTint,
            LightEnergy=5.3f,OmniAttenuation=2,OmniRange=6.5f,ShadowEnabled=true,LightVolumetricFogEnergy=.22f});
    }

    private void StartKampung(string[] args)
    {
        kampung=true;
        InitializeEnvironmentOptions(args);
        mobileBudget=RenderingServer.GetCurrentRenderingMethod()=="mobile" || args.Contains("--mobile-budget");
        shader=GD.Load<Shader>("res://assets/settlement.gdshader");
        Daylight();
        GetTree().SetMeta("visit",false);
        Boundary();
        // The outline pass samples the Forward+ normal buffer, unavailable on GL.
        if(RenderingServer.GetCurrentRenderingMethod()=="forward_plus") Ink();
        Survey();
        foreach(var lot in lots) House(lot);
        Neighbourhood();
        PlaceUpperGroundRealism();
        Additions();
        foreach(var s in infill){
            var l=lots.Single(l=>l.Id==s.Id);
            Infill(l,l.Levels[0].near,s);
        }
        LivedIn();
        Courts();
        Gardens();
        Outfall();
        UtilitiesBelow();
        CollectionPoints();

        int.TryParse(args.FirstOrDefault(a=>a.StartsWith("--hours-per-minute="))?[19..],out int speed);
        hoursPerMinute=Math.Clamp(speed,0,60);
        sanitation=Scenario(elapsedDays,args.Contains("--wet"));
        RefreshSurface();

        Relays();
        foreach(var lot in lots)Shelter(lot);
        StreetLoss();
        AgeDistrict();
        RiverDistrict();
        BuildSkyField();
        Quality(args);
        Monsoon(args);
        Rain(args.Contains("--wet")?1f:args.Contains("--damp")?.45f:0);
        var guard=lots.Find(l=>l.Id=="PosRonda")!;
        Cylinder(new(.29f,1.98f,.66f),.021f,3.96f,"#786859",guard.Root);
        Hanging(guard.Root,new(.29f,3.92f,.66f),true);
        Explore(args);
        WaterCan(world,new(9.36f,0,-.77f),true);
        WaterCan(world,new(8.96f,0,-.68f),false);
        WaterCan(world,new(-3.2f,0,.09f),false);
    }

    // Surveyed by hand in metres. Frontage origin is the left jamb-side corner
    // as seen from the lane. Local -Z leads indoors. Neighbours can share a line
    // of party walls while their back rooms terminate at different depths.
    private void Survey()
    {
        void Site(string name,float x,float z,float yaw,float w,float d,int floors,string roof,string plaster,int variant){
            var root=Group(name,new(x,0,z));
            root.RotationDegrees=new(0,yaw,0);
            lots.Add(new(name,root,w,d,floors,roof,plaster,variant));
        }
        const string cream="#dbc69e", jade="#80aea0", indigo="#8198ab", peach="#cf906c",
            white="#dbd8c2", lime="#bcca8a", stone="#aa9f8f", pink="#c29492";
        Site("Kulsum",-7,-1.3f,0,6.5f,7.9f,2,"dak",jade,0);
        Site("Warung",-.5f,-1,0,5,7,1,"limas",cream,1);
        Site("Jahit",-12.3f,-.68f,0,5.3f,7.9f,2,"genteng",pink,2);
        Site("Serambi",-17.1f,-1.5f,0,4.8f,6.7f,1,"seng",lime,3);
        Site("Mangga",-24.05f,-3.4f,-12,5.65f,6.9f,2,"limas",white,4);
        // The prayer court widens on the inside of the bend.
        Site("Mushola",7,-3.45f,-6,8.1f,8.5f,1,"kubah",cream,5);
        Site("Pojok",15.1f,-2.52f,-6,4.75f,7,3,"dak",white,6);
        Site("Biru",19.83f,-2.02f,-6,5.2f,7.2f,1,"genteng",indigo,7);
        // Opposite fronts face the dogleg, not the road behind them.
        Site("Teras",4.2f,2.36f,180,4.85f,7.1f,2,"genteng",white,8);
        Site("Melati",-.65f,2.95f,180,5.8f,6.8f,1,"seng",peach,9);
        Site("Kost",-6.45f,2.18f,180,5.15f,7.8f,3,"limas",indigo,10);
        Site("Kebun",-13.8462f,1.3065f,193,5.6f,7.6f,2,"dak",lime,11);
        Site("TukangKayu",-19.81f,.68f,193,6.45f,5.75f,1,"seng",stone,12);
        Site("Anggrek",12.4f,1.44f,176,5.3f,6.94f,2,"genteng",peach,13);
        Site("Bengkel",12.88f,10.78f,1,6.65f,7.85f,1,"seng",jade,14);
        Site("KosTimur",19.54f,10.664f,1,5,7.9f,3,"genteng",pink,15);
        Site("PosRonda",6.95f,11.22f,0,3.85f,2.72f,1,"limas",cream,16);
        Site("DapurBarat",-19.12f,-17.35f,180,4.2f,6.28f,1,"seng",cream,31);
        // Back lane compresses into blind courts against the north boundary.
        Site("Utara",4.45f,-18.96f,180,4.8f,7.85f,2,"genteng",peach,17);
        Site("Paviliun",-.92f,-18.6f,184,6.68f,7.93f,1,"limas",white,18);
        Site("Pipa",-7.59f,-18.11f,184,4.89f,7.78f,2,"seng",stone,19);
        Site("Kenanga",-12.47f,-17.71f,184,6,7.63f,3,"dak",jade,20);
        Site("Belimbing",7.9f,-13.2f,-6,6.4f,7.6f,2,"limas",lime,21);
        Site("Atelier",14.36f,-12.53f,-6,5.2f,7.1f,1,"seng",stone,22);
        Site("Ujung",19.54f,-11.99f,-6,5.4f,8.2f,2,"genteng",cream,23);
        // Shophouses across the only through road.
        Site("TambalBan",-17.88f,15.04f,166,6.8f,7.8f,1,"seng",peach,24);
        Site("Apotek",-12.42f,16.75f,163,5.3f,7.5f,2,"dak",white,25);
        Site("Lurik",-5.52f,17.7f,174,6.15f,7,2,"limas",pink,26);
        Site("Pagar",2.6f,17.36f,180,6.44f,7.89f,1,"genteng",lime,27);
        Site("Tiga",8.6f,17.57f,180,6,7.78f,3,"seng",stone,28);
        Site("Jambu",15.6f,17.04f,180,7,8.24f,1,"limas",indigo,29);
        Site("Kios",24,17.14f,180,7.1f,7.59f,2,"genteng",cream,30);
    }

    private static void Solid(Node3D parent,Vector3 p,Vector3 size,float pitch=0)
    {
        var body=new StaticBody3D{Position=p,Rotation=new(pitch,0,0)};
        parent.AddChild(body);
        body.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=size}});
    }
    // Batch the trim and furniture by pigment, keeping separate cutaway groups.
    private sealed class Joinery
    {
        public readonly Sculpt Shape=new();
        public void Beam(Vector3 a,Vector3 b,float r,string color="#ffffff",int sides=6)
            =>Shape.Tube(new[]{a,b},new[]{r,r},new Color(color),sides,0);
        public void Plank(float x,float y,float z,float w,float h,float d,string color="#ffffff")
        {
            var c=new Color(color);
            Shape.HardFaces(true);
            var p=new Vector3(x-w/2,y-h/2,z-d/2);
            var u=Vector3.Right*w; var v=Vector3.Up*h; var t=Vector3.Back*d;
            void Pair(Vector3 a,Vector3 b,Vector3 offset){
                Shape.Quad(p,p+a,p+a+b,p+b,c);
                var q=p+offset;
                Shape.Quad(q,q+b,q+a+b,q+a,c);
            }
            Pair(u,v,t); Pair(v,t,u); Pair(t,u,v);
            Shape.HardFaces(false);
        }
    }
    private void Place(Joinery batch,string color,Node3D parent,float wear=.36f,FinishKind kind=FinishKind.Paint){
        if(batch.Shape.Triangles>0)Authored(batch.Shape,Vector3.Zero,color,parent,wear,kind);
    }
}
