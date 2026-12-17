using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Cohort A = 22 named additions. The three previously verified homes
    // retain their old tests; future batches must extend the expected set deliberately.
    private static readonly string[] ShoreCohortAIds=[
        "Kali-1-02","Kali-1-04","Kali-1-07","Kali-1-10","Kali-1-11","Kali-1-15",
        "Kali-1-22","Kali-1-23","Kali-1-25","Kali-1-26","Kali-1-27",
        "Kali-2-31","Kali-2-34","Kali-2-36","Kali-2-38","Kali-2-40",
        "Kali-2-46","Kali-2-47","Kali-2-48","Kali-2-49","Kali-2-51","Kali-2-54"
    ];
    private static readonly string[] PreviouslyVerifiedShoreIds=["Kali-1-19","Kali-1-20","Kali-2-37"];
    private static readonly string[] ShoreCohortADoorSamples=["Kali-1-02","Kali-2-31","Kali-2-38"];

    private void CheckShoreCohortAPaths(Action<string,Node3D,Vector3[],int> grounded){
        var expected=PreviouslyVerifiedShoreIds.Concat(ShoreCohortAIds);
        Expect(expected.All(ShoreInteriorRoutes.ContainsKey),
            "all 25 named cohort A/earlier shoreline homes remain registered");
        CheckNamedShorePaths(ShoreCohortAIds,"A",grounded);
    }

    private void CheckNamedShorePaths(string[] ids,string cohort,Action<string,Node3D,Vector3[],int> grounded){
        foreach(var id in ids){
            if(!ShoreInteriorRoutes.TryGetValue(id,out var home)){
                Expect(false,$"{id} Cohort {cohort} missing home");continue;
            }
            Expect(home.Id==id&&home.Plan.GetParent<Node3D>().Name.ToString()==id,
                $"{id} preserves its stable shoreline registration");
            Expect(home.Door.Position.IsEqualApprox(home.Open),$"{id} door parked open for nav bake");
            Vector3 World(Vector3 p)=>home.Plan.ToGlobal(p);
            var entry=new[]{World(home.Lane),World(home.Toe),World(home.Landing),World(home.Entry)};
            var hall=World(home.Hall);
            Vector3[] inside=hall.DistanceTo(entry[^1])<.004f?entry:[..entry,hall];
            // The original controller hull walks both ways from lane level;
            // merely being able to project onto a visible bed is insufficient.
            grounded($"{id} bed side",home.Plan,[..inside,World(home.Bedside)],3);
            grounded($"{id} table side",home.Plan,[..inside,World(home.TableSide)],3);
        }
    }

    private void CheckShoreCohortADoors(int stage,Action<Vector3> interact,
        Func<Node3D,Vector3,Vector3,bool> hitLeaf,Func<Vector3,Vector3,bool> clear)=>
        CheckNamedShoreDoors(ShoreCohortADoorSamples,stage,interact,hitLeaf,clear);

    private void CheckNamedShoreDoors(string[] ids,int stage,Action<Vector3> interact,
        Func<Node3D,Vector3,Vector3,bool> hitLeaf,Func<Vector3,Vector3,bool> clear){
        // Compact near and far doors plus the adaptive family room. Test on
        // adjacent physics ticks so a moved StaticBody is actually synchronized.
        foreach(var id in ids){
            if(!ShoreInteriorRoutes.TryGetValue(id,out var house))continue;
            var outside=house.Plan.ToGlobal(house.Landing);
            var inside=house.Plan.ToGlobal(house.Entry);
            if(stage==0){
                interact(house.Plan.ToGlobal(new Vector3(house.Entry.X,0,house.Closed.Z)));
                Expect(house.Door.Position.IsEqualApprox(house.Open),$"{id} E handler refuses to close on the capsule");
                interact(inside);
                Expect(house.Door.Position.IsEqualApprox(house.Closed),$"{id} E handler closes from indoors");
            }else if(stage==1){
                Cutaway(inside);
                bool cut=!house.Cap.IsVisibleInTree()&&!house.RearWall.IsVisibleInTree();
                bool isoBlock=hitLeaf(house.Door,outside,inside);
                Cutaway(inside,true);
                Expect(cut&&house.Cap.IsVisibleInTree()&&house.RearWall.IsVisibleInTree(),
                    $"{id} occluding shell cuts and restores without losing the room");
                Expect(isoBlock&&hitLeaf(house.Door,outside,inside),$"{id} closed leaf collider survives both cutaway states");
                interact(outside);
                Expect(house.Door.Position.IsEqualApprox(house.Open),$"{id} E handler reopens from land");
            }else{
                Cutaway(inside);
                bool isoClear=clear(outside,inside)&&clear(inside,outside);
                Cutaway(inside,true);
                Expect(isoClear&&clear(outside,inside)&&clear(inside,outside),
                    $"{id} reopened leaf passes the capsule both ways in both cutaway states");
            }
        }
    }
}
