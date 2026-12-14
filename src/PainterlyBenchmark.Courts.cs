using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void Courts()
    {
        // On the larger side passages a former open balcony is enclosed
        // in lightweight timber. The cutaway follows the supporting storey.
        foreach(var l in lots){
            if(l.Id is "Kost" or "Anggrek" or "Kenanga"){
                float offset=l.Id=="Kost"?3.39f:.48f;
                var n=Group("DryingPorch",new(l.W,0,-l.D+offset),l.Levels[1].walls);
                float span=2.81f;
                RecordProjection(l,"porch",l.W,l.W+.95f,-l.D+offset,-l.D+offset+span);
                var walls=new Joinery();var glass=new Joinery();var shade=new Joinery();
                walls.Plank(.38f,-.079f,span/2,.76f,.158f,span);
                walls.Plank(.73f,.46f,span/2,.075f,.92f,span);
                foreach(float z in new[]{.035f,span-.035f}){
                    walls.Plank(.38f,1.09f,z,.75f,2.18f,.08f);
                    walls.Beam(new(.71f,-.1f,z),new(0,-.81f,z),.06f);
                }
                glass.Plank(.707f,1.53f,span/2,.054f,1.24f,span);
                for(int j=0;j<=8;j++)walls.Plank(.76f,1.55f,j*span/8,.063f,1.32f,.049f);
                walls.Plank(.747f,1.78f,span/2,.058f,.063f,span);
                for(int i=0;i<28;i++){
                    float z=i*span/28;
                    float h=i%2*.044f;
                    float Droop(int j)=>l.Id=="Kost" && elapsedDays>=365?.16f*Max(0,(j-21)/7f):0;
                    shade.Shape.Quad(new(0,2.53f+h,z),new(.95f,2.11f+h-Droop(i),z),new(.95f,2.154f-h-Droop(i+1),z+span/28),new(0,2.574f-h,z+span/28),Shade("#cbb194"));
                }
                Place(shade,"#577e88",n);Place(walls,"#826449",n);Place(glass,"#344547",n);
            }
            if(l.Id is "Kulsum" or "Kenanga" or "Kebun"){
                var n=Group("RainShelter",new(1.88f,0,-l.D+.49f),l.Cap);
                // The photovoltaic array must remain outside the tarp and its posts.
                float width=l.Id=="Kulsum"?1.05f:l.W-3.86f;
                var pipes=new Joinery();
                foreach(float x in new[]{0,width})foreach(float z in new[]{0,2.07f}){
                    pipes.Beam(new(x,0,z),new(x,2.4f-.15f*z,z),.031f);
                    Solid(n,new(x,1,z),new(.07f,2,.07f));
                }
                var tarp=new Sculpt();
                tarp.Flex=p=>.055f*Sin(Mathf.Pi*p.X/width)*Sin(Mathf.Pi*p.Z/2.07f);
                Vector3 Sheet(int j,int k){
                    float u=j/14f,v=k/12f;
                    return new(width*u,2.44f-.31f*v-.18f*Sin(u*Mathf.Pi)+.032f*Cos(j*2+v),2.07f*v);
                }
                for(int j=0;j<14;j++)for(int k=0;k<12;k++)
                    tarp.Quad(Sheet(j,k),Sheet(j+1,k),Sheet(j+1,k+1),Sheet(j,k+1),Shade(j%7==0?"#6f908e":"#c2d0cb",.09f));
                Authored(tarp,Vector3.Zero,l.Style==0?"#416c8f":"#789580",n);
                Place(pipes,"#5b5751",n);
                if(elapsedDays>=7)CatchRoof(l,n,width);
            }
        }
        // The outside of the water court has a low planted edge, with a
        // separate shoe rack at the prayer-room threshold.
        var court=Group("Pelataran",new(7,0,-3.45f));
        court.RotateY(-.10472f);
        var rack=new Joinery();
        for(int j=0;j<3;j++)rack.Plank(6.93f,.13f+j*.25f,.87f,1.48f,.045f,.46f);
        foreach(float x in new[]{6.21f,7.65f})rack.Plank(x,.35f,.87f,.043f,.69f,.46f);
        for(int k=0;k<6;k++){
            float x=6.4f+k*.19f;
            rack.Beam(new(x,.2f,.78f),new(x,.2f,.98f),.061f,k<2?"#50494c":"#263e46");
        }
        Place(rack,"#855f48",court);
        Solid(court,new(6.93f,.35f,.87f),new(1.48f,.7f,.46f));
        var stand=new Joinery();
        stand.Plank(.4f,.16f,1.75f,.76f,.32f,2.28f);
        Solid(court,new(.4f,.16f,1.75f),new(.76f,.32f,2.28f));
        Place(stand,"#9c8974",court);
        for(int j=0;j<4;j++)Pot(court,new(.39f,.32f,.86f+j*.56f),.57f);
        // Static scale references in occupied spaces. No routines or dialogue.
    }
}
