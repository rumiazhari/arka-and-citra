using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Supplemental—not a replacement for the unchanged 4.5 m market route.
    // Both measurement and camera use the map's exact road 362 beside two
    // registered RW07/RT12 homes. No new doorway, warped field of view, moved
    // house, or unlocked collision is needed to obtain either player view.
    private void V2RW07Start(bool pictures){
        v2Pictures=pictures;v2Route=V2RW07Traverse().GetEnumerator();
        if(!pictures)V2ProofTick();
    }
    private static (float? height,float sky) V2RW07Slice(Persil[] pair,Vector2 centre,Vector2 axis,float wallWidth,float floor){
        const int beams=81;
        var nearest=Enumerable.Repeat(float.PositiveInfinity,beams).ToArray();
        var n=axis.Orthogonal();var probe=new Vector2[beams];
        for(int i=0;i<beams;i++)probe[i]=centre+((i+.5f)/beams-.5f)*wallWidth*n;
        Rect2 area=new(probe[0],Vector2.Zero);area=area.Expand(probe[^1]).Grow(.025f);
        foreach(var lot in pair){
            if(lot.Shell==null || !lot.Detail)throw new InvalidOperationException("RW07 shell was not streamed at first-person detail");
            foreach(var node in lot.Shell.FindChildren("*","MeshInstance3D",true,false)){
                if(node is not MeshInstance3D j || !j.IsVisibleInTree() || j.Mesh==null)continue;
                var f=j.Mesh.GetFaces();var xf=j.GlobalTransform;
                for(int t=0;t+2<f.Length;t+=3){
                    var a=xf*f[t];var b=xf*f[t+1];var c=xf*f[t+2];
                    if(Mathf.Max(a.Y,Mathf.Max(b.Y,c.Y))<floor+2.02f ||
                       Mathf.Min(a.Y,Mathf.Min(b.Y,c.Y))>floor+7.4f)continue;
                    var A=new Vector2(a.X,a.Z);var B=new Vector2(b.X,b.Z);var C=new Vector2(c.X,c.Z);
                    var box=new Rect2(A,Vector2.Zero).Expand(B).Expand(C).Grow(.0001f);
                    if(!area.Intersects(box,true))continue;
                    var ba=B-A;var ca=C-A;float det=ba.Cross(ca);if(Mathf.Abs(det)<.000001f)continue;
                    for(int k=0;k<beams;k++){
                        var p=probe[k];if(!box.HasPoint(p))continue;var pa=p-A;
                        float u=pa.Cross(ca)/det,v=ba.Cross(pa)/det;
                        if(u<-.0001f || v<-.0001f || u+v>1.0001f)continue;
                        float y=(a.Y+u*(b.Y-a.Y)+v*(c.Y-a.Y))-floor;
                        if(y>=2.02f && y<=7.4f)nearest[k]=Mathf.Min(nearest[k],y);
                    }
                }
            }
        }
        int open=nearest.Count(float.IsPositiveInfinity);
        return (open<beams?nearest.Min():null,open*wallWidth/beams);
    }
    private IEnumerable<V2Pose> V2RW07Traverse(){
        var corridor=new Vector2(251.160f,617.317f);var turn=new Vector2(259.712f,611.961f);
        var outer=new Vector2(263.998f,612.967f);var axis=corridor.DirectionTo(turn);
        var start=corridor+axis*3.40f;LeaveHouse();feet=start;lastBlock=new(-500,-500);StreamKota();
        SetFirstPerson(true);guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;
        void Need(bool ok,string note){if(!ok)throw new InvalidOperationException($"RW07 {note} at {feet}");}
        int steps=0;float distance=0;
        void Go(Vector2 aim){
            var from=feet;int n=Math.Max(1,Mathf.CeilToInt(from.DistanceTo(aim)/.16f));
            for(int i=1;i<=n;i++){var t=from.Lerp(aim,(float)i/n);
                Need(StrideKota(t-feet) && feet.DistanceTo(t)<.003f,"character sweep");
                if(BlockOf(feet)!=lastBlock)StreamKota();steps++;
            }
            StreamKota();distance+=from.DistanceTo(aim);
        }
        Need(CanWalk(feet),"spawn");
        var dark=corridor+axis*6.99f;Go(dark);
        var h1=parcels.Single(h=>h.Key==732725);var h2=parcels.Single(h=>h.Key==547794);
        Need(h1.RW==7 && h2.RW==7 && h1.RT==12 && h2.RT==12 && h1.Families+h2.Families>=2,"registry");
        var d1=Geometry2D.GetClosestPointToSegment(feet,h1.V[0],h1.V[1]);var d2=Geometry2D.GetClosestPointToSegment(feet,h2.V[0],h2.V[1]);
        float width=d1.DistanceTo(d2);Need(width>1.25f && width<1.30f,"measured lane width");
        // Require actual clean room for the avatar to turn shoulders at this mark.
        int shoulders=0;
        foreach(int sign in new[]{-1,1}){var origin=feet;Go(origin+axis.Orthogonal()*(.19f*sign));Go(origin);shoulders++;}
        var cuts=new List<object>();float minSky=width;int eaves=0;float? floorToEave=null;
        // Cross section follows the real frontage bunches over 2.4 metres,
        // not a plan-width prediction. Roof indices contain no light result:
        // these are upward triangle hits on the two actual LOD shells only.
        foreach(float offset in new[]{-.95f,-.50f,0f,.50f,.95f,1.40f}){
            var p=dark+axis*offset;var (head,sky)=V2RW07Slice([h1,h2],p,axis,width,Grade(p));
            if(head is float ht){eaves++;floorToEave=Mathf.Min(floorToEave??ht,ht);}
            minSky=Mathf.Min(minSky,sky);cuts.Add(new{offset,clear_sky_m=sky,min_overhead_m=head});
        }
        Need(eaves>=1 && minSky<width-.1f,"missing physical overhead faces");
        GD.Print("KAV2_RW07_POTONG "+JsonSerializer.Serialize(new{road=362,rw=7,rt=12,walls=new[]{h1.Key,h2.Key},measured_width_m=width,min_sky_m=minSky,min_overhead_m=floorToEave,walked_shoulders=shoulders,cuts}));
        yield return new("rw07-bawah-teritis",turn,1.85f);
        Go(turn);var mouth=turn.Lerp(outer,.70f);Go(mouth);
        yield return new("rw07-balik-dari-simpang",dark,1.87f);
        Go(turn);Go(start);Need(feet.DistanceTo(start)<.004f && !Indoors,"return");
        GD.Print("KAV2_RW07 "+JsonSerializer.Serialize(new{one_spawn=true,stops=2,steps,distance,returned=true}));
    }
}
