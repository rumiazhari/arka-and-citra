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

    private void CheckEnvelope()
    {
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
        Expect(poleBases.All(p=>plots.Values.All(poly=>!Geometry2D.IsPointInPolygon(p,poly) &&
            Enumerable.Range(0,4).All(i=>Geometry2D.GetClosestPointToSegment(p,poly[i],poly[(i+1)%4]).DistanceTo(p)>.15f))),
            "pole stems clear building shells");

        // Sweep the playable capsule through the threshold. Wide shop openings may
        // share a bay with a counter, so allow a route to either side of centre.
        using var shape=new CapsuleShape3D{Radius=.265f,Height=1.72f};
        using var query=new PhysicsShapeQueryParameters3D{Shape=shape,Exclude=[walker.GetRid()]};
        var space=GetWorld3D().DirectSpaceState;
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
