using Godot;
using System.Linq;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    public Act1Survey District {get;}=Act1Survey.Load();
    private void CheckRiverSurvey(){
        var all=District.Plots;
        Expect(all.Length==60 && all.Sum(p=>p.Capacity)==250 && all.Take(32).Select(p=>p.Id).SequenceEqual(lots.Select(l=>l.Id)) &&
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
    private void CheckRiverRoutes(){
        var map=GetWorld3D().NavigationMap;
        bool Reaches(Vector3 goal){
            var path=NavigationServer3D.MapGetPath(map,walker.Position,goal,true);
            if(path.Length>0&&path[^1].DistanceTo(goal)<.49f)return true;
            GD.Print($"Route miss {goal} stops at {path.LastOrDefault()}");
            return false;
        }
        var plots=District.Plots.Skip(32).ToArray();
        int story=lots.Count(l=>Reaches(l.Point(l.Entry(0),0,-.66f)));
        Expect(story==32,$"original story entrances {story}/32");
        float[] southBreaches=[-25.16f,-4.65f,16.3f];
        Expect(southBreaches.All(x=>Reaches(new(x,0,25.9f))),"south links from original streets");
        int doors=plots.Count(l=>{var p=RiverCatalogue.Modules.Single(p=>p.Id==l.Id);return Reaches(l.Door+l.Front*(p.Landing*.5f));});
        Expect(doors==28,$"river plot paths {doors}/28");
        int interiors=0, floors=0;
        foreach(var model in RiverCatalogue.Modules.Where(p=>p.Open)){
            var l=riverLots.Single(l=>l.Id==model.Id);
            for(int i=0;i<model.Storeys;i++){
                var target=i==0?l.Point(model.Entry,0,-.55f):l.Point(.73f,i*Rise,-Start-Run-.45f);
                floors++;
                if(Reaches(target))interiors++;
            }
        }
        Expect(interiors==15&&floors==15,$"production open interior floors {interiors}/15");
        Expect(plots.All(l=>l.Footprint.All(p=>Mathf.IsEqualApprox(SiteElevation(p.X,p.Y),l.Ground))),
            "level river foundations at all corners");
        var space=GetWorld3D().DirectSpaceState;
        bool Hit(Vector3 a,Vector3 b)=>space.IntersectRay(PhysicsRayQueryParameters3D.Create(a,b)).Count>0;
        Expect(plots.All(l=>{
            var sill=l.Door+l.Front*.35f;
            return Hit(sill+Vector3.Up*.045f,sill-Vector3.Up*.045f);
        }),"entrance walking planes coincide with sills");
        int goodViews=plots.Count(l=>{
            var eye=l.Door+l.Front*1.38f+Vector3.Up*1.48f;
            var aim=l.Door+l.Front*.2f+Vector3.Up*1.26f;
            return !Hit(eye,aim)&&!Hit(eye,eye+Vector3.Up*.21f);
        });
        Expect(goodViews==plots.Length,$"first-person door sight lines {goodViews}/28");
        // Door sight lines and a navmesh endpoint don't catch shoulder-height
        // obstructions. Sweep the player's hull up every ramp and over its landing.
        using var hull=new CapsuleShape3D{Radius=.265f,Height=1.72f};
        using var sweep=new PhysicsShapeQueryParameters3D{Shape=hull,CollisionMask=1};
        bool ClearRun(Vector3 a,Vector3 b){
            // Match RiverRoutes' 7 cm foot clearance above collider seams.
            sweep.Transform=new(Basis.Identity,a+Vector3.Up*.93f);
            sweep.Motion=Vector3.Zero;
            if(space.IntersectShape(sweep,1).Count!=0)return false;
            sweep.Motion=b-a;
            var travel=space.CastMotion(sweep);
            return travel.Length==2&&travel[0]>=.999f;
        }
        int accessible=0;
        foreach(var lot in plots){
            var plan=RiverCatalogue.Modules.Single(p=>p.Id==lot.Id);
            var lip=lot.Door+lot.Front*plan.Landing;
            var toe=lip+lot.Front*plan.Run-Vector3.Up*plan.Lift;
            var end=lot.Door+lot.Front*(plan.Open?-.36f:.48f);
            if(ClearRun(toe,lip)&&ClearRun(lip,end))accessible++;
            else GD.Print($"Blocked river approach {lot.Id} from {toe} to {end}");
        }
        Expect(accessible==28,$"river entrance capsule sweeps {accessible}/28");
        var probe=new CharacterBody3D{FloorSnapLength=.28f,FloorMaxAngle=.79f,FloorConstantSpeed=true,CollisionLayer=0};
        probe.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.265f,Height=1.72f},Position=Vector3.Up*.86f});
        AddChild(probe);
        bool Traverse(Vector3 from,Vector3 to){
            probe.Position=from+Vector3.Up*.035f;
            var flat=(to-from)*new Vector3(1,0,1);
            var dir=flat.Normalized();
            for(int j=0;j<flat.Length()*40+8;j++){
                probe.Velocity=dir*2.65f+Vector3.Up*(probe.IsOnFloor()?-.1f:probe.Velocity.Y-.3f);
                probe.MoveAndSlide();
                if((to-probe.Position).Dot(dir)<=.035f && Mathf.Abs(probe.Position.Y-to.Y)<.08f)return true;
            }
            GD.Print($"Traverse miss {from} to {to} at {probe.Position}");
            return false;
        }
        bool Both(Vector3 a,Vector3 b)=>Traverse(a,b)&&Traverse(b,a);
        foreach(float x in southBreaches)
            Expect(Both(new(x,0,24.9f),new(x,0,28.5f)),$"core pedestrian breach {x}");
        foreach(var f in District.Stairs){
            var a=Act1Survey.Point(f.Top);var b=Act1Survey.Point(f.Bottom);
            Expect(Reaches(a+Vector3.Forward*.54f)&&Reaches(b+Vector3.Back*.55f)&&
                Both(a+Vector3.Forward*.52f,b+Vector3.Back*.53f),$"stair {f.Id} capsule and headroom");
        }
        foreach(var r in District.Ramps){
            var pts=r.Select(Act1Survey.Point).ToArray();
            bool ok=Reaches(pts[0])&&Reaches(pts[1]+Vector3.Right*.7f)&&Reaches(pts[3]);
            var start=pts[0]+Vector3.Forward*1.2f+Vector3.Up*.7f;
            Expect(Hit(start+Vector3.Left*.35f,start+Vector3.Right*.35f),"switchback approach guard");
            for(int j=0;j<3;j++){
                var dir=((pts[j+1]-pts[j])*new Vector3(1,0,1)).Normalized();
                var shift=j==1?Vector3.Right*.7f:Vector3.Zero;
                ok&=Both(pts[j]+shift-dir*.41f,pts[j+1]+shift+dir*.41f);
            }
            Expect(ok,"switchback bidirectional landings");
        }
        // One connected itinerary, not just isolated reachable endpoints.
        // These shoulder lines lie outside the former S03/S08 stair widths.
        var link=new Vector3(southBreaches[1],0,25.9f);
        bool Routed(Vector3 a,Vector3 b){
            var path=NavigationServer3D.MapGetPath(map,a,b,true);
            if(path.Length>1&&path[0].DistanceTo(a)<.49f&&path[^1].DistanceTo(b)<.49f)return true;
            GD.Print($"Disconnected river leg {a} to {b}");
            return false;
        }
        foreach(string id in new[]{"S03","S08"}){
            var flight=District.Stairs.Single(f=>f.Id==id);
            var top=Act1Survey.Point(flight.Top)+Vector3.Right*1.22f;
            var foot=Act1Survey.Point(flight.Bottom)+Vector3.Right*1.22f;
            var before=top+Vector3.Forward*.43f;
            var after=foot+Vector3.Back*.45f;
            Expect(Routed(link,before)&&Routed(before,after),$"Jalan to {id} continuous route");
            Expect(Both(before,after),$"{id} widened grade shoulder both ways");
            link=after;
        }
        Expect(District.Bridges.Length==2,"principal and service bridges retained");
        foreach(var h in District.Bridges){
            var a=new Vector3(h.X,Low,District.Bank(h.X)-1.12f);
            var b=new Vector3(h.X,Low,District.Bank(h.X,2)+1.12f);
            Expect(Reaches(b)&&Both(a,b),h.Id+" bridge on foot");
            Expect(Routed(link,a)&&Routed(a,b)&&Routed(b,a),h.Id+" lower lane and both bridge mouths");
            // The player also needs to get past the new structures off-centre.
            foreach(float sign in new[]{-1f,1f}){
                var shift=Vector3.Right*(sign*h.Width*.25f);
                Expect(Both(a+shift,b+shift),$"{h.Id} bridge shoulder {shift.X}m both ways");
            }
        }
        probe.QueueFree();
        CheckAct1Itinerary(southBreaches[1]);
        CheckInteriorPilotPaths();
        Expect(Hit(new(0,Low+.66f,76),new(0,Low+.66f,81)),"bank guard solid");
        Expect(Hit(new(0,Mid+1,42),new(0,Mid+1,40)),
            "retaining wall solid");
        Expect(reviewBlocks.Count==0 && riverLots.Count==28 && riverLots.Select(l=>l.Id).SequenceEqual(plots.Select(p=>p.Id)),
            "28 production houses, no temporary envelopes");
        Expect(plots.Zip(riverLots).All(pair=>pair.First.Door.DistanceTo(pair.Second.Point(pair.Second.Entry(0),0,0))<.002f &&
            pair.First.Footprint.Zip(pair.Second.Plot).All(v=>v.First.DistanceTo(v.Second)<.002f) &&
            pair.First.Floors==pair.Second.Floors),"production footprint, floor and sill reconciliation");
        Cutaway(walker.Position,true);
        Expect(riverLots.All(l=>l.Cap.Visible),"production first-person roof restore");
        Expect(Spill(0).IsEqualApprox(Canal(22))&&Enumerable.Range(0,60).All(i=>Spill(i).Y>Spill(i+1).Y)&&
            Spill(60).Z>District.Bank(82)&&Mathf.IsEqualApprox(Spill(60).Y,District.WaterY),"canal continuation falls to river");
        foreach(var x in DrainLines()){
            var runs=Enumerable.Range(0,3).Select(i=>FrontDrain(x,i)).ToArray();
            var outlet=runs[2][^1];
            Expect(runs.All(r=>r.Zip(r.Skip(1)).All(pair=>pair.First.Y>pair.Second.Y)) &&
                runs[0][^1].IsEqualApprox(runs[1][1]) && runs[1][^1].IsEqualApprox(runs[2][1]) &&
                outlet.Z>District.Bank(x) && outlet.Z<District.Bank(x,2) && outlet.Y>District.WaterY,
                $"connected descending frontage drain {x}");
        }
        var repeat=Act1Survey.Load();
        Expect(District.Plots.Select(p=>p.Door).SequenceEqual(repeat.Plots.Select(p=>p.Door)) &&
            District.Banks.SelectMany(row=>row).SequenceEqual(repeat.Banks.SelectMany(row=>row)),"repeatable survey");
    }
    // Ordered route through the actual baked district, not a story/departure simulation.
    // Vehicle waypoint is on the kerb-side pavement; its collider remains closed.
    private void CheckAct1Itinerary(float southX){
        var home=lots.Single(l=>l.Id=="Kulsum");
        var van=parked.SingleOrDefault(p=>p.body.Name.ToString()=="Hendra_L300");
        if(van.body is null){
            Expect(false,"Act I itinerary: parked L300 source");
            return;
        }
        var doorstep=home.Point(home.Entry(0),0,.55f);
        var vanSide=van.body.ToGlobal(new Vector3(0,0,van.radius.Y+.41f));
        var square=new Vector3(southX,0,24.9f);
        var ridge=new Vector3(southX,0,28.5f);
        var s03=District.Stairs.Single(f=>f.Id=="S03");
        var s08=District.Stairs.Single(f=>f.Id=="S08");
        Vector3 Rim(Act1Survey.Flight f)=>Act1Survey.Point(f.Top)+Vector3.Right*1.22f+Vector3.Forward*.43f;
        Vector3 Foot(Act1Survey.Flight f)=>Act1Survey.Point(f.Bottom)+Vector3.Right*1.22f+Vector3.Back*.45f;
        bool Breach(Vector3 p)=>Mathf.Abs(p.X-southX)<1.25f&&Mathf.Abs(p.Y)<.34f;
        bool Grade(Act1Survey.Flight f,Vector3 p)=>Mathf.Abs(p.X-f.Top[0]-CutShift(f))<CutWidth(f)*.5f+.10f&&
            p.Z>=f.Top[2]-.9f&&p.Z<=f.Bottom[2]+.9f;
        var principal=District.Bridges.Single(b=>b.Id=="principal");
        var service=District.Bridges.Single(b=>b.Id=="service");
        Vector3 Mouth(Act1Survey.Crossing b,bool far)=>new(b.X,Low,far?District.Bank(b.X,2)+1.12f:District.Bank(b.X)-1.12f);
        bool Bridge(Act1Survey.Crossing b,Vector3 p)=>Mathf.Abs(p.X-b.X)<b.Width*.5f&&Mathf.Abs(p.Y-Low)<.42f;
        bool Near(Vector3 p)=>p.Z<=District.Bank(p.X)+.03f&&Mathf.Abs(p.Y-Low)<.57f;
        bool Far(Vector3 p)=>p.Z>=District.Bank(p.X,2)-.03f&&p.Z<100f&&Mathf.Abs(p.Y-Low)<.42f;
        using var surveyStream=typeof(Act1Survey).Assembly.GetManifestResourceStream("Act1Survey")!;
        using var survey=System.Text.Json.JsonDocument.Parse(surveyStream);
        var egress=survey.RootElement.GetProperty("exits").GetProperty("farBank");
        var endOfPath=new Vector3(egress[0].GetSingle(),egress[1].GetSingle(),egress[2].GetSingle());
        (string title,Vector3 target,System.Func<Vector3,bool>? stayOn)[] route=[
            ("Kulsum porch to roadside L300",vanSide,null),
            ("L300 to original south passage",square,null),
            ("through south passage",ridge,Breach),
            ("ridge to upper slope",Rim(s03),null),
            ("down upper slope S03",Foot(s03),p=>Grade(s03,p)),
            ("middle terrace to lower slope",Rim(s08),null),
            ("down lower slope S08",Foot(s08),p=>Grade(s08,p)),
            ("near towpath to principal bridge",Mouth(principal,false),Near),
            ("across principal bridge",Mouth(principal,true),p=>Bridge(principal,p)),
            ("far path to survey limit",endOfPath,Far),
            ("far path to service bridge without recrossing",Mouth(service,true),Far),
            ("back across service bridge",Mouth(service,false),p=>Bridge(service,p)),
            ("near towpath back to lower slope",Foot(s08),Near),
            ("up lower slope S08",Rim(s08),p=>Grade(s08,p)),
            ("middle terrace to upper slope",Foot(s03),null),
            ("up upper slope S03",Rim(s03),p=>Grade(s03,p)),
            ("ridge back to south passage",ridge,null),
            ("return through south passage",square,Breach),
            ("return to roadside L300",vanSide,null)
        ];
        var map=GetWorld3D().NavigationMap;
        var from=doorstep;
        int passed=0;
        float length=0f;
        foreach(var (title,target,stayOn) in route){
            var path=NavigationServer3D.MapGetPath(map,from,target,true);
            bool ok=path.Length>1&&path[0].DistanceTo(from)<.49f&&path[^1].DistanceTo(target)<.49f;
            Vector3? drift=null;
            float legLength=0f;
            for(int i=1;i<path.Length&&ok;i++){
                var a=path[i-1];var b=path[i];
                float span=a.DistanceTo(b);
                legLength+=span;
                if(stayOn is null)continue;
                int n=System.Math.Max(1,(int)Mathf.Ceil(span/.2f));
                for(int j=0;j<=n;j++){
                    var p=a.Lerp(b,j/(float)n);
                    if(stayOn(p))continue;
                    ok=false;drift=p;break;
                }
            }
            if(ok){
                GD.Print($"ACT1_ITINERARY PASS {title}, nav distance {legLength:F2}m");
                passed++;length+=legLength;
            }else{
                GD.Print($"ACT1_ITINERARY FAIL {title}, planned {from} to {target}, actual {path.FirstOrDefault()} to {path.LastOrDefault()}, left intended corridor at {drift?.ToString()??"n/a"}");
            }
            from=target;
        }
        Expect(passed==route.Length,$"Act I Kulsum–L300–both bridges–L300 nav itinerary {passed}/{route.Length}, {length:F1}m");
        // Reaching the survey waypoint does not open a transition beyond the guard.
        var eye=endOfPath+Vector3.Up*.66f;
        using var ray=PhysicsRayQueryParameters3D.Create(eye,eye+Vector3.Back*2f,1);
        var guard=GetWorld3D().DirectSpaceState.IntersectRay(ray);
        Expect(guard.Count>0&&Mathf.Abs(guard["position"].AsVector3().Z-100f)<.12f,
            "Act I far path retains the closed boundary beyond its survey waypoint");
    }
}
