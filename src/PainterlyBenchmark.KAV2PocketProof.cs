using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Independent walk-in shots of actual public yards. Raw numerical coordinates
    // deliberately match the baseline and do not reference candidate-only types.
    // These are three independent spawns, not part of the one-spawn return route.
    private IEnumerable<V2Pose> V2PocketWalk()
    {
        var yards=new (string label,Vector2 target,Vector2 approach,float y)[]{
            ("halte-warung-rw01",new(-31.248f,74.264f),new(-29.681f,70.739f),1.11f),
            ("teras-baca-rw07",new(4.047f,633.258f),new(4.754f,630.692f),1.04f),
            ("ceruk-cuci",new(-290.091f,617.453f),new(-292.535f,616.545f),.87f)};
        int passes=0;
        foreach(var (label,target,approach,height) in yards){
            LeaveHouse();feet=approach;lastBlock=new(-500,-500);StreamKota();
            if(!CanWalk(feet))throw new InvalidOperationException($"Pocket {label}: invalid street position");
            var sightline=feet.DirectionTo(target);
            var shot=approach+sightline*.28f;
            if(!StrideKota(shot-feet) || feet.DistanceTo(shot)>.003f)throw new InvalidOperationException($"Pocket approach blocked: {label}");
            SetFirstPerson(true);passes++;
            yield return new(label,target,height);
            if(!StrideKota(approach-feet) || feet.DistanceTo(approach)>.003f)throw new InvalidOperationException($"Pocket exit blocked: {label}");
        }
        GD.Print("KAV2_POCKETS "+JsonSerializer.Serialize(new{spawns=yards.Length,approaches=passes,returns=passes}));
    }
}
