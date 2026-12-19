using System;
using System.Collections.Generic;
using Godot;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private readonly record struct KaDrainRun(Vector3 A,Vector3 B);
    private readonly Dictionary<Vector2I,List<KaDrainRun>> kaBuiltDrainLips=new();
    private int kaDrainRunCount;
    private static Vector2I KaDrainBin(Vector2 p)=>new(Mathf.FloorToInt(p.X/12),Mathf.FloorToInt(p.Y/12));
    private void KaIndexBuiltDrainLip(Vector3 a,Vector3 b)
    {
        // These are the exact endpoints of a physically emitted gutter seam at
        // construction time, with surveyed joins, chosen side and real grade.
        // A road centreline offset alone lies on the wrong side of half the gangs.
        var pa=new Vector2(a.X,a.Z);var pb=new Vector2(b.X,b.Z);
        var lo=KaDrainBin(pa.Min(pb));var hi=KaDrainBin(pa.Max(pb));var line=new KaDrainRun(a,b);
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++){
            var k=new Vector2I(x,y);if(!kaBuiltDrainLips.TryGetValue(k,out var parts))kaBuiltDrainLips[k]=parts=new();
            parts.Add(line);
        }
        kaDrainRunCount++;
    }
    // Place a spout only when an already-built receiver exists inside reach.
    // Out includes its true interpolated mesh height (not flattened road height);
    // the caller still owns checking its own walls, plinth, doors and headroom.
    private bool KAV2TryFindDrainLip(Vector2 at,float maxDistance,out Vector3 lip)
    {
        lip=default;if(maxDistance<0||maxDistance>2f||!at.IsFinite())return false;
        float best=maxDistance*maxDistance;bool found=false;
        var extent=new Vector2(maxDistance,maxDistance);
        var lo=KaDrainBin(at-extent);var hi=KaDrainBin(at+extent);
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++){
            if(!kaBuiltDrainLips.TryGetValue(new(x,y),out var parts))continue;
            foreach(var seg in parts){
                var a=new Vector2(seg.A.X,seg.A.Z);var b=new Vector2(seg.B.X,seg.B.Z);
                var d=b-a;float d2=d.LengthSquared();if(d2<.000001f)continue;
                float t=Mathf.Clamp((at-a).Dot(d)/d2,0,1);
                float gap=(a+t*d).DistanceSquaredTo(at);if(gap>best)continue;
                best=gap;lip=seg.A.Lerp(seg.B,t);found=true;
            }
        }
        return found;
    }
    private void KAV2CheckAvailableLips()
    {
        // Sampling the actual built geometry catches missing border bins (negative
        // map coordinates matter) and stale coverage. A far-off point must fail.
        int tested=0,passed=0;var visited=new HashSet<KaDrainRun>();
        foreach(var runs in kaBuiltDrainLips.Values)foreach(var r in runs){
            if(!visited.Add(r))continue;
            foreach(float fraction in new[]{.12f,.54f,.93f}){
                var expected=r.A.Lerp(r.B,fraction);var xz=new Vector2(expected.X,expected.Z);tested++;
                if(KAV2TryFindDrainLip(xz,.002f,out var got) && got.DistanceTo(expected)<.0035f)passed++;
            }
        }
        bool outside=!KAV2TryFindDrainLip(new(-5000,-5000),.4f,out _);
        GD.Print($"KAV2_DRAIN_LIPS tested={passed}/{tested} real_runs={visited.Count} bins={kaBuiltDrainLips.Count} outside_rejected={outside}");
        GetTree().Quit(outside && kaDrainRunCount==visited.Count && visited.Count>=1356 && passed==tested?0:1);
    }
}
