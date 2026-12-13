using Godot;
using System.Linq;
using System.Collections.Generic;
using RS=Godot.RenderingServer;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool recordVisit;
    private int visitTick;

    // Script the movement input only. The live controller, doorway collision,
    // camera and cutaway code run unchanged at 60 physics ticks per second.
    private Vector3 VisitInput(){
        visitTick++;
        if(visitTick>=31 && visitTick<143)return Vector3.Forward;
        if(visitTick>=340 && visitTick<452)return Vector3.Back;
        return Vector3.Zero;
    }

    private void RecordVisit(){
        if(visitTick==0||visitTick%3!=0)return;
        using var img=GetViewport().GetTexture().GetImage();
        int frame=visitTick/3;
        if(img.SaveJpg(ReviewFile($"visit-{frame:D3}.jpg"),.94f)!=Error.Ok){GetTree().Quit(1);return;}
        GD.Print($"P05 visit {frame} z={walker.Position.Z:F2} EV={stops:F3} roof={lots[0].Cap.Visible}");
        if(frame==180)GetTree().Quit(walker.Position.Z>0 && stops<.1f?0:1);
    }

    private OmniLight3D? taskLamp;
    private void LabPass(string pass){
        if(pass=="pair"){
            taskLamp=new OmniLight3D{Position=new(-5.6f,1.62f,-3.45f),LightEnergy=3.8f,
                OmniRange=4.3f,OmniAttenuation=2,LightSize=.11f,ShadowEnabled=true,
                LightColor=new Color("#e6f1ff")};
            AddChild(taskLamp);
        }
        if(pass=="single" && taskLamp!=null)taskLamp.Visible=false;
        if(pass=="blackout")lots[0].Root.GetNode<OmniLight3D>("Pendant").Visible=false;
        if(pass is "hard" or "soft"){
            shot=System.Array.IndexOf(views,"terrace");
            Compose();
            if(pass=="hard"){
                var deck=Group("ShadowGauge",new(-4,6.05f,-5));
                Box(new(0,.025f,0),new(3.4f,.05f,2.6f),"#a4a49f",deck);
                for(int i=0;i<3;i++){
                    float x=-.88f+i*.9f,h=.18f+i*.69f;
                    Cylinder(new(x,h/2,0),.045f,h,"#6b604e",deck);
                    Box(new(x,h,0),new(.64f,.03f,.16f),"#695648",deck);
                }
            }
            RS.DirectionalSoftShadowFilterSetQuality(pass=="hard"?RS.ShadowQuality.Hard:RS.ShadowQuality.SoftHigh);
            Sun.LightAngularDistance=pass=="hard"?0:.53f;
            camera.Size=4.4f;
            camera.Position=new Vector3(-4,6.3f,-5)+viewAxis*34;
            camera.LookAt(new(-4,6.3f,-5));
        }
        if(pass is "dry" or "damp" or "wet"){
            shot=System.Array.IndexOf(views,"road");
            Compose();
            Rain(pass=="wet"?1:pass=="damp"?.45f:0);
        }
    }

    private bool lab;
    private string[] passes=[];
    private int passIndex, sampleCount;
    private ulong lastTick;
    private VoxelGI? volume;
    private ReflectionProbe? mirror;
    private readonly List<double> gpu=[], cpu=[], interval=[];
    private Godot.Environment Atmosphere=>GetChildren().OfType<WorldEnvironment>().First().Environment;
    private DirectionalLight3D Sun=>GetChildren().OfType<DirectionalLight3D>().First();

    private void StartMeter(string[] args){
        recordVisit=args.Contains("--p05-visit");
        lab=args.Contains("--p05-lab");
        if(!lab&&!args.Contains("--p05-meter")&&!args.Contains("--p05-matrix"))return;
        passes=lab?["pair","single","blackout","hard","soft","dry","damp","wet"]:args.Contains("--p05-matrix")?
            ["direct","ssil","unshadowed","ssr","probe","sdfgi","voxel"]:["play"];
        sampleCount=lab?60:passes.Length==1?7200:360;
        RS.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(),true);
        shot=passes.Length==1?0:2;
        Compose();
    }

    private void SelectPass(string pass){
        if(lab){LabPass(pass);return;}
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
        if(image.SaveJpg(ReviewFile($"p05-{pass}.jpg"),.94f)!=Error.Ok){GetTree().Quit(1);return;}
        gpu.Clear();cpu.Clear();interval.Clear();frames=0;
        if(++passIndex==passes.Length){shot=-1;GetTree().Quit();}
    }
}
