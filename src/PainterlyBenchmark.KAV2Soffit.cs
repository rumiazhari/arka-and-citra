using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // A selection of occupied rooms retain visible timber joists under their
    // top-floor lining. Sectioned from the real polygon, never the bounding
    // box: neither a neighbouring roof nor an L-shaped courtyard gets filled.
    private static void V2CeilingJoists(HousePlan plan,int f,KitRoom skin){
        var h=plan.Home;
        if(!KAHabited(h) || f!=h.Floors-1 || KAHouseholdSeed(h,0,68)%5>=2)return;
        Vector2 along=h.V[0].DirectionTo(h.V[1]);
        if(h.Width>6.4f)along=-h.Out;
        var normal=along.Orthogonal();
        float min=h.V.Min(p=>p.Dot(normal)),max=h.V.Max(p=>p.Dot(normal));
        int n=Math.Clamp((int)MathF.Floor((max-min)/.74f),2,18);
        string timber=h.Key%2==0?"#80614a":"#72564a";
        var src=skin.Part(FinishKind.Wood);
        for(int i=0;i<n;i++){
            float u=Mathf.Lerp(min,max,(i+.46f)/n);
            var endpoints=new List<float>(4);
            for(int j=0;j<h.V.Length;j++){
                var a=h.V[j];var b=h.V[(j+1)%h.V.Length];float da=a.Dot(normal)-u, db=b.Dot(normal)-u;
                // Half-open relation avoids two intersections at shared vertices.
                if((da>0)==(db>0))continue;
                endpoints.Add(a.Lerp(b,da/(da-db)).Dot(along));
            }
            endpoints.Sort();
            for(int j=0;j+1<endpoints.Count;j+=2){
                if(endpoints[j+1]-endpoints[j]<.21f)continue;
                Vector3 At(float x){
                    Vector2 p=along*x+normal*u;
                    return new(p.X,plan.Rise-.128f,p.Y);
                }
                src.Beam(At(endpoints[j]+.046f),At(endpoints[j+1]-.046f),.062f,timber,4);
            }
        }
    }
}
