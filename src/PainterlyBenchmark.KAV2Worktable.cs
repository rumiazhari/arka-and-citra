using Godot;
using ArkaAndCitra.Population;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private sealed record KAV2WorkPlane(YardJob Job,Vector3 Centre,float Slope);
    private KAV2ActivitySlot KAV2FitCourtWorker(KAV2Court c,Activity pose)
    {
        var q=c.Seed;float r=q.Radius;
        if(q.Kind is not (KADensityKind.Wash or KADensityKind.Repair))
            return new(c.Id,c.At(-.19f,.36f),-c.F,pose);
        const float ridge=.110f+.425f*3.5f/8;
        float targetX=q.Kind==KADensityKind.Wash?ridge:.045f;
        float tx=q.Kind==KADensityKind.Wash?-.143f:-.103f;
        float centreH=q.Kind==KADensityKind.Wash?.680f+.125f*3/8+.012f+.023f/2:.536f;
        var aim=GroundAt(c.At(targetX,tx),.066f+centreH);
        if(q.Kind==KADensityKind.Wash)aim.Y=Grade(c.At(targetX,-.308f))+.066f+centreH;
        // .29m body+clearance from the front edge of the collision envelope,
        // independent of surveyed yard scale. Stay clear of the side bucket.
        float standX=q.Kind==KADensityKind.Wash?Min(targetX,.45f-.313f/r):targetX;
        Vector2 stand=c.At(standX,-.050f)+c.F*.303f;
        return new(c.Id,stand,-c.F,pose){
            Work=new(q.Kind==KADensityKind.Wash?YardJob.Rinse:YardJob.Hub,aim,
                     q.Kind==KADensityKind.Wash?-.125f/(.425f*r):0)
        };
    }

    private KAV2ActivitySlot KAV2FitBridgeWorker(KAV2BridgeUse s)
    {
        bool truck=s.Yard==861;
        var pose=truck?Activity.Stand:Activity.Fold;
        var foot=truck?s.At(0,s.WorkZ):s.At(.155f,s.Front+.317f);
        var focus=truck?s.At(0,.136f):s.At(.337f,-.010f);
        float height=truck?1.041f:.693f+3*.008f+.053f/2;
        // Bridge props use level deck-relative local coordinates.
        return new(s.Yard,foot,-s.F,pose){Work=new(truck?YardJob.Truck:YardJob.Rinse,
             new(focus.X,Grade(s.P)+.063f+height,focus.Y),truck?0:-.008f/.049f)};
    }

    private bool KAV2CanWorkHere(KAV2ActivitySlot slot,Figure actor) =>
        slot.Work==null || (actor.Person.Age is 0 or >=13 &&
                            actor.Person.Height>=1.47f && actor.Person.Height<=1.83f);

    private float KAV2PoseStation(KAV2ActivitySlot slot,Figure actor,float seconds)
    {
        if(slot.Work is not {} w || !KAV2CanWorkHere(slot,actor)){
            actor.Pose(slot.Work!=null?Activity.Stand:slot.Pose,seconds);return 0;
        }
        var centre=actor.ToLocal(w.Centre);
        return actor.PoseYardWork(w.Job,centre,w.Slope,seconds);
    }

    private void KAV2RepairHub(KAV2Court c,Joinery slats,Joinery iron)
    {
        float r=c.Seed.Radius,xx=.045f,zz=-.103f;
        float y=Grade(c.At(xx,zz))-Grade(c.Seed.P)+.536f;
        // Crescent-shaped axle cradle mounted below the worktop; both hands
        // can reach real hardware at the front, not an invisible point in air.
        Vector3 V(float x,float h,float z)=>new(xx+x/r,y+h,zz+z/r);
        foreach(float x in new[]{-.092f,.092f}){
            slats.Beam(V(x,-.18f,-.18f),V(x,-.095f,.015f),.019f,"#85775c",5);
            iron.Beam(V(x,-.110f,-.025f),V(x,-.014f,0),.012f,"#58655c",6);
        }
        iron.Beam(V(-.108f,0,0),V(.108f,0,0),.014f,"#aaa99a",7);
        foreach(float x in new[]{-.065f,.067f}){
            // Seen edge-on from the foot of the bench: two toothed hub flanges.
            for(int k=0;k<12;k++){
                float a1=Tau*k/12,b=Tau*(k+1)/12;
                iron.Beam(V(x,.037f*Sin(a1),.037f*Cos(a1)),V(x,.037f*Sin(b),.037f*Cos(b)),.006f,"#747969",4);
                if((k&1)==0)iron.Beam(V(x,0,0),V(x,.036f*Sin(a1),.036f*Cos(a1)),.007f,"#828779",4);
            }
        }
    }
}
