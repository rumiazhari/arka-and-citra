using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Only one live plane per view. Reconstruct the front of RbKaca using
    // the existing furniture paths. Never retain a house, a Space or its nodes.
    private readonly record struct Glass(Vector3 Center,Vector3 Normal,Vector3 Up,Vector2 Size);
    private static Glass? VfxGlass(Space b,float floor)
    {
        float z,y,w,h,angle=0;
        switch(b.Kind){
            case "Pangkas": z=b.L/2-.025f;y=.92f;w=b.W-.10f;h=.98f;break;
            case "Wastafel": z=b.L/2-.02f;y=1.08f;w=b.W-.08f;h=.40f;break;
            case "MejaRias": z=b.L/2-.03f;y=.76f;w=b.W*.72f;h=b.Tinggi-.78f;break;
            case "LemariBesar": z=-b.L/2-.004f;y=.40f;w=b.W*.24f;h=b.Tinggi*.66f;break;
            case "Cermin": z=-.02f;y=.02f;w=b.W;h=b.Tinggi-.08f;angle=.10f;break;
            default:return null;
        }
        var back=new Vector3(b.D.X,0,b.D.Y);
        var normal=Vector3.Up*Sin(angle)-back*Cos(angle);
        var up=Vector3.Up*Cos(angle)+back*Sin(angle);
        var center=new Vector3(b.C.X,floor,b.C.Y)+back*z+up*(y+h*.5f)+normal*.0165f;
        return new(center,normal,up,new(w-.064f,h-.064f));
    }

    private SubViewport? vfxBuffer;
    private Camera3D vfxEye=null!;
    private MeshInstance3D vfxPlane=null!;
    private ShaderMaterial vfxSilver=null!;
    private float vfxDelay;
    private Vector3 vfxLastEye,vfxLastCenter;
    private readonly Dictionary<MeshInstance3D,uint> vfxLayers=[];
    private readonly List<Glass> vfxPanes=[];
    private Vector2 vfxPaneOrigin=new(-10000,-10000);

    // Mirror the frontage's glass plane behind the bars and curtains. Only
    // collect nearby ground-floor panes, using the existing 24 m block index.
    private void VfxWindows(Vector2 here)
    {
        if(here.DistanceSquaredTo(vfxPaneOrigin)<1)return;
        vfxPaneOrigin=here;
        vfxPanes.Clear();
        var key=BlockOf(here);
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
            if(!blocks.TryGetValue(key+new Vector2I(i,j),out var group))continue;
            foreach(var h in group){
                if(!h.Detail || h.Shell==null || h.Width<3.15f || h.Door.DistanceSquaredTo(here)>100)continue;
                var u=h.V[0].DirectionTo(h.V[1]);
                float baseY=Grade(h.Door)+.078f;
                var lean=KumuhMiring(h,baseY);
                var vertical=(lean(new(0,baseY+2,0))-lean(new(0,baseY+1,0))).Normalized();
                var face=new Vector3(h.Out.X,0,h.Out.Y);
                var normal=(face-vertical*face.Dot(vertical)).Normalized();
                var up=Vector3.Up.Slide(normal).Normalized();
                kav2RealHatches.TryGetValue(h.Key,out var hatch);
                for(int s=-1;s<=1;s+=2){
                    if(hatch.Active && hatch.Side==s)continue;
                    var center=h.Door+u*(s*h.Width*.30f)+h.Out*.0476f;
                    var a=lean(new(center.X,baseY+1.50f,center.Y));
                    if(new Vector2(a.X,a.Z).DistanceSquaredTo(here)>13)continue;
                    vfxPanes.Add(new(a,normal,up,new(Min(1.41f,h.Width*.306f)-.151f,1.03f)));
                }
            }
        }
    }
    private void VfxMakeMirror()
    {
        int size=tier==Tier.Ultra?512:384;
        vfxBuffer=new SubViewport{Name="Pantulan",Size=new(size,size),TransparentBg=false,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled,PositionalShadowAtlasSize=0};
        AddChild(vfxBuffer);
        var env=(Godot.Environment)Atmosphere.Duplicate();
        env.SsaoEnabled=env.SsilEnabled=env.SsrEnabled=env.VolumetricFogEnabled=env.GlowEnabled=false;
        vfxEye=new Camera3D{Environment=env};
        vfxEye.SetCullMaskValue(20,false); // no screen pass, contours or mirror recursion
        vfxBuffer.AddChild(vfxEye);
        vfxSilver=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/vfx/cermin.gdshader")};
        vfxSilver.SetShaderParameter("image",vfxBuffer.GetTexture());
        vfxPlane=new MeshInstance3D{Name="Cermin",Layers=VfxOverlay,Mesh=new QuadMesh{Size=Vector2.One},
            Visible=false,MaterialOverride=vfxSilver,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        world.AddChild(vfxPlane);
    }

    private void VfxReleaseGlass()
    {
        if(vfxBuffer==null || !vfxPlane.Visible)return;
        vfxPlane.Visible=false;
        vfxBuffer.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
        foreach(var (mesh,layer) in vfxLayers){
            if(!IsInstanceValid(mesh))continue;
            mesh.Layers=layer;
            if(firstPerson)mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
        }
        camera.SetCullMaskValue(19,true);
        vfxLayers.Clear();
    }

    private void VfxMirror(float dt,bool inside)
    {
        if(tier<Tier.High || mobileBudget)return;
        Glass? selected=null;
        float best=0;
        var eye=camera.GlobalPosition;
        if(inside && firstPerson && visitPlan is {} house && level>=0 && level<house.Levels.Length){
            foreach(var b in house.Levels[level]){
                if(VfxGlass(b,house.Base+level*house.Rise) is not {} g)continue;
                var d=eye-g.Center;
                float depth=d.Dot(g.Normal),squared=d.LengthSquared();
                if(depth<.18f || squared>16 || depth*depth<squared*.11f || !camera.IsPositionInFrustum(g.Center))continue;
                float score=g.Size.X*g.Size.Y*depth/(squared*Sqrt(squared));
                if(score>best){best=score;selected=g;}
            }
        }
        if(!inside && firstPerson){
            VfxWindows(new(eye.X,eye.Z));
            foreach(var g in vfxPanes){
                var d=eye-g.Center;
                float depth=d.Dot(g.Normal),squared=d.LengthSquared();
                if(depth<.28f || squared>5.29f || depth*depth<squared*.18f || !camera.IsPositionInFrustum(g.Center))continue;
                float score=g.Size.X*depth/(squared*Sqrt(squared));
                if(score>best){best=score;selected=g;}
            }
        }
        if(selected is not {} glass){VfxReleaseGlass();return;}
        if(vfxBuffer==null)VfxMakeMirror();
        bool changed=!vfxPlane.Visible || vfxLastCenter!=glass.Center;
        if(!vfxPlane.Visible){
            // First-person normally keeps the actor shadow-only. Layer 19
            // lets the reflected camera see the same rig and animation.
            camera.SetCullMaskValue(19,false);
            foreach(var (mesh,cast) in selfShadows){
                if(!IsInstanceValid(mesh))continue;
                vfxLayers[mesh]=mesh.Layers;mesh.Layers=1u<<18;mesh.CastShadow=cast;
            }
        }
        vfxDelay-=dt;
        if(!changed && vfxDelay>0 && eye.DistanceSquaredTo(vfxLastEye)<.0036f)return;
        vfxLastEye=eye;vfxLastCenter=glass.Center;
        vfxDelay=tier==Tier.Ultra?1f/30:inside?1f/20:1f/12;
        var n=glass.Normal;var right=n.Cross(glass.Up);
        float dist=(eye-glass.Center).Dot(n),near=dist+.008f;
        var reflected=eye-2*dist*n;
        var shift=glass.Center-reflected;
        float side=Max(glass.Size.X,glass.Size.Y);
        vfxEye.GlobalTransform=new(new Basis(right,glass.Up,-n),reflected);
        var offset=new Vector2(shift.Dot(right),shift.Dot(glass.Up));
        vfxEye.SetFrustum(side*near/dist,offset*(near/dist),near,near+10);
        vfxBuffer!.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
        if(changed){
            vfxSilver.SetShaderParameter("crop",glass.Size/side);
            vfxSilver.SetShaderParameter("window",!inside);
            vfxPlane.Transform=new(new Basis(-right*glass.Size.X,glass.Up*glass.Size.Y,n),glass.Center);
            vfxPlane.Visible=true;
        }
    }
}
