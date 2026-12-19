using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private readonly Dictionary<int,KaEdge> kaFixedPorchByYard=new();
    private int kaOldClear,kaOldShift,kaOldNoFit;
    private bool KaPlaceExistingInfill(KaStreetConstruction work,int yi,Vector2[] yard,int[] tri,
        KaApron apron,int kind,ref Vector2 centre,ref float room,out float canopy)
    {
        // Original game put a random drum stack or shrub in the largest
        // triangle. Once a shared yard becomes a functioning passing space,
        // this can visually block it while the old prop has no collision.
        // Reposition original pieces where they fit, don't pile them on top.
        var run=work.Approach[yi];float rigid=kind==0?.445f:kind==1?.414f:.095f;
        kaFixedPorchByYard.TryGetValue(yi,out var built);
        float courtMargin(Vector2 p){
            if(Geometry2D.IsPointInPolygon(p,apron.Points))return -1;
            float gap=RimDistance(apron.Points,p)-.06f;
            float approach=Geometry2D.GetClosestPointToSegment(p,run.From,run.Inside).DistanceTo(p)-.35f;
            gap=Min(gap,approach);
            if(built!=null){
                var offset=p-built.Back;float x=Max(0,Abs(offset.Dot(built.Along))-built.L*.5f),z=offset.Dot(built.Out);
                gap=Min(gap,new Vector2(x,Max(0,Max(-z,z-built.D))).Length()-.10f);
                var stand=built.P(built.WalkX,built.D+.365f);
                gap=Min(gap,Geometry2D.GetClosestPointToSegment(p,run.Inside,stand).DistanceTo(p)-.36f);
            }
            return gap;
        }
        float free(Vector2 p)=>Min(RimDistance(yard,p)-.025f,courtMargin(p));
        canopy=1.5f;float prior=free(centre);
        if(prior>=rigid){kaOldClear++;canopy=Min(1.5f,prior);return true;}
        float best=-1;var choice=centre;
        for(int i=0;i<tri.Length;i+=3){
            var p=yard[tri[i]];var q=yard[tri[i+1]];var r=yard[tri[i+2]];
            // Barycentric candidates lie in the real concave plot, unlike an
            // AABB grid or a bounding-circle rejection approximating the yard.
            for(int a=1;a<11;a++)for(int b=1;a+b<12;b++){
                var v=p*(a/12f)+q*(b/12f)+r*((12-a-b)/12f);
                float gap=free(v);if(gap>best){best=gap;choice=v;}
            }
        }
        if(best<rigid){kaOldNoFit++;canopy=0;return false;}
        centre=choice;room=RimDistance(yard,choice);canopy=Min(1.5f,best);kaOldShift++;return true;
    }
}
