using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private Sanitation sanitation=null!;
    private Sanitation DistrictWater()
    {
        var sites=bridges.Select((b,i)=>{
            var l=b.lot;
            var (high,low)=drains[2*i];
            var care=l.Id is "Pipa" or "Ujung" or "Biru"?Service.Abandoned:
                l.Id is "Apotek" or "Mushola" or "Kulsum" or "Pagar"?Service.Maintained:Service.Neglected;
            return new Frontage(l.Id,care,l.W*(l.D+1),l.W,(high.Y-low.Y)/l.W,
                collector.IndexOf(drains[2*i+1].outlet),l.Shop?1.45:1,l.Shop?72:46);
        }).ToArray();
        return new Sanitation(sites,collector.Count);
    }
    private Sanitation Scenario(int days,bool storm)
    {
        var sim=DistrictWater();
        for(int h=0;h<days*24;h++)sim.Step(h%120==72?12:0,.55+.32*Math.Sin(h*.79));
        // Same final hour in every pair, including the initial commissioning day.
        sim.Step(storm?55:0,.6);
        return sim;
    }
    public Exposure SurfaceAt(Vector3 point)
    {
        int nearest=0;float best=float.MaxValue;
        for(int i=0;i<bridges.Count;i++){
            var (a,b)=drains[2*i];
            var p=Geometry3D.GetClosestPointToSegment(point,a,b);
            float d=p.DistanceSquaredTo(point);
            if(d<best){nearest=i;best=d;}
        }
        var e=sanitation.Cells[nearest].Read();
        double f=1-Mathf.SmoothStep(.62f,2.2f,MathF.Sqrt(best));
        return new(e.Wetness*f,e.FloodMetres*f,e.Contamination*f,e.Deterioration*f,f>0&&e.Stagnant);
    }
    private void CheckSanitation()
    {
        var a=Scenario(365,true);var b=Scenario(365,true);
        var original=sanitation;
        sanitation=a;
        RefreshSurface();
        int instances=scatter.Values.Sum(g=>g.Count);
        Expect(library.Count==20 && instances is >300 and <=2236 && scatter.Count<=240,
            $"instanced refuse forms {library.Count} objects {instances} batches {scatter.Count}");
        var bins=bridges.Where(b=>b.lot.Id is "Jahit" or "Ujung" or "Bengkel");
        Expect(bins.Count()==3 && bins.All(b=>{
            var bin=b.lot.Root.GetNode<Node3D>("TPS");
            var p=bin.GlobalPosition+Vector3.Up*.42f;
            var ray=PhysicsRayQueryParameters3D.Create(p+b.lot.Root.GlobalBasis.Z*.45f,p);
            var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
            return hit.Count>0 && ((Node)hit["collider"].AsGodotObject()).GetParent()==bin &&
                bin.Position.X-(b.lot.Id=="Bengkel"?.6f:.25f)>b.b;
        }),"solid collection points outside crossing widths");
        sanitation=original;RefreshSurface();
        bool Balanced(Sanitation s)=>Math.Abs(s.WaterError)<1e-6 && Math.Abs(s.WasteError)<1e-6 &&
            s.Cells.All(c=>new[]{c.Water,c.Film,c.Pipe,c.Organic,c.Plastic,c.Trapped,c.Silt,c.Reserve}
                .All(v=>double.IsFinite(v)&&v>=0)) && s.Main.All(v=>v>=0);
        Expect(Balanced(a),$"365d water residual {a.WaterError:E2} m3 solids {a.WasteError:E2} kg");
        Expect(a.Cells.Select(c=>(c.Read(),c.Mass,c.Water)).SequenceEqual(b.Cells.Select(c=>(c.Read(),c.Mass,c.Water))) &&
            a.Main.SequenceEqual(b.Main),"deterministic drainage replay");
        Expect(a.Cells.Select((c,i)=>collector[c.Site.Junction]==drains[2*i+1].outlet &&
            drains[2*i].outlet==drains[2*i+1].inlet).All(v=>v)&&a.Exported>0,"connected hydraulic path to canal");
        int k=Array.FindIndex(a.Cells,c=>c.Site.Id=="Jahit");
        var test=DistrictWater();var cell=test.Cells[k];
        double clear=test.Capacity(cell),previous=0;
        bool monotonic=true;
        for(int h=0;h<90*24;h++){
            test.Step(0);
            monotonic&=cell.Block>=previous;
            previous=cell.Block;
        }
        test.Step(55);
        Expect(monotonic&&test.Capacity(cell)<clear*.1&&cell.Flood>0,"neglect reduces capacity and causes ponding");
        test.Clean(k);test.Step(0);
        Expect(test.Capacity(cell)>clear*.95&&cell.Flood==0&&Balanced(test),"cleaning restores flow with mass accounting");
        Expect(a.Cells.All(c=>c.Reserve>=0 && (c.Site.Care!=Service.Abandoned||c.Reserve==c.Site.Stock-7)),
            "finite material budgets and vacant household cutoff");
    }
}
