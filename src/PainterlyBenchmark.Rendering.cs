using Godot;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private enum FinishKind { Paint, Limewash, Brick, Concrete, Ceramic, Clay, Zinc, Asphalt, Wood, Glass, Fabric, Leaf, Iron, Pane, Paver, Soil, Water, Rubber }

    private void SetLighting()
    {
        var env = new Godot.Environment { BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new Color("#627577"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=new Color("#bfd3e4"), AmbientLightEnergy=0.69f,
            TonemapMode=Godot.Environment.ToneMapper.Filmic, SsaoEnabled=RenderingServer.GetCurrentRenderingMethod()=="forward_plus", SsaoRadius=0.92f, SsaoIntensity=1.24f,
            SsilEnabled=RenderingServer.GetCurrentRenderingMethod()=="forward_plus", SsilIntensity=0.45f, AdjustmentEnabled=true, AdjustmentSaturation=0.92f,
            AdjustmentContrast=1.055f, TonemapExposure=1.12f,
            FogEnabled=true, FogMode=Godot.Environment.FogModeEnum.Depth,
            FogDepthBegin=38, FogDepthEnd=51, FogDepthCurve=1.55f,
            FogDensity=.19f, FogLightColor=new Color("#8fa7a9"), FogLightEnergy=.68f };
        AddChild(new WorldEnvironment { Environment=env });
        var sun = new DirectionalLight3D { RotationDegrees=new Vector3(-52,-37,0), LightColor=new Color("#ffe4c1"), LightEnergy=0.58f, ShadowEnabled=true, ShadowBlur=3.0f, LightAngularDistance=4.2f };
        AddChild(sun);
        camera = new Camera3D { Name="OrthographicCamera", Projection=Camera3D.ProjectionType.Orthogonal, Size=16.3f, Position=new Vector3(15.2f,30.2f,17.9f), Current=true, Far=100 };
        AddChild(camera); camera.LookAt(new Vector3(0,0,0.25f));
    }

    // Existing environment calls supply palette keys. Unknown colors use matte paint.
    private readonly record struct Finish(float Scale, float Load, float Roughness, float Glaze = 0);

    private static Finish Surface(string color) => color.ToLowerInvariant() switch
    {
        "#777d5e" => new(.72f, .44f, .96f),
        "#565c59" => new(.87f, .38f, .71f),
        "#5b7174" or "#7c9695" => new(.83f, .18f, .32f, .8f),
        "#bcb19a" => new(1.3f, .32f, .57f, .16f),
        "#a6b296" or "#a2af83" or "#a2ad78" => new(.65f, .28f, .83f),
        "#c3a083" => new(1.8f, .12f, .82f),
        _ => new(1.15f, .39f, .91f)
    };

    private ShaderMaterial Mat(string color, float wear=.48f,FinishKind kind=FinishKind.Paint)
    {
        string key=$"{kind}:{color}:{wear}";
        if(materials.TryGetValue(key,out var m))return m;
        var pigment=new Color(color);
        if(kota)return materials[key]=KotaMaterial(pigment,wear,kind);
        if(kampung && kind==FinishKind.Pane){
            m=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/window.gdshader")};
            m.SetShaderParameter("pigment",pigment);
            m.SetShaderParameter("stock",GD.Load<Texture2D>("res://assets/surfaces/Glass.webp"));
            materials.Add(key,m);return m;
        }
        m=new ShaderMaterial { Shader=shader };
        m.SetShaderParameter("pigment",pigment);
        m.SetShaderParameter("wear",wear);
        if(kampung){
            m.SetShaderParameter("surface_id",(int)kind);
            m.SetShaderParameter("mobile_budget",mobileBudget);
            if(kind!=FinishKind.Paint)
                m.SetShaderParameter("stock",GD.Load<Texture2D>($"res://assets/surfaces/{kind}.webp"));
        }else{
            m.SetShaderParameter("weathered",pigment.Lerp(new Color("#394e50"),.53f));
            var finish = Surface(color);
            m.SetShaderParameter("brush_scale", finish.Scale);
            m.SetShaderParameter("load_amount", finish.Load);
            m.SetShaderParameter("roughness_value", finish.Roughness);
            m.SetShaderParameter("glaze", finish.Glaze);
        }
        materials.Add(key,m); return m;
    }
}
