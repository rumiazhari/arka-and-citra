using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Batch membership is authored, not inferred from the count instantiated.
    private static readonly string[] Batch2ShoreIds=["Kali-1-19","Kali-2-37"];
    private static readonly int[] Batch2RiverIds=[2,10,12,13];

    private void CheckInteriorBatch2Paths(Action<string,Node3D,Vector3[],int> grounded,
        Action<string,Node3D,Vector3[]> baked){
        Expect(ShoreInteriorRoutes.Keys.OrderBy(s=>s,StringComparer.Ordinal)
            .SequenceEqual(new[]{"Kali-1-19","Kali-1-20","Kali-2-37"}),"exact three live shore homes after batch 2");
        foreach(var id in Batch2ShoreIds){
            if(!ShoreInteriorRoutes.TryGetValue(id,out var shore)){
                Expect(false,$"{id}: registered home");continue;
            }
            Expect(shore.Id==id&&shore.Plan.GetParent<Node3D>().Name.ToString()==id,
                $"{id}: uses the surveyed original shoreline shell");
            Expect(shore.Door.Position.IsEqualApprox(shore.Open),$"{id}: door parked open for nav bake");
            Vector3 World(Vector3 p)=>shore.Plan.ToGlobal(p);
            var entry=new[]{World(shore.Lane),World(shore.Toe),World(shore.Landing),World(shore.Entry)};
            grounded($"{id} bedside",shore.Plan,[..entry,World(shore.Bedside)],3);
            grounded($"{id} table side",shore.Plan,[..entry,World(shore.TableSide)],3);
        }

        var batch=RiverCatalogue.Modules.Where(p=>p.Batch2Residential).ToArray();
        Expect(batch.Select(p=>p.Number).SequenceEqual(Batch2RiverIds)&&
            batch.All(p=>p.Enterable&&!p.Open&&!p.PilotResidential),"explicit RB02/RB10/RB12/RB13 additions preserve historic and first-pilot flags");
        Expect(batch.Sum(p=>p.Storeys)==7&&batch.Where(p=>p.UpperSideDoor).Select(p=>p.Number).SequenceEqual(new[]{2,12}),
            "seven specific domestic floors; upper side doors only RB02 and RB12");
        foreach(var id in Batch2RiverIds){
            var plan=RiverCatalogue.Modules.Single(p=>p.Number==id);
            var lot=riverLots.Single(l=>l.Id==plan.Id);
            Vector3 Point(float x,float y,float z)=>lot.Point(x,y,z);
            var expectedFloors=id==13?1:2;
            Expect(lot.Floors==expectedFloors&&plan.Storeys==expectedFloors,$"{plan.Id}: exact storey count");
            var from=Point(plan.Entry,-plan.Lift,plan.Landing+plan.Run+.25f);
            var lip=Point(plan.Entry,0,plan.Landing-.14f);
            var inside=Point(plan.Entry,0,-.58f);
            grounded($"{plan.Id} exterior stair to interior",lot.Root,[from,lip,inside],1);
            var wet=bays.SingleOrDefault(b=>b.Owner==lot&&b.Wet);
            var bed=bays.SingleOrDefault(b=>b.Owner==lot&&!b.Wet);
            Expect(wet is not null&&bed is not null,$"{plan.Id}: authored bedroom and WC");
            if(wet is not null)
                baked($"{plan.Id} ground WC",lot.Root,[inside,wet.Screen.ToGlobal(wet.Shut+Vector3.Forward*.62f)]);
            if(bed is not null){
                var bedroomPlan=homes.Single(p=>p.Lot==lot&&p.Level==expectedFloors-1);
                // RB10's narrow alcove is used from the foot. RB12's rotated bed
                // exposes an aisle past the actual edge, not the generic bedside.
                float bedsideZ=id==10?2.79f:id==12?.68f+.5f*bedroomPlan.BedWidth+.36f:1.12f;
                var stand=bed.Floor.ToGlobal(new Vector3(bed.Shut.X,0,bedsideZ));
                Expect(Mathf.Abs(lot.Root.ToLocal(stand).Y-(expectedFloors-1)*Rise)<.035f,
                    $"{plan.Id}: bed on floor {expectedFloors-1}");
                if(expectedFloors==1)baked($"{plan.Id} ground bedside",lot.Root,[inside,stand]);
                else {
                    var baseOfStair=Point(.73f,0,-Start+.50f);
                    var head=Point(.73f,Rise,-Start-Run-.50f);
                    var turn=Point(1.89f,Rise,-Start-Run-.50f);
                    grounded($"{plan.Id} internal stair and upper landing",lot.Root,[baseOfStair,head,turn],1);
                    baked($"{plan.Id} upper {(id==10?"bed foot":"bedside")}",lot.Root,[inside,baseOfStair,head,turn,stand]);
                }
            }
            if(id is 2 or 12){
                var street=Point(plan.W+.63f,-plan.Lift,.45f);
                var outerLanding=Point(plan.W+.63f,Rise,-5.52f);
                var upperInside=Point(plan.W-.60f,Rise,-5.52f);
                // Physical route must climb the actual exterior slope and cross
                // the side portal. A nav detour through the front will not suffice.
                grounded($"{plan.Id} exterior flight and side portal",lot.Root,[street,outerLanding,upperInside],1);
                bool direct=PilotNav(street,outerLanding,out var flight)&&
                    flight.All(p=>lot.Root.ToLocal(p).X>plan.W+.07f);
                Expect(direct,$"{plan.Id}: exterior flight has its own baked navigation");
            }
        }

        if(denseHomePilot is not {} di)Expect(false,"DI-19 registered home");
        else{
            Expect(DenseHomePilotId=="DI-19"&&di.Plan.GetParent<Node3D>().Name.ToString()=="DI-19",
                "DI-19 retains its original infill registration");
            Expect(di.Door.Position.IsEqualApprox(di.Open),"DI-19 door parked open for nav bake");
            Vector3 World(Vector3 p)=>di.Plan.ToGlobal(p);
            var house=new[]{World(di.Lane),World(di.Entry),World(di.Aisle)};
            grounded("DI-19 bedside",di.Plan,[..house,World(di.Bedside)],1);
            grounded("DI-19 table side",di.Plan,[..house,World(di.TableSide)],1);
        }
    }

    private void CheckInteriorBatch2Doors(int stage,Action<Vector3> interact,
        Func<Node3D,Vector3,Vector3,bool> hitsDoor,Func<Vector3,Vector3,bool> clear){
        void Check(string id,Node3D plan,Node3D door,Node3D roof,Node3D walls,Vector3 open,Vector3 closed,
            Vector3 entry,Vector3 land,Node3D? floor=null,Node3D? fixtures=null,Node3D? cue=null){
            var inside=plan.ToGlobal(entry);var outside=plan.ToGlobal(land);
            if(stage==0){
                interact(inside+Vector3.Up*2.5f);
                Expect(door.Position.IsEqualApprox(open),$"{id} E handler: wrong floor rejected");
                interact(plan.ToGlobal(land+Vector3.Right*.96f));
                Expect(door.Position.IsEqualApprox(open),$"{id} E handler: off-axis position rejected");
                interact(plan.ToGlobal(new Vector3(entry.X,entry.Y,closed.Z)));
                Expect(door.Position.IsEqualApprox(open),$"{id} E handler: occupied jamb refuses closing");
                interact(inside);
                Expect(door.Position.IsEqualApprox(closed),$"{id} E handler: closes from interior");
            }else if(stage==1){
                Cutaway(inside);
                bool isoBlock=hitsDoor(door,outside,inside);
                bool isoShell=!roof.IsVisibleInTree()&&!walls.IsVisibleInTree()&&
                    (floor?.IsVisibleInTree()??true)&&(fixtures?.IsVisibleInTree()??true)&&(cue?.IsVisibleInTree()??true);
                Cutaway(inside,true);
                Expect(isoShell&&roof.IsVisibleInTree()&&walls.IsVisibleInTree()&&!(cue?.IsVisibleInTree()??false),
                    $"{id}: hides the shell without losing access floor or closed-door cue; restores full shell");
                Expect(isoBlock&&hitsDoor(door,outside,inside),$"{id}: closed leaf is the actual collider in both views");
                interact(outside);
                Expect(door.Position.IsEqualApprox(open),$"{id} E handler: reopens from outside");
            }else{
                Cutaway(inside);
                bool iso=clear(outside,inside)&&clear(inside,outside);
                Cutaway(inside,true);
                Expect(iso&&clear(outside,inside)&&clear(inside,outside),$"{id}: reopened collision clears both ways in both views");
            }
        }
        foreach(var id in Batch2ShoreIds)
            if(ShoreInteriorRoutes.TryGetValue(id,out var house))
                Check(id,house.Plan,house.Door,house.Cap,house.RearWall,house.Open,house.Closed,house.Entry,house.Landing);
        if(denseHomePilot is {} di)
            Check("DI-19",di.Plan,di.Door,di.Roof,di.Walls,di.Open,di.Closed,
                di.Entry,new Vector3(di.Entry.X,0,.46f),di.Floor,di.Furnishings,di.DoorCue);
    }
}
