using Godot;
using static System.MathF;
using static ArkaAndCitra.RiverCatalogue;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Independent access to locked upstairs rentals. Keep the whole right return clear.
    private void RiverFlight(Lot l,Plot p){
        var n=Group("Tangga",new(p.W+.63f,-p.Lift,0),l.Root);
        var steel=new Joinery();var teak=new Joinery();
        float h=3+p.Lift,run=4.88f,angle=Atan(h/run),length=Sqrt(h*h+run*run);
        int steps=(int)Ceiling(h/.179f);
        for(int j=0;j<steps;j++){
            float z=-(j+.5f)*run/steps;
            teak.Plank(0,h*(j+1)/steps-.033f,z,1.038f,.066f,run/steps+.018f,j%4==0?"#d1a479":"#946443");
        }
        Solid(n,new(0,h/2-.05f,-run/2),new(1.04f,.08f,length+.096f),angle);
        Solid(n,new(0,h-.086f,-run-.64f),new(1.22f,.172f,1.28f));
        teak.Plank(0,h-.086f,-run-.64f,1.22f,.172f,1.28f);
        foreach(float x in new[]{-.475f,.475f}){
            steel.Beam(new(x,.026f,0),new(x,h-.132f,-run),.075f);
            foreach(float z in new[]{-run-.09f,-run-1.21f})
                steel.Plank(x,h/2,z,.092f,h,.093f);
        }
        for(int i=0;i<=10;i++){
            float f=i*.1f;
            steel.Plank(.51f,h*f+.438f,-run*f,.03f,1.052f,.034f);
        }
        steel.Beam(new(.51f,.958f,0),new(.51f,h+.958f,-run),.031f);
        Solid(n,new(.51f,h/2+.465f,-run/2),new(.05f,.8f,length),angle);
        foreach(float y in new[]{h+.4f,h+.95f}){
            steel.Plank(.51f,y,-run-.64f,.042f,.051f,1.28f);
            steel.Plank(0,y,-run-1.24f,1.08f,.051f,.041f);
        }
        Solid(n,new(.51f,h+.45f,-run-.64f),new(.05f,.9f,1.28f));
        Solid(n,new(0,h+.45f,-run-1.24f),new(1.08f,.9f,.05f));
        if(p.UpperSideDoor){
            // Span the original landing/slab seam; approach and fall stay the same.
            var sill=new Vector3(-.61f,h-.059f,Plot.SideDoorZ);
            var size=new Vector3(.20f,.118f,Plot.SideDoorWidth);
            teak.Plank(sill.X,sill.Y,sill.Z,size.X,size.Y,size.Z,"#8a785e");
            Solid(n,sill,size);
            // Park the salvaged leaf alongside the wall, wholly outside the opening.
            float park=Plot.SideDoorZ+Plot.SideDoorWidth+.065f;
            for(int k=0;k<8;k++)
                teak.Plank(-.795f,h+1.052f,park+(k-3.5f)*.126f,.065f,2.1f,.121f,"#527265");
        }else for(int k=0;k<8;k++)
            teak.Plank(-.552f,h+1.052f,-run-.217f-k*.12f,.073f,2.1f,.115f,"#527265");
        foreach(float z in new[]{-run-.132f,-run-1.141f})
            steel.Plank(-.51f,h+1.08f,z,.08f,2.16f,.067f);
        steel.Plank(0,h+2.27f,-run-.64f,1.248f,.078f,1.55f);
        foreach(float z in new[]{-run-.104f,-run-1.21f}){
            steel.Plank(.51f,h+1.14f,z,.063f,2.28f,.056f);
            Solid(n,new(.51f,h+1.14f,z),new(.063f,2.28f,.056f));
        }
        Place(steel,"#505551",n,kind:FinishKind.Iron);
        Place(teak,"#cfbca2",n,kind:FinishKind.Wood);
    }
}
