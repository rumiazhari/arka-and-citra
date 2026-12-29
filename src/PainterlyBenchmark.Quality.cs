using Godot;
using System.Linq;
using RS=Godot.RenderingServer;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private enum Tier { Low, Medium, High, Ultra }
    private Tier tier=Tier.High;
    private bool configured;
    private bool mobileBudget;
    private void Rain(float amount){
        foreach(var m in materials.Values)if(m.Shader==shader)m.SetShaderParameter("rainfall",amount);
    }
    private void Quality(string[] args){
        var value=args.FirstOrDefault(s=>s.StartsWith("--quality="))?.Substring(10);
        if(System.Enum.TryParse<Tier>(value,true,out var requested)&&System.Enum.IsDefined(requested))tier=requested;
        if(mobileBudget && tier>Tier.Medium)tier=Tier.Medium;
        bool high=tier>=Tier.High, ultra=tier==Tier.Ultra;
        configured=true;
        var filter=ultra?RS.ShadowQuality.SoftUltra:high?RS.ShadowQuality.SoftHigh:RS.ShadowQuality.SoftMedium;
        RS.DirectionalSoftShadowFilterSetQuality(filter);
        RS.PositionalSoftShadowFilterSetQuality(filter);
        RS.DirectionalShadowAtlasSetSize(ultra?8192:high?4096:2048,false);
        GetViewport().PositionalShadowAtlasSize=high?4096:2048;
        Sun.LightAngularDistance=high?.53f:0;
        Sun.ShadowBlur=1;
        Sun.ShadowBias=.045f;
        Sun.ShadowNormalBias=.82f;
        Sun.DirectionalShadowBlendSplits=true;
        Sun.DirectionalShadowSplit1=.21f;
        Sun.DirectionalShadowSplit2=.43f;
        Sun.DirectionalShadowSplit3=.63f;
        Sun.DirectionalShadowMaxDistance=80;
        foreach(var lot in lots){
            var bulb=lot.Root.GetNodeOrNull<OmniLight3D>("Pendant");
            if(bulb==null)continue;
            bulb.LightSize=high?.075f:0;
            bulb.ShadowBias=.055f;
            bulb.ShadowNormalBias=.72f;
        }
        var env=Atmosphere;
        env.SsilEnabled=high;
        env.SsaoEnabled=!mobileBudget && tier!=Tier.Low;
        env.SsrEnabled=ultra;
        env.AdjustmentEnabled=false;
        env.TonemapMode=Godot.Environment.ToneMapper.Aces;
        env.TonemapExposure=.89f;
        env.GlowEnabled=false;
        env.VolumetricFogEnabled=high;
        env.VolumetricFogDensity=.00135f;
        env.VolumetricFogAnisotropy=.46f;
        env.VolumetricFogTemporalReprojectionEnabled=false;
        env.FogDepthBegin=34;
        env.FogDepthEnd=76;
        env.FogDensity=.17f;
        GetViewport().Msaa3D=ultra?Viewport.Msaa.Msaa4X:high?Viewport.Msaa.Msaa2X:Viewport.Msaa.Disabled;
        GD.Print($"P05 tier={tier}");
    }

    public override void _ExitTree(){
        if(firstPerson && DisplayServer.GetName()!="headless")Input.MouseMode=Input.MouseModeEnum.Visible;
        if(!configured)return;
        if(ringanTerpasang){GetViewport().SizeChanged-=Ketajaman;GetViewport().Scaling3DScale=1;GetViewport().Scaling3DMode=Viewport.Scaling3DModeEnum.Bilinear;}
        int Setting(string key)=>ProjectSettings.GetSetting("rendering/lights_and_shadows/"+key).AsInt32();
        RS.DirectionalShadowAtlasSetSize(Setting("directional_shadow/size"),false);
        RS.DirectionalSoftShadowFilterSetQuality((RS.ShadowQuality)Setting("directional_shadow/soft_shadow_filter_quality"));
        RS.PositionalSoftShadowFilterSetQuality((RS.ShadowQuality)Setting("positional_shadow/soft_shadow_filter_quality"));
        GetViewport().PositionalShadowAtlasSize=Setting("positional_shadow/atlas_size");
        GetViewport().Msaa3D=(Viewport.Msaa)ProjectSettings.GetSetting("rendering/anti_aliasing/quality/msaa_3d").AsInt32();
        GetViewport().ScreenSpaceAA=(Viewport.ScreenSpaceAAEnum)ProjectSettings.GetSetting("rendering/anti_aliasing/quality/screen_space_aa").AsInt32();
    }
}
