using Godot;
using System;
using System.Diagnostics;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Width measured at the same 35 cm exterior probe as the former exhaustive
    // scan. Preserve the start-endpoint predicate, strict inequalities and
    // DefaultIfEmpty semantics; new bins only remove impossible candidates.
    private float KAV2RoadWidthAt(Vector2 probe)
    {
        float found=float.NegativeInfinity;
        foreach(var (a,b,width) in KAV2StreetEdges(probe)){
            if(width<=found || a.DistanceSquaredTo(probe)>=144f)continue;
            if(Geometry2D.GetClosestPointToSegment(probe,a,b).DistanceTo(probe)<width*.5f)found=width;
        }
        return float.IsNegativeInfinity(found)?1f:found;
    }

    // Explicit opt-in census: a normal play session never builds the oracle
    // or times the controls. Compare the actual old LINQ selector on every
    // original front door plus adversarial points near block boundaries.
    private void KAV2CheckRoadWidths()
    {
        var probes=parcels.Select(h=>h.Door+h.Out*.35f).ToList();
        foreach(var (a,b,width) in paths.Where((p,i)=>i%97==0)){
            Vector2 u=(b-a).Normalized(),n=u.Orthogonal(),mid=(a+b)*.5f;
            probes.Add(mid+n*(width*.5f-.001f));
            probes.Add(mid+n*(width*.5f+.001f));
            probes.Add(b+u*(width*.5f-.001f));
        }
        float Exhaust(Vector2 probe)=>paths.Where(p=>p.a.DistanceSquaredTo(probe)<144 &&
            Geometry2D.GetClosestPointToSegment(probe,p.a,p.b).DistanceTo(probe)<p.width*.5f)
            .Select(p=>p.width).DefaultIfEmpty(1).Max();
        float[] expected=new float[probes.Count],results=new float[probes.Count];
        var cost=new Stopwatch();
        // Exercise both methods before measuring either.
        _=KAV2RoadWidthAt(probes[0]);_=Exhaust(probes[0]);
        cost.Start();for(int i=0;i<probes.Count;i++)expected[i]=Exhaust(probes[i]);
        double before=cost.Elapsed.TotalMilliseconds;cost.Restart();
        for(int i=0;i<probes.Count;i++)results[i]=KAV2RoadWidthAt(probes[i]);
        double after=cost.Elapsed.TotalMilliseconds;cost.Stop();long inspected=0;
        for(int i=0;i<probes.Count;i++){
            if(expected[i]!=results[i])throw new InvalidOperationException(
                $"KAV2 lebar jalan beda pada titik {i} {probes[i]} {results[i]} != {expected[i]}");
            inspected+=KAV2StreetEdges(probes[i]).Count;
        }
        long full=(long)paths.Count*probes.Count;
        if(inspected==0 || inspected>full/5 || after<=0)throw new InvalidOperationException("KAV2 indeks jalan tidak lokal");
        GD.Print(FormattableString.Invariant($"KAV2_JALAN persil={parcels.Count} sampel={probes.Count} sama={probes.Count} calon={inspected} penuh={full} lama_ms={before:F1} lokal_ms={after:F1}"));
    }
}
