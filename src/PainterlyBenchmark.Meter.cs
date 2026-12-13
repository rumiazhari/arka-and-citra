using Godot;
using System.Linq;
using System.Collections.Generic;
using RS=Godot.RenderingServer;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private string[] passes=[];
    private int passIndex, sampleCount;
    private ulong lastTick;
    private VoxelGI? volume;
    private ReflectionProbe? mirror;
    private readonly List<double> gpu=[], cpu=[], interval=[];
    private Godot.Environment Atmosphere=>GetChildren().OfType<WorldEnvironment>().First().Environment;
    private DirectionalLight3D Sun=>GetChildren().OfType<DirectionalLight3D>().First();

    private void StartMeter(string[] args){
        if(!args.Contains("--p05-meter")&&!args.Contains("--p05-matrix"))return;
        passes=args.Contains("--p05-matrix")?
            ["direct","ssil","unshadowed","ssr","probe","sdfgi","voxel"]:["play"];
        sampleCount=passes.Length==1?3600:360;
        RS.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(),true);
        shot=passes.Length==1?0:2;
        Compose();
    }

    private void SelectPass(string pass){
        if(pass=="play")return;
        Atmosphere.SsilEnabled=pass is "ssil" or "ssr" or "probe" or "unshadowed";
        Atmosphere.SsrEnabled=pass=="ssr";
        Atmosphere.SdfgiEnabled=pass=="sdfgi";
        Sun.ShadowEnabled=pass!="unshadowed";
        if(mirror!=null)mirror.Visible=false;
        if(pass=="probe"){
            mirror=new ReflectionProbe{Position=new(-3.75f,1.5f,-5.25f),Size=new(6.4f,2.9f,7.8f),BoxProjection=true,Interior=true};
            AddChild(mirror);
        }
        if(pass=="voxel"){
            Cutaway(walker.Position,true);
            volume=new VoxelGI{Position=new(-3.75f,3,-5.25f),Size=new(12,9,12)};
            AddChild(volume);
            var start=Time.GetTicksMsec();
            volume.Bake(world);
            GD.Print($"P05 bake_ms={Time.GetTicksMsec()-start} data={volume.Data!=null}");
            Cutaway(walker.Position);
        }
    }

    private static double Percent(List<double> data,float p){
        data.Sort();
        return data[(int)(p*(data.Count-1))];
    }
    private void MeterFrame(){
        var pass=passes[passIndex];
        frames++;
        if(frames==3)SelectPass(pass);
        var now=Time.GetTicksUsec();
        if(frames>120){
            var id=GetViewport().GetViewportRid();
            gpu.Add(RS.ViewportGetMeasuredRenderTimeGpu(id));
            cpu.Add(RS.ViewportGetMeasuredRenderTimeCpu(id)+RS.GetFrameSetupTimeCpu());
            interval.Add((now-lastTick)/1000.0);
        }
        lastTick=now;
        if(interval.Count<sampleCount)return;
        var mem=RS.GetRenderingInfo(RS.RenderingInfo.VideoMemUsed)/1048576.0;
        GD.Print($"P05 {pass} n={sampleCount} seconds={interval.Sum()/1000:F2} wall50={Percent(interval,.5f):F2} wall95={Percent(interval,.95f):F2} gpu50={Percent(gpu,.5f):F2} gpu95={Percent(gpu,.95f):F2} renderCPU50={Percent(cpu,.5f):F2} renderCPU95={Percent(cpu,.95f):F2} videoMiB={mem:F1}");
        using var image=GetViewport().GetTexture().GetImage();
        if(image.SaveJpg($"user://p05-{pass}.jpg",.94f)!=Error.Ok){GetTree().Quit(1);return;}
        gpu.Clear();cpu.Clear();interval.Clear();frames=0;
        if(++passIndex==passes.Length){shot=-1;GetTree().Quit();}
    }
}
