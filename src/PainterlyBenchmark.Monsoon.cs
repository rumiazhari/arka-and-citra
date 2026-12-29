using Godot;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private ShaderMaterial skyPaint=null!;
    private bool stillWeather;
    private void Monsoon(string[] args)
    {
        string Option(string name,string fallback)=>args.FirstOrDefault(a=>a.StartsWith(name+"="))?[(name.Length+1)..]??fallback;
        var (altitude,azimuth)=(args.Contains("--blackout")?"night":Option("--sun","day")) switch{
            "sunrise"=>(6f,88f),"sunset"=>(4f,-86f),"night"=>(-24f,-110f),"twilight"=>(-5f,-92f),_=>(53f,34f)};
        float cloud=Option("--weather","humid") switch{"clear"=>.09f,"overcast"=>.9f,_=>.42f};
        if(kota && !args.Any(a=>a.StartsWith("--weather=")))
            cloud=Mathf.Lerp(cloud,.77f,streetRain);
        stillWeather=args.Contains("--still");
        Sun.RotationDegrees=new(-altitude,azimuth,0);
        var height=Sun.GlobalBasis.Z.Y;
        float day=Mathf.SmoothStep(-.11f,.27f,height);
        float warmth=Mathf.SmoothStep(.01f,.46f,height);
        Sun.LightColor=new Color("#ff995d").Lerp(SunTint,warmth);
        Sun.LightEnergy=1.36f*Mathf.SmoothStep(-.01f,.32f,height)*Exp(-1.75f*(cloud-.42f));
        if(tier>=Tier.High&&!(kota&&tier<Tier.Ultra))Sun.LightAngularDistance=.53f+Max(0,cloud-.42f)*.55f;
        skyPaint=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/monsoon.gdshader")};
        skyPaint.SetShaderParameter("daylight",.065f+.935f*day);
        skyPaint.SetShaderParameter("cloud_cover",cloud);
        if(kota)skyPaint.SetShaderParameter("smog",Mathf.Lerp(.55f,.90f,Mathf.Clamp(cloud/.77f,0,1))*day);
        var env=Atmosphere;
        env.Sky=new Sky{SkyMaterial=skyPaint,ProcessMode=Sky.ProcessModeEnum.Realtime};
        env.BackgroundMode=Godot.Environment.BGMode.Sky;
        env.AmbientLightSource=Godot.Environment.AmbientSource.Color;
        env.AmbientLightColor=new Color("#8498c1").Lerp(new Color("#bfd3e4"),warmth);
        env.AmbientLightEnergy=(.174f+.146f*day)*(.86f+cloud*.34f);
        env.FogLightColor=new Color("#6b7088").Lerp(new Color("#d6e2ec"),day);
        env.FogDensity=.12f+.12f*cloud;
        // The sky already integrates haze along the ray. Limit the second depth-fog pass.
        env.FogSkyAffect=.12f;
        env.VolumetricFogSkyAffect=.25f;
        env.VolumetricFogDensity=.00072f+.0015f*cloud;
        GD.Print($"P10 altitude={altitude} azimuth={azimuth} cloud={cloud} energy={Sun.LightEnergy}");
    }
}
