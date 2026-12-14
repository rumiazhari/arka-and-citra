using Godot;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void Ink(){
        var ink=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/kampung-ink.gdshader"),RenderPriority=90};
        camera.AddChild(new MeshInstance3D{Mesh=new QuadMesh{Size=new Vector2(2,2)},MaterialOverride=ink,
            ExtraCullMargin=150,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    private void Park(string name,float x,float z,float angle,string color){
        var body=Group(name,new(x,.01f,z));
        body.RotateY(Mathf.DegToRad(angle));
        parked.Add((body,new(1.96f,.92f)));
        var shell=new Sculpt();var glass=new Sculpt();
        shell.LoftX(new[]{-1.93f,-1.8f,1.47f,1.89f},new[]{.46f,.31f,.31f,.43f},new[]{.86f,1.05f,.97f,.79f},new[]{.72f,.83f,.83f,.7f},Colors.White);
        glass.LoftX(new[]{-1.73f,-1.36f,.39f,1.12f},new[]{.89f,.87f,.87f,.87f},new[]{1.07f,1.57f,1.57f,1.01f},new[]{.75f,.736f,.71f,.75f},Colors.White);
        Authored(shell,Vector3.Zero,color,body);
        Authored(glass,Vector3.Zero,"#40545a",body,.1f);
        Box(new(-.48f,1.57f,0),new(1.82f,.065f,1.34f),color,body);
        foreach(float side in new[]{-1,1}){
            Box(new(-.44f,1.27f,.731f*side),new(.072f,.57f,.064f),color,body);
            Box(new(1.87f,.71f,.48f*side),new(.08f,.16f,.32f),"#dfcc96",body);
            Box(new(-1.92f,.68f,.51f*side),new(.07f,.19f,.28f),"#922f24",body);
            foreach(float axle in new[]{-1.24f,1.26f}){
                Cylinder(new(axle,.32f,side*.78f),.32f,.22f,"#272c2b",body).RotateX(Mathf.Pi/2);
                Cylinder(new(axle,.32f,side*.9f),.175f,.033f,"#a7a190",body).RotateX(Mathf.Pi/2);
            }
        }
        Solid(body,new(0,.77f,0),new(3.85f,1.54f,1.78f));
    }
}
