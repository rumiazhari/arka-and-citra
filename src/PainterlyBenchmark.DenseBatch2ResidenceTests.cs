using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static readonly string[] DenseBatch2ResidenceIds=["DI-21","DI-23"];

    private void CheckDenseBatch2ResidencePaths(Action<string,Node3D,Vector3[],int> grounded){
        Expect(denseHomeInteriors.Select(h=>h.Id).OrderBy(s=>s,StringComparer.Ordinal)
            .SequenceEqual(DenseSites.Select(s=>s.Id)),
            "all 22 residential and 11 trade plots have live interiors");
        foreach(var h in denseHomeInteriors.Where(h=>!IsDenseHomeInterior(h.Id))){
            Vector3 World(Vector3 p)=>h.Plan.ToGlobal(p);
            var start=new[]{World(h.Lane),World(h.Entry),World(h.Aisle)};
            grounded(h.Id+(DenseSites.Single(p=>p.Id==h.Id).Signage.Length==0?" sleeping area":" service station"),h.Floor,[..start,World(h.Bedside)],1);
            grounded(h.Id+" work surface",h.Floor,[..start,World(h.TableSide)],1);
        }
        foreach(var id in DenseBatch2ResidenceIds){
            var home=denseHomeInteriors.SingleOrDefault(h=>h.Id==id);
            if(home is null){Expect(false,$"{id}: live residence registration");continue;}
            var owner=home.Plan.GetParent<Node3D>();
            Expect(owner.Name.ToString()==id&&home.Door.Position.IsEqualApprox(home.Open),
                $"{id}: original building and door baked in open position");
            Vector3 World(Vector3 p)=>home.Plan.ToGlobal(p);
            var entry=new[]{World(home.Lane),World(home.Entry),World(home.Aisle)};
            grounded($"{id} bedside",home.Floor,[..entry,World(home.Bedside)],1);
            if(id=="DI-21"){
                var kitchen=home.Kitchen;
                bool realWing=kitchen is not null&&home.KitchenRoute.Length==5&&
                    home.KitchenRoute[3].IsEqualApprox(home.TableSide);
                Expect(realWing,"DI-21 existing bamboo wing has separate floor and real cooking and table stands");
                if(!realWing||kitchen is null)continue;
                var link=home.KitchenRoute.Select(World).ToArray();
                Expect(PilotSupported(home.Floor,link[0])&&link.Skip(1).All(p=>PilotSupported(kitchen.Floor,p)),
                    "DI-21 each route point is supported by its named main or kitchen deck");
                grounded("DI-21 connected kitchen counter",owner,[..entry,..link],1);
                grounded("DI-21 connected kitchen table",owner,[..entry,..link.Take(4)],1);
                Cutaway(link[^1]);
                bool clean=!home.Roof.IsVisibleInTree()&&!kitchen.Roof.IsVisibleInTree()&&
                    home.Floor.IsVisibleInTree()&&kitchen.Floor.IsVisibleInTree()&&kitchen.Furnishings.IsVisibleInTree();
                Cutaway(link[^1],true);
                Expect(clean&&home.Roof.IsVisibleInTree()&&kitchen.Roof.IsVisibleInTree(),
                    "DI-21 camera cutaway recognizes being inside the connected wing");
                Cutaway(walker.GlobalPosition,true);
            }else{
                Expect(home.Kitchen is null&&home.KitchenRoute.Length==0,"DI-23 right petak remains separate and sealed");
                grounded("DI-23 left-petak table",home.Floor,[..entry,World(home.TableSide)],1);
                var closed=owner.GetChildren().OfType<StaticBody3D>().FirstOrDefault(b=>b.Position.X>home.Width);
                if(closed is null||closed.GetChildren().OfType<CollisionShape3D>().FirstOrDefault()?.Shape is not BoxShape3D box){
                    Expect(false,"DI-23 sealed neighboring unit retains its real collision body");continue;
                }
                var face=new Vector3(closed.Position.X,1.05f,closed.Position.Z+box.Size.Z/2);
                using var ray=PhysicsRayQueryParameters3D.Create(owner.ToGlobal(face+Vector3.Back*.45f),
                    owner.ToGlobal(face+Vector3.Forward*.45f),1);
                var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                Expect(hit.Count>0&&hit["collider"].AsGodotObject() is StaticBody3D b&&b==closed,
                    "DI-23 shuttered right side is physically blocked, not counted as a live second house");
            }
        }
    }

    private void CheckDenseBatch2ResidenceDoors(int stage,Action<Vector3> interact,
        Func<Node3D,Vector3,Vector3,bool> hitLeaf,Func<Vector3,Vector3,bool> pass){
        foreach(var home in denseHomeInteriors.Where(h=>h.Id!=DenseHomePilotId)){
            string id=home.Id;
            var inside=home.Plan.ToGlobal(home.Entry);
            var outside=home.Plan.ToGlobal(new Vector3(home.Entry.X,0,.46f));
            if(stage==0){
                interact(home.Plan.ToGlobal(new Vector3(home.Entry.X,home.Entry.Y,home.Closed.Z)));
                Expect(home.Door.Position.IsEqualApprox(home.Open),$"{id} occupied doorway refuses closing");
                interact(inside);
                Expect(home.Door.Position.IsEqualApprox(home.Closed),$"{id} E handler closes from interior");
            }else if(stage==1){
                Cutaway(inside);
                bool blocked=hitLeaf(home.Door,outside,inside);
                bool readable=!home.Walls.IsVisibleInTree()&&home.DoorCue.IsVisibleInTree()&&home.Furnishings.IsVisibleInTree();
                Cutaway(inside,true);
                Expect(blocked&&readable&&home.Walls.IsVisibleInTree()&&!home.DoorCue.IsVisibleInTree()&&
                    hitLeaf(home.Door,outside,inside),$"{id} closed leaf remains legible and collidable across cutaways");
                interact(outside);
                Expect(home.Door.Position.IsEqualApprox(home.Open),$"{id} E handler reopens from outdoors");
            }else{
                Cutaway(inside);
                bool iso=pass(outside,inside)&&pass(inside,outside);
                Cutaway(inside,true);
                Expect(iso&&pass(outside,inside)&&pass(inside,outside),$"{id} open leaf clears capsule both ways in both views");
            }
        }
    }
}
