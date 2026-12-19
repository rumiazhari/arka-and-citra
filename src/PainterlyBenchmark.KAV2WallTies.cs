using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private sealed record KAV2Tie(Vector2 Left,Vector2 Right,int House,int Edge,Vector2 Out);
    // Fetch only nearby immutable shells. A light canopy can reach an actual
    // masonry lintel behind the stall, but never fake a beam into the air or
    // cross an intervening house. In unsuitable yards the recess is freestanding.
    private KAV2Tie? KAV2FindWallTie(KAV2Court c)
    {
        float r=c.Seed.Radius;var back=c.At(0,-.58f);
        var near=new List<Persil>();var key=BlockOf(back);
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
            if(blocks.TryGetValue(key+new Vector2I(i,j),out var group))foreach(var h in group)
                if(h.Centre.DistanceSquaredTo(back)<625f)near.Add(h);
        var roads=new List<(Vector2 a,Vector2 b,float w)>();
        foreach(var edge in paths){
            float span=4.7f+edge.width*.5f;
            if(Min(edge.a.X,edge.b.X)>back.X+span || Max(edge.a.X,edge.b.X)<back.X-span ||
               Min(edge.a.Y,edge.b.Y)>back.Y+span || Max(edge.a.Y,edge.b.Y)<back.Y-span)continue;
            roads.Add(edge);
        }
        float best=3.001f;KAV2Tie? tie=null;
        bool Reaches(Vector2 a,Vector2 b,Persil own)
        {
            foreach(var n in near){
                if(n==own)continue;
                if(Geometry2D.IsPointInPolygon((a+b)*.5f,n.V))return false;
                for(int k=0;k<n.V.Length;k++)
                    if(KADensitySegments(a,b,n.V[k],n.V[(k+1)%n.V.Length])<.026f)return false;
            }
            foreach(var edge in roads){
                if(KADensitySegments(a,b,edge.a,edge.b)<edge.w*.5f+.035f)return false;
            }
            // A new overhead return may not cross the protected story walk.
            for(int k=1;k<KALinksWalk.Length;k++)
                if(KADensitySegments(a,b,KALinksWalk[k-1],KALinksWalk[k])<.37f)return false;
            return true;
        }
        foreach(var h in near)for(int i=0;i<h.V.Length;i++){
            var a=h.V[i];var d=h.V[(i+1)%h.V.Length]-a;float l=d.Length();if(l<1.65f)continue;
            var axis=d/l;var norm=axis.Orthogonal();
            if(Abs(axis.Dot(c.Side))<.55f || norm.Dot(c.F)<.40f)continue;
            float span=Min(r*.57f,l*.26f);
            var point=a+axis*Mathf.Clamp((back-a).Dot(axis),span+.07f,l-span-.07f)+norm*.042f;
            float dist=point.DistanceTo(back);
            if(dist>=best || (point-back).Dot(c.F)>-.03f || (c.Seed.P-point).Dot(norm)<=0f)continue;
            if(i==0 && h.Door.DistanceTo(point)<span+.84f)continue;
            if(axis.Dot(c.Side)<0)axis=-axis;
            var lo=point-axis*span;var hi=point+axis*span;
            if(!Reaches(c.At(-.57f,-.58f),lo,h) || !Reaches(c.At(.57f,-.58f),hi,h))continue;
            best=dist;tie=new(lo,hi,h.Key,i,norm);
        }
        return tie;
    }

    private void KAV2CheckTies()
    {
        int count=0;float far=0;
        foreach(var c in kav2Courts.Values){
            if(c.Tie is not {} t)continue;
            var h=parcels.Find(b=>b.Key==t.House);
            if(h==null||t.Edge<0||t.Edge>=h.V.Length)
                throw new InvalidOperationException($"KAV2 dinding ikat hilang {c.Id}");
            var a=h.V[t.Edge];var b=h.V[(t.Edge+1)%h.V.Length];
            foreach(var p in new[]{t.Left,t.Right})
                if(Abs(KADensityDistance(p,a,b)-.042f)>.002f ||
                   !Geometry2D.IsPointInPolygon(p-t.Out*.06f,h.V))
                    throw new InvalidOperationException($"KAV2 pengikat tidak menyentuh dinding {c.Id}");
            far=Max(far,c.At(0,-.58f).DistanceTo((t.Left+t.Right)*.5f));
            count++;
        }
        if(count<9 || far>3.01f)throw new InvalidOperationException($"KAV2 ikatan atap tidak masuk akal {count}");
        GD.Print($"KAV2TIES tambatan_sah={count} ke_dinding_maks={far:F3} jalan_dan_pintu=aman");
    }

    private void KAV2ShelterReturn(KAV2Court c,float h,Joinery cloth,Joinery steel,Joinery timber)
    {
        if(c.Tie is not {} tie)return;
        Vector3 Local(Vector2 v,float y){
            var u=v-c.Seed.P;return new(u.Dot(c.Side)/c.Seed.Radius,
                Grade(v)-Grade(c.Seed.P)+y,u.Dot(c.F)/c.Seed.Radius);
        }
        float high=h+.21f;
        Vector3 l=Local(tie.Left,high),r=Local(tie.Right,high);
        Vector3 a=Local(c.At(-.57f,-.58f),h+.013f),b=Local(c.At(.57f,-.58f),h+.013f);
        bool hard=(c.Seed.Kind==KADensityKind.Repair || c.Id%3==1);
        var kit=hard?steel:cloth;
        var dye=new Color(hard?"#929786":c.Seed.Kind==KADensityKind.Wash?"#708a82":"#b69e75");
        // Distinct high wall attachment points, sag toward the existing roof;
        // a sawtooth used for reclaimed corrugated plate, not woven lona.
        const int n=9;const int strips=3;
        Vector3 Skin(float x,float z,int ix){
            var low=a.Lerp(b,x);var wall=l.Lerp(r,x);var p=low.Lerp(wall,z);
            p.Y+=hard?(ix%2==0?.018f:0f):-.067f*Sin(PI*z)*Sin(PI*x);
            return p;
        }
        for(int k=0;k<n;k++)for(int j=0;j<strips;j++){
            float p=k/(float)n,q=(k+1f)/n,z=j/(float)strips,zz=(j+1f)/strips;
            kit.Shape.FlatQuad(Skin(p,z,k),Skin(p,zz,k),Skin(q,zz,k+1),Skin(q,z,k+1),dye.Darkened(.016f*(k%3)));
        }
        // The ledger is outside the face. Short mounting plates return into
        // masonry by 18 mm instead of stopping short of the wall in the air.
        steel.Beam(l,Local(tie.Left-tie.Out*.060f,high),.029f,"#7a8275",5);
        steel.Beam(r,Local(tie.Right-tie.Out*.060f,high),.029f,"#7a8275",5);
        timber.Beam(l,r,.040f,"#806d50",6);
        foreach(var (front,wall) in new[]{(a,l),(b,r)}){
            steel.Beam(front,wall,hard?.020f:.010f,"#737b6d",5);
            steel.Beam(wall-new Vector3(0,.086f,0),wall+new Vector3(0,.073f,0),.021f,"#899082",5);
        }
    }
}
