using System.Linq;
using Godot;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private int worldShot=-1;
    private bool interiorReview;
    private (string name,Vector3 point,float yaw,float pitch) InteriorStop(
        string name,string id,int level,float x,float depth,float yaw,float pitch)
    {
        var lot=lots.First(l=>l.Id==id);
        var facing=lot.Root.GlobalBasis.Z;
        return (name,lot.Point(x,level*Rise+.02f,-depth),yaw+Mathf.Atan2(facing.X,facing.Z),pitch);
    }
    private void WorldReview()
    {
        var bath=bays.First(b=>b.Wet && b.Owner.Id=="Serambi");
        var bed=bays.First(b=>!b.Wet);
        (string name, Vector3 point,float yaw,float pitch)[] stopsAt={
            ("lane",new(-4.48f,.02f,.35f),-1.56f,0),
            ("home",new(-3.3f,.02f,-4.4f),.24f,-.19f),
            ("wash",bath.Floor.ToGlobal(new(.55f,.04f,bath.Depth-.34f)),-.58f,-.86f),
            ("bed",bed.Floor.ToGlobal(new(.56f,.02f,bed.Depth-.33f)),-.4f,-.32f),
            ("warung",lots[1].Point(2.32f,.02f,-.85f),-.75f,-.22f),
            ("bend",new(-15,.02f,12.48f),-1.66f,-.09f),
            ("utility",lots[0].Point(3.08f,6.02f,-4.62f),-.48f,-.38f),
            ("roof",lots[0].Point(3.2f,6.02f,-4.55f),-2.548f,.61f)
        };
        if(interiorReview){
            viewSize=7.4f;
            stopsAt=[
                ("wash",bath.Floor.ToGlobal(new(.55f,.04f,bath.Depth-.34f)),-.58f,-.86f),
                InteriorStop("tamu","Kulsum",0,2.08f,1.22f,-1.04f,-.23f),
                InteriorStop("kerja","Jahit",0,2.28f,1.22f,-1.24f,-.22f),
                InteriorStop("dapur","Melati",0,2.29f,2.28f,1.54f,-.44f),
                InteriorStop("keluarga","Kebun",0,2.09f,3.49f,-.28f,-.24f),
                InteriorStop("bed","Kulsum",1,3.77f,4.54f,-.47f,-.39f),
                InteriorStop("bunks","Kenanga",2,3.34f,4.29f,-.55f,-.21f),
                InteriorStop("kos","Kost",1,2.01f,3.22f,-2.08f,-.22f),
                InteriorStop("landing","Pojok",1,1.92f,6.08f,-3.03f,-.21f),
                InteriorStop("cuci","Kulsum",2,4.49f,3.38f,-1.96f,-.52f)
            ];
        }
        else if(OS.GetCmdlineUserArgs().Contains("--exteriors")){
            // The last two views survey the roofscape and the district beyond the gate.
            stopsAt=[
                ("jamb",new(-5.83f,.02f,.74f),-.82f,.2f),
                ("awning",new(.24f,.02f,1.73f),-.46f,.27f),
                ("court",new(4.92f,.02f,-10.18f),2.35f,.26f),
                ("parapet",lots[0].Point(2.14f,6.02f,-3.94f),-2.45f,-.16f),
                ("eaves",new(6.3f,6.05f,2.2f),.6f,-.45f),
                ("strip",new(31,.02f,13.25f),-1.02f,.26f)
            ];
        }
        bool ecology=OS.GetCmdlineUserArgs().Contains("--ecology");
        if(ecology){
            viewSize=13;
            stopsAt=[
                ("garden",new(6.05f,.02f,-8.7f),.2f,-.18f),
                ("lane",new(-4.48f,.02f,.35f),-1.56f,-.12f),
                ("bend",new(-15,.02f,12.48f),-.62f,-.13f),
                ("bank",new(25.67f,.02f,-4.25f),-.04f,-.24f)
            ];
            if(OS.GetCmdlineUserArgs().Contains("--edge"))
                stopsAt=[("outfall",new(81,.02f,.47f),-.55f,-.5f)];
        }
        bool art=!ecology && OS.GetCmdlineUserArgs().Contains("--art-review");
        if(art){
            stopsAt=[
                ("gang",new(-4.48f,.02f,.35f),-1.56f,.08f),
                ("fascia",new(.24f,.02f,1.73f),-.46f,.2f),
                ("toko",lots[1].Point(2.32f,.02f,-.85f),-.75f,-.22f),
                InteriorStop("dapur","Melati",0,2.29f,2.28f,1.54f,-.44f),
                InteriorStop("tamu","Kulsum",0,2.08f,1.22f,-1.04f,-.23f),
                InteriorStop("bunks","Kenanga",2,3.34f,4.29f,-.55f,-.21f),
                ("wash",bath.Floor.ToGlobal(new(.55f,.04f,bath.Depth-.34f)),-.58f,-.86f),
                ("aerial",new(6.3f,6.05f,2.2f),.6f,-.45f),
                ("sunrise",new(-4.48f,.02f,.35f),-1.56f,.08f),
                ("sunset",new(-4.48f,.02f,.35f),-1.56f,.08f),
                ("night",new(-4.48f,.02f,.35f),-1.56f,.08f),
                ("night-shop",lots[1].Point(2.32f,.02f,-.85f),-.75f,-.22f)
            ];
        }
        bool sanitationReview=OS.GetCmdlineUserArgs().Contains("--sanitation-review");
        if(sanitationReview){
            viewSize=5.6f;
            int[] days=OS.GetCmdlineUserArgs().Contains("--single-day")?[elapsedDays]:OS.GetCmdlineUserArgs().Contains("--pilot")?[90]:[0,7,30,90,365];
            stopsAt=days.SelectMany(day=>new[]{false,true}.Select(wet=>
                ($"d{day:D3}-{(wet?"rain":"dry")}",new Vector3(-8.53f,.02f,1.06f),-.34f,-.79f))).ToArray();
            if(frames==0&&worldShot%2==0){
                bool wet=worldShot%4==2;
                sanitation=Scenario(days[worldShot/4],wet);
                RefreshSurface();
                Rain(wet?1:0);
                var c=sanitation.Cells[2];
                GD.Print($"STATE {stopsAt[worldShot/2].name} kg={c.Mass:F3} block={c.Block:F3} flood_m={c.Flood:F3}");
            }

        }
        var options=OS.GetCmdlineUserArgs();
        bool jakarta=!sanitationReview && options.Contains("--jakarta-review");
        if(jakarta){
            stopsAt=[
                ("passage",new(5.69f,.02f,-1.65f),.21f,.05f),
                ("kost",new(-12.62f,.02f,2.03f),-2.97f,.14f),
                ("gang",new(-4.48f,.02f,.35f),-1.56f,.08f),
                ("warung",lots[1].Point(2.32f,.02f,-.85f),-.75f,-.22f),
                InteriorStop("home","Kulsum",0,2.08f,1.22f,-1.04f,-.23f),
                ("roofs",new(6.3f,6.05f,2.2f),.6f,-.45f),
                ("wires",new(5.48f,.02f,2.55f),-2.92f,.53f)
            ];
            var view=options.FirstOrDefault(a=>a.StartsWith("--view="))?[7..];
            if(view=="vacant")stopsAt=[("vacant",new(-9.21f,.02f,.09f),3.135f,-.14f)];
            if(view=="tank")stopsAt=[InteriorStop("tank","Kulsum",2,1.88f,3.33f,-.59f,-.38f)];
            if(view!=null)stopsAt=stopsAt.Where(item=>item.name==view).ToArray();
            if(stopsAt.Length==0){EndWorldRun(1);return;}
        }
        bool river=options.Contains("--river-review");
        if(river){
            stopsAt=[
                ("bend",new(4,Low+.02f,76.1f),-2.08f,-.17f),
                ("ridge",new(-5,.02f,40),3.14f,-.34f),
                ("crossing",new(13,Low+.06f,85),1.63f,-.13f),
                ("stairs",new(8,Mid+.02f,59.45f),3.14f,-.44f),
                ("terrace",new(20,Mid+.02f,58.25f),1.48f,-.085f),
                ("landing",new(-26,-1.38f,44),.04f,.16f),
                ("switchback",new(52.72f,-1.38f,44),1.53f,-.18f),
                ("threshold",District.Plots[20+32].Door+new Vector3(0,-.46f,2.5f),0,-.18f),
                ("service",new(-31,Low+.02f,76),3.14f,-.1f),
                ("skyline",new(-12,Low+.02f,97),-.51f,.015f)
            ];
            if(options.Contains("--packed-review"))
                stopsAt=[
                    ("packed-mid",new(-16,Mid+.02f,47.5f),-1.57f,-.13f),
                    ("packed-bank",new(-20,Low+.02f,64.5f),1.57f,-.13f),
                    ("packed-stair",new(-26,-1.38f,44),.04f,.16f),
                    ("packed-overview",new(4,Low+.02f,76.1f),-2.08f,-.17f)
                ];
            if(options.Contains("--informal-review"))
                stopsAt=[
                    ("packed-mid",new(-16,Mid+.02f,47.5f),-1.57f,-.13f),
                    ("packed-bank",new(-20,Low+.02f,64.5f),1.57f,-.13f),
                    ("packed-stair",new(-26,-1.38f,44),.04f,.16f),
                    ("packed-overview",new(4,Low+.02f,76.1f),-2.08f,-.17f),
                    ("kali-bridge",new(13,Low+.12f,85),1.25f,-.12f),
                    ("kali-west",new(-31,Low+.12f,84),-1.14f,-.12f),
                    ("kali-water",new(-26,District.WaterY-.48f,(District.Bank(-26)+District.Bank(-26,2))/2),-1.57f,.04f),
                    ("kali-upper",new(13,Low+.02f,98.5f),0,-.08f)
                ];
            if(options.Contains("--organic-review")){
                var market=organicYards.First(v=>v.use=="stall"&&v.y==Low&&v.area.Position.Y<80);
                var waste=organicYards.First(v=>v.use=="heap"&&v.y==Mid);
                (string name,Vector3 point,float yaw,float pitch) View(string name,Rect2 r,float y){
                    var c=r.GetCenter();
                    return (name,new Vector3(c.X,y+.02f,r.End.Y+.82f),0,-.16f);
                }
                stopsAt=[
                    ("packed-mid",new(-16,Mid+.02f,47.5f),-1.57f,-.13f),
                    ("packed-bank",new(-20,Low+.02f,64.5f),1.57f,-.13f),
                    ("packed-stair",new(-26,-1.38f,44),.04f,.16f),
                    ("packed-overview",new(4,Low+.02f,76.1f),-2.08f,-.17f),
                    ("kali-bridge",new(13,Low+.12f,85),1.25f,-.12f),
                    ("kali-west",new(-31,Low+.12f,84),-1.14f,-.12f),
                    ("kali-water",new(-26,District.WaterY-.48f,(District.Bank(-26)+District.Bank(-26,2))/2),-1.57f,.04f),
                    ("kali-upper",new(13,Low+.02f,98.5f),0,-.08f),
                    View("market",market.area,market.y),
                    View("waste",waste.area,waste.y),
                    ("roof-up",new(6.5f,.02f,38.8f),3.14f,.65f),
                    ("wet-lane",new(-12,Low+.02f,64.6f),1.57f,-.38f)
                ];
            }
            if(options.Contains("--dense-review"))
                stopsAt=[
                    ("ridge-west",new(-47,.02f,39.5f),0,-.12f),
                    ("ridge-east",new(46,.02f,39.5f),0,-.12f),
                    ("mid-west",new(-50,Mid+.02f,58.9f),0,-.12f),
                    ("mid-east",new(47,Mid+.02f,58.8f),0,-.12f),
                    ("bank-east",new(46,Low+.02f,75.6f),0,-.12f),
                    ("bank-west",new(-50,Low+.02f,75.6f),0,-.12f),
                    ("dense-river",new(13,Low+.02f,85),0,-.10f),
                    ("dense-stair",new(31,Mid+.02f,59.45f),3.14f,-.22f)
                ];
            if(options.Contains("--river-interiors"))
                stopsAt=RiverCatalogue.Modules.Where(p=>p.Enterable).Select(p=>{
                    var l=riverLots.Single(l=>l.Id==p.Id);
                    return ($"rb-{p.Number:D2}",l.Point(p.Entry,.02f,-.95f),-.38f,-.21f);
                }).ToArray();
            bool batch2=options.Contains("--interior-batch2");
            bool shoreCohort=options.Contains("--shore-cohort-a");
            bool shoreCohortB=options.Contains("--shore-cohort-b");
            bool shoreFinal=options.Contains("--shore-final");
            if(options.Contains("--interior-pilot")||batch2||shoreCohort||shoreCohortB||shoreFinal){
                (string name,Vector3 point,float yaw,float pitch) Aim(string name,Vector3 feet,Vector3 target){
                    Vector3 sight=target-(feet+Vector3.Up*1.5624f);
                    return (name,feet,Mathf.Atan2(-sight.X,-sight.Z),
                        Mathf.Atan2(sight.Y,new Vector2(sight.X,sight.Z).Length()));
                }
                var poses=RiverCatalogue.Modules.Where(p=>p.Enterable&&(p.Number is 6 or 9 or 25)).Select(p=>{
                    var l=riverLots.Single(l=>l.Id==p.Id);
                    return Aim($"pilot-rb-{p.Number:D2}",l.Point(p.Entry,.035f,-1.10f),
                        l.Point(p.W*.55f,1.13f,-2.65f));
                }).ToList();
                var upper=riverLots.Single(l=>l.Id==RiverCatalogue.Modules.Single(p=>p.Number==9).Id);
                poses.Add(Aim("pilot-rb-09-upper",upper.Point(.73f,3.035f,-5.97f),
                    upper.Point(2.68f,4.10f,-5.30f)));
                var mck=riverLots.Single(l=>l.Id==RiverCatalogue.Modules.Single(p=>p.Number==25).Id);
                poses.Add(Aim("pilot-rb-25-wash",mck.Point(1.82f,.035f,-1.74f),
                    mck.Point(.46f,.95f,-2.00f)));
                if(shorePilot is { } home){
                    poses.Add(Aim("pilot-kali-1-20-land",home.Plan.ToGlobal(home.Lane)+Vector3.Up*.02f,
                        home.Plan.ToGlobal(home.Entry)+Vector3.Up*1.30f));
                    poses.Add(Aim("pilot-kali-1-20-bed",home.Plan.ToGlobal(home.Entry)+Vector3.Up*.02f,
                        home.Plan.ToGlobal(home.Bedside)+Vector3.Up*.45f));
                    poses.Add(Aim("pilot-kali-1-20-table",home.Plan.ToGlobal(home.Entry)+Vector3.Up*.02f,
                        home.Plan.ToGlobal(home.TableSide)+Vector3.Up*.67f));
                }
                if(batch2){
                    poses.Clear();
                    foreach(var p in RiverCatalogue.Modules.Where(p=>p.Enterable&&(p.Number is 2 or 10 or 12 or 13))){
                        var l=riverLots.Single(l=>l.Id==p.Id);
                        poses.Add(Aim($"pilot-rb-{p.Number:D2}",l.Point(p.Entry,.035f,-1.00f),
                            l.Point(p.W*.53f,1.14f,-2.75f)));
                    }
                    foreach(var id in new[]{"Kali-1-19","Kali-2-37"})
                        if(ShoreInteriorRoutes.TryGetValue(id,out var compact)){
                            poses.Add(Aim("pilot-"+id.ToLowerInvariant(),compact.Plan.ToGlobal(compact.Entry)+Vector3.Up*.02f,
                                compact.Plan.ToGlobal((compact.Bedside+compact.TableSide)*.5f)+Vector3.Up*.53f));
                        }
                    if(denseHomePilot is {} dense)poses.Add(Aim("pilot-di-19",
                        dense.Plan.ToGlobal(dense.Entry)+Vector3.Up*.02f,
                        dense.Plan.ToGlobal((dense.Bedside+dense.TableSide)*.5f)+Vector3.Up*.55f));
                }

                if(shoreCohort||shoreCohortB){
                    poses.Clear();
                    foreach(var id in shoreCohortB?new[]{"Kali-1-16","Kali-1-24","Kali-2-33"}:new[]{"Kali-1-02","Kali-2-31","Kali-2-38"})
                        if(ShoreInteriorRoutes.TryGetValue(id,out var room)){
                            Vector3 World(Vector3 local)=>room.Plan.ToGlobal(local);
                            var zone=World((room.Bedside+room.TableSide)*.5f)+Vector3.Up*.54f;
                            poses.Add(Aim((shoreCohortB?"pilot-b-":"pilot-a-")+id.ToLowerInvariant(),World(room.Entry)+Vector3.Up*.02f,zone));
                        }
                }

                if(shoreFinal){
                    poses.Clear();
                    foreach(var id in new[]{"Kali-1-08","Kali-2-43"})
                        if(ShoreInteriorRoutes.TryGetValue(id,out var finalHome)){
                            Vector3 Wp(Vector3 local)=>finalHome.Plan.ToGlobal(local);
                            string name="pilot-final-"+id.ToLowerInvariant();
                            poses.Add(id=="Kali-2-43"
                                ?Aim(name+"-land",Wp(finalHome.Lane)+Vector3.Up*.02f,Wp(finalHome.Entry)+Vector3.Up*1.25f)
                                :Aim(name,Wp(finalHome.Entry)+Vector3.Up*.02f,
                                    Wp((finalHome.Bedside+finalHome.TableSide)*.5f)+Vector3.Up*.53f));
                        }
                    var bamboo=denseHomeInteriors.FirstOrDefault(d=>d.Id=="DI-21");
                    if(bamboo is not null&&bamboo.KitchenRoute.Length>=5)
                        poses.Add(Aim("pilot-final-di-21-kitchen",
                            bamboo.Plan.ToGlobal(bamboo.KitchenRoute[2])+Vector3.Up*.02f,
                            bamboo.Plan.ToGlobal(bamboo.KitchenRoute[4])+Vector3.Up*.85f));
                }
                stopsAt=poses.ToArray();
            }
            if(options.Contains("--anc-review")){
                var rooms=denseHomeInteriors.Where(h=>h.Id is "DI-05" or "DI-13" or "DI-29" or "DI-08" or "DI-20")
                    .Select(h=>("pilot-"+h.Id,h.Plan.ToGlobal(h.Entry),0f,-.48f));
                stopsAt=stopsAt.Where(v=>v.name is "ridge" or "stairs" or "terrace" or "bend" or "service")
                    .Concat(rooms).Append(("place-far-wash",new Vector3(-15.2f,Low+.02f,96.25f),2.15f,-.14f)).ToArray();
            }
            if(options.Contains("--anc-motion"))
                stopsAt=[("moving-crossing",new(13,Low+.02f,77),Mathf.Pi,-.09f)];
            if(options.Contains("--place-variation"))
                stopsAt=[
                    ("place-uphill",new(8.0f,Mid+.02f,58.55f),3.10f,-.11f),
                    ("place-bridge",new(13,Low+.02f,76.92f),3.14f,.025f),
                    ("place-far-wash",new(-15.2f,Low+.02f,96.25f),2.15f,-.14f)
                ];
            var view=options.FirstOrDefault(a=>a.StartsWith("--view="))?[7..];
            if(view!=null)stopsAt=stopsAt.Where(item=>item.name==view).ToArray();
            if(stopsAt.Length==0){EndWorldRun(1);return;}
        }
        var pose=stopsAt[worldShot/2];
        if(river)viewSize=pose.name switch{"kali-bridge" or "kali-west" or "kali-upper" or "kali-water"=>33,"market" or "waste"=>10,"wet-lane"=>16,"roof-up"=>14,"packed-overview"=>48,"packed-mid" or "packed-bank"=>24,"dense-river"=>52,"ridge-west" or "ridge-east" or "mid-west" or "mid-east" or "bank-west" or "bank-east"=>23,"bend"=>40,"skyline"=>32,"crossing" or "service"=>21,"ridge"=>27,_=>13};
        if(pose.name.StartsWith("place-"))viewSize=pose.name=="place-uphill"?21f:pose.name=="place-bridge"?23f:17f;
        if(pose.name.StartsWith("pilot-"))viewSize=pose.name.EndsWith("-land")?10f:6.8f;
        if(jakarta)viewSize=pose.name switch{"roofs"=>30,"home" or "warung"=>8,_=>13};
        if(++frames==1){
            if(art){
                viewSize=pose.name=="aerial"?29f:worldShot/2 is >=2 and <=6 or 11?7.5f:14f;
                if(worldShot is 16 or 18 or 20)Monsoon(["--sun="+pose.name,"--still"]);
            }
            walker.Position=pose.point;
            SetFirstPerson(worldShot%2==1);
            lookYaw=pose.yaw;
            lookPitch=pose.pitch;
            FrameWalk();
            Adapt(0,true);
        }
        if(pose.name=="moving-crossing"){
            // Deterministic tracking shot, 30 warmup frames + 720 intervals.
            // Keep the character on the actual centre line in both cameras.
            walker.Position=pose.point+Vector3.Back*(Mathf.Clamp(frames-30,0,720)/40f);
            FrameWalk();
            Adapt((float)GetProcessDeltaTime());
            if(frames==30)sampleStart=Time.GetTicksUsec();
            if(frames<750)return;
            GD.Print($"ANC_TRACK eye={firstPerson} ms={(Time.GetTicksUsec()-sampleStart)/720000.0:F2} output={GetViewport().GetTexture().GetSize()}");
        }
        if(ecology && !sanitationReview && !jakarta){
            bool benchmark=OS.GetCmdlineUserArgs().Contains("--benchmark");
            int sampleBegin=benchmark?30:2;
            int sampleEnd=benchmark?150:RenderingServer.GetCurrentRenderingMethod()=="forward_plus"?12:6;
            if(frames==sampleBegin)sampleStart=Time.GetTicksUsec();
            if(frames<sampleEnd)return;
            GD.Print($"ECO_MS {pose.name} eye={firstPerson} {(Time.GetTicksUsec()-sampleStart)/((sampleEnd-sampleBegin)*1000.0):F2} draws={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}");
        }
        if(frames<(RenderingServer.GetCurrentRenderingMethod()=="forward_plus"?12:3))return;
        if(pose.name!="moving-crossing" && (river || sanitationReview || (jakarta && options.Contains("--benchmark")))){
            bool longSample=options.Contains("--benchmark");
            int start=longSample?30:RenderingServer.GetCurrentRenderingMethod()=="forward_plus"?12:3;
            if(frames==start)sampleStart=Time.GetTicksUsec();
            int intervals=longSample?120:4;
            if(frames<start+intervals)return;
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            GD.Print($"{(river?"RIVER":"SAN")} {pose.name} eye={firstPerson} ms={(Time.GetTicksUsec()-sampleStart)/(intervals*1000.0):F2} draws={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} rss_mib={process.WorkingSet64/1048576.0:F1}");
        }
        using var frame=GetViewport().GetTexture().GetImage();
        var mode=firstPerson?"eye":"iso";
        string file=$"world-{pose.name}-{mode}.jpg";
        if(art||jakarta)GD.Print($"ART {file} objects={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame)} draws={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} primitives={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}");
        if(frame.SaveJpg(ReviewFile(file),.96f)!=Error.Ok){EndWorldRun(1);return;}
        GD.Print($"WORLD_CAPTURE {file}");
        frames=0;
        if(++worldShot==stopsAt.Length*2)EndWorldRun();
    }
}
