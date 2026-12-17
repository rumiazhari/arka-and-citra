using Godot;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Exercise the actual collision world in the physics tick after the bake.
    private void CheckInteriors()
    {
        var domestic=lots.Where(l=>!l.Shop || l.Floors>1).ToArray();
        Expect(domestic.All(l=>homes.Count(h=>h.Lot==l)==l.Floors &&
               bays.Count(b=>b.Owner==l && b.Wet)==1 &&
               bays.Count(b=>b.Owner==l && !b.Wet)==Mathf.Max(1,l.Floors-1) &&
               approaches.Any(a=>a.Lot==l && a.Use=="Bak cuci") &&
               approaches.Any(a=>a.Lot==l && a.Use=="Kompor")),
               $"sleep, wash and cooking provision across {domestic.Length} homes");
        Expect(homes.All(plan=>{
            if(plan.Bedroom is not {} bed)return true;
            // Only the explicitly authored upper layouts start sooner; their actual
            // capsule routes and exterior-stair interfaces are tested separately.
            bool fittedUpper=plan.Level==1 && (plan.Lot.Id is "ACT1-RB-10" or "ACT1-RB-12" or "ACT1-RB-19");
            float start=plan.Bath is {} bath?bath.Left+bath.Width:fittedUpper?2.28f:2.48f;
            float grossAisle=bed.Width-plan.BedWidth;
            float minimum=plan.Level==1&&(plan.Lot.Id is "ACT1-RB-10" or "ACT1-RB-19")?.90f:1.05f;
            bool pass=bed.Left>=start && bed.Left+bed.Width<=plan.Lot.W-.14f &&
                      grossAisle>=minimum && bed.Depth>=2.9f;
            if(!pass)GD.Print($"Bedroom envelope {plan.Lot.Id} floor {plan.Level}: return={bed.Left:F2}, gross aisle={grossAisle:F2}, depth={bed.Depth:F2}");
            return pass;
        }),"bedroom envelopes clear wet bays and stair returns");
        Expect(bays.All(b=>{
            float half=b.Leaf.GetChildren().OfType<StaticBody3D>().Single().GetChild<CollisionShape3D>(0).Shape is BoxShape3D box
                ?box.Size.X/2:float.PositiveInfinity;
            return b.Shut.X-half>=.15f && b.Open.X+half<=b.Width && b.Open.X-b.Shut.X>=2*half;
        }),"door leaves park fully clear of the opening within the return wall");
        var saved=walker.Position;
        var map=GetWorld3D().NavigationMap;
        bool Route(Vector3 goal,string label){
            // A route from the clinic to a high floor can explore almost
            // the entire settlement before finding the last stair return.
            using var query=new NavigationPathQueryParameters3D{
                Map=map,StartPosition=saved,TargetPosition=goal,PathSearchMaxPolygons=65536
            };
            using var result=new NavigationPathQueryResult3D();
            NavigationServer3D.QueryPath(query,result);
            var path=result.Path;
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
        foreach(var a in approaches.Where(a=>lots.Contains(a.Lot))){
            string label=$"{a.Lot.Id} {a.Use}";
            if(Route(a.Point,label) && Walk(a.Point,a.Point,label))service++;
        }
        Expect(service==approaches.Count(a=>lots.Contains(a.Lot)) && approaches.Count>0,$"fixture approaches {service}/{approaches.Count(a=>lots.Contains(a.Lot))}");
        int thresholds=0;
        foreach(var plan in homes.Where(h=>lots.Contains(h.Lot))){
            var lot=plan.Lot;
            float x=lot.Entry(plan.Level),y=plan.Level*Rise;
            var start=lot.Point(x,y,plan.Level==0?.53f:.23f);
            var end=lot.Point(x,y,-.92f);
            if(Walk(start,end,lot.Id) && Route(end,lot.Id))thresholds++;
        }
        Expect(thresholds==homes.Count(h=>lots.Contains(h.Lot)),$"domestic lane and balcony entries {thresholds}/{homes.Count(h=>lots.Contains(h.Lot))}");
        int returns=0,upper=0;
        foreach(var plan in homes.Where(h=>h.Level>0 && lots.Contains(h.Lot))){
            var lot=plan.Lot;
            float y=plan.Level*Rise;
            // A walker must turn off the landing, pass the bed wall and
            // reach the next stair without ducking into a private room.
            var landing=lot.Point(.73f,y,-Start-Run-.54f);
            var rear=lot.Point(1.92f,y,-Start-Run-.54f);
            var front=lot.Point(1.92f,y,-.78f);
            upper++;
            if(Walk(landing,rear,lot.Id) && Walk(rear,front,lot.Id) &&
                Walk(front,lot.Point(.73f,y,-.78f),lot.Id))returns++;
        }
        Expect(returns==upper && upper>0,$"upper stair return aisles {returns}/{upper}");
        CheckStairClearance();
        int entries=0,cutaways=0;
        foreach(var bay in bays.Where(b=>lots.Contains(b.Owner))){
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
        Expect(entries==bays.Count(b=>lots.Contains(b.Owner)),$"clear room entries and bedside aisles {entries}/{bays.Count(b=>lots.Contains(b.Owner))}");
        Expect(cutaways==bays.Count(b=>lots.Contains(b.Owner)),$"isometric and first-person room visibility {cutaways}/{bays.Count(b=>lots.Contains(b.Owner))}");
        walker.Position=saved;
        FrameWalk();
    }

    private void CheckStairClearance()
    {
        using var volume=new BoxShape3D();
        using var query=new PhysicsShapeQueryParameters3D{
            Shape=volume,Exclude=[walker.GetRid()]
        };
        int clear=0,total=0,guards=0;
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
                if(level==flights-1){
                    var landing=new Transform3D(lot.Root.GlobalBasis,lot.Point(.73f,(level+1)*Rise+.01f,-.78f));
                    if(walker.TestMove(landing,-lot.Root.GlobalBasis.Z*.75f))guards++;
                    else GD.Print($"Missing stair guard {lot.Id}");
                }
                total++;
                if(Free(.73f,0,Start-.54f,.84f) && Free(.73f,Rise,Start+Run+.54f,.84f)
                   && Enumerable.Range(0,43).All(i=>Free(.73f,Rise*i/42,Start+Run*i/42,.055f)))clear++;
            }
        }
        Expect(guards==lots.Count(l=>l.Floors>1 || l.Terrace),$"terminal stair guards {guards}");
        Expect(clear==total && total>0,$"stair and landing clearance {clear}/{total}");
    }

    // The physics server receives static-body moves on the next tick.
    private void CheckDoorMotion(int phase)
    {
        var saved=walker.Position;
        Cutaway(saved,true);
        int passed=0;
        foreach(var bay in bays.Where(b=>lots.Contains(b.Owner))){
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
                Cutaway(walker.Position);
                safe &= bay.DoorBase.IsVisibleInTree() && !bay.Screen.IsVisibleInTree();
                SlideDoor();
                safe &= bay.Leaf.Position==bay.Open && !bay.DoorBase.IsVisibleInTree();
                Cutaway(walker.Position,true);
            }else safe=!Blocked();
            if(safe)passed++;
            else GD.Print($"Door test failed {bay.Owner.Id} {bay.Floor.GetPath()}");
        }
        string stage=phase switch{0=>"sweep guard and close",1=>"closed collision and inside release",_=>"clear passage after reopening"};
        Expect(passed==bays.Count(b=>lots.Contains(b.Owner)),$"door {stage} {passed}/{bays.Count(b=>lots.Contains(b.Owner))}");
        walker.Position=saved;
        FrameWalk();
    }

    // Run the production controller and both cameras across representative
    // thresholds, including the shortest single house and stacked landings.
    private RoomBay[] crossings=[];
    private int crossed;
    private Vector3 WalkThresholds(int tick)
    {
        if(tick==0)crossings=bays.Where(b=>b.Owner.Id is
            "Serambi" or "Kulsum" or "DapurBarat" or "Kost" or "Pojok" or "Kios" or "Jahit").ToArray();
        int index=tick/60,step=tick%60;
        if(step==0 && index>0)Arrived(crossings[index-1],false);
        if(index==crossings.Length){
            Expect(crossed==crossings.Length*2 && crossed>0,$"live room crossings {crossed}/{crossings.Length*2}");
            GD.Print($"P03_SMOKE_RESULT:{(failures==0?"PASS":"FAIL")} failures={failures}");
            EndWorldRun(failures==0?0:1);
            return Vector3.Zero;
        }
        void Arrived(RoomBay room,bool inside){
            var p=room.Screen.ToLocal(walker.Position)-room.Shut;
            bool visible=room.Screen.IsVisibleInTree();
            if((inside?p.Z<-.53f:p.Z>.53f) && Mathf.Abs(p.X)<.1f && Mathf.Abs(p.Y)<.08f
               && walker.IsOnFloor() && (!inside || visible==firstPerson))crossed++;
            else GD.Print($"Crossing failed {room.Owner.Id} wet={room.Wet} inside={inside} eye={firstPerson} local={p}");
        }
        var bay=crossings[index];
        if(step==0){
            walker.Position=bay.Screen.ToGlobal(bay.Shut+new Vector3(0,.012f,.65f));
            walker.Velocity=Vector3.Zero;
            SetFirstPerson(index%2==0);
        }
        if(step==30){
            Arrived(bay,true);
            SetFirstPerson(!firstPerson);
        }
        int sign=step<30?1:-1;
        if(!firstPerson)return -bay.Floor.GlobalBasis.Z*sign;
        lookYaw=Mathf.Atan2(bay.Floor.GlobalBasis.Z.X,bay.Floor.GlobalBasis.Z.Z);
        return FirstPersonDirection(sign,0);
    }
}
