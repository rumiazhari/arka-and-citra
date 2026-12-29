using System;
using System.Linq;
using System.Collections.Generic;
using ArkaAndCitra.Population;
using Godot;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // No runtime mesh reads: these dimensions come directly from the resident
    // pattern. Figure.Pose(Sit) rotates the thighs 90 degrees, placing the
    // rear upper-thigh fabric ~.063 stature below the seated hip. A loose
    // skirt hangs farther *in front* of the support, not under the pelvis.
    private static float KAV2SeatSupport(Resident p){
        float hip=p.Age>0&&p.Age<13?.475f:.509f;
        float stride=(hip-.045f)*.5f;
        return p.Height*(hip-stride-.063f);
    }
    private Vector3 KAV2StationRoot(KAV2ActivitySlot slot,Figure actor)=>slot.Pose!=Activity.Sit?
        GroundAt(slot.RenderP,.076f):new(slot.RenderP.X,slot.SeatTop-KAV2SeatSupport(actor.Person),slot.RenderP.Y);

    // Offline QA: skin the real lower-body mesh in its seated pose. Restrict
    // to the seat support area, not ankles/knees that extend beyond its lip.
    private static float KAV2MeasuredSeat(Figure figure){
        figure.Pose(Activity.Sit,0);
        float low=float.MaxValue;
        foreach(var part in figure.Rig.GetChildren().OfType<MeshInstance3D>()
            .Where(m=>m.Name.ToString()=="LegsAndShoes")){
            using var arrays=part.Mesh.SurfaceGetArrays(0);
            var p=arrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
            var bones=arrays[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array();
            var weights=arrays[(int)Godot.Mesh.ArrayType.Weights].AsFloat32Array();
            var pose=new Transform3D[part.Skin.GetBindCount()];
            for(int j=0;j<pose.Length;j++)
                pose[j]=figure.Rig.GetBoneGlobalPose(part.Skin.GetBindBone(j))*part.Skin.GetBindPose(j);
            for(int i=0;i<p.Length;i++){
                Vector3 v=Vector3.Zero;
                for(int j=0;j<4;j++)if(weights[i*4+j]>0)
                    v+=(pose[bones[i*4+j]]*p[i])*weights[i*4+j];
                if(Mathf.Abs(v.X)<.238f && v.Z>-.158f && v.Z<.118f && v.Y>figure.Person.Height*.112f)
                    low=Mathf.Min(low,v.Y);
            }
        }
        // Hanging cloth has no skin weights: sample the drape itself.
        var k=figure.KerangkaKini();
        foreach(var l in figure.Lapisan)for(int s=0;s<=40;s++)for(int a=0;a<64;a++){
            var v=Kain.Titik(k,l,a*Mathf.Tau/64,l.Ujung*s/40f);
            if(Mathf.Abs(v.X)<.238f && v.Z>-.158f && v.Z<.118f && v.Y>figure.Person.Height*.112f)low=Mathf.Min(low,v.Y);
        }
        return low;
    }
    private void KAV2CheckBenches()
    {
        var seats=kav2ActivitySlots.Where(t=>t.Pose==Activity.Sit).ToList();
        if(seats.Count<9 || seats.Any(t=>t.P.DistanceTo(t.RenderP)<.46f || !KADensityClear(t.P) || KADensityClear(t.RenderP)))
            throw new InvalidOperationException("KAV2 posisi duduk bukan di bangku/ambang aman");
        int count=0;float maxContact=0,maxToeLift=0;var seen=new HashSet<int>();
        foreach(var n in neighbours){
            var actor=n.Actor;if(!seen.Add(actor.Person.Id))continue;
            var s=seats[count%seats.Count];
            var rootAt=KAV2StationRoot(s,actor);float measured=KAV2MeasuredSeat(actor);
            actor.Pose(Activity.Stand,0);
            float error=Mathf.Abs(rootAt.Y+measured-s.SeatTop);
            maxContact=Mathf.Max(maxContact,error);
            maxToeLift=Mathf.Max(maxToeLift,rootAt.Y-Grade(s.RenderP)-.066f);
            if(error>.022f || !float.IsFinite(error))
                throw new InvalidOperationException($"KAV2 alih tinggi duduk {actor.Person.Name}: selisih {error:F4} model {measured:F4}");
            count++;
        }
        GD.Print($"KAV2BENCHES bangku={seats.Count} warga={count} celah_maks={maxContact:F4} " +
            $"angkat_kaki_maks={maxToeLift:F3} masuk=aman");
    }
}
