using Godot;
using System;
using System.Collections.Generic;
namespace ArkaAndCitra;

// Source-authored mesh primitives. Each triangle has authored geometry and pigment.
// All geometry is deterministic and original; no external models or textures.
public partial class PainterlyBenchmark
{
    private int authoredMeshes, leafCount, damageCount;
    private sealed class Sculpt
    {
        private readonly SurfaceTool st = new();
        public void HardFaces(bool enabled)=>st.SetSmoothGroup(enabled?uint.MaxValue:0);
        public int Triangles {get;private set;}
        public Sculpt(){st.Begin(Godot.Mesh.PrimitiveType.Triangles);}
        public Func<Vector3,float>? Flex;
        // Mesh-local signed runoff: 0 dry/passive crown, +1 exposed drain under rain,
        // -1 at an active water source. UV2.x remains untouched for wind animation.
        public float Runoff;
        // Set only for masonry whose actual grade is known in mesh coordinates.
        public float? MasonryBaseY;
        // Distinguish the main masonry from painted flashing / timber / a
        // repaired window-band sharing the inexpensive far shell batch.
        public bool MasonryBody;
        public bool SideSky;
        public float Gamma=1; // >1 keeps small painted goods from washing out in full sun
        // Only actual boards of the two surveyed footbridges supply this chart.
        public Vector2? BridgeDeck;
        public (Vector2 origin,Vector2 along,float bottom,byte code)? WashPanel;
        // Metre chart only on the physical wall owning an overhang. The same
        // rigid vertices do not use fabric-wind or storm-drain UV2 channels.
        public (Vector2 Centre,Vector2 Along,float InvHalf,float Elevation,float InvReach)? SkyLip;
        // Only an actual floor slab carries this metre UV measured at its own
        // door. Other ceramic meshes retain world/part mapping, no extra stream.
        public (Vector2 origin,Vector2 across)? FloorCourse;
        // A cast deck roof: weathers as ponded concrete, not as paving.
        public bool Dak;
        // Structural cast concrete: soot and damp, but no plaster to fall off brick.
        public bool Cor;
        // Metres from the crown of a carriageway and its half width. Stored
        // with a negative V so that no wall chart can be mistaken for a road.
        public (Vector2 Origin,Vector2 Across,float Half)? Lane;
        // Out-of-plumb construction. Height is never changed, only plan.
        public Func<Vector3,Vector3>? Lean;
        public bool Animated {get;private set;}
        private void Vertex(Vector3 point,Color color){
            Animated |= Flex!=null;
            if(SkyLip is {} lip){
                var xz=new Vector2(point.X,point.Z);
                // Sentinel on otherwise opaque construction only. UV2 remains
                // continuous across triangles; no new GPU stream per facade.
                color.A=(SideSky?231f:235f)/255f;
                st.SetUV2(new((xz-lip.Centre).Dot(lip.Along)*lip.InvHalf,
                    (point.Y-lip.Elevation)*lip.InvReach));
            }else if(WashPanel is {} wetWall){
                color.A=wetWall.code/255f;
                st.SetUV2(new Vector2((new Vector2(point.X,point.Z)-wetWall.origin).Dot(wetWall.along),
                    point.Y-wetWall.bottom));
            }else {
                if(MasonryBody)color.A=239f/255f;
                st.SetUV2(new Vector2(Flex?.Invoke(point)??0,Runoff));
            }
            if(BridgeDeck.HasValue)color.A=227f/255f;
            if(Dak)color.A=215f/255f;
            if(Cor)color.A=207f/255f;
            st.SetColor(Gamma==1?color:new(MathF.Pow(color.R,Gamma),MathF.Pow(color.G,Gamma),MathF.Pow(color.B,Gamma),color.A));
            if(Lane is {} lane)st.SetUV(new((new Vector2(point.X,point.Z)-lane.Origin).Dot(lane.Across),-lane.Half));
            else if(MasonryBaseY is float grade)st.SetUV(new Vector2(1f,point.Y-grade));
            else if(BridgeDeck is Vector2 axis){
                st.SetUV(new Vector2(point.Z-axis.Y,point.X-axis.X));
            }else if(FloorCourse is {} frame){
                var d=new Vector2(point.X,point.Z)-frame.origin;
                st.SetUV(new(d.Dot(frame.across),-d.Dot(frame.across.Orthogonal())));
            }
            st.AddVertex(Lean==null?point:Lean(point));
        }
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint)
        {
            Vertex(a,tint);Vertex(b,tint);Vertex(c,tint);Triangles++;
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){Tri(a,b,c,tint);Tri(a,c,d,tint);}
        // One colour per corner, for ground that changes gradually.
        public void Gradasi(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color ca,Color cb,Color cc,Color cd){
            if((a-c).Cross(a-b).Y<0){(b,d)=(d,b);(cb,cd)=(cd,cb);}
            Vertex(a,ca);Vertex(b,cb);Vertex(c,cc);Vertex(a,ca);Vertex(c,cc);Vertex(d,cd);Triangles+=2;
        }
        public void FlatQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint)
        { HardFaces(true); Quad(a,b,c,d,tint); HardFaces(false); }
        public void FlatTri(Vector3 a,Vector3 b,Vector3 c,Color tint)
        { HardFaces(true); Tri(a,b,c,tint); HardFaces(false); }
        // Whoever hands this mesh to a node should dispose the wrapper (see Titip).
        public ArrayMesh Finish(){
            using(st){
                st.GenerateNormals();
                return st.Commit();
            }
        }
        // Tapered curved tube along a sequence of centers, with a local orthonormal frame.
        public void Tube(Vector3[] points,float[] radii,Color tint,int sides=8,float irregularity=.08f)
        {
            Vector3[,] ring=new Vector3[points.Length,sides];
            for(int i=0;i<points.Length;i++){
                Vector3 t=(points[Math.Min(i+1,points.Length-1)]-points[Math.Max(i-1,0)]).Normalized();
                Vector3 u=t.Cross(MathF.Abs(t.Y)>.92f?Vector3.Right:Vector3.Up).Normalized(),v=t.Cross(u).Normalized();
                for(int j=0;j<sides;j++){
                    float a=j*Mathf.Tau/sides;
                    float r=radii[i]*(1+irregularity*MathF.Sin(j*4.7f+i*1.8f));
                    ring[i,j]=points[i]+r*(MathF.Cos(a)*u+MathF.Sin(a)*v);
                }
            }
            for(int i=0;i<points.Length-1;i++)for(int j=0;j<sides;j++){
                int k=(j+1)%sides;
                Quad(ring[i,j],ring[i+1,j],ring[i+1,k],ring[i,k],tint.Darkened((j%3)*.035f));
            }
            HardFaces(true);
            for(int j=0;j<sides;j++){int k=(j+1)%sides;Tri(points[0],ring[0,j],ring[0,k],tint);Tri(points[^1],ring[points.Length-1,k],ring[points.Length-1,j],tint);}
            HardFaces(false);
        }
        public void Leaf(Vector3 root,Vector3 tip,float width,Color tint)
        {
            Vector3 axis=tip-root;
            Vector3 side=axis.Cross(Vector3.Up).Normalized();
            if(side.LengthSquared()<.01f)side=Vector3.Right;
            Vector3 mid=root+axis*.49f;
            Vector3 ridge=mid+Vector3.Up*width*.30f;
            Vector3 l=mid+side*width, r=mid-side*width;
            Tri(root,l,ridge,tint);Tri(l,tip,ridge,tint);
            Tri(root,ridge,r,tint.Darkened(.13f));Tri(ridge,tip,r,tint.Darkened(.08f));
        }
        // Lofts are eight-sided rounded profiles, not stacked primitive boxes.
        public void LoftX(float[] xs,float[] bottoms,float[] tops,float[] widths,Color tint)
        {
            Vector3[,] r=new Vector3[xs.Length,8];
            for(int i=0;i<xs.Length;i++){
                float y0=bottoms[i],y1=tops[i],w=widths[i],b=MathF.Min(.19f,(y1-y0)*.18f);
                Vector2[] profile={new(-w+b,y0),new(w-b,y0),new(w,y0+b),new(w,y1-b),new(w-b,y1),new(-w+b,y1),new(-w,y1-b),new(-w,y0+b)};
                for(int j=0;j<8;j++)r[i,j]=new Vector3(xs[i],profile[j].Y,profile[j].X);
            }
            for(int i=0;i<xs.Length-1;i++)for(int j=0;j<8;j++){int k=(j+1)%8;Quad(r[i,j],r[i+1,j],r[i+1,k],r[i,k],tint);}
            HardFaces(true);
            for(int j=1;j<7;j++){Tri(r[0,0],r[0,j+1],r[0,j],tint);int n=xs.Length-1;Tri(r[n,0],r[n,j],r[n,j+1],tint);}
            HardFaces(false);
        }
    }
    private MeshInstance3D Authored(Sculpt s,Vector3 p,string pigment,Node3D? parent=null,float wear=.5f,FinishKind kind=FinishKind.Paint)
    {
        authoredMeshes++;
        var part=Mesh(s.Finish(),p,pigment,parent,wear,kind,true);
        if(kampung && (s.Animated || kind==FinishKind.Leaf) &&
            part.MaterialOverride is ShaderMaterial paint && !movingMaterials.Contains(paint))
            movingMaterials.Add(paint);
        return part;
    }
    private Color Shade(string hex,float variation=.16f)
    {
        var c=new Color(hex);return c.Lerp(R(0,1)>.55f?Colors.White:Colors.Black,R(0,variation));
    }
    private void BuildArtTrees()
    {
        var plants=Group("AuthoredVegetation",Vector3.Zero);
        var undergrowth=new Sculpt();
        // Hand-placed silhouettes frame the road and clinic, avoiding the walking area.
        Vector2[] locations={new(-8,-3),new(-10,0),new(-7,-7),new(7.8f,-4.8f),new(10,-6),new(11.0f,1.2f),new(-9,9),new(7.5f,9),new(12,8),new(-12,-7),new(3,-8),new(11,-1)};
        for(int i=0;i<locations.Length;i++){
            float h=R(2.8f,4.9f); var root=new Vector3(locations[i].X,Grade(locations[i].X,locations[i].Y)-.045f,locations[i].Y);
            var tree=Group("Tree_"+i,root,plants);
            var trunk=new Sculpt();var leaves=new Sculpt();
            var bend=new Vector3(R(-.3f,.3f),0,R(-.3f,.3f));
            var fork=new Vector3(bend.X,h*.57f,bend.Z);
            trunk.Tube(new[]{Vector3.Zero,new Vector3(-bend.X*.3f,h*.22f,0),fork,new Vector3(bend.X*1.5f,h*.83f,bend.Z)},new[]{h*.047f,h*.034f,h*.023f,h*.006f},new Color("#a8a197"),10,.20f);
            for(int b=0;b<9;b++){
                float a=b*2.39996f+R(-.22f,.22f);
                var radial=new Vector3(MathF.Cos(a),0,MathF.Sin(a));
                var start=fork+Vector3.Up*R(-.38f,.54f);
                var end=radial*h*R(.20f,.38f)+new Vector3(bend.X,h*R(.72f,.98f),bend.Z);
                var mid=start.Lerp(end,.55f)+Vector3.Up*.12f;
                trunk.Tube(new[]{start,mid,end},new[]{h*.018f,h*.011f,h*.003f},new Color("#b2a492"),6,.17f);
                for(int k=0;k<5;k++){
                    var twig=end+new Vector3(R(-.55f,.55f),R(-.15f,.36f),R(-.55f,.55f));
                    trunk.Tube(new[]{mid,twig},new[]{.025f,.004f},new Color("#bcb2a0"),5);
                    // Broadleaf clusters made of individually folded polygons, not spheres.
                    for(int l=0;l<60;l++){
                        float ang=R(0,Mathf.Tau),dist=MathF.Sqrt(R(0,1))*h*.105f;
                        var p=twig+new Vector3(MathF.Cos(ang)*dist,R(-.24f,.28f),MathF.Sin(ang)*dist);
                        var tip=p+new Vector3(MathF.Cos(ang)*R(.13f,.28f),R(-.06f,.10f),MathF.Sin(ang)*R(.13f,.28f));
                        leaves.Leaf(p,tip,R(.055f,.115f),Shade(new[]{"#839365","#b1ac75","#637a50","#9eaa76"}[(l+b)%4],.15f));leafCount++;
                    }
                }
            }
            for(int j=0;j<7;j++){
                float a=j*2.4f;
                var d=new Vector3(MathF.Cos(a),0,MathF.Sin(a));
                trunk.Tube(new[]{Vector3.Up*.45f,d*.25f+Vector3.Up*.13f,d*.47f-Vector3.Up*.02f,d*(.6f+.2f* MathF.Sin(a))-Vector3.Up*.15f},
                    new[]{.075f,.11f,.055f,.005f},new Color("#ac9674"),6,.23f);
            }
            Authored(trunk,Vector3.Zero,"#78634b",tree,.8f);
            Authored(leaves,Vector3.Zero,"#a6b296",tree,.18f);
        }
        // Dense but localized grasses and ferns, batched into one mesh.
        for(int i=0;i<1250;i++){
            float x=R(-15,15),z=R(-11,11);
            if((Math.Abs(x)<5.0f&&z>-5.15f&&z<2.2f)||(z>2.42f&&z<7.22f))continue;
            if(i%3!=0&&MathF.Sin(x*.8f+z*.6f)+MathF.Cos(z*1.6f)<-.3f)continue;
            var p=new Vector3(x,Grade(x,z)-.012f,z);
            for(int j=0;j<7;j++){
                float a=R(0,Mathf.Tau),h=R(.10f,.43f);
                var tip=p+new Vector3(MathF.Cos(a)*h*.7f,h,MathF.Sin(a)*h*.7f);
                undergrowth.Leaf(p,tip,R(.016f,.04f),Shade(new[]{"#77894b","#a3a16c","#65794c"}[j%3]));leafCount++;
            }
            if(i%15==0)for(int j=0;j<6;j++){
                float a=j*Mathf.Tau/6;var dir=new Vector3(MathF.Cos(a),0,MathF.Sin(a));
                for(int k=1;k<=6;k++){
                    var q=p+dir*k*.055f+Vector3.Up*(.17f*MathF.Sin(k*.37f));
                    var side=new Vector3(-dir.Z,0,dir.X);
                    undergrowth.Leaf(q,q+side*(.15f-k*.015f)+dir*.05f,.025f,new Color("#8e9b67"));
                    undergrowth.Leaf(q,q-side*(.15f-k*.015f)+dir*.05f,.025f,new Color("#778c5d"));leafCount+=2;
                }
            }
        }
        Authored(undergrowth,Vector3.Zero,"#a2af83",plants,.12f);
    }
}
