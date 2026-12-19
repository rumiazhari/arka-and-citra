using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Only back/side roofs with a neighbouring *real outer gutter seam*, right
    // underneath an unoccupied jamb, get a roof-to-street connection. In all
    // other cases the ordinary projecting zinc drip edge remains unchanged.
    private readonly record struct KAV2RoofOutlet(float X,Vector3 Lip,float Low,float High);
    private readonly Dictionary<(int,int),KAV2RoofOutlet?> kav2RoofOutlets=new();
    private KAV2RoofOutlet? KAV2RoofOutletFor(Persil home,KAV2LaneBay q){
        if(!q.Active || q.Edge==0 || kaDrainRunCount==0)return null;
        var key=(home.Key,q.Edge);
        if(kav2RoofOutlets.TryGetValue(key,out var old))return old;
        float left=Max(q.EL+.07f,-q.Half+.235f),right=Min(q.ER-.07f,q.Half-.235f);
        KAV2RoofOutlet? best=null;float bestCost=float.MaxValue;
        foreach(int sign in new[]{-1,1}){
            float a=sign<0?left:Max(left,q.R+.105f),b=sign<0?Min(right,q.L-.105f):right;
            if(b<a)continue;
            int n=Math.Max(1,(int)Ceiling((b-a)/.12f));
            for(int i=0;i<=n;i++){
                float x=Mathf.Lerp(a,b,(float)i/n);
                var anchor=q.At(x,.063f);
                if(!KAV2TryFindDrainLip(anchor,.098f,out var lip))continue;
                var hit=new Vector2(lip.X,lip.Z);var rel=hit-q.At(x,0);
                float forward=rel.Dot(q.Normal),across=Abs(rel.Dot(q.Along));
                // No conduit over the footway. Entire vertical and terminal
                // piece stays inside the 0.14-m wall skirt, outside the opening.
                if(forward<.045f || forward>.107f || across>.034f)continue;
                var end=hit-q.Mid;float e=end.Dot(q.Along);
                if(e>q.L-.080f && e<q.R+.080f || Abs(e)>q.Half-.187f)continue;
                // The water feature is really the tagged gutter, not a distant
                // opposite curb or a crossing lane sloping under our target.
                float grade=Grade(hit);
                if(Abs(lip.Y-(grade+.038f))>.020f)continue;
                float leftSpan=x-q.EL,rightSpan=q.ER-x;
                float low=q.Eave-.103f,high=low+Max(leftSpan,rightSpan)*.009f;
                // Gutter bed remains below the lip along the entire eave.
                float floor=Max(Grade(q.At(x,.063f)),Grade(q.At(x,q.Z)));
                if(high>q.Eave-.055f || Grade(home.Door)+.078f+low-.128f-.035f-floor<2.26f)continue;
                float cost=across+1.8f*Abs(forward-.067f)+.011f*Min(leftSpan,rightSpan);
                if(cost<bestCost){bestCost=cost;best=new(x,lip,low,high);}
            }
        }
        return kav2RoofOutlets[key]=best;
    }

    private static void KAV2RoofDrainMesh(KAV2LaneBay q,KAV2RoofOutlet o,float baseY,bool detail,Joinery metal){
        var mesh=metal.Shape;
        Vector3 P(float x,float y,float z){var a=q.At(x,z);return new(a.X,baseY+y,a.Y);}
        float x=o.X,z=q.Z,start=q.EL+.022f,end=q.ER-.022f;
        float Bed(float along)=>o.Low+Abs(along-x)*.009f;
        Vector3 S(float along,float dz,float dy)=>P(along,Bed(along)+dy,z+dz);
        Color galv=new("#9aa99f"),inside=new("#838f83");
        void Run(float a,float b){
            if(b-a<.008f)return;
            // Folded U section tucked below the original drip edge. A little
            // opening at the low point, rather than a closed seal into a pipe.
            mesh.Runoff=.8f;
            mesh.FlatQuad(S(a,-.065f,.043f),S(b,-.065f,.043f),S(b,-.044f,0),S(a,-.044f,0),galv);
            mesh.FlatQuad(S(a,-.044f,0),S(b,-.044f,0),S(b,.001f,0),S(a,.001f,0),inside);
            mesh.FlatQuad(S(a,.001f,0),S(b,.001f,0),S(b,.021f,.048f),S(a,.021f,.048f),galv);
        }
        float save=mesh.Runoff;
        Run(start,x-.028f);Run(x+.028f,end);
        // Collar inlet matches the transverse gap and connects physically to
        // the rain head, with no invisible detached horizontal segment.
        mesh.Runoff=.83f;
        foreach(float along in new[]{x-.028f,x+.028f}){
            mesh.FlatQuad(S(along,-.054f,.021f),S(along,.015f,.021f),
                S(along,.007f,-.025f),S(along,-.044f,-.025f),inside);
        }
        mesh.Runoff=save;
        Vector3 top=P(x,o.Low-.012f,z-.022f);
        Vector3 bend=P(x,o.Low-.095f,z-.027f);
        Vector3 wall=P(x,o.Low-.128f,.063f);
        Vector3 nearGround=P(x,o.Lip.Y-baseY+.18f,.063f);
        Vector3 endTip=o.Lip+Vector3.Up*.052f;
        // Broad horizontal return is overhead; the only low part is clipped
        // to a jamb and ends in the real wet seam. No floor obstacle is added.
        mesh.Tube([top,bend,wall,nearGround,endTip],
            [.041f,.033f,.033f,.033f,.033f],new("#7b897e"),detail?7:5,0);
        if(detail){
            float lipY=o.Lip.Y-baseY;
            foreach(float y in new[]{lipY+.32f,(lipY+o.Low)*.55f,o.Low-.235f}){
                metal.Beam(P(x,y-.016f,.064f),P(x,y+.016f,.064f),.041f,"#58665e",7);
                metal.Beam(P(x,y,.002f),P(x,y,.056f),.014f,"#626b5f",5);
            }
        }
    }
    private void KAV2FitRoofDrain(Persil h,KAV2LaneBay q,float baseY,bool detail,Joinery metal){
        if(KAV2RoofOutletFor(h,q) is {} o)KAV2RoofDrainMesh(q,o,baseY,detail,metal);
    }
    private void KAV2CheckRoofDrains(){
        int ready=0,trials=0,wet=0,meshCount=0;float maxReach=0,maxError=0,minHead=9;
        var wards=new int[10];
        foreach(var h in parcels){
            foreach(var q in KAV2SideBaysFor(h)){
                if(!q.Active)continue;trials++;
                if(KAV2RoofOutletFor(h,q) is not {} outlet)continue;
                var lip=outlet.Lip;var hit=new Vector2(lip.X,lip.Z);
                if(!KAV2TryFindDrainLip(hit,.003f,out var actual))throw new InvalidOperationException("Talang tidak punya penerima");
                float err=lip.DistanceTo(actual);maxError=Max(maxError,err);
                var rel=hit-q.At(outlet.X,0);float f=rel.Dot(q.Normal),a=rel.Dot(q.Along);
                if(q.Edge==0 || f<.045f-.001f || f>.107f+.001f || Abs(a)>.035f ||
                  (outlet.X>q.L-.104f && outlet.X<q.R+.104f) || err>.005f)
                    throw new InvalidOperationException("Talang memotong ambang");
                ready++;wards[h.RW]++;maxReach=Max(maxReach,f+.033f);
                float baseY=Grade(h.Door)+.078f;
                float highestFloor=Max(Grade(q.At(outlet.X,.063f)),Grade(q.At(outlet.X,q.Z)));
                minHead=Min(minHead,baseY+outlet.Low-.128f-.035f-highestFloor);
                if(meshCount>=12)continue;
                foreach(bool detail in new[]{false,true}){
                    var j=new Joinery();KAV2RoofDrainMesh(q,outlet,baseY,detail,j);
                    if(j.Shape.Runoff!=0)throw new InvalidOperationException("Penanda talang bocor ke trim");
                    using var mesh=j.Shape.Finish();
                    var arrays=mesh.SurfaceGetArrays(0);
                    var verts=arrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                    var uv2=arrays[(int)Godot.Mesh.ArrayType.TexUV2].AsVector2Array();
                    if(!Array.Exists(uv2,v=>v.Y>.7f) || !Array.Exists(uv2,v=>v.Y==0) || verts.Length<90)
                        throw new InvalidOperationException("Mesh talang tidak berisi pipa kering dan pengumpul hujan");
                    // End cap (not a ground-level pipe across the gang) must be
                    // emitted in both distance tiers over the same real receiver.
                    if(verts.Min(p=>p.DistanceTo(lip+Vector3.Up*.052f))>.003f)
                        throw new InvalidOperationException("Cerat pipa meleset dari saluran");
                    wet+=Array.FindAll(uv2,v=>v.Y>.7f).Length;meshCount++;
                }
            }
        }
        if(trials<1000 || ready<1 || ready>=trials || minHead<2.259f || meshCount<2)
            throw new InvalidOperationException($"Audit talang kosong/rendah {ready}/{trials}/{minHead}");
        GD.Print($"KAV2_TALANG sisi_lama={trials} tersambung={ready} mesh={meshCount} vertex_air_hujan={wet} batas_bibir_m={maxReach:F3} salah_tujuan_m={maxError:F4} tinggi_bebas_m={minHead:F2} RW={string.Join(',',wards)}");
    }
}
