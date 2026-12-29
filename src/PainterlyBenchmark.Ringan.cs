using Godot;
using System;
using RS=Godot.RenderingServer;
namespace ArkaAndCitra;

// The city is far heavier than the single street these quality levels were
// first tuned on, so below Ultra it drops what costs much and shows little.
public partial class PainterlyBenchmark
{
    private bool ringanTerpasang;private Label? fpsLabel;
    private void RinganKota(){
        if(!kota||tier==Tier.Ultra)return;
        Sun.LightAngularDistance=0;                    // contact-hardening shadows
        Sun.DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel2Splits;
        Sun.DirectionalShadowSplit1=.3f;Sun.DirectionalShadowMaxDistance=60;
        RS.DirectionalShadowAtlasSetSize(tier==Tier.Low?2048:3072,true);
        GetViewport().PositionalShadowAtlasSize=2048;
        RS.EnvironmentSetSsaoQuality(tier==Tier.High?RS.EnvironmentSsaoQuality.Medium:RS.EnvironmentSsaoQuality.Low,true,.5f,2,40,110);
        GetViewport().Msaa3D=Viewport.Msaa.Disabled;
        GetViewport().ScreenSpaceAA=Viewport.ScreenSpaceAAEnum.Smaa;
        Ketajaman();
        if(!ringanTerpasang){ringanTerpasang=true;GetViewport().SizeChanged+=Ketajaman;}
    }
    // On screens larger than 1080p the world is drawn smaller and sharpened.
    private void Ketajaman(){
        var v=GetViewport();float lebar=v.GetVisibleRect().Size.X*v.GetScreenTransform().X.X;
        float skala=tier==Tier.Ultra?1:Math.Clamp(1920f/Math.Max(1,lebar),.6f,1);
        v.Scaling3DMode=skala<.999f?Viewport.Scaling3DModeEnum.Fsr:Viewport.Scaling3DModeEnum.Bilinear;v.Scaling3DScale=skala;
    }
    private void FpsTampil(){
        if(fpsLabel!=null){fpsLabel.QueueFree();fpsLabel=null;return;}
        var lapis=new CanvasLayer{Layer=50};fpsLabel=new Label{Position=new(16,70)};fpsLabel.AddThemeConstantOverride("outline_size",6);fpsLabel.AddThemeColorOverride("font_outline_color",Colors.Black);
        lapis.AddChild(fpsLabel);AddChild(lapis);
        var jam=new Timer{WaitTime=.4f,Autostart=true};var l=fpsLabel;jam.Timeout+=()=>l.Text=$"FPS {Engine.GetFramesPerSecond():0}   •   {GetViewport().GetVisibleRect().Size.X:0}x{GetViewport().GetVisibleRect().Size.Y:0}   •   mutu {tier}";fpsLabel.AddChild(jam);
    }
}
