using Godot;
using System.Collections.Generic;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly List<(Lot lot,float a,float b)> bridges=new();
    private readonly List<(Lot owner,string name,Vector2[] plan)> extensions=new();
    private void RecordProjection(Lot owner,string name,float left,float right,float start,float end)
    {
        Vector2 Project(float x,float z){
            var point=owner.Point(x,0,z);
            return new(point.X,point.Z);
        }
        extensions.Add((owner,name,[Project(left,start),Project(right,start),Project(right,end),Project(left,end)]));
    }

    private readonly List<(Lot lot,int floor,float a,float b,float left,float right)> openings=new();
    private void CheckShells()
    {
        Expect(skirts.Count==(lots.Count+riverLots.Count)*2 && skirts.All(s=>{
            float door=s.owner.Entry(0), half=s.owner.Id.StartsWith("ACT1-RB-")?RiverCatalogue.Modules.Single(p=>p.Id==s.owner.Id).Opening/2:s.owner.Shop?s.owner.W*.37f:.63f;
            return s.left>=.2f && s.right<=s.owner.W-.2f &&
                (s.right<=door-half-.08f || s.left>=door+half+.08f);
        }),"dado returns clear all door reveals");
        int levels=lots.Sum(l=>l.Floors);
        int failures=0;
        using var ray=new PhysicsRayQueryParameters3D{Exclude=[walker.GetRid()]};
        var space=GetWorld3D().DirectSpaceState;
        foreach(var (lot,floor,a,b,left,right) in openings){
            bool Blocked(float x,float y){
                ray.From=lot.Point(x,floor*Rise+y,.116f);
                ray.To=lot.Point(x,floor*Rise+y,-.165f);
                return space.IntersectRay(ray).Count!=0;
            }
            float centre=(a+b)/2;
            bool shop=lot.Shop && floor==0;
            bool valid=a>.2f && b<lot.W-.2f && b-a>1.14f &&
                !Blocked(centre,1.44f) && !Blocked(centre,2.08f) && Blocked(centre,2.34f) &&
                Blocked(a-.104f,1.23f) && Blocked(b+.104f,1.23f) &&
                (shop || (left>.32f && right<lot.W-.32f && right-left>.74f &&
                (right<=a-.25f || left>=b+.25f) && Blocked((left+right)/2,1.55f)));
            if(!valid){
                GD.Print($"Opening issue {lot.Id} floor {floor} door {a}..{b} window {left}..{right}");
                failures++;
            }
        }
        Expect(openings.Count==levels && failures==0,$"jamb, head and window collision checks {levels-failures}/{levels}");
        Expect(bridges.Count==lots.Count-1 && bridges.All(b=>b.a>0 && b.b<b.lot.W && b.b-b.a>=1.4f &&
            Mathf.IsEqualApprox((b.a+b.b)/2,b.lot.Entry(0))),"drain covers centred on entries");
        Expect(leaders.Count==levels+riverLots.Sum(l=>l.Floors) && leaders.All(run=>run.parent.GlobalPosition.IsEqualApprox(run.lot.Point(0,run.level*Rise,0))),
            "downpipes share the supporting storey transform");
        Expect(gutters.Count>lots.Count && gutters.All(g=>g.high.Y>g.low.Y &&
            g.low.DistanceTo(g.high)/(g.hangers-1)<.79f && g.roof.IsInsideTree()),
            $"roof falls and bracket spacing on {gutters.Count} troughs");
        // Test each sagging chord, including a margin for wind, against built balconies.
        int conflicts=0;
        foreach(var (lot,name,plan) in extensions){
            if(name!="balcony")continue;
            Vector3 Local(Vector2 p)=>lot.Root.ToLocal(new(p.X,0,p.Y));
            var box=new Aabb(Local(plan[0]),Vector3.Zero).Expand(Local(plan[2]))
                .Expand(Local(plan[2])+Vector3.Up*(lot.Floors*Rise)).Grow(.07f);
            foreach(var (a,b) in wireSegments){
                if(!box.IntersectsSegment(lot.Root.ToLocal(a),lot.Root.ToLocal(b)))continue;
                GD.Print($"Span enters {lot.Id} gallery {a}");
                conflicts++;
            }
        }
        Expect(wireSegments.Count==615 && conflicts==0,$"sagging utility chords clear balcony envelopes {wireSegments.Count}");
        Expect(roadFronts==35,$"Jalan district frontages {roadFronts}");
        foreach(var lot in lots.Where(l=>l.Terrace)){
            bool clear=true;
            for(int j=0;j<=10;j++){
                ray.From=lot.Point(.74f,lot.Floors*Rise+.044f,-Start-Run*j/10);
                ray.To=ray.From+Vector3.Up*2.05f;
                clear&=space.IntersectRay(ray).Count==0;
            }
            var rack=lot.Cap.GetNodeOrNull<Node3D>("PanelSurya");
            var tarp=lot.Cap.GetNodeOrNull<Node3D>("RainShelter");
            if(rack!=null && tarp!=null){
                foreach(var post in tarp.GetChildren().OfType<StaticBody3D>()){
                    var q=rack.ToLocal(post.GlobalPosition);
                    clear&=Mathf.Abs(q.X)>.80f || Mathf.Abs(q.Z)>.49f;
                }
            }
            Expect(clear,$"{lot.Id} terrace stair and rack clearance");
        }
    }

    private void CheckEnvelope()
    {
        CheckShells();
        var plots=lots.ToDictionary(l=>l,l=>l.Plot);
        int clashes=0;
        foreach(var (owner,name,plan) in extensions){
            foreach(var (other,footprint) in plots){
                if(other==owner || HasSeparatingEdge(plan,footprint) || HasSeparatingEdge(footprint,plan))continue;
                clashes++;
                GD.Print($"Intrusion {owner.Id} {name} into {other.Id}");
            }
            if(name=="wash court" && roadSurvey.Any(road=>Geometry2D.IntersectPolygons(road,plan).Count>0)){
                clashes++;
                GD.Print($"Wash court over road {owner.Id}");
            }
        }
        Expect(extensions.Count>70 && clashes==0,$"exterior projections clear neighbouring plots {extensions.Count}");
        Expect(trunks.Count>0 && trunks.All(p=>plots.Values.All(poly=>!Geometry2D.IsPointInPolygon(p,poly) &&
            Enumerable.Range(0,4).All(i=>Geometry2D.GetClosestPointToSegment(p,poly[i],poly[(i+1)%4]).DistanceTo(p)>.22f))),
            "tree collider corners clear surveyed foundations");
        Expect(poleBases.All(p=>plots.Values.All(poly=>!Geometry2D.IsPointInPolygon(p,poly) &&
            Enumerable.Range(0,4).All(i=>Geometry2D.GetClosestPointToSegment(p,poly[i],poly[(i+1)%4]).DistanceTo(p)>.15f))),
            "pole stems clear building shells");

        // Sweep the playable capsule through the threshold. Wide shop openings may
        // share a bay with a counter, so allow a route to either side of centre.
        using var shape=new CapsuleShape3D{Radius=.265f,Height=1.72f};
        using var query=new PhysicsShapeQueryParameters3D{Shape=shape,Exclude=[walker.GetRid()]};
        var space=GetWorld3D().DirectSpaceState;
        int parkedClear=0;
        foreach(var vehicle in parked.Select(v=>v.body).Concat(streetBikes)){
            var body=vehicle.GetChildren().OfType<StaticBody3D>().Single();
            var box=(BoxShape3D)body.GetChild<CollisionShape3D>(0).Shape;
            // Leave the ground contact plane out of the query.
            using var hull=new BoxShape3D{Size=box.Size-Vector3.Up*.08f};
            using var test=new PhysicsShapeQueryParameters3D{
                Shape=hull,Transform=body.GlobalTransform,Exclude=[body.GetRid()]};
            var hits=space.IntersectShape(test);
            if(hits.Count==0)parkedClear++;
            else foreach(var hit in hits)
                GD.Print($"Parking conflict {vehicle.GlobalPosition} vs {((Node3D)hit["collider"].AsGodotObject()).GlobalPosition}");
        }
        Expect(parkedClear==7,$"parked street vehicle bodies clear static obstacles {parkedClear}/7");
        int clear=0;
        foreach(var lot in lots){
            bool Pass(float offset){
                float x=lot.Entry(0)+offset;
                query.Transform=new(lot.Root.GlobalBasis,lot.Point(x,.98f,.78f));
                query.Motion=Vector3.Zero;
                if(space.IntersectShape(query,1).Count>0)return false;
                query.Motion=lot.Root.GlobalBasis*new Vector3(0,0,-1.38f);
                var travel=space.CastMotion(query);
                return travel.Length==2 && travel[0]>=.999f;
            }
            if(Pass(0) || lot.Shop && (Pass(.52f)||Pass(-.52f)))clear++;
            else GD.Print($"Blocked threshold {lot.Id}");
        }
        Expect(clear==lots.Count,$"frontage capsule sweeps {clear}/{lots.Count}");
    }
}
