using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Cohort B adds only these measured lots. The two boundary banks are
    // sampled by the same grounded lane-to-furniture tests, not the atlas.
    private static readonly string[] ShoreCohortBIds=[
        "Kali-1-01","Kali-1-05","Kali-1-06","Kali-1-12","Kali-1-14","Kali-1-16",
        "Kali-1-17","Kali-1-21","Kali-1-24",
        "Kali-2-32","Kali-2-33","Kali-2-35","Kali-2-39","Kali-2-45","Kali-2-50","Kali-2-52","Kali-2-53"
    ];
    private static readonly string[] ShoreCohortBDoorSamples=["Kali-1-16","Kali-1-24","Kali-2-33"];

    private void CheckShoreCohortBPaths(Action<string,Node3D,Vector3[],int> grounded){
        var expected=PreviouslyVerifiedShoreIds.Concat(ShoreCohortAIds).Concat(ShoreCohortBIds)
            .OrderBy(s=>s,StringComparer.Ordinal);
        Expect(ShoreInteriorRoutes.Keys.OrderBy(s=>s,StringComparer.Ordinal).SequenceEqual(expected),
            "exact 42 live shoreline homes after admitting the 17 named Cohort B houses");
        CheckNamedShorePaths(ShoreCohortBIds,"B",grounded);
        foreach(string id in new[]{"Kali-1-16","Kali-1-24"}){
            if(!ShoreInteriorRoutes.TryGetValue(id,out var home))continue;
            const float aperture=.92f,overrun=.028f;
            Expect(Mathf.Abs(home.DoorWidth-aperture)<.002f&&
                Mathf.Abs(Mathf.Abs(home.Open.X-home.Closed.X)-aperture-overrun)<.002f,
                $"{id} retains the measured 92 cm tight door pocket, not a widened QA doorway");
        }
    }

    private void CheckShoreCohortBDoors(int stage,Action<Vector3> interact,
        Func<Node3D,Vector3,Vector3,bool> hitLeaf,Func<Vector3,Vector3,bool> clear)=>
        CheckNamedShoreDoors(ShoreCohortBDoorSamples,stage,interact,hitLeaf,clear);
}
