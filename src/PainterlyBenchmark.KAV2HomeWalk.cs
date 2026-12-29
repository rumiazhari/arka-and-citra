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
    private IEnumerable<int> V2SampleHomeWalks(string[]? censusArgs=null)
    {
        traceRoutes=true;
        var sample=(from rw in Enumerable.Range(1,9) from floors in Enumerable.Range(1,3)
            let cohort=parcels.Where(h=>h.RW==rw && h.Floors==floors && h.Families>0).OrderBy(h=>h.Key).ToArray()
            select cohort[cohort.Length/2]).ToArray();
        bool census=censusArgs!=null;
        bool service=censusArgs?.Contains("--cek-kav2-service")??false;
        bool allUses=censusArgs?.Contains("--kav2-all-nonresident")??false;
        bool detours=service || (censusArgs?.Contains("--kav2-detour")??false);
        bool facing=service || (censusArgs?.Contains("--kav2-facing-street")??false);
        string? Option(string name)=>censusArgs?.FirstOrDefault(s=>s.StartsWith(name+"=",StringComparison.Ordinal))?[(name.Length+1)..];
        int Nonnegative(string? value,int max){
            if(value==null)return 0;
            if(!int.TryParse(value,out int n) || n<1 || n>max)throw new ArgumentException("Bad census filter: "+value);
            return n;
        }
        int rwFocus=Nonnegative(Option("--kav2-rw"),9),limit=Nonnegative(Option("--kav2-limit"),parcels.Count),
            replay=Nonnegative(Option("--kav2-parcel"),int.MaxValue);
        var selectedIds=(Option("--kav2-parcels")??"").Split(',',StringSplitOptions.RemoveEmptyEntries)
            .Select(s=>Nonnegative(s,int.MaxValue)).ToHashSet();
        if(selectedIds.Count>0 && replay>0)throw new ArgumentException("Use one replay parcel filter, not two");
        var pockets=new Vector2[]{new(-31.248f,74.264f),new(4.047f,633.258f),new(-290.091f,617.453f),
            new(-109.714f,503.517f),new(-106.439f,492.036f)};
        // Exercise physically close pockets first; shopfronts have no registered families
        // in this edition of the survey, and have a separate service-mode cohort.
        // spatial ordering within the bands lets the live streamer reuse neighbouring blocks.
        var survey=parcels.Where(h=>(service?h.Families==0:h.Families>0) && (rwFocus==0 || h.RW==rwFocus) && (replay==0 || h.Key==replay) && (selectedIds.Count==0 || selectedIds.Contains(h.Key)))
            .OrderBy(h=>pockets.Any(p=>p.DistanceSquaredTo(h.Door)<25*25)?0:h.Use>0?1:2)
            .ThenBy(h=>h.RW).ThenBy(h=>BlockOf(h.Centre).Y)
            .ThenBy(h=>(BlockOf(h.Centre).Y&1)==0?BlockOf(h.Centre).X:-BlockOf(h.Centre).X).ThenBy(h=>h.Key);
        var homes=census?survey.Take(limit>0?limit:parcels.Count).ToArray():sample;
        if(service && !allUses && selectedIds.Count==0 && replay==0){
            var roles=new List<Persil>();
            for(int use=1;use<=22;use++){
                // One known role each. Cycle shops across all nine occupied wards;
                // each civic use has exactly one surveyed facility.
                var group=parcels.Where(h=>h.Use==use && (use>=14 || h.RW==(use-1)%9+1)).OrderBy(h=>h.Key).ToArray();
                if(group.Length==0)throw new InvalidOperationException($"No service cohort {use}");
                roles.Add(group[group.Length/2]);
            }
            homes=roles.ToArray();
        }
        if(selectedIds.Count>0 && selectedIds.Count!=homes.Length)throw new ArgumentException("Some replay keys do not match the census scope");
        if(homes.Length==0)throw new ArgumentException("No parcel matched the requested census filter");
        var cells=new Dictionary<Vector2I,List<int>>();
        for(int i=0;i<paths.Count;i++){
            var p=paths[i];var a=BlockOf(p.a);var b=BlockOf(p.b);
            for(int x=Math.Min(a.X,b.X);x<=Math.Max(a.X,b.X);x++)
                for(int y=Math.Min(a.Y,b.Y);y<=Math.Max(a.Y,b.Y);y++){
                    var key=new Vector2I(x,y);
                    if(!cells.TryGetValue(key,out var ids))cells[key]=ids=[];
                    ids.Add(i);
                }
        }
        (Vector2 spot,int i) Nearest(Vector2 pos,Persil h){
            var cell=BlockOf(pos);int id=int.MaxValue;float distance=float.PositiveInfinity;Vector2 best=default;
            void Visit(int n){
                var p=paths[n];var q=Geometry2D.GetClosestPointToSegment(pos,p.a,p.b);
                if(facing && (q-h.Door).Dot(h.Out)<Body+.01f)return;
                float d=q.DistanceSquaredTo(pos);
                if(d<distance || (d==distance && n<id)){id=n;best=q;distance=d;}
            }
            for(int x=cell.X-1;x<=cell.X+1;x++)for(int y=cell.Y-1;y<=cell.Y+1;y++)
                if(cells.TryGetValue(new(x,y),out var ids))foreach(int n in ids)Visit(n);
            // Every unvisited segment is at least 24 m away from this cell.
            // If the nearest observed segment is farther, fall back to the complete list.
            if(distance>=24*24)for(int i=0;i<paths.Count;i++)Visit(i);
            if(id==int.MaxValue || (facing && distance>20*20))throw new InvalidOperationException("No frontage-facing public lane within 20m");
            return (best,id);
        }
        var failures=new List<string>();
        int count=0,closed=0,used=0,kitchens=0,returns=0;
        float walked=0;
        foreach(var h in homes){
            try{
                LeaveHouse();var porch=h.Door+h.Out*.49f;
                var front=Nearest(porch,h);
                var street=front.spot;
                feet=street;if(!census)lastBlock=new(-500,-500);StreamKota();
                void Check(bool ok,string label){if(!ok)throw new InvalidOperationException($"{label} at {feet}");}
                void Walk(Vector2 p,string label){
                    var start=feet;Check(StrideKota(p-feet) && feet.DistanceTo(p)<.003f,label);walked+=start.DistanceTo(feet);
                }
                void Use(){using var key=new InputEventKey{Keycode=Key.E,Pressed=true};KotaInput(key);}
                Check(CanWalk(street) && h.Entry!=null,"street or loaded entrance");
                var approach=detours?V2PlanHomeApproach(street,porch):new[]{porch};
                foreach(var point in approach)Walk(point,"street to porch");Check(!h.Open && !CanWalk(h.Door),"closed front test");
                var inside=h.Door-h.Out*.42f;
                StrideKota(inside-feet);
                Check(!Indoors && feet.DistanceTo(inside)>.50f && (feet-h.Door).Dot(h.Out)>.23f,"closed front sweep");
                Walk(porch,"closed front recovery");closed++;
                Use();Check(h.Open && visitPlan?.Home==h,"E chose the wrong entrance");used++;
                var start=inside;
                Walk(start,"inside front");var plan=visitPlan!;
                // A home leads to its stove, a workplace to the nearest thing in use.
                bool rumah=!service||h.Use==0;
                // Whoever is cooking stands at the stove itself; then the walk ends beside them.
                var (bay,tujuan)=plan.Levels[0].Where(b=>rumah?b.Kind.StartsWith("Kompor"):!b.Lunak&&!b.Pintu&&!b.Sekat)
                    .Select(b=>(b,q:plan.Routes[0].Keys.MinBy(q=>q.DistanceSquaredTo(b.Pad)))).OrderBy(v=>v.q.DistanceSquaredTo(v.b.Pad)).First();
                if(tujuan.DistanceTo(bay.Pad)>1.4f)throw new InvalidOperationException("No use-specific piece can be reached");
                string goalKind=rumah?"Dapur":bay.Kind;
                foreach(var b in plan.Levels[0])if(b.Pintu)b.Open=true;
                var steps=plan.Routes[0][tujuan];
                foreach(var p in steps)Walk(p,"route to "+goalKind);
                Check(feet.DistanceTo(tujuan)<.15f && Indoors,"standing space at "+goalKind);
                Check(!CanWalk(bay.C)||plan.Levels[0].Any(b=>HitsSpace(b,bay.C)),"solid furnishing at "+goalKind);
                kitchens++;
                foreach(var p in steps.Reverse())Walk(p,"return from "+goalKind);
                Walk(start,"in front room");Walk(porch,"return outside");Use();
                Check(!h.Open && visitPlan==null && !Indoors,"entrance remained open");
                foreach(var point in approach.Reverse().Skip(1))Walk(point,"porch back along same approach");
                Walk(street,"porch to street");returns++;
                if(detours)GD.Print((service?"KAV2_SERVICE_APPROACH":"KAV2_HOME_APPROACH")+$" id={h.Key} street_segment={front.i} route_points={approach.Length} direct={approach.Length==1} face_street={facing}");
                if(service)GD.Print("KAV2_SERVICE "+JsonSerializer.Serialize(new{rw=h.RW,key=h.Key,use=h.Use,
                    role=h.Use==0?"RUMAH":Toko[h.Use],bay=goalKind,segment=front.i,approach=approach.Length,path_points=steps.Length,returned=true}));
                else GD.Print($"KAV2_HOME rw={h.RW} storeys={h.Floors} key={h.Key} segment={front.i} kitchen=ok return=ok");
            }catch(Exception e){
                var details=$"rw={h.RW} storeys={h.Floors} key={h.Key}: {e.Message}";
                failures.Add(details);GD.Print((service?"KAV2_SERVICE_FAILED ":"KAV2_HOME_FAILED ")+details);
            }
            finally{LeaveHouse();}
            // Let queued streamed shell/fixture nodes be destroyed between wards.
            count++;
            if(census && count%100==0)GD.Print($"KAV2_CENSUS_PROGRESS checked={count} total={homes.Length} failures={failures.Count}");
            yield return count;
        }
        if(service)GD.Print("KAV2_SERVICES "+JsonSerializer.Serialize(new{expected=homes.Length,visited=count,errors=failures.Count,contacts=closed,opens=used,
            service_pads=kitchens,returns,walked,uses=homes.Select(h=>h.Use).Distinct().Count(),wards=homes.Select(h=>h.RW).Distinct().Order().ToArray()}));
        else if(census)GD.Print("KAV2_CENSUS "+JsonSerializer.Serialize(new{rw=rwFocus,expected=homes.Length,checked_homes=count,errors=failures.Count,
            contacts=closed,opens=used,kitchens,returns,walked}));
        if(failures.Count!=0)throw new InvalidOperationException($"KAV2 homes {count-failures.Count}/{count}; "+string.Join("; ",failures.Take(12)));
        if(census)yield break;
        GD.Print("KAV2_HOMES "+JsonSerializer.Serialize(new{rw=9,storeys=3,homes=count,contacts=closed,opens=used,kitchens,returns,walked}));
    }
}
