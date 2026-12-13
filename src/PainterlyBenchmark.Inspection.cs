using Godot;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static string ReviewFile(string name)
    {
        var folder=OS.GetEnvironment("ARKA_REVIEW_DIR");
        return string.IsNullOrEmpty(folder)?"user://"+name:System.IO.Path.Combine(folder,name);
    }
    private int inspection=-1;
    private readonly string[] tests={"reference","noSunShadow","noAO","noSSIL","noSky","flatNormal","noSlab","noCaster","bias","normalBias","morning","evening","normals"};
    private void InspectView(){
        int index=inspection-tests.Length;
        if(index>=2*lots.Count){
            var block=exteriorBlocks[index-2*lots.Count];
            var mid=block.Aggregate(Vector2.Zero,(sum,v)=>sum+v)/4;
            var front=((block[0]+block[1])/2-mid).Normalized();
            var target=new Vector3(mid.X,3,mid.Y);
            camera.Near=.1f;
            camera.Size=Mathf.Max(17,block.Max(v=>v.DistanceTo(mid))*1.48f);
            camera.Position=target+new Vector3(front.X,1.1f,front.Y).Normalized()*36;
            camera.LookAt(target);
            Cutaway(target,true);
            Adapt(0,true);
            return;
        }
        var house=lots[index<0?6:index%lots.Count];
        bool room=index>=lots.Count;
        var center=house.Point(house.W*.5f,room?.9f:house.Floors*1.5f,-house.D*.5f);
        camera.Projection=Camera3D.ProjectionType.Orthogonal;
        camera.Size=room?9:house.Floors*3+2;
        camera.Position=center+(index<0?house.Root.Basis.X:index<lots.Count?house.Root.Basis*new Vector3(.47f,.29f,1).Normalized():viewAxis)*24;
        camera.LookAt(center);
        camera.Near=index<0?24-house.W*.5f-.35f:room?.05f:24-house.D*.5f-2.1f;
        walker.Position=house.Point(house.W*.5f,.02f,-1.12f);
        Cutaway(walker.Position,!room);
        Adapt(0,true);
        string mode=index<0?tests[inspection]:"";
        Sun.ShadowEnabled=mode!="noSunShadow";
        Sun.ShadowBias=mode=="bias"?0:.045f;
        Sun.ShadowNormalBias=mode=="normalBias"?0:.82f;
        Sun.RotationDegrees=new(-53,mode=="morning"?85:mode=="evening"?-76:34,0);
        Atmosphere.SsaoEnabled=mode!="noAO";
        Atmosphere.SsilEnabled=mode!="noSSIL";
        GetViewport().DebugDraw=mode=="normals"?Viewport.DebugDrawEnum.NormalBuffer:Viewport.DebugDrawEnum.Disabled;
        foreach(var m in materials.Values)if(m.Shader==shader){
            m.SetShaderParameter("inspect_sky",mode=="noSky");
            m.SetShaderParameter("inspect_normal",mode=="flatNormal");
        }
        if(index<0)foreach(var level in house.Levels)level.slab.Visible=mode!="noSlab";
        foreach(var part in house.Root.GetChildren().OfType<MeshInstance3D>())
            if(part.CastShadow==GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)part.Visible=mode!="noCaster";
    }

    private void InspectFrame(){
        if(++frames==1){
            if(inspection==0)GD.Print($"P05 expected {tests.Length+lots.Count*2+exteriorBlocks.Count}");
            InspectView();
        }
        if(frames<15)return;
        frames=0;
        int i=inspection-tests.Length;
        string name=i>=2*lots.Count?$"strip{i-2*lots.Count:D2}":i<0?tests[inspection]:(i<lots.Count?"outside":"inside")+lots[i%lots.Count].Id;
        using var img=GetViewport().GetTexture().GetImage();
        if(i>=0)img.Resize(640,360,Image.Interpolation.Lanczos);
        if(img.SaveJpg(ReviewFile($"p05-{name}.jpg"),.95f)!=Error.Ok){GetTree().Quit(1);return;}
        GD.Print($"P05 inspect {name}");
        if(++inspection>=tests.Length+lots.Count*2+exteriorBlocks.Count){shot=-1;GetTree().Quit();}
    }
}
