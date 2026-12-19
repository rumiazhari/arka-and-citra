using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Opt-in audit. One spawn per run; every subsequent transition uses the
    // same swept character body, streamed geometry and E action as manual play.
    private sealed record V2Pose(string Name,Vector2 Target,float TargetHeight);
    private IEnumerator<V2Pose>? v2Route;
    private V2Pose? v2Pose;
    private int v2Wait;
    private bool v2Pictures;
    private void V2ProofStart(bool pictures,bool pockets=false)
    {
        v2Pictures=pictures;v2Route=(pockets?V2PocketWalk():V2ProofWalk()).GetEnumerator();
        if(!pictures) V2ProofTick();
    }
    private IEnumerable<V2Pose> V2ProofWalk()
    {
        LeaveHouse();
        feet=KALinksWalk[0]; lastBlock=new(-500,-500); StreamKota();
        SetFirstPerson(true);
        guide.Visible=false; if(cameraHelp!=null)cameraHelp.Visible=false;
        int steps=0,waypoints=0,closed=0,entries=0,exits=0,stops=0;float distance=0;
        void Require(bool ok,string why){if(!ok)throw new InvalidOperationException($"KAV2 {why} at {feet}");}
        void Go(Vector2 to)
        {
            var start=feet;int n=Math.Max(1,Mathf.CeilToInt(start.DistanceTo(to)/.19f));
            for(int i=1;i<=n;i++){
                var dest=start.Lerp(to,(float)i/n);
                Require(StrideKota(dest-feet) && feet.DistanceTo(dest)<.003f,"sweep");
                if(BlockOf(feet)!=lastBlock || i==n)StreamKota();
                steps++;
            }
            distance+=start.DistanceTo(to);
        }
        void Toggle(){
            using var key=new InputEventKey{Keycode=Key.E,Pressed=true};
            KotaInput(key);
        }
        IEnumerable<V2Pose> Door(int id,string? frame)
        {
            var h=parcels.Single(p=>p.Key==id);
            var outside=feet;
            // A closed shell must stop a real forward sweep. StrideKota can
            // legitimately return true after a partial step, so verify position.
            Require(!h.Open && !Indoors && CanWalk(feet),"closed start");
            var inside=h.Door-h.Out*.40f;
            StrideKota(inside-feet);
            Require(!Indoors && (feet-h.Door).Dot(h.Out)>.23f && feet.DistanceTo(inside)>.5f,"closed door passed");
            closed++;Go(outside);Toggle();
            Require(h.Open && visitPlan?.Home==h,"wrong E destination");Go(inside);
            Require(Indoors && CanWalk(feet),"entry");entries++;
            if(frame!=null){
                stops++;yield return new(frame,feet-h.Out*3.2f,1.06f);
            }
            Go(outside);Toggle();Require(!h.Open && !Indoors && visitPlan==null,"exit reset");exits++;
        }
        foreach(var pose in Door(915266,"rumah-dari-ambang"))yield return pose;
        for(int i=1;i<KALinksWalk.Length;i++){
            Go(KALinksWalk[i]);waypoints++;
            V2Pose? shot=i switch {
                2=>new("kelokan-gang",KALinksWalk[3],1.35f),
                8=>new("lapak-reparasi",new(-109.714f,503.517f),1.1f),
                12=>new("fasad-dari-gang",new(-106.439f,492.036f),2.05f),
                16=>new("gang-ke-pasar",KALinksWalk[17],1.38f),
                20=>new("ambang-pasar",parcels.Single(p=>p.Key==604423).Door,1.48f),
                _=>null};
            if(shot!=null){stops++;yield return shot;}
        }
        foreach(var pose in Door(604423,"pasar-dari-ambang"))yield return pose;
        for(int i=KALinksWalk.Length-2;i>=0;i--){Go(KALinksWalk[i]);waypoints++;}
        foreach(var pose in Door(915266,null))yield return pose;
        Require(feet.DistanceTo(KALinksWalk[0])<.003f,"not home");
        GD.Print("KAV2_ROUTE "+JsonSerializer.Serialize(new{spawns=1,stops,waypoints,steps,distance,
            closed_contacts=closed,entries,exits,returned=true}));
    }
    private void V2ProofTick()
    {
        try {
            while(v2Route!=null){
                if(v2Pose!=null && v2Pictures){
                    if(++v2Wait<3)return;
                    using var im=GetViewport().GetTexture().GetImage();
                    var file="kav2-"+v2Pose.Name+".png";
                    if(im.SavePng(ReviewFile(file))!=Error.Ok)throw new InvalidOperationException(file);
                }
                if(!v2Route.MoveNext()){
                    v2Route.Dispose();v2Route=null;GetTree().Quit();return;
                }
                v2Pose=v2Route.Current;v2Wait=0;
                walker.Position=WalkingPoint();KotaCamera();camera.Fov=68;
                var target=GroundAt(v2Pose.Target,v2Pose.TargetHeight);
                camera.LookAt(target);
                var p=camera.Position;var forward=-camera.Basis.Z;
                GD.Print("KAV2_POSE "+JsonSerializer.Serialize(new{view=v2Pose.Name,
                    x=p.X,y=p.Y,z=p.Z,eye=p.Y-walker.Position.Y,fx=forward.X,fy=forward.Y,fz=forward.Z,fov=camera.Fov}));
                guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;
                if(v2Pictures)return;
            }
        } catch(Exception e){
            v2Route?.Dispose();v2Route=null;GD.PushError(e.ToString());GetTree().Quit(1);
        }
    }
}
