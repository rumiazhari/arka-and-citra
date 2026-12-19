using Godot;
using System;
using System.Linq;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Opt-in A/A + A/B + normal-only control with no alteration of camera between
    // captures. A fixed frame count (rather than sleeps) is used in GUI/CI alike.
    private bool budgetProof,budgetCheck;
    private int budgetSlot,budgetStage,budgetFrames;
    private static readonly int[] BudgetFrames=[0,2,5]; // actual brick lane, paved road, folded rooftop
    private static readonly FinishKind[] BudgetKinds=[FinishKind.Brick,FinishKind.Asphalt,FinishKind.Zinc];
    private static readonly string[] BudgetStates=["sumber","ulang","terukur","normal"];
    private void CaptureBudgetProof(){
        try{
            if(budgetFrames++==0){
                if(budgetSlot>=BudgetFrames.Length){GetTree().Quit();return;}
                var focus=BudgetKinds[budgetSlot];
                if(budgetStage==0){proofIndex=BudgetFrames[budgetSlot];ProofCamera();}
                if(!stillWeather)throw new InvalidOperationException("Relief A/B requires --still for repeatable skies");
                bool resolved=budgetStage==2;
                // Other finishes always run identically. 'normal' disables only
                // the source-depth march on the actual target material (not its
                // normal, pigment, AO, lighting or any geometry).
                var matches=materials.Values.Where(m=>(FinishKind)m.GetShaderParameter("surface_id").AsInt32()==focus).ToArray();
                if(matches.Length==0)throw new InvalidOperationException($"No live {focus} material at fixed real camera");
                foreach(var m in matches){
                    m.SetShaderParameter("measured_relief",resolved);
                    m.SetShaderParameter("parallax",budgetStage!=3);
                    if(m.GetShaderParameter("measured_relief").AsBool()!=resolved || m.GetShaderParameter("parallax").AsBool()!=(budgetStage!=3))
                        throw new InvalidOperationException($"Failed to update existing {focus} instance for real camera");
                }
                return;
            }
            if(budgetFrames<4)return;
            if(!budgetCheck){
                using var frame=GetViewport().GetTexture().GetImage();
                if(frame==null || frame.IsEmpty() || frame.GetWidth()<128)throw new InvalidOperationException("No rendered image, use an actual graphics device");
                string fn=$"relief-{tier.ToString().ToLowerInvariant()}-{ProofNames[proofIndex]}-{BudgetStates[budgetStage]}.png";
                if(frame.SavePng(ReviewFile(fn))!=Error.Ok)throw new InvalidOperationException(fn);
            }
            if(++budgetStage==BudgetStates.Length){budgetStage=0;budgetSlot++;}
            budgetFrames=0;
            if(budgetSlot==BudgetFrames.Length){
                GD.Print($"KAV2_RELIEF tier={tier} game_cameras=3 material_switches=12 frames={(budgetCheck?0:12)}");
                GetTree().Quit();
            }
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
