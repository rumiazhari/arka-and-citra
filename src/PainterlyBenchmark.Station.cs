using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void AbandonedStation(Node3D clinic)
    {
        var chair=Group("PulledOutChair",new(2.46f,.2f,2.17f),clinic);
        chair.RotateY(-.56f);
        var legs=new Sculpt();
        var seat=new Sculpt();
        foreach(float x in new[]{-.22f,.22f}){
            legs.Tube(new Vector3[]{new(x,0,-.22f),new(x,.39f,-.18f),new(x,.42f,.17f),new(x,0,.25f)},
                new[]{.018f,.019f,.019f,.018f},Colors.White);
            legs.Tube(new Vector3[]{new(x,.4f,.17f),new(x,.59f,.23f),new(x,.84f,.27f)},new[]{.019f,.018f,.016f},Colors.White);
        }
        for(int j=0;j<16;j++){
            Vector3 Shell(int k,float z){
                float u=(k-8)/8f;
                return new(u*.245f,.44f+.035f*u*u,z*(1-.14f*u*u));
            }
            Vector3 Rest(int k,float y){
                float u=(k-8)/8f;
                return new(u*.24f,y+.024f*(1-u*u),.29f-.052f*u*u+.18f*(y-.8f));
            }
            seat.Quad(Shell(j,-.234f),Shell(j+1,-.234f),Shell(j+1,.22f),Shell(j,.22f),Colors.White);
            seat.Quad(Rest(j,.65f),Rest(j+1,.65f),Rest(j+1,.84f),Rest(j,.84f),Colors.White);
        }
        Authored(legs,Vector3.Zero,"#485752",chair);
        Authored(seat,Vector3.Zero,"#9a5c40",chair);

        var cart=Group("InstrumentTrolley",new(-.44f,.2f,-1.82f),clinic);
        cart.RotateY(.24f);
        var tubing=new Sculpt();
        foreach(float x in new[]{-.29f,.29f}){
            tubing.Tube(new Vector3[]{new(x,.07f,-.19f),new(x,.87f,-.19f),new(x,.91f,-.15f),
                new(x,.91f,.15f),new(x,.87f,.19f),new(x,.07f,.19f)},new[]{.018f,.018f,.018f,.018f,.018f,.018f},Colors.White);
            foreach(float z in new[]{-.19f,.19f})
                tubing.Tube(new[]{new Vector3(x-.021f,.056f,z),new Vector3(x+.021f,.056f,z)},new[]{.055f,.055f},new Color("#343c37"),12,0);
        }
        foreach(float y in new[]{.23f,.74f}){
            Box(new(0,y,0),new(.59f,.031f,.39f),"#879d90",cart);
            foreach(float z in new[]{-.19f,.19f})
                tubing.Tube(new[]{new Vector3(-.29f,y+.051f,z),new Vector3(.29f,y+.051f,z)},new[]{.01f,.01f},Colors.White);
        }
        Authored(tubing,Vector3.Zero,"#879188",cart);
        var bowl=new Sculpt();
        for(int i=0;i<24;i++){
            Vector3 Lip(int k,float r,float h)=>new(r*Cos(k*Mathf.Tau/24),h,r*Sin(k*Mathf.Tau/24));
            bowl.Quad(Lip(i,.063f,0),Lip(i+1,.063f,0),Lip(i+1,.118f,.08f),Lip(i,.118f,.08f),Colors.White);
            bowl.Tri(Vector3.Zero,Lip(i,.063f,0),Lip(i+1,.063f,0),new Color("#5c625d"));
        }
        Authored(bowl,new(-.09f,.756f,0),"#ded3b5",cart);

        // A trail from the open file across the floor to the cabinet.
        var records=new Sculpt();
        for(int i=0;i<19;i++){
            var p=i<5?new Vector3(1.62f+i*.071f,.856f+i*.003f,1.22f):
                new Vector3(3.22f+R(-.41f,.46f),.204f+i*.001f,1.72f-(i-5)*.24f);
            float angle=i<5?i*.18f:R(-2,2);
            var u=new Vector3(Cos(angle),0,Sin(angle));
            var v=u.Cross(Vector3.Up);
            Vector3 Page(float x,float z)=>p+u*x+v*z;
            records.Quad(Page(-.105f,-.14f),Page(.105f,-.14f),Page(.105f,.14f),Page(-.105f,.14f),Shade("#f3e9bb",.1f));
            var lift=Vector3.Up*.001f;
            records.Quad(Page(-.09f,-.12f)+lift,Page(.09f,-.12f)+lift,Page(.09f,-.09f)+lift,Page(-.09f,-.09f)+lift,new Color("#487676"));
            records.Tri(Page(-.105f,.14f),Page(.105f,.14f),Page(.081f,.175f)+Vector3.Up*.024f,Colors.White);
        }
        Authored(records,Vector3.Zero,"#efe3c1",clinic,.27f);
    }
}
