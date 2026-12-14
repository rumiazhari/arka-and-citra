using Godot;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Exercise the actual collision world in the physics tick after the bake.
    private void CheckInteriors()
    {
        var saved=walker.Position;
        var map=GetWorld3D().NavigationMap;
        bool Route(Vector3 goal,string label){
            var path=NavigationServer3D.MapGetPath(map,saved,goal,true);
            if(path.Length>0 && path[^1].DistanceTo(goal)<.25f)return true;
            GD.Print($"Interior route miss {label} goal={goal} end={path.LastOrDefault()}");
            return false;
        }
        // Use the live player capsule including its feet and head. A small
        // lift excludes the floor and the crest of the wet-room sill.
        bool Walk(Vector3 start,Vector3 end,string label){
            var from=new Transform3D(Basis.Identity,start+Vector3.Up*.074f);
            using var hit=new KinematicCollision3D();
            if(!walker.TestMove(from,end-start,hit,.002f,true))return true;
            GD.Print($"Collision {((Node3D)hit.GetCollider()).GetPath()} at {hit.GetPosition()}");
            GD.Print($"Interior capsule blocked {label} from={start} to={end}");
            return false;
        }
        int service=0;
        foreach(var a in approaches){
            string label=$"{a.Lot.Id} {a.Use}";
            if(Route(a.Point,label) && Walk(a.Point,a.Point,label))service++;
        }
        Expect(service==approaches.Count && approaches.Count>0,$"fixture approaches {service}/{approaches.Count}");
        int thresholds=0;
        foreach(var plan in homes){
            var lot=plan.Lot;
            float x=lot.Entry(plan.Level),y=plan.Level*Rise;
            var start=lot.Point(x,y,plan.Level==0?.53f:.23f);
            var end=lot.Point(x,y,-.92f);
            if(Walk(start,end,lot.Id) && Route(end,lot.Id))thresholds++;
        }
        Expect(thresholds==homes.Count,$"domestic lane and balcony entries {thresholds}/{homes.Count}");
        CheckStairClearance();
        int entries=0,cutaways=0;
        foreach(var bay in bays){
            var label=$"{bay.Owner.Id} {bay.Floor.Name} y={bay.Floor.GlobalPosition.Y}";
            Vector3 At(float distance)=>bay.Screen.ToGlobal(bay.Shut+Vector3.Back*distance);
            var inside=At(-.64f);
            var outside=At(.64f);
            var use=bay.Wet?inside:bay.Floor.ToGlobal(new(bay.Shut.X,0,1.12f));
            if(Route(outside,label) && Route(use,label) && Walk(outside,use,label))entries++;

            walker.Position=inside;
            Cutaway(inside);
            bool hidden=!bay.Screen.IsVisibleInTree() && bay.Floor.IsVisibleInTree();
            Cutaway(inside,true);
            if(hidden && bay.Screen.IsVisibleInTree())cutaways++;
        }
        Expect(entries==bays.Count,$"clear room entries and bedside aisles {entries}/{bays.Count}");
        Expect(cutaways==bays.Count,$"isometric and first-person room visibility {cutaways}/{bays.Count}");
        walker.Position=saved;
        FrameWalk();
    }

    private void CheckStairClearance()
    {
        using var volume=new BoxShape3D();
        using var query=new PhysicsShapeQueryParameters3D{
            Shape=volume,Exclude=[walker.GetRid()]
        };
        int clear=0,total=0;
        foreach(var lot in lots){
            int flights=lot.Floors-1+(lot.Terrace?1:0);
            for(int level=0;level<flights;level++){
                // Check both turning pads, then a 2 m high section across
                // the walking line every 10 cm along the inclined collider.
                bool Free(float x,float rise,float depth,float length){
                    volume.Size=new(.84f,2,length);
                    var p=lot.Point(x,level*Rise+rise+1.04f,-depth);
                    query.Transform=new(lot.Root.GlobalBasis,p);
                    var hits=GetWorld3D().DirectSpaceState.IntersectShape(query,1);
                    if(hits.Count==0)return true;
                    var hit=hits[0]["collider"].As<Node3D>();
                    GD.Print($"Headroom {lot.Id} floor {level} depth {depth:F2} {hit.GetPath()}");
                    return false;
                }
                total++;
                if(Free(.73f,0,Start-.54f,.84f) && Free(.73f,Rise,Start+Run+.54f,.84f)
                   && Enumerable.Range(0,43).All(i=>Free(.73f,Rise*i/42,Start+Run*i/42,.055f)))clear++;
            }
        }
        Expect(clear==total && total>0,$"stair and landing clearance {clear}/{total}");
    }

    // The physics server receives static-body moves on the next tick.
    private void CheckDoorMotion(int phase)
    {
        var saved=walker.Position;
        Cutaway(saved,true);
        int passed=0;
        foreach(var bay in bays){
            Vector3 At(float distance)=>bay.Screen.ToGlobal(bay.Shut+Vector3.Back*distance);
            bool Blocked()=>walker.TestMove(new Transform3D(Basis.Identity,At(.64f)+Vector3.Up*.08f),
                At(-.64f)-At(.64f),null,.002f,true);
            bool safe;
            if(phase==0){
                walker.Position=At(.14f);
                SlideDoor();
                safe=bay.Leaf.Position==bay.Open;
                walker.Position=At(.64f);
                SlideDoor();
                safe &= bay.Leaf.Position==bay.Shut;
            }else if(phase==1){
                safe=Blocked();
                walker.Position=At(-.292f);
                SlideDoor();
                safe &= bay.Leaf.Position==bay.Open;
            }else safe=!Blocked();
            if(safe)passed++;
            else GD.Print($"Door test failed {bay.Owner.Id} {bay.Floor.GetPath()}");
        }
        string stage=phase switch{0=>"sweep guard and close",1=>"closed collision and inside release",_=>"clear passage after reopening"};
        Expect(passed==bays.Count,$"door {stage} {passed}/{bays.Count}");
        walker.Position=saved;
        FrameWalk();
    }
}
