using Godot;
using System;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool vfxOn;

    private sealed partial class VfxFrame : Node
    {
        public Action<float>? Tick;
        public override void _Process(double delta) => Tick?.Invoke((float)delta);
    }

    private void VfxMulai()
    {
        var args=OS.GetCmdlineUserArgs();
        VfxReviewStart(args);
        if(vfxOn)VfxInstall();
        if(vfxOn || vfxShots.Length>0)
            AddChild(new VfxFrame{Name="KaliVfx",Tick=VfxProcess});
    }

    private void VfxProcess(float dt)
    {
        if(vfxShots.Length>0 && !VfxReviewFrame())return;
        if(!vfxOn)return;
        VfxUpdate(dt);
    }

    private MultiMesh? vfxSteam;
    private MultiMeshInstance3D? vfxMotes,vfxMist;
    private ShaderMaterial? vfxHouse;
    private bool VfxLite => tier==Tier.Low || mobileBudget;
    private float VfxDay => Mathf.SmoothStep(-.11f,.27f,Sun.GlobalBasis.Z.Y);

    private void VfxInstall()
    {
        if(tier>=Tier.High && !mobileBudget && RenderingServer.GetCurrentRenderingMethod()=="forward_plus"){
            Atmosphere.SsrEnabled=false; // never stack the Ultra path on top of this pass
            var pass=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/vfx/pantulan.gdshader"),RenderPriority=-80};
            camera.AddChild(new MeshInstance3D{Mesh=new QuadMesh{Size=new(2,2)},MaterialOverride=pass,
                ExtraCullMargin=150,Layers=VfxOverlay,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        vfxMotes=VfxField(world,"Debu",Vector3.Zero,VfxCloud(0,VfxLite?125:440),8);
        if(!VfxLite)vfxMist=VfxField(world,"Kabut",Vector3.Zero,VfxCloud(1,48),25);
        VfxInstallSteps();
    }

    private void VfxUpdate(float dt)
    {
        if(bahanRumah!=null && vfxHouse!=bahanRumah){
            vfxHouse=bahanRumah;
            bahanRumah.SetShaderParameter("vfx",true);
        }
        bool inside=Indoors;
        var at=walker.GlobalPosition;
        if(vfxMotes!=null){vfxMotes.Position=at;vfxMotes.Visible=firstPerson;}
        if(vfxMist!=null){vfxMist.Position=at;vfxMist.Transparency=Mathf.MoveToward(vfxMist.Transparency,inside?1:0,(float)GetProcessDeltaTime()/.8f);vfxMist.Visible=firstPerson && vfxMist.Transparency<.99f;}
        VfxSteps(dt,inside);
        VfxMirror(dt,inside);
    }

    private MultiMesh VfxCloud(int kind,int count)
    {
        var mat=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/vfx/udara.gdshader")};
        mat.SetShaderParameter("kind",kind);
        mat.SetShaderParameter("daylight",VfxDay);
        mat.SetShaderParameter("rain",streetRain);
        mat.SetShaderParameter("speed",stillWeather?0f:1f);
        var mesh=new MultiMesh{
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,
            Mesh=new QuadMesh{Size=Vector2.One,Material=mat},InstanceCount=count};
        var random=new Random(6221+kind);
        for(int i=0;i<count;i++){
            mesh.SetInstanceTransform(i,Transform3D.Identity);
            mesh.SetInstanceCustomData(i,new(random.NextSingle(),random.NextSingle(),random.NextSingle(),(i+.5f)/count));
        }
        return mesh;
    }

    private static MultiMeshInstance3D VfxField(Node3D parent,string name,Vector3 at,MultiMesh mesh,float radius)
    {
        var node=new MultiMeshInstance3D{Name=name,Position=at,Multimesh=mesh,
            CustomAabb=new Aabb(new(-radius,-2,-radius),new(2*radius,8,2*radius)),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(node);
        return node;
    }

    private void VfxUap(Node3D parent,Vector3 at,int seed)
    {
        // The travelling ice cart has a pot mesh too, but no stove.
        if(at.Z<0 && Pilih(["BAKSO","MIE AYAM","GORENGAN","ES CENDOL","SIOMAY"],seed,523)=="ES CENDOL")return;
        var steam=VfxField(parent,"Asap",at,vfxSteam??=VfxCloud(2,VfxLite?8:17),1.6f);
        steam.VisibilityRangeEnd=VfxLite?13:24;
        steam.VisibilityRangeEndMargin=2;
    }

    private const uint VfxOverlay=1u<<19;
}
