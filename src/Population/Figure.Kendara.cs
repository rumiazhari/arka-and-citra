using Godot;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

// Riding, falling and getting up. The caller places the pelvis; hands and
// soles are then solved onto grips, pedals, pegs or the road.
public partial class Figure
{
    // Road covered by one unit of walk phase, from the stance sweep of Pose():
    // half a cycle carries the sole 4 A l forward, with A=Ayunan.
    public float LangkahMeter => 4*Ayunan(false)*stride*h*6/Pi;
    public float Pinggul => hip*h;
    public float DudukTebal => .042f*h;

    // Pelvis at rest height, trunk leaning; limbs are solved afterwards.
    public void Menunggang(float condong,float t,float toleh=0)
    {
        SembunyikanAlat();
        Turn(root,0,0);Turn(chest,condong+.010f*Sin(t*1.9f),0,0);Turn(head,-condong*.75f,toleh);
        Panggul(hip);TanganSantai(t);
    }
    // Bring sole i to a world point; knees bend forward. Returns what is left.
    public float Pijak(int i,Vector3 world,float jinjit=0,float buka=.10f)
    {
        int s=i*2-1;
        var pelvis=Rig.GetBoneGlobalPose(root);
        var S=pelvis*(joints[thighs[i]]-joints[root]);
        var rest1=joints[shins[i]]-joints[thighs[i]];var rest2=joints[feet[i]]-joints[shins[i]];
        float a=rest1.Length(),b=rest2.Length();
        var ankle=Lokal(world)+new Vector3(0,.045f*h+.07f*h*Sin(jinjit),-.05f*h*(1-Cos(jinjit)));
        var to=ankle-S;float d=Clamp(to.Length(),Abs(a-b)+.02f,(a+b)*.9985f);var dir=to.Normalized();
        var pole=new Vector3(s*buka,.30f,1);pole=(pole-dir*pole.Dot(dir)).Normalized();
        float at=Sudut(a,b,d);var knee=S+dir*(a*Cos(at))+pole*(a*Sin(at));var end=S+dir*d;
        var g1=new Quaternion(rest1.Normalized(),(knee-S).Normalized());
        var g2=new Quaternion(rest2.Normalized(),(end-knee).Normalized());
        var parent=pelvis.Basis.GetRotationQuaternion();
        Rig.SetBonePoseRotation(thighs[i],(parent.Inverse()*g1).Normalized());
        Rig.SetBonePoseRotation(shins[i],(g1.Inverse()*g2).Normalized());
        Rig.SetBonePoseRotation(feet[i],(g2.Inverse()*Quaternion.FromEuler(new Vector3(jinjit,0,0))).Normalized());
        return end.DistanceTo(ankle);
    }
    public Vector3 Tapak(int i)
    {
        var t=Rig.GetBoneGlobalPose(feet[i]);
        return GlobalTransform*(t.Origin+t.Basis*new Vector3(0,-.045f*h,0));
    }
    // Lying loosely on the back (or front), knees a little drawn up. The node
    // itself is tipped by the caller about the heels.
    public void Terkapar(float t,float nafas=1)
    {
        SembunyikanAlat();
        Turn(root,0,0);Turn(chest,.03f*Sin(t*2.6f)*nafas,.08f,0);Turn(head,.10f,.45f);
        Panggul(hip);
        for(int i=0;i<2;i++){int s=i*2-1;
            Turn(arms[i],-.18f+.12f*i,0,s*(.62f+.35f*i));Turn(elbows[i],-.55f-.5f*i);Turn(hands[i],.2f);
            float k=i==0?.62f:.16f;Turn(thighs[i],-k*.55f,0,s*.10f);Turn(shins[i],k);Turn(feet[i],.35f);}
    }
    // Curled forward on the haunches: between lying and squatting.
    public void Meringkuk(float t)
    {
        Berdiri(1,.35f,t);
        for(int i=0;i<2;i++){Turn(arms[i],-.75f);Turn(elbows[i],-1.05f);}
        Turn(head,.25f);
    }
    public void Menunduk(float t){ Berdiri(0,.05f,t);Turn(head,.55f+.02f*Sin(t)); }
    // Uneven gait: the sore leg is unloaded early, so the trunk dips over it.
    public void Pincang(float phase)
    {
        Pose(Activity.Walk,phase);
        float s=Max(0,Sin(phase*6));Turn(chest,.16f+.10f*s,0,-.14f*s);
    }
    public void Bungkuk(float condong){ Turn(chest,condong);Turn(head,-condong*.6f); }
}
