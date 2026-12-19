using System;
using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Exact sheet plane, not the frontage's rectangular ground collision
    // proxy. The crosswalk audit only flags overlap of opposing, independent
    // canopies at the same height; layered domestic shades are legitimate.
    private sealed record KAV2EaveProbe(int Home,int Edge,Vector2 Mid,Vector2 Normal,
        Vector2[] Poly,Rect2 Bounds,float Ground,float Spring,float Eave,float Depth){
        public float Y(Vector2 p)=>Ground+Spring+(Eave-Spring)*(p-Mid).Dot(Normal)/Depth;
    }
    private static float KAV2SheetIntersection(KAV2EaveProbe left,KAV2EaveProbe right)
    {
        var result=Geometry2D.IntersectPolygons(left.Poly,right.Poly);
        float total=0;
        foreach(var ring in result){
            float area=KAV2Area2(ring);if(area<.018f)continue;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            foreach(var p in ring){float diff=left.Y(p)-right.Y(p);low=Min(low,diff);high=Max(high,diff);}
            // 65 mm folded eave lip. Report the common 2D footprint of the
            // touching pair, not an area of physical contact measured in 3D.
            if(low<=.065f && high>=-.065f)total+=area;
        }
        return total;
    }
    private static void KAV2SheetProbeControls(){
        Vector2[] a=[new(0,0),new(1,0),new(1,1),new(0,1)];
        Vector2[] b=[new(.5f,.3f),new(.5f,1.3f),new(1.5f,1.3f),new(1.5f,.3f)];
        var first=new KAV2EaveProbe(1,2,new(0,0),Vector2.Right,a,new(0,0,1,1),0,2.5f,2.5f,1);
        var other=new KAV2EaveProbe(2,2,new(1,1),Vector2.Left,b,new(.5f,.3f,1,1),0,2.5f,2.5f,1);
        float touch=KAV2SheetIntersection(first,other);
        if(Abs(touch-.35f)>.001f || KAV2SheetIntersection(first,other with{Ground=.4f})!=0f ||
            KAV2SheetIntersection(first,other with{Ground=.066f})!=0f ||
            Abs(KAV2SheetIntersection(first,other with{Ground=.064f})-.35f)>.001f)
            throw new InvalidOperationException($"KAV2 kontrol atap bertemu/bertumpuk salah: {touch}");
    }
    private void KAV2CanopyCensus()
    {
        KAV2SheetProbeControls();
        var spatial=new Dictionary<Vector2I,List<KAV2EaveProbe>>();
        int count=0,laneCount=0,fronts=0,upperFronts=0,corners=0,possible=0,pairs=0;double common=0;float worst=0;
        var stories=new List<string>();var ward=new int[10];
        var seen=new HashSet<KAV2EaveProbe>();
        void Add(Persil h,int edge,Vector2 mid,Vector2 normal,Vector2[] polygon,float spring,float eave,float d){
            var bounds=new Rect2(polygon[0],Vector2.Zero);foreach(var p in polygon)bounds=bounds.Expand(p);
            var entry=new KAV2EaveProbe(h.Key,edge,mid,normal,polygon,bounds,Grade(h.Door)+.078f,spring,eave,d);
            var a=KAV2FootCell(bounds.Position);var b=KAV2FootCell(bounds.End);
            seen.Clear();
            for(int u=a.X;u<=b.X;u++)for(int v=a.Y;v<=b.Y;v++){
                var cell=new Vector2I(u,v);if(!spatial.TryGetValue(cell,out var batch))spatial.Add(cell,batch=new());
                foreach(var old in batch){
                    if(old.Home==entry.Home || old.Normal.Dot(normal)>-.67f ||
                        !old.Bounds.Intersects(bounds,false) || !seen.Add(old))continue;
                    possible++;
                    float area=KAV2SheetIntersection(old,entry);
                    if(area==0)continue;
                    pairs++;common+=area;worst=Max(worst,area);
                    if(stories.Count<9)stories.Add($"{old.Home}:{old.Edge}/{entry.Home}:{edge}:{area:F3}m2");
                }
                batch.Add(entry);
            }
            count++;
        }
        foreach(var h in parcels){
            var bays=KAV2SideBaysFor(h);
            foreach(var q in bays){
                if(!q.Active)continue;
                Add(h,q.Edge,q.Mid,q.Normal,[q.At(q.EL,0),q.At(q.ER,0),q.At(q.ER,q.Z),q.At(q.EL,q.Z)],q.Spring,q.Eave,q.Z);
                laneCount++;ward[h.RW]++;
                if(q.Elbow!=0){
                    corners++;var c=q.Corner;var f=h.Out;var ib=c+(h.Door-c).Normalized()*q.FrontInset;
                    var frontRim=ib+f*q.FrontLip;var mit=c+q.Normal*q.Z+f*q.FrontLip;
                    // Front collar and side return join along a raised diagonal.
                    // Measure their actual thickness against opposite overhangs.
                    Add(h,100+q.Edge,c,f,[ib,c,mit,frontRim],q.Spring,q.Eave,q.FrontLip);
                    Add(h,200+q.Edge,c,q.Normal,[c,c+q.Normal*q.Z,mit],q.Spring,q.Eave,q.Z);
                }
            }
            var fr=KAV2FrontFor(h);
            if(fr.Kind!=KAFrontKind.Plain){
                var dir=h.V[0].DirectionTo(h.V[1]);var start=h.Door-h.Out*.012f;
                var a=start+dir*fr.Left;var b=start+dir*fr.Right;
                bool upper=fr.Kind is KAFrontKind.ZincBay or KAFrontKind.TimberBay or KAFrontKind.ScreenLoggia;
                float extra=upper?Min(fr.Reach+.053f,fr.Reach*1.10f):fr.Reach;
                float ht=fr.Kind switch { KAFrontKind.LeanTo=>fr.Rise-.015f,KAFrontKind.VentEave=>fr.Rise+.26f,
                    KAFrontKind.ScreenLoggia=>fr.Rise*2-.045f,_=>fr.Rise*2-.04f};
                float dip=fr.Kind switch{ KAFrontKind.LeanTo=>.17f,KAFrontKind.VentEave=>.066f,KAFrontKind.ScreenLoggia=>.085f,_=>.095f};
                Add(h,-1,start,h.Out,[a,b,b+h.Out*(extra+.012f),a+h.Out*(extra+.012f)],ht,ht-dip,extra+.012f);upperFronts++;
            }
            float w=h.Width;if(w<=1.86f)continue;
            float road=KAV2RoadWidthAt(h.Door+h.Out*.35f);
            float half=h.Use==0?Min(w*.43f,1.12f+.10f*(h.Key%4)):Min(w*.46f,3.45f);
            float room=w*.5f-half-.06f;
            float shift=h.Use==0&&room>0 ? (h.Key%2==0?1:-1)*Min(.28f,room):0;
            float depth=Min(road*.26f,h.Use==0?.48f:h.Use>=14?.95f:h.Use is 2 or 6 or 9 or 11?.78f:1.07f);
            float high=h.Use>=14?2.75f:2.68f,low=h.Use>=14?2.63f:h.Use is 2 or 6 or 9 or 11?2.55f:h.Use==0?2.42f:2.52f;
            var axis=h.V[0].DirectionTo(h.V[1]);var l=h.Door+axis*(shift-half);var r=h.Door+axis*(shift+half);
            Add(h,0,h.Door,h.Out,[l,r,r+h.Out*depth,l+h.Out*depth],high,low,depth);fronts++;
        }
        GD.Print(FormattableString.Invariant($"KAV2_LANGIT persil={parcels.Count} sisi={laneCount} depan={fronts} massa_fasad={upperFronts} siku={corners} pasang_dekat={possible} tabrakan_berseberangan={pairs} kontrol=4 tumpang_m2={common:F3} terluas={worst:F3} RW={string.Join(',',ward)}"));
        if(pairs>0){GD.Print("KAV2_LANGIT_CONTOH "+string.Join(";",stories));throw new InvalidOperationException($"KAV2 {pairs} overhang beda rumah saling tembus di gang");}
        if(laneCount<=1000 || corners<=100 || ward.Any(v=>v==0) || count<parcels.Count)
            throw new InvalidOperationException("KAV2 pemeriksaan atap tidak menjangkau kelurahan");
    }
}
