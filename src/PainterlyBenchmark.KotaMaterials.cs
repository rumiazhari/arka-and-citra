using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private sealed record InkSurface(Texture2D Paint,Texture2D Relief,float Width,float Depth,float Metal);
    private readonly Dictionary<FinishKind,InkSurface> inkSurfaces=new();
    private float streetRain,streetBounce;
    private bool measuredRelief;

    private void PrepareKotaMaterials(string[] args){
        vfxOn=!args.Contains("--vfx=off") && DisplayServer.GetName()!="headless";
        measuredRelief=args.Contains("--relief-terukur");
        mobileBudget=RenderingServer.GetCurrentRenderingMethod()=="mobile" || args.Contains("--mobile-budget");
        if(args.Contains("--cek-kelurahan"))KAV2CheckFinishChannels();
        shader=kaliInk=GD.Load<Shader>("res://assets/kali-ink.gdshader");
        streetRain=args.Contains("--wet")?1f:args.Contains("--damp")?.45f:0;
        using var source=typeof(PainterlyBenchmark).Assembly.GetManifestResourceStream("KaliInk")!;
        var specs=JsonSerializer.Deserialize<Dictionary<string,float[]>>(source)!;
        foreach(var (name,values) in specs){
            Texture2D LoadChannel(string suffix){
                var tex=GD.Load<Texture2D>($"res://assets/kali-ink/{name}-{suffix}.webp");
                return tex??throw new InvalidOperationException($"Missing {name} {suffix}");
            }
            var paint=LoadChannel("paint");var relief=LoadChannel("relief");
            if(paint.GetSize()!=relief.GetSize() || values[0]<=0 || values[1]<=0)
                throw new InvalidOperationException($"Invalid map pair for {name}");
            inkSurfaces.Add(Enum.Parse<FinishKind>(name),new(paint,relief,values[0],values[1]*.001f,values[3]));
        }
        inkSurfaces[FinishKind.Pane]=inkSurfaces[FinishKind.Glass];
        foreach(var kind in Enum.GetValues<FinishKind>())
            if(!inkSurfaces.ContainsKey(kind))throw new InvalidOperationException($"No ink material for {kind}");
        var outline=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/kali-contours.gdshader"),RenderPriority=90};
        camera.AddChild(new MeshInstance3D{
            Mesh=new QuadMesh{Size=new Vector2(2,2)},MaterialOverride=outline,ExtraCullMargin=150,Layers=VfxOverlay,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    private static bool HasParallax(FinishKind k)=>k is FinishKind.Asphalt or FinishKind.Paver
        or FinishKind.Brick or FinishKind.Limewash or FinishKind.Concrete or FinishKind.Clay or FinishKind.Zinc;

    private ShaderMaterial KotaMaterial(Color pigment,float wear,FinishKind kind,bool indoor=false){
        var maps=inkSurfaces[kind];
        var mat=new ShaderMaterial{Shader=shader};
        mat.SetShaderParameter("vfx",vfxOn);
        mat.SetShaderParameter("vfx_motion",vfxOn && !stillWeather && tier!=Tier.Low && !mobileBudget);
        mat.SetShaderParameter("surface_id",(int)kind);
        mat.SetShaderParameter("pigment",pigment);
        mat.SetShaderParameter("wear",wear);
        mat.SetShaderParameter("indoor_finish",indoor);
        if(kind==FinishKind.Water){
            mat.SetShaderParameter("ka_bridges",new Vector2(KAFirstBridge,KASecondBridge));
            mat.SetShaderParameter("ka_canal",new Vector3(KABridgeDeckWidth*.5f,
                Mathf.SmoothStep(-.11f,.27f,Sun.GlobalBasis.Z.Y), stillWeather ? 0f : 1f));
        }
        mat.SetShaderParameter("rainfall",indoor?0f:streetRain);
        mat.SetShaderParameter("bounce_energy",streetBounce);
        // The hand-hatched wood plate is drawn at plank scale. Outdoors one
        // repeat spans a single 60 cm board, not a whole door leaf.
        mat.SetShaderParameter("tile_metres",kind==FinishKind.Wood && !indoor?maps.Width*.43f:maps.Width);
        mat.SetShaderParameter("relief_metres",maps.Depth);
        mat.SetShaderParameter("metal",maps.Metal);
        mat.SetShaderParameter("paint_map",maps.Paint);
        mat.SetShaderParameter("relief_map",maps.Relief);
        mat.SetShaderParameter("compact_relief",mobileBudget || tier==Tier.Low);
        mat.SetShaderParameter("parallax",HasParallax(kind));
        mat.SetShaderParameter("measured_relief",measuredRelief);
        if(!indoor)bahanLuar.Add(mat);
        return mat;
    }
    private readonly List<ShaderMaterial> bahanLuar=new();private Shader? kaliInk,kaliDikunjungi;
    // Tells the street materials which building is being visited.
    private void LuruskanTetangga(HousePlan? plan){
        kaliDikunjungi??=new Shader{Code=kaliInk!.Code.Replace("shader_type spatial;","shader_type spatial;\n#define RUMAH_BUKA")};
        foreach(var m in bahanLuar){
            m.Shader=plan==null?kaliInk:kaliDikunjungi;
            m.SetShaderParameter("rumah_n",plan==null?0:Math.Min(12,plan.Home.V.Length));
            if(plan==null)continue;
            m.SetShaderParameter("rumah_y",new Vector4(plan.Base,plan.Base+plan.Rise*plan.Home.Floors,0,0));
            m.SetShaderParameter("rumah_v",Enumerable.Range(0,12).Select(i=>plan.Home.V[Math.Min(i,plan.Home.V.Length-1)]).ToArray());
        }
    }
}
