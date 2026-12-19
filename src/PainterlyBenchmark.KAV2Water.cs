using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private ShaderMaterial? kav2BasinWater;
    // The water supply does not run at every bay; quiet basins stay still.
    private static bool KAV2ActiveTap(int id)=>id==1833 || id%4==0 || id%7==0;

    private void KAV2BasinWater(KAV2Court site)
    {
        var c=site.Seed;
        float r=c.Radius,h=Grade(site.At(0,-.32f))-Grade(c.P)+.522f;
        float sx=-.12f,sz=-.31f;
        bool on=KAV2ActiveTap(site.Id);
        float phase=(site.Id%101)/101f;
        using var st=new SurfaceTool();
        st.Begin(Godot.Mesh.PrimitiveType.Triangles);
        void WaterPoint(float x,float z){
            st.SetColor(new(0,on?1:0,phase));st.SetNormal(Vector3.Up);
            // UV.x/z in true world-oriented metres so the reflected normal
            // remains stable when the whole court is rotated to its street.
            st.SetUV((site.At(x,z)-site.At(sx,sz)));st.AddVertex(new(x,h,z));
        }
        const float x0=-.477f,x1=.477f,z0=-.476f,z1=-.164f;
        WaterPoint(x0,z0);WaterPoint(x1,z0);WaterPoint(x1,z1);
        WaterPoint(x0,z0);WaterPoint(x1,z1);WaterPoint(x0,z1);
        if(on){
            // Five softened sides and four tapered sections form a narrow
            // connected jet. Its lower edge ends just below the basin surface.
            float top=Grade(site.At(sx,sz))-Grade(c.P)+1.149f;
            void JetVertex(int k,int corner){
                float t=k*.25f, a=Tau*corner/5,rr=(.0115f-.0045f*t)/r;
                float xx=sx+.010f*t*t,zz=sz+.016f*t*t;
                var n=new Vector3(Cos(a),0,Sin(a));
                st.SetColor(new(1,1,phase));st.SetNormal(n);st.SetUV(new(corner/5f,t));
                st.AddVertex(new(xx+rr*n.X,Mathf.Lerp(top,h-.003f,t),zz+rr*n.Z));
            }
            for(int k=0;k<4;k++)for(int i=0;i<5;i++){
                JetVertex(k,i);JetVertex(k+1,i);JetVertex(k+1,i+1);
                JetVertex(k,i);JetVertex(k+1,i+1);JetVertex(k,i+1);
            }
        }
        var mesh=st.Commit();kav2BasinWater??=new(){Shader=GD.Load<Shader>("res://assets/kav2-basin.gdshader")};
        site.Root!.AddChild(new MeshInstance3D{Name=on?"AirKranMengalir":"BakTenang",Mesh=mesh,
            MaterialOverride=kav2BasinWater,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
}
