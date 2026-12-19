using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Explicitly inspect geometry from the *instantiated* household; semantic
    // labels alone are not proof that a safe or distinct object was drawn.
    private void CheckV2RoomGeometry(HousePlan plan,Dictionary<string,int> counts){
        if(plan.Home.Use>=14)return;
        for(int f=0;f<storeys.Count;f++){
            var root=storeys[f].Root;
            foreach(var obj in root.GetChildren()){
                if(obj is not Node3D bay)continue;
                bool sleep=bay.HasMeta("kav2_sleep");
                if(!sleep && !bay.HasMeta("kav2_piece"))continue;
                var kind=bay.GetMeta(sleep?"kav2_sleep":"kav2_piece").AsString();
                counts[kind]=counts.GetValueOrDefault(kind)+1;
                var space=plan.Levels[f].FirstOrDefault(b=>
                    b.C.DistanceSquaredTo(new(bay.Position.X,bay.Position.Z))<.00001f);
                if(space is null)throw new InvalidOperationException("New room decor lacks reserved bay: "+kind);
                var meshes=bay.GetChildren().OfType<MeshInstance3D>().Where(m=>m.Mesh!=null).ToArray();
                if(meshes.Length is <1 or >10)throw new InvalidOperationException("Room material batch count "+kind);
                var box=meshes[0].GetAabb();
                foreach(var mesh in meshes.Skip(1))box=box.Merge(mesh.GetAabb());
                if(!box.HasVolume() || !box.IsFinite() || box.Position.Y<-.025f ||
                    box.End.Y>plan.Rise-.065f || box.Position.X<-space.W*.5f-.012f ||
                    box.End.X>space.W*.5f+.012f || box.Position.Z<-space.L*.5f-.012f ||
                    box.End.Z>space.L*.5f+.012f)
                    throw new InvalidOperationException($"Interior asset overhang {plan.Home.Key}/{f}/{kind} {box} vs {space.W} x {space.L}");
                if(sleep){
                    if(box.Position.Z<space.L*.5f-ServiceDepth(space)-.003f)
                        throw new InvalidOperationException($"New bed occupies the standing band {plan.Home.Key}/{f}/{kind}");
                    // A label or a pair of ladder rings cannot satisfy the
                    // test: sample the width and depth of the real mattress top.
                    var vertices=meshes.SelectMany(n=>n.Mesh!.GetFaces()).ToArray();
                    bool SurfaceAt(float y){
                        var mid=vertices.Where(p=>Abs(p.Y-y)<.019f).ToArray();
                        return mid.Length>=8 && mid.Max(p=>p.X)-mid.Min(p=>p.X)>1.59f &&
                            mid.Max(p=>p.Z)-mid.Min(p=>p.Z)>.44f;
                    }
                    if(!SurfaceAt(kind=="kasur-lantai"?.135f:.446f) ||
                       kind=="ranjang-susun" && !SurfaceAt(1.614f))
                        throw new InvalidOperationException($"Missing full sleep surface {plan.Home.Key}/{f}/{kind}");
                }
                // Features must have distinct human-scale silhouettes, not a
                // flat tile or invisible metadata that happens to fit the bay.
                if((kind=="mesin-jahit" && box.Size.Y<.98f) ||
                   (kind=="lemari-sekat" && box.Size.Y<1.35f) ||
                   (kind=="dapur-rendah" && (box.Size.Y<.88f || box.Size.Y>1.88f)))
                    throw new InvalidOperationException("Wrong silhouette for "+kind);
            }
        }
    }

    private static void FinishV2RoomChecks(Dictionary<string,int> counts){
        foreach(string required in new[]{"mesin-jahit","lemari-sekat","dapur-rendah","tikar-keluarga","kasur-lantai","dipan-laci","ranjang-susun"})
            if(counts.GetValueOrDefault(required)<1)throw new InvalidOperationException("Missing constructed example: "+required);
        GD.Print("KAV2_ROOM_MESH "+string.Join(" ",counts.OrderBy(kv=>kv.Key).Select(kv=>$"{kv.Key}={kv.Value}")));
    }
}
