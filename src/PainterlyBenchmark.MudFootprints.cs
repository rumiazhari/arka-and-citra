using Godot;
using System;
using ArkaAndCitra.Population;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private const int MudFootprintLimit=64;
    private const float MudFootprintLifetime=20f,MudFootprintHold=13f;

    private sealed class MudShoeMark(MeshInstance3D node,StandardMaterial3D material)
    {
        public readonly MeshInstance3D Node=node;
        public readonly StandardMaterial3D Material=material;
        public float Age,Opacity;
    }

    private readonly MudShoeMark?[] mudShoeMarks=new MudShoeMark?[MudFootprintLimit];
    private Node3D? mudShoeRoot;
    private ArrayMesh? mudRightSole,mudLeftSole;
    private int mudShoeCursor,previousMudStance=-1,mudRightBone=-1,mudLeftBone=-1;
    private Figure? mudShoeActor;
    private float mudStrideTravel;
    private long mudPrintOrdinal;

    // Simple segmented heel and forefoot: mirrored toe asymmetry, genuine
    // gaps for treads, soft alpha edges. The geometry is shared by every mark.
    private static ArrayMesh MudSole(bool left){
        using var tool=new SurfaceTool();
        tool.Begin(Godot.Mesh.PrimitiveType.Triangles);
        (float z,float half)[] profile=[
            (-.127f,.021f),(-.116f,.033f),(-.086f,.038f),(-.055f,.035f),
            (-.032f,.029f),(-.006f,.029f),(.025f,.041f),(.056f,.049f),
            (.089f,.049f),(.112f,.041f),(.132f,.027f),(.142f,.010f)
        ];
        Vector3 At(float u,float z){
            int i=1;
            while(i<profile.Length-1&&profile[i].z<z)i++;
            var a=profile[i-1];var b=profile[i];
            float width=Mathf.Lerp(a.half,b.half,Mathf.Clamp((z-a.z)/(b.z-a.z),0,1));
            float arch=(left?1f:-1f)*(.0065f*Mathf.SmoothStep(.019f,.115f,z)
                                      -.0033f*Mathf.SmoothStep(-.082f,.004f,z));
            return new Vector3(arch+u*width,0,z);
        }
        void V(Vector3 p,float opacity){
            tool.SetNormal(Vector3.Up);
            tool.SetColor(new Color(1,1,1,opacity));
            tool.AddVertex(p);
        }
        void Lug(float z,float length,float a,float b,float bend,float strength){
            // Triangulate to an opaque centre and a thin, semitransparent edge.
            var p=At(a,z-bend);var q=At(b,z+bend);
            var r=At(b,z+length+bend);var s=At(a,z+length-bend);
            var m=(p+q+r+s)*.25f;
            var bb=p.Lerp(m,.24f);var cc=q.Lerp(m,.24f);
            var dd=r.Lerp(m,.24f);var ee=s.Lerp(m,.24f);
            void Edge(Vector3 x,Vector3 y,Vector3 ix,Vector3 iy){
                V(x,0);V(ix,strength);V(y,0);
                V(y,0);V(ix,strength);V(iy,strength);
            }
            Edge(p,q,bb,cc);Edge(q,r,cc,dd);Edge(r,s,dd,ee);Edge(s,p,ee,bb);
            V(bb,strength);V(ee,strength);V(cc,strength);
            V(cc,strength);V(ee,strength);V(dd,strength);
        }
        for(int i=0;i<5;i++){
            float z=-.125f+i*.0188f;
            Lug(z,.0147f,-.98f,-.08f,.0015f,.76f);
            Lug(z,.0147f,.02f,.99f,-.0014f,.85f);
        }
        Lug(-.023f,.016f,-.65f,.68f,0,.68f);
        float sign=left?1:-1;
        for(int i=0;i<7;i++){
            float z=.005f+i*.0185f;
            Lug(z,.0135f,-.99f,-.065f,sign*.0024f,.84f);
            Lug(z,.0135f,.045f,.99f,-sign*.0023f,.90f);
        }
        return tool.Commit();
    }

    // Direct physical deposition, usable by headless QA. A navigation point
    // alone cannot stamp anything: use the real static collider and its normal.
    private bool TryMudFootprint(Vector3 sole,Vector3 shoeForward,bool left,float stature=1.65f){
        if(!sole.IsFinite()||!shoeForward.IsFinite()||!float.IsFinite(stature))return false;
        var space=GetWorld3D().DirectSpaceState;
        using var ray=PhysicsRayQueryParameters3D.Create(sole+Vector3.Up*.19f,sole-Vector3.Up*.23f,1);
        var hit=space.IntersectRay(ray);
        if(hit.Count==0||hit["collider"].AsGodotObject() is not StaticBody3D)return false;
        var contact=hit["position"].AsVector3();
        var normal=hit["normal"].AsVector3().Normalized();
        float rise=contact.Y-sole.Y;
        if(normal.Y<.66f||rise is < -.17f or > .15f||
            ClassifyGround(contact,out float moisture,out float surfaceY)!=GroundKind.Mud||!float.IsFinite(moisture)||moisture<.5f)
            return false;
        var front=shoeForward-normal*shoeForward.Dot(normal);
        if(front.LengthSquared()<.00001f)return false;
        front=front.Normalized();
        var right=normal.Cross(front).Normalized();
        float scale=Mathf.Clamp(stature/1.65f,.64f,1.30f);
        var basis=new Basis(right*scale,normal,front*scale);
        var mesh=left?(mudLeftSole??=MudSole(true)):(mudRightSole??=MudSole(false));
        int slot=mudShoeCursor;
        mudShoeCursor=(mudShoeCursor+1)%MudFootprintLimit;
        if(mudShoeRoot is null){
            mudShoeRoot=new Node3D{Name="MudShoeMarks"};
            world.AddChild(mudShoeRoot);
        }
        var mark=mudShoeMarks[slot];
        if(mark is null){
            var ink=new StandardMaterial3D{
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                VertexColorUseAsAlbedo=true,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                Roughness=.92f
            };
            var node=new MeshInstance3D{
                Name=$"Tread-{slot:00}",Visible=false,MaterialOverride=ink,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
            };
            mudShoeRoot.AddChild(node);
            mark=mudShoeMarks[slot]=new MudShoeMark(node,ink);
        }
        mark.Age=0;
        mark.Opacity=Mathf.Lerp(.70f,.91f,Mathf.Clamp((moisture-.5f)*2f,0,1));
        mark.Node.Mesh=mesh;
        // Lift along the physical normal, not world Y. Never add collision.
        var draw=new Vector3(contact.X,Mathf.Max(contact.Y,surfaceY),contact.Z)+normal*.007f;
        mark.Node.GlobalTransform=new Transform3D(basis,draw);
        mark.Node.SetMeta("left",left);
        mark.Node.SetMeta("contact",contact);
        mark.Node.SetMeta("normal",normal);
        mark.Node.SetMeta("serial",++mudPrintOrdinal);
        mark.Material.AlbedoColor=new Color(.070f,.047f,.030f,mark.Opacity);
        mark.Node.Visible=true;
        return true;
    }

    private void AdvanceMudFootprintAge(float seconds){
        if(!float.IsFinite(seconds)||seconds<=0)return;
        foreach(var mark in mudShoeMarks){
            if(mark is null||!mark.Node.Visible)continue;
            mark.Age+=seconds;
            if(mark.Age>=MudFootprintLifetime){mark.Node.Visible=false;continue;}
            if(mark.Age>MudFootprintHold){
                float life=1f-Mathf.SmoothStep(MudFootprintHold,MudFootprintLifetime,mark.Age);
                mark.Material.AlbedoColor=new Color(.070f,.047f,.030f,mark.Opacity*life);
            }
        }
    }

    private void ClearMudFootprints(){
        foreach(var mark in mudShoeMarks)if(mark!=null)mark.Node.Visible=false;
        mudShoeCursor=0;
        previousMudStance=-1;
        mudStrideTravel=0f;
    }

    private void UpdateMudFootprints(float elapsed,float horizontalMotion,Vector3 actualMotion){
        AdvanceMudFootprintAge(elapsed);
        if(walker is not Figure actor||!walker.IsOnFloor()||horizontalMotion>.32f){
            // No contact if airborne or discontinuously relocated by review.
            previousMudStance=-1;mudStrideTravel=0;return;
        }
        if(horizontalMotion<.0015f)return; // stop/slide-in-place cannot draw tracks
        if(mudShoeActor!=actor){
            mudShoeActor=actor;
            mudRightBone=actor.Rig.FindBone("RightFoot");
            mudLeftBone=actor.Rig.FindBone("LeftFoot");
            previousMudStance=-1;
            mudStrideTravel=0;
        }
        if(mudRightBone<0||mudLeftBone<0)return;
        Transform3D Shoe(int index)=>actor.Rig.GlobalTransform*actor.Rig.GetBoneGlobalPose(index);
        Vector3 Sole(Transform3D shoe)=>shoe.Origin+(.034f*shoe.Basis.Z-.045f*shoe.Basis.Y)*actor.Person.Height;
        var right=Shoe(mudRightBone);var left=Shoe(mudLeftBone);
        Vector3 a=Sole(right),b=Sole(left);
        // Match the biped's actual lower shoe, with a small stance deadband;
        // even a painted step on dry material consumes that contact event.
        mudStrideTravel+=horizontalMotion;
        if(Mathf.Abs(a.Y-b.Y)<.002f)return;
        int support=a.Y<b.Y?0:1;
        if(previousMudStance<0){previousMudStance=support;mudStrideTravel=0;return;}
        if(support==previousMudStance||mudStrideTravel<.27f)return;
        previousMudStance=support;
        mudStrideTravel=0;
        var facing=support==0?right.Basis.Z:left.Basis.Z;
        if(facing.LengthSquared()<.001f)facing=actualMotion;
        TryMudFootprint(support==0?a:b,facing,support==1,actor.Person.Height);
    }
}
