using System.Linq;
using Godot;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private int worldShot=-1;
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
        var pose=stopsAt[worldShot/2];
        if(++frames==1){
            walker.Position=pose.point;
            SetFirstPerson(worldShot%2==1);
            lookYaw=pose.yaw;
            lookPitch=pose.pitch;
            FrameWalk();
            Adapt(0,true);
        }
        if(frames<(RenderingServer.GetCurrentRenderingMethod()=="forward_plus"?12:3))return;
        using var frame=GetViewport().GetTexture().GetImage();
        var mode=firstPerson?"eye":"iso";
        string file=$"world-{pose.name}-{mode}.jpg";
        if(frame.SaveJpg(ReviewFile(file),.96f)!=Error.Ok){EndWorldRun(1);return;}
        GD.Print($"WORLD_CAPTURE {file}");
        frames=0;
        if(++worldShot==stopsAt.Length*2)EndWorldRun();
    }
}
