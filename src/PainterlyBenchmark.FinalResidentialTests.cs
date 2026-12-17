using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static readonly int[] FinalResidentialIds=[5,14,19,22];

    private void CheckFinalResidentialPaths(Action<string,Node3D,Vector3[],int> grounded,
        Action<string,Node3D,Vector3[]> baked){
        var final=RiverCatalogue.Modules.Where(p=>p.FinalResidential).ToArray();
        Expect(final.Select(p=>p.Number).SequenceEqual(FinalResidentialIds)&&
            final.All(p=>p.Storeys==2&&p.Enterable&&!p.Open&&!p.PilotResidential&&!p.Batch2Residential&&!p.StandardResidential),
            "final residential cohort is exactly RB05, RB14, RB19, RB22 and their eight floors; historic flags unchanged");
        Expect(final.Where(p=>p.UpperSideDoor).Select(p=>p.Number).SequenceEqual(new[]{22})&&
            final.Where(p=>p.SealedRoofStairEnd).Select(p=>p.Number).SequenceEqual(new[]{5,14}),
            "only RB22 opens an upper side entrance; RB05 and RB14 retain roof-side stair stops");
        var space=GetWorld3D().DirectSpaceState;
        foreach(int id in FinalResidentialIds){
            var p=RiverCatalogue.Modules.Single(m=>m.Number==id);
            var lot=riverLots.Single(l=>l.Id==p.Id);
            Vector3 At(float x,float y,float z)=>lot.Point(x,y,z);
            var approach=At(p.Entry,-p.Lift,p.Landing+p.Run+.25f);
            var lip=At(p.Entry,0,p.Landing-.14f);
            var entry=At(p.Entry,0,-.58f);
            var lower=At(.73f,0,-Start+.50f);
            var upper=At(.73f,Rise,-Start-Run-.50f);
            var turn=At(1.89f,Rise,-Start-Run-.50f);
            Expect(lot.Floors==2&&homes.Where(h=>h.Lot==lot).Select(h=>h.Level).SequenceEqual(new[]{0,1}),
                $"{p.Id}: both published floor plans exist");
            grounded($"{p.Id} public approach into home",lot.Root,[approach,lip,entry],1);
            grounded($"{p.Id} internal stair and upper return",lot.Root,[lower,upper,turn],1);
            var wet=bays.SingleOrDefault(b=>b.Owner==lot&&b.Wet);
            var bed=bays.SingleOrDefault(b=>b.Owner==lot&&!b.Wet);
            if(wet is not null){
                var stand=wet.Screen.ToGlobal(wet.Shut+Vector3.Forward*.62f);
                Expect(Mathf.Abs(lot.Root.ToLocal(stand).Y)<.035f,$"{p.Id}: wet room is on ground floor");
                baked($"{p.Id} WC",lot.Root,[approach,entry,stand]);
            }else Expect(false,$"{p.Id}: registered WC");
            if(bed is not null){
                var bedroom=homes.Single(h=>h.Lot==lot&&h.Level==1);
                // RB19 uses the foot of the narrow single bed. RB22 keeps
                // its side entrance clear by rotating the bed along rear wall.
                float q=id==19?2.79f:id==22?.68f+.5f*bedroom.BedWidth+.36f:1.12f;
                var stand=bed.Floor.ToGlobal(new Vector3(bed.Shut.X,0,q));
                Expect(Mathf.Abs(lot.Root.ToLocal(stand).Y-Rise)<.035f,$"{p.Id}: bed stand is on upper floor");
                baked($"{p.Id} upper {(id==19?"bed foot":"bedside")}",lot.Root,[approach,entry,lower,upper,turn,stand]);
            }else Expect(false,$"{p.Id}: registered bedroom");

            if(id==22){
                var foot=At(p.W+.63f,-p.Lift,.45f);
                var landing=At(p.W+.63f,Rise,-5.52f);
                var portal=At(p.W-.60f,Rise,-5.52f);
                grounded($"{p.Id} exterior flight and upper side portal",lot.Root,[foot,landing,portal],1);
                bool direct=PilotNav(foot,landing,out var path)&&path.All(w=>lot.Root.ToLocal(w).X>p.W+.07f);
                Expect(direct,$"{p.Id}: exterior flight has its own baked navigation");
            }
            bool SolidAt(Node3D owner,Vector3 from,Vector3 to,float localZ,float tolerance){
                using var ray=PhysicsRayQueryParameters3D.Create(from,to,1);
                var h=space.IntersectRay(ray);
                return h.Count>0&&h["collider"].AsGodotObject() is Node3D body&&
                    (body==owner||owner.IsAncestorOf(body))&&
                    Mathf.Abs(lot.Root.ToLocal(h["position"].AsVector3()).Z-localZ)<tolerance;
            }
            if(id is 5 or 14){
                float y=Rise+.45f;
                Expect(SolidAt(lot.Levels[1].slab,At(.73f,y,-Start+.32f),At(.73f,y,-Start-.33f),-Start,.085f),
                    $"{p.Id}: terminal stair opening still has the actual solid upper guard");
            }
            if(id is 19 or 22){
                float x=p.W*.60f+.62f;
                var back=lot.Levels[0].walls;
                Expect(SolidAt(back,At(x,1.05f,-p.D-.55f),At(x,1.05f,-p.D+.24f),-p.D,.17f),
                    $"{p.Id}: closed ground rear panel is not an exit");
                Expect(SolidAt(back,At(x,.64f,-p.D-.59f),At(x,.64f,-p.D-1.24f),-p.D-1,.10f),
                    $"{p.Id}: retained rear bank safety guard");
            }
        }
    }

    private void CheckFinalResidentialDoors(int stage,Action<Vector3> interact,
        Func<Node3D,Vector3,Vector3,bool> hitLeaf,Func<Vector3,Vector3,bool> pass){
        foreach(int number in FinalResidentialIds){
            string id=$"ACT1-RB-{number:00}";
            var wet=bays.SingleOrDefault(b=>b.Owner.Id==id&&b.Wet);
            if(wet is null){if(stage==0)Expect(false,$"{id}: E handler wet leaf not registered");continue;}
            var from=wet.Screen.ToGlobal(wet.Shut+Vector3.Back*.64f);
            var to=wet.Screen.ToGlobal(wet.Shut+Vector3.Forward*.64f);
            if(stage==0){
                interact(wet.Screen.ToGlobal(wet.Shut+Vector3.Back*.14f));
                Expect(wet.Leaf.Position.IsEqualApprox(wet.Open),$"{id}: WC refuses to close over the player");
                interact(from);
                Expect(wet.Leaf.Position.IsEqualApprox(wet.Shut),$"{id}: WC closes with shared E handler");
            }else if(stage==1){
                Cutaway(to);
                bool iso=hitLeaf(wet.Leaf,from,to)&&wet.DoorBase.IsVisibleInTree();
                Cutaway(to,true);
                Expect(iso&&hitLeaf(wet.Leaf,from,to),$"{id}: actual closed leaf across both views");
                interact(to);
                Expect(wet.Leaf.Position.IsEqualApprox(wet.Open),$"{id}: WC reopens from inside with shared E handler");
            }else{
                Cutaway(to);
                bool iso=pass(from,to)&&pass(to,from);
                Cutaway(to,true);
                Expect(iso&&pass(from,to)&&pass(to,from),$"{id}: reopened slider allows real return in both views");
            }
        }
    }
}
