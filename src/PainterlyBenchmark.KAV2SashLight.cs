using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // A closed service back, party wall, or invented glazed opening must not
    // light the desk. One genuine diffusing sash per actual storey, no new
    // material instances or scene lights. Only re-evaluated on interaction.
    private sealed record V2SkySash(int Edge,V2SashCut Cut,Vector2 Centre,Vector2 In,float Exposure);
    private HousePlan? v2SkyHouse;
    private readonly V2SkySash?[] v2SkyCuts=new V2SkySash?[3];
    private readonly Vector4[] v2SkyPos=new Vector4[3],v2SkyFrame=new Vector4[3],v2SkyStop=new Vector4[3];
    private Vector4 v2SkyFloor;

    // ray vs real wall span in metres; an incident ray beginning on a wall is
    // allowed to leave it, but not penetrate the next partition.
    private static float V2HitSpan(Vector2 start,Vector2 dir,Vector2 a,Vector2 b){
        var edge=b-a;float den=dir.Cross(edge);
        if(Abs(den)<.000002f)return float.PositiveInfinity;
        var off=a-start;float t=off.Cross(edge)/den,u=off.Cross(dir)/den;
        return t>.014f&&u>=-.0001f&&u<=1.0001f?t:float.PositiveInfinity;
    }
    private float V2OutdoorSash(Persil home,Vector2 pc,Vector2 outDir,float elevation,int edge){
        // Measure the skyline from the real aperture, not from a façade label.
        // Cos²(horizon angle) is an angular openness proxy, not measured lux.
        const float limit=12f;
        Vector2 origin=pc+outDir*.032f;Vector2I block=BlockOf(pc);
        var rays=new[]{outDir.Rotated(-.48f),outDir,outDir.Rotated(.48f)};
        Span<float> horizon=stackalloc float[3];
        for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){
            if(!blocks.TryGetValue(block+new Vector2I(dx,dz),out var neighbours))continue;
            foreach(var h in neighbours){
                if(h==home)continue;
                float above=Grade(h.Door)+.078f+(2.79f+(h.Key%8)*.067f)*h.Tingkat-elevation;
                if(above<=.01f)continue;
                for(int j=0;j<h.V.Length;j++){
                    var a=h.V[j];var b=h.V[(j+1)%h.V.Length];var e=b-a;
                    if(origin.DistanceSquaredTo(a+e*Mathf.Clamp((origin-a).Dot(e)/Max(e.LengthSquared(),.000001f),0,1))>limit*limit)continue;
                    for(int k=0;k<3;k++){
                        float t=V2HitSpan(origin,rays[k],a,b);
                        if(t<limit)horizon[k]=Max(horizon[k],above/Max(.06f,t));
                    }
                }
            }
        }
        float sky=.28f/(1+horizon[0]*horizon[0])+.44f/(1+horizon[1]*horizon[1])+.28f/(1+horizon[2]*horizon[2]);
        if(edge==0){
            var hood=KAV2FrontFor(home);float x=(pc-home.Door).Dot(home.V[0].DirectionTo(home.V[1]));
            if(hood.Kind!=KAFrontKind.Plain && hood.Reach>.16f && x>hood.Left && x<hood.Right){
                float gap=Grade(home.Door)+.078f+KAV2FrontUnderside(hood)-elevation;
                if(gap>=0 && gap<hood.Reach*2.9f){
                    float aspect=gap/Max(.08f,hood.Reach);
                    sky*=.34f+.66f*(aspect*aspect/(1+aspect*aspect));
                }
            }
        }
        return Mathf.Clamp(sky,0,1);
    }
    private void V2PickSkySashes(HousePlan plan){
        var home=plan.Home;float outer=Grade(home.Door)+.078f;
        Span<V2SashCut> cuts=stackalloc V2SashCut[2];
        for(int f=0;f<Min(3,home.Floors);f++){
            float score=.001f;
            for(int e=0;e<home.V.Length;e++){
                var a=home.V[e];var axis=a.DirectionTo(home.V[(e+1)%home.V.Length]);var outDir=axis.Orthogonal();
                int n=V2Cuts(home,f,e,outer-plan.Base,cuts,false);
                for(int j=0;j<n;j++){
                    var c=cuts[j];if(c.Role!=KAV2LaneUse.None)continue; // a physically boarded service back
                    var pc=a+axis*c.X;float size=2*c.Half*(c.Head-c.Sill);
                    float middle=plan.Base+plan.Rise*f+(c.Sill+c.Head)*.5f;
                    float outside=V2OutdoorSash(home,pc,outDir,middle,e);
                    float conductance=outside*(c.Street?.80f:.49f); // frosted glass vs louvres
                    float rank=size*conductance;
                    foreach(var bay in plan.Levels[f]){
                        if(bay.Kind is not ("Dapur" or "Meja" or "Usaha" or "Baca" or "Kelas"))continue;
                        float distance=pc.DistanceTo(bay.C);
                        if(distance<1.4f){rank*=1+.17f*(1-distance/1.4f);break;}
                    }
                    if(rank>score){score=rank;v2SkyCuts[f]=new(e,c,pc,-outDir,conductance);}
                }
            }
        }
    }
    private static float V2SashReach(HousePlan plan,int f,V2SkySash s,float fraction){
        var h=plan.Home;
        var d=s.In;var start=s.Centre+d*.022f+d.Orthogonal()*s.Cut.Half*fraction;
        float reach=2.32f;
        void Stop(Vector2 a,Vector2 b){float t=V2HitSpan(start,d,a,b);if(t<reach)reach=Max(0,t-.025f);}
        for(int i=0;i<h.V.Length;i++)if(i!=s.Edge)Stop(h.V[i],h.V[(i+1)%h.V.Length]);
        foreach(var b in plan.Levels[f]){
            bool cupboard=b.Kind=="Lemari";
            if(!b.Enclosed && !cupboard)continue;
            float hw=b.W*.5f,hl=b.L*.5f;
            var fl=b.At(-hw,-hl);var fr=b.At(hw,-hl);var bl=b.At(-hw,hl);var br=b.At(hw,hl);
            // A wardrobe directly pressed against the glass blocks its own
            // opening; a low table and bed are receivers, not tall obstacles.
            if(cupboard){var p=b.Local(start);if(Abs(p.X)<hw&&Abs(p.Y)<hl)return 0;}
            if(!b.Exterior(h,bl,br))Stop(bl,br);
            if(!b.Exterior(h,bl,fl))Stop(bl,fl);
            if(!b.Exterior(h,br,fr))Stop(br,fr);
            if(!b.Enclosed||!b.Open)Stop(fl,fr);
            else{Stop(fl,b.At(-b.Gap*.5f,-hl));Stop(b.At(b.Gap*.5f,-hl),fr);}
        }
        return reach;
    }
    private void V2UpdateSashLight(HousePlan? plan){
        if(plan!=v2SkyHouse){
            v2SkyHouse=plan;Array.Clear(v2SkyCuts);
            if(plan!=null)V2PickSkySashes(plan);
        }
        Array.Clear(v2SkyPos);Array.Clear(v2SkyFrame);Array.Clear(v2SkyStop);
        v2SkyFloor=Vector4.Zero;
        if(plan!=null){
            float day=Mathf.SmoothStep(-.08f,.30f,Sun.GlobalBasis.Z.Y);
            v2SkyFloor=new(plan.Base,plan.Rise,Min(3,plan.Home.Floors),day);
            for(int f=0;f<3;f++)if(v2SkyCuts[f] is {} a){
                var c=a.Cut;float mid=(c.Head+c.Sill)*.5f;
                v2SkyPos[f]=new(a.Centre.X,plan.Base+f*plan.Rise+mid,a.Centre.Y,a.Exposure);
                v2SkyFrame[f]=new(a.In.X,a.In.Y,c.Half,(c.Head-c.Sill)*.5f);
                v2SkyStop[f]=new(V2SashReach(plan,f,a,-.72f),V2SashReach(plan,f,a,0),V2SashReach(plan,f,a,.72f),0);
            }
        }
        foreach(var mat in dryFinishes.Values){
            mat.SetShaderParameter("ka_story",v2SkyFloor);mat.SetShaderParameter("ka_sash_pos",v2SkyPos);
            mat.SetShaderParameter("ka_sash_frame",v2SkyFrame);mat.SetShaderParameter("ka_sash_limit",v2SkyStop);
        }
    }

    private readonly HashSet<int> v2CheckedSkyHomes=new();
    private int v2SkyGlass,v2SkyBlind,v2SkyClosed,v2SkySheltered;
    private void V2CheckSkySashes(Persil h,bool opened){
        if(visitPlan==null || v2SkyHouse!=visitPlan)throw new InvalidOperationException("Window lighting leaked across active house");
        bool newHouse=opened&&v2CheckedSkyHomes.Add(h.Key);if(!opened)v2SkyClosed++;
        float day=v2SkyFloor.W,solar=Sun.GlobalBasis.Z.Y;
        if((solar<-.1f && day>.001f)||(solar>.30f&&day<.99f))throw new InvalidOperationException("Sash ignores true sun altitude");
        foreach(var mat in dryFinishes.Values){
            var a=mat.GetShaderParameter("ka_sash_pos").AsVector4Array();
            var b=mat.GetShaderParameter("ka_sash_frame").AsVector4Array();
            var c=mat.GetShaderParameter("ka_sash_limit").AsVector4Array();
            if(a.Length!=3 || b.Length!=3 || c.Length!=3)throw new InvalidOperationException("Renderer window uniform arrays not bound");
            for(int f=0;f<3;f++)if(!a[f].IsEqualApprox(v2SkyPos[f]) || !b[f].IsEqualApprox(v2SkyFrame[f]) ||
                !c[f].IsEqualApprox(v2SkyStop[f]))throw new InvalidOperationException("Sash uniforms not in the current floor frame");
        }
        if(!newHouse)return;
        for(int f=0;f<h.Floors;f++){
            if(v2SkyCuts[f] is not {} window){v2SkyBlind++;continue;}
            if(window.Cut.Role!=KAV2LaneUse.None)throw new InvalidOperationException("Opaque service hatch transmits window light");
            Vector3 chart=new(v2SkyPos[f].X,v2SkyPos[f].Y,v2SkyPos[f].Z);
            if(Mathf.Abs(chart.Y-(visitPlan.Base+f*visitPlan.Rise+(window.Cut.Sill+window.Cut.Head)*.5f))>.001f)
                throw new InvalidOperationException("Light belongs to a different floor");
            if(v2SkyStop[f].X>2.321f || v2SkyStop[f].Y>2.321f || v2SkyStop[f].Z>2.321f)throw new InvalidOperationException("Sky beyond bounded room reach");
            // Read actual deposited glass corners in the full shell; the timber
            // back of a lane service shutter cannot satisfy these measurements.
            var corners=new bool[4];var along=h.V[window.Edge].DirectionTo(h.V[(window.Edge+1)%h.V.Length]);
            foreach(var ch in storeys[f].Full.GetChildren()){
                if(ch is not MeshInstance3D mi || mi.Mesh is not ArrayMesh || mi.GetActiveMaterial(0) is not ShaderMaterial m ||
                    m.GetShaderParameter("surface_id").AsInt32()!=(int)FinishKind.Glass)continue;
                using var data=mi.Mesh.SurfaceGetArrays(0);
                var verts=data[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                foreach(var v in verts){
                    var rel=new Vector2(v.X,v.Z)-window.Centre;
                    if(Abs(rel.Dot(window.In)+.026f)>.006f || Abs(Abs(rel.Dot(along))-window.Cut.Half)>.006f)continue;
                    int y=Abs(v.Y-window.Cut.Sill)<.006f?0:Abs(v.Y-window.Cut.Head)<.006f?1:-1;
                    if(y>=0)corners[y*2+(rel.Dot(along)>0?1:0)]=true;
                }
            }
            if(Array.IndexOf(corners,false)>=0)throw new InvalidOperationException($"No matching glass at chosen sash {h.Key}/{f}/{window.Edge}");
            v2SkyGlass++;if(window.Exposure<.29f)v2SkySheltered++;
        }
    }
    private void V2ReportSkySashes(){
        if(v2CheckedSkyHomes.Count<20 || v2SkyGlass<10 || v2SkyClosed<20 || v2SkySheltered==0)
            throw new InvalidOperationException($"Insufficient live aperture coverage: homes {v2CheckedSkyHomes.Count} glass {v2SkyGlass} closed {v2SkyClosed} dim {v2SkySheltered}");
        GD.Print($"KAV2_MATERIAL sash_sky homes={v2CheckedSkyHomes.Count} real_glass={v2SkyGlass} no_opening={v2SkyBlind} sheltered={v2SkySheltered} closed_front_door_keeps_panes={v2SkyClosed} sun_altitude_basis={Sun.GlobalBasis.Z.Y:F2}");
    }
}
