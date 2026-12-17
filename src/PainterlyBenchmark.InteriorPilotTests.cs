using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Navigation is baked with the sliders parked open. Separately verify live
    // door handler and blocking physics in CheckInteriorPilotDoors (ticks 7–9).
    private bool PilotNav(Vector3 from,Vector3 to,out Vector3[] path){
        path=NavigationServer3D.MapGetPath(GetWorld3D().NavigationMap,from,to,true);
        bool Near(Vector3 wanted,Vector3 actual)=>
            new Vector2(wanted.X-actual.X,wanted.Z-actual.Z).Length()<.26f&&Mathf.Abs(wanted.Y-actual.Y)<.18f;
        return path.Length>1&&Near(from,path[0])&&Near(to,path[^1]);
    }
    private bool PilotWalk(CharacterBody3D probe,string label,Vector3[] route,bool precise){
        if(route.Length<2)return false;
        // Only initialize at the start. Never reset between rooms or on return.
        probe.GlobalPosition=route[0]+Vector3.Up*.035f;
        probe.Velocity=Vector3.Zero;
        for(int i=1;i<route.Length;i++){
            var target=route[i];
            int limit=90+(int)(probe.GlobalPosition.DistanceTo(target)*50f);
            bool arrived=false;
            for(int j=0;j<limit;j++){
                var delta=target-probe.GlobalPosition;
                var flat=new Vector3(delta.X,0,delta.Z);
                var dist=flat.Length();
                bool endpoint=precise||i==route.Length-1;
                if(dist<(endpoint?.055f:.075f)&&Mathf.Abs(delta.Y)<(endpoint?.094f:.18f)&&probe.IsOnFloor()){
                    arrived=true;
                    break;
                }
                probe.Velocity=flat.Normalized()*Mathf.Min(2.65f,60f*dist)+
                    Vector3.Up*(probe.IsOnFloor()?-.1f:probe.Velocity.Y-.3f);
                probe.MoveAndSlide();
            }
            if(arrived)continue;
            var last=probe.GetLastSlideCollision();
            var hit=last?.GetCollider() as Node3D;
            GD.Print($"PILOT_WALK_FAIL {label} point {i}: want {target}, got {probe.GlobalPosition}, floor={probe.IsOnFloor()}, collider={hit?.GetPath().ToString()??"none"}");
            return false;
        }
        return true;
    }
    private bool PilotSupported(Node3D interior,Vector3 feet){
        var space=GetWorld3D().DirectSpaceState;
        using var ray=PhysicsRayQueryParameters3D.Create(feet+Vector3.Up*.23f,feet-Vector3.Up*.13f,1);
        var hit=space.IntersectRay(ray);
        return hit.Count>0&&Mathf.Abs(hit["position"].AsVector3().Y-feet.Y)<.085f&&
            hit["collider"].AsGodotObject() is Node3D body&&(body==interior||interior.IsAncestorOf(body));
    }
    private void CheckInteriorPilotPaths(){
        var old=RiverCatalogue.Modules.Where(p=>p.Open).Select(p=>p.Number);
        Expect(old.SequenceEqual(new[]{1,4,7,8,11,16,17,24}),"pilot retains eight original published interiors");
        var pilots=RiverCatalogue.Modules.Where(p=>p.Enterable&&!p.Open).Select(p=>p.Number);
        Expect(pilots.SequenceEqual(new[]{2,5,6,9,10,12,13,14,15,19,20,21,22,25,26,27,28}),"exact historic-pilot, batch 2 and standard-home surveyed access IDs");
        var probe=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,FloorSnapLength=walker.FloorSnapLength,
            FloorMaxAngle=walker.FloorMaxAngle,FloorConstantSpeed=walker.FloorConstantSpeed};
        var capsule=walker.GetChildren().OfType<CollisionShape3D>().Single();
        probe.AddChild(new CollisionShape3D{Shape=capsule.Shape,Transform=capsule.Transform});
        AddChild(probe);
        try{
            bool SamePoint(Vector3 a,Vector3 b)=>a.DistanceTo(b)<.004f;
            Vector3[] Loop(Vector3[] pts)=>pts.Concat(pts.Reverse().Skip(1)).ToArray();
            void CheckManual(string label,Node3D supportedBy,Vector3[] pts,int supportStart){
                if(pts.Length<2){Expect(false,$"{label}: authored route points");return;}
                bool nav=PilotNav(pts[0],pts[^1],out _) && PilotNav(pts[^1],pts[0],out _);
                Expect(nav,$"{label}: baked nav both ways");
                Expect(pts.Skip(supportStart).All(p=>PilotSupported(supportedBy,p)),$"{label}: walk points supported by interior floor");
                Expect(PilotWalk(probe,label,Loop(pts),true),$"{label}: capsule out and back without relocation");
            }
            void CheckBaked(string label,Node3D supportedBy,params Vector3[] pts){
                bool nav=true;
                var outbound=new System.Collections.Generic.List<Vector3>{pts[0]};
                var inbound=new System.Collections.Generic.List<Vector3>();
                bool Append(System.Collections.Generic.List<Vector3> route,Vector3 from,Vector3 to){
                    if(!PilotNav(from,to,out var path)){
                        GD.Print($"PILOT_NAV_FAIL {label} {from} to {to}, path ended at {path.LastOrDefault()}");
                        return false;
                    }
                    foreach(var p in path.Append(to)){
                        if(route.Count==0||!SamePoint(route[^1],p))route.Add(p);
                    }
                    return true;
                }
                for(int i=1;i<pts.Length;i++)nav&=Append(outbound,pts[i-1],pts[i]);
                for(int i=pts.Length-1;i>0;i--)nav&=Append(inbound,pts[i],pts[i-1]);
                Expect(nav,$"{label}: baked nav through all waypoints both ways");
                Expect(PilotSupported(supportedBy,pts[^1]),$"{label}: destination on the intended interior floor");
                if(nav)Expect(PilotWalk(probe,label,outbound.Concat(inbound).ToArray(),false),$"{label}: capsule out and back without relocation");
            }

            var shore=shorePilot;
            if(shore is null)Expect(false,"Kali-1-20 built pilot house and door");
            else{
                Expect(shore.Door.Position.IsEqualApprox(shore.Open),"Kali-1-20 door parked open for nav bake");
                Vector3 World(Vector3 p)=>shore.Plan.ToGlobal(p);
                var entry=new[]{World(shore.Lane),World(shore.Toe),World(shore.Landing),World(shore.Entry)};
                CheckManual("Kali-1-20 bedside",shore.Plan,[..entry,World(shore.Bedside)],3);
                CheckManual("Kali-1-20 table side",shore.Plan,[..entry,World(shore.TableSide)],3);
            }

            foreach(int number in new[]{6,9}){
                var plan=RiverCatalogue.Modules.Single(p=>p.Number==number);
                var lot=riverLots.Single(l=>l.Id==plan.Id);
                Vector3 Point(float x,float y,float z)=>lot.Point(x,y,z);
                var start=Point(plan.Entry,-plan.Lift,plan.Landing+plan.Run+.25f);
                var lip=Point(plan.Entry,0,plan.Landing-.14f);
                var inside=Point(plan.Entry,0,-.58f);
                CheckManual($"{lot.Id} exterior stair to interior",lot.Root,[start,lip,inside],1);
                var wet=bays.SingleOrDefault(b=>b.Owner==lot&&b.Wet);
                var bed=bays.SingleOrDefault(b=>b.Owner==lot&&!b.Wet);
                Expect(wet is not null&&bed is not null,$"{lot.Id}: one bedroom and one WC");
                if(wet is not null)
                    CheckBaked($"{lot.Id} ground WC",lot.Root,inside,wet.Screen.ToGlobal(wet.Shut+Vector3.Forward*.62f));
                if(bed is not null){
                    var stand=bed.Floor.ToGlobal(new Vector3(bed.Shut.X,0,1.12f));
                    float expectedY=number==9?Rise:0f;
                    Expect(Mathf.Abs(lot.Root.ToLocal(stand).Y-expectedY)<.035f,$"{lot.Id} bed on designed floor {expectedY/Rise:F0}");
                    if(number==9){
                        var stairBase=Point(.73f,0,-.85f);
                        var stairHead=Point(.73f,Rise,-6.05f);
                        var upperAisle=Point(1.89f,Rise,-6.05f);
                        CheckManual($"{lot.Id} upper landing and return",lot.Root,[stairBase,stairHead,upperAisle],1);
                        CheckBaked($"{lot.Id} upper bedside",lot.Root,inside,stairBase,stairHead,upperAisle,stand);
                    }else CheckBaked($"{lot.Id} ground bedside",lot.Root,inside,stand);
                }
            }

            Expect(mckRoutes.Count==1&&mckRoutes[0].lot.Id=="ACT1-RB-25","RB25 only communal MCK pilot");
            if(mckRoutes.Count==1&&mckRoutes[0].lot.Id=="ACT1-RB-25"){
                var mck=mckRoutes[0];
                Expect(mck.wash.Length==6,"RB25 distinct entrance, wash and bathing stands");
                var design=RiverCatalogue.Modules.Single(p=>p.Number==25);
                var publicLane=mck.lot.Point(design.Entry,-design.Lift,design.Landing+design.Run+.25f);
                if(mck.wash.Length==6){
                    CheckManual("RB25 wash",mck.lot.Root,[publicLane,..mck.wash.Take(3)],2);
                    CheckManual("RB25 bathing",mck.lot.Root,[publicLane,..mck.wash],2);
                }
                Expect(mck.booths.Length==2,"RB25 two separate toilet booths");
                if(mck.booths.Length==2)for(int i=0;i<2;i++){
                    if(mck.booths[i].Length!=4){Expect(false,$"RB25 booth {i+1} approach and stand");continue;}
                    // Enter from exterior door through the hall, not from a teleported booth start.
                    if(mck.wash.Length>=4)
                        CheckManual($"RB25 WC {i+1}",mck.lot.Root,
                            [publicLane,..mck.wash.Take(4),..mck.booths[i].Skip(1)],2);
                }
            }
            CheckInteriorBatch2Paths(CheckManual,CheckBaked);
            CheckStandardHomePaths(CheckManual,CheckBaked);
            CheckShoreCohortAPaths(CheckManual);
            CheckShoreCohortBPaths(CheckManual);
            CheckShoreCohortCDPaths(CheckManual);
            CheckFinalResidentialPaths(CheckManual,CheckBaked);
            CheckDenseBatch2ResidencePaths(CheckManual);
        }finally {probe.QueueFree();}
    }

    // Stock E dispatch calls SlideDoor. Checking mode blocks external inputs,
    // so exercise the same handler, not a key event or invented story trigger.
    private void CheckInteriorPilotDoors(int stage){
        var saved=walker.GlobalPosition;
        void Interact(Vector3 p){
            walker.GlobalPosition=p;
            Cutaway(p,true);
            SlideDoor();
        }
        bool HitsDoor(Node3D leaf,Vector3 from,Vector3 to){
            using var report=new KinematicCollision3D();
            if(!walker.TestMove(new Transform3D(Basis.Identity,from+Vector3.Up*.082f),to-from,report,.002f,true))return false;
            return report.GetCollider() is Node3D hit&&(hit==leaf||leaf.IsAncestorOf(hit));
        }
        bool Clear(Vector3 from,Vector3 to)=>!walker.TestMove(
            new Transform3D(Basis.Identity,from+Vector3.Up*.082f),to-from,null,.002f,true);
        try{
            if(shorePilot is {} shore){
                var inside=shore.Plan.ToGlobal(shore.Entry);
                var outside=shore.Plan.ToGlobal(shore.Landing);
                if(stage==0){
                    Interact(inside+Vector3.Up*2.5f);
                    Expect(shore.Door.Position.IsEqualApprox(shore.Open),"Kali-1-20 E handler: upper floor out of range");
                    Interact(shore.Plan.ToGlobal(shore.Entry+Vector3.Right*.96f));
                    Expect(shore.Door.Position.IsEqualApprox(shore.Open),"Kali-1-20 E handler: off-axis wall position refused");
                    Interact(shore.Plan.ToGlobal(new Vector3(shore.Entry.X,0,shore.Closed.Z)));
                    Expect(shore.Door.Position.IsEqualApprox(shore.Open),"Kali-1-20 E handler: occupied jamb refuses closing");
                    Interact(inside);
                    Expect(shore.Door.Position.IsEqualApprox(shore.Closed),"Kali-1-20 E handler: close from inside");
                }else if(stage==1){
                    Cutaway(inside);
                    bool closedIso=HitsDoor(shore.Door,outside,inside);
                    bool removed=!shore.Cap.IsVisibleInTree();
                    Cutaway(inside,true);
                    Expect(removed&&shore.Cap.IsVisibleInTree(),"Kali-1-20 roof cutaway and perspective restore");
                    Expect(closedIso&&HitsDoor(shore.Door,outside,inside),"Kali-1-20 closed leaf blocks capsule in both cutaways");
                    Interact(outside);
                    Expect(shore.Door.Position.IsEqualApprox(shore.Open),"Kali-1-20 E handler: reopen from land");
                }else{
                    Cutaway(inside);
                    bool iso=Clear(outside,inside);
                    Cutaway(inside,true);
                    Expect(iso&&Clear(outside,inside)&&Clear(inside,outside),"Kali-1-20 reopened leaf permits both directions and cutaways");
                }
            }
            var booths=bays.Where(b=>b.Owner.Id=="ACT1-RB-25"&&b.Wet)
                .OrderBy(b=>b.Owner.Root.ToLocal(b.Screen.ToGlobal(b.Shut)).X).ToArray();
            if(stage==0)Expect(booths.Select(b=>b.Floor.Name.ToString()).SequenceEqual(new[]{"WCBarat","WCTimur"}),
                "RB25 west and east rooms use registered live toilet sliders");
            for(int i=0;i<booths.Length;i++){
                var bay=booths[i];
                var inside=bay.Screen.ToGlobal(bay.Shut+Vector3.Forward*.59f);
                var outside=bay.Screen.ToGlobal(bay.Shut+Vector3.Back*.59f);
                var name=$"RB25 WC {i+1}";
                if(stage==0){
                    Interact(bay.Screen.ToGlobal(bay.Shut+Vector3.Back*.14f));
                    Expect(bay.Leaf.Position.IsEqualApprox(bay.Open),$"{name} E handler: occupied jamb refuses closing");
                    Interact(outside);
                    Expect(bay.Leaf.Position.IsEqualApprox(bay.Shut),$"{name} E handler: closes from hall");
                }else if(stage==1){
                    Cutaway(inside);
                    bool iso=HitsDoor(bay.Leaf,outside,inside);
                    Cutaway(inside,true);
                    Expect(iso&&HitsDoor(bay.Leaf,outside,inside),$"{name} closed leaf blocks capsule in both cutaways");
                    Interact(inside);
                    Expect(bay.Leaf.Position.IsEqualApprox(bay.Open),$"{name} E handler: reopens from inside");
                }else{
                    Cutaway(inside);
                    bool iso=Clear(outside,inside);
                    Cutaway(inside,true);
                    Expect(iso&&Clear(outside,inside)&&Clear(inside,outside),$"{name} reopened leaf permits both directions and cutaways");
                }
            }
            CheckInteriorBatch2Doors(stage,Interact,HitsDoor,Clear);
            CheckStandardWetDoors(stage,Interact,HitsDoor,Clear);
            CheckShoreCohortADoors(stage,Interact,HitsDoor,Clear);
            CheckShoreCohortBDoors(stage,Interact,HitsDoor,Clear);
            CheckShoreCohortCDDoors(stage,Interact,HitsDoor,Clear);
            CheckFinalResidentialDoors(stage,Interact,HitsDoor,Clear);
            CheckDenseBatch2ResidenceDoors(stage,Interact,HitsDoor,Clear);
        }finally {
            walker.GlobalPosition=saved;
            Cutaway(saved,true);
            FrameWalk();
        }
    }
}
