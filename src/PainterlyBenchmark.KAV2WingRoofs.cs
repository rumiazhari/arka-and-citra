using Godot;
using System;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Fit the two volumes to the *actual* surveyed core and the narrower
    // rear extension. Tests compare the union with every original footprint.
    private readonly record struct KAV2Wing(Vector2 Door,Vector2 Along,Vector2 In,float Width,
        float Core,float End,float Left,float Right,float ShedRise,float Collar){
        public bool Active=>End>Core+1;
        public Vector2 At(float x,float z)=>Door+Along*x+In*z;
        public float Depth(Vector2 p)=>(p-Door).Dot(In);
        public bool InShed(Vector2 p)=>Active && Depth(p)>Core+.00016f;
        public float ShedY(Vector2 p)=>.065f+ShedRise*(1-Mathf.Clamp((Depth(p)-Core)/(End-Core),0,1));
        public Vector2[] CoreRing()=>[At(-Width/2,0),At(Width/2,0),At(Width/2,Core),At(-Width/2,Core)];
        public Vector2[] WingRing()=>[At(Left,Core),At(Right,Core),At(Right,End),At(Left,End)];
    }
    private static KAV2Wing KAV2WingFor(Persil h){
        var door=h.Door;var along=h.V[0].DirectionTo(h.V[1]);var inward=-h.Out;
        float w=h.Width,core=float.PositiveInfinity,end=float.NegativeInfinity;
        for(int i=2;i<h.V.Length;i++){
            float z=(h.V[i]-door).Dot(inward);core=Min(core,z);end=Max(end,z);
        }
        float l=0,r=0,rise=0,collar=0;
        if(h.Use>=14 || h.V.Length<6 || end-core<=1.15f)end=core;
        else{
            l=float.PositiveInfinity;r=float.NegativeInfinity;
            for(int i=2;i<h.V.Length;i++){
                if((h.V[i]-door).Dot(inward)<end-.016f)continue;
                float x=(h.V[i]-door).Dot(along);l=Min(l,x);r=Max(r,x);
            }
            if(r-l<1.20f)end=core;
            else{
                rise=Min(.46f,Max(.21f,(end-core)*.105f));
                // Core clerestory wall takes the apron at the roof step.
                // The shed always falls away *below* the original eave.
                collar=rise+.17f;
            }
        }
        return new(door,along,inward,w,core,end,l,r,rise,collar);
    }
    private static void KAV2WingRoof(KAV2RoofSpine profile,Joinery sheet,Joinery wall,float top,
        bool detail,string sheetColor,string masonry){
        var w=profile.Wing;
        Vector3 P(Vector2 p,float y)=>new(p.X,top+y,p.Y);
        Vector3 At(float x,float z){
            var p=w.At(x,z);return P(p,w.ShedY(p));
        }
        var col=new Color(sheetColor);int strips=detail?Math.Clamp((int)Ceiling((w.Right-w.Left)/.68f),2,12):1;
        for(int i=0;i<strips;i++){
            float a=Mathf.Lerp(w.Left,w.Right,(float)i/strips),b=Mathf.Lerp(w.Left,w.Right,(float)(i+1)/strips);
            sheet.Shape.FlatQuad(At(a,w.Core),At(b,w.Core),At(b,w.End),At(a,w.End),col.Darkened((i%3)*.045f));
            if(detail && i>0){
                var v=Vector3.Up*.015f;
                sheet.Shape.FlatQuad(At(a,w.Core)+v,At(a+.022f,w.Core)+v,At(a+.022f,w.End)+v,At(a,w.End)+v,col.Lightened(.13f));
            }
        }
        // The junction really closes the vertical difference between masses.
        // Split at main ridge so the infill meets both sloping core planes.
        var l=w.At(w.Left,w.Core);var r=w.At(w.Right,w.Core);
        void Step(Vector2 a,Vector2 b){
            Vector3 al=P(a,w.ShedY(a)),bl=P(b,w.ShedY(b));
            wall.Shape.FlatQuad(al,bl,P(b,profile.CoreY(b)),P(a,profile.CoreY(a)),new Color(masonry).Darkened(.10f));
            if(!detail)return;
            var outside=w.In*.10f;
            sheet.Shape.FlatQuad(al+Vector3.Up*.014f,bl+Vector3.Up*.014f,
                P(b+outside,w.ShedY(b+outside)+.013f),P(a+outside,w.ShedY(a+outside)+.013f),col.Lightened(.11f));
            sheet.Shape.FlatQuad(al+Vector3.Up*.106f,bl+Vector3.Up*.106f,bl+Vector3.Up*.013f,al+Vector3.Up*.013f,col);
        }
        float ol=profile.Offset(l),rr=profile.Offset(r);
        if(profile.Kind is >=1 and <=4 && ol*rr<0){var m=l.Lerp(r,ol/(ol-rr));Step(l,m);Step(m,r);}
        else Step(l,r);
    }

    private static Vector2 KAV2UtilityAnchor(Persil h,KAV2Wing w){
        // Polygon vertex averages on a stepped building do not guarantee
        // a tank foot under every corner. The front core is guaranteed solid.
        return w.At((h.Key%3-1)*Min(.32f,w.Width*.09f),w.Core*.49f);
    }
    private readonly record struct KATankBed(Vector2 Centre,float Y,Vector2[] Feet,float[] Contact);
    private static KATankBed KAV2TankBed(Persil h,KAV2RoofSpine s,float top){
        var w=s.Wing;var c=KAV2UtilityAnchor(h,w);Vector2[] feet=new Vector2[4];
        var y=new float[4];float high=float.NegativeInfinity;
        for(int i=0;i<4;i++){
            feet[i]=c+w.Along*((i is 1 or 2) ? .485f:-.485f)+w.In*(i>=2?.485f:-.485f);
            high=Max(high,y[i]=top+s.CoreY(feet[i]));
        }
        // The ridge can pass between the posts above all 4 contact heights.
        // Inspect both intersections exactly before setting level platform.
        if(s.Kind is >=1 and <=4)for(int i=0;i<4;i++){
            var a=feet[i];var b=feet[(i+1)%4];float l=s.Offset(a),r=s.Offset(b);
            if(l*r<0)high=Max(high,top+s.CoreY(a.Lerp(b,l/(l-r))));
        }
        return new(c,high+.109f,feet,y);
    }
    private static Vector3 KAV2TankSeat(Persil h,KAV2RoofSpine s,float top,Joinery frame){
        var bed=KAV2TankBed(h,s,top);Vector3 P(Vector2 p,float y)=>new(p.X,y,p.Y);
        for(int i=0;i<4;i++){
            var a=bed.Feet[i];var b=bed.Feet[(i+1)%4];
            frame.Beam(P(a,bed.Contact[i]-.017f),P(a,bed.Y),.043f,"#646b60",4);
            frame.Beam(P(a,bed.Y-.04f),P(b,bed.Y-.04f),.050f,"#73786d",4);
        }
        frame.Shape.FlatQuad(P(bed.Feet[0],bed.Y),P(bed.Feet[1],bed.Y),P(bed.Feet[2],bed.Y),P(bed.Feet[3],bed.Y),new("#8a9285"));
        return P(bed.Centre,bed.Y+.003f);
    }
    private void KAV2CheckRoofWings(){
        int wings=0,tanks=0;float worstGap=0,areaErr=0;
        foreach(var h in parcels){
            var s=KAV2RoofOf(h);var w=s.Wing;
            if(w.Active){
                wings++;float area=0;
                var v=h.V;for(int i=0;i<v.Length;i++)area+=(v[i]-w.Door).Cross(v[(i+1)%v.Length]-w.Door);
                float difference=Abs(Abs(area)*.5f-(w.Width*w.Core+(w.Right-w.Left)*(w.End-w.Core)));
                areaErr=Max(areaErr,difference);
                foreach(float x in new[]{w.Left,(w.Left+w.Right)*.5f,w.Right}){
                    var joint=w.At(x,w.Core);
                    if(s.CoreY(joint)<=w.ShedY(joint)+.035f || w.ShedY(joint)<=w.ShedY(w.At(x,w.End))+.1f)
                        throw new InvalidOperationException($"KAV2: sambungan atap datar/terbalik di {h.Key}");
                }
                if(difference>.009f)throw new InvalidOperationException($"KAV2: atap di luar tapak {h.Key} +{difference}");
            }
            if(h.Tingkat<=1 || h.Key%4!=0)continue;
            var bed=KAV2TankBed(h,s,0);tanks++;
            float maxRoof=float.NegativeInfinity;
            for(int i=0;i<4;i++){
                var foot=bed.Feet[i];
                if(!Geometry2D.IsPointInPolygon(foot,h.V) || w.InShed(foot) ||
                    Abs(bed.Contact[i]-s.Height(foot))>.003f || bed.Y-bed.Contact[i]<.094f)
                    throw new InvalidOperationException($"KAV2: kaki tandon tidak bertemu atap {h.Key}");
                maxRoof=Max(maxRoof,bed.Contact[i]);
            }
            worstGap=Max(worstGap,bed.Y-maxRoof);
        }
        if(wings<100 || tanks<100 || worstGap>.45f)throw new InvalidOperationException("KAV2: survei atap/tandon di luar batas");
        GD.Print(FormattableString.Invariant($"KAV2_ROOFLINE sayap_tapak={wings} tandon_bertumpu={tanks} galat_luas_m2={areaErr:F4} tinggi_dudukan_maks={worstGap:F3}"));
    }
}
