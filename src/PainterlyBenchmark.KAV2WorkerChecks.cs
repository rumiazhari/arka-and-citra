using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArkaAndCitra.Population;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Smoke runs separately from heavy rendering. No mesh CPU reads during
    // gameplay. This probes real skinned vertices, not author estimates.
    private sealed class KAV2SkinProbe
    {
        private readonly MeshInstance3D mi;
        private readonly Vector3[] pts;
        private readonly int[] bones;
        private readonly float[] weights;
        public KAV2SkinProbe(MeshInstance3D source){
            mi=source;using var arr=source.Mesh.SurfaceGetArrays(0);
            pts=arr[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
            bones=arr[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array();weights=arr[(int)Godot.Mesh.ArrayType.Weights].AsFloat32Array();
        }
        public float BottomDistance(Figure actor,Vector3 centre,Vector3 norm){
            var xf=new Transform3D[mi.Skin.GetBindCount()];
            for(int i=0;i<xf.Length;i++)xf[i]=actor.Rig.GetBoneGlobalPose(mi.Skin.GetBindBone(i))*mi.Skin.GetBindPose(i);
            float closest=float.PositiveInfinity;
            for(int v=0;v<pts.Length;v++){
                Vector3 p=Vector3.Zero;
                for(int j=0;j<4;j++)if(weights[v*4+j]>.0001f)p+=(xf[bones[v*4+j]]*pts[v])*weights[v*4+j];
                closest=Mathf.Min(closest,(p-centre).Dot(norm));
            }
            return closest;
        }
    }

    // Vertical probe of the *published, transformed mesh triangles*, not
    // an idealized equation. Signed metres above the desired task plane.
    private static float KAV2NearestRealFace(Node3D node,Vector3 point)
    {
        float best=float.PositiveInfinity;
        foreach(var mi in node.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
            .Concat(node is MeshInstance3D own?[own]:Array.Empty<MeshInstance3D>())){
            var xf=mi.GlobalTransform;var faces=mi.Mesh.GetFaces();
            for(int i=0;i<faces.Length;i+=3){
                Vector3 a=xf*faces[i],b=xf*faces[i+1],c=xf*faces[i+2];
                if(point.X<Mathf.Min(a.X,Mathf.Min(b.X,c.X))-.0001f ||
                   point.X>Mathf.Max(a.X,Mathf.Max(b.X,c.X))+.0001f ||
                   point.Z<Mathf.Min(a.Z,Mathf.Min(b.Z,c.Z))-.0001f ||
                   point.Z>Mathf.Max(a.Z,Mathf.Max(b.Z,c.Z))+.0001f)continue;
                var ab=new Vector2(b.X-a.X,b.Z-a.Z);var ac=new Vector2(c.X-a.X,c.Z-a.Z);
                float denom=ab.Cross(ac);if(Mathf.Abs(denom)<1e-8f)continue;
                var ap=new Vector2(point.X-a.X,point.Z-a.Z);
                float u=ap.Cross(ac)/denom,v=ab.Cross(ap)/denom;
                if(u<-.0002f || v<-.0002f || u+v>1.0002f)continue;
                float diff=a.Y+(b.Y-a.Y)*u+(c.Y-a.Y)*v-point.Y;
                if(Mathf.Abs(diff)<Mathf.Abs(best))best=diff;
            }
        }
        return best;
    }
    private float KAV2ProbeBuiltWork(KAV2ActivitySlot s)
    {
        var w=s.Work!;var side=s.Face.Orthogonal();
        Vector3 X(float x)=> w.Centre+new Vector3(side.X*x,0,side.Y*x);
        Node3D shape;
        if(kav2Courts.TryGetValue(s.YardId,out var c))
            shape=w.Job==YardJob.Rinse?c.Root!.GetNode<Node3D>("TatakanKeramikMiring"):c.Root!;
        else shape=kav2BridgeUses.Single(x=>x.Yard==s.YardId).Root!;
        float[] offsets=w.Job==YardJob.Truck?[-.185f,.185f]:w.Job==YardJob.Hub?[-.067f,.079f]:[0];
        float max=0;foreach(var dx in offsets){
            float err=Mathf.Abs(KAV2NearestRealFace(shape,X(dx)));max=Mathf.Max(max,err);
            if(!float.IsFinite(err)||err>(w.Job==YardJob.Rinse?.007f:.028f))
                throw new InvalidOperationException($"KAV2 tangan tidak menyentuh mesh sungguhan {s.YardId}, {dx:F3}: {err:F4}");
        }
        return max;
    }

    private async void KAV2CheckWorkRigs()
    {
        try{
            LeaveHouse();
            var group=kav2ActivitySlots.Where(s=>s.Work!=null).ToArray();
            if(group.Length!=28 || group.Select(s=>s.P).Distinct().Count()!=28)
                throw new InvalidOperationException($"KAV2 posisi tugas ganda/hilang {group.Length}");
            var figures=neighbours.Select(n=>n.Actor).DistinctBy(f=>f.Person.Id).OrderBy(f=>f.Person.Height).ToArray();
            int admitted=0,kids=0,presses=0,rigCases=0;
            float maxHand=0,maxFoot=0,bestContact=1,worstContact=0,actualFixture=0;
            var seen=new HashSet<(int,float)>();
            long workTicks=0;
            foreach(var slot in group){
                var w=slot.Work!;
                if(!KADensityClear(slot.P))throw new InvalidOperationException($"KAV2 pekerja membentur perabot {slot.YardId}");
                bool dynamicWitness=slot.YardId is 1833 or 16578 or 376 or 861;
                if(dynamicWitness){
                    var start=kav2Courts.TryGetValue(slot.YardId,out var c)?c.Seed.Toward:KAV2BridgeSeed(slot.YardId)!.To;
                    feet=start;lastBlock=new(-500,-500);StreamKota();
                    if(!StrideKota(slot.P-feet)||feet.DistanceTo(slot.P)>.004f||
                       !StrideKota(start-feet)||feet.DistanceTo(start)>.004f)
                        throw new InvalidOperationException($"KAV2 jalan posisi kerja tidak tersambung {slot.YardId}");
                    actualFixture=Mathf.Max(actualFixture,KAV2ProbeBuiltWork(slot));
                }
                // All four independently modelled hardware shapes are tested against every
                // unique resident profile. For other boards test the shortest/tallest
                // eligible and a medium-size body: survey radius/lateral slope matter.
                var eligible=figures.Where(a=>KAV2CanWorkHere(slot,a)).ToArray();
                if(eligible.Length<3||figures.Any(a=>a.Person.Age is >0 and <13 && KAV2CanWorkHere(slot,a)))
                    throw new InvalidOperationException($"KAV2 kecocokan tinggi salah {slot.YardId}");
                admitted+=eligible.Length;kids+=figures.Length-eligible.Length;
                var samples=dynamicWitness?eligible: new[]{eligible[0],eligible[eligible.Length/2],eligible[^1]};
                foreach(var a in samples){
                    a.Position=KAV2StationRoot(slot,a);a.Rotation=new(0,Mathf.Atan2(slot.Face.X,slot.Face.Y),0);
                    var target=a.ToLocal(w.Centre);
                    var clothProbe=w.Job==YardJob.Rinse?new KAV2SkinProbe(a.Rig.GetNode<MeshInstance3D>("Linen")):null;
                    float minContact=1;
                    for(int i=0;i<6;i++){
                        float seconds=i*.37f;
                        var desired=Figure.YardContacts(w.Job,target,w.Slope,seconds,a.Person.Height);
                        long ti=System.Diagnostics.Stopwatch.GetTimestamp();
                        float miss=KAV2PoseStation(slot,a,seconds);
                        workTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-ti;
                        float miss2=Mathf.Max(a.Rig.GetBoneGlobalPose(a.Rig.FindBone("RightHand")).Origin.DistanceTo(desired.Right),
                            a.Rig.GetBoneGlobalPose(a.Rig.FindBone("LeftHand")).Origin.DistanceTo(desired.Left));
                        maxHand=Mathf.Max(maxHand,Mathf.Max(miss,miss2));
                        if(!float.IsFinite(miss)||!float.IsFinite(miss2)||miss>.011f||miss2>.011f)
                            throw new InvalidOperationException($"KAV2 tangan tidak sampai lahan={slot.YardId} tugas={w.Job} pusat={target} tinggi={a.Person.Height:F2} detik={seconds:F2} meleset={miss:F3}/{miss2:F3}");
                        foreach(var foot in new[]{"RightFoot","LeftFoot"}){
                            int n=a.Rig.FindBone(foot);float y=a.Rig.GetBoneGlobalPose(n).Origin.Y;
                            float diff=Mathf.Abs(y-.045f*a.Person.Height);
                            maxFoot=Mathf.Max(maxFoot,diff);if(!float.IsFinite(diff)||diff>.004f)throw new InvalidOperationException($"KAV2 kaki mengambang {slot.YardId} {a.Person.Name}: {diff}");
                        }
                        if(clothProbe!=null){
                            float low=clothProbe.BottomDistance(a,target,desired.Plane.Y.Normalized());
                            minContact=Mathf.Min(minContact,low);
                            if(!float.IsFinite(low)||low<-.009f || low>.032f)throw new InvalidOperationException($"KAV2 kain tidak menapak {slot.YardId} {a.Person.Name} {low:F3}");
                        }
                        rigCases++;
                    }
                    if(clothProbe!=null){bestContact=Mathf.Min(bestContact,minContact);worstContact=Mathf.Max(worstContact,minContact);presses++;}
                    seen.Add((a.Person.Id,a.Person.Height));a.Pose(Activity.Stand,0);
                }
                if(dynamicWitness){
                    GD.Print($"KAV2WORKMARK lahan={slot.YardId} tugas={w.Job} warga={samples.Length} jalan=pp");
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            if(seen.Count<15||presses<40||kids==0||worstContact>.010f)throw new InvalidOperationException($"KAV2 liputan tubuh/kain kurang {seen.Count} {presses} {kids}, tepi kain={worstContact}");
            double us=1e6*workTicks/System.Diagnostics.Stopwatch.Frequency/rigCases;
            GD.Print($"KAV2WORKRIG stasiun={group.Length} profil={seen.Count} pose={rigCases} us_per_pose={us:F1} sentuh_kain={presses} tinggi_di_luar={kids} cek_pulang=4 selisih_tangan_maks={maxHand:F4} kaki_maks={maxFoot:F4} dukungan_mesh={actualFixture:F4} kain_terdekat={bestContact:F4}..{worstContact:F4}");
            GetTree().Quit();
        }catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
