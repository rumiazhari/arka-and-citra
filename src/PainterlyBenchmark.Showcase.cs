using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark {
    private void ExportShowcase() {
        var output=OS.GetEnvironment("ARKA_SHOWCASE_OUT");
        if(string.IsNullOrEmpty(output)) return;
        System.IO.Directory.CreateDirectory(output);
        var nav=region.NavigationMesh;
        var vv=nav.GetVertices();
        var polys=Enumerable.Range(0,nav.GetPolygonCount()).Select(i=>nav.GetPolygon(i)).ToArray();
        var data=new { source="488f0c2", spawn=new[]{walker.Position.X,walker.Position.Y,walker.Position.Z}, player=walker.Name.ToString(), vertices=vv.Select(v=>new[]{v.X,v.Y,v.Z}).ToArray(), polygons=polys, lots=lots.Select(l=>new {name=l.Id,w=l.W,d=l.D,floors=l.Floors}).ToArray(), axis=new[]{viewAxis.X,viewAxis.Y,viewAxis.Z}};
        System.IO.File.WriteAllText(System.IO.Path.Combine(output,"world.json"),System.Text.Json.JsonSerializer.Serialize(data));
        Cutaway(walker.Position,true);
        var converted=new Dictionary<(ulong,bool),StandardMaterial3D>();
        int meshes=0;
        foreach(var m in world.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToArray()){
            if(m.CastShadow==GeometryInstance3D.ShadowCastingSetting.ShadowsOnly || !m.Visible){m.GetParent().RemoveChild(m);m.QueueFree();continue;}
            if(m.Mesh==null) continue;
            bool colors=false;
            for(int j=0;j<m.Mesh.GetSurfaceCount();j++) if(m.Mesh.SurfaceGetArrays(j)[(int)Godot.Mesh.ArrayType.Color].VariantType!=Variant.Type.Nil)colors=true;
            if(m.MaterialOverride is ShaderMaterial s){
                var k=(s.GetInstanceId(),colors);
                if(!converted.TryGetValue(k,out var b)){
                    var pigment=s.GetShaderParameter("pigment");
                    var col=pigment.VariantType==Variant.Type.Color?pigment.AsColor():new Color("#a59983");
                    b=new StandardMaterial3D{AlbedoColor=col,VertexColorUseAsAlbedo=colors,Roughness=.86f,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
                    var sheet=s.GetShaderParameter("sheet");
                    if(sheet.VariantType==Variant.Type.Object && sheet.AsGodotObject() is Texture2D t){
                        var im=t.GetImage();
                        if(im!=null && !im.IsEmpty()){
                            int cw=im.GetWidth()/4, ch=im.GetHeight()/4;
                            if(cw>0 && ch>0){int c=(int)s.GetShaderParameter("column").AsSingle();var patch=im.GetRegion(new Rect2I(c*cw,0,cw,ch));b.AlbedoTexture=ImageTexture.CreateFromImage(patch);b.AlbedoColor=Colors.White;}
                        }
                    }
                    converted[k]=b;
                }
                m.MaterialOverride=b;
            }
            meshes++;
        }
        var gltf=new GltfDocument();
        var state=new GltfState();
        var e=gltf.AppendFromScene(world,state);
        GD.Print($"SHOWCASE append={e} meshes={meshes} nav={polys.Length}");
        if(e==Error.Ok)e=gltf.WriteToFilesystem(state,System.IO.Path.Combine(output,"world.glb"));
        GD.Print($"SHOWCASE_EXPORT:{e}");
        GetTree().Quit(e==Error.Ok?0:1);
    }
}

