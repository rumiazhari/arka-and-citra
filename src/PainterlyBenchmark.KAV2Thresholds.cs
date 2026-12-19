using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private sealed record KaEdge(int Yard,string Kind,Vector2 Back,Vector2 Along,Vector2 Out,float L,float D,float WalkX)
    {
        public Vector2 P(float x,float z)=>Back+Along*x+Out*z;
    }
    private readonly Dictionary<Vector2I,List<KaEdge>> kaEdgeBins=new();
    private static Vector2I KaEdgeCell(Vector2 p)=>new(Mathf.FloorToInt(p.X/8),Mathf.FloorToInt(p.Y/8));
    private void KaIndexEdge(KaEdge e){
        // Register all touched cells incl. player radius, never scan whole RTs.
        var corners=new[]{e.P(-e.L*.5f,0),e.P(e.L*.5f,0),e.P(e.L*.5f,e.D),e.P(-e.L*.5f,e.D)};
        var a=KaEdgeCell(new(corners.Min(p=>p.X)-.32f,corners.Min(p=>p.Y)-.32f));
        var b=KaEdgeCell(new(corners.Max(p=>p.X)+.32f,corners.Max(p=>p.Y)+.32f));
        for(int x=a.X;x<=b.X;x++)for(int y=a.Y;y<=b.Y;y++){
            Vector2I k=new(x,y);if(!kaEdgeBins.TryGetValue(k,out var group))kaEdgeBins[k]=group=new();
            group.Add(e);
        }
    }
    private bool KaAlleyEdgeAllows(Vector2 p){
        if(!kaEdgeBins.TryGetValue(KaEdgeCell(p),out var group))return true;
        foreach(var e in group){
            if(e.Kind!="bangku")continue;
            Vector2 off=p-e.Back;
            float x=Max(0,Abs(off.Dot(e.Along))-e.L*.5f),z=off.Dot(e.Out);
            float gap=Max(0,Max(-z,z-e.D));if(x*x+gap*gap<Body*Body)return false;
        }
        return true;
    }
    private float KaEdgeDeckY(KaEdge e,float x,float z){
        var p=e.P(x,z);
        if(e.Kind=="papan")return Grade(p)+.118f;
        // Outer toe is flush; crown is only 8.8 cm higher across the landing.
        return Grade(p)+Mathf.Lerp(.075f,.163f,Mathf.Clamp(1-z/e.D,0,1));
    }
    private float KaRaiseFeetToDeck(Vector2 p,float original){
        if(!kaEdgeBins.TryGetValue(KaEdgeCell(p),out var group))return original;
        foreach(var e in group){
            if(e.Kind=="bangku")continue;
            var off=p-e.Back;float x=off.Dot(e.Along),z=off.Dot(e.Out);
            if(Abs(x)<=e.L*.5f && z>=0 && z<=e.D)return Max(original,KaEdgeDeckY(e,x,z));
        }
        return original;
    }
    private void KaBuildStreetThresholds(KaStreetConstruction work)
    {
        using var source=typeof(PainterlyBenchmark).Assembly.GetManifestResourceStream("KAStreetEdges")
            ??throw new InvalidOperationException("Missing street threshold register");
        using var doc=JsonDocument.Parse(source);var spec=doc.RootElement;
        if(spec.GetProperty("version").GetInt32()!=1)throw new InvalidOperationException("KA street edge format");
        List<KaEdge> all=new();
        foreach(var o in spec.GetProperty("edges").EnumerateArray()){
            var e=new KaEdge(o[0].GetInt32(),o[3].GetString()!,new(o[4].GetSingle(),o[5].GetSingle()),
                new(o[6].GetSingle(),o[7].GetSingle()),new(o[8].GetSingle(),o[9].GetSingle()),
                o[10].GetSingle(),o[11].GetSingle(),o[12].GetSingle());
            if(!work.Approach.ContainsKey(e.Yard) || e.Kind is not ("bangku" or "ambang" or "papan"))
                throw new InvalidOperationException($"unknown KA built edge {e.Yard} {e.Kind}");
            KaIndexEdge(e);kaFixedPorchByYard.Add(e.Yard,e);KaDrawEdge(work,e);all.Add(e);
        }
        int n(string kind)=>all.Count(e=>e.Kind==kind);
        if(all.Count<60 || all.Select(e=>e.Kind).Distinct().Count()!=3)
            throw new InvalidOperationException("Incomplete KA peripheral street form");
        GD.Print($"KAV2AMBANG edges={all.Count} bangku={n("bangku")} ambang={n("ambang")} papan={n("papan")} bins={kaEdgeBins.Count}");
        if(OS.GetCmdlineUserArgs().Contains("--cek-ambang-v2"))
            Callable.From(()=>KaAuditThresholds(work,all)).CallDeferred();
    }
    private void KaDrawEdge(KaStreetConstruction work,KaEdge e)
    {
        float l=-e.L*.5f,r=-l,depth=e.D;
        var concrete=work.At(e.Back,FinishKind.Concrete);var ceramic=work.At(e.Back,FinishKind.Ceramic);
        var wood=work.At(e.Back,FinishKind.Wood);var iron=work.At(e.Back,FinishKind.Iron);
        int k=KaPattern(e.Yard,1);
        Vector3 P(float x,float y,float z){var p=e.P(x,z);return new(p.X,y,p.Y);}
        float G(float x,float z)=>Grade(e.P(x,z));
        // Outward normals via centre test. Every pedestal/joist/seat has actual
        // front and side faces; underside of the raised seat is visible from below.
        void Block(Sculpt s,float a,float b,float c,float d,Func<float,float,float> top,
            Func<float,float,float> bottom,Color tint){
            var ring=new[]{new Vector2(a,c),new Vector2(b,c),new Vector2(b,d),new Vector2(a,d)};
            var hi=ring.Select(q=>P(q.X,top(q.X,q.Y),q.Y)).ToArray();
            var lo=ring.Select(q=>P(q.X,bottom(q.X,q.Y),q.Y)).ToArray();
            KaUpQuad(s,hi[0],hi[1],hi[2],hi[3],tint);
            void Face(Vector3 p,Vector3 q,Vector3 u,Vector3 v,Vector3 outward,Color shade){
                if((q-p).Cross(u-p).Dot(outward)<0)s.FlatQuad(p,q,u,v,shade);
                else s.FlatQuad(p,v,u,q,shade);
            }
            var mid=hi.Aggregate(Vector3.Zero,(v,p)=>v+p)*.25f;
            Face(lo[0],lo[1],lo[2],lo[3],Vector3.Down,tint.Darkened(.20f));
            for(int i=0;i<4;i++){
                int j=(i+1)%4;var n=(hi[i]+hi[j])*.5f-mid;n.Y=0;
                Face(lo[i],lo[j],hi[j],hi[i],n,tint.Darkened(i%2==0?.09f:.15f));
            }
        }
        if(e.Kind=="bangku"){
            // RW07 plate 06: a long tiled masonry seat on piers, not loose
            // chairs in the road. Use the actual backing wall, leave air below.
            float h=Max(G(l,0),G(r,depth))+.467f;
            int legs=e.L>1.8f?3:2;
            for(int i=0;i<legs;i++){
                float x=Mathf.Lerp(l+.17f,r-.17f,i/(legs-1f));
                Block(concrete,x-.082f,x+.082f,.055f,depth-.045f,(_,_)=>h-.077f,(x,z)=>G(x,z)+.026f,new("#aaa293"));
            }
            Block(concrete,l,r,.015f,depth,(_,_)=>h-.016f,(_,_)=>h-.095f,new("#8f9385"));
            int tiles=Math.Max(4,(int)Round(e.L/.23f));Color baseTint=(k%3) switch{
                0=>new("#527c6b"),1=>new("#698a77"),_=>new("#83948c")};
            for(int j=0;j<tiles;j++)for(int t=0;t<2;t++){
                float a=Mathf.Lerp(l,r,(float)j/tiles)+.003f,b=Mathf.Lerp(l,r,(j+1f)/tiles)-.003f;
                float c=.015f+t*(depth-.015f)/2+.002f,d=.015f+(t+1)*(depth-.015f)/2-.002f;
                var tint=(j+2*t+k)%8==0?baseTint.Lightened(.08f):baseTint;
                Block(ceramic,a,b,c,d,(_,_)=>h,(_,_)=>h-.021f,tint);
            }
        }else if(e.Kind=="ambang"){
            // RW07 plate 03: a low poured utility landing with an accessible
            // sloping heel, aligned with an actual frontage, never a step across
            // the public alley. Opposite edges need not have the same grade.
            float top(float x,float z)=>KaEdgeDeckY(e,x,z);
            Block(concrete,l,r,.005f,depth,top,(x,z)=>G(x,z)+.028f,new("#aaa390"));
            int rows=e.L>1.6f?4:3;
            for(int j=0;j<rows;j++){
                float a=Mathf.Lerp(l,r,j/(float)rows)+.011f,b=Mathf.Lerp(l,r,(j+1f)/rows)-.011f;
                Block(concrete,a,b,.042f,depth*.58f,(x,z)=>top(x,z)+.004f,(x,z)=>top(x,z)-.005f,
                    j==1?new("#b7b1a4"):new("#b5ad98"));
            }
        }else{
            // Narrow removable board over a service lip. End-grain, two dark
            // sleepers and narrow joints on top read as a separate floor layer.
            foreach(float x in new[]{l+.15f,r-.15f})
                Block(wood,x-.052f,x+.052f,.020f,depth-.020f,(x,z)=>G(x,z)+.091f,
                    (x,z)=>G(x,z)+.048f,new("#695640"));
            int bars=6;
            for(int i=0;i<bars;i++){
                float a=depth*i/bars+.004f,b=depth*(i+1f)/bars-.004f;
                var c=(i+k)%5==0?new Color("#b49c78"):((i+k)%2==0?new("#948365"):new("#9f8b70"));
                Block(wood,l+.005f,r-.005f,a,b,(x,z)=>G(x,z)+.118f,(x,z)=>G(x,z)+.084f,c);
                // Flat galvanized strap ties at two board ends, not loose nails.
                if(i==0 || i==bars-1)foreach(float x in new[]{l+.15f,r-.15f})
                    Block(iron,x-.018f,x+.018f,a+.018f,b-.018f,
                        (x,z)=>G(x,z)+.1195f,(x,z)=>G(x,z)+.117f,new("#706e62"));
            }
        }
    }
    private async void KaAuditThresholds(KaStreetConstruction work,List<KaEdge> edges){
        try{
            List<int> fail=new();HashSet<int> rws=new();int seat=0,step=0,deck=0;
            var parcelsById=work.Aprons.ToDictionary(a=>a.Yard);
            foreach(var e in edges){
                var (from,inside)=work.Approach[e.Yard];var stand=e.P(e.WalkX,e.D+.365f);
                LeaveHouse();feet=from;lastBlock=new(-500,-500);StreamKota();
                bool Go(Vector2 target)=>StrideKota(target-feet)&&feet.DistanceTo(target)<.003f;
                bool ok=CanWalk(feet)&&Go(inside)&&Go(stand);
                if(ok&&e.Kind=="bangku"){
                    // Crossing the seat would usually succeed geometrically but
                    // the physical seat stops the player. The walking side stays usable.
                    var into=e.P(e.WalkX,e.D*.5f);
                    StrideKota(into-feet);
                    ok=feet.DistanceTo(into)>Body && Go(stand);
                    if(ok)seat++;
                }else if(ok){
                    // Check both the outer half and the original inner 36% target:
                    // a narrow surface against a real wall must not pass by testing
                    // only its easy front toe.
                    foreach(float fraction in new[]{.58f,.36f}){
                        var top=e.P(e.WalkX,e.D*fraction);ok=ok&&Go(top);
                        if(ok)ok=Abs(WalkingPoint().Y-KaEdgeDeckY(e,e.WalkX,e.D*fraction))<.002f;
                    }
                    ok=ok&&Go(stand);if(ok){if(e.Kind=="ambang")step++;else deck++;}
                }
                ok=ok&&Go(inside)&&Go(from);
                if(!ok){fail.Add(e.Yard);GD.PrintErr($"KAV2_EDGE_BLOCKED yard={e.Yard} kind={e.Kind} at={feet} stand={stand}");}
                else if(parcelsById[e.Yard].Rw>0)rws.Add(parcelsById[e.Yard].Rw);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            GD.Print($"KAV2_EDGE_WALK tested={edges.Count} blocked_seats={seat} usable_toes={step} usable_boards={deck} rw={rws.Count} failed={fail.Count}");
            GetTree().Quit(fail.Count==0 && rws.Count==9?0:1);
        }catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
