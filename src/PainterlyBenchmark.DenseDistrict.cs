using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private sealed record DenseSite(string Id,string Signage,float X,float Z,float Y,float W,float D,int Floors,int Roof,string Paint);
    private static readonly DenseSite[] DenseSites=[
        new("DI-01","BENGKEL LAS",-54.1f,36.3f,0,4.6f,6.4f,1,1,"#8b9b88"),
        new("DI-02","",-48.3f,35.8f,0,4.4f,5.8f,2,0,"#ba906f"),
        new("DI-03","TOKO KELONTONG",39.7f,35.6f,0,6.0f,6.5f,2,2,"#8baca2"),
        new("DI-04","",47.4f,36.0f,0,6.2f,7.4f,2,3,"#b6a17a"),
        new("DI-05","",28.6f,35.4f,0,2.6f,4.5f,1,1,"#936c51"),
        new("DI-06","CUCI MOTOR",-54.1f,55.5f,Mid,5.2f,5.4f,1,3,"#91a3a1"),
        new("DI-07","",41.5f,55.4f,Mid,5.9f,6.1f,2,0,"#bcaa91"),
        new("DI-08","PANGKAS RAMBUT",49.0f,56.1f,Mid,5.4f,6.7f,2,2,"#819e96"),
        new("DI-09","",-22.0f,54.5f,Mid,2.3f,3.7f,2,1,"#af8361"),
        new("DI-10","GUDANG",-54.2f,72.5f,Low,5.7f,5.2f,1,1,"#8b7861"),
        new("DI-11","",41.4f,72.8f,Low,5.8f,5.9f,2,3,"#a4a48a"),
        new("DI-12","AIR ISI ULANG",49.0f,73.0f,Low,5.3f,5.7f,2,0,"#79989a"),
        // Second row against the retaining walls, split at every public stair.
        new("DI-13","", -54.4f,46.1f,Mid,6.2f,4.7f,2,1,"#b19b82"),
        new("DI-14","JAHIT", -43.7f,46.5f,Mid,7.3f,4.9f,2,0,"#869d91"),
        new("DI-15","", -35.5f,46.1f,Mid,7.1f,4.6f,1,3,"#ad886b"),
        new("DI-16","", -23.7f,46.4f,Mid,7.4f,4.9f,2,2,"#a3a58e"),
        new("DI-17","KIOS", -15.4f,46.2f,Mid,8.1f,4.6f,1,1,"#7c9693"),
        new("DI-18","", -2.8f,46.5f,Mid,7.1f,5.0f,2,3,"#c1a17f"),
        new("DI-19","", 5.2f,46.1f,Mid,7.6f,4.6f,2,0,"#a78677"),
        new("DI-20","WARUNG",17.4f,46.4f,Mid,6.8f,4.9f,2,2,"#839e9a"),
        new("DI-21","",25.1f,46.1f,Mid,6.8f,4.6f,2,1,"#b29c78"),
        new("DI-22","",36.3f,46.3f,Mid,3.1f,4.7f,1,3,"#9c876e"),
        new("DI-23","", -54.4f,64.0f,Low,6.4f,3.5f,2,3,"#a9987b"),
        new("DI-24","", -47.2f,63.7f,Low,5.9f,3.2f,1,1,"#7e9990"),
        new("DI-25","", -36.7f,64.0f,Low,6.5f,3.5f,2,0,"#a47e66"),
        new("DI-26","LAUNDRY", -29.4f,63.6f,Low,6.1f,3.1f,1,2,"#8ca2a2"),
        new("DI-27","", -22.5f,63.35f,Low,7.1f,2.85f,2,1,"#b39c85"),
        new("DI-28","", -10.7f,63.8f,Low,7.7f,3.3f,2,3,"#8e9a80"),
        new("DI-29","", -2.1f,63.6f,Low,7.9f,3.1f,2,0,"#bb9777"),
        new("DI-30","KIOS",10.4f,63.8f,Low,5.6f,3.3f,1,1,"#a68b6e"),
        new("DI-31","",16.8f,63.8f,Low,5.8f,3.3f,2,2,"#90a199"),
        new("DI-32","",23.4f,63.6f,Low,5.4f,3.1f,2,3,"#ba9479"),
        new("DI-33","",33.3f,63.9f,Low,5.6f,3.4f,1,0,"#8d9d8c")
    ];
    private readonly List<(DenseSite site,Node3D root)> denseBuildings=new();
    private Vector2[] DenseFoot(DenseSite p)=>[new(p.X,p.Z),new(p.X+p.W,p.Z),new(p.X+p.W,p.Z-p.D),new(p.X,p.Z-p.D)];
    private void LegacyDenseDistrict(){
        var parent=Group("AuthoredInfill",Vector3.Zero,districtRoot);
        for(int k=0;k<DenseSites.Length;k++){
            var p=DenseSites[k];float w=p.W,d=p.D,h=p.Floors*2.72f;
            var n=Group(p.Id,new(p.X,p.Y,p.Z),parent);
            denseBuildings.Add((p,n));
            Solid(n,new(w/2,h/2,-d/2),new(w,h,d));
            var wall=new Joinery();var trim=new Joinery();var timber=new Joinery();var metal=new Joinery();var roof=new Joinery();
            wall.Plank(w/2,h/2,-d/2,w,h,d,p.Paint);
            wall.Plank(w/2,.18f,-d/2,w+.04f,.36f,d+.04f,"#776c5f");
            for(int i=0;i<p.Floors;i++){
                float y=i*2.72f;
                string upper=k%3==0?"#bdab94":k%3==1?"#7e9487":"#a37f65";
                if(i>0)wall.Plank(w/2,y+1.36f,.014f,w-.05f,2.68f,.055f,upper);
                if((k+i)%3==0)for(int row=0;row<7;row++)for(int j=0;j<(int)(w/.24f);j++){
                    float x=.12f+j*.24f+.12f*(row%2);
                    if(x+.11f>w-.08f || (i==0&&Abs(x-w*.48f)<1.23f))continue;
                    wall.Plank(x,y+.49f+row*.088f,.047f,.23f,.077f,.026f,(j+row)%5==0?"#af7255":"#8e5642");
                }
                else if(i>0)for(float x=.085f;x<w-.08f;x+=.18f)
                    timber.Plank(x,y+1.35f,.055f,.17f,2.65f,.04f,(k+i)%2==0?"#94856a":"#73867d");
                trim.Plank(w/2,y+2.67f,.015f,w+.12f,.13f,.16f,"#a69b87");
                foreach(float x in new[]{.13f,w-.13f})trim.Plank(x,y+1.36f,.027f,.21f,2.72f,.12f,"#817b6c");
                if(i==0){
                    float door=p.Signage.Length>0?Min(w-.8f,2.25f):.94f, dx=w*.48f;
                    trim.Plank(dx,y+1.05f,.07f,door+.16f,2.16f,.12f,"#5b5146");
                    if(p.Signage.Length>0)for(int j=0;j<24;j++)
                        metal.Plank(dx,y+.052f+j*.084f,.148f,door,.073f,.035f,(j+k)%5==0?"#8d938a":"#5e6e69");
                    else for(int j=0;j<7;j++)timber.Plank(dx-door/2+(j+.5f)*door/7,y+1.04f,.15f,door/7-.01f,2.06f,.035f,"#6b7966");
                    trim.Plank(dx+.24f,y+.96f,.192f,.037f,.18f,.06f,"#c0ad83");
                }
                int count=w>4.4f?2:1;
                for(int j=0;j<count;j++){
                    if(i==0 && (p.Signage.Length>0||j>0))continue;
                    float x=i==0?w*.81f:w*(j+.5f)/count;
                    float ww=Min(i==0?.68f:1.18f,w*.32f),yy=y+(i==0?1.63f:1.52f);
                    trim.Plank(x,yy,.108f,ww+.11f,1.16f,.1f,"#625648");
                    timber.Plank(x,yy,.17f,ww,1.04f,.035f,"#374b4d");
                    for(int a=1;a<=3;a++)metal.Plank(x-ww/2+a*ww/4,yy,.20f,.027f,1.04f,.035f,"#9b9a89");
                    trim.Plank(x,yy-.55f,.23f,ww+.16f,.09f,.24f,"#a79b85");
                }
                for(int j=0;j<2;j++){
                    float z=-d*(j+.5f)/2;
                    foreach(float x in new[]{-.04f,w+.04f}){
                        trim.Plank(x,y+1.81f,z,.08f,.64f,.95f,"#5b6055");
                        for(int a=0;a<4;a++)timber.Plank(x,y+1.58f+a*.14f,z,.10f,.07f,.89f,"#8f927f");
                    }
                }
            }
            if(p.Roof==2)DenseRoof(p,n,wall,roof,h,k);
            else SalvageRoof(roof,wall,w,d,h,k+71);
            float aw=Min(.64f,w*.16f);
            for(int i=0;i<(int)(w/.19f);i++){
                float x=.095f+i*.19f;
                metal.Shape.FlatQuad(new(x-.095f,2.47f,.02f),new(x+.095f,2.47f,.02f),
                    new(x+.095f,2.26f,aw),new(x-.095f,2.26f,aw),new Color(i%4==0?"#a3a49a":"#718680"));
            }
            metal.Plank(w/2,2.25f,aw,w,.055f,.052f,"#635c4c");
            if(p.Signage.Length>0){
                float ww=Min(w-.25f,3.7f);
                trim.Plank(w/2,2.53f,.12f,ww,.36f,.08f,"#e1c892");
                Sign(n,p.Signage,new(w/2,2.53f,.17f),Min(.22f,ww/p.Signage.Length*1.55f));
            }
            metal.Beam(new(w-.18f,2.65f,.06f),new(w-.18f,.19f,.08f),.043f,"#777f77");
            Place(wall,p.Paint,n,.20f+(.04f*(k%4)),FinishKind.Limewash);
            Place(trim,"#b5a78e",n,.33f,FinishKind.Concrete);
            Place(timber,"#a49375",n,.4f,FinishKind.Wood);
            Place(metal,"#959c8d",n,.4f,FinishKind.Zinc);
            Place(roof,"#c0a88a",n,.48f,p.Roof==2?FinishKind.Concrete:FinishKind.Zinc);
            DenseIdentity(p,n,k);
            for(int level=0;level<p.Floors;level++){
                var cladding=Group($"Salvage-{level}",Vector3.Up*(level*2.72f),n);
                SalvageSkin(cladding,w,d,2.72f,k+level*19,true);
                if(level==0)SalvageTarp(cladding,w,2.59f,k+13);
                // Keep all cladding meshes direct children so existing cutaway
                // controls them alongside the other opaque shell surfaces.
                foreach(var m in cladding.GetChildren().OfType<MeshInstance3D>().ToArray())
                    m.Reparent(n,true);
            }
            renovatedDense++;
            // When an opaque house obstructs the isometric player view, retain
            // a readable sealed footprint instead of a misleading empty lot.
            var cut=Group("CutFootprint",Vector3.Zero,n);
            var cutMesh=new Joinery();
            cutMesh.Plank(w/2,.026f,-d/2,w-.04f,.052f,d-.04f,"#82796a");
            foreach(float x in new[]{.085f,w-.085f})cutMesh.Plank(x,.23f,-d/2,.17f,.46f,d,"#a29a83");
            foreach(float z in new[]{-.085f,-d+.085f})cutMesh.Plank(w/2,.23f,z,w-.34f,.46f,.17f,"#a29a83");
            // Hatched foundation surface indicates a closed non-explorable building.
            for(float x=.26f;x<w-.20f;x+=.41f)
                cutMesh.Plank(x,.057f,-d/2,.029f,.006f,d-.40f,"#6c665d");
            Place(cutMesh,"#b6ad99",cut,.42f,FinishKind.Concrete);
            foreach(var m in cut.GetChildren().OfType<MeshInstance3D>())m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            cut.Visible=false;
            foreach(var mesh in n.GetChildren().OfType<MeshInstance3D>().ToArray()){
                if(mesh.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off)continue;
                mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                n.AddChild(new MeshInstance3D{Mesh=mesh.Mesh,Transform=mesh.Transform,CastShadow=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly});
            }
        }
        DenseGround();
    }
    private void DenseRoof(DenseSite p,Node3D n,Joinery wall,Joinery roof,float h,int k){
        float w=p.W,d=p.D,over=.10f;
        if(p.Roof==2){
            roof.Plank(w/2,h+.045f,-d/2,w+.19f,.15f,d+.19f,"#8c8d82");
            foreach(float x in new[]{.05f,w-.05f})wall.Plank(x,h+.29f,-d/2,.10f,.53f,d);
            foreach(float z in new[]{-.05f,-d+.05f})wall.Plank(w/2,h+.29f,z,w,.53f,.10f);
            float ww=w*.48f,dd=d*.38f;
            wall.Plank(w*.69f,h+.92f,-d*.70f,ww,1.73f,dd,"#9e9984");
            roof.Plank(w*.69f,h+1.82f,-d*.70f,ww+.18f,.12f,dd+.2f,"#697a75");
            Solid(n,new(w*.69f,h+.92f,-d*.70f),new(ww,1.73f,dd));
        }else{
            float H(float x,float z)=>p.Roof==1?h+.32f+.7f*(z+d)/d:
                p.Roof==3?h+.34f+1.00f*(1-Abs(2*x/w-1)):h+.34f+1.35f*(1-Abs(2*(z+d)/d-1));
            int nx=2*(int)Ceiling(w/.38f),nz=p.Roof==0?2:1;
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
                float x0=-over+(w+2*over)*i/nx,x1=-over+(w+2*over)*(i+1)/nx;
                float z0=-d-over+(d+2*over)*j/nz,z1=-d-over+(d+2*over)*(j+1)/nz;
                Vector3 P(float x,float z)=>new(x,H(Mathf.Clamp(x,0,w),Mathf.Clamp(z,-d,0))+.018f*(i%2),z);
                var color=new Color(p.Roof==0?"#9c6044":p.Roof==1?"#7f8b89":"#777269").Darkened(.036f*((i+k)%4));
                roof.Shape.FlatQuad(P(x0,z0),P(x1,z0),P(x1,z1),P(x0,z1),color);
            }
            foreach(float z in new[]{0f,-d})for(int i=0;i<16;i++){
                float x0=w*i/16,x1=w*(i+1)/16;
                wall.Shape.FlatQuad(new(x0,h,z),new(x1,h,z),new(x1,H(x1,z),z),new(x0,H(x0,z),z),new Color(p.Paint));
            }
            foreach(float x in new[]{0f,w})for(int i=0;i<16;i++){
                float z0=-d*i/16,z1=-d*(i+1)/16;
                wall.Shape.FlatQuad(new(x,h,z0),new(x,h,z1),new(x,H(x,z1),z1),new(x,H(x,z0),z0),new Color(p.Paint));
            }
        }
    }
    private void DenseGround(){
        var patch=new Joinery();
        for(int row=0;row<3;row++){
            float y=row*Mid,z=new[]{38.75f,58.95f,75.15f}[row];
            for(int i=0;i<46;i++){
                float x=-54+i*2.38f;
                float width=.65f+Abs(Sin(i*7.13f+row))*1.03f;
                float depth=.29f+Abs(Cos(i*3.29f))*.34f;
                patch.Plank(x,y+.024f,z+.27f*Sin(i*2.21f),width,.016f,depth,i%4==0?"#746c5d":i%3==0?"#9f9785":"#b0a58c");
                if(i%3==0)patch.Plank(x,y+.035f,z+.19f,width*.74f,.007f,.023f,"#625d50");
            }
        }
        // Actual back lanes between both rows: mixed slab patches and covered
        // service drains, kept flush with the established walking plane.
        var gutter=new Joinery();
        foreach(var (y,z) in new[]{(Mid,47.65f),(Low,64.63f)}){
            for(float x=-55;x<39.5f;x+=.62f){
                if(District.Stairs.Any(f=>f.Bottom[1]==y && Abs(f.Bottom[0]-x)<1.35f))continue;
                for(int r=0;r<3;r++){
                    float zz=z+(r-1)*.30f;
                    bool occupied=DenseSites.Any(b=>Abs(b.Y-y)<.01f && x+.31f>b.X && x-.31f<b.X+b.W && zz>b.Z-b.D-.13f && zz<b.Z+.13f)
                        || District.Plots.Any(b=>Abs(b.Ground-y)<.01f && Geometry2D.IsPointInPolygon(new(x,zz),b.Footprint));
                    if(!occupied)patch.Plank(x,y+.017f,zz,.609f,.012f,.291f,(int)(Abs(x)*7+r)%5==0?"#81796b":"#a7a18f");
                }
                gutter.Plank(x,y+.025f,z-.53f,.61f,.015f,.105f,"#52564c");
                for(int a=0;a<3;a++)gutter.Plank(x-.20f+a*.20f,y+.037f,z-.53f,.028f,.008f,.105f,"#817c6d");
            }
        }
        Place(gutter,"#888173",districtRoot,.66f,FinishKind.Iron);
        Place(patch,"#b5a98f",districtRoot,.68f,FinishKind.Concrete);
    }
    private void DenseCutaway(Vector3 p,bool overview){
        foreach(var (site,n) in denseBuildings){
            float h=site.Floors*2.72f+2.0f;
            var box=new Aabb(new(-.12f,0,-site.D-.12f),new(site.W+.24f,h,site.D+.77f));
            bool show=overview||!box.IntersectsSegment(n.ToLocal(p+Vector3.Up*.83f),n.ToLocal(p+viewAxis*19));
            foreach(var m in n.GetChildren().OfType<MeshInstance3D>())
                if(m.CastShadow!=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)m.Visible=show;
            foreach(var label in n.GetChildren().OfType<Label3D>())label.Visible=show;
            if(n.GetNodeOrNull<Node3D>("CutFootprint") is {} cut)cut.Visible=!show;
            DenseHomeCutaway(n,p,overview,show);
        }
    }
    private void CheckDenseDistrict(){
        Expect(extensionFinishes.Count==115 && extensionFinishes.Select(s=>s.id).Distinct().Count()==115 &&
            extensionFinishes.All(s=>s.meshes.Length>0),"28 river plots, 33 infill plots and 54 named bank homes indexed for weathering");
        var interiors=lots.Concat(riverLots).Select(l=>(l.Id,center:l.Point(l.W/2,0,-l.D/2)))
            .Concat(shoreInteriors.Values.Select(h=>(h.Id,h.Plan.ToGlobal(new(h.Width/2,0,-h.Depth/2)))))
            .Concat(denseHomeInteriors.Select(h=>(h.Id,h.Plan.ToGlobal(new(h.Width/2,0,-h.Depth/2))))).ToArray();
        foreach(var (id,center) in interiors)
            Expect(MeterTarget(center)>.05f,$"{id} interior meters local shelter");
        Expect(MeterTarget(new(65,0,100))==0,"open river margin meters full sky");
        var map=GetWorld3D().NavigationMap;
        var space=GetWorld3D().DirectSpaceState;
        var planned=District.Plots.Select(p=>p.Footprint).ToArray();
        int clear=0,paths=0,solid=0;
        foreach(var (p,n) in denseBuildings){
            var poly=DenseFoot(p);
            if(planned.All(f=>Geometry2D.IntersectPolygons(f,poly).Count==0)&&
                DenseSites.Where(q=>q!=p).All(q=>Geometry2D.IntersectPolygons(DenseFoot(q),poly).Count==0)&&
                poly.All(v=>Abs(SiteElevation(v.X,v.Y)-p.Y)<.001f) && District.Stairs.All(f=> f.Bottom[1]!=p.Y || p.Z < f.Top[2] || p.Z-p.D > f.Bottom[2]+.8f || p.X+p.W < f.Top[0]-f.Width/2-.45f || p.X > f.Top[0]+f.Width/2+.45f))clear++;
            var goal=new Vector3(p.X+p.W/2,p.Y,p.Z+.65f);
            var path=NavigationServer3D.MapGetPath(map,walker.Position,goal,true);
            if(path.Length>0&&path[^1].DistanceTo(goal)<.40f)paths++;
            else GD.Print($"Dense route miss {p.Id} {goal} end={path.LastOrDefault()}");
            // Probe the left return on working doors, not the open aperture.
            goal.X=p.X+.08f;
            using var ray=PhysicsRayQueryParameters3D.Create(goal+Vector3.Up,goal+Vector3.Up-Vector3.Back*1.1f);
            if(space.IntersectRay(ray).Count>0)solid++;
        }
        Expect(denseBuildings.Count==DenseSites.Length&&clear==DenseSites.Length,$"dense infill disjoint foundations {clear}/{DenseSites.Length}");
        Expect(paths==DenseSites.Length,$"dense infill approach routes {paths}/{DenseSites.Length}");
        Expect(solid==DenseSites.Length,$"dense infill solid front walls {solid}/{DenseSites.Length}");
        Expect(DenseSites.Select(p=>p.Roof).Distinct().Count()==4,"four authored infill roof profiles");
        Expect(builtShackPlans.Count==18,"18 distinct authored massing/material combinations");
        var (site,root)=denseBuildings.Single(b=>b.site.Id=="DI-23");
        var point=root.GlobalPosition+new Vector3(site.W/2,0,-site.D/2)-Vector3.Up*.05f;
        DenseCutaway(point,false);
        Expect(root.GetNode<Node3D>("CutFootprint").Visible,"dense cutaway retains sealed footprint");
        DenseCutaway(point,true);
        Expect(denseBuildings.All(b=>!b.root.GetNode<Node3D>("CutFootprint").Visible),"dense first-person restores all shells");
        GD.Print($"DENSE structures={60+denseBuildings.Count} footprint_added_m2={DenseSites.Sum(p=>p.W*p.D):F2}");
    }
}
