using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static readonly string[] ShoreCohortCIds=["Kali-1-03","Kali-1-08","Kali-1-09","Kali-1-13","Kali-1-18"];
    private static readonly string[] ShoreCohortDIds=["Kali-2-28","Kali-2-29","Kali-2-30","Kali-2-41","Kali-2-42","Kali-2-43","Kali-2-44"];
    private static readonly string[] ShoreCohortCDDoorSamples=["Kali-1-03","Kali-1-09","Kali-2-42","Kali-2-44"];

    private void CheckShoreCohortCDPaths(Action<string,Node3D,Vector3[],int> grounded){
        var expected=PreviouslyVerifiedShoreIds.Concat(ShoreCohortAIds).Concat(ShoreCohortBIds)
            .Concat(ShoreCohortCIds).Concat(ShoreCohortDIds).OrderBy(s=>s,StringComparer.Ordinal);
        Expect(ShoreInteriorRoutes.Keys.OrderBy(s=>s,StringComparer.Ordinal).SequenceEqual(expected),
            "all 54 named shoreline houses are live; attachments are not dwellings");
        CheckNamedShorePaths(ShoreCohortCIds,"C",grounded);
        CheckNamedShorePaths(ShoreCohortDIds,"D",grounded);

        foreach(string id in new[]{"Kali-1-08","Kali-1-09"}){
            if(!ShoreInteriorRoutes.TryGetValue(id,out var home))continue;
            var room=home.Plan.GetNodeOrNull<Node3D>("Furnishings");
            bool crossBed=room!=null&&room.GetChildren().OfType<StaticBody3D>()
                .SelectMany(body=>body.GetChildren().OfType<CollisionShape3D>())
                .Any(s=>s.Shape is BoxShape3D box&&box.Size.X>=1.89f&&box.Size.Z is >=.87f and <=.91f);
            Expect(crossBed&&home.Bedside.DistanceTo(home.TableSide)>.45f,
                $"{id} keeps the full transverse mattress and distinct reachable bed/table stands");
        }

        var reserved=ShoreFarApproachYards();
        Expect(reserved.Count==ShoreCohortDIds.Length,"seven real final far-bank residential approaches reserve yard space");
        foreach(var id in ShoreCohortDIds){
            if(!ShoreInteriorRoutes.TryGetValue(id,out var home))continue;
            Vector2 Xz(Vector3 p){var w=home.Plan.ToGlobal(p);return new(w.X,w.Z);}
            var lane=Xz(home.Lane);var toe=Xz(home.Toe);var landing=Xz(home.Landing);
            Expect(reserved.Any(r=>r.HasPoint(lane)&&r.HasPoint(toe)&&r.Grow(.014f).HasPoint(landing)),
                $"{id} actual lane, toe and landing are inside one far-yard reservation");
        }

        // A reachable interior is not an isolated nav island: the new near-
        // bank and far-bank homes link to the same live shared MCK frontage.
        if(mckRoutes.Count!=1||mckRoutes[0].lot.Id!="ACT1-RB-25"||mckRoutes[0].wash.Length==0){
            Expect(false,"new shore homes use the established RB25 shared MCK");
            return;
        }
        var mck=mckRoutes[0].wash[0];
        bool UsesLegalCrossing(Vector3[] path,bool mustCross){
            bool inChannel=false;
            for(int i=1;i<path.Length;i++){
                var a=path[i-1];var b=path[i];
                int samples=Math.Max(1,(int)Mathf.Ceil(a.DistanceTo(b)/.24f));
                for(int j=0;j<=samples;j++){
                    var at=a.Lerp(b,j/(float)samples);
                    if(at.Z<=District.Bank(at.X)+.11f||at.Z>=District.Bank(at.X,2)-.11f)continue;
                    if(!District.Bridges.Any(h=>Mathf.Abs(at.X-h.X)<h.Width/2))return false;
                    inChannel=true;
                }
            }
            return inChannel||!mustCross;
        }
        foreach(string id in ShoreCohortCIds.Concat(ShoreCohortDIds)){
            if(!ShoreInteriorRoutes.TryGetValue(id,out var home))continue;
            var lane=home.Plan.ToGlobal(home.Lane);
            bool rightBank=id.StartsWith("Kali-2-",StringComparison.Ordinal);
            bool connects=PilotNav(lane,mck,out var there)&&PilotNav(mck,lane,out var back)&&
                UsesLegalCrossing(there,rightBank)&&UsesLegalCrossing(back,rightBank);
            Expect(connects,$"{id} shared MCK approach reachable there/back without an unguarded river shortcut");
        }
    }

    private void CheckShoreCohortCDDoors(int stage,Action<Vector3> interact,
        Func<Node3D,Vector3,Vector3,bool> hitLeaf,Func<Vector3,Vector3,bool> clear){
        if(stage==0&&ShoreInteriorRoutes.TryGetValue("Kali-1-03",out var reverse)){
            Expect(reverse.Open.X<reverse.Closed.X-reverse.DoorWidth,
                "Kali-1-03 leaf really slides left into the reversed pocket");
            // Offset left, within that pocket's swept width and within E
            // reach, rather than testing only the centre of the main opening.
            interact(reverse.Plan.ToGlobal(new Vector3(reverse.Closed.X-.25f,0,reverse.Closed.Z+.16f)));
            Expect(reverse.Door.Position.IsEqualApprox(reverse.Open),
                "Kali-1-03 reversed sweep refuses to shear through an occupied jamb");
        }
        CheckNamedShoreDoors(ShoreCohortCDDoorSamples,stage,interact,hitLeaf,clear);
    }
}
