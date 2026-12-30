using Godot;
namespace ArkaAndCitra.Population;

// From one activity to the next: remember how the body is held now, then let
// the next pose take over bone by bone while the hips travel with it.
public partial class Figure
{
    private Quaternion[]? sikap;private Vector3 sikapPanggul;
    public void IngatSikap()
    {
        int n=Rig.GetBoneCount();sikap??=new Quaternion[n];
        for(int i=0;i<n;i++)sikap[i]=Rig.GetBonePoseRotation(i);
        sikapPanggul=Rig.GetBonePosePosition(root);
    }
    // Call after posing the new activity; sisa runs from 1 (old) to 0 (new).
    public void SisaSikap(float sisa)
    {
        if(sikap==null||sisa<=0)return;
        for(int i=0;i<sikap.Length;i++)Rig.SetBonePoseRotation(i,Rig.GetBonePoseRotation(i).Slerp(sikap[i],sisa));
        Rig.SetBonePosePosition(root,Rig.GetBonePosePosition(root).Lerp(sikapPanggul,sisa));
    }
}
