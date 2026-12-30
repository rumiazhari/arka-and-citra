using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Opt-in render checks. ARKA_REVIEW_DIR is also used by the district photo tools.
// The clock measures real time between frames. No readbacks during a benchmark.
public partial class PainterlyBenchmark
{
    private string[] vfxShots=[];
    private int vfxShot,vfxFrame,vfxCount,vfxWarm;
    private bool vfxBench;
    private long vfxLast;
    private double vfxCalls,vfxBytes;
    private readonly List<double> vfxMs=[];
    private Vector2 vfxOrigin,vfxAxis;
    private Transform3D vfxCart;
    private Space? vfxChair;
    private Glass vfxWindow;
    private void VfxReviewStart(string[] args)
    {
        if(args.FirstOrDefault(a=>a.StartsWith("--vfx-shot=")) is not {} arg)return;
        vfxShots=arg[11..].Split(',');
        vfxBench=args.Contains("--vfx-bench");
        if(!int.TryParse(args.FirstOrDefault(a=>a.StartsWith("--vfx-frames="))?[13..]??(vfxBench?"360":"1"),out vfxCount) || vfxCount<1 || vfxCount>10000){
            GD.PushError("--vfx-frames must be between 1 and 10000");GetTree().Quit(1);return;
        }
        vfxWarm=vfxBench?100:15;
        worldShot=0;
    }

    private void VfxReviewPlace(string shot)
    {
        if(shot=="episode"){
            if(ep==null)throw new ArgumentException("--vfx-shot=episode requires --episode1");
            return;
        }
        vfxPlayerSteps=0;
        if(shot=="jalan")VfxReleaseGlass();
        SetFirstPerson(true);
        if(vfxShot>0 && vfxShots[vfxShot-1]=="jalan")
            foreach(var mesh in selfShadows.Keys)mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
        Arrive(shot=="gang"?11:0);
        camera.Fov=64;
        guide.Visible=false;
        if(cameraHelp!=null)cameraHelp.Visible=false;
        if(shot=="cermin"){
            var h=parcels.Where(p=>p.Use==4).OrderBy(p=>p.Centre.DistanceSquaredTo(feet))
                .First(p=>FitPersil(p).Levels[0].Any(b=>b.Kind=="Pangkas"));
            LeaveHouse();feet=h.Door+h.Out*.46f;StreamKota();UseLeaf();
            if(visitPlan?.Home!=h)throw new InvalidOperationException("Wrong barber");
            RbSelesaikan(true);PgSemua();
            vfxChair=visitPlan.Levels[0].First(b=>b.Kind=="Pangkas");
            feet=vfxChair.At(.32f,-1.31f);
            walker.Position=WalkingPoint();walker.Rotation=new(0,Atan2(vfxChair.D.X,vfxChair.D.Y),0);
            KotaCamera();ShowStorey();
            GD.Print($"VFX barber={h.Key} chair={vfxChair.C} d={vfxChair.D} indoors={Indoors}");
        }else if(shot is "uap" or "logam"){
            var carts=world.FindChildren("Gerobak","Node3D",true,false).OfType<Node3D>()
                .Where(n=>n.IsVisibleInTree() && n.GetParent().Name!="World").OrderBy(n=>n.GlobalPosition.DistanceSquaredTo(walker.Position)).ToArray();
            GD.Print("VFX cart count="+carts.Length+" "+string.Join(" ",carts.Take(4).Select(n=>n.GlobalPosition.ToString())));
            vfxCart=carts.First().GlobalTransform;
        }else if(shot!="gang"){
            var axis=new Vector2(-Sin(lookYaw),-Cos(lookYaw));
            var road=nearbyStreets.Select(e=>(a:junctions[e.from].Point,b:junctions[e.to].Point))
                .OrderBy(e=>Geometry2D.GetClosestPointToSegment(feet,e.a,e.b).DistanceTo(feet)-Min(12,e.a.DistanceTo(e.b))).First();
            if(road.a.DirectionTo(road.b).Dot(axis)<0)road=(road.b,road.a);
            vfxAxis=road.a.DirectionTo(road.b);
            vfxOrigin=road.a+vfxAxis*Min(1.2f,road.a.DistanceTo(road.b)*.2f);
            feet=vfxOrigin;
            if(shot=="jalan"){
                feet+=vfxAxis*.47f-vfxAxis.Orthogonal()*.22f;
                foreach(var (mesh,cast) in selfShadows)mesh.CastShadow=cast;
            }else if(shot=="kaca"){
                vfxPaneOrigin=new(-10000,-10000);
                VfxWindows(vfxOrigin+vfxAxis*3);
                if(vfxPanes.Count==0)throw new InvalidOperationException("No market window in view");
                vfxWindow=vfxPanes[0];
                var near=vfxWindow.Center+vfxWindow.Normal*1.42f;
                feet=new(near.X,near.Z);
                walker.Rotation=new(0,Atan2(-vfxWindow.Normal.X,-vfxWindow.Normal.Z),0);
            }
            StreamKota();walker.Position=WalkingPoint();KotaCamera();
            GD.Print($"VFX market={vfxOrigin} axis={vfxAxis} end={road.b}");
        }
        guide.Visible=false;
    }

    private void VfxAim(string shot,float t)
    {
        void Frame(Vector3 from,Vector3 to,float fov){
            camera.Projection=Camera3D.ProjectionType.Perspective;camera.Position=from;
            camera.Near=.04f;camera.Fov=fov;camera.LookAt(to);
        }
        t-=.5f;
        var axis=vfxAxis;var side=axis.Orthogonal();
        Vector3 M(float forward,float across,float y)=>GroundAt(vfxOrigin+axis*forward+side*across,y);
        switch(shot){
            case "pasar":Frame(M(t,0,1.55f),M(7,0,1),66);break;
            case "air":Frame(M(1.37f+t*.60f,-.10f+t*.59f,.51f),M(3.35f,-.08f,.11f),48);break;
            case "kaca":{
                var g=vfxWindow;
                var across=g.Normal.Cross(g.Up);
                Frame(g.Center+g.Normal*1.43f+across*(.26f+t*.90f),g.Center,52);break;
            }
            case "gang":camera.Rotation=new(-.10f,lookYaw+t*.24f,0);break;
            case "jalan":{
                cekArah=vfxFrame>=vfxWarm-1 || vfxCount==1?axis:null;
                var p=walker.Position;
                Vector3 D(Vector2 d)=>new(d.X,0,d.Y);
                Frame(p-D(axis)*1.38f+D(side)*.66f+Vector3.Up*.37f,p+Vector3.Up*.27f,51);
                break;
            }
            case "uap":case "logam":{
                bool close=shot=="logam";Vector3 C(float x,float y,float z)=>vfxCart*new Vector3(x,y,z);
                Frame(C(close?.85f+t*.28f:1.12f+t*.67f,close?1.28f:1.48f,close?.79f:1.58f),
                    C(close?.34f:.17f,close?1.05f:1.26f,0),close?41:52);
                break;
            }
            case "cermin":{
                var b=vfxChair!;
                Vector3 Local(float x,float y,float z){var a=b.At(x,z);return new(a.X,visitPlan!.Base+y,a.Y);}
                Frame(Local(.38f+t*.21f,1.47f,-1.12f),Local(0,1.33f,b.L*.5f),44);
                break;
            }
            case "episode":break;
            default: throw new ArgumentException(shot);
        }
    }

    private bool VfxReviewFrame()
    {
        try{
            string shot=vfxShots[vfxShot];
            if(vfxFrame==0)VfxReviewPlace(shot);
            int n=vfxFrame-vfxWarm;
            if(n>=0){
                if(vfxBench){
                    vfxMs.Add(Stopwatch.GetElapsedTime(vfxLast).TotalMilliseconds);
                    vfxCalls+=Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
                    vfxBytes=Math.Max(vfxBytes,RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed));
                }else{
                    using var img=GetViewport().GetTexture().GetImage();
                    var file=ReviewFile(vfxCount==1?$"{shot}.png":$"{shot}-{n:0000}.jpg");
                    var error=vfxCount==1?img.SavePng(file):img.SaveJpg(file,.97f);
                    if(error!=Error.Ok)throw new InvalidOperationException(file);
                    if(vfxCount>1 && n==vfxCount/2 && img.SavePng(ReviewFile($"{shot}.png"))!=Error.Ok)
                        throw new InvalidOperationException("PNG capture failed");
                }
                if(n+1==vfxCount){
                    if(vfxBench){
                        vfxMs.Sort();
                        double median=(vfxMs[(vfxCount-1)/2]+vfxMs[vfxCount/2])*.5;
                        GD.Print(FormattableString.Invariant($"VFX BENCH {shot} n={vfxCount} median={median:F3} p95={vfxMs[(int)Ceiling(.95f*vfxCount)-1]:F3} avg={vfxMs.Average():F3} calls={vfxCalls/vfxCount:F1} vram={vfxBytes:F0}"));
                        vfxMs.Clear();vfxCalls=vfxBytes=0;
                    }
                    GD.Print($"VFX DONE {shot} on={vfxOn} frames={vfxCount} at={feet} steps={vfxPlayerSteps} mirror={vfxPlane?.Visible}");
                    vfxFrame=0;cekArah=null;
                    if(++vfxShot==vfxShots.Length)GetTree().Quit();
                    return false;
                }
            }
            vfxLast=Stopwatch.GetTimestamp();
            VfxAim(shot,vfxBench||vfxCount==1?.5f:Mathf.Clamp((n+1f)/(vfxCount-1),0,1));
            vfxFrame++;
            return true;
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);return false;}
    }
}
