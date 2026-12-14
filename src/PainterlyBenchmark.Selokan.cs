using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private Node3D? surfaceLayer;
    private ShaderMaterial? waterPaint;
    private MultiMeshInstance3D? rainPool;
    private readonly System.Collections.Generic.Dictionary<string,MeshInstance3D> sheets=new();
    private void UpdateSheet(string id,Sculpt shape,Node3D parent)
    {
        if(!sheets.TryGetValue(id,out var sheet)){
            sheet=new MeshInstance3D{MaterialOverride=waterPaint,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            sheets[id]=sheet;
            parent.AddChild(sheet);
        }
        var previous=sheet.Mesh;
        sheet.Mesh=shape.Finish();
        previous?.Dispose(); // Private generated mesh, never shared with another sheet.
    }
    private static float Bed(Lot l,float x,bool left)=>.004f+.0022f*(left?x:l.W-x);
    private void UtilitiesBelow()
    {
        var buried=new Joinery();
        for(int i=1;i<collector.Count;i++)buried.Beam(collector[i-1],collector[i],.19f,"#504d40",10);
        for(int i=0;i<bridges.Count;i++){
            var (l,a,b)=bridges[i];
            var (pit,tie)=drains[2*i+1];
            bool left=l.Root.ToLocal(pit).X<.1f;
            var drop=pit+Vector3.Down*.36f;
            buried.Beam(pit,drop,.09f);buried.Beam(drop,tie,.084f);
            buried.Beam(tie,tie+Vector3.Up*.32f,.22f);
            var curb=new Joinery();
            var fittings=new Joinery();
            float width=l.W;
            int n=(int)Ceiling(width/.38f);
            for(int j=0;j<n;j++){
                float x=(j+.5f)*width/n;
                if(x>a-.18f&&x<b+.18f)continue;
                foreach(float z in new[]{.178f,.522f}){
                    bool spall=(j+l.Style)%7==0&&z>.4f;
                    float h=spall?.041f:.085f+.007f*Sin(11*j+l.Style);
                    curb.Plank(x,h/2,z,width/n-.009f,h,.086f,spall?"#815d49":j%3==0?"#756f60":"#aaa186");
                    if(spall)for(int k=-2;k<=2;k++)
                        curb.Plank(x+k*.056f,.049f,z+.018f*Cos(k),.043f,.019f+.016f*Cos(k),.046f,"#b38e67");
                }
                // Removable slabs, alternating uncovered bays and a cracked stub.
                if((j+l.Style)%5==1)curb.Plank(x,.096f,.35f,width/n-.01f,.033f,.42f,"#8b8473");
                if((j+l.Style)%5==2)curb.Plank(x,.083f,.225f,.12f,.025f,.1f,"#847761");
            }
            float pipe=left?.68f:width-.68f;
            var pvc=new Color(l.Shop?"#b9a078":"#a5b3aa");
            fittings.Shape.Tube([new(pipe,.49f,-.025f),new(pipe,.49f,.081f),new(pipe,.44f,.12f),
                new(pipe,.26f,.12f),new(pipe,.206f,.17f),new(pipe,.18f,.293f)],
                [.043f,.043f,.044f,.041f,.041f,.041f],pvc,10,0);
            fittings.Beam(new(pipe,.345f,.12f),new(pipe,.386f,.12f),.052f,"#788678",10);
            fittings.Beam(new(pipe,.18f,.293f),new(pipe,.178f,.299f),.033f,"#292e25",10);
            float well=left?.23f:width-.23f;
            curb.Plank(well,.069f,.35f,.44f,.056f,.44f,"#6b685a");
            fittings.Plank(well,.102f,.35f,.37f,.018f,.36f,"#302e26");
            for(int k=-4;k<=4;k++)fittings.Plank(well+.039f*k,.12f,.35f,.02f,.023f,.36f,"#816045");
            if(l.Style%4==2)for(int k=-2;k<=2;k++)
                curb.Plank((a+b)/2+k*.21f,.041f,.36f,.197f,.031f,.79f+.05f*Sin(k),k%2==0?"#825434":"#b19b71");
            Place(curb,"#aea99b",l.Root,.77f,FinishKind.Concrete);
            Place(fittings,"#d4cec2",l.Root,.53f,FinishKind.Iron);
        }
        RoadInlets(buried);
        Place(buried,"#706958",world,.72f,FinishKind.Concrete);
        SharedWash();
    }

    private void SharedWash()
    {
        var n=Group("MCK",new(7.8f,0,-1.67f));
        var j=new Joinery();
        // Screened WC and covered access to the adjacent sealed tank.
        j.Plank(0,.034f,0,1.34f,.068f,1.26f,"#847b6a");
        foreach(float x in new[]{-.63f,.63f}){
            j.Plank(x,1,0,.08f,2,1.22f,"#88a395");
            Solid(n,new(x,1,0),new(.08f,2,1.22f));
        }
        j.Plank(0,1,-.59f,1.23f,2,.08f,"#8a9d85");
        Solid(n,new(0,1,-.59f),new(1.23f,2,.08f));
        for(int k=0;k<18;k++)j.Plank(k*.082f-.7f,2.14f+.026f*(k%2),0,.084f,.031f,1.56f,"#6b786e");
        for(int k=0;k<7;k++)j.Plank(-.54f+k*.092f,.98f,.57f,.09f,1.87f,.039f,"#577e78");
        Solid(n,new(-.264f,1,.57f),new(.64f,2,.04f));
        j.Plank(0,1.99f,.59f,1.31f,.25f,.085f,"#374f48");
        Sign(n,"MCK",new(0,1.99f,.639f),.146f);
        j.Plank(.16f,.091f,-.16f,.47f,.058f,.61f,"#dedcca");
        j.Plank(.16f,.124f,-.16f,.145f,.015f,.34f,"#394846");
        for(int k=0;k<7;k++)foreach(float x in new[]{0,.32f})
            j.Plank(x,.128f,-.3f+k*.048f,.106f,.017f,.018f,"#97aaa0");
        j.Plank(-.37f,.343f,-.28f,.36f,.61f,.52f,"#659485");
        j.Plank(-.37f,.653f,-.28f,.29f,.018f,.45f,"#3d5858");
        j.Plank(.05f,-.61f,.99f,1.28f,1.13f,.69f,"#56564f");
        j.Beam(new(.16f,.08f,-.18f),new(.16f,-.47f,.93f),.062f);
        j.Beam(new(-.68f,-.34f,.55f),new(-.68f,2.37f,.55f),.042f,"#8d9488");
        j.Plank(-.68f,2.39f,.55f,.15f,.046f,.15f,"#424744");
        j.Plank(.05f,.004f,1,1.09f,.036f,.62f,"#989584");
        foreach(float x in new[]{-.2f,.29f}){
            j.Beam(new(x,.02f,1),new(x,.031f,1),.21f,"#454740",16);
            j.Plank(x,.041f,1,.13f,.021f,.024f,"#958878");
        }
        Place(j,"#cdc6b1",n,.58f,FinishKind.Concrete);
    }

    private void PaintWater(Lot l,Node3D root,Sanitation.Cell cell,bool left)
    {
        var s=new Joinery();
        float depth=(float)cell.Depth,flood=(float)cell.Flood;
        var e=cell.Read();
        var water=new Color("#598280").Lerp(new("#736035"),(float)e.Contamination);
        if(depth==0)water=new("#675840");
        float Level(float x)=>Bed(l,x,left)+depth+flood;
        for(int j=0;j<32;j++){
            float a=j*l.W/32,b=(j+1)*l.W/32;
            Vector3 P(float x,float z)=>new(x,Level(x),z);
            s.Shape.Quad(P(a,.216f),P(b,.216f),P(b,.484f),P(a,.484f),water);
            if(j%3==0||e.Stagnant)
                s.Plank(a+.04f,Level(a)+.002f,.241f,.077f,.004f,.042f,"#61652b");
            if(cell.Discharge>0||cell.Block>.2){
                float z=.35f+.078f*Sin(7*j);
                s.Plank(a+.024f,Level(a)+.003f,z,.033f,.004f,.014f,j%3==1?"#d3d1ad":"#735c39");
            }
            // A widening, scalloped apron stays on the lane side of the sill.
            if(flood>0||e.Wetness>.05){
                float bank=flood>0?.13f:.55f;
                float Reach(int k)=>bank+(.39f+Min(1,flood*16)+.13f*Sin(k*2.1f)+.082f*Cos(k))*
                    (float)e.Wetness*(.18f+.82f*Sin(k*Mathf.Pi/32));
                float y=flood>0?.078f+flood:.009f;
                var edge=new Vector3(a,y,Reach(j));
                var next=new Vector3(b,y,Reach(j+1));
                var slope=new Vector3(.01f,-y+.004f,.096f);
                s.Shape.Quad(edge,next,next+slope,edge+slope,water.Darkened(.2f));
                if(j==0||j==31){
                    var tip=j==0?edge:next;
                    var wall=new Vector3(tip.X,y,bank);
                    s.Shape.Quad(wall,tip,tip-Vector3.Up*y,wall-Vector3.Up*y,water.Darkened(.25f));
                }
                s.Shape.Quad(new(a,y,bank),new(b,y,bank),new(b,y,Reach(j+1)),new(a,y,Reach(j)),
                    flood>0?water.Lightened(.039f+.016f*Sin(j*.69f)):new("#534737"));
                if(flood>.001f){
                    for(int k=0;k<4;k++){
                        var p=edge.Lerp(next,k*.24f);
                        s.Plank(p.X,y+.002f,p.Z-.025f+.02f*Sin(j*k),.023f,.003f,.015f,k%2==0?"#ac9e6b":"#625c36");
                    }
                }
                if(sanitation.RainMm>0 && flood>.001f && j%2==1){
                    var p=new Vector3(a,y+.004f,Reach(j)-.105f);
                    for(int k=0;k<7;k++)s.Beam(p+Radial(k*.71f)*.057f,p+Radial((k+1)*.71f)*.057f,.003f,"#aeac87",3);
                }
            }
        }
        // Fine organic flocs and bubbles accumulate against the inlet.
        for(int k=0;k<(int)(cell.Block*85);k++){
            float d=.065f+k*.014f;
            float x=left?d:l.W-d;
            float z=.36f+.098f*Sin(k*7.2f);
            float y=Level(x)+.006f;
            s.Beam(new(x,y,z),new(x+.007f,y+.003f,z),.006f+.005f*(k%3),
                k%4==1?"#d7d3ac":k%3==2?"#81813a":"#53432e",5);
        }
        if(cell.Site.Care!=Service.Abandoned){
            float x=left?.68f:l.W-.68f;
            if(Level(x)<.17f)s.Beam(new(x,.174f,.30f),new(x,Level(x),.339f),.009f,l.Shop?"#9e884b":"#a5b6b1");
            if(cell.Damage>.03)s.Beam(new(x,.34f,.164f),new(x+.022f,Level(x),.234f),.005f,"#808d78");
        }
        UpdateSheet(l.Id,s.Shape,root);
    }
    private void RefreshSurface()
    {
        surfaceLayer??=Group("Runoff",Vector3.Zero);
        waterPaint??=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/selokan.gdshader")};
        waterPaint.SetShaderParameter("storm",sanitation.RainMm>0?1f:0f);
        foreach(var poses in scatter.Values)poses.Clear();
        for(int i=0;i<bridges.Count;i++){
            var l=bridges[i].lot;
            var n=surfaceLayer.GetNodeOrNull<Node3D>(l.Id)??Group(l.Id,Vector3.Zero,surfaceLayer);
            n.GlobalTransform=l.Root.GlobalTransform;
            bool left=l.Root.ToLocal(drains[i*2].outlet).X<.1f;
            PaintWater(l,n,sanitation.Cells[i],left);
            Pile(i,left);
        }
        StreetRunoff();
        IssueScraps();
        if(patinaMeshes.Count>0)RefreshPatina();
        if(rainPool!=null)rainPool.Visible=sanitation.RainMm>0;
        else if(sanitation.RainMm>0){
            var drops=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                Mesh=new BoxMesh{Size=new(.008f,.21f,.008f)},InstanceCount=mobileBudget?1200:7200};
            var seed=new Random(23);
            for(int i=0;i<drops.InstanceCount;i++){
                var p=new Vector3(54*seed.NextSingle()-27,9*seed.NextSingle(),48*seed.NextSingle()-23);
                if(PadClearance(p.X,p.Z,0)<.15f)p.Y+=11;
                drops.SetInstanceTransform(i,new Transform3D(new Basis(Vector3.Back,.17f),p));
            }
            var shaderRain=new Shader{Code=@"shader_type spatial;
                render_mode unshaded;
                void vertex(){float y=MODEL_MATRIX[3].y;if(y<10.0) VERTEX.y+=mod(y-TIME*7.0,9.0)-y;else VERTEX*=0.0;}
                void fragment(){ALBEDO=vec3(.43,.52,.55);ALPHA=.47;}"};
            rainPool=new MultiMeshInstance3D{Multimesh=drops,
                MaterialOverride=new ShaderMaterial{Shader=shaderRain},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            surfaceLayer.AddChild(rainPool);
        }
    }
}
