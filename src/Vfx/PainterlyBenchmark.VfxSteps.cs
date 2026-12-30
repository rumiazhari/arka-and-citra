using ArkaAndCitra.Population;
using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private struct VfxStride
    {
        public Vector3 Previous;
        public int Foot;
        public float Distance;
        public bool Valid;
    }

    private MultiMesh vfxContacts=null!;
    private ShaderMaterial vfxStepPaint=null!;
    private VfxStride[] vfxStrides=[];
    private int vfxSlot,vfxBatch,vfxRight,vfxLeft;
    private float vfxTime;
    private int vfxPlayerSteps;
    private static readonly StringName VfxNow="now";

    private void VfxInstallSteps()
    {
        var rig=((Figure)walker).Rig;
        vfxRight=rig.FindBone("RightFoot");vfxLeft=rig.FindBone("LeftFoot");
        vfxBatch=VfxLite?7:14;
        vfxStrides=new VfxStride[neighbours.Count+1];
        vfxStepPaint=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/vfx/langkah.gdshader")};
        vfxStepPaint.SetShaderParameter("rain",streetRain);
        vfxStepPaint.SetShaderParameter("daylight",VfxDay);
        vfxContacts=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,
            Mesh=new QuadMesh{Size=Vector2.One,Material=vfxStepPaint},InstanceCount=vfxBatch*(VfxLite?8:24)};
        // Invisible until the first landing. Subsequent landings only replace
        // the oldest contact, even if the whole crowd crosses the same street.
        vfxContacts.VisibleInstanceCount=0;
        var node=VfxField(world,"Langkah",Vector3.Zero,vfxContacts,1);
        node.CustomAabb=default; // instances carry their own world coordinates
        node.ExtraCullMargin=.8f;
    }

    private void VfxSteps(float dt,bool inside)
    {
        vfxTime+=dt;
        vfxStepPaint.SetShaderParameter(VfxNow,vfxTime);
        if(inside || atlas.Visible){
            System.Array.Clear(vfxStrides);
            return;
        }
        // The street list grows and shrinks as people leave houses and board an angkot.
        if(vfxStrides.Length<neighbours.Count+1)System.Array.Resize(ref vfxStrides,neighbours.Count+17);
        if(!DiAtas)VfxTrack((Figure)walker,0,dt);
        else vfxStrides[0]=default;
        for(int i=0;i<neighbours.Count;i++){
            var p=neighbours[i];
            if(p.Stationary || p.Lompat>0 || !p.Actor.Visible ||
                p.Actor.Position.DistanceSquaredTo(walker.Position)>(VfxLite?16:64)){
                vfxStrides[i+1]=default;
                continue;
            }
            VfxTrack(p.Actor,i+1,dt);
        }
    }

    private void VfxTrack(Figure actor,int index,float dt)
    {
        ref var state=ref vfxStrides[index];
        var at=actor.Position;
        float delta=state.Previous.DistanceTo(at);
        state.Previous=at;
        if(!state.Valid || delta>Min(.85f,dt*7+.08f) || delta<.0005f){
            state.Valid=true;state.Distance=0;state.Foot=0;
            return;
        }
        // All street walkers use Figure's two ankle bones. Trigger on a
        // change of support, with hysteresis at the midpoint of the gait.
        var rig=actor.Rig;
        var left=rig.GetBoneGlobalPose(vfxLeft).Origin;
        var right=rig.GetBoneGlobalPose(vfxRight).Origin;
        state.Distance+=delta;
        float gap=left.Y-right.Y;
        int side=gap>.008f?1:gap<-.008f?-1:0;
        if(side==0 || side==state.Foot || state.Distance<.16f)return;
        state.Foot=side;state.Distance=0;
        var foot=actor.GlobalTransform*(side==1?right:left);
        var pos=new Vector2(foot.X,foot.Z);
        float floor=BrgTanah(pos);
        if(Abs(at.Y-floor)>.13f)return;
        foot.Y=floor+.012f;
        float chance=.30f;
        foreach(var (a,b,width) in KAV2StreetEdges(pos)){
            if(Geometry2D.GetClosestPointToSegment(pos,a,b).DistanceSquaredTo(pos)>width*width*.25f)continue;
            if(aspalRuas.Contains((a,b))){chance=.70f;break;}
            chance=width<1.5f?.12f:.24f;
        }
        if(index==0)vfxPlayerSteps++;
        var tr=new Transform3D(Basis.Identity,foot);
        float seed=Mathf.PosMod(foot.X*7.193f+foot.Z*4.7f,1);
        for(int j=0;j<vfxBatch;j++){
            int slot=vfxSlot+j;
            vfxContacts.SetInstanceTransform(slot,tr);
            vfxContacts.SetInstanceCustomData(slot,new(vfxTime,j,seed,chance));
        }
        vfxSlot+=vfxBatch;
        if(vfxSlot>vfxContacts.VisibleInstanceCount)vfxContacts.VisibleInstanceCount=vfxSlot;
        vfxSlot%=vfxContacts.InstanceCount;
    }
}
