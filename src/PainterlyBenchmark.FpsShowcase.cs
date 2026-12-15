using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark {
 private void ExportFpsShowcase(){
  var output=OS.GetEnvironment("ARKA_SHOWCASE_OUT");
  if(string.IsNullOrEmpty(output))return;
  System.IO.Directory.CreateDirectory(output);
  Cutaway(walker.Position,true);
  var nav=region.NavigationMesh;
  var vertices=nav.GetVertices().Select(v=>new[]{v.X,v.Y,v.Z}).ToArray();
  var polys=Enumerable.Range(0,nav.GetPolygonCount()).Select(i=>nav.GetPolygon(i)).ToArray();
  var data=new {source="e619908",spawn=new[]{walker.Position.X,walker.Position.Y,walker.Position.Z},eye=((Population.Figure)walker).Person.Height*.93f,vertices,polygons=polys,lots=lots.Count};
  System.IO.File.WriteAllText(System.IO.Path.Combine(output,"world.json"),System.Text.Json.JsonSerializer.Serialize(data));
  skyAccess.SavePng(System.IO.Path.Combine(output,"sky.png"));
  world.RemoveChild(walker);walker.QueueFree();
  var converted=new Dictionary<(ulong,bool,int,int,int,int),StandardMaterial3D>();
  var meta=new Dictionary<string,object>();
  int meshes=0,inst=0;
  StandardMaterial3D Convert(ShaderMaterial s,bool colors,Vector4 decay){
   int Q(float x)=>(int)Mathf.Round(x*8);
   var k=(s.GetInstanceId(),colors,Q(decay.X),Q(decay.Y),Q(decay.Z),Q(decay.W));
   if(converted.TryGetValue(k,out var b))return b;
   var pigment=s.GetShaderParameter("pigment");
   var col=pigment.VariantType==Variant.Type.Color?pigment.AsColor():new Color("#a59983");
   string shaderName=s.Shader?.ResourcePath??"";
   int surface=s.GetShaderParameter("surface_id").AsInt32();
   float wear=s.GetShaderParameter("wear").AsSingle();
   string name=$"Surf_{converted.Count}";
   b=new StandardMaterial3D{ResourceName=name,AlbedoColor=col,VertexColorUseAsAlbedo=colors,Roughness=.86f,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
   if(shaderName.Contains("kali")||shaderName.Contains("water")){b.AlbedoColor=new Color("#555d43");b.Roughness=.32f;}
   if(shaderName.Contains("window")){b.AlbedoColor=new Color("#879a9b");b.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;b.AlbedoColor=new Color(.53f,.60f,.61f,.32f);b.Roughness=.24f;}
   var sheet=s.GetShaderParameter("sheet");
   if(sheet.VariantType==Variant.Type.Object&&sheet.AsGodotObject() is Texture2D tex){
    var im=tex.GetImage();if(im!=null&&!im.IsEmpty()){int cw=im.GetWidth()/4,ch=im.GetHeight()/4;if(cw>0&&ch>0){int c=(int)s.GetShaderParameter("column").AsSingle();b.AlbedoTexture=ImageTexture.CreateFromImage(im.GetRegion(new Rect2I(c*cw,0,cw,ch)));b.AlbedoColor=Colors.White;}}
   }
   meta[name]=new{surface,wear,shader=shaderName.Split('/').Last(),decay=new[]{decay.X,decay.Y,decay.Z,decay.W}};
   converted[k]=b;return b;
  }
  bool ColorsPresent(Mesh m)=>Enumerable.Range(0,m.GetSurfaceCount()).Any(j=>m.SurfaceGetArrays(j)[(int)Godot.Mesh.ArrayType.Color].VariantType!=Variant.Type.Nil);
  foreach(var mm in world.FindChildren("*","MultiMeshInstance3D",true,false).OfType<MultiMeshInstance3D>().ToArray()){
   if(!mm.IsVisibleInTree()||mm.Multimesh?.Mesh==null)continue;
   var multi=mm.Multimesh;int count=multi.VisibleInstanceCount<0?multi.InstanceCount:multi.VisibleInstanceCount;
   var mesh=multi.Mesh;Material? mat=mm.MaterialOverride;
   if(mat is ShaderMaterial s)mat=Convert(s,ColorsPresent(mesh),Vector4.Zero);
   var group=new Node3D{Name="Instances",Transform=mm.Transform};mm.GetParent().AddChild(group);
   for(int i=0;i<count;i++){var t=multi.GetInstanceTransform(i);group.AddChild(new MeshInstance3D{Mesh=mesh,Transform=t,MaterialOverride=mat});inst++;}
   mm.GetParent().RemoveChild(mm);mm.QueueFree();
  }
  foreach(var m in world.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToArray()){
   if(m.CastShadow==GeometryInstance3D.ShadowCastingSetting.ShadowsOnly||!m.IsVisibleInTree()){m.GetParent().RemoveChild(m);m.QueueFree();continue;}
   if(m.Mesh==null)continue;
   if(m.MaterialOverride is ShaderMaterial s){var d=m.GetInstanceShaderParameter("decay");m.MaterialOverride=Convert(s,ColorsPresent(m.Mesh),d.VariantType==Variant.Type.Vector4?d.AsVector4():Vector4.Zero);}
   meshes++;
  }
  System.IO.File.WriteAllText(System.IO.Path.Combine(output,"materials.json"),System.Text.Json.JsonSerializer.Serialize(meta));
  var gltf=new GltfDocument();var state=new GltfState();
  var e=gltf.AppendFromScene(world,state);GD.Print($"FPS_SHOWCASE append={e} meshes={meshes} instances={inst} nav={polys.Length} materials={meta.Count}");
  if(e==Error.Ok)e=gltf.WriteToFilesystem(state,System.IO.Path.Combine(output,"world.glb"));
  GD.Print($"FPS_SHOWCASE_EXPORT:{e}");GetTree().Quit(e==Error.Ok?0:1);
 }
}
