using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private sealed record StoreyView(Node3D Root,Node3D Full,Node3D Low,Node3D Flight,Node3D Front);
    private ShaderMaterial? plasterCeiling;
    private static readonly List<StoreyView> tanpaLantai=new();
    private List<StoreyView> storeys=>visitPlan?.Tampilan??tanpaLantai;
    private readonly Dictionary<FinishKind,ShaderMaterial> dryFinishes=new();
    private sealed class KitRoom(PainterlyBenchmark game,Node3D root){
        private readonly Dictionary<FinishKind,Joinery> parts=new();
        private Joinery? clear;
        public Joinery ClearPane=>clear??=new Joinery();
        public Joinery Part(FinishKind k){
            if(!parts.TryGetValue(k,out var j))parts[k]=j=new Joinery();
            return j;
        }
        public void Box(float x,float y,float z,float w,float height,float depth,string color,FinishKind k=FinishKind.Wood)
            =>Part(k).Plank(x,y,z,w,height,depth,color);
        public void Rod(Vector3 a,Vector3 b,float r,string tint,FinishKind k=FinishKind.Iron)
            =>Part(k).Beam(a,b,r,tint,10);
        public void Finish(){
            if(clear!=null && clear.Shape.Triangles>0)root.AddChild(Titip(new MeshInstance3D{
                Name="Kaca bening",MaterialOverride=game.V2CounterGlass(),
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off},clear.Shape.Finish()));
            foreach(var (kind,j) in parts){
                if(j.Shape.Triangles==0)continue;
                if(!game.dryFinishes.TryGetValue(kind,out var mat)){
                    mat=game.KotaMaterial(new Color("#d1bc9e"),.31f,kind,true);
                    game.dryFinishes.Add(kind,mat);
                }
                root.AddChild(Titip(new MeshInstance3D{MaterialOverride=mat},j.Shape.Finish()));
            }
        }
    }
    private Node3D LocalRoom(Node3D parent,string name,Vector2 at,Vector2 axis){
        var node=Group(name,new(at.X,0,at.Y),parent);
        node.RotateY(Atan2(axis.X,axis.Y));
        return node;
    }
    private void ShowStorey(){
        if(visitPlan is not {} p)return;
        bool cut=!firstPerson && Indoors;
        for(int f=0;f<storeys.Count;f++){
            var s=storeys[f];
            s.Root.Visible=!cut || (flight<0?f==level:f==flight || f==flight+1);
            s.Low.Visible=cut;s.Full.Visible=!cut;
            s.Flight.Visible=!cut || f<=level || f==flight;
            // Show the run and treads in plan. The real flight stays at
            // full height during traversal, including its physical rail.
            s.Flight.Scale=new(1,cut && f==level && flight<0?.095f:1,1);
            s.Front.Visible=f==0;
            s.Front.Scale=new(1,cut?.16f:1,1);
            foreach(var b in p.Levels[f])if(b.Leaf!=null)b.Leaf.Scale=b.Leaf.Scale with{Y=cut?.21f:1};
        }
    }
    private void FurnishHouse(HousePlan plan){
        var h=plan.Home;
        if(plasterCeiling==null){
            plasterCeiling=KotaMaterial(new Color("#e3dbc6"),.04f,FinishKind.Paint,true);
            plasterCeiling.SetShaderParameter("soffit",true);
        }
        h.Inside=Group($"Dalam {h.Key}",new(0,plan.Base,0));
        for(int f=0;f<h.Floors;f++){
            var root=Group($"Lantai {f+1}",Vector3.Up*(plan.Rise*f),h.Inside);
            var full=Group("Utuh",Vector3.Zero,root);
            var low=Group("Potongan",Vector3.Zero,root);
            var stair=Group("Naik",Vector3.Zero,root);
            var face=Group("Daun depan",Vector3.Zero,root);
            plan.Tampilan.Add(new(root,full,low,stair,face));
            var slab=new KitRoom(this,root);var skin=new KitRoom(this,full);var curb=new KitRoom(this,low);
            var underside=new Joinery();
            var lining=V2LiningFor(plan,f);
            var finish=FinishKind.Ceramic;
            var tile=slab.Part(finish);
            tile.Shape.FloorCourse=(h.Door,h.V[0].DirectionTo(h.V[1]));
            var triangles=Geometry2D.TriangulatePolygon(h.V);
            for(int i=0;i<triangles.Length;i+=3){
                var a=h.V[triangles[i]];var b=h.V[triangles[i+1]];var c=h.V[triangles[i+2]];
                var rim=new List<Vector2>{a,b,c};
                string tint=lining.Floor;
                if(f==0)Surface(rim,tile,0,tint);
                if(plan.Flight is {} s){
                    // Clip the original triangulation against four sides of
                    // the shaft. Keep each outside strip exactly once.
                    foreach(var axis in new[]{s.D,-s.D,s.U,-s.U}){
                        float extent=Abs(axis.Dot(s.D))>.5f?s.L/2:s.W/2;
                        var inside=new List<Vector2>();var outside=new List<Vector2>();
                        if(rim.Count<3)break;
                        var prev=rim[^1];
                        float Dist(Vector2 p)=>(p-s.C).Dot(axis)-extent;
                        foreach(var q in rim){
                            float l=Dist(prev),r=Dist(q);
                            if((l>0)!=(r>0)){
                                var cut=prev.Lerp(q,l/(l-r));inside.Add(cut);outside.Add(cut);
                            }
                            (r>0?outside:inside).Add(q);prev=q;
                        }
                        if(f>0)Surface(outside,tile,0,tint);
                        if(f<h.Floors-1)Surface(outside,underside,plan.Rise-.065f,"#e1decd");
                        rim=inside;
                    }
                }
                if(f==h.Floors-1)Surface(new(){a,b,c},underside,plan.Rise-.065f,"#e1decd");
            }
            void Surface(List<Vector2> ring,Joinery target,float y,string tint){
                Vector3 V(Vector2 a)=>new(a.X,y,a.Y);
                for(int i=1;i+1<ring.Count;i++){
                    var a=ring[0];var b=ring[i];var c=ring[i+1];
                    if(Abs((b-a).Cross(c-a))>.000001f)target.Shape.FlatTri(V(a),V(b),V(c),new(tint));
                }
            }
            for(int i=0;i<h.V.Length;i++){
                var a=h.V[i];var b=h.V[(i+1)%h.V.Length];
                var u=a.DirectionTo(b);var inward=-u.Orthogonal();
                float w=a.DistanceTo(b);
                Vector3 V(float x,float y,float inset=.009f){
                    var p=a+u*x+inward*inset;return new(p.X,y,p.Y);
                }
                var splashes=V2Splashes(plan,f,i);
                void Wall(float l,float r,float from,float to)=>V2DrawLining(skin,curb,lining,splashes,
                    a,u,l,r,from,to,(x,y,inset)=>V(x,y,inset));
                V2SashCut[] openings=new V2SashCut[2];
                int n=V2Cuts(h,f,i,Grade(h.Door)+.078f-plan.Base,openings,false);
                // Cut only pane spans within this solid portion; the actual
                // front door opening and its moving leaf remain independent.
                void Paneled(float left,float right){
                    float at=left;
                    for(int j=0;j<n;j++){
                        var c=openings[j];float a=c.X-c.Half,b=c.X+c.Half;
                        if(a<left-.001f || b>right+.001f)continue;
                        if(a>at+.001f)Wall(at,a,0,plan.Rise);
                        Wall(a,b,0,c.Sill);Wall(a,b,c.Head,plan.Rise);
                        V2BuildSash(skin,c,(x,y,z)=>V(x,y,z));at=b;
                    }
                    if(right>at+.001f)Wall(at,right,0,plan.Rise);
                }
                if(i==0 && f==0){
                    float l=(w-h.EntryWidth)/2,r=l+h.EntryWidth;
                    Paneled(0,l);Paneled(r,w);Wall(l,r,2.25f,plan.Rise);
                    var door=new KitRoom(this,LocalRoom(face,"Kayu",h.Door,-h.Out));
                    door.Box(0,1.12f,.018f,h.EntryWidth,2.24f,.034f,"#794634");
                    door.Box(.28f,1,.05f,.08f,.12f,.06f,"#d4a04c",FinishKind.Iron);door.Finish();
                }else Paneled(0,w);
            }
            V2CeilingJoists(plan,f,skin);
            if(f==0)KAResidentialThreshold(h,full);
            if(f==0 && h.Use<14){
                // The entry pad has 38 cm of free radius even in the narrowest terrace.
                // The woven mat is walkable and doubles as a seat. Tiny plots
                // keep a rolled quilt in the overhead rack until night.
                var mat=new KitRoom(this,LocalRoom(root,"Tikar",h.Door-h.Out*.42f,-h.Out));
                mat.Box(0,.008f,0,.57f,.015f,.48f,"#b76c30",FinishKind.Fabric);
                foreach(int side in new[]{-1,1})
                    mat.Box(side*.211f,.017f,0,.032f,.004f,.46f,"#f6d595",FinishKind.Fabric);
                mat.Finish();
                if(!V2WorkingShop(h) && h.Floors==1 && !plan.Levels[0].Any(b=>b.Kind is "Lipat" or "Kamar" or "Tirai")){
                    var quilt=new KitRoom(this,LocalRoom(full,"Kasur gulung",h.Door-h.Out*.42f,-h.Out));
                    quilt.Box(0,2.25f,0,.55f,.055f,.38f,"#80603e");
                    quilt.Rod(new(-.25f,2.42f,0),new(.25f,2.42f,0),.14f,"#b05238",FinishKind.Fabric);
                    quilt.Finish();
                }
            }
            if(underside.Shape.Triangles>0)
                full.AddChild(Titip(new MeshInstance3D{Name="Plafon",MaterialOverride=plasterCeiling},underside.Shape.Finish()));
            slab.Finish();skin.Finish();curb.Finish();
            if(plan.Flight is {} steps)BuildFlight(plan,f,steps,stair,root);
            foreach(var b in plan.Levels[f])FurnishSpace(plan,b,f,root,full,low);
            var centre=plan.Levels[f].OrderBy(b=>b.Pad.DistanceTo(h.Centre)).FirstOrDefault()?.Pad??h.Door-h.Out*.44f;
            RoomLight(root,full,centre,plan.Rise,h.Use>0 && f==0,1.08f);
            foreach(var b in plan.Levels[f].Where(b=>b.Kind is "Kamar" or "Dapur" or "Periksa" or "WC"))
                RoomLight(root,full,b.C,plan.Rise,b.Kind!="Kamar",.51f,Min(.61f,Min(b.W,b.L)*.78f));
        }
    }
    private void RoomLight(Node3D root,Node3D full,Vector2 p,float rise,bool white,float energy,float length=.61f){
        var c=new Color(white?"#e3f7ff":"#ffcb87");
        root.AddChild(new OmniLight3D{Position=new(p.X,rise-.55f,p.Y),LightColor=c,LightEnergy=energy,
            OmniRange=energy>.8f?5.4f:3f,OmniAttenuation=1.36f,ShadowEnabled=false});
        full.AddChild(new MeshInstance3D{Position=new(p.X,rise-.18f,p.Y),
            Mesh=new BoxMesh{Size=new(white?length:.14f,.115f,.14f)},
            MaterialOverride=new StandardMaterial3D{AlbedoColor=c,EmissionEnabled=true,Emission=c,EmissionEnergyMultiplier=2}});
    }
    private void BuildFlight(HousePlan plan,int f,Space b,Node3D stairs,Node3D floor){
        float half=b.L/2,side=b.W/2-.018f;
        var k=new KitRoom(this,LocalRoom(stairs,"Undakan",b.C,b.D));
        if(f<plan.Home.Floors-1){
            int count=(int)Ceiling(plan.Rise/.191f);
            float step=b.L/count,rise=plan.Rise/count;
            for(int i=0;i<count;i++){
                float z=-half+(i+.5f)*step;
                k.Box(0,(i+1)*rise-.037f,z,b.W-.02f,.074f,step,i%2==0?"#b47040":"#c28a51");
                k.Box(0,(i+.5f)*rise,z-step/2+.015f,b.W-.04f,rise,.03f,"#754832");
                if(i%3==0)foreach(int sign in new[]{-1,1})k.Box(sign*side,(i+.5f)*rise+.45f,z,.034f,.91f,.034f,"#375b5c",FinishKind.Iron);
            }
            foreach(int sign in new[]{-1,1})k.Rod(new(side*sign,.91f,-half),new(side*sign,plan.Rise+.91f,half),.017f,"#683126");
        }
        k.Finish();
        if(f==0)return;
        var rail=new KitRoom(this,LocalRoom(floor,"Bordes",b.C,b.D));
        foreach(int sign in new[]{-1,1}){
            rail.Box(side*sign,.88f,0,.034f,.065f,b.L,"#613b24");
            for(int j=0;j<=8;j++)rail.Box(side*sign,.44f,(j-4)*b.L*.123f,.03f,.88f,.03f,"#355957",FinishKind.Iron);
        }
        if(f==plan.Home.Floors-1)rail.Box(0,.44f,-half+.025f,b.W,.88f,.046f,"#467475");
        rail.Finish();
    }
}
