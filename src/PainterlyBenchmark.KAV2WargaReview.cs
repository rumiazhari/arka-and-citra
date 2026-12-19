using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // A supplementary, candidate-only observer. No people are added, placed,
    // hidden, removed or reposed here. Standard KotaStep/StreetCrowd continue
    // running on real physics ticks, and KotaCamera owns the player's view.
    // This is not a deterministic A/B image and does not replace those views.
    private readonly (string title,int arrival,Vector2 mouth,Vector2 eye,Vector2 target,float height,int yard)[] v2LiveStops=[
        ("beras-utara",9,new(-359.13f,224f),new(-357.5304f,221.520f),new(-356.808f,216.976f),.81f,861),
        ("bilas-selatan",10,new(-377.78f,601f),new(-377.78f,601f),new(-378.661f,607.053f),1.06f,376)
    ];
    private int v2LiveIndex=-1,v2LivePhase;
    private bool v2LivePictures;
    private float v2LiveClock;
    private readonly Dictionary<int,Vector3> v2LiveLast=new();
    private void V2LiveSetup(int next)
    {
        var s=v2LiveStops[next];v2LiveIndex=next;v2LivePhase=0;v2LiveLast.Clear();
        SetFirstPerson(true);Arrive(s.arrival);
        void Go(Vector2 p){
            var start=feet;int n=Math.Max(1,Mathf.CeilToInt(start.DistanceTo(p)/.19f));
            for(int i=1;i<=n;i++){
                var dest=start.Lerp(p,(float)i/n);
                if(!StrideKota(dest-feet) || feet.DistanceTo(dest)>.003f || Indoors)throw new InvalidOperationException("KAV2 public bridge stance not physically reachable: "+s.title);
                if(BlockOf(feet)!=lastBlock || i==n)StreamKota();
            }
        }
        Go(s.mouth);Go(s.eye);
        if(!CanWalk(feet))throw new InvalidOperationException("KAV2 invalid crowd camera");
        walker.Position=WalkingPoint();
        KotaCamera();var axis=(GroundAt(s.target,s.height)-camera.GlobalPosition).Normalized();
        lookYaw=Mathf.Atan2(-axis.X,-axis.Z);lookPitch=Mathf.Asin(axis.Y);
        KotaCamera();guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;
        v2LiveClock=idleTime;
    }
    private void V2LiveStart(bool pictures){
        v2LivePictures=pictures;
        try{V2LiveSetup(0);}catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
    private void V2LiveReviewTick()
    {
        try{
            var s=v2LiveStops[v2LiveIndex];float time=idleTime-v2LiveClock;
            if(time<(v2LivePhase==0?.90f:2.40f))return;
            if(!firstPerson || feet.DistanceTo(s.eye)>.003f || Indoors)throw new InvalidOperationException("KAV2 live player moved during observation");
            var alive=Enumerable.Range(0,neighbours.Count).Where(i=>neighbours[i].Actor.Visible).ToArray();
            var inView=alive.Where(i=>camera.IsPositionInFrustum(neighbours[i].Actor.GlobalPosition+Vector3.Up*.9f)).ToArray();
            var moving=alive.Where(i=>!neighbours[i].Stationary && v2LiveLast.TryGetValue(i,out var prev) &&
                  prev.DistanceTo(neighbours[i].Actor.Position) is >.12f and <3.5f).ToArray();
            var yard=alive.Where(i=>neighbours[i].Station?.YardId==s.yard).ToArray();
            if(alive.Length==0 || (v2LivePhase==1 && moving.Length==0))
                throw new InvalidOperationException("KAV2 ordinary nearby crowd didn't move: "+s.title);
            string file=$"warga-{s.title}-{v2LivePhase+1}.png";
            if(v2LivePictures){
                using var im=GetViewport().GetTexture().GetImage();
                if(im.SavePng(ReviewFile(file))!=Error.Ok)throw new InvalidOperationException(file);
            }
            GD.Print("KAV2_WARGA_FRAME "+JsonSerializer.Serialize(new{place=s.title,phase=v2LivePhase+1,t=time,
                live=alive.Length,frustum_only=inView.Length,local_moved=moving.Length,
                moving_in_frustum=moving.Intersect(inView).Count(),natural_yard_workers=yard.Length,
                eye=new[]{camera.GlobalPosition.X,camera.GlobalPosition.Y,camera.GlobalPosition.Z},file}));
            v2LiveLast.Clear();foreach(int i in alive)v2LiveLast[i]=neighbours[i].Actor.Position;
            if(++v2LivePhase<2)return;
            if(v2LiveIndex+1<v2LiveStops.Length){V2LiveSetup(v2LiveIndex+1);return;}
            GD.Print("KAV2_WARGA stops=2 phases=4 normal_physics=on");GetTree().Quit();
        }catch(Exception ex){GD.PushError(ex.ToString());v2LiveIndex=-1;GetTree().Quit(1);}
    }
}
