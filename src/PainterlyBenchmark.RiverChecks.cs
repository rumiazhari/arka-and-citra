using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static ArkaAndCitra.RiverCatalogue;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void CheckRiver(){
        var physics=GetWorld3D().DirectSpaceState;
        int failed=0;
        foreach(var p in Modules){
            var l=riverLots[p.Number-1];
            void Check(bool ok,string what){if(!ok){failed++;GD.PrintErr(p.Id+" "+what);}}
            float Ray(Vector3 a,Vector3 b){
                using var r=PhysicsRayQueryParameters3D.Create(a,b,1);
                var hit=physics.IntersectRay(r);
                return hit.Count==0?float.PositiveInfinity:hit["position"].AsVector3().DistanceTo(a);
            }
            var site=l.Root.GetParent<Node3D>();
            Check(site.ToGlobal(p.Threshold).IsEqualApprox(l.Point(p.Entry,0,0)),"threshold");
            void Walk(Vector3 pos,string part){
                Check(Math.Abs(Ray(pos+Vector3.Up*.29f,pos-Vector3.Up*.29f)-.29f)<.045f,part+" support");
                Check(float.IsInfinity(Ray(pos+Vector3.Up*.09f,pos+Vector3.Up*1.92f)),part+" headroom");
            }
            for(int k=0;k<6;k++)
                Walk(l.Point(p.Entry,-p.Lift*k/6,p.Landing+p.Run*k/6),"step"+k);
            for(int k=-1;k<=1;k++){
                var at=l.Point(p.Entry+k*.32f,0,.4f);
                Check(float.IsInfinity(Ray(at+Vector3.Up,at+Vector3.Up+l.Root.GlobalBasis.Z*(-.97f)))==p.Enterable,"entry");
                if(p.Enterable)Walk(l.Point(p.Entry+k*.32f,0,-.38f),"hall");
            }
            if(p.Enterable)for(int f=0;f<p.Storeys-1;f++){
                for(int k=0;k<=18;k++)Walk(l.Point(.73f,3*f+k/6f,-Start-Run*k/18),"stair"+k);
                Walk(l.Point(.73f,3*f+3,-Start-Run-.42f),"return");
            }
            if(p.Flight)for(int k=0;k<=20;k++)
                Walk(l.Point(p.W+.63f,-p.Lift+(3+p.Lift)*k/20,-4.88f*k/20),"outside"+k);
            if(p.District==Zone.Bank){
                Walk(l.Point(.78f,-p.Drop,-p.D-.45f),"drying");
                Walk(l.Point(p.W-.88f,0,-p.D-.45f),"river return");
            }
            if(p.Open || p.ResidentialInterior)for(int f=0;f<p.Storeys;f++)RiverRoutes(p,l,f,Check);
            var meshes=l.Root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToList();
            int faces=meshes.Sum(m=>m.Mesh.GetFaces().Length/3);
            GD.Print($"{p.Id} instances={meshes.Count} faces={faces}");
            Check(faces is >1000 and <150000&&meshes.Count<400,"budget");
            Check(meshes.Any(m=>m.VisibilityRangeEnd==(mobileBudget?24:49)),"LOD");
            Check(meshes.Any(m=>m.MaterialOverride is ShaderMaterial sm&&sm.Shader==shader),"material");
        }
        if(failed!=0)throw new Exception($"River failures {failed}");
        GD.Print("River PASS");
    }

    private void RiverRoutes(Plot p,Lot l,int f,Action<bool,string> check){
        // A connected component per landing. Exclude the inclined flight itself,
        // which is checked separately against the expected continuous rise.
        using var capsule=new CapsuleShape3D{Height=1.72f,Radius=.265f};
        using var query=new PhysicsShapeQueryParameters3D{Shape=capsule,CollisionMask=1};
        var physics=GetWorld3D().DirectSpaceState;
        var tested=new HashSet<Vector2I>();
        var reachable=new List<Vector3>();
        var todo=new Queue<Vector2I>();
        var start=f==0?new Vector3(p.Entry,0,-.55f):new Vector3(.73f,f*3,-Start-Run-.45f);
        todo.Enqueue(Vector2I.Zero);
        while(todo.TryDequeue(out var q)){
            if(!tested.Add(q))continue;
            var v=start+new Vector3(q.X*.12f,0,q.Y*.12f);
            if(v.X<.39f||v.X>p.W-.39f||v.Z>-.26f||v.Z< -p.D+.39f||
                p.Storeys>1&&v.X<1.38f&&v.Z< -Start&&v.Z> -Start-Run)continue;
            var point=l.Root.ToGlobal(v);
            // Feet above the existing 60 mm raised bathroom sill.
            query.Transform=new(Basis.Identity,point+Vector3.Up*.93f);
            if(physics.IntersectShape(query,1).Count!=0)continue;
            reachable.Add(point);
            todo.Enqueue(q+Vector2I.Left);todo.Enqueue(q+Vector2I.Right);
            todo.Enqueue(q+Vector2I.Up);todo.Enqueue(q+Vector2I.Down);
        }
        void Target(Vector3 v,string name,float max=.22f){
            if(AbsY(v)> .1f)return;
            check(reachable.Any(pt=>pt.DistanceTo(v)<max),$"floor {f} route {name}");
        }
        float AbsY(Vector3 v)=>Math.Abs(l.Root.ToLocal(v).Y-3*f);
        Target(l.Point(p.Entry,3*f,-.48f),"porch");
        if(f<p.Storeys-1)Target(l.Point(.73f,3*f,-Start+.39f),"up");
        foreach(var b in bays.Where(b=>b.Owner==l))
            Target(b.Screen.ToGlobal(b.Shut+Vector3.Forward*.49f),b.Wet?"WC":"sleep");
        foreach(var a in approaches.Where(a=>a.Lot==l))Target(a.Point,a.Use,.38f);
    }
}
