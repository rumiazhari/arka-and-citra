using Godot;
using System;
using System.Linq;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Same scene and GI features as before; the three prevailing states mix
    // direct light and diffuse skylight differently. No extra reflection probe,
    // real-time interior light, new texture or per-frame allocation.
    private void KAV2Daylight(string[] args)
    {
        string? requested = args.FirstOrDefault(x=>x.StartsWith("--weather=",StringComparison.Ordinal));
        float cover = requested switch {
            "--weather=clear"=>.09f, "--weather=overcast"=>.90f, "--weather=humid"=>.42f,
            _=>Mathf.Lerp(.42f,.77f,streetRain)
        };
        float day=Mathf.SmoothStep(-.11f,.27f,Sun.GlobalBasis.Z.Y);
        var env=Atmosphere;
        env.AmbientLightSource=Godot.Environment.AmbientSource.Sky;
        env.ReflectedLightSource=Godot.Environment.ReflectionSource.Sky;
        env.AmbientLightSkyContribution=Mathf.Lerp(.27f,.49f,cover);
        // Rendered street A/B: white cement and the market canopy looked
        // like midday sun even in humid/wet weather. Reduce direct incident
        // energy under cloud, not every pixel; keep real awning shadows.
        Sun.LightEnergy*=Mathf.Lerp(1.55f,1.02f,day*cover);
        Sun.ShadowOpacity=Mathf.Lerp(.97f,.80f,day*cover);
        Sun.LightColor=Sun.LightColor.Lerp(new Color("#ffdba6"),.62f*day);
        if(tier>=Tier.High&&!(kota&&tier<Tier.Ultra))Sun.LightAngularDistance+=.83f*day*cover;
        // Neutral chalk stays warm under a canopy; cooler reflected sky still
        // separates silhouettes in narrow streets. Do not flatten night into day.
        var daylight=new Color("#c0cfe1").Lerp(new Color("#cdd7d6"),cover);
        env.AmbientLightColor=new Color("#8091ad").Lerp(daylight,day);
        env.AmbientLightEnergy=Mathf.Lerp(.19f,Mathf.Lerp(.44f,.56f,cover),day);
        env.TonemapExposure=Mathf.Lerp(1.02f,1.06f,day*cover);
        streetBounce=Mathf.Lerp(.11f,Mathf.Lerp(.50f,.62f,cover),day);
        KumuhUdara(day,cover);
    }

    private static float KAV2FrontUnderside(KAFront f)=>f.Kind switch{
        KAFrontKind.LeanTo=>f.Rise-.015f-.052f,                 // folded back sheet, not outer drip edge
        KAFrontKind.VentEave=>f.Rise+.22f+.04f-.052f,         // cap above pierced vent
        _=>f.Rise+.055f-.12f                                   // underside of joisted projection
    };

    private static void KAV2SetupSkyLip(Persil h,KAFront f,Sculpt shape,bool front,float baseY){
        shape.SideSky=false;
        if(!front || f.Kind==KAFrontKind.Plain || f.Reach<.18f || f.Right-f.Left<.2f){
            shape.SkyLip=null;return;
        }
        var axis=h.V[0].DirectionTo(h.V[1]);
        shape.SkyLip=(h.Door+axis*((f.Left+f.Right)*.5f),axis,2f/(f.Right-f.Left),
            baseY+KAV2FrontUnderside(f),1f/f.Reach);
    }

    // The surveyed side/rear wash or serving hatch has its own axis, mouth
    // and spring height, not the front doorway's width or timber projection.
    private static void KAV2SetupSideSkyLip(KAV2LaneBay q,Sculpt shape,float baseY){
        if(!q.Active || q.Z<.16f || q.ER-q.EL<.20f){shape.SkyLip=null;return;}
        shape.SideSky=true;
        shape.SkyLip=(q.At((q.EL+q.ER)*.5f,0),q.Along,2f/(q.ER-q.EL),
            baseY+q.Spring-.061f,1f/q.Z);
    }

    private void KAV2CheckSidelineSky(){
        int homes=0,vertices=0;
        foreach(var h in around){
            if(h.Shell==null || !h.Detail || h.Shell.IsQueuedForDeletion())continue;
            var bays=KAV2SideBaysFor(h);
            if(!bays.Any(q=>q.Active))continue;
            float grade=Grade(h.Door)+.078f;
            bool sampled=false;
            foreach(var child in h.Shell.GetChildren()){
                if(child is not MeshInstance3D mi || mi.Mesh is not ArrayMesh ||
                   mi.GetActiveMaterial(0) is not ShaderMaterial sm ||
                   (FinishKind)sm.GetShaderParameter("surface_id").AsInt32() is not
                       (FinishKind.Limewash or FinishKind.Brick or FinishKind.Concrete))continue;
                using var a=mi.Mesh.SurfaceGetArrays(0);
                if(a[(int)Godot.Mesh.ArrayType.Color].VariantType!=Variant.Type.PackedColorArray)continue;
                var c=a[(int)Godot.Mesh.ArrayType.Color].AsColorArray();
                var flag=a[(int)Godot.Mesh.ArrayType.TexUV2].AsVector2Array();
                var v=a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                if(v.Length!=c.Length || v.Length!=flag.Length)continue;
                for(int j=0;j<v.Length;j++){
                    if(Mathf.Abs(c[j].A-231f/255f)>.0025f)continue;
                    var pt=mi.ToGlobal(v[j]);var xz=new Vector2(pt.X,pt.Z);
                    bool belongs=false;
                    foreach(var q in bays){
                        if(!q.Active || Mathf.Abs((xz-q.Mid).Dot(q.Normal))>.045f)continue;
                        var centre=q.At((q.EL+q.ER)*.5f,0);
                        float expectedX=(xz-centre).Dot(q.Along)*2/(q.ER-q.EL);
                        float expectedY=(pt.Y-(grade+q.Spring-.061f))/q.Z;
                        if(Mathf.Abs(flag[j].X-expectedX)>.07f || Mathf.Abs(flag[j].Y-expectedY)>.09f)continue;
                        belongs=true;break;
                    }
                    if(!belongs)throw new InvalidOperationException("KAV2 side shade without attached overhang: "+h.Key);
                    vertices++;sampled=true;
                }
            }
            if(sampled && ++homes==5)break;
        }
        if(homes<2)throw new InvalidOperationException("KAV2 surveyed side service shade missing: "+homes);
        GD.Print($"KAV2_MATERIAL side_shelter homes={homes} vertices={vertices} real_side_projection=ok");
    }

    private void KAV2CheckLipGeometry(){
        int homes=0,verts=0; // bounded; one homogeneous chart per real front
        foreach(var h in around){
            if(h.Shell is null || !h.Detail || h.Shell.IsQueuedForDeletion())continue;
            var f=KAV2FrontFor(h);
            if(f.Kind==KAFrontKind.Plain)continue;
            var axis=h.V[0].DirectionTo(h.V[1]);
            var centre=h.Door+axis*((f.Left+f.Right)*.5f);
            float elev=Grade(h.Door)+.078f+KAV2FrontUnderside(f);
            bool counted=false;
            foreach(var child in h.Shell.GetChildren()){
                if(child is not MeshInstance3D mi || mi.Mesh is not ArrayMesh || mi.GetActiveMaterial(0) is not ShaderMaterial sm)continue;
                var kind=(FinishKind)sm.GetShaderParameter("surface_id").AsInt32();
                if(kind is not (FinishKind.Limewash or FinishKind.Brick or FinishKind.Concrete))continue;
                using var a=mi.Mesh.SurfaceGetArrays(0);
                if(a[(int)Godot.Mesh.ArrayType.Color].VariantType!=Variant.Type.PackedColorArray)continue;
                var colors=a[(int)Godot.Mesh.ArrayType.Color].AsColorArray();
                var uv2=a[(int)Godot.Mesh.ArrayType.TexUV2].AsVector2Array();
                var pos=a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                if(uv2.Length!=pos.Length || colors.Length!=pos.Length)continue;
                for(int i=0;i<pos.Length;i++){
                    if(Mathf.Abs(colors[i].A-235f/255f)>.003f)continue;
                    var p=mi.ToGlobal(pos[i]);var xz=new Vector2(p.X,p.Z);
                    if(Mathf.Abs((xz-h.Door).Dot(h.Out))>.065f ||
                       Mathf.Abs(uv2[i].X-(xz-centre).Dot(axis)*2/(f.Right-f.Left))>.07f ||
                       Mathf.Abs(uv2[i].Y-(p.Y-elev)/f.Reach)>.08f)
                        throw new InvalidOperationException("KAV2 hovering roof shade not bound to actual wall: "+h.Key);
                    verts++;counted=true;
                }
            }
            if(counted && ++homes==5)break;
        }
        if(homes<3)throw new InvalidOperationException("KAV2 real front shade missing: "+homes);
        GD.Print($"KAV2_MATERIAL shelter_geometry frontages={homes} vertices={verts} actual_projection=ok");
    }

    private void KAV2CheckKilnSurface(){
        int homes=0,mainFaces=0,returned=0;
        foreach(var h in around){
            if(h.Shell==null || h.Shell.IsQueuedForDeletion() || !h.Detail)continue;
            foreach(var child in h.Shell.GetChildren()){
                if(child is not MeshInstance3D mi || mi.Mesh is not ArrayMesh ||
                   mi.GetActiveMaterial(0) is not ShaderMaterial sm ||
                   sm.GetShaderParameter("surface_id").AsInt32()!=(int)FinishKind.Brick)continue;
                using var a=mi.Mesh.SurfaceGetArrays(0);
                if(a[(int)Godot.Mesh.ArrayType.Color].VariantType!=Variant.Type.PackedColorArray)continue;
                var c=a[(int)Godot.Mesh.ArrayType.Color].AsColorArray();
                var uv=a[(int)Godot.Mesh.ArrayType.TexUV].AsVector2Array();
                if(uv.Length==0 || uv.Length!=c.Length || !uv.Any(x=>x.X>.99f))continue;
                int body=c.Count(col=>Mathf.Abs(col.A-239f/255f)<.0025f || Mathf.Abs(col.A-235f/255f)<.0025f || Mathf.Abs(col.A-231f/255f)<.0025f);
                int trim=c.Count(col=>col.A>.999f);
                if(body==0)throw new InvalidOperationException("KAV2 all brick wall skin lost at "+h.Key);
                mainFaces+=body;returned+=trim;homes++;
            }
            if(homes>=5 && returned>0)break;
        }
        if(homes<3 || returned==0)throw new InvalidOperationException($"KAV2 brick batch cannot separate returned trim supplied by mesh ({homes}/{returned})");
        GD.Print($"KAV2_MATERIAL brick_geometry homes={homes} wall_vertices={mainFaces} trim_vertices={returned}");
    }

    private void KAV2CheckActualBridges(){
        int waterVerts=0,deckVerts=0;
        bool first=false,second=false;
        foreach(var child in world.GetChildren()){
            if(child is not MeshInstance3D mi || mi.Mesh is not ArrayMesh ||
               mi.GetActiveMaterial(0) is not ShaderMaterial mat || mat.Shader!=shader)continue;
            int typ=mat.GetShaderParameter("surface_id").AsInt32();
            if(typ!=(int)FinishKind.Water && typ!=(int)FinishKind.Wood)continue;
            using var a=mi.Mesh.SurfaceGetArrays(0);
            if(a[(int)Godot.Mesh.ArrayType.TexUV].VariantType!=Variant.Type.PackedVector2Array)continue;
            var uv=a[(int)Godot.Mesh.ArrayType.TexUV].AsVector2Array();
            var v=a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
            if(uv.Length!=v.Length)continue;
            if(typ==(int)FinishKind.Water){
                var bridge=mat.GetShaderParameter("ka_bridges").AsVector2();
                var clock=mat.GetShaderParameter("ka_canal").AsVector3();
                if(bridge.DistanceTo(new(KAFirstBridge,KASecondBridge))>.01f ||
                   Mathf.Abs(clock.X-KABridgeDeckWidth*.5f)>.01f || (clock.Z<.01f)!=stillWeather ||
                   (Sun.GlobalBasis.Z.Y<-.11f && clock.Y>.01f))
                    throw new InvalidOperationException("KAV2 water clock/bridge/sky disconnected from weather or built crossings");
                for(int k=0;k<v.Length;k++){
                    var p=mi.ToGlobal(v[k]);
                    if(Mathf.Abs(uv[k].X+uv[k].Y-25)>.02f ||
                       Mathf.Abs((p.X-Kali(p.Z)+25)-uv[k].X)>.05f)
                        throw new InvalidOperationException("KAV2 water fibre not attached to surveyed channel");
                }
                waterVerts+=v.Length;
            }else{
                if(a[(int)Godot.Mesh.ArrayType.Color].VariantType!=Variant.Type.PackedColorArray)continue;
                var tint=a[(int)Godot.Mesh.ArrayType.Color].AsColorArray();
                if(tint.Length!=v.Length)continue;
                for(int k=0;k<v.Length;k++){
                    if(Mathf.Abs(tint[k].A-227f/255f)>.0025f)continue;
                    var p=mi.ToGlobal(v[k]);
                    bool one=Mathf.Abs(p.Z-KAFirstBridge)<KABridgeDeckWidth*.52f;
                    float station=one?KAFirstBridge:KASecondBridge;
                    if(Mathf.Abs((p.Z-station)-uv[k].X)>.025f ||
                       Mathf.Abs((p.X-Kali(station))-uv[k].Y)>.035f ||
                       Mathf.Abs(uv[k].X)>KABridgeDeckWidth*.52f)
                        throw new InvalidOperationException("KAV2 plank wear not attached to true deck");
                    first|=one;second|=!one;deckVerts++;
                }
            }
        }
        if(!first || !second || waterVerts<340 || deckVerts<2400)
            throw new InvalidOperationException($"KAV2 missing canal or one of two wood decks {waterVerts}/{deckVerts}");
        GD.Print($"KAV2_MATERIAL canal_geometry channel_vertices={waterVerts} deck_vertices={deckVerts} crossings=2 still={stillWeather}");
    }

    // Integration gate: inspect the same *submitted* ArrayMeshes which a camera
    // sees after arriving at the market. Unit samples alone cannot catch a
    // batch assembler which discards the authored tags or binds the wrong shader.
    // Only read the bounded curb/fixture/shell roots; never inspect every house.
    private void KAV2CheckLiveFinish()
    {
        KAV2CheckLipGeometry();KAV2CheckSidelineSky();KAV2CheckKilnSurface();KAV2CheckActualBridges();
        static void Require(bool ok,string reason) {
            if(!ok)throw new InvalidOperationException("KAV2 real materials: "+reason);
        }
        static bool FloorLike(FinishKind id)=>id is FinishKind.Concrete or FinishKind.Asphalt or FinishKind.Paver
            or FinishKind.Soil or FinishKind.Ceramic;
        bool Rendered(MeshInstance3D mi,out FinishKind kind) {
            kind=FinishKind.Paint;
            if(mi.Mesh is not ArrayMesh || mi.Mesh.GetSurfaceCount()!=1 ||
                mi.GetActiveMaterial(0) is not ShaderMaterial m || m.Shader!=shader) return false;
            kind=(FinishKind)m.GetShaderParameter("surface_id").AsInt32();
            return true;
        }
        static Vector2[] Tex2(Godot.Collections.Array a,Godot.Mesh.ArrayType k) {
            var v=a[(int)k];return v.VariantType==Variant.Type.PackedVector2Array?v.AsVector2Array():[];
        }
        var roads=world.GetNodeOrNull<Node3D>("KAV2GangDanSaluran");
        Require(roads!=null,"missing playable streetworks root");
        int collectorBatches=0,sourceBatches=0;
        foreach(var child in roads!.GetChildren()){
            if(child is not MeshInstance3D mi || !Rendered(mi,out var kind) || !FloorLike(kind))continue;
            using var a=mi.Mesh.SurfaceGetArrays(0);
            var uv2=Tex2(a,Godot.Mesh.ArrayType.TexUV2);
            if(uv2.Any(t=>t.Y>.40f))collectorBatches++;
            if(uv2.Any(t=>t.Y<-.40f))sourceBatches++;
        }
        Require(collectorBatches>=8 && sourceBatches>0,
            $"wet gutters missing, collector batches={collectorBatches} tap batches={sourceBatches}");

        int washSites=0,dryCourts=0,crowns=0;
        void ReadCourtsAndCrowns(){
            foreach(var child in world.GetChildren()){
                if(child.IsQueuedForDeletion())continue;
                // The actual surveyed road ribbons, not the new gutter or test mesh.
                if(crowns<4 && child is MeshInstance3D road && Rendered(road,out var roadKind) &&
                    roadKind==FinishKind.Paver){
                    using var a=road.Mesh.SurfaceGetArrays(0);
                    var uv2=Tex2(a,Godot.Mesh.ArrayType.TexUV2);
                    if(uv2.Length>24 && uv2.All(t=>Mathf.Abs(t.Y)<.001f))crowns++;
                }
                if(child is not Node3D court || !court.Name.ToString().StartsWith("KAV2_",StringComparison.Ordinal))continue;
                bool wash=court.Name.ToString().StartsWith("KAV2_Wash_",StringComparison.Ordinal);
                bool receptacle=false,drain=false,ordinary=false,collector=false;
                foreach(var item in court.GetChildren()){
                    if(item is not MeshInstance3D mi || !Rendered(mi,out var kind) || !FloorLike(kind))continue;
                    using var a=mi.Mesh.SurfaceGetArrays(0);
                    var uv2=Tex2(a,Godot.Mesh.ArrayType.TexUV2);
                    var v=a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                    if(uv2.Length!=v.Length || uv2.Length==0)continue;
                    for(int k=0;k<v.Length;k++){
                        float flag=uv2[k].Y,localY=v[k].Y;
                        if(flag<-.4f){
                            Require(wash,"active water on non-wash yard "+court.Name);
                            // Above ground in a trough and at the separate low drain.
                            if(localY>.35f)receptacle=true;
                            if(localY<.12f)drain=true;
                        }else if(Mathf.Abs(flag)<.001f)ordinary=true;
                        else if(flag>.30f)collector=true;
                    }
                }
                if(wash){
                    Require(ordinary,"no dry approach at "+court.Name);
                    if(receptacle || drain){Require(receptacle && drain,"active tap missing receiver or drain at "+court.Name);washSites++;}
                    else Require(collector,"idle wash has neither a source nor a rain collector at "+court.Name);
                }else if(ordinary)dryCourts++;
            }
        }
        ReadCourtsAndCrowns();
        // The renderer streams working fixtures by player distance. At Pasar
        // there need not be a tap in the active radius. Actually visit the
        // surveyed public entrance to the RW07 wash recess, then restore Pasar.
        var initial=feet;
        feet=new Vector2(-292.535f,616.545f);lastBlock=new(-500,-500);
        StreamKota();KotaCamera();ReadCourtsAndCrowns();
        feet=initial;lastBlock=new(-500,-500);StreamKota();KotaCamera();
        Require(crowns==4 && washSites>0 && dryCourts>0,
            $"missing dry crowns/courts or basins ({crowns}/{dryCourts}/{washSites})");

        int parcelSamples=0;
        foreach(var h in around){
            if(h.Shell==null || !h.Shell.IsVisibleInTree() || h.Shell.IsQueuedForDeletion())continue;
            foreach(var child in h.Shell.GetChildren()){
                if(child is not MeshInstance3D mi || !Rendered(mi,out var kind) || kind!=FinishKind.Limewash)continue;
                using var a=mi.Mesh.SurfaceGetArrays(0);
                var uv=Tex2(a,Godot.Mesh.ArrayType.TexUV);
                var v=a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                if(uv.Length!=v.Length || uv.Length==0 || !uv.Any(x=>x.X>.99f))continue;
                float grade=Grade(h.Door)+.078f;
                bool low=false,high=false;
                for(int i=0;i<v.Length;i++){
                    Require(Mathf.Abs(uv[i].X-1)<.004f &&
                        Mathf.Abs(uv[i].Y-(mi.ToGlobal(v[i]).Y-grade))<.045f,
                        $"plinth height not based on floor of parcel {h.Key}");
                    if(uv[i].Y<.25f)low=true;
                    if(uv[i].Y>2.2f)high=true;
                }
                Require(low && high,"missing floor/upstairs separation "+h.Key);
                parcelSamples++;break;
            }
            if(parcelSamples==4)break;
        }
        Require(parcelSamples==4,"four real grade-coded limewash facades required; sampled="+parcelSamples);
        GD.Print($"KAV2_MATERIAL live_geometry gutters={collectorBatches} active_mouths={sourceBatches} dry_crowns={crowns} wet_courts={washSites} dry_courts={dryCourts} facade_grade={parcelSamples}");
    }

    // Camera-streamed real balcony linens / valances: at least one triangle
    // on each counted house must join a fixed UPHILL edge to a movable lower
    // edge. Verify the finish actually participates in the existing gust clock.
    private void KAV2CheckLiveLinen()
    {
        int houses=0,fixtures=0;
        foreach(var h in around){
            if(!h.Detail || h.Shell==null || h.Shell.IsQueuedForDeletion())continue;
            bool found=false;
            foreach(var child in h.Shell.GetChildren()){
                if(child is not MeshInstance3D mi || mi.Mesh is not ArrayMesh ||
                    mi.GetActiveMaterial(0) is not ShaderMaterial m || m.Shader!=shader ||
                    m.GetShaderParameter("surface_id").AsInt32()!=(int)FinishKind.Fabric)continue;
                using var a=mi.Mesh.SurfaceGetArrays(0);
                var p=a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                var f=a[(int)Godot.Mesh.ArrayType.TexUV2].AsVector2Array();
                if(f.Length!=p.Length || !f.Any(v=>v.X>.002f))continue;
                if(!movingMaterials.Contains(m))throw new InvalidOperationException("KAV2 real linen missing from gust clock");
                var indices=a[(int)Godot.Mesh.ArrayType.Index];
                var idx=indices.VariantType==Variant.Type.PackedInt32Array?indices.AsInt32Array():[];
                int length=idx.Length>0?idx.Length:p.Length;
                int VertexIndex(int j)=>idx.Length>0?idx[j]:j;
                for(int j=0;j+2<length;j+=3){
                    float highestPinned=float.NegativeInfinity,lowestHem=float.PositiveInfinity;
                    for(int k=0;k<3;k++){
                        int vi=VertexIndex(j+k);
                        if(f[vi].X<.0001f)highestPinned=Mathf.Max(highestPinned,p[vi].Y);
                        if(f[vi].X>.002f)lowestHem=Mathf.Min(lowestHem,p[vi].Y);
                    }
                    if(highestPinned>lowestHem+.045f){found=true;fixtures++;break;}
                }
            }
            if(found && ++houses>=8)break;
        }
        if(houses<3)throw new InvalidOperationException("KAV2 defined, but no anchored linen on actual streamed facades: "+houses);
        GD.Print($"KAV2_MATERIAL linen_meshes={fixtures} facades={houses} pinned_upper_edge=ok");
    }

    private void KAV2CheckFloorCourses(HousePlan plan)
    {
        var home=plan.Home;
        var across=home.V[0].DirectionTo(home.V[1]);
        var inward=-home.Out;
        int floors=0;
        foreach(var storey in storeys){
            foreach(var item in storey.Root.GetChildren()){
                if(item is not MeshInstance3D mi || mi.Mesh is not ArrayMesh ||
                    mi.GetActiveMaterial(0) is not ShaderMaterial m || m.Shader!=shader ||
                    m.GetShaderParameter("surface_id").AsInt32()!=(int)FinishKind.Ceramic)continue;
                using var a=mi.Mesh.SurfaceGetArrays(0);
                var p=a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                var attr=a[(int)Godot.Mesh.ArrayType.TexUV];
                if(attr.VariantType!=Variant.Type.PackedVector2Array)continue;
                var uv=attr.AsVector2Array();
                if(uv.Length!=p.Length || p.Length<3)continue;
                for(int i=0;i<p.Length;i++){
                    var d=new Vector2(p[i].X,p[i].Z)-home.Door;
                    if(uv[i].DistanceTo(new(d.Dot(across),d.Dot(inward)))>.046f)
                        throw new InvalidOperationException($"KAV2 tile course does not match jamb in actual house {home.Key}");
                }
                floors++;break;
            }
        }
        if(floors!=home.Floors)throw new InvalidOperationException($"KAV2 actual charted tile slabs {floors}/{home.Floors} at home {home.Key}");
    }

    // Exercise actual SurfaceTool arrays; reading material names or counting
    // meshes cannot catch a write to the wrong UV component or missing grade.
    private static void KAV2CheckFinishChannels()
    {
        static ArrayMesh Make(float? grade, float runoff) {
            var s=new Sculpt{MasonryBaseY=grade,Runoff=runoff,Flex=_=>.125f};
            s.Tri(new(0,-3,0),new(0,-2,0),new(1,-3,0),Colors.White);
            return s.Finish();
        }
        foreach(var (grade,runoff) in new (float?,float)[]{(-3f,-.82f),(-3f,.9f),(null,0f)}){
            using var mesh=Make(grade,runoff);
            using var arrays=mesh.SurfaceGetArrays(0);
            var uv2=arrays[(int)Godot.Mesh.ArrayType.TexUV2].AsVector2Array();
            if(uv2.Length!=3 || uv2.Any(p=>Mathf.Abs(p.X-.125f)>.001f || Mathf.Abs(p.Y-runoff)>.001f))
                throw new InvalidOperationException("KAV2: UV2 wind/runoff channels did not survive mesh upload");
            if(grade.HasValue){
                var uv=arrays[(int)Godot.Mesh.ArrayType.TexUV].AsVector2Array();
                if(uv.Length!=3 || uv.Any(p=>Mathf.Abs(p.X-1)>.001f)
                    || Mathf.Abs(uv.Max(p=>p.Y)-1f)>.001f || Mathf.Abs(uv.Min(p=>p.Y))>.001f)
                    throw new InvalidOperationException("KAV2: wall height must be relative to parcel grade");
            }
        }
        GD.Print("KAV2_MATERIAL mesh_channels=3 ground_height=ok wind_uv=ok");
    }
}
