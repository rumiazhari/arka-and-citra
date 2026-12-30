using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;

namespace ArkaAndCitra.Population;

// Local +Z is forward. Distances in the pattern are fractions of stature.
public partial class Figure : CharacterBody3D
{
    public readonly Skeleton3D Rig = new();
    public readonly NavigationAgent3D Agent = new();
    public Resident Person { get; private set; } = null!;
    public int Vertices { get; private set; }
    public Kit Outfit { get; private set; }
    public Condition Health { get; private set; }
    private readonly List<Vector3> joints = [];
    private MeshInstance3D parcel = null!, broom = null!, towel = null!;
    private int root, chest, head;
    private readonly int[] thighs = new int[2], shins = new int[2], feet = new int[2],
        arms = new int[2], elbows = new int[2], hands = new int[2];
    private float h, hip, shoulder, breadth, stride, armX, legX;
    private bool study;
    private bool child, followHips;

    public static Figure Create(Resident person, Kit kit = Kit.Everyday, Condition condition = Condition.Well,
        Busana busana = Busana.Biasa)
    {
        var actor = new Figure { Person = person, Name = person.Name, Outfit = kit, Health = condition, Wear = busana };
        actor.Construct();
        return actor;
    }

    public static Figure KulsumStudy()
    {
        var actor = new Figure { Person=Resident.All[0], Name="Kulsum", study=true };
        actor.Construct();
        return actor;
    }

    private int Joint(string name, int parent, float x, float y, float z = 0)
    {
        int id = Rig.AddBone(name);
        var center = new Vector3(x,y,z) * h;
        var offset = parent < 0 ? center : center - joints[parent];
        Rig.SetBoneParent(id, parent);
        Rig.SetBoneRest(id, new Transform3D(Basis.Identity, offset));
        joints.Add(center);
        return id;
    }

    private void Construct()
    {
        h = Person.Height;
        child = Person.Age is > 0 and < 13;
        hip = child ? .475f : .509f;
        shoulder = child ? .757f : .803f;
        stride = (hip - .045f) / 2;
        if(study) { breadth=Person.Build; armX=.1105f*breadth; legX=.059f*breadth; }
        else
        {
            // Indonesian shoulder breadth is about .25 of stature in men and
            // .24 in women, deltoids included (Chuan et al. 2010).
            Rupa=Rupa.Dari(Person,Outfit,Wear);var r=Rupa;breadth=r.Tulang*Exp(.42f*r.Isi);
            armX=(child?.0890f:r.Wanita?.0885f:.0970f)*r.Tulang*(1+.045f*r.ZBahu)*Exp(.14f*r.Isi);
            legX=(child?.0450f:r.Wanita?.0495f:.0470f)*r.Tulang*(1+.035f*r.ZPinggul)*Exp(.30f*r.Isi);
        }
        float radius = (armX + .045f) * h;
        AddChild(new CollisionShape3D { Position = Vector3.Up*h/2,
            Shape = new CapsuleShape3D { Height = h, Radius = radius } });
        Agent.Radius = radius;
        Agent.Height = h;
        AddChild(Agent);
        AddChild(Rig);
        root = Joint("Hips",-1,0,hip);
        chest = Joint("Spine",root,0,hip+.077f);
        head = Joint("Head",chest,0,shoulder+.045f);
        for (int i=0;i<2;i++)
        {
            string side = i==0 ? "Right" : "Left";
            int s = i*2-1;
            thighs[i] = Joint(side+"Thigh",root,s*legX,hip);
            shins[i] = Joint(side+"Shin",thighs[i],s*legX,hip-stride);
            feet[i] = Joint(side+"Foot",shins[i],s*legX,.045f);
            arms[i] = Joint(side+"UpperArm",chest,s*armX,shoulder-.018f);
            elbows[i] = Joint(side+"Forearm",arms[i],s*(armX+.02f),shoulder-.187f);
            hands[i] = Joint(side+"Hand",elbows[i],s*(armX+.02f),shoulder-.328f);
        }
        Rig.ResetBonePoses();
        if(study)
        {
            var mesh=GD.Load<ArrayMesh>("res://assets/population/kulsum.res");
            Rig.AddChild(new MeshInstance3D { Name="KulsumStudy", Mesh=mesh,
                MaterialOverride=new ShaderMaterial { Shader=GD.Load<Shader>("res://assets/population/kulsum.gdshader") },
                Skeleton="..", Skin=Rig.CreateSkinFromRestTransforms(), ExtraCullMargin=h });
            Vertices=mesh.SurfaceGetArrayLen(0);
        }
        else
        {
            Kenakan();
        }
        Equipment();
        Expression(Mood.Neutral);
        Pose(Activity.Stand,0);
    }

    // Sleeves and hems need room beside the body, so an arm that is not
    // reaching inward swings a little farther out.
    private void Turn(int joint, float x, float y = 0, float z = 0)
    {
        if(lapang>0) for(int i=0;i<2;i++) if(joint==arms[i] && z*(i*2-1)>=-.03f) z+=(i*2-1)*lapang*Max(.25f,Cos(x));
        Rig.SetBonePoseRotation(joint, Quaternion.FromEuler(new Vector3(x,y,z)));
    }

    // In-place clips. The settlement controller owns path following and root motion.
    public void Pose(Activity clip, float seconds)
    {
        bool sit = clip == Activity.Sit, low = clip == Activity.Crouch;
        bool sweep = clip == Activity.Sweep, fold = clip == Activity.Fold;
        bool run = clip == Activity.Run, carry = clip == Activity.Carry;
        parcel.Visible = carry;
        broom.Visible = sweep;
        towel.Visible = fold;
        float t = seconds * (run ? 10 : clip == Activity.Walk ? 6 : 2.7f);
        float amplitude = run ? Ayunan(true) : clip == Activity.Walk ? Ayunan(false) : 0;
        float bend = low ? 1.03f : sit ? Pi/2 : 0;
        float lean = low ? .46f : run ? .24f : sweep ? .21f : Health == Condition.Worn ? .14f : .025f;
        float rest = clip==Activity.Stand ? .04f*((Person.Id%3)-1) : 0;
        Turn(chest,lean+.018f*Sin(t),sweep ? .26f*Sin(t) : -.14f*amplitude*Sin(t),rest);
        Turn(root,0,rest*.8f);
        Turn(head,-lean*.7f+(fold ? .33f : 0),.07f*Sin(t*.52f));
        float drop = sit ? stride : low ? 2*stride*(1-Cos(bend)) : 0;
        float reach = 0;
        for (int i=0;i<2;i++)
        {
            int s = i*2-1;
            float swing = s*amplitude*Sin(t);
            float knee = low ? 2*bend : sit ? bend : amplitude*(.14f+1.23f*Max(0,s*Cos(t)));
            float thigh = -bend-swing-knee*(sit || low ? 0 : .54f);
            Turn(thighs[i],thigh);
            Turn(shins[i],knee);
            Turn(feet[i],-thigh-knee);
            reach = Max(reach,stride*(Cos(thigh)+Cos(thigh+knee)));
            float upper = carry ? -.38f : fold ? -.45f+.15f*Sin(t) : sweep && i==0 ? -.52f+.29f*Sin(t)
                : low ? -.88f : sit ? -.48f : swing;
            if(study && sit) upper=-.45f;
            float inward=study && carry ? .13f : study && sit ? .17f : carry || fold ? .205f : -.012f;
            Turn(arms[i],upper,0,-s*inward);
            Turn(elbows[i], carry ? -1.16f : fold ? -1.1f-.34f*Cos(t) : run ? -1.22f :
                sweep && i==0 ? -.36f : sit || low ? -.79f : -.24f+s*rest*3);
            Turn(hands[i],study && carry ? .89f : study && sit ? -.37f : carry || fold ? 1.43f : .12f);
        }
        if (amplitude > 0) drop = 2*stride-reach;
        Rig.SetBonePosePosition(root, joints[root]-Vector3.Up*(drop*h));
    }

    // A garment cannot stretch: the hull of the legs at the hem, 2 pi rho + 2 L,
    // has to fit inside its girth, so a long skirt shortens the step.
    private float ayunJalan,ayunLari;
    private float Ayunan(bool lari)
    {
        if(ayunJalan==0)
        {
            ayunJalan=.46f;ayunLari=.84f;
            if(!study&&lapisan.Count>0&&Rupa.RokPanjang)
            {
                var l=lapisan[0];float buka=(Lerp(l.KelilingAtas,l.KelilingBawah,l.Ujung)*.90f-Tau*l.Rh)*.5f,maju=Sqrt(Max(.01f,buka*buka-4*legX*legX)),a=Asin(Clamp(maju/(4*stride*l.Ujung),.1f,1));
                ayunJalan=Min(l.Wiru>0?.34f:.37f,a);ayunLari=Min(.56f,a);
            }
        }
        return lari?ayunLari:ayunJalan;
    }

    // Rings are stitched in bind space. Adjacent rings share deformation across elbows and knees.
    private readonly record struct Ring(float Y, float W, float D, int Joint, float X=0, float Z=0,
        int Other=0, float Blend=0);
    private SurfaceTool surface = null!;
    private int nextVertex;
    private void Begin()
    {
        nextVertex = 0;
        surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
    }

    private void Loft(Color color, int sides, params Ring[] rings)
    {
        bool face = sides == 48;
        for (int j=0;j<rings.Length;j++)
        {
            var r = rings[j];
            float v = (r.Y-rings[0].Y) / (rings[^1].Y-rings[0].Y);
            for (int k=0;k<=sides;k++)
            {
                float a = Tau*((float)k/sides-.5f);
                float x = Sin(a), z = Cos(a);
                float fold = sides == 24 ? 1+.043f*Sin(a*9+v*3)+.025f*Cos(a*5-v*6) : 1;
                float relief = 0;
                if (face && z>0)
                {
                    float Bump(float u,float y,float w,float d) => Exp(-Pow((Abs(x)-u)/w,2)-Pow((v-y)/d,2));
                    relief = .014f*Bump(0,.43f,.19f,.135f)+.004f*Bump(0,.3f,.41f,.09f)
                        +.003f*Bump(.45f,.48f,.24f,.09f)-.003f*Bump(.4f,.59f,.22f,.055f);
                }
                var point = new Vector3(r.X+x*r.W*fold,r.Y,r.Z+z*r.D*fold+relief)*h;
                // Lift the front of the hem on the advancing leg, leaving the back at the pelvis.
                if (followHips && j<2 && z>0)
                {
                    float lift = (j==0 ? .82f : .47f)*SmoothStep(0,.52f,z);
                    surface.SetBones([root,thighs[x<0?0:1],0,0]);
                    surface.SetWeights([1-lift,lift,0,0]);
                }
                else
                {
                    surface.SetBones([r.Joint,r.Other,0,0]);
                    surface.SetWeights([1-r.Blend,r.Blend,0,0]);
                }
                surface.SetColor(color);
                surface.SetUV(face ? new Vector2(.5f+x*Lerp(.16f,.333f,SmoothStep(0,.39f,v)),.91f-.88f*v) : new Vector2((float)k/sides,v));
                surface.SetUV2(new Vector2(point.Z/h,0));
                surface.AddVertex(point);
                int cur = nextVertex++;
                if (j==0 || k==0) continue;
                int prev=cur-sides-1;
                surface.AddIndex(prev-1);
                surface.AddIndex(cur-1);
                surface.AddIndex(prev);
                surface.AddIndex(prev);
                surface.AddIndex(cur-1);
                surface.AddIndex(cur);
            }
        }
    }

    private void Oval(int bone,Color dye,float x,float y,float z,float w,float height,float depth)
    {
        Ring R(float t,float scale) => new(y+height*t,w*scale,depth*scale,bone,x,z);
        Loft(dye,12,R(-1,.01f),R(-.7f,.71f),R(0,1),R(.7f,.71f),R(1,.01f));
    }

    internal static void ApplyCondition(ShaderMaterial material, Condition state)
    {
        material.SetShaderParameter("worn",state==Condition.Worn);
        material.SetShaderParameter("bandage",state==Condition.Bandaged);
        material.SetShaderParameter("bruised",state==Condition.Bruised);
        material.SetShaderParameter("underfed",state==Condition.Underfed);
        material.SetShaderParameter("detached",state==Condition.Detached);
    }

    private MeshInstance3D Finish(string label, int pattern=0)
    {
        surface.GenerateNormals();
        surface.Index();
        var mesh = surface.Commit();
        surface.Dispose();
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/population/cloth.gdshader") };
        paint.SetShaderParameter("pattern",pattern);
        ApplyCondition(paint,Health);
        Vertices += mesh.SurfaceGetArrayLen(0);
        var part = new MeshInstance3D { Name = label, Mesh = mesh, MaterialOverride = paint,
            Skeleton = "..", Skin = Rig.CreateSkinFromRestTransforms(), ExtraCullMargin = h };
        mesh.Dispose();Rig.AddChild(part);
        return part;
    }
}
