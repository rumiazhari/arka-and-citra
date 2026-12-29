using Godot;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

// Contact poses. Hands and feet are solved analytically (two-bone law of
// cosines) so that a palm really meets the object that the solver holds.
public partial class Figure
{
    public float Tinggi => h;
    private static float Sudut(float a,float b,float d) => Acos(Clamp((a*a+d*d-b*b)/(2*a*d+1e-6f),-1,1));

    public void SembunyikanAlat(){ parcel.Visible=broom.Visible=towel.Visible=false; }

    // Planar leg: ankle at (forward, height) below a hip at the given height.
    private void Kaki(int i,float hipY,float maju,float ankleY=.045f,float buka=0)
    {
        float v=Max(.02f,hipY-ankleY),dist=Min(Sqrt(v*v+maju*maju),2*stride*.9995f);
        float half=Acos(Clamp(dist/(2*stride),0,1)),aim=Atan2(maju,v);
        float thigh=-(aim+half),knee=2*half;
        Turn(thighs[i],thigh,0,(i*2-1)*buka);Turn(shins[i],knee);Turn(feet[i],-thigh-knee);
    }
    private void Panggul(float hipY) => Rig.SetBonePosePosition(root,joints[root]+Vector3.Up*((hipY-hip)*h));
    private void TanganSantai(float t){
        for(int i=0;i<2;i++){int s=i*2-1;Turn(arms[i],.02f*Sin(t+i),0,s*.05f);Turn(elbows[i],-.24f);Turn(hands[i],.12f);}
    }
    // 0 = upright, 1 = deep squat with the heels down. Feet never leave the floor.
    public void Berdiri(float jongkok,float condong,float t)
    {
        SembunyikanAlat();
        float hipY=Lerp(hip,.215f,Clamp(jongkok,0,1));
        Turn(root,0,0);Turn(chest,condong+.012f*Sin(t*1.7f),0,0);Turn(head,-condong*.55f,0);
        for(int i=0;i<2;i++)Kaki(i,hipY,.02f+.05f*jongkok+(i==0?.035f:-.02f)*jongkok,.045f,.16f*jongkok);
        Panggul(hipY);TanganSantai(t);
    }
    // Seated with the real height of this seat; shins stay on the floor.
    public void DudukPada(float seat,float condong,float t,float bobot=1)
    {
        SembunyikanAlat();
        float target=Clamp(seat/h+.052f,.13f,hip),hipY=Lerp(hip,target,bobot);
        Turn(root,0,0);Turn(chest,condong*bobot+.014f*Sin(t*1.5f),0,0);Turn(head,-condong*.4f,0);
        for(int i=0;i<2;i++)Kaki(i,hipY,Lerp(.0f,Min(.27f,stride*1.12f),bobot)+(i==0?.02f:-.015f),.045f,.09f*bobot);
        Panggul(hipY);TanganSantai(t);
        for(int i=0;i<2;i++){Turn(arms[i],-.42f*bobot,0,(i*2-1)*.05f);Turn(elbows[i],-.24f-.55f*bobot);}
    }
    public void Melangkah(float phase,bool lari=false){ Pose(lari?Activity.Run:Activity.Walk,phase); }
    public void Menyapu(float t) => Pose(Activity.Sweep,t);

    private Vector3 Lokal(Vector3 world) => GlobalTransform.AffineInverse()*world;
    public void Lihat(Vector3 world,float w=1)
    {
        var p=Lokal(world)-new Vector3(0,.92f*h,0);
        float yaw=Clamp(Atan2(p.X,p.Z),-1.15f,1.15f),pitch=Clamp(-Atan2(p.Y,Max(.2f,new Vector2(p.X,p.Z).Length())),-.6f,.9f);
        var chestTilt=Rig.GetBonePoseRotation(chest).GetEuler().X;
        var want=Quaternion.FromEuler(new Vector3(pitch-chestTilt*.9f,yaw,0));
        Rig.SetBonePoseRotation(head,Rig.GetBonePoseRotation(head).Slerp(want,w));
    }
    public Vector3 Telapak(int i)
    {
        var t=Rig.GetBoneGlobalPose(hands[i]);
        return GlobalTransform*(t.Origin+t.Basis*new Vector3(0,-.040f*h,0));
    }
    public Vector3 Mulut()
    {
        var t=Rig.GetBoneGlobalPose(head);
        return GlobalTransform*(t.Origin+t.Basis*new Vector3(0,.052f*h,.072f*h));
    }
    public Vector3 Bahu(int i) => GlobalTransform*Rig.GetBoneGlobalPose(arms[i]).Origin;
    // Shoulder to palm with the elbow straight.
    public float Jangkauan=>((joints[elbows[0]]-joints[arms[0]]).Length()+(joints[hands[0]]-joints[elbows[0]]).Length()+.040f*h)*.998f;
    // Bring palm i to a world point. Returns the distance left over.
    public float Raih(int i,Vector3 world,float w=1)
    {
        if(w<=0)return 0;
        int s=i*2-1;
        var chestPose=Rig.GetBoneGlobalPose(chest);
        var S=chestPose*(joints[arms[i]]-joints[chest]);
        var rest1=joints[elbows[i]]-joints[arms[i]];var rest2=joints[hands[i]]-joints[elbows[i]];
        float a=rest1.Length(),b=rest2.Length()+.040f*h;
        var to=Lokal(world)-S;float d=Clamp(to.Length(),Abs(a-b)+.01f,(a+b)*.998f);var dir=to.Normalized();
        var pole=new Vector3(s*.55f,-.80f,-.42f);pole=(pole-dir*pole.Dot(dir)).Normalized();
        float at=Sudut(a,b,d);var elbow=S+dir*(a*Cos(at))+pole*(a*Sin(at));var palm=S+dir*d;
        var g1=new Quaternion(rest1.Normalized(),(elbow-S).Normalized());
        var parent=chestPose.Basis.GetRotationQuaternion();
        var g2=new Quaternion(rest2.Normalized(),(palm-elbow).Normalized());
        var l1=parent.Inverse()*g1;var l2=g1.Inverse()*g2;
        Rig.SetBonePoseRotation(arms[i],Rig.GetBonePoseRotation(arms[i]).Slerp(l1.Normalized(),w));
        Rig.SetBonePoseRotation(elbows[i],Rig.GetBonePoseRotation(elbows[i]).Slerp(l2.Normalized(),w));
        Rig.SetBonePoseRotation(hands[i],Rig.GetBonePoseRotation(hands[i]).Slerp(Quaternion.Identity,w));
        return Telapak(i).DistanceTo(world);
    }
    // Swing kick: weight on the left leg, right hip flexes through the ball.
    public void Menendang(float u,float t)
    {
        Berdiri(.06f,.10f,t);
        float swing=u<.45f?-Sin(u/.45f*Pi*.5f)*.75f:Lerp(-.75f,1.15f,SmoothStep(.45f,.72f,u))*(1-SmoothStep(.80f,1,u));
        Turn(thighs[0],-swing);Turn(shins[0],swing<0?.95f:.22f);Turn(feet[0],-.15f);
        Turn(arms[1],-.6f*swing,0,.35f);Turn(arms[0],.5f*swing,0,-.25f);Turn(chest,.12f-.10f*swing);
    }
    // Startled: a short recoil that settles again.
    public void Terkejut(float k)
    {
        Turn(chest,-.22f*k,.18f*k);
        for(int i=0;i<2;i++){int s=i*2-1;Turn(arms[i],-1.05f*k,0,s*.35f*k);Turn(elbows[i],-.24f-1.25f*k);}
    }
}
