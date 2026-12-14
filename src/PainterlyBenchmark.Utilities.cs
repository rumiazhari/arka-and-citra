using Godot;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Keep the landing, washing line and access to the tank free.
    private void RoofUtilities(Lot lot)
    {
        var roof=lot.Cap;
        float x=lot.W-1, z=1-lot.D;
        // Full bearing under the tank with two straps anchored to the plinth.
        var seat=new Joinery();
        seat.Plank(x,.047f,z,1.43f,.092f,1.43f);
        foreach(float side in new[]{-1f,1f}){
            float u=x+side*.692f;
            seat.Plank(u,.75f,z,.033f,1.34f,.091f,"#505757");
            seat.Plank(u,.109f,z,.11f,.037f,.19f,"#545c57");
            seat.Beam(new(u,1.41f,z),new(x+side*.5f,1.69f,z),.021f);
        }
        Place(seat,"#a89e86",roof,kind:FinishKind.Concrete);
        bool solar=lot.Id is "Kulsum" or "Apotek";
        if(solar){
            var frame=Group("PanelSurya",lot.W<6?new(x,0,z+1.85f):new(x-1.68f,0,z),roof);
            if(lot.W<6)frame.RotateY(Mathf.Pi/2);
            var rails=new Joinery();
            foreach(float dx in new[]{-.59f,.59f}){
                foreach(float dz in new[]{-.38f,.38f})
                    rails.Plank(dx,.038f,dz,.134f,.063f,.14f);
                rails.Beam(new(dx,.014f,-.38f),new(dx,.72f,-.38f),.022f);
                rails.Beam(new(dx,.014f,.38f),new(dx,.54f,.38f),.022f);
                rails.Beam(new(dx,.01f,.38f),new(dx,.69f,-.38f),.018f);
            }
            rails.Plank(.35f,.14f,0,.34f,.28f,.19f,"#55534a");
            rails.Beam(new(.35f,.28f,0),new(.35f,.61f,0),.013f,"#343535");
            Place(rails,"#887e69",frame,kind:FinishKind.Iron);
            var module=Group("Sel",new(0,.65f,0),frame);
            module.RotateX(.232f);
            var cells=new Joinery();
            cells.Plank(0,0,0,1.51f,.047f,.88f,"#b9b5a5");
            for(int i=0;i<10;i++)for(int j=0;j<6;j++){
                float a=(i-4.5f)*.146f,b=(j-2.5f)*.14f;
                cells.Plank(a,.029f,b,.141f,.009f,.135f,(i+j)%4==0?"#293949":"#202f42");
                cells.Plank(a,.035f,b,.003f,.002f,.134f,"#819099");
            }
            Place(cells,"#ffffff",module,.23f,FinishKind.Iron);
            Solid(frame,new(0,.38f,0),new(1.51f,.76f,.88f));
        }else{
            // Reused filter drum on blocks, isolation tap and a capped collection can.
            var stand=Group("Saringan",new(x,0,z+1.26f),roof);
            foreach(float a in new[]{-.18f,.18f})Box(new(a,.18f,0),new(.14f,.36f,.54f),"#988472",stand);
            Cylinder(new(0,.76f,0),.244f,.8f,"#416b68",stand);
            foreach(float y in new[]{.39f,.92f,1.16f})Cylinder(new(0,y,0),.25f,.035f,"#304a48",stand);
            var pipe=new Joinery();
            pipe.Beam(new(0,1.28f,-.56f),new(0,1.28f,0),.03f);
            pipe.Beam(new(0,1.28f,0),new(0,1.16f,0),.03f);
            pipe.Beam(new(0,.56f,.23f),new(0,.56f,.43f),.023f);
            pipe.Beam(new(0,.56f,.43f),new(0,.49f,.43f),.023f);
            pipe.Plank(0,.603f,.36f,.119f,.038f,.042f,"#c05d45");
            pipe.Plank(0,.196f,.44f,.29f,.39f,.21f,"#cdab68");
            pipe.Beam(new(0,.39f,.44f),new(0,.43f,.44f),.042f,"#61412c");
            Place(pipe,"#c9c6a8",stand);
            Solid(stand,new(0,.59f,.13f),new(.52f,1.18f,.84f));
        }
    }
}
