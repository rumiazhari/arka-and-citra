using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void RoadWheel(Node3D van,float x,float side)
    {
        // Revolve a cross section from inner bead to dished hub.
        Vector2[] profile={new(.21f,.76f),new(.33f,.76f),new(.373f,.79f),new(.38f,.83f),
            new(.38f,.97f),new(.36f,1.01f),new(.32f,1.03f),new(.23f,1.03f),
            new(.22f,1.044f),new(.19f,1.044f),new(.16f,1.015f),new(.08f,1.047f),new(.067f,1.07f)};
        Vector3 Rim(float angle,float r,float depth)=>new(r*Cos(angle),r*Sin(angle),depth*side);
        var tire=new Sculpt();
        var steel=new Sculpt();
        var fender=new Sculpt();
        for(int i=0;i<36;i++){
            float a=i*Mathf.Tau/36,b=(i+1)*Mathf.Tau/36;
            Vector3 P(int j,float t)=>Rim(t,profile[j].X,profile[j].Y);
            for(int k=0;k<profile.Length-1;k++){
                var mesh=k<7?tire:steel;
                mesh.Quad(P(k,a),P(k,b),P(k+1,b),P(k+1,a),k==10 && i%3==0?new Color("#292f30"):Colors.White);
            }
            steel.Tri(P(12,a),P(12,b),Rim(0,0,1.076f),Colors.White);
            tire.Quad(Rim(a,.388f,.82f),Rim(a+.09f,.388f,.82f),Rim(b,.388f,.98f),Rim(b-.09f,.388f,.98f),new Color("#999e95"));
            if(i>=18)continue;
            fender.Quad(Rim(a,.401f,1.012f),Rim(b,.401f,1.012f),Rim(b,.47f,.925f),Rim(a,.47f,.925f),Colors.White);
            tire.Quad(Rim(a,.401f,1.012f),Rim(b,.401f,1.012f),Rim(b,.391f,.89f),Rim(a,.391f,.89f),Colors.White);
        }
        Vector3 center=new(x,.38f,0);
        Authored(tire,center,"#292e2d",van,.19f);
        Authored(steel,center,"#acac9d",van);
        Authored(fender,center,"#71827a",van);
    }

    private void ExpeditionKit(Node3D van)
    {
        var trim=new Sculpt();
        var canvas=new Sculpt();
        var straps=new Sculpt();
        void Bar(Vector3 p,Vector3 q,float r)=>trim.Tube(new[]{p,q},new[]{r,r},Colors.White,8,0);
        foreach(float s in new[]{-1f,1f}){
            foreach(float x in new[]{-1.94f,-.68f,.59f})
                Bar(new(x,1.94f,s*.68f),new(x,2.15f,s*.68f),.037f);
            Bar(new(1.367f,1.9f,s*.69f),new(1.78f,1.45f,s*.78f),.032f);
            Bar(new(1.25f,1.37f,s*.85f),new(1.28f,1.46f,s*1.02f),.024f);
            Bar(new(-.19f,.49f,s*.926f),new(-.19f,1.8f,s*.926f),.011f);
            Bar(new(-1.03f,.46f,s*.978f),new(.84f,.46f,s*.978f),.041f);
            Bar(new(1.77f,1.46f,s*.46f),new(1.62f,1.64f,s*.29f),.012f);
            Bar(new(1.62f,1.64f,s*.03f),new(1.62f,1.64f,s*.59f),.016f);
        }
        for(int j=0;j<4;j++)
            Bar(new(2.27f,.89f+j*.044f,-.39f),new(2.27f,.89f+j*.044f,.39f),.011f);
        // Two crosswise bedrolls and webbing anchoring them under the rack.
        for(int i=0;i<2;i++){
            float x=-1.73f+i*.54f;
            Vector3 Roll(float z)=>new(x,2.39f,z);
            canvas.Tube(new[]{Roll(-.57f),Roll(-.49f),Roll(-.18f),Roll(.2f),Roll(.51f),Roll(.58f)},
                new[]{.19f,.235f,.22f,.218f,.24f,.184f},i==0?new Color("#ed945b"):new Color("#98afa1"),18,.05f);
            foreach(float z in new[]{-.35f,.35f}){
                Vector3 Loop(int k,float offset){
                    float a=k*Mathf.Tau/24;
                    return Roll(z+offset)+new Vector3(.243f*Cos(a),.243f*Sin(a),0);
                }
                for(int k=0;k<24;k++)
                    straps.Quad(Loop(k,0),Loop(k,.055f),Loop(k+1,.055f),Loop(k+1,0),Colors.White);
                Bar(new(x,2.15f,z),new(x+.24f,2.13f,z),.016f);
            }
        }
        // A rolled shade along the sliding door and a framed off-grid panel.
        canvas.Tube(new Vector3[]{new(-2.12f,2,.883f),new(-1.8f,2,.883f),new(.58f,2,.883f),new(.69f,2,.883f)},
            new[]{.079f,.096f,.092f,.077f},new Color("#ebc487"),14,.025f);
        Box(new(.01f,2.193f,0),new(1.54f,.06f,1.19f),"#aab0a3",van);
        var cells=new Sculpt();
        for(int i=0;i<6;i++)
        for(int j=0;j<5;j++){
            Vector3 p=new(-.727f+i*.247f,2.226f,-.55f+j*.224f);
            var dx=Vector3.Right*.234f;
            var dz=Vector3.Back*.21f;
            cells.Quad(p,p+dx,p+dx+dz,p+dz,Shade("#a9c3cb",.13f));
        }
        Authored(cells,Vector3.Zero,"#284255",van,.12f);
        Authored(trim,Vector3.Zero,"#363f40",van,.28f);
        Authored(canvas,Vector3.Zero,"#deaa7a",van,.4f);
        Authored(straps,Vector3.Zero,"#504236",van);
    }
}
