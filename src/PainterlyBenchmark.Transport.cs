using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void Bike(Node3D n,Vector3 p,float yaw)
    {
        var bike=Group("Bebek",p,n);bike.RotateY(yaw);
        if(n==world)streetBikes.Add(bike);
        var metal=new Joinery();var tyre=new Joinery();var fairing=new Sculpt();
        foreach(float z in new[]{-.61f,.61f}){
            Vector3 P(int k)=>new(0,.31f+.263f*Sin(k*Mathf.Tau/20),z+.263f*Cos(k*Mathf.Tau/20));
            for(int k=0;k<20;k++){
                if(n==world && yaw<1.5f && z<0 && elapsedDays>=90)
                    metal.Beam(P(k),P(k+1),.016f,"#886751");
                else tyre.Beam(P(k),P(k+1),.052f);
                if(k%2==0)metal.Beam(new(0,.31f,z),P(k),.009f);
            }
            metal.Beam(new(-.077f,.31f,z),new(.077f,.31f,z),.051f);
            foreach(float side in new[]{-.073f,.073f})
                metal.Beam(new(side,.31f,z),new(side,.63f,z*.68f),.021f);
            if(z<0)metal.Beam(new(-.078f,.31f,z),new(-.078f,.38f,.03f),.028f);
        }
        metal.Beam(new(0,.63f,.415f),new(0,1.06f,.38f),.041f);
        foreach(float side in new[]{-1f,1f}){
            metal.Beam(new(.22f*side,1.06f,.38f),new(.28f*side,1.26f,.44f),.009f);
            tyre.Plank(.28f*side,1.26f,.44f,.123f,.073f,.032f);
            metal.Beam(new(.098f*side,.42f,0),new(.19f*side,.018f,-.14f),.014f);
        }
        if(yaw>1.5f){
            // A borrowed helmet strapped to the pillion, visor toward the handlebars.
            Ball(new(0,.962f,-.53f),new(.29f,.28f,.32f),"#cb8e42",bike);
            Ball(new(0,.975f,-.447f),new(.284f,.132f,.238f),"#28363a",bike);
            foreach(float x in new[]{-.13f,.13f})tyre.Beam(new(x,.96f,-.53f),new(x,.79f,-.5f),.011f);
        }
        metal.Beam(new(-.34f,1.06f,.38f),new(.34f,1.06f,.38f),.033f);
        tyre.Plank(0,.79f,-.32f,.32f,.11f,.76f);
        fairing.Tube(new Vector3[]{new(0,.71f,-.8f),new(0,.67f,-.35f),new(0,.43f,.12f),new(0,.89f,.43f),new(0,1.06f,.4f)},
            new[]{.078f,.19f,.11f,.15f,.104f},Colors.White,10,0);
        metal.Plank(0,1.04f,.53f,.21f,.104f,.045f);
        Place(metal,"#bebca9",bike,kind:FinishKind.Iron);Place(tyre,"#272e32",bike,kind:kota?FinishKind.Rubber:FinishKind.Paint);
        Authored(fairing,Vector3.Zero,yaw>1?"#923833":"#375a71",bike);
        Solid(bike,new(0,.52f,0),new(.52f,1.04f,1.82f));
    }

    private void Minibus()
    {
        var van=Group("Hendra_L300",new(-2.4f,0,12.03f));
        van.RotateY(-.097f);
        parked.Add((van,new(2.28f,1.14f)));
        Solid(van,new(0,1,0),new(4.4f,2,1.82f));
        var body=new Sculpt();
        body.LoftX(new[]{-2.23f,-2.12f,-1.9f,1.6f,1.91f,2.18f,2.25f},
            new[]{.55f,.39f,.39f,.39f,.4f,.43f,.49f},new[]{1.8f,1.97f,2.04f,2.04f,1.94f,1.14f,1f},
            new[]{.76f,.87f,.89f,.89f,.87f,.87f,.78f},Colors.White);
        Authored(body,Vector3.Zero,"#c7be9d",van);
        var rubber=new Joinery();var enamel=new Joinery();var glass=new Sculpt();var lamps=new Joinery();
        glass.Quad(new(1.922f,1.94f,-.75f),new(1.922f,1.94f,.75f),new(2.2f,1.13f,.8f),new(2.2f,1.13f,-.8f),Colors.White);
        foreach(float s in new[]{-1,1}){
            RoadWheel(van,-1.43f,s);RoadWheel(van,1.36f,s);
            for(int i=0;i<4;i++){
                float x=-2.014f+i*.965f,z=.902f*s;
                glass.Quad(new(x,1.14f,z),new(x+.88f,1.14f,z),new(x+.88f,1.8f,z),new(x,1.8f,z),Colors.White);
                rubber.Plank(x,1.47f,z,.042f,.68f,.036f);
                if(i<3)rubber.Plank(x+.42f,1.48f,z,.022f,.68f,.026f);
            }
            enamel.Plank(-.05f,.94f,s*.902f,4.1f,.235f,.025f);
            enamel.Plank(-.05f,.753f,s*.902f,4.1f,.043f,.025f);
            rubber.Plank(.84f,.99f,s*.923f,.14f,.045f,.05f);
            rubber.Beam(new(1.78f,1.32f,s*.84f),new(1.95f,1.45f,s*1.06f),.024f);
            rubber.Plank(1.95f,1.54f,s*1.06f,.078f,.22f,.15f);
            lamps.Plank(2.234f,.96f,s*.61f,.069f,.18f,.33f);
        }
        foreach(float z in new[]{-.38f,.38f}){
            rubber.Beam(new(2.21f,1.16f,z-.18f),new(2.145f,1.36f,z),.017f);
            rubber.Beam(new(2.145f,1.36f,z-.28f),new(2.145f,1.36f,z+.28f),.023f);
        }
        foreach(float side in new[]{-.914f,.914f}){
            rubber.Beam(new(-2.04f,1.1f,side),new(1.81f,1.1f,side),.022f);
            rubber.Beam(new(-2.04f,1.83f,side),new(1.78f,1.83f,side),.026f);
            for(int i=0;i<4;i++)rubber.Plank(-2.015f+i*.965f,.755f,side,.012f,.68f,.013f);
        }
        for(int i=0;i<5;i++)rubber.Plank(2.258f,.8f+i*.052f,0,.033f,.037f,.85f);
        rubber.Plank(2.25f,.56f,0,.139f,.17f,1.7f);
        Sign(van,"H.  SERVIS",new(-.43f,.95f,.93f),.16f);
        Authored(glass,Vector3.Zero,"#405960",van,.14f,kind:FinishKind.Glass);
        Place(enamel,"#347774",van);Place(rubber,"#2c3534",van);Place(lamps,"#f5d992",van);
    }
}
