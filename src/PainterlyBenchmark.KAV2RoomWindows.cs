using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly record struct V2SashCut(float X,float Half,float Sill,float Head,bool Street,KAV2LaneUse Role=KAV2LaneUse.None);
    private static bool V2MayHaveHatch(Persil h)=>h.Use is 1 or 3 or 5 or 6 or 7 or 8 or 10 or 11 or 12 or 13 or 14;

    // Frontage and party-wall cuts must correspond to the outside of the
    // *same* storey, not a procedurally blue rectangle on each inner face.
    // Local floor zero differs slightly from exterior base on sloping sites.
    private int V2Cuts(Persil h,int f,int edge,float baseShift,Span<V2SashCut> result,bool planning){
        float w=h.V[edge].DistanceTo(h.V[(edge+1)%h.V.Length]);
        if(edge==0){
            if(w<1.63f || f==0 && w<3.15f)return 0;
            int nr=0,avoid=0;KAV2Hatch work=default;
            if(f==0 && V2MayHaveHatch(h)){
                if(planning){
                    // Do not change a household's fitted layout merely because
                    // its shell has streamed in or out. This side is never the
                    // possible serving hatch's side in the exterior recipe.
                    avoid=h.Key%2==0?-1:1;
                }else{
                    work=KAV2ServingOpening(h);if(work.Active)avoid=work.Side;
                }
            }
            float half=(Min(1.41f,w*.306f)-.12f)*.5f;
            foreach(int sign in new[]{-1,1}){
                if(sign==avoid){
                    if(work.Active){
                        var role=h.Use==7?KAV2LaneUse.Jahit:h.Use==6?KAV2LaneUse.Cuci:KAV2LaneUse.Toko;
                        result[nr++]=new(w*.5f+(work.L+work.R)*.5f,(work.R-work.L)*.5f,
                            work.Sill+baseShift,work.Head+baseShift,true,role);
                    }
                    continue;
                }
                float x=w*(.5f+.30f*sign),left=x-half,right=x+half;
                // Around the minimum frontage the two exterior frame edges
                // can differ by 1-2 cm; never saw into a moving door jamb.
                if(f==0){
                    if(sign<0)right=Min(right,(w-h.EntryWidth)*.5f-.027f);
                    else left=Max(left,(w+h.EntryWidth)*.5f+.027f);
                }
                if(right-left>=.18f)
                    result[nr++]=new((left+right)*.5f,(right-left)*.5f,.98f+baseShift,2.02f+baseShift,true);
            }
            return nr;
        }
        // Lane-facing workshop/service openings have their own measured span
        // and replace, rather than stack on, the ordinary ground window. The
        // broad no-street plan audit must not populate the street index early.
        if(!planning && f==0 && paths.Count>0){
            var q=KAV2SideBaysFor(h)[edge];
            if(q.Active){
                result[0]=new(w*.5f+(q.L+q.R)*.5f,(q.R-q.L)*.5f,q.Sill+baseShift,q.Head+baseShift,false,q.Role);
                return 1;
            }
        }
        if(w<=2.3f)return 0;
        float rise=2.79f+(h.Key%8)*.067f;
        float shellY=Grade(h.Door)+.078f+f*rise;
        float nominal=shellY+1.2f,head=nominal+.66f;
        float actual=KAV2FreeSill(nominal,KAV2SideProfileFor(h)[edge].Cover);
        if(head-actual<.235f)return 0;
        result[0]=new(w*.5f,.47f,actual-shellY+baseShift,head-shellY+baseShift,false);
        return 1;
    }

    private Vector2? V2WindowFocus(Persil h,int f){
        float best=float.NegativeInfinity;Vector2? target=null;
        Span<V2SashCut> cuts=stackalloc V2SashCut[2];
        float baseShift=Grade(h.Door)+.078f-(h.V.Max(Grade)+.105f);
        for(int edge=0;edge<h.V.Length;edge++){
            var a=h.V[edge];var axis=a.DirectionTo(h.V[(edge+1)%h.V.Length]);
            int n=V2Cuts(h,f,edge,baseShift,cuts,true);
            for(int j=0;j<n;j++){
                var c=cuts[j];Vector2 p=a+axis*c.X-axis.Orthogonal()*.18f;
                float area=c.Half*2*(c.Head-c.Sill);
                float score=1.7f*area+(c.Street?.30f:0)-.115f*p.DistanceTo(h.Door);
                if(score>best){best=score;target=p;}
            }
        }
        // A wholly blind tiny plot gets no made-up desk target.
        return target;
    }

    // Compare independently in *world* height with the outside roof coverage
    // and the real door jamb. This is a static wall audit, not a lighting test.
    private void V2CheckRoomWindows(){
        int full=0,clerestory=0,blank=0,front=0;float error=0;
        Span<V2SashCut> c=stackalloc V2SashCut[2];
        foreach(var h in parcels){
            var profiles=KAV2SideProfileFor(h);
            float shell=Grade(h.Door)+.078f,floor=h.V.Max(Grade)+.105f,rise=2.79f+(h.Key%8)*.067f;
            for(int f=0;f<h.Floors;f++)for(int e=0;e<h.V.Length;e++){
                int n=V2Cuts(h,f,e,shell-floor,c,false);float len=h.V[e].DistanceTo(h.V[(e+1)%h.V.Length]);
                if(e==0){
                    for(int i=0;i<n;i++){
                        var s=c[i];if(s.X-s.Half<0 || s.X+s.Half>len ||
                           f==0 && s.X+s.Half>=(len-h.EntryWidth)/2 && s.X-s.Half<=(len+h.EntryWidth)/2)
                            throw new InvalidOperationException($"Interior sash across door {h.Key}");
                        front++;
                    }
                    continue;
                }
                if(n>0 && c[0].Role!=KAV2LaneUse.None)continue;
                if(len<=2.30f)continue;
                float outside=shell+f*rise+1.20f,head=outside+.66f;
                float cleared=KAV2FreeSill(outside,profiles[e].Cover);
                if(head-cleared<.235f){if(n!=0)throw new InvalidOperationException("False party-wall window "+h.Key);blank++;continue;}
                if(n!=1)throw new InvalidOperationException("Side window disagrees with real facade "+h.Key);
                float here=floor+f*rise;
                error=Max(error,Max(Abs(here+c[0].Sill-cleared),Abs(here+c[0].Head-head)));
                if(cleared>outside+.001f)clerestory++;else full++;
            }
        }
        if(blank<100 || clerestory<10 || full<100 || front<100 || error>.001f)
            throw new InvalidOperationException($"Window population {full}/{clerestory}/{blank}, mismatch {error}");
        GD.Print(FormattableString.Invariant($"KAV2_ROOM_WINDOWS full={full} high={clerestory} blind={blank} front={front} world_error_m={error:F5}"));
    }

    private void V2CheckLaneWindows(){
        int tested=0;float worst=0;Span<V2SashCut> c=stackalloc V2SashCut[2];
        foreach(var (id,e) in new[]{(431565,2),(901977,2),(364393,7),(41006,3)}){
            var h=parcels.First(v=>v.Key==id);var q=KAV2SideBaysFor(h)[e];
            float inner=h.V.Max(Grade)+.105f,shell=Grade(h.Door)+.078f;
            int n=V2Cuts(h,0,e,shell-inner,c,false);
            if(!q.Active || n!=1 || c[0].Role!=q.Role)throw new InvalidOperationException("Unmatched interior street bay "+id);
            Vector2 a=h.V[e],axis=a.DirectionTo(h.V[(e+1)%h.V.Length]);
            var p=a+axis*c[0].X;
            worst=Max(worst,Max(p.DistanceTo(q.At((q.L+q.R)*.5f,0)),Max(
                Abs(inner+c[0].Sill-(shell+q.Sill)),Abs(inner+c[0].Head-(shell+q.Head)))));
            if(Abs(c[0].Half*2-(q.R-q.L))>.001f)throw new InvalidOperationException("Inner service width "+id);
            tested++;
        }
        if(worst>.001f)throw new InvalidOperationException("Inside/outside street bay mismatch "+worst);
        GD.Print(FormattableString.Invariant($"KAV2_LANE_WINDOWS matches={tested} max_m={worst:F5}"));
    }

    // Opaque frosted pane or glazed clerestory, not simulated view of an
    // unloaded neighbour. Jambs/sill have a measurable depth; the inner wall
    // is cut around the pane, not left intact behind a painted sticker.
    private static void V2BuildSash(KitRoom skin,V2SashCut c,Func<float,float,float,Vector3> V){
        float l=c.X-c.Half,r=c.X+c.Half,lo=c.Sill,hi=c.Head;
        var plaster=skin.Part(FinishKind.Limewash).Shape;var timber=skin.Part(FinishKind.Wood);
        var glass=skin.Part(FinishKind.Glass).Shape;var iron=skin.Part(KAMetal);
        var edge=new Color("#9f9c82");const float inner=.014f,recess=-.026f;
        plaster.FlatQuad(V(l,lo,inner),V(l,hi,inner),V(l,hi,recess),V(l,lo,recess),edge);
        plaster.FlatQuad(V(r,lo,recess),V(r,hi,recess),V(r,hi,inner),V(r,lo,inner),edge);
        plaster.FlatQuad(V(l,hi,recess),V(r,hi,recess),V(r,hi,inner),V(l,hi,inner),edge);
        plaster.FlatQuad(V(l,lo,inner),V(r,lo,inner),V(r,lo,recess),V(l,lo,recess),edge);
        if(c.Role!=KAV2LaneUse.None){
            // Back of a working doorway-side display. It stays opaque: neither
            // visiting a shop nor a close photograph makes a blind look-through.
            bool household=c.Role is KAV2LaneUse.Keluarga or KAV2LaneUse.Dapur or KAV2LaneUse.Cuci;
            var infill=household?timber:iron;
            var backing=new Color(household?"#897459":"#777e74");
            infill.Shape.FlatQuad(V(l,lo,recess),V(r,lo,recess),V(r,hi,recess),V(l,hi,recess),backing);
            foreach(float y in new[]{lo,hi})timber.Beam(V(l-.022f,y,.017f),V(r+.022f,y,.017f),.025f,"#79634b",4);
            foreach(float x in new[]{l,r})timber.Beam(V(x,lo,.017f),V(x,hi,.017f),.025f,"#79634b",4);
            int ribs=household?3:6;
            for(int i=1;i<=ribs;i++){
                float y=Mathf.Lerp(lo,hi,i/(ribs+1f));
                infill.Beam(V(l+.018f,y,-.002f),V(r-.018f,y,-.002f),household?.013f:.009f,household?"#8f7c5e":"#848b7d",4);
            }
            float sx=c.X+c.Half*.51f,y0=Mathf.Lerp(lo,hi,.55f);
            iron.Beam(V(sx-.046f,y0+.006f,.018f),V(sx+.046f,y0+.006f,.018f),.011f,"#52594e",6);
            infill.Shape.FlatQuad(V(l-.028f,lo-.018f,0),V(r+.028f,lo-.018f,0),
                V(r+.028f,lo-.014f,.087f),V(l-.028f,lo-.014f,.087f),backing.Lightened(.095f));
            return;
        }
        // Match the alternating muted panes outside; no emissive interior face.
        var color=new Color(c.Street?"#6f8c89":hi-lo<.43f?"#566c68":"#71817b");
        glass.FlatQuad(V(l,lo,recess),V(r,lo,recess),V(r,hi,recess),V(l,hi,recess),color);
        foreach(float x in new[]{l,r})timber.Beam(V(x,lo-.014f,.019f),V(x,hi+.014f,.019f),.024f,"#765e48",4);
        foreach(float y in new[]{lo,hi})timber.Beam(V(l-.027f,y,.021f),V(r+.027f,y,.021f),.024f,"#786952",4);
        var sill=timber.Shape;
        sill.FlatQuad(V(l-.036f,lo-.015f,-.004f),V(r+.036f,lo-.015f,-.004f),
            V(r+.036f,lo-.014f,.066f),V(l-.036f,lo-.014f,.066f),new("#ad9775"));
        if(c.Street){
            foreach(float ratio in new[]{-.58f,0f,.58f}){
                float x=c.X+c.Half*ratio;
                iron.Beam(V(x,lo+.012f,.026f),V(x,hi-.012f,.026f),.012f,"#5e655c",7);
            }
        }else{
            int slats=Math.Clamp((int)Ceiling((hi-lo)/.155f),2,5);
            for(int i=0;i<slats;i++){
                float y=lo+(hi-lo)*(i+.5f)/slats;
                timber.Shape.FlatQuad(V(l+.016f,y-.019f,.031f),V(r-.016f,y-.019f,.031f),
                    V(r-.016f,y+.022f,.008f),V(l+.016f,y+.022f,.008f),new("#798178"));
            }
        }
    }
}
