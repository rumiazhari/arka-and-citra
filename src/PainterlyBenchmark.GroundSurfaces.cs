using Godot;
using System;
using System.Collections.Generic;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private enum GroundKind { Unknown, Asphalt, Concrete, Dirt, Grass, Mud }

    private readonly record struct GroundFace(Vector3 A, Vector3 B, Vector3 C, float Cross,
        float MinX, float MaxX, float MinZ, float MaxZ);
    private sealed record SurfacePatch(GroundKind Kind, float Bias, Aabb Bounds, GroundFace[] Faces,
        Transform3D Inverse, Vector2 MudPlaneSize);
    private readonly List<SurfacePatch> groundPatches = new();
    private readonly Dictionary<(GroundKind, string, float, bool), ShaderMaterial> groundMaterials = new();
    private Shader? groundShader;
    private float groundRain;

    // Called on surveyed floor geometry only. It replaces paint, never creates collision.
    private MeshInstance3D GroundSurface(MeshInstance3D part, GroundKind kind, string tint, float dampBias=0f)
    {
        if (part.Mesh == null || kind == GroundKind.Unknown) return part;
        var t = part.GlobalTransform;
        var box = part.Mesh.GetAabb();
        var points = part.Mesh.GetFaces();
        var faces = new List<GroundFace>(points.Length/3);
        var bounds = new Aabb(t * box.Position, Vector3.Zero);
        for (int i=0; i<8; i++) bounds = bounds.Expand(t * box.GetEndpoint(i));
        for (int i=0; i+2<points.Length; i+=3)
        {
            var a=t*points[i]; var b=t*points[i+1]; var c=t*points[i+2];
            var u=b-a; var v=c-a;
            float cross=u.X*v.Z-u.Z*v.X;
            if (Mathf.Abs(cross)<.00001f) continue;
            faces.Add(new(a,b,c,cross,Mathf.Min(a.X,Mathf.Min(b.X,c.X)),Mathf.Max(a.X,Mathf.Max(b.X,c.X)),
                Mathf.Min(a.Z,Mathf.Min(b.Z,c.Z)),Mathf.Max(a.Z,Mathf.Max(b.Z,c.Z))));
        }
        dampBias=Mathf.Clamp(dampBias,-1f,1f);
        bool softEdge=kind==GroundKind.Mud && part.Mesh is PlaneMesh;
        if(faces.Count>0)
            groundPatches.Add(new(kind,dampBias,bounds,faces.ToArray(),t.AffineInverse(),
                softEdge ? ((PlaneMesh)part.Mesh).Size : Vector2.Zero));
        var key=(kind,tint,dampBias,softEdge);
        if(!groundMaterials.TryGetValue(key,out var material))
        {
            groundShader ??= GD.Load<Shader>("res://assets/ground/ground.gdshader");
            material=new ShaderMaterial{Shader=groundShader};
            string stem=kind.ToString().ToLowerInvariant();
            bool scanned=kind is GroundKind.Dirt or GroundKind.Grass or GroundKind.Mud;
            Texture2D Load(string name)=>GD.Load<Texture2D>(name);
            material.SetShaderParameter("albedo_map",Load($"res://assets/ground/{(scanned?stem:"dirt")}_albedo.webp"));
            material.SetShaderParameter("packed_stock",Load($"res://assets/surfaces/{(scanned?GroundKind.Concrete:kind)}.webp"));
            // Set both samplers for every material; paved materials opt out of the scanned relief branch.
            material.SetShaderParameter("normal_map",Load($"res://assets/ground/{(scanned?stem:"dirt")}_normal.webp"));
            material.SetShaderParameter("roughness_map",Load($"res://assets/ground/{(scanned?stem:"dirt")}_roughness.webp"));
            material.SetShaderParameter("site_tint",new Color(tint));
            material.SetShaderParameter("ground_kind",(int)kind);
            material.SetShaderParameter("scanned_relief",scanned);
            material.SetShaderParameter("soft_edge",softEdge);
            material.SetShaderParameter("damp_bias",dampBias);
            material.SetShaderParameter("rain",groundRain);
            material.SetShaderParameter("detail_budget",!mobileBudget);
            groundMaterials.Add(key,material);
        }
        part.MaterialOverride=material;
        return part;
    }

    private void GroundRain(float rain)
    {
        groundRain=Mathf.Clamp(rain,0,1);
        foreach(var material in groundMaterials.Values)material.SetShaderParameter("rain",groundRain);
    }

    private static float GroundMoisture(GroundKind kind,float bias,float rain)
    {
        float baseline=kind switch {GroundKind.Mud=>.19f,GroundKind.Dirt=>.03f,GroundKind.Grass=>.07f,_=>0f};
        return Mathf.Clamp(baseline+bias*.56f+rain*.71f,0,1);
    }

    private GroundKind ClassifyGround(Vector3 contact,out float moisture)
        => ClassifyGround(contact,out moisture,out _);

    private GroundKind ClassifyGround(Vector3 contact,out float moisture,out float surfaceY)
    {
        const float heightTolerance=.095f;
        var kind=GroundKind.Unknown;
        moisture=0;
        float top=float.NegativeInfinity;
        foreach(var patch in groundPatches)
        {
            var bounds=patch.Bounds;
            if(contact.X<bounds.Position.X || contact.X>bounds.End.X
                || contact.Z<bounds.Position.Z || contact.Z>bounds.End.Z
                || contact.Y<bounds.Position.Y-heightTolerance || contact.Y>bounds.End.Y+heightTolerance)continue;
            if(patch.MudPlaneSize!=Vector2.Zero)
            {
                var local=patch.Inverse*contact;
                // Conservative relative to the organic edge drawn by the shader.
                float u=2*local.X/patch.MudPlaneSize.X, v=2*local.Z/patch.MudPlaneSize.Y;
                if(u*u+v*v>.70f)continue;
            }
            foreach(var f in patch.Faces)
            {
                if(contact.X<f.MinX || contact.X>f.MaxX || contact.Z<f.MinZ || contact.Z>f.MaxZ)continue;
                var u=f.B-f.A; var v=f.C-f.A; var p=contact-f.A;
                float b=(p.X*v.Z-p.Z*v.X)/f.Cross, c=(u.X*p.Z-u.Z*p.X)/f.Cross;
                if(b<-.0001f || c<-.0001f || b+c>1.0001f)continue;
                float y=f.A.Y+b*u.Y+c*v.Y;
                if(Mathf.Abs(y-contact.Y)>heightTolerance || y<top-.005f)continue;
                // If brightened surfaces are nearly coplanar, preserve authored clay pockets
                // over their substrate; later hard surfaces only win if visibly above them.
                if(kind==GroundKind.Mud && patch.Kind!=GroundKind.Mud && y<=top+.019f)continue;
                top=Mathf.Max(y,top);
                kind=patch.Kind;
                moisture=GroundMoisture(kind,patch.Bias,groundRain);
            }
        }
        surfaceY=kind==GroundKind.Unknown?contact.Y:top;
        return kind;
    }
}
