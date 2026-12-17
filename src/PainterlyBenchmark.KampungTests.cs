using System.Linq;
using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private readonly System.Collections.Generic.List<Vector2[]> exteriorBlocks=new();
    // Sample a compact car with clearance allowance. No dependence on the pedestrian navmesh.
    private void CheckCarriageway()
    {
        var boundary=roadSurvey.Select(r=>r[0]).Append(roadSurvey[^1][1])
            .Concat(roadSurvey.AsEnumerable().Reverse().Select(r=>r[2])).Append(roadSurvey[0][3]).ToArray();
        float Centre(float x){
            var i=1;
            while(carriageway[i].X<x)i++;
            var a=carriageway[i-1];var b=carriageway[i];
            float z=Mathf.Lerp(a.Z,b.Z,(x-a.X)/(b.X-a.X));
            // Cross to the opposite kerb to clear Hendra's minibus.
            return z-.84f+1.58f*(Mathf.SmoothStep(-10.4f,-3.6f,x)-Mathf.SmoothStep(1,15,x));
        }
        Vector2[] Envelope(Vector2 p,Vector2 axis,Vector2 size){
            var width=axis.Orthogonal()*size.Y;
            var length=axis*size.X;
            return [p-length-width,p+length-width,p+length+width,p-length+width];
        }
        Vector2 Plan(Vector3 p)=>new(p.X,p.Z);
        var obstacles=parked.Select(v=>Envelope(Plan(v.body.GlobalPosition),Plan(v.body.GlobalBasis.X),v.radius)).ToArray();
        int clear=0;
        for(int i=0;i<=710;i++){
            float x=-71+i*.2f;
            var axis=new Vector2(3.2f,Centre(x+1.6f)-Centre(x-1.6f)).Normalized();
            var car=Envelope(new(x,Centre(x)),axis,new(2.02f,.93f));
            if(Geometry2D.ClipPolygons(car,boundary).Count==0 &&
                obstacles.All(o=>Geometry2D.IntersectPolygons(car,o).Count==0))clear++;
            else GD.Print($"Jalan obstruction at {x}");
        }
        Expect(clear==711 && obstacles.Length==4,$"compact vehicle envelopes {clear}/711");
    }

    // Let the scene release its native nodes before the Windows .NET host unloads.
    // Keep the continuation independent of the benchmark and its resource caches.
    private void EndWorldRun(int status=0)
    {
        var tree=GetTree();
        QueueFree();
        DrainWorld(tree,status);
    }

    private static async void DrainWorld(SceneTree tree,int status)
    {
        await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        System.GC.Collect();
        System.GC.WaitForPendingFinalizers();
        await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        tree.Quit(status);
    }

    private void CheckJoinery()
    {
        var batch=new Joinery();
        batch.Plank(0,0,0,2,3,.15f);
        batch.Beam(new(4,0,0),new(4,1,0),.2f);
        using var mesh=batch.Shape.Finish();
        using var arrays=mesh.SurfaceGetArrays(0);
        var vertices=arrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
        var normals=arrays[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array();
        bool flat=true, curved=false;
        for(int i=0;i<vertices.Length;i+=3){
            var face=(vertices[i+2]-vertices[i]).Cross(vertices[i+1]-vertices[i]).Normalized();
            for(int j=i;j<i+3;j++){
                float dot=face.Dot(normals[j]);
                if(i<36 || Abs(face.Y)>.99f)flat &= dot>.999f;
                else curved |= dot is >.5f and <.99f;
            }
        }
        Expect(flat && curved,"hard plank and end faces with smooth beam sides");
    }

    private static bool HasSeparatingEdge(Vector2[] a,Vector2[] b)
    {
        for(int i=0;i<a.Length;i++){
            var axis=(a[(i+1)%a.Length]-a[i]).Orthogonal().Normalized();
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            foreach(var point in a) low=Min(low,axis.Dot(point));
            foreach(var point in b) high=Max(high,axis.Dot(point));
            if(high<=low+.01f)return true;
            low=float.PositiveInfinity;high=float.NegativeInfinity;
            foreach(var point in b) low=Min(low,axis.Dot(point));
            foreach(var point in a) high=Max(high,axis.Dot(point));
            if(high<=low+.01f)return true;
        }
        return false;
    }

    private void Expect(bool pass,string label){
        if(!pass)failures++;
        GD.Print($"P03 {(pass?"PASS":"FAIL")} {label}");
    }
    // Separating axes of the two oriented foundations, allowing party walls.
    private static bool Separated(Lot a,Lot b)
    {
        var offset=b.Point(b.W/2,0,-b.D/2)-a.Point(a.W/2,0,-a.D/2);
        bool Gap(Vector3 axis,float size){
            float projected=Abs(b.Root.Basis.X.Dot(axis))*b.W+Abs(b.Root.Basis.Z.Dot(axis))*b.D;
            return Abs(offset.Dot(axis))*2+.002f>=size+projected;
        }
        return Gap(a.Root.Basis.X,a.W)||Gap(a.Root.Basis.Z,a.D);
    }

    private Vector3 CheckWalk()
    {
        var home=lots[0];
        if(ticks==6){
            CheckFirstPerson();
            CheckInteriors();
            RiverCatalogue.Validate(lots.Select(l=>l.Id));
            Expect(lots.Count==32,"32 original surveyed IDs retained beside 28 installed modules / 250 planning spaces");
            var shutter=shutters.First();
            ShiftShutter(shutter);
            Expect(shutter.Position.X>0,"jalousie runner moves");
            ShiftShutter(shutter);
            var saved=walker.Position;
            var bath=bays.First(b=>b.Wet);
            walker.Position=bath.Screen.ToGlobal(bath.Shut+Vector3.Back*.69f);
            Cutaway(walker.Position,true);
            SlideDoor();
            Expect(bath.Leaf.Position.IsEqualApprox(bath.Shut),"close WC screen outside threshold");
            SlideDoor();
            Expect(bath.Leaf.Position.IsEqualApprox(bath.Open),"reopen WC screen");
            walker.Position=saved;
            FrameWalk();
            // DressBay increments placedKits only for standard domestic suites.
            // The authored RB25 fixtures and both door sweeps are checked by the pilot suite.
            int standardWetBays=bays.Count(b=>b.Wet && !mckRoutes.Any(m=>m.lot.Id==b.Owner.Id));
            Expect(placedKits==2*standardWetBays && placedKits>0,"standard wet fixtures clear door reservations");
            Expect(bays.Count>20 && bays.Any(b=>b.Wet) && bays.All(b=>b.Open.X-b.Shut.X>.8f),"privacy doors and service bays");
            int reached=0,goals=0;
            int overlaps=0;
            for(int i=0;i<lots.Count;i++)for(int j=0;j<i;j++){
                var a=lots[i]; var b=lots[j];
                if(Separated(a,b)||Separated(b,a))continue;
                GD.Print($"Overlap {a.Id} and {b.Id}");
                overlaps++;
            }
            Expect(overlaps==0,"separate building footprints");
            CheckJoinery();
            CheckCarriageway();
            CheckEnvelope();
            CheckPassages();
            CheckPaving();
            CheckAge();
            CheckAdaptation();
            CheckCatchment();
            CheckRiverSurvey();
            CheckRiverRoutes();
            CheckSettlementFormRoutes();
            CheckGroundRealism();
            CheckDenseDistrict();
            CheckInformalBank();
            CheckOrganicYards();
            CheckRiver();
            CheckGardens();
            CheckOutfall();
            CheckSanitation();
            CheckCoupledEnvironment();
            CheckUrbanDrainClearance();
            CheckStock();
            var painted=materials.Values.Where(m=>m.Shader==shader).ToList();
            Expect(painted.Count>0 && painted.All(m=>{
                int id=m.GetShaderParameter("surface_id").AsInt32();
                return m.GetShaderParameter("mobile_budget").AsBool()==mobileBudget &&
                    id>=0 && id<=(int)FinishKind.Iron && (id==0 ||
                    m.GetShaderParameter("stock").AsGodotObject() is Texture2D t &&
                    t.ResourcePath==$"res://assets/surfaces/{(FinishKind)id}.webp");
            }),$"packed surface bindings and budget {painted.Count}");
            Expect(!mobileBudget || (tier<=Tier.Medium && !Atmosphere.SsilEnabled &&
                !Atmosphere.SsaoEnabled && !Atmosphere.SsrEnabled && !Atmosphere.VolumetricFogEnabled),
                "mobile omits desktop effects");
            var options=OS.GetCmdlineUserArgs();
            Monsoon(["--sun=night","--still"]);
            float nightFill=Atmosphere.AmbientLightEnergy;
            Expect(Sun.LightEnergy==0 && Sun.GlobalBasis.Z.Y<0 && nightFill>0,"night sky without direct sun");
            Monsoon(["--sun=day","--still"]);
            Expect(Sun.LightEnergy>0 && Atmosphere.AmbientLightEnergy>nightFill,"daylight return");
            Monsoon(options);
            float intrusion=0;
            var plots=lots.Select(l=>l.Plot).Concat(exteriorBlocks).ToArray();
            foreach(var road in roadSurvey)foreach(var plot in plots)
                foreach(var polygon in Geometry2D.IntersectPolygons(road,plot)){
                    float twice=0;
                    for(int k=0;k<polygon.Length;k++)twice+=polygon[k].Cross(polygon[(k+1)%polygon.Length]);
                    intrusion+=Abs(twice)/2;
                }
            Expect(roadSurvey.Count==9 && intrusion<.001f,$"asphalt overlap across {plots.Length} polygons {intrusion:F4} m2");
            Expect(poleBases.All(p=>roadSurvey.All(r=>!Geometry2D.IsPointInPolygon(p,r) &&
                Enumerable.Range(0,4).All(i=>Geometry2D.GetClosestPointToSegment(p,r[i],r[(i+1)%4]).DistanceTo(p)>.14f))),
                "utility stems clear carriageway");
            Expect(!Atmosphere.GlowEnabled,"bloom disabled");
            Expect(Atmosphere.Sky?.SkyMaterial==skyPaint && Sun.GlobalBasis.Z.IsNormalized(),"sky with authoritative directional light");
            Expect(movingMaterials.Count>0 && movingMaterials.Count<materials.Count,"wind updates limited to flexible batches");
            Expect(looseItems.Count==3 && looseItems.All(b=>b.CanSleep && b.GlobalPosition.Y>0),"loose containers above floor");
            Expect(lots.All(l=>l.Levels.Select((level,i)=>
                MasonryOrigin(l,level.walls).IsEqualApprox(MasonryOrigin(l,level.near)) &&
                (MasonryOrigin(l,level.walls)-MasonryOrigin(l,l.Levels[0].walls)-Vector3.Up*(Rise*i)).Length()<.0001f
            ).All(ok=>ok)),"continuous facade coordinates across cutaway halves and storeys");
            Expect(lots.All(l=>l.Root.GetChildren().OfType<MeshInstance3D>().Any(m=>
                m.CastShadow==GeometryInstance3D.ShadowCastingSetting.ShadowsOnly && m.Visible)),
                "cutaway keeps structural shadow casters");
            Expect(lots.All(l=>{
                var side=RenderPad((l.W+1.34f)/2,-l.D/2,l.W-1.34f,l.D,l.W,l.D);
                var entry=RenderPad(.67f,-Start/2,1.34f,Start,l.W,l.D);
                return side.x+side.width/2<l.W && side.depth<l.D &&
                    Abs(side.x-side.width/2-1.34f)<.0001f &&
                    Abs(entry.x+entry.width/2-1.34f)<.0001f &&
                    Abs(entry.z-entry.depth/2+Start)<.0001f;
            }),"inset upper pads preserve stair opening and shared seam");
            int conflicts=0;
            for(int i=0;i<exteriorBlocks.Count;i++)for(int j=0;j<i;j++){
                var a=exteriorBlocks[i]; var b=exteriorBlocks[j];
                if(HasSeparatingEdge(a,b)||HasSeparatingEdge(b,a))continue;
                GD.Print($"Exterior overlap {i} and {j}");
                conflicts++;
            }
            Expect(exteriorBlocks.Count>0&&conflicts==0,$"separate exterior strips {exteriorBlocks.Count}");
            Expect(cableConflicts==0,"overhead spans clear all core building envelopes");
            var map=GetWorld3D().NavigationMap;
            GD.Print("Nav polygons ",region.NavigationMesh.GetPolygonCount());
            foreach(var lot in lots){
                for(int level=0;level<lot.Floors+(lot.Terrace?1:0);level++){
                    var target=lot.Point(lot.W*.52f,level*Rise,-1.06f);
                    var path=NavigationServer3D.MapGetPath(map,walker.Position,target,true);
                    goals++;
                    if(path.Length>0&&target.DistanceTo(path[^1])<.42f)reached++;
                    else GD.Print($"Unreachable {lot.Id} {level} target={target} end={(path.Length==0?Vector3.Zero:path[^1])}");
                }
            }
            Expect(reached==goals&&goals>40,$"floor and terrace routes {reached}/{goals}");
            int bayRoutes=0;
            foreach(var b in bays){

                // For the six surveyed standard homes, the old deep corner
                // targets a fixture in narrow rooms. Check the authored use
                // stand from the same spawn, plus the separate capsule walks.
                var surveyed=RiverCatalogue.Modules.FirstOrDefault(q=>(q.StandardResidential||q.FinalResidential)&&q.Id==b.Owner.Id);
                if(surveyed is not null){
                    var lot=b.Owner;
                    var approach=lot.Point(surveyed.Entry,-surveyed.Lift,surveyed.Landing+surveyed.Run+.25f);
                    var entry=lot.Point(surveyed.Entry,0,-.58f);

                    float usableBedDepth=surveyed.Number==19?2.79f:1.12f;
                    if(!b.Wet&&surveyed.Number==22){
                        var plan=homes.Single(f=>f.Lot==lot&&f.Level==1);
                        usableBedDepth=.68f+.5f*plan.BedWidth+.36f;
                    }
                    var use=b.Wet?b.Screen.ToGlobal(b.Shut+Vector3.Forward*.62f)
                        :b.Floor.ToGlobal(new(b.Shut.X,0,usableBedDepth));
                    var segments=new System.Collections.Generic.List<Vector3>{walker.Position,approach,entry};
                    if(!b.Wet&&surveyed.Storeys>1){
                        segments.Add(lot.Point(.73f,0,-Start+.50f));
                        segments.Add(lot.Point(.73f,Rise,-Start-Run-.50f));
                        segments.Add(lot.Point(1.89f,Rise,-Start-Run-.50f));
                    }
                    segments.Add(use);
                    bool linked=true;
                    for(int i=1;i<segments.Count;i++){
                        if(PilotNav(segments[i-1],segments[i],out var leg))continue;
                        GD.Print($"Bay chain miss {b.Owner.Id} wet={b.Wet} leg={i}/{segments.Count-1} start={segments[i-1]} goal={segments[i]} end={leg.LastOrDefault()}");
                        linked=false;break;
                    }
                    if(linked)bayRoutes++;
                    continue;
                }
                var goal=b.Floor.ToGlobal(new(.53f,0,b.Depth-.37f));
                var path=NavigationServer3D.MapGetPath(map,walker.Position,goal,true);
                if(path.Length>0 && path[^1].DistanceTo(goal)<.38f)bayRoutes++;
                else GD.Print($"Bay miss {b.Owner.Id} wet={b.Wet} goal={goal} end={path.LastOrDefault()}");
            }
            Expect(bayRoutes==bays.Count,$"interior bay routes {bayRoutes}/{bays.Count}");
            Expect(residents.Count==8 && residents[0]==walker &&
                residents.All(actor=>actor.Rig.GetBoneCount()==15 && actor.Vertices>1000 &&
                    actor.Person.Id!=4 && actor.Agent.IsInsideTree()),"eight rigged opening residents");
            // The footwear soles are .043 stature units below the ankle.
            float maxGap=0;
            foreach(var actor in residents){
                var rig=actor.Rig;
                int left=rig.FindBone("LeftFoot"),right=rig.FindBone("RightFoot");
                for(int sample=0;sample<32;sample++){
                    actor.Pose(Population.Activity.Walk,sample*.033f);
                    var ankle=Min(rig.GetBoneGlobalPose(left).Origin.Y,rig.GetBoneGlobalPose(right).Origin.Y);
                    maxGap=Max(maxGap,Abs(ankle-.043f*actor.Person.Height));
                }
                actor.Pose(Population.Activity.Stand,0);
            }
            Expect(maxGap<.008f,$"stance foot near flat ground {maxGap:F4}m");
            Expect(home.Cap.Visible,"street roof intact");
            var darkPoint=home.Point(2,0,-6);
            Expect(MeterTarget(darkPoint)>.42f && MeterTarget(walker.Position)<.05f,"local exposure responds to shelter");
            float first=IntegrateStops(0,1,.5f);
            Expect(1-IntegrateStops(1,0,.5f)>first && first>0,"asymmetric adaptation");
            Expect(Abs(IntegrateStops(first,1,.5f)-IntegrateStops(0,1,1))<.0001f,"frame-rate independent exposure");
            Expect(Sun.ShadowEnabled && (Sun.LightAngularDistance>0 || tier<Tier.High),"directional shadow profile");
            foreach(int side in new[]{-1,1}){
                float z=side==1?14:8.3f;
                var ray=PhysicsRayQueryParameters3D.Create(new(side*26,1,z),new(side*29,1,z));
                Expect(GetWorld3D().DirectSpaceState.IntersectRay(ray).Count>0,"closed portal "+side);
            }
            walker.Position=home.Point(.72f,.02f,-.83f);
        }
        if(ticks is >=7 and <=9){
            CheckDoorMotion(ticks-7);
            CheckInteriorPilotDoors(ticks-7);
        }
        if(ticks==11)Expect(!home.Cap.Visible&&!home.Levels[0].near.Visible&&home.Levels[0].walls.Visible,"inside cutaway");
        if(ticks==12){SetFirstPerson(true);lookYaw=0;}
        if(ticks==151){
            Expect(firstPerson && home.Cap.Visible && home.Levels.All(s=>s.walls.Visible&&s.near.Visible)
                && camera.Position.Y>walker.Position.Y+1.2f,"first-person stair climb retains envelope");
            SetFirstPerson(false);
            Expect(camera.Projection==Camera3D.ProjectionType.Orthogonal && selfShadows.Count==0 &&
                Mathf.IsEqualApprox(camera.Near,isoNear),"return restores projection, near plane and actor visibility");
        }
        if(ticks==151)Expect(walkPhase>0 && walker.IsOnFloor(),"rig traversal and landing contact");
        if(ticks==151)Expect(Abs(walker.Position.Y-3)<.08f,$"ascend {walker.Position}");
        if(ticks==320){
            Expect(Abs(walker.Position.Y)<.08f,$"descend {walker.Position}");
            Expect(home.Root.ToLocal(walker.Position).Z<-.38f&&walker.IsOnWall(),"front wall blocks motion");
            walker.Position=home.Point(.72f,3.02f,-.83f);
        }
        if(ticks==470){
            Expect(Abs(walker.Position.Y-6)<.08f&&home.Cap.Visible,$"terrace {walker.Position}");
        }
        if(ticks>=470)return WalkThresholds(ticks-470);
        return ticks<151||ticks>=320?Vector3.Forward:Vector3.Back;
    }
}
