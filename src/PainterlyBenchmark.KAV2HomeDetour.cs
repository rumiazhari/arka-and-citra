using Godot;
using System;
using System.Collections.Generic;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Diagnostic replay only. Never moves the player while planning or chooses a new house.
    // Actual StrideKota must subsequently cover this path AND its reverse. No edits to scenery.
    private Vector2[] V2PlanHomeApproach(Vector2 street,Vector2 porch)
    {
        bool Clear(Vector2 a,Vector2 b){
            int n=Math.Max(1,Mathf.CeilToInt(a.DistanceTo(b)/.055f));
            for(int i=1;i<=n;i++)if(!CanWalk(a.Lerp(b,(float)i/n)))return false;
            return true;
        }
        if(Clear(street,porch))return [porch];
        if(!CanWalk(street) || !CanWalk(porch))throw new InvalidOperationException("street or assigned porch invalid at replay start");
        const float gap=.205f;
        var dirs=new[]{new Vector2I(1,0),new Vector2I(-1,0),new Vector2I(0,1),new Vector2I(0,-1),new Vector2I(1,1),new Vector2I(1,-1),new Vector2I(-1,1),new Vector2I(-1,-1)};
        var parents=new Dictionary<Vector2I,Vector2I>();var best=new Dictionary<Vector2I,float>{{Vector2I.Zero,0}};
        var q=new PriorityQueue<Vector2I,(float priority,int tied)>();int next=0;q.Enqueue(Vector2I.Zero,(0,0));
        float maxLength=Math.Min(48f,street.DistanceTo(porch)+30f);
        var ok=new Dictionary<Vector2I,bool>();
        Vector2 Position(Vector2I k)=>street+(Vector2)k*gap;
        while(q.TryDequeue(out var key,out var rank)){
            var here=Position(key);float d=best[key];
            if(rank.priority>d+here.DistanceTo(porch)+.001f)continue;
            if(here.DistanceTo(porch)<.5f && Clear(here,porch)){
                var path=new List<Vector2>{porch};
                for(var i=key;i!=Vector2I.Zero;i=parents[i])path.Add(Position(i));
                path.Reverse();return path.ToArray();
            }
            foreach(var dir in dirs){
                var nk=key+dir;var p=Position(nk);float leg=here.DistanceTo(p),len=d+leg;
                if(len+p.DistanceTo(porch)>maxLength || best.TryGetValue(nk,out var old) && old<=len+.00001f)continue;
                if(!ok.TryGetValue(nk,out var open))ok[nk]=open=CanWalk(p);
                if(!open || !Clear(here,p))continue;
                best[nk]=len;parents[nk]=key;q.Enqueue(nk,(len+p.DistanceTo(porch),++next));
            }
        }
        throw new InvalidOperationException($"no <= {maxLength:F1} m body-clear detour from original street to porch");
    }
}
