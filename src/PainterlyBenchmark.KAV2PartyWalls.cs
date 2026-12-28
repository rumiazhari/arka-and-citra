using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Exactly the same roof profile is used for the drawn canopy, the roof
    // penetration's flashing and determining who actually gets a side window.
    private readonly record struct KAV2RoofSpine(int Kind,Vector2 Normal,Vector2 Centre,
                                                float Lo,float Hi,float Ridge,float Pitch,KAV2Wing Wing){
        public float Offset(Vector2 p)=>Normal.Dot(p-Centre)-Ridge;
        public float Height(Vector2 p)=>Wing.InShed(p)?Wing.ShedY(p):CoreY(p);
        public float CoreY(Vector2 p){
            float t=Normal.Dot(p-Centre);
            return Wing.Collar+.045f+Pitch*(Kind is 5 or 6 ?(Hi-t)*.5f:
                (Hi-Lo)*.5f*(1-Mathf.Clamp(Abs(t-Ridge)/Max(.0001f,t<Ridge?Ridge-Lo:Hi-Ridge),0,1)));
        }
    }
    private static KAV2RoofSpine KAV2RoofOf(Persil h){
        int kind=h.Use==16 || h.Teras?0:h.Key%7;
        // Anyone who has already built upwards keeps a slab for the next room.
        if(kind==4 && h.Tingkat>1 && h.Use<14)kind=0;
        var normal=kind is 1 or 2?h.Out.Orthogonal():h.Out;
        float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
        var wing=KAV2WingFor(h);
        foreach(var p in wing.Active?wing.CoreRing():h.V){float t=normal.Dot(p-h.Centre);lo=Min(lo,t);hi=Max(hi,t);}
        return new(kind,normal,h.Centre,lo,hi,Mathf.Lerp(lo,hi,KAV2PeakFraction(h)),
            kind==0?0:Min(.38f,2.9f/Max(.1f,hi-lo)),wing);
    }

    // Each parcel in a terrace has its own (often only 12 mm separated)
    // party wall. Side windows need actual outside daylight; neither dark
    // painted rectangles nor grilles should project into a neighbour's room.
    private const float KAHeadGap=.105f;
    private readonly record struct KAV2SideProfile(float Cover,bool Flash,Vector2 A,Vector2 B,float YA,float YB,Vector2 Break,float BreakY,bool Fold);
    private readonly Dictionary<int,KAV2SideProfile[]> kaSideProfiles=new();
    private readonly Dictionary<int,KAV2RoofSpine> kaMateRoofs=new();
    private float KAV2RoofWorld(Persil mate,Vector2 at,bool includeParapet){
        if(!kaMateRoofs.TryGetValue(mate.Key,out var spine))kaMateRoofs.Add(mate.Key,spine=KAV2RoofOf(mate));
        float baseY=Grade(mate.Door)+.078f,rise=2.79f+(mate.Key%8)*.067f;
        return baseY+rise*mate.Tingkat+spine.Height(at)+(spine.Kind==0 && !spine.Wing.InShed(at) && includeParapet?.41f:0);
    }
    private readonly record struct KAInsetLot(Persil H,Rect2 Bounds);
    private readonly Dictionary<Vector2I,List<KAInsetLot>> kaLotCells=new();
    private static Vector2I KAV2FootCell(Vector2 p)=>new(Mathf.FloorToInt(p.X/8),Mathf.FloorToInt(p.Y/8));
    private Persil? KAV2WallMate(Persil h,Vector2 point){
        if(kaLotCells.Count==0){
            foreach(var house in parcels){
                var bounds=new Rect2(house.V[0],Vector2.Zero);
                foreach(var p in house.V)bounds=bounds.Expand(p);
                var lot=new KAInsetLot(house,bounds);
                var lo=KAV2FootCell(bounds.Position);var hi=KAV2FootCell(bounds.End);
                for(int x=lo.X;x<=hi.X;x++)for(int z=lo.Y;z<=hi.Y;z++){
                    var cell=new Vector2I(x,z);
                    if(!kaLotCells.TryGetValue(cell,out var bin))kaLotCells.Add(cell,bin=new());
                    bin.Add(lot);
                }
            }
        }
        if(kaLotCells.TryGetValue(KAV2FootCell(point),out var near))
            foreach(var n in near)if(n.H!=h && n.Bounds.HasPoint(point) &&
                Geometry2D.IsPointInPolygon(point,n.H.V))return n.H;
        return null;
    }
    private KAV2SideProfile[] KAV2SideProfileFor(Persil h){
        if(kaSideProfiles.TryGetValue(h.Key,out var found))return found;
        var profiles=new KAV2SideProfile[h.V.Length];
        for(int i=1;i<h.V.Length;i++){
            var a=h.V[i];var b=h.V[(i+1)%h.V.Length];float length=a.DistanceTo(b);
            var mid=(a+b)*.5f;var along=a.DirectionTo(b);var outv=along.Orthogonal();
            float limit=float.NegativeInfinity;
            if(length>2.3f){
                foreach(float s in kaWindowProbes){
                    var point=mid+along*s+outv*.085f;
                    if(KAV2WallMate(h,point) is {} mate)limit=Max(limit,KAV2RoofWorld(mate,point,true));
                }
            }
            // Mount a narrow folded apron only where both ends meet the
            // *same* lower roof. No continuous fake stripe on exposed walls.
            float span=Min(1.05f,length*.37f);var l=mid-along*span;var r=mid+along*span;
            bool flash=false,fold=false;float yl=0,yr=0,yc=0;var cut=mid;
            if(length>1.7f && KAV2WallMate(h,l+outv*.085f) is {} nbr && KAV2WallMate(h,r+outv*.085f)==nbr
                && KAV2WallMate(h,mid+outv*.085f)==nbr){
                yl=KAV2RoofWorld(nbr,l+outv*.085f,false);yr=KAV2RoofWorld(nbr,r+outv*.085f,false);
                float owner=Grade(h.Door)+.078f+h.Tingkat*(2.79f+(h.Key%8)*.067f);
                var s=kaMateRoofs[nbr.Key];
                float offA=s.Offset(l+outv*.085f),offB=s.Offset(r+outv*.085f);
                bool shedA=s.Wing.InShed(l+outv*.085f),shedB=s.Wing.InShed(r+outv*.085f);
                fold=!shedA && !shedB && s.Kind is >=1 and <=4 && offA*offB<0;
                if(fold){cut=l.Lerp(r,offA/(offA-offB));yc=KAV2RoofWorld(nbr,cut+outv*.085f,false);}
                flash=shedA==shedB && Max(Max(yl,yr),fold?yc:yl)+.31f<owner && (s.Kind!=0 || shedA);
            }
            profiles[i]=new(limit,flash,l,r,yl,yr,cut,yc,fold);
        }
        kaSideProfiles.Add(h.Key,profiles);
        return profiles;
    }
    private static readonly float[] kaWindowProbes=[-.47f,-.235f,0,.235f,.47f];
    private static float KAV2FreeSill(float sill,float cover)=>Max(sill,cover+KAHeadGap);
    private static void KAV2SideFlashing(KAV2SideProfile s,Vector2 outward,Joinery zinc){
        if(!s.Flash)return;
        Vector3 At(Vector2 p,float y,float z){var v=p+outward*z;return new(v.X,y,v.Y);}
        void Fold(Vector2 a,Vector2 b,float ya,float yb){
            var A=At(a,ya+.016f,.017f);var B=At(b,yb+.016f,.017f);
            zinc.Shape.FlatQuad(A,B,B+Vector3.Up*.132f,A+Vector3.Up*.132f,new("#8e9690"));
            var l=At(a,ya+.009f,.145f);var r=At(b,yb+.009f,.145f);
            zinc.Shape.FlatQuad(A,l,r,B,new("#a4aaa1"));
            zinc.Shape.FlatQuad(l,l+Vector3.Down*.023f,r+Vector3.Down*.023f,r,new("#79857f"));
        }
        if(s.Fold){Fold(s.A,s.Break,s.YA,s.BreakY);Fold(s.Break,s.B,s.BreakY,s.YB);}
        else Fold(s.A,s.B,s.YA,s.YB);
    }

    private void KAV2CheckPartyWalls(){
        int solid=0,open=0,high=0,laps=0,checkedRims=0;
        foreach(var h in parcels){
            var sides=KAV2SideProfileFor(h);float y=Grade(h.Door)+.078f,rise=2.79f+(h.Key%8)*.067f;
            for(int i=1;i<h.V.Length;i++){
                var a=h.V[i];var b=h.V[(i+1)%h.V.Length];var profile=sides[i];
                if(profile.Flash){
                    if(!float.IsFinite(profile.YA+profile.YB) || profile.A.DistanceTo(profile.B)<1f)
                        throw new InvalidOperationException($"KAV2: limpas bumbung putus di {h.Key}");
                    laps++;
                }
                if(a.DistanceTo(b)<=2.3f)continue;
                var outer=a.DirectionTo(b).Orthogonal();
                for(int f=0;f<h.Tingkat;f++){
                    float sill=y+rise*f+1.2f,head=sill+.66f,free=KAV2FreeSill(sill,profile.Cover);
                    if(head-free<.235f)solid++;
                    else if(free>sill+.001f)high++;
                    else open++;
                    if(!float.IsNegativeInfinity(profile.Cover) && checkedRims<48){
                        var m=(a+b)*.5f;var along=a.DirectionTo(b);
                        bool found=false;
                        foreach(float s in kaWindowProbes){
                            var test=m+along*s+outer*.085f;
                            if(KAV2WallMate(h,test) is not {} nbr)continue;
                            found=true;
                            if(free+.003f<KAV2RoofWorld(nbr,test,true)+KAHeadGap)
                                throw new InvalidOperationException($"KAV2: jendela tertanam di persil {h.Key}");
                        }
                        if(!found)throw new InvalidOperationException("KAV2: dinding bersama tanpa tetangga");
                        checkedRims++;
                    }
                }
            }
        }
        if(solid<500 || open<500 || high<5 || laps<100 || checkedRims!=48)
            throw new InvalidOperationException($"KAV2: penampang dinding tidak tersebar: {solid}/{open}/{high}/{laps}");
        GD.Print($"KAV2_PARTY bukaan_terbuka={open} bukaan_tinggi={high} bidang_bersama={solid} sambungan_atap={laps} audit_muka={checkedRims}");
    }
}
