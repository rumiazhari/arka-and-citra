using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Cohort 3: exact six surveyed homes, not all the remaining opaque shells.
    private static readonly (int Number,int Floors)[] StandardHomeCases=[
        (15,2),(20,1),(21,2),(26,2),(27,2),(28,1)
    ];

    private void CheckStandardHomePaths(Action<string,Node3D,Vector3[],int> grounded,
        Action<string,Node3D,Vector3[]> baked){
        var plans=RiverCatalogue.Modules.Where(p=>p.StandardResidential).ToArray();
        Expect(plans.Select(p=>(p.Number,p.Storeys)).SequenceEqual(StandardHomeCases)&&
            plans.All(p=>p.Enterable&&!p.Open&&!p.PilotResidential&&!p.Batch2Residential&&!p.UpperSideDoor),
            "standard cohort RB15/RB20/RB21/RB26/RB27/RB28: exact six homes and ten floors, no historic side-entry changes");
        Expect(plans.Where(p=>p.District==RiverCatalogue.Zone.Bank).Select(p=>p.Number)
            .SequenceEqual(new[]{20,21,26,27,28}),"five named standard homes retain the bank return");
        var space=GetWorld3D().DirectSpaceState;
        foreach(var (number,floors) in StandardHomeCases){
            var plan=RiverCatalogue.Modules.Single(p=>p.Number==number);
            var lot=riverLots.Single(l=>l.Id==plan.Id);
            Expect(lot.Floors==floors&&homes.Where(p=>p.Lot==lot).Select(p=>p.Level)
                .SequenceEqual(Enumerable.Range(0,floors)),$"{plan.Id}: correct authored floor plans, not shell-only");
            Vector3 Point(float x,float y,float z)=>lot.Point(x,y,z);
            var approach=Point(plan.Entry,-plan.Lift,plan.Landing+plan.Run+.25f);
            var lip=Point(plan.Entry,0,plan.Landing-.14f);
            var entry=Point(plan.Entry,0,-.58f);
            grounded($"{plan.Id} public approach into home",lot.Root,[approach,lip,entry],1);

            var wet=bays.SingleOrDefault(b=>b.Owner==lot&&b.Wet);
            var bed=bays.SingleOrDefault(b=>b.Owner==lot&&!b.Wet);
            Expect(wet is not null&&bed is not null,$"{plan.Id}: one bathroom and one proper bedroom");
            if(wet is not null){
                var stand=wet.Screen.ToGlobal(wet.Shut+Vector3.Forward*.62f);
                Expect(Mathf.Abs(lot.Root.ToLocal(stand).Y)<.035f,$"{plan.Id}: bathroom remains on ground floor");
                baked($"{plan.Id} WC from public approach",lot.Root,[approach,entry,stand]);
            }
            if(bed is not null){
                var bedside=bed.Floor.ToGlobal(new Vector3(bed.Shut.X,0,1.12f));
                Expect(Mathf.Abs(lot.Root.ToLocal(bedside).Y-(floors-1)*Rise)<.035f,
                    $"{plan.Id}: sleeping access on floor {floors-1}");
                if(floors==1)baked($"{plan.Id} ground bedside",lot.Root,[approach,entry,bedside]);
                else{
                    var lower=Point(.73f,0,-Start+.50f);
                    var upper=Point(.73f,Rise,-Start-Run-.50f);
                    var turn=Point(1.89f,Rise,-Start-Run-.50f);
                    grounded($"{plan.Id} internal stair and upper return",lot.Root,[lower,upper,turn],1);
                    baked($"{plan.Id} upper bedside",lot.Root,[approach,entry,lower,upper,turn,bedside]);
                }
            }

            bool FacadeAt(Node3D shell,Vector3 from,Vector3 to,Func<Vector3,bool> expectedSurface){
                using var ray=PhysicsRayQueryParameters3D.Create(from,to,1);
                var hit=space.IntersectRay(ray);
                return hit.Count>0&&hit["collider"].AsGodotObject() is Node3D body&&
                    (body==shell||shell.IsAncestorOf(body))&&expectedSurface(lot.Root.ToLocal(hit["position"].AsVector3()));
            }
            for(int level=0;level<floors;level++){
                float y=level*Rise+1.05f,depth=-plan.D*.48f;
                var far=lot.Levels[level].walls;
                bool left=FacadeAt(far,Point(-.26f,y,depth),Point(.23f,y,depth),p=>Mathf.Abs(p.X)<.16f);
                bool right=FacadeAt(far,Point(plan.W+.26f,y,depth),Point(plan.W-.23f,y,depth),p=>Mathf.Abs(p.X-plan.W)<.16f);
                Expect(left&&right,$"{plan.Id}: floor {level} side walls stay solid outside the approved front route");
            }
            if(plan.District==RiverCatalogue.Zone.Bank){
                float x=plan.W*.60f+.62f;
                var far=lot.Levels[0].walls;
                Expect(FacadeAt(far,Point(x,1.05f,-plan.D-.55f),Point(x,1.05f,-plan.D+.24f),
                    p=>Mathf.Abs(p.Z+plan.D)<.17f),$"{plan.Id}: real collider seals boarded river-facing opening");
                Expect(FacadeAt(far,Point(x,.64f,-plan.D-.59f),Point(x,.64f,-plan.D-1.24f),
                    p=>Mathf.Abs(p.Z+plan.D+1)<.10f),$"{plan.Id}: exterior return retains its fall guard");
            }
        }
    }

    // These are registered WC privacy leaves, not front doors or new exit triggers.
    private void CheckStandardWetDoors(int stage,Action<Vector3> interact,
        Func<Node3D,Vector3,Vector3,bool> hitLeaf,Func<Vector3,Vector3,bool> pass){
        foreach(var (number,_) in StandardHomeCases){
            string id=$"ACT1-RB-{number:00}";
            var wet=bays.SingleOrDefault(b=>b.Owner.Id==id&&b.Wet);
            if(wet is null){if(stage==0)Expect(false,$"{id}: standard WC Door handler registration");continue;}
            var outside=wet.Screen.ToGlobal(wet.Shut+Vector3.Back*.64f);
            var inside=wet.Screen.ToGlobal(wet.Shut+Vector3.Forward*.64f);
            if(stage==0){
                interact(wet.Screen.ToGlobal(wet.Shut+Vector3.Back*.14f));
                Expect(wet.Leaf.Position.IsEqualApprox(wet.Open),$"{id}: WC cannot close on occupied doorway");
                interact(outside);
                Expect(wet.Leaf.Position.IsEqualApprox(wet.Shut),$"{id}: WC closes from hall via E handler");
            }else if(stage==1){
                Cutaway(inside);
                bool blocksIso=hitLeaf(wet.Leaf,outside,inside);
                bool cue=wet.DoorBase.IsVisibleInTree()&&!wet.Screen.IsVisibleInTree();
                Cutaway(inside,true);
                Expect(cue&&blocksIso&&wet.Screen.IsVisibleInTree()&&hitLeaf(wet.Leaf,outside,inside),
                    $"{id}: closed WC remains legible and physically blocks in both cutaway states");
                interact(inside);
                Expect(wet.Leaf.Position.IsEqualApprox(wet.Open),$"{id}: WC reopens from inside via E handler");
            }else{
                Cutaway(inside);
                bool clearIso=pass(outside,inside)&&pass(inside,outside);
                Cutaway(inside,true);
                Expect(clearIso&&pass(outside,inside)&&pass(inside,outside),
                    $"{id}: opened WC genuinely permits return through both cutaway states");
            }
        }
    }
}
