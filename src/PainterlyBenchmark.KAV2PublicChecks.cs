using System;
using System.Linq;
using System.Collections.Generic;
using Godot;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Standalone test: frames between visits release queued streaming meshes.
    // Do not append eight long-distance rebuilds to a synchronous district
    // smoke test; keeping all of those worlds pending in one frame grows RSS.
    private bool KAV2QueuePublicWalk(string[] args)
    {
        if(args.Contains("--cek-kav2-work-rig")){
            SetPhysicsProcess(false);SetProcess(false);Callable.From(KAV2CheckWorkRigs).CallDeferred();return true;
        }
        if(args.Contains("--cek-kav2-sections")){
            SetPhysicsProcess(false);SetProcess(false);Callable.From(KAV2RunSectionChecks).CallDeferred();return true;
        }
        if(args.Contains("--cek-kav2-bridge-work")){
            SetPhysicsProcess(false);SetProcess(false);Callable.From(KAV2RunBridgeWalk).CallDeferred();return true;
        }
        const string flag="--cek-kav2-public=";
        var arg=args.SingleOrDefault(a=>a.StartsWith(flag,StringComparison.Ordinal));
        if(arg==null)return false;
        SetPhysicsProcess(false);SetProcess(false);
        Callable.From(()=>KAV2RunPublicShard(arg[flag.Length..])).CallDeferred();
        return true;
    }
    private async void KAV2RunPublicShard(string spec)
    {
        try {
        var pair=spec.Split('/');
        if(pair.Length!=2 || !int.TryParse(pair[0],out var shard) || !int.TryParse(pair[1],out var n) ||
           n<6 || n>16 || shard<1 || shard>n)throw new ArgumentException("pakai --cek-kav2-public=1/8 ... 8/8");
        var courts=kav2Courts.Values.OrderBy(c=>c.Seed.P.Y).ThenBy(c=>c.Id).ToList();
        var ids=new List<int>();int points=0;
        LeaveHouse();
        void Walk(Vector2 to,int id,string where){
            if(!StrideKota(to-feet) || feet.DistanceTo(to)>.003f || Indoors)
                throw new InvalidOperationException($"KAV2 akses {id} {where} terhalang di {feet}→{to}");
        }
        foreach(var (c,i) in courts.Select((c,i)=>(c,i))){
            if(i%n!=shard-1)continue;
            // Spawn at the surveyed street point, then use actual player's
            // 7.5 cm body sweep into the apron, to each station and back out.
            feet=c.Seed.Toward;lastBlock=new(-500,-500);StreamKota();
            if(!CanWalk(feet) || c.Root==null)
                throw new InvalidOperationException($"KAV2 akses gang/panggung belum aktif {c.Id}");
            var middle=c.At(0,.33f);Walk(middle,c.Id,"gang-muka");
            foreach(var slot in kav2ActivitySlots.Where(t=>t.YardId==c.Id)){
                Walk(slot.P,c.Id,"stasiun");
                if(slot.Pose==ArkaAndCitra.Population.Activity.Sit && KADensityClear(slot.RenderP))
                    throw new InvalidOperationException($"KAV2 titik duduk tanpa pendukung {c.Id}");
                Walk(middle,c.Id,"balik-muka");points++;
            }
            Walk(c.Seed.Toward,c.Id,"balik-gang");ids.Add(c.Id);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        GD.Print($"KAV2WALK pecahan={shard}/{n} total={courts.Count} yard={string.Join(',',ids)} titik={points} pulang=ok");
        GetTree().Quit();
        } catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
