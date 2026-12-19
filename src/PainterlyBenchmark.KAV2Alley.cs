using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Atlas Kalianyar RW07 01/03–08: a covered roadside channel and occasional
    // paved work/meeting apron, NOT an open trench through a pedestrian lane.
    // Coordinates and density belong to fictional Kali Anyar, not a traced photo.
    partial void KAV2CollectSocialWash(List<Vector2> taps);

    private static readonly Color[] KaLidOld = [new("#827f72"),new("#999689"),new("#a09b8d"),new("#8b8d83")];
    private static readonly Color[] KaLidNew = [new("#c4c0ad"),new("#b9b9a9")];
    private static readonly Color KaWetThroat = new("#565d55"), KaLidSeam = new("#655f56");
    private static readonly Color[] KaApronTints = [new("#aaa799"),new("#98a898"),new("#a88165")];
    private static readonly Color[] KaApronJoints = [new("#87867c"),new("#718575"),new("#866e5a")];

    private sealed record KaApron(int Yard,int Road,int Rw,int Rt,int Finish,Vector2[] Points);
    private sealed record KaWashInlet(int Road,float T,int Side,int Id,bool Open);
    private sealed class KaStreetConstruction
    {
        // Chunk by world position rather than a separate node or material per lid.
        public readonly Dictionary<(Vector2I,FinishKind),Sculpt> Batches=new();
        public readonly List<KaApron> Aprons=new();
        public readonly List<KaLateral> Laterals=new();
        public readonly Dictionary<int,List<KaWashInlet>> Inlets=new();
        public readonly Dictionary<int,(Vector2 From,Vector2 Inside)> Approach=new();
        public readonly Dictionary<int,(string Place,Vector2[] Wing)> Foci=new();
        public readonly HashSet<(int,int)> BuiltRT=new();
        public int Roads,Lids,ServiceLids,Recast,ApronsDrawn,WingsDrawn,JointCuts,Triangles;
        public readonly HashSet<KaWashInlet> TapMouths=new();
        public float LeastDry=float.PositiveInfinity,Length;
        public Sculpt At(Vector2 p,FinishKind kind){
            var key=(new Vector2I(Mathf.FloorToInt(p.X/50),Mathf.FloorToInt(p.Y/50)),kind);
            if(!Batches.TryGetValue(key,out var mesh))Batches[key]=mesh=new();
            return mesh;
        }
        public void Mark(int road,float t,int side,int id=-1,bool open=false){
            if(!Inlets.TryGetValue(road,out var all))Inlets[road]=all=new();
            int index=all.FindIndex(i=>i.Side==side&&Abs(i.T-t)<.30f);
            if(index<0)all.Add(new(road,t,side,id,open));
            else if(id>=0)all[index]=new(road,t,side,id,open);
        }
    }

    private static int KaPattern(int seed,int n){
        // Local sequence independent of the RNG used by families, NPCs and plants.
        unchecked{uint u=(uint)seed*747796405u+(uint)n*2891336453u+277803737u;
        u=((u>>((int)(u>>28)+4))^u)*277803737u;return (int)(((u>>22)^u)&0x7fffffff);}
    }
    private static string KaPavingTint(int id,float w,bool court){
        if(court)return id%3==0?"#aaa18e":"#a8a69a";
        if(w<1.55f)return (id%3) switch{1=>"#ada99a",2=>"#a19d8d",_=>"#b8ad95"};
        return (id%4) switch{1=>"#aeaba0",2=>"#ac9981",3=>"#b9ac97",_=>"#a5a496"};
    }
    private KaStreetConstruction BeginKAStreetWorks(JsonElement map)
    {
        var work=new KaStreetConstruction();
        using var source=typeof(PainterlyBenchmark).Assembly.GetManifestResourceStream("KAStreetworks")
            ??throw new InvalidOperationException("Missing Kali Anyar streetworks");
        using var bundle=JsonDocument.Parse(source);var root=bundle.RootElement;
        if(root.GetProperty("version").GetInt32()!=1)throw new InvalidOperationException("Streetworks format");
        foreach(var a in root.GetProperty("aprons").EnumerateArray()){
            work.Aprons.Add(new(a[0].GetInt32(),a[1].GetInt32(),a[3].GetInt32(),a[4].GetInt32(),
                                a[5].GetInt32(),ReadPairs(a[6])));
        }
        foreach(var a in root.GetProperty("approaches").EnumerateArray())
            work.Approach.Add(a[0].GetInt32(),(new(a[1].GetSingle(),a[2].GetSingle()),new(a[3].GetSingle(),a[4].GetSingle())));
        foreach(var a in root.GetProperty("foci").EnumerateArray())
            work.Foci.Add(a[0].GetInt32(),(a[1].GetString()!,ReadPairs(a[2])));
        foreach(var a in root.GetProperty("washInlets").EnumerateArray())
            work.Mark(a[0].GetInt32(),a[1].GetSingle(),a[2].GetInt32());
        return work;
    }
    private void KaCollectAcceptedWash(KaStreetConstruction work,JsonElement map)
    {
        // Any additional furnished wash pockets receive working drain mouths as
        // well. Find each closest genuine surveyed footway just once on load.
        List<Vector2> taps=new(); KAV2CollectSocialWash(taps);
        List<(int Id,Vector2 P,Vector2 Out,bool Open)> sources=new();
        KAV2DescribeWashDischarge(sources);
        if(sources.Count>0)KaBuildLateralReceivers(work,map,sources);
        else if(taps.Count>0){
            var nearest=taps.Select(_=>(dist:float.MaxValue,road:-1,t:0f,side:1)).ToArray();
            int serial=-1;
            foreach(var row in map.GetProperty("roads").EnumerateArray()){
                serial++; if(row[1].GetInt32()!=0)continue;
                var points=ReadPairs(row[2]);float along=0;
                for(int j=1;j<points.Length;j++){
                    var a=points[j-1];var b=points[j];float len=a.DistanceTo(b);if(len<=.001f)continue;
                    var u=(b-a)/len;var n=u.Orthogonal();
                    for(int i=0;i<taps.Count;i++){
                        float x=Mathf.Clamp((taps[i]-a).Dot(u),0,len);
                        var d=taps[i]-(a+u*x);float sq=d.LengthSquared();
                        if(sq<nearest[i].dist)nearest[i]=(sq,serial,along+x,d.Dot(n)<0?-1:1);
                    }
                    along+=len;
                }
            }
            foreach(var x in nearest)if(x.road>=0 && x.dist<72.25f)work.Mark(x.road,x.t,x.side);
        }
    }
    private static void KaUpQuad(Sculpt mesh,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){
        if((b-a).Cross(c-a).Y<=0)mesh.FlatQuad(a,b,c,d,tint);else mesh.FlatQuad(a,d,c,b,tint);
    }
    private static void KaUpTri(Sculpt mesh,Vector3 a,Vector3 b,Vector3 c,Color tint){
        if((b-a).Cross(c-a).Y<=0)mesh.FlatTri(a,b,c,tint);else mesh.FlatTri(a,c,b,tint);
    }

    private void BuildKALaneSpine(KaStreetConstruction work,int id,Vector2[] p,float w,bool blind)
    {
        if(p.Length<2)return;
        int n=p.Length;
        // Move furniture, not feet: slabs and aprons have no collision, and a dry
        // 0.82 m crown minimum is kept even on the 1.0945 m narrowest footway.
        float cover=Min(w-.87f,Mathf.Clamp(.22f*w,.25f,.53f));
        cover=Max(.12f,cover);
        int side=(KaPattern(id,2)&1)==0?1:-1;
        work.Inlets.TryGetValue(id,out var inlets);
        if(inlets is {Count:>0})side=inlets[0].Side;
        var dirs=new Vector2[n-1];var joint=new Vector2[n];
        for(int i=0;i<n-1;i++)dirs[i]=p[i].DirectionTo(p[i+1]);
        joint[0]=dirs[0].Orthogonal();joint[^1]=dirs[^1].Orthogonal();
        for(int i=1;i<n-1;i++){
            var a=dirs[i-1].Orthogonal();var b=dirs[i].Orthogonal();var v=(a+b).Normalized();
            // Bounded bisectors keep the line connected at corners. Never let an
            // acute turn spike beyond the surveyed buffered road and into a house.
            joint[i]=v.LengthSquared()<.1f?b:v;
        }
        work.Roads++;work.LeastDry=Min(work.LeastDry,w-.035f-cover);
        int serial=0;float chain=0;
        for(int i=0;i<n-1;i++){
            var a=p[i];var b=p[i+1];float len=a.DistanceTo(b);if(len<.02f)continue;
            var edgeA=joint[i]*(w*.5f-.035f);var edgeB=joint[i+1]*(w*.5f-.035f);
            // Width from outer wall toward centre, always on just ONE side.
            Vector3 At(float t,float inset,float lift){
                float u=Mathf.Clamp(t/len,0,1);
                var outside=edgeA.Lerp(edgeB,u);
                var normal=joint[i].Lerp(joint[i+1],u);
                var pos=a.Lerp(b,u)+side*(outside-normal*inset);
                return GroundAt(pos,.024f+lift);
            }
            // Gather/cull in 50 m sectors; all triangles of one segment belong
            // together even when its end straddles a sector edge.
            var mesh=work.At((a+b)*.5f,FinishKind.Concrete);
            int panels=Math.Max(1,(int)Round(len/(blind?.91f:1.13f)));
            mesh.Runoff=.88f;
            KaUpQuad(mesh,At(0,0,.014f),At(0,cover,.014f),At(len,cover,.014f),At(len,0,.014f),KaLidSeam);
            KaIndexBuiltDrainLip(At(0,0,.014f),At(len,0,.014f));
            int k=0;float start=0;
            while(k<panels){
                float end=k+1==panels?len:(k+1+.11f*Sin((k+1)*1.63f+.17f*id))*len/panels;
                float piece=end-start;
                bool tapped=false,flowing=false;
                if(inlets!=null){
                    foreach(var source in inlets){
                        // Each actual discharge feeds exactly one physical mouth.
                        // An opposite-side tap gets a short collection shoe at
                        // ITS curb, never a wet line crossing the dry aisle.
                        float t0=source.T-chain;
                        if(t0<start || (t0>=end&&!(i==n-2&&k==panels-1)))continue;
                        if(t0>end+.001f || work.TapMouths.Contains(source))continue;
                        if(source.Side==side){tapped=true;flowing|=source.Open;work.TapMouths.Add(source);continue;}
                        float reach=Min(.22f,cover),half=Min(.27f,piece*.35f);
                        Vector3 Other(float x,float offset,float lift){
                            float u=Mathf.Clamp(x/len,0,1);
                            var normal=joint[i].Lerp(joint[i+1],u);
                            return GroundAt(a.Lerp(b,u)-side*normal*(w*.5f-.035f-offset),.024f+lift);
                        }
                        float from=Mathf.Clamp(t0-half,start,end-.003f),to=Mathf.Clamp(t0+half,from+.002f,end);
                        mesh.Runoff=source.Open?-1f:.88f;KaUpQuad(mesh,Other(from,0,.016f),Other(from,reach,.016f),
                            Other(to,reach,.016f),Other(to,0,.016f),KaWetThroat);
                        KaIndexBuiltDrainLip(Other(from,0,.016f),Other(to,0,.016f));
                        for(int gr=0;gr<4;gr++){
                            float f=Mathf.Lerp(from,to,(gr+.1f)/4f),e=Mathf.Lerp(from,to,(gr+.62f)/4f);
                            KaUpQuad(mesh,Other(f,.01f,.026f),Other(f,reach-.01f,.026f),
                                Other(e,reach-.01f,.026f),Other(e,.01f,.026f),KaLidOld[0]);
                        }
                        work.TapMouths.Add(source); work.ServiceLids++;
                    }
                }
                int pattern=KaPattern(id,serial);
                bool inlet=tapped || (serial+id)%29==12;
                bool repaired=pattern%13==1 || (blind && serial==1);
                var tint=repaired?KaLidNew[pattern%KaLidNew.Length]:KaLidOld[(pattern/5)%KaLidOld.Length];
                float inset=Min(.014f,piece*.09f);
                float s=start+inset*.60f,t=end-inset;
                float lip=Max(.007f,cover*.035f);
                float top=repaired?.027f:.023f;
                mesh.Runoff=flowing?-.83f:inlet?.48f:.16f;
                if(inlet && t-s>.30f){
                    // Real 2–3 cm intake below three concrete fingers; the floor
                    // behind stays continuous and passable, even for tiny feet.
                    float c=(s+t)*.5f,g=Min(.104f,(t-s)*.22f);
                    KaUpQuad(mesh,At(s,lip,top),At(s,cover-lip,top),At(c-g,cover-lip,top),At(c-g,lip,top),tint);
                    KaUpQuad(mesh,At(c+g,lip,top),At(c+g,cover-lip,top),At(t,cover-lip,top),At(t,lip,top),tint);
                    for(int f=0;f<3;f++){
                        float l=Mathf.Lerp(lip,cover-lip,(f+.10f)/3),r=Mathf.Lerp(lip,cover-lip,(f+.69f)/3);
                        KaUpQuad(mesh,At(c-g,l,top),At(c-g,r,top),At(c+g,r,top),At(c+g,l,top),tint);
                    }
                    // Damp, slightly sunken inlet mouth is visible through gaps.
                    mesh.Runoff=flowing?-1f:1f;
                    KaUpQuad(mesh,At(c-g,lip,.017f),At(c-g,cover-lip,.017f),At(c+g,cover-lip,.017f),At(c+g,lip,.017f),KaWetThroat);
                    work.ServiceLids++;
                }else{
                    KaUpQuad(mesh,At(s,lip,top),At(s,cover-lip,top),At(t,cover-lip,top),At(t,lip,top),tint);
                }
                if(repaired)work.Recast++;
                work.Lids++; k++;serial++;start=end;
            }
            mesh.Runoff=0;chain+=len;
        }
        work.Length+=chain;
    }

    private void BuildKAAprons(KaStreetConstruction work,JsonElement map)
    {
        var roads=map.GetProperty("roads");
        foreach(var info in work.Aprons){
            var pts=info.Points;var tris=Geometry2D.TriangulatePolygon(pts);
            if(tris.Length<3)throw new InvalidOperationException($"No triangles for yard {info.Yard}");
            var c=pts.Aggregate(Vector2.Zero,(s,p)=>s+p)/pts.Length;
            var road=ReadPairs(roads[info.Road][2]);float best=float.MaxValue;var dir=Vector2.Right;
            for(int i=1;i<road.Length;i++){
                var a=road[i-1];var b=road[i];var q=Geometry2D.GetClosestPointToSegment(c,a,b);
                float ds=q.DistanceSquaredTo(c);if(ds<best){best=ds;dir=a.DirectionTo(b);}
            }
            var kind=info.Finish==1?FinishKind.Ceramic:info.Finish==2?FinishKind.Paver:FinishKind.Concrete;
            var mesh=work.At(c,kind);mesh.Runoff=0;
            var tint=KaApronTints[info.Finish];
            // Baked polygons are clipped to existing yard boundaries including the
            // tapered wing; never draw a rectangle across a neighbour's wall.
            for(int t=0;t<tris.Length;t+=3)
                KaUpTri(mesh,GroundAt(pts[tris[t]],.064f),GroundAt(pts[tris[t+1]],.064f),GroundAt(pts[tris[t+2]],.064f),tint);
            // Real flush grout/pour joints cut to the polygon, not a floating quad.
            // Only narrow strips in the face are tessellated; flush borders stay safe.
            var perp=dir.Orthogonal();float spacing=info.Finish==0?1.38f:info.Finish==1?.43f:.66f;
            int bands=info.Finish==1?2:1;
            if(info.Finish==0)perp=(perp+.22f*dir).Normalized();
            for(int pass=0;pass<bands;pass++){
                var axis=pass==0?perp:dir;float lo=pts.Min(v=>v.Dot(axis)),hi=pts.Max(v=>v.Dot(axis));
                float phase=(KaPattern(info.Yard,pass)%100)*.01f*spacing;
                for(float x=MathF.Floor((lo-phase)/spacing)*spacing+phase;x<hi;x+=spacing){
                    if(x<lo+.012f)continue;
                    float width=info.Finish==1?.009f:.015f;
                    for(int t=0;t<tris.Length;t+=3){
                        var clip=KaTrimBand([pts[tris[t]],pts[tris[t+1]],pts[tris[t+2]]],axis,x,width);
                        for(int m=2;m<clip.Count;m++){
                            KaUpTri(mesh,GroundAt(clip[0],.068f),GroundAt(clip[m-1],.068f),GroundAt(clip[m],.068f),KaApronJoints[info.Finish]);
                            work.JointCuts++;
                        }
                    }
                }
            }
            if(work.Foci.TryGetValue(info.Yard,out var focus)){
                // A real tapered ramp from a surveyed route or civic frontage, not
                // a square deck painted in the opposite lane. Height follows the
                // nearest road, matching the raised yard edge within 4 mm.
                var wing=focus.Wing;var ix=Geometry2D.TriangulatePolygon(wing);
                if(ix.Length<3)throw new InvalidOperationException($"bad curb turnout {info.Yard}");
                float width=roads[info.Road][0].GetSingle();
                var axis=work.Approach[info.Yard].From;
                var normal=axis.DirectionTo(work.Approach[info.Yard].Inside);
                float reach=Min(.58f,Max(.24f,width*.145f));
                Vector3 Ramp(Vector2 pos,float delta=0){
                    float across=(pos-axis).Dot(normal);
                    return GroundAt(pos,Mathf.Lerp(.059f,.069f,Mathf.Clamp((across-width*.5f+reach)/reach,0,1))+delta);
                }
                var concre=work.At(c,FinishKind.Concrete);concre.Runoff=.08f;
                var toe=info.Finish==1?new Color("#aaa99b"):new Color("#aaa08c");
                for(int j=0;j<ix.Length;j+=3)KaUpTri(concre,Ramp(wing[ix[j]]),Ramp(wing[ix[j+1]]),Ramp(wing[ix[j+2]]),toe);
                // Slotted score lines across the toe, unlike the deeper channel grilles.
                var v=(dir+normal*.18f).Normalized();float mark=wing.Average(q=>q.Dot(v));
                foreach(float off in new[]{-.34f,.31f}) {
                    var band=KaTrimBand(wing.ToList(),v,mark+off,.019f);
                    for(int j=2;j<band.Count;j++)KaUpTri(concre,Ramp(band[0],.0025f),
                        Ramp(band[j-1],.0025f),Ramp(band[j],.0025f),new Color("#7c796e"));
                }
                concre.Runoff=0;work.WingsDrawn++;
            }
            work.ApronsDrawn++;if(info.Rw>0)work.BuiltRT.Add((info.Rw,info.Rt));
        }
    }
    private static List<Vector2> KaTrimBand(List<Vector2> ring,Vector2 axis,float x,float width){
        List<Vector2> Cut(List<Vector2> v,float d,int sign){
            List<Vector2> result=new(); if(v.Count==0)return result;
            var a=v[^1];float da=(a.Dot(axis)-d)*sign;
            foreach(var b in v){
                float db=(b.Dot(axis)-d)*sign;
                if((da>=0)!=(db>=0))result.Add(a.Lerp(b,da/(da-db)));
                if(db>=0)result.Add(b);a=b;da=db;
            }
            return result;
        }
        return Cut(Cut(ring,x,1),x+width,-1);
    }
    private void EndKAStreetWorks(KaStreetConstruction work,JsonElement map){
        KaLayLateralCovers(work);
        var root=Group("KAV2GangDanSaluran",Vector3.Zero);
        int chunks=0;
        foreach(var (key,surface) in work.Batches){
            if(surface.Triangles==0)continue;
            work.Triangles+=surface.Triangles;
            var mesh=Authored(surface,Vector3.Zero,"#b2aa97",root,.50f,key.Item2);
            mesh.Name=$"Tepi_{key.Item1.X}_{key.Item1.Y}_{key.Item2}";chunks++;
        }
        // Fail fast on a missing sector/resource rather than printing a false
        // completeness claim. No collision mesh was added to the path network.
        if(work.Roads!=map.GetProperty("roads").EnumerateArray().Count(r=>r[1].GetInt32()==0)
           || work.ApronsDrawn!=work.Aprons.Count || work.BuiltRT.Count!=106 || work.LeastDry<.82f
           || work.Approach.Count!=work.Aprons.Count || work.WingsDrawn!=work.Foci.Count || work.WingsDrawn<12
           || work.Length<48000 || work.ServiceLids<100 || work.Triangles>220000 || work.Inlets.Values.Sum(v=>v.Count)!=work.TapMouths.Count)
            throw new InvalidOperationException($"KA streetworks out of contract roads={work.Roads} aprons={work.ApronsDrawn} RT={work.BuiltRT.Count} dry={work.LeastDry} length={work.Length} triangles={work.Triangles}");
        GD.Print($"KAV2STREETS alleys={work.Roads} length_m={work.Length:F0} covers={work.Lids} inlets={work.ServiceLids} source_mouths={work.TapMouths.Count} flowing_mouths={work.TapMouths.Count(s=>s.Open)} recasts={work.Recast} aprons={work.ApronsDrawn} rt={work.BuiltRT.Count} focus={work.WingsDrawn} west={work.Aprons.Count(a=>a.Rw==0)} min_dry={work.LeastDry:F2} triangles={work.Triangles} batches={chunks}");
        work.Batches.Clear();
        if(OS.GetCmdlineUserArgs().Contains("--cek-bibir-saluran-v2"))
            Callable.From(KAV2CheckAvailableLips).CallDeferred();
        if(OS.GetCmdlineUserArgs().Contains("--cek-pelataran-v2"))
            Callable.From(()=>KaAuditStreetBodies(work)).CallDeferred();
    }
    // Test-only: render/stream neighbourhoods exactly as in play and walk the
    // real player into and out of each target. No teleport within either sweep.
    private async void KaAuditStreetBodies(KaStreetConstruction work){
        try{
            bool all=OS.GetCmdlineUserArgs().Contains("--semua-pelataran");
            var sites=all?work.Aprons:work.Aprons.GroupBy(h=>h.Rw).Select(v=>v.First())
                .Concat(work.Aprons.Where(h=>work.Foci.ContainsKey(h.Yard))).Distinct().ToList();
            int passed=0;List<int> bad=new(); HashSet<int> rws=new(); int focus=0;
            foreach(var h in sites){
                var run=work.Approach[h.Yard];
                LeaveHouse();feet=run.From;lastBlock=new(-500,-500);StreamKota();
                bool ok=CanWalk(feet);
                foreach(var target in new[]{run.Inside,run.From}){
                    if(!ok || !StrideKota(target-feet) || feet.DistanceTo(target)>.002f){
                        ok=false;break;
                    }
                }
                if(ok){passed++;if(h.Rw>0)rws.Add(h.Rw);if(work.Foci.ContainsKey(h.Yard))focus++;}
                else {bad.Add(h.Yard);GD.PrintErr($"KAV2_APRON_BLOCKED yard={h.Yard} rw={h.Rw} at={feet} from={run.From} to={run.Inside}");}
                // Let Godot release queued previous stream regions before the next.
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            GD.Print($"KAV2_APRON_WALK passed={passed}/{sites.Count} rw={rws.Count} focus={focus} mode={(all?"all":"sample")} failed={bad.Count}");
            GetTree().Quit(bad.Count==0 && rws.Count==9 && focus==work.Foci.Count?0:1);
        }catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
