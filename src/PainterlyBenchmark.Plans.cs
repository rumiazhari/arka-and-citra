using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Metres in lot coordinates. The back wall is at -D. Bay interiors run
    // towards the lane (+Z), always entered from the common room.
    private enum Household { Compact, Family, HomeBusiness, Boarding, ShopFlat }
    private enum FitOut { Simple, Standard, BuiltIn }
    private sealed record BayPlan(float Left,float Width,float Depth);
    private sealed record FloorPlan(Lot Lot,int Level,Household Use,FitOut Finish,
        BayPlan? Bedroom,BayPlan? Bath)
    {
        public bool WorkFront => Level==0 && Use==Household.HomeBusiness;
        public bool Single => Lot.Floors==1;
        public float Rear => -Lot.D+.15f;
        public bool Wardrobe => Bedroom is {Depth:>=3.66f,Width:>=2.62f};
        public bool Bunks => Use==Household.Family && Level==2;
        public bool CrossBed => Level==1 && (Lot.Id is "ACT1-RB-12" or "ACT1-RB-22");
        // The narrow rental uses a standard single mattress and a compact
        // 0.80 m bedside aisle instead of making an unrealistically thin bed.
        public float BedWidth => Level==1 && (Lot.Id is "ACT1-RB-10" or "ACT1-RB-19")?.90f:
            Min(Bunks || Use==Household.Boarding?1f:1.64f,Bedroom!.Width-1.06f);
    }

    private readonly List<FloorPlan> homes=new();
    private static FloorPlan PlanHome(Lot lot,int level,Household? requested=null)
    {
        var use=lot.Id switch {
            "Jahit" or "Apotek" or "Atelier" => Household.HomeBusiness,
            "Kost" or "KosTimur" => Household.Boarding,
            "Kios" => Household.ShopFlat,
            _ when lot.Floors==1 && lot.W<5.5f => Household.Compact,
            _ => Household.Family
        };
        use=requested??use;
        // Construction budgets describe joinery, not story or resident identities.
        var finish=lot.Roof=="seng" || use==Household.Boarding ? FitOut.Simple :
            lot.W>=6.1f || lot.Roof=="dak" ? FitOut.BuiltIn : FitOut.Standard;
        bool single=lot.Floors==1;
        float right=lot.W-.15f;
        const float bathWidth=1.94f;
        BayPlan? bath=level==0
            ? new(single?.15f:right-bathWidth,bathWidth,lot.D<7?1.94f:2.12f)
            : null;
        BayPlan? bed=null;
        if(single || level>0){
            // Reserve a continuous return aisle beside the 1.34 m stair void.
            // Wide single houses use the open gap as a separate wash recess.
            float left=single ? (lot.W>=6.1f?right-2.88f:.15f+bathWidth)
                : Max(2.48f,right-(use==Household.Boarding?2.43f:3.18f));
            if(level==1 && (lot.Id is "ACT1-RB-10" or "ACT1-RB-12" or "ACT1-RB-19"))left=2.28f;
            bed=new(left,right-left,Min(lot.D-3.36f,finish==FitOut.BuiltIn?3.74f:3.32f));
        }
        return new(lot,level,use,finish,bed,bath);
    }
}
