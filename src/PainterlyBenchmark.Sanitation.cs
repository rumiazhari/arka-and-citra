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
        }).Concat(roadSlots.Select(r=>r.site)).ToArray();
        var sim=new Sanitation(sites,collector.Count);
        // Nearest downstream roadside screen intercepts mobile household litter.
        for(int i=0;i<bridges.Count;i++){
            var low=drains[2*i].outlet;
            int side=low.Z<Jalan(low.X)?-1:1;
            int grate=roadSlots.FindIndex(r=>(r.end.Z<Jalan(r.end.X))==(side<0)&&
                collector[r.site.Junction].X>=low.X);
            if(grate>=0)sim.Cells[i].Street=bridges.Count+grate;
        }
        return sim;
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
        for(int i=0;i<roadSlots.Count;i++){
            var slot=roadSlots[i];
            var p=Geometry3D.GetClosestPointToSegment(point,slot.start,slot.end);
            float d=p.DistanceSquaredTo(point);
            if(d<best){nearest=bridges.Count+i;best=d;}
        }
        var e=sanitation.Cells[nearest].Read();
        double f=1-Mathf.SmoothStep(.62f,2.2f,MathF.Sqrt(best));
        return new(e.Wetness*f,e.FloodMetres*f,e.Contamination*f,e.Deterioration*f,f>0&&e.Stagnant);
    }
    // Called on the scene thread by the owning clock. No change to save data.
    private double sanitationTicks;
    private int hoursPerMinute;
    public void AdvanceEnvironment(int hours,double rainMmPerHour)
    {
        if(hours<1||hours>8760)throw new ArgumentOutOfRangeException(nameof(hours));
        for(int h=0;h<hours;h++)sanitation.Step(rainMmPerHour,.55+.32*Math.Sin(sanitation.Hours*.79));
        RefreshSurface();
        Rain((float)Math.Clamp(rainMmPerHour/12,0,1));
    }
    public void ServiceDrain(string lotId,double fraction=1)
    {
        int i=Array.FindIndex(sanitation.Cells,c=>c.Site.Id==lotId);
        if(i<0)throw new ArgumentException("Unknown drain",nameof(lotId));
        sanitation.Clean(i,fraction);
        RefreshSurface();
    }
    private void EnvironmentalPhysics(double delta)
    {
        if(checking||shot>=0||worldShot>=0)return;
        sanitationTicks+=delta*hoursPerMinute/60;
        if(sanitationTicks>=1){
            int hours=(int)sanitationTicks;
            sanitationTicks-=hours;
            AdvanceEnvironment(hours,sanitation.RainMm);
        }
        // Only the existing nearby loose items get buoyancy and drag.
        foreach(var item in looseItems){
            var p=item.GlobalPosition;
            if(p.DistanceSquaredTo(walker.GlobalPosition)>144)continue;
            var sample=SurfaceAt(new Vector3(p.X,0,p.Z));
            float draft=(float)sample.FloodMetres-p.Y+(item.Mass>.5f?.135f:.14f);
            if(draft<=.002f)continue;
            var drift=new Vector3(.12f+.1f*windBend,0,.035f);
            item.ApplyCentralForce(item.Mass*(Vector3.Up*Math.Min(14,draft*165)+
                (drift-item.LinearVelocity)*2.6f));
        }
    }
    private void CheckSanitation()
    {
        var a=Scenario(365,true);var b=Scenario(365,true);
        var original=sanitation;
        sanitation=a;
        RefreshSurface();
        var handles=scrapPool.Values.Select(n=>n.GetInstanceId()).ToArray();
        RefreshSurface();
        Expect(handles.SequenceEqual(scrapPool.Values.Select(n=>n.GetInstanceId())) &&
            sheets.Count==bridges.Count+1 && rainPool!=null,"stable refuse, rain and sheet pools");
        int instances=scatter.Values.Sum(g=>g.Count);
        Expect(library.Count==20 && instances is >300 and <=2326 && scatter.Count<=240,
            $"instanced refuse forms {library.Count} objects {instances} batches {scatter.Count(g=>g.Value.Count>0)}");
        var bins=bridges.Where(b=>b.lot.Id is "Jahit" or "Ujung" or "Bengkel");
        Expect(bins.Count()==3 && bins.All(b=>{
            var bin=b.lot.Root.GetNode<Node3D>("TPS");
            var p=bin.GlobalPosition+Vector3.Up*.42f;
            var ray=PhysicsRayQueryParameters3D.Create(p+b.lot.Root.GlobalBasis.Z*.45f,p);
            var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
            return hit.Count>0 && ((Node)hit["collider"].AsGodotObject()).GetParent()==bin &&
                bin.Position.X-(b.lot.Id=="Bengkel"?.6f:.25f)>b.b;
        }),"solid collection points outside crossing widths");
        var low=drains[4].outlet;
        Expect(SurfaceAt(low).FloodMetres>0&&SurfaceAt(low+Vector3.Up*5).FloodMetres==0,
            "local flood signal fades before upper rooms");
        sanitation=b;
        ServiceDrain("Jahit");
        AdvanceEnvironment(2,0);
        Expect(SurfaceAt(low).FloodMetres==0 && !rainPool!.Visible && Math.Abs(b.WasteError)<1e-6,
            "live maintenance and time advance clear the scene");
        b=Scenario(365,true);
        sanitation=original;RefreshSurface();
        Rain(original.RainMm>0?1:0);
        bool Balanced(Sanitation s)=>Math.Abs(s.WaterError)<1e-6 && Math.Abs(s.WasteError)<1e-6 &&
            s.Cells.All(c=>new[]{c.Water,c.Film,c.Pipe,c.Organic,c.Plastic,c.Trapped,c.Silt,c.Reserve}
                .All(v=>double.IsFinite(v)&&v>=0)) && s.Main.All(v=>v>=0)&&s.Suspended.All(v=>v>=0);
        Expect(Balanced(a),$"365d water residual {a.WaterError:E2} m3 solids {a.WasteError:E2} kg");
        Expect(a.Cells.Select(c=>(c.Read(),c.Mass,c.Water)).SequenceEqual(b.Cells.Select(c=>(c.Read(),c.Mass,c.Water))) &&
            a.Main.SequenceEqual(b.Main),"deterministic drainage replay");
        Expect(a.Cells.Take(bridges.Count).Select((c,i)=>collector[c.Site.Junction]==drains[2*i+1].outlet &&
            drains[2*i].outlet==drains[2*i+1].inlet).All(v=>v)&&a.Exported>0,"connected hydraulic path to canal");
        Expect(roadSlots.Count==10 && roadSlots.All(r=>r.start.Y>r.end.Y &&
            r.end.Y-.32f>collector[r.site.Junction].Y) && a.Cells.Skip(bridges.Count).Sum(c=>c.Mass)>0,
            "ten descending road slots collect runoff and windblown packets");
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
        double wet=cell.Film;
        test.Clean(k);test.Step(0);
        Expect(cell.Film<wet&&a.WashedOut>0&&a.Decayed>0&&a.Collected>0,
            "drying, storm transport, organic decay and scheduled removal");
        var dry=Scenario(90,false);var rain=Scenario(90,true);
        Expect(dry.Cells[k].Flood<rain.Cells[k].Flood && dry.Cells[k].Block>.9 &&
            rain.Cells.Single(c=>c.Site.Id=="Kulsum").Flood<rain.Cells[k].Flood,
            "storm and maintenance differentiate ponding");
        Expect(test.Capacity(cell)>clear*.95&&cell.Flood==0&&Balanced(test),"cleaning restores flow with mass accounting");
        Expect(a.Cells.All(c=>c.Reserve>=0 && (c.Site.Care!=Service.Abandoned||c.Reserve==c.Site.Stock-7)),
            "finite material budgets and vacant household cutoff");
    }
}
