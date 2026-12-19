using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // All 27 homes selected before checking reachability: median parcel key
    // for each (RW, storey count) of registered homes with resident families.
    // No substitution or retry on a different home when a test fails.
    private IEnumerable<int> V2SampleHomeWalks()
    {
        traceRoutes=true;
        var homes=(from rw in Enumerable.Range(1,9) from floors in Enumerable.Range(1,3)
            let cohort=parcels.Where(h=>h.RW==rw && h.Floors==floors && h.Families>0).OrderBy(h=>h.Key).ToArray()
            select cohort[cohort.Length/2]).ToArray();
        var failures=new List<string>();
        int count=0,closed=0,used=0,kitchens=0,returns=0;
        float walked=0;
        foreach(var h in homes){
            try{
                LeaveHouse();var porch=h.Door+h.Out*.49f;
                var front=paths.Select((p,i)=>(spot:Geometry2D.GetClosestPointToSegment(porch,p.a,p.b),i))
                    .OrderBy(v=>v.spot.DistanceSquaredTo(porch)).ThenBy(v=>v.i).First();
                var street=front.spot;
                feet=street;lastBlock=new(-500,-500);StreamKota();
                void Check(bool ok,string label){if(!ok)throw new InvalidOperationException($"{label} at {feet}");}
                void Walk(Vector2 p,string label){
                    var start=feet;Check(StrideKota(p-feet) && feet.DistanceTo(p)<.003f,label);walked+=start.DistanceTo(feet);
                }
                void Use(){using var key=new InputEventKey{Keycode=Key.E,Pressed=true};KotaInput(key);}
                Check(CanWalk(street) && h.Entry!=null,"street or loaded entrance");
                Walk(porch,"street to porch");Check(!h.Open && !CanWalk(h.Door),"closed front test");
                var inside=h.Door-h.Out*.42f;
                StrideKota(inside-feet);
                Check(!Indoors && feet.DistanceTo(inside)>.50f && (feet-h.Door).Dot(h.Out)>.23f,"closed front sweep");
                Walk(porch,"closed front recovery");closed++;
                Use();Check(h.Open && visitPlan?.Home==h,"E chose the wrong entrance");used++;
                var start=inside;
                Walk(start,"inside front");var plan=visitPlan!;
                var stove=plan.Levels[0].Single(b=>b.Kind=="Dapur");
                var steps=plan.Routes[0][stove.Pad];
                foreach(var p in steps)Walk(p,"kitchen route");
                Check(feet.DistanceTo(stove.Pad)<.003f && Indoors && !CanWalk(stove.C),"cook standing pad / solid fixture");kitchens++;
                foreach(var p in steps.Reverse())Walk(p,"return from kitchen");
                Walk(start,"in front room");Walk(porch,"return outside");Use();
                Check(!h.Open && visitPlan==null && !Indoors,"entrance remained open");
                Walk(street,"porch to street");returns++;
                GD.Print($"KAV2_HOME rw={h.RW} storeys={h.Floors} key={h.Key} segment={front.i} kitchen=ok return=ok");
            }catch(Exception e){
                var details=$"rw={h.RW} storeys={h.Floors} key={h.Key}: {e.Message}";
                failures.Add(details);GD.Print("KAV2_HOME_FAILED "+details);
            }
            finally{LeaveHouse();}
            // Let queued streamed shell/fixture nodes be destroyed between wards.
            yield return ++count;
        }
        if(failures.Count!=0)throw new InvalidOperationException($"KAV2 homes {27-failures.Count}/27; "+string.Join("; ",failures));
        GD.Print("KAV2_HOMES "+JsonSerializer.Serialize(new{rw=9,storeys=3,homes=count,contacts=closed,opens=used,kitchens,returns,walked}));
    }
}
