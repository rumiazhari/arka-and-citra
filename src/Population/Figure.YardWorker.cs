using Godot;
using static Godot.Mathf;

namespace ArkaAndCitra.Population;
public enum YardJob { Rinse, Hub, Truck }

// A work surface is measured in the current resident's local space, not
// animated by lowering the whole actor into the paving. All bones retain
// their rest lengths. The existing clothes, proportions and gait survive.
public partial class Figure
{
    public readonly record struct WorkContacts(Vector3 Right, Vector3 Left, Vector3 Centre, Basis Plane);

    public static WorkContacts YardContacts(YardJob job, Vector3 centre,float crossSlope,
                                            float seconds,float stature)
    {
        var plane=new Basis(Vector3.Back,Atan(crossSlope)); // +Z-forward rig, incline across X
        float phase=seconds*(job==YardJob.Rinse?3.1f:1.9f);
        if(job==YardJob.Rinse){
            // Cloth is bound to RightHand at +.104h across it and -.032h
            // below it. Its lower surface is another .018h lower. Press in
            // the return stroke; the near-horizontal upstroke lifts 15 mm.
            centre+=plane*new Vector3(.013f*Sin(phase),.002f+.014f*(1-Cos(phase))*.5f,
                                      .027f*Sin(phase));
            return new(centre+plane*new Vector3(-.104f*stature,.050f*stature,0),
                       centre+plane*new Vector3(.084f*stature,.043f*stature,.004f),
                       centre,plane);
        }
        if(job==YardJob.Truck){
            // These are the two rubber handles, not a generic carrying box.
            return new(centre+new Vector3(-.185f,0,0),centre+new Vector3(.185f,0,0),centre,Basis.Identity);
        }
        // Finger pivots lie proximal to the contact. A mechanic steadies the
        // small axle housing with one hand while checking the end by turning.
        return new(centre+new Vector3(-.067f,.008f+.013f*Cos(phase),.010f*Sin(phase)),
                   centre+new Vector3(.079f,.010f,0),centre,Basis.Identity);
    }

    public float PoseYardWork(YardJob job,Vector3 centre,float crossSlope,float seconds)
    {
        var ordinary=job==YardJob.Rinse?Activity.Fold:job==YardJob.Hub?Activity.Crouch:Activity.Stand;
        Pose(ordinary,seconds);
        var grips=YardContacts(job,centre,crossSlope,seconds,h);
        // Retain a healthy buffer from the fully straight elbow. A lower
        // work surface is reached by flexing knees, hips and shoulders.
        float targetY=(grips.Right.Y+grips.Left.Y)*.5f;
        float lean=job==YardJob.Truck?.39f:job==YardJob.Hub?.83f:.75f;
        float targetFromShoulder=job==YardJob.Truck?.155f:.140f;
        float chestY=(hip+.077f)*h;
        float localShoulder=(shoulder-.018f)*h;
        float currentShoulder=chestY+Cos(lean)*(localShoulder-chestY);
        float drop=Clamp(currentShoulder-targetY-targetFromShoulder,0,2*stride*h*.75f);
        float bend=Acos(Clamp(1-drop/(2*stride*h),.24f,1));
        Turn(root,0);Turn(chest,lean);Turn(head,-lean*.84f+.12f);
        for(int i=0;i<2;i++){Turn(thighs[i],-bend);Turn(shins[i],2*bend);Turn(feet[i],-bend);}
        Rig.SetBonePosePosition(root,joints[root]-Vector3.Up*drop);
        float result=Max(ReachYard(0,grips.Right),ReachYard(1,grips.Left));
        // Horizontal palm data are meaningful for the actual bound linen.
        // Bare hands keep the more natural final forearm orientation.
        if(job==YardJob.Rinse){
            SetYardBasis(hands[0],grips.Plane.GetRotationQuaternion());
            SetYardBasis(hands[1],grips.Plane.GetRotationQuaternion());
        }
        return result;
    }

    private void SetYardBasis(int joint,Quaternion global){
        var parentBasis=Rig.GetBoneGlobalPose(Rig.GetBoneParent(joint)).Basis.GetRotationQuaternion();
        Rig.SetBonePoseRotation(joint,(parentBasis.Inverse()*global).Normalized());
    }
    private void AimYard(int joint,int childJoint,Vector3 end){
        var o=Rig.GetBoneGlobalPose(joint);
        var a=(Rig.GetBoneGlobalPose(childJoint).Origin-o.Origin).Normalized();
        var b=(end-o.Origin).Normalized();
        if(a.Dot(b)>.9999998f)return;
        SetYardBasis(joint,(new Quaternion(a,b)*o.Basis.GetRotationQuaternion()).Normalized());
    }
    private float ReachYard(int i,Vector3 wanted)
    {
        int shoulderId=arms[i],elbowId=elbows[i],handId=hands[i];
        Vector3 a=Rig.GetBoneGlobalPose(shoulderId).Origin;
        float first=(joints[elbowId]-joints[shoulderId]).Length();
        float second=(joints[handId]-joints[elbowId]).Length();
        Vector3 t=(wanted-a).Normalized();
        float d=Clamp(a.DistanceTo(wanted),Abs(first-second)+.003f,first+second-.003f);
        // Elbows bend out from the rib cage, and slightly behind the wrist.
        var p=new Vector3(i==0?-.79f:.79f,-.62f,-.27f);
        Vector3 outward=p-t*p.Dot(t);
        if(outward.LengthSquared()<.001f)outward=Vector3.Up-t*t.Y;
        outward=outward.Normalized();
        float along=(first*first+d*d-second*second)/(2*d);
        float away=Sqrt(Max(0,first*first-along*along));
        AimYard(shoulderId,elbowId,a+t*along+outward*away);
        AimYard(elbowId,handId,a+t*d);
        return Rig.GetBoneGlobalPose(handId).Origin.DistanceTo(wanted);
    }
}
