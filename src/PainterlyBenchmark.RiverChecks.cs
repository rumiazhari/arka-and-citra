using Godot;
using System;
using System.Linq;
using static ArkaAndCitra.RiverCatalogue;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void CheckRiver(){
        var physics=GetWorld3D().DirectSpaceState;
        int failed=0;
        foreach(var p in Modules){
            var l=lots[p.Number-1];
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
                Check(float.IsInfinity(Ray(at+Vector3.Up,at+Vector3.Up+l.Root.GlobalBasis.Z*(-.97f)))==p.Open,"entry");
                if(p.Open)Walk(l.Point(p.Entry+k*.32f,0,-.38f),"hall");
            }
            if(p.Open)for(int f=0;f<p.Storeys-1;f++){
                for(int k=0;k<=18;k++)Walk(l.Point(.73f,3*f+k/6f,-Start-Run*k/18),"stair"+k);
                Walk(l.Point(.73f,3*f+3,-Start-Run-.42f),"return");
            }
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
}
