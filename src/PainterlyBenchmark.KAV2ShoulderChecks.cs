using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Independent test of actual rendered-foot height + sweeps across the
    // dropped opening. A teleport is used ONLY between remote neighbourhoods.
    // Each individual shoulder must be entered and exited via StrideKota.
    private async void KaCheckShoulderCrossings()
    {
        try{
            using var src=typeof(PainterlyBenchmark).Assembly.GetManifestResourceStream("KAShoulders")!;
            using var survey=JsonDocument.Parse(src);
            var table=survey.RootElement.GetProperty("sections").EnumerateArray().ToArray();
            int tries=0,ok=0,hero=0,deck=0;bool full=OS.GetCmdlineUserArgs().Contains("--semua-bahu");
            foreach(var row in table){
                int id=row[0].GetInt32(),r=row[1].GetInt32(),k=row[4].GetInt32();
                float station=row[3].GetSingle();
                bool onHero=(r==8&&station>=616&&station<=667)||(r==14&&station>=176&&station<=226);
                if(!full && !onHero && id%23!=3)continue;
                var pts=row[5].EnumerateArray().ToArray();
                // Two samples on every built frontage: (a) the lower access and
                // (b) a higher portion where this should actually raise the feet.
                int low=Array.FindIndex(pts,x=>x[4].GetSingle()<.16f && x[4].GetSingle()>.08f);
                int high=Array.FindIndex(pts,x=>x[4].GetSingle()>.90f);
                if(low<0||high<0)throw new InvalidOperationException($"bad doorway shape {id}");
                LeaveHouse();lastBlock=new(-500,-500);
                bool sameBlock=false;
                foreach(int i in new[]{low,high}){
                    var v=pts[i];var outer=new Vector2(v[0].GetSingle(),v[1].GetSingle());
                    var toe=new Vector2(v[2].GetSingle(),v[3].GetSingle());var inward=toe.DirectionTo(outer);
                    var lead=toe-inward*.50f;var target=toe.Lerp(outer,.54f);float opening=v[4].GetSingle();
                    if(!sameBlock){feet=lead;StreamKota();sameBlock=true;}
                    else{
                        // Move between stations within the asphalt strip; no
                        // bypass of an occupied counter and no camera trick.
                        if(!StrideKota(lead-feet)||feet.DistanceTo(lead)>.003f){
                            GD.PrintErr($"KAV2_BAHU_LINK_BLOCKED house={id} road={r} at={feet} to={lead}");
                            tries++;continue;
                        }
                    }
                    tries++;bool pass=CanWalk(feet)&&StrideKota(target-feet)&&feet.DistanceTo(target)<.003f;
                    if(pass){
                        float x=k==2?.33f:.21f;
                        float hipY=Grade(toe.Lerp(outer,x))+.073f+.073f*opening;
                        float outerY=Grade(outer)+.082f+.094f*opening;
                        float expected=Mathf.Lerp(hipY,outerY,(.54f-x)/(1-x));
                        // 5mm tolerance allows a true cross-grade slope and float
                        // quantization. Old asphalt is too low at the high check.
                        var y=WalkingPoint().Y;
                        pass=Abs(y-expected)<.005f;
                        if(!pass)GD.PrintErr($"KAV2_BAHU_HEIGHT house={id} y={y:F5} mesh_expected={expected:F5} raw_grade={Grade(target):F5}");
                        if(pass&&opening>.9f)deck++;
                    }
                    pass=pass&&StrideKota(lead-feet)&&feet.DistanceTo(lead)<.003f;
                    if(!pass)GD.PrintErr($"KAV2_BAHU_BLOCKED house={id} road={r} sample={i} at={feet} from={lead} to={target}");
                    else if(onHero)hero++;
                    if(pass)ok++;
                }
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            GD.Print($"KAV2_BAHU_WALK passes={ok}/{tries} hero={hero} elevated={deck} mode={(full?"all":"sample")}");
            GetTree().Quit(tries>10 && ok==tries && deck==tries/2?0:1);
        }catch(Exception ex){GD.PrintErr(ex);GetTree().Quit(1);}
    }
}
