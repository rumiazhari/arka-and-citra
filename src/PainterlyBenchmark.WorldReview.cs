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
