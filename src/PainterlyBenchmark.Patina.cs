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
    private void Scenario(string[] args)
    {
        var option=args.FirstOrDefault(a=>a.StartsWith("--decay-day="));
        elapsedDays=option==null?365:int.TryParse(option[12..],out int days)?Math.Clamp(days,0,365):365;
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

    private void AgeDistrict()
    {
        foreach(var lot in lots){
            var point=lot.Point(lot.Entry(0),0,.35f);
            var sample=ReadSite(ExteriorReadings,lot.Id,point,elapsedDays,Moisture(point.X,point.Z));
            var state=FinishState(lot,elapsedDays,sample);
            patina.Add(lot.Id,state);
            foreach(var m in lot.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
                if(m.MaterialOverride is ShaderMaterial sm && sm.Shader==shader)
                    m.SetInstanceShaderParameter("decay",state);
            if(outage){
                // Local battery strips survive. Mains pendants and their emissive bulbs go dark.
                if(lot.Root.GetNodeOrNull<OmniLight3D>("Pendant") is {} lamp)lamp.Visible=false;
                if(lot.Levels[0].fittings.GetNodeOrNull<MeshInstance3D>("Bulb") is {} bulb)
                    bulb.MaterialOverride=new StandardMaterial3D{AlbedoColor=new Color("#948b71")};
            }
        }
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
