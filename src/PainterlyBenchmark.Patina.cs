using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Read-only boundary. No water, contamination, ownership or quest state lives here.
public readonly record struct SurfaceReading(float Wetness,float DepthMetres,float Contamination);
public interface IExteriorReadings
{
    bool TrySample(string plot,Vector3 threshold,int day,out SurfaceReading reading);
}

public partial class PainterlyBenchmark
{
    public IExteriorReadings? ExteriorReadings {get;set;}
    private int elapsedDays;
    private bool outage;
    private enum Care { Occupied, Guarded, Neglected, Vacant }
    private static Care Upkeep(string id)=>id switch{
        "Kost" or "Ujung" or "Tiga" or "DapurBarat"=>Care.Vacant,
        "Melati" or "Anggrek" or "Biru" or "KosTimur" or "Utara" or "TambalBan"=>Care.Neglected,
        "Apotek" or "PosRonda" or "Bengkel" or "Pagar"=>Care.Guarded,
        _=>Care.Occupied
    };
    private readonly Dictionary<string,Vector4> patina=new();
    private void InitializeEnvironmentOptions(string[] args)
    {
        var option=args.FirstOrDefault(a=>a.StartsWith("--day=")) ??
            args.FirstOrDefault(a=>a.StartsWith("--decay-day="));
        elapsedDays=option!=null && int.TryParse(option[(option.IndexOf('=')+1)..],out int days)?Math.Clamp(days,0,365):0;
        outage=args.Contains("--blackout");
        GD.Print($"JAKARTA day={elapsedDays} blackout={outage}");
    }

    private static SurfaceReading ReadSite(IExteriorReadings? input,string id,Vector3 p,int day,float wet)
    {
        if(input!=null && input.TrySample(id,p,day,out var r) &&
            float.IsFinite(r.Wetness)&&float.IsFinite(r.DepthMetres)&&float.IsFinite(r.Contamination))
            return new(Math.Clamp(r.Wetness,0,1),Math.Clamp(r.DepthMetres,0,3),Math.Clamp(r.Contamination,0,1));
        // Scenario art direction only. A residual tide line on selected low thresholds.
        float stain=id switch{"Kost"=>.58f,"Melati"=>.32f,"Ujung"=>.49f,"Anggrek"=>.24f,_=>0};
        return new(wet,day>=30?stain:0,stain>0?.48f:.08f);
    }
    private static Vector4 FinishState(Lot l,int day,SurfaceReading r)
    {
        float neglect=Upkeep(l.Id) switch{Care.Vacant=>1, Care.Neglected=>.76f,Care.Guarded=>.32f,_=>.2f};
        float dose=Log(1+day/10f)/Log(37.5f);
        float shelter=l.Terrace?.86f:l.Roof=="seng"?.91f:.73f;
        float aging=dose*neglect*shelter*(.72f+.48f*History(l).Exposure);
        return new(aging,r.Wetness,r.DepthMetres,r.Contamination);
    }

    // One hydraulic clock owns age. Use the lot's own frontage, not an adjacent house.
    private sealed class HydraulicExterior(PainterlyBenchmark owner):IExteriorReadings
    {
        public bool TrySample(string plot,Vector3 threshold,int day,out SurfaceReading reading)
        {
            var cell=owner.sanitation.Cells.FirstOrDefault(c=>c.Site.Id==plot);
            if(cell==null){reading=default;return false;}
            var e=cell.Read();
            reading=new((float)e.Wetness,(float)cell.PeakFlood,(float)e.Contamination);
            return true;
        }
    }
    private readonly Dictionary<string,List<MeshInstance3D>> patinaMeshes=new();
    // Keep a separate index. The 32 original lots have hydraulic cells;
    // terrace and bank plots receive age and only their own sampled water.
    private readonly List<(string id,Vector3 point,float exposure,MeshInstance3D[] meshes)> extensionFinishes=new();
    private void RegisterExtensionFinishes(){
        void Register(string id,Node3D root,Vector3 point,float exposure){
            var meshes=root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                .Where(m=>m.MaterialOverride is ShaderMaterial sm && sm.Shader==shader).ToArray();
            extensionFinishes.Add((id,point,exposure,meshes));
        }
        foreach(var l in riverLots){
            var plot=RiverCatalogue.Modules.Single(p=>p.Id==l.Id);
            Register(l.Id,l.Root,l.Point(plot.Entry,0,.35f),plot.Enterable?.32f:.78f);
        }
        foreach(var (p,n) in denseBuildings)
            Register(p.Id,n,n.ToGlobal(new(p.W/2,0,.2f)),p.Y==Low?.54f:.33f);
        foreach(var h in shoreInteriors.Values)
            Register(h.Id,h.Plan.GetParent<Node3D>(),h.Plan.ToGlobal(h.Landing),h.Id.StartsWith("Kali-1-")?.74f:.65f);
        RefreshPatina();
    }

    private void RefreshPatina()
    {
        elapsedDays=Math.Clamp((sanitation.Hours-1)/24,0,365);
        var input=ExteriorReadings??new HydraulicExterior(this);
        float dose=Log(1+elapsedDays/10f)/Log(37.5f);
        foreach(var (id,point,exposure,meshes) in extensionFinishes){
            var sample=ReadSite(input,id,point,elapsedDays,0);
            var state=new Vector4(dose*exposure,sample.Wetness,sample.DepthMetres,sample.Contamination);
            foreach(var mesh in meshes)mesh.SetInstanceShaderParameter("decay",state);
        }
        foreach(var lot in lots){
            var point=lot.Point(lot.Entry(0),0,.35f);
            // No fictional residual flood line when the hydraulic system has no frontage.
            var sample=input.TrySample(lot.Id,point,elapsedDays,out _)
                ?ReadSite(input,lot.Id,point,elapsedDays,0):new SurfaceReading(0,0,0);
            var state=FinishState(lot,elapsedDays,sample);
            var cell=sanitation.Cells.FirstOrDefault(c=>c.Site.Id==lot.Id);
            if(elapsedDays>0 && cell!=null)state.X=Math.Clamp(state.X+(float)cell.Damage*.35f,0,1);
            patina[lot.Id]=state;
            if(patinaMeshes.TryGetValue(lot.Id,out var meshes))
                foreach(var m in meshes)
                    if(GodotObject.IsInstanceValid(m))m.SetInstanceShaderParameter("decay",state);
        }
    }
    private void AgeDistrict()
    {
        foreach(var lot in lots){
            patinaMeshes[lot.Id]=lot.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                .Where(m=>m.MaterialOverride is ShaderMaterial sm && sm.Shader==shader).ToList();
            if(outage){
                // Local battery strips survive. Mains pendants and their emissive bulbs go dark.
                if(lot.Root.GetNodeOrNull<OmniLight3D>("Pendant") is {} lamp)lamp.Visible=false;
                if(lot.Levels[0].fittings.GetNodeOrNull<MeshInstance3D>("Bulb") is {} bulb)
                    bulb.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color("#948b71")};
            }
        }
        RefreshPatina();
    }

    private void CheckUrbanDrainClearance()
    {
        Vector2 Flat(Vector3 p)=>new(p.X,p.Z);
        Vector2[] Footprint(Lot lot,float x0,float x1,float d0,float d1)=>
            new[]{Flat(lot.Point(x0,0,-d0)),Flat(lot.Point(x1,0,-d0)),
                Flat(lot.Point(x1,0,-d1)),Flat(lot.Point(x0,0,-d1))};
        var footprints=infill.Select(s=>{
            var l=lots.Single(l=>l.Id==s.Id);
            return Footprint(l,s.Right?l.W:-s.Width,s.Right?l.W+s.Width:0,s.Start,s.End);
        }).Append(Footprint(lots.Single(l=>l.Id=="Teras"),-.84f,0,.98f,2.66f)).ToArray();
        var channels=bridges.Select((b,i)=>(drains[2*i].inlet,drains[2*i].outlet))
            .Concat(roadSlots.Select(s=>(s.start,s.end))).ToArray();
        int clashes=0;
        foreach(var f in footprints)foreach(var (a,b) in channels){
            var u=Flat(a);var v=Flat(b);var d=(v-u).Normalized().Orthogonal()*.13f;
            if(Geometry2D.IntersectPolygons(f,new[]{u+d,v+d,v-d,u-d}).Count>0)clashes++;
        }
        Expect(clashes==0,$"urban footprint versus open drains {footprints.Length*channels.Length} pairs, {clashes} conflicts");
        int trunksInside=woodyBodies.Count(b=>footprints.Any(f=>Geometry2D.IsPointInPolygon(Flat(b.GlobalPosition),f)));
        Expect(trunksInside==0,$"urban infill versus {woodyBodies.Count} trunk centres, {trunksInside} conflicts");
    }
    private void CheckCoupledEnvironment()
    {
        var original=sanitation;
        var oldDay=elapsedDays;
        sanitation=Scenario(30,true);
        RefreshSurface();
        var cell=sanitation.Cells.Single(c=>c.Site.Id=="Jahit");
        var before=patina["Jahit"];
        float Wear(MeshInstance3D mesh)=>mesh.GetInstanceShaderParameter("decay").AsVector4().X;
        var finishes=extensionFinishes.Select(s=>s.meshes[0]).ToArray();
        var startWear=finishes.Select(Wear).ToArray();
        Expect(elapsedDays==30 && before.Y==(float)cell.Read().Wetness &&
            before.Z==(float)cell.PeakFlood && before.W==(float)cell.Read().Contamination &&
            before.Z>0,"hydraulic plot signal drives patina and flood line");
        AdvanceEnvironment(24,0);
        var after=patina["Jahit"];
        Expect(finishes.Length==115 && finishes.Select((m,i)=>Wear(m)>startWear[i]).All(v=>v),
            "all extension finishes advance with the district clock");
        Expect(elapsedDays==31 && sanitation.Hours==31*24+1 && after.X>=before.X &&
            after.Y==(float)cell.Read().Wetness && after.Z>=before.Z &&
            Math.Abs(sanitation.WaterError)<1e-6 && Math.Abs(sanitation.WasteError)<1e-6,
            "one live clock advances hydraulics, waste and material age");
        Expect(patinaMeshes["Jahit"].All(m=>!GodotObject.IsInstanceValid(m) ||
            m.GetInstanceShaderParameter("decay").AsVector4()==after),"live shader refresh");
        sanitation=original;RefreshSurface();Rain(original.RainMm>0?1:0);
        Expect(elapsedDays==oldDay,"scenario clock restored");
    }

    private sealed class ProbeReading(SurfaceReading sample):IExteriorReadings
    {
        public bool TrySample(string plot,Vector3 threshold,int day,out SurfaceReading reading)
        {reading=sample;return plot=="Kost" && day==30;}
    }
    private void CheckAge()
    {
        SurfaceReading Read(IExteriorReadings? source)=>ReadSite(source,"Kost",Vector3.Zero,30,.4f);
        Expect(Read(new ProbeReading(new(-1,5,2)))==new SurfaceReading(0,3,1) &&
            Read(new ProbeReading(new(float.NaN,0,0)))==Read(null) &&
            Read(new ProbeReading(new(.74f,.14f,.91f)))==new SurfaceReading(.74f,.14f,.91f),"environment input, bounds and fallback");
        bool stable=true;
        foreach(var l in lots){
            float last=-1;
            foreach(int day in new[]{0,7,30,90,365}){
                var p=l.Point(l.Entry(0),0,.35f);
                Vector4 At()=>FinishState(l,day,ReadSite(null,l.Id,p,day,Moisture(p.X,p.Z)));
                var state=At();
                stable &= state==At() && state.X>last && (day!=0||state.X==0);
                last=state.X;
            }
        }
        Expect(stable && patina.Count==lots.Count,"160 stable plot dates, zero added wear on day zero");
        Expect(lots.All(l=>l.Levels[0].walls.GetChildren().OfType<MeshInstance3D>().Any(m=>
            m.GetInstanceShaderParameter("decay").AsVector4()==patina[l.Id])),"wall readings bound per plot");
    }
}
