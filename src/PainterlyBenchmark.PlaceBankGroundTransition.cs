using Godot;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void PlaceBankGroundTransition(ShoreGate[] gates)
    {
        // Damp pockets on actual bank grade. None of the mud turns the
        // entire crest into a wet ribbon or adds an invisible collision step.
        (int Side,float X,float FromLip,float Width,float Depth,float Twist,float Bias)[] patches=[
            (1,-50.35f,.83f,.81f,.49f,11,.74f),
            (1,-27.90f,.80f,1.03f,.55f,-8,.82f),
            (1,6.65f,.78f,.78f,.49f,12,.79f),
            (1,23.15f,.90f,.98f,.58f,-13,.86f),
            (1,46.90f,.65f,.64f,.42f,20,.73f),
            (2,-23.40f,1.33f,.96f,.54f,-12,.81f),
            (2,-3.80f,.76f,.76f,.46f,16,.78f),
            (2,16.05f,1.18f,.70f,.43f,-17,.75f),
            (2,33.50f,.78f,.92f,.55f,11,.89f),
            (2,49.25f,1.08f,.69f,.46f,-13,.77f)
        ];
        var parent=Group("BankDampPockets",Vector3.Zero,districtRoot);
        foreach(var (side,x,dist,w,d,twist,bias) in patches){
            float sign=side==1?-1f:1f,z=District.Bank(x,side)+sign*dist;
            var p=new Vector3(x,Low+.006f,z);
            float yaw=-Atan2(District.Bank(x+.45f,side)-District.Bank(x-.45f,side),.90f)+Mathf.DegToRad(twist);
            var basis=new Basis(Vector3.Up,yaw);
            bool Foot(Vector3 q)=>q.X> -55.85f&&q.X<55.85f&&
                sign*(q.Z-District.Bank(q.X,side))>.12f&&
                (side==1?q.Z>=76.015f:q.Z<=99.88f)&&
                District.Bridges.All(b=>Abs(q.X-b.X)>b.Width/2+1.32f);
            bool CoversApproach(Vector3 q){
                foreach(var (spec,site) in gates){
                    if(spec.Side!=side)continue;
                    var v=site.Basis.Inverse()*(q-site.Origin);
                    float u=site.W-v.X,intoLand=-site.D-v.Z;
                    if(Abs(u-ShoreDoorX(spec,site.W))<.75f&&intoLand>0&&intoLand<spec.ToeZ+.55f)
                        return true;
                }
                return false;
            }
            bool qa=(side==1&&x==23.15f)||(side==2&&x==33.50f);
            bool valid=true;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                Vector3 q=p+basis*new Vector3(i*w/2,0,j*d/2);
                if(!Foot(q)||CoversApproach(q))valid=false;
            }
            if(!valid){
                if(qa)GD.PrintErr($"GROUND BANK mud QA position missed dry surveyed toe: {p}");
                continue;
            }
            string tint=side==1?"#75634b":"#73604a";
            var patch=Mesh(new PlaneMesh{Size=new(w,d)},p,tint,parent,.69f,FinishKind.Asphalt);
            patch.Name=$"DampToe_{side}_{(int)Round(x*100)}";
            patch.Basis=basis;
            patch.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            GroundSurface(patch,GroundKind.Mud,tint,bias);
            if(qa)GD.Print($"GROUND BANK mud sample side={side} {p}");
        }
    }
}
