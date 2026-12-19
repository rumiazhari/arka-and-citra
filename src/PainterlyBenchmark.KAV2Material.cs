using Godot;
using System;
using System.Linq;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Same scene and GI features as before; the three prevailing states mix
    // direct light and diffuse skylight differently. No extra reflection probe,
    // real-time interior light, new texture or per-frame allocation.
    private void KAV2Daylight(string[] args)
    {
        string? requested = args.FirstOrDefault(x=>x.StartsWith("--weather=",StringComparison.Ordinal));
        float cover = requested switch {
            "--weather=clear"=>.09f, "--weather=overcast"=>.90f, "--weather=humid"=>.42f,
            _=>Mathf.Lerp(.42f,.77f,streetRain)
        };
        float day=Mathf.SmoothStep(-.11f,.27f,Sun.GlobalBasis.Z.Y);
        var env=Atmosphere;
        env.AmbientLightSource=Godot.Environment.AmbientSource.Sky;
        env.ReflectedLightSource=Godot.Environment.ReflectionSource.Sky;
        env.AmbientLightSkyContribution=Mathf.Lerp(.22f,.53f,cover);
        // Neutral chalk stays warm under a canopy; cooler reflected sky still
        // separates silhouettes in narrow streets. Do not flatten night into day.
        var daylight=new Color("#c0cfe1").Lerp(new Color("#cdd7d6"),cover);
        env.AmbientLightColor=new Color("#8091ad").Lerp(daylight,day);
        env.AmbientLightEnergy=Mathf.Lerp(.19f,Mathf.Lerp(.62f,.78f,cover),day);
        env.TonemapExposure=Mathf.Lerp(.84f,.88f,day*cover);
        streetBounce=Mathf.Lerp(.11f,Mathf.Lerp(.73f,.93f,cover),day);
        env.FogDepthBegin=38;env.FogDepthEnd=92;
    }

    // Exercise actual SurfaceTool arrays; reading material names or counting
    // meshes cannot catch a write to the wrong UV component or missing grade.
    private static void KAV2CheckFinishChannels()
    {
        static ArrayMesh Make(float? grade, float runoff) {
            var s=new Sculpt{MasonryBaseY=grade,Runoff=runoff,Flex=_=>.125f};
            s.Tri(new(0,-3,0),new(0,-2,0),new(1,-3,0),Colors.White);
            return s.Finish();
        }
        foreach(var (grade,runoff) in new (float?,float)[]{(-3f,-.82f),(-3f,.9f),(null,0f)}){
            using var mesh=Make(grade,runoff);
            using var arrays=mesh.SurfaceGetArrays(0);
            var uv2=arrays[(int)Godot.Mesh.ArrayType.TexUV2].AsVector2Array();
            if(uv2.Length!=3 || uv2.Any(p=>Mathf.Abs(p.X-.125f)>.001f || Mathf.Abs(p.Y-runoff)>.001f))
                throw new InvalidOperationException("KAV2: UV2 wind/runoff channels did not survive mesh upload");
            if(grade.HasValue){
                var uv=arrays[(int)Godot.Mesh.ArrayType.TexUV].AsVector2Array();
                if(uv.Length!=3 || uv.Any(p=>Mathf.Abs(p.X-1)>.001f)
                    || Mathf.Abs(uv.Max(p=>p.Y)-1f)>.001f || Mathf.Abs(uv.Min(p=>p.Y))>.001f)
                    throw new InvalidOperationException("KAV2: wall height must be relative to parcel grade");
            }
        }
        GD.Print("KAV2_MATERIAL mesh_channels=3 ground_height=ok wind_uv=ok");
    }
}
