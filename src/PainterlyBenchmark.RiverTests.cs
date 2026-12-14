using Godot;
using System.Linq;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    public Act1Survey District {get;}=Act1Survey.Load();
    private void CheckRiverSurvey(){
        var all=District.Plots;
        Expect(all.Length==60 && all.Take(32).Select(p=>p.Id).SequenceEqual(lots.Select(l=>l.Id)) &&
            all.Skip(32).Select(p=>p.Id).SequenceEqual(Enumerable.Range(1,28).Select(i=>$"ACT1-RB-{i:00}")),
            $"Act I stable plots {all.Length} capacity {all.Sum(p=>p.Capacity)}");
        Expect(lots.Select((l,i)=>l.Point(l.Entry(0),0,0).DistanceTo(all[i].Door)<.001f &&
            l.Plot.Zip(all[i].Footprint).All(v=>v.First.DistanceTo(v.Second)<.001f)).All(ok=>ok),
            "core anchors and original footprint transforms");
        Expect(all.SelectMany((p,i)=>all.Skip(i+1).Select(q=>(p,q))).All(t=>
            Geometry2D.IntersectPolygons(t.p.Footprint,t.q.Footprint).Count==0),"disjoint planned footprints");
        Expect(District.Banks.All(p=>p[2]-p[1] is >=10 and <=16) &&
            District.Banks.Last()[0]-District.Banks.First()[0]==176,"continuous 176 m river survey");
    }
}
