using System.Linq;
using Godot;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void CheckGroundRealism(){
        // Independent authored coordinates: never sample the paint registry to test itself.
        Vector3 Core(float x,float z)=>new(x,GroundY(x,z),z);
        (string label,Vector3 stand,GroundKind kind)[] cases=[
            ("S03 damp worn lane",new(-4.92f,Mid,48.22f),GroundKind.Mud),
            ("S03 clean repair slab",new(-3.56f,Mid,48.12f),GroundKind.Concrete),
            ("Jalan asphalt",Core(0,Jalan(0)),GroundKind.Asphalt),
            ("Gang Tengah paver",Core(.10f,.53f),GroundKind.Concrete),
            ("Jalan shoulder dry dirt",Core(-2.75f,11.50f),GroundKind.Dirt),
            ("Gang Utara grass",Core(6.75f,-18.75f),GroundKind.Grass),
            ("S03 concrete court",new(-1.93f,Mid+.06f,48.08f),GroundKind.Concrete),
            ("near bank damp earth",new(23.15f,Low,78.9132f),GroundKind.Mud),
            ("far bank damp earth",new(33.50f,Low,91.4970f),GroundKind.Mud)
        ];
        MeshInstance3D[] LiveMarks()=>world.GetNodeOrNull<Node3D>("MudShoeMarks") is {} root
            ? root.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Visible).ToArray() : [];
        var space=GetWorld3D().DirectSpaceState;
        ClearMudFootprints();
        try{
            int positive=0;
            foreach(var (label,stand,expected) in cases){
                using var query=PhysicsRayQueryParameters3D.Create(stand+Vector3.Up*.22f,stand+Vector3.Down*.22f,1);
                var hit=space.IntersectRay(query);
                if(hit.Count==0){Expect(false,$"ground {label}: no support at {stand}");continue;}
                var contact=hit["position"].AsVector3();
                var normal=hit["normal"].AsVector3();
                var actual=ClassifyGround(contact,out float moisture,out float surfaceY);
                bool mud=expected==GroundKind.Mud;
                Expect(normal.Y>.76f&&actual==expected&&float.IsFinite(moisture)&&
                    moisture is >=0 and <=1&&(!mud||moisture>=.50f),
                    $"ground {label}: actual={actual}, expected={expected}, moisture={moisture:F2}, contact={contact}");
                var before=LiveMarks();
                bool left=positive%2==0;
                bool printed=TryMudFootprint(contact+Vector3.Up*.012f,Vector3.Forward,left);
                var after=LiveMarks();
                var fresh=after.Except(before).ToArray();
                if(!mud){
                    Expect(!printed&&after.Length==before.Length&&fresh.Length==0,$"footprint {label}: leaves no mark");
                    continue;
                }
                positive++;
                bool registered=fresh.Length==1&&fresh[0].GetMeta("left").AsBool()==left&&
                    fresh[0].GetMeta("contact").AsVector3().DistanceTo(contact)<.035f&&
                    fresh[0].GetMeta("normal").AsVector3().Dot(normal)>.985f&&
                    fresh[0].GlobalPosition.Y>surfaceY+.003f&&
                    fresh[0].GlobalPosition.Y<Mathf.Max(surfaceY,contact.Y)+.014f;
                Expect(printed&&after.Length==before.Length+1&&registered,$"footprint {label}: exactly one distinct {(left?"left":"right")} mark on physical contact");
            }
            int live=LiveMarks().Length;
            bool airborne=TryMudFootprint(new(23.15f,Low+1.5f,78.9132f),Vector3.Forward,true);
            Expect(!airborne&&LiveMarks().Length==live,"footprints: no stamp from a shoe above the mud");
            AdvanceMudFootprintAge(0);
            Expect(live==3&&LiveMarks().Length==live,"footprints: frozen time retains three real mud contacts");
            AdvanceMudFootprintAge(90);
            Expect(LiveMarks().Length==0,"footprints: expired contacts disappear");
        }finally{ClearMudFootprints();}
    }
}
