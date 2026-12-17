using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly List<Plant> riparian=new();
    private void RiverGardens(){
        var rng=new System.Random(271);
        float Next()=>rng.NextSingle();
        void PlantAt(Species kind,Vector3 p,float size,float? yaw=null)
            { if(!DenseSites.Any(b=>p.X>b.X-.15f && p.X<b.X+b.W+.15f && p.Z>b.Z-b.D-.15f && p.Z<b.Z+.15f && Abs(p.Y-b.Y)<.15f))riparian.Add(new(kind,p,size,yaw??Next()*Mathf.Tau)); }
        var pots=new Joinery();
        var canopy=new Joinery();var fixings=new Joinery();
        int transitionSeed=270;
        foreach(var l in District.Plots.Skip(32)){
            var p=l.Footprint;
            var side=l.Front.Cross(Vector3.Up);
            var anchor=new Vector3(p[0].X,l.Ground,p[0].Y)+l.Front*.31f;
            for(int i=0;i<3;i++){
                float h=.19f+.16f*Next();
                var foot=anchor-side*(.36f+i*.39f);
                var top=foot+Vector3.Up*h;
                pots.Shape.Tube([foot,top-Vector3.Up*.036f,top],[.108f,.15f,.173f],
                    new(i==0?"#9e5735":i==1?"#5a7367":"#be884e"),10,0);
                pots.Beam(top,top+Vector3.Up*.006f,.145f,"#372d23",10);
                PlantAt(i==1?Species.Grass:Species.Shrub,top,.42f+Next()*.39f);
            }
            var end=new Vector3(p[1].X,l.Ground,p[1].Y);
            if(Next()<.71f)PlantAt(Species.Vine,end+side*.72f+l.Front*.094f,.94f,Mathf.DegToRad(l.Yaw));
            PlantAt(Species.Shrub,end+side*.5f+l.Front*.37f,.84f);
            // Continuity above the walkway: masonry upper fronts gain small patched
            // awnings; lower fronts use deeper overlapping salvaged panels.
            // These hang above player headroom and add no ground collider.
            int seed=transitionSeed++;
            var start=new Vector3(p[0].X,l.Ground,p[0].Y);
            var across=(end-start);
            float facadeWidth=across.Length();
            if(facadeWidth>2.4f && seed%4!=1){
                var along=across/facadeWidth;
                var outward=l.Front.Normalized();
                var panelWidth=Min(facadeWidth*.50f,1.35f+Fr(seed,5,13)*1.1f);
                var pin=start+along*(seed%2==0?.16f:facadeWidth-panelWidth-.16f);
                float tier=Mathf.Clamp(-l.Ground/Max(.1f,-Low),0f,1f);
                float depth=.39f+tier*.32f+Fr(seed,5,14)*.17f;
                float lip=.11f+tier*.11f;
                string[] reused=["#6c7771","#7e7e6d","#806b59","#56666b","#9e896e"];
                var high=pin+Vector3.Up*2.82f;
                Vector3 A(float x,float d)=>high+along*x+outward*d-
                    Vector3.Up*(lip*d/depth+.035f*Sin(x*3f+seed)*d/depth);
                for(int k=0;k<5;k++){
                    float x0=panelWidth*k/5f,x1=panelWidth*(k+1)/5f;
                    float d=depth*(.89f+.15f*Fr(seed,k,16));
                    var c=new Color(Pick(reused,seed+k/2));
                    canopy.Shape.FlatQuad(A(x0,0),A(x1,0),A(x1,d),A(x0,d),c);
                    var under=Vector3.Down*.011f;
                    canopy.Shape.FlatQuad(A(x0,d)+under,A(x1,d)+under,A(x1,0)+under,A(x0,0)+under,c.Darkened(.14f));
                }
                fixings.Beam(A(0,0),A(0,depth),.024f,"#675348",5);
                fixings.Beam(A(panelWidth,0),A(panelWidth,depth),.024f,"#675348",5);
            }
        }
        Place(pots,"#b69b75",districtRoot);
        Place(canopy,"#a39b8c",districtRoot,.42f,FinishKind.Paint);
        Place(fixings,"#8a7564",districtRoot,.67f,FinishKind.Wood);
        for(int i=-54;i<55;i++){
            // Colonies follow the bank and damp joints, away from bridges and stair mouths.
            foreach(int side in new[]{1,2}){
                if(District.Bridges.Any(b=>Abs(b.X-i)<2.7f))continue;
                float sign=side==1?-1:1;
                for(int j=0;j<7;j++){
                    float x=i+Next();
                    float z=District.Bank(x,side)+sign*(.24f+Next()*.41f);
                    PlantAt(j==0&&i%3==0?Species.Shrub:Species.Grass,new(x,Low,z),.65f+.7f*Next());
                }
                if(i%7==0){
                    var p=new Vector3(i,Low,District.Bank(i,side)+sign*.62f);
                    if(side==2||p.Z>77.68f)PlantAt(i%2==0?Species.Bambu:Species.Pisang,p,.69f+.22f*Next());
                }
            }
            foreach(int z in new[]{41,60}){
                if(i>38 || District.Stairs.Any(f=>f.Top[2]==z&&Abs(f.Top[0]-i)<2.4f))continue;
                float y=z==41?Mid:Low;
                for(int j=0;j<5;j++){
                    float x=i+Next();
                    PlantAt(j==0?Species.Grass:Species.Moss,new(x,y,z+.19f+Next()*.13f),.68f+Next()*.48f);
                }
                if(i%3==0)PlantAt(Species.Vine,new(i,y,z+.113f),.71f+Next(),0);
                if(i%9==0)PlantAt(Species.Pisang,new(i,y,z+.98f),.72f);
            }
        }
        var mat=Mat("#c4c492",.4f,FinishKind.Leaf);
        movingMaterials.Add(mat);
        foreach(var kind in riparian.GroupBy(p=>p.Kind)){
            var mesh=Specimen(kind.Key,mobileBudget);
            foreach(var tile in kind.GroupBy(p=>new Vector2I(Mathf.FloorToInt(p.Root.X/18),Mathf.FloorToInt(p.Root.Z/18)))){
                var m=new MultiMesh{Mesh=mesh,TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=tile.Count()};
                int index=0;
                foreach(var plant in tile)m.SetInstanceTransform(index++,new Transform3D(
                    new Basis(Vector3.Up,plant.Yaw).Scaled(Vector3.One*plant.Size),plant.Root));
                districtRoot.AddChild(new MultiMeshInstance3D{Multimesh=m,MaterialOverride=mat,
                    VisibilityRangeEnd=kind.Key<=Species.Bambu?70:44,
                    CastShadow=kind.Key<=Species.Bambu?GeometryInstance3D.ShadowCastingSetting.On:
                        GeometryInstance3D.ShadowCastingSetting.Off});
            }
        }
        for(int k=0;k<2;k++)Lane(-55,55,75.76f+k*.28f,Low,k);
        // Open rest stops with timber benches inside the towpath rail.
        foreach(float x in new[]{-44f,-5,19,45}){
            var seat=new Vector3(x,Low,District.Bank(x)-1.16f);
            if(seat.Z<77.53f)continue;
            foreach(float off in new[]{-.92f,.92f})revetment.Plank(x+off,Low+.21f,seat.Z,.18f,.42f,.44f,"#7e735d");
            for(int k=-2;k<=2;k++)riverPaving.Plank(x,Low+.45f,seat.Z+k*.098f,2.55f,.083f,.092f,"#945d38");
            Solid(districtRoot,seat+Vector3.Up*.24f,new(2.55f,.48f,.5f));
        }
        CityEdge();
    }
    private void CityEdge(){
        var distant=new Joinery();var walls=new Joinery();
        // Vary skyline rhythm, but let the opposite kampung occupy the foreground.
        for(int i=-10;i<=10;i++){
            if(i%5==2 || i%5==-2)continue;
            float x=i*9.2f+Sin(i*2.71f)*2.8f,z=129+Sin(i*1.5f)*8;
            float h=10+Abs(Sin(i*5.44f))*18,w=5.1f+Abs(Cos(i*3.7f))*3.1f;
            distant.Plank(x,Low+h/2,z,w,h,7,i%2==0?"#929b98":"#818c8d");
            distant.Plank(x+w*.11f,Low+h,z,w*.46f,1.8f,3.7f,"#788282");
            for(float y=3.7f;y<h-.9f;y+=3.05f)
                distant.Plank(x,Low+y,z-3.54f,w*.79f,.81f,.12f,"#53656b");
        }
        var roofs=new Joinery();
        string[] edgeWall=["#a39176","#8b9a8b","#a9a08c","#857c6b","#9c7d69"];
        string[] edgeRoof=["#82695e","#596767","#777c72","#8d774f","#66544a"];
        // These are sealed silhouette buildings beyond the playable far-bank exits.
        // Preserve both crossings' sightlines and never place scenery across their mouths.
        bool KeepsMouth(float center,float half) => District.Bridges.All(q=>Abs(center-q.X)>q.Width/2+half+2.25f);
        for(int i=-13;i<=13;i++){
            int seed=i+41;
            float x=i*4.36f+(Fr(seed,1,4)-.5f)*1.1f;
            float w=2.3f+.92f*Fr(seed,2,4), d=2.55f+2.2f*Fr(seed,3,4);
            if(!KeepsMouth(x,w/2+.30f))continue;
            float z=102.40f+d/2+1.30f*Fr(seed,4,4);
            float h=2.50f+1.3f*Fr(seed,5,4)+(seed%7==0?1.36f:0);
            string c=Pick(edgeWall,seed), roof=Pick(edgeRoof,seed);
            walls.Plank(x,Low+h/2,z,w,h,d,c);
            // Small additions step in and out instead of reading as a single flat facade.
            if(seed%4!=1){
                float shedW=w*(.36f+.29f*Fr(seed,7,4)), sx=x+(seed%2==0?.18f:-.18f)*w;
                float shedZ=z-d/2-.44f;
                walls.Plank(sx,Low+.96f,shedZ,shedW,1.92f,.88f,Pick(edgeWall,seed+2));
                roofs.Plank(sx,Low+1.99f,shedZ,shedW+.16f,.10f,1.11f,Pick(edgeRoof,seed+1));
            }
            float front=z-d/2-.022f;
            walls.Plank(x-w*.23f,Low+.92f,front,.55f,1.77f,.075f,"#514f44");
            walls.Plank(x+w*.21f,Low+1.65f,front,w*.26f,.59f,.073f,"#424f4c");
            walls.Plank(x+w*.21f,Low+1.32f,front-.048f,w*.31f,.068f,.18f,"#a39b7b");
            roofs.Plank(x,Low+h+.033f,z,w+.25f,.13f,d+.32f,roof);
            if(seed%3==0){
                float ax=x+w*.18f;
                walls.Plank(ax,Low+h+.31f,z-.19f,w*.46f,.61f,d*.60f,Pick(edgeWall,seed+3));
                roofs.Plank(ax,Low+h+.64f,z-.19f,w*.52f,.11f,d*.68f,Pick(edgeRoof,seed+2));
            }else{
                // A staggered repair strip breaks the hard rectangle at roof level.
                roofs.Plank(x-w*.19f,Low+h+.15f,z+.16f,w*.47f,.10f,d*.82f,Pick(edgeRoof,seed+1));
            }
        }
        Place(roofs,"#888274",districtRoot,.60f,FinishKind.Iron);
        // Protect the non-playable edges with visible masonry.
        for(int sign=-1;sign<=1;sign+=2){
            foreach(var (start,end,y) in new[]{(27,41,0f),(41,60,Mid),(60,76,Low)})
                walls.Plank(56*sign,y+1.1f,(start+end)/2f,.22f,2.2f,end-start,"#84796a");
            walls.Plank(43.5f*sign,1.24f,27,25,2.48f,.21f,"#9a8a76");
        }
        Place(walls,"#a9a595",districtRoot,.76f,FinishKind.Concrete);
        var towers=Authored(distant.Shape,Vector3.Zero,"#9b9992",districtRoot,.46f,FinishKind.Concrete);
        towers.VisibilityRangeEnd=125;
        towers.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }
    private void AlleyServices(){
        var lines=new Joinery();
        for(int row=0;row<3;row++){
            float y=row*Mid,z=new[]{40.53f,59.51f,74.96f}[row];
            Vector3 last=default;
            for(int k=0;k<7;k++){
                float x=-48+15*k+1.24f*Sin(k+row);
                                if(row==2){
                    x+=k is 1 or 4 ? 3.7f : 1.6f;
                    // Keep posts out of the actual entrance flights and bridge approaches.
                    var doors=District.Plots.Skip(50).Select(p=>p.Door.X).ToArray();
                    x=Enumerable.Range(-30,61).Select(i=>x+i*.10f)
                        .Where(v=>doors.All(d=>Abs(v-d)>1.2f)&&District.Bridges.All(b=>Abs(v-b.X)>b.Width/2+.8f))
                        .OrderBy(v=>Abs(v-x)).First();
                }
                var p=new Vector3(x,y,z);
                var top=p+new Vector3(.067f*Sin(x),4.8f+.33f*Cos(x),0);
                lines.Beam(p,top,.068f,"#575653",8);
                lines.Beam(top-Vector3.Back*.53f,top+Vector3.Back*.53f,.033f,"#533d2d");
                Solid(districtRoot,p+Vector3.Up*1.25f,new(.16f,2.5f,.16f));
                if(k>0)for(int strand=-1;strand<=1;strand++){
                    Vector3 Line(float f)=>last.Lerp(top,f)+Vector3.Back*(strand*.39f)-
                        Vector3.Up*(.13f+(.46f+strand*.094f)*4*f*(1-f));
                    for(int j=0;j<12;j++)lines.Beam(Line(j/12f),Line((j+1)/12f),.012f,"#242425",4);
                    lines.Beam(top+Vector3.Back*(strand*.39f),Line(1),.042f,"#b0a587");
                }
                last=top;
            }
        }
        Place(lines,"#897e72",districtRoot,.67f,FinishKind.Iron);
        // Low backcloth around the ends of the visible reach.
        var blocks=new Joinery();
        for(int side=-1;side<=1;side+=2)for(int k=0;k<18;k++){
            float z=34+k*4.45f,h=5+4*Sin(k*2.41f)*side;
            float x=(z<76?63:90)*side;
            float baseY=z<41?0:z<60?Mid:Low-2;
            blocks.Plank(x,baseY+h/2,z,7.4f,h,4.42f,k%2==0?"#9c9283":"#8a9792");
            blocks.Plank(x,baseY+h,z,7.94f,.3f,4.67f,k%4==0?"#667c79":"#704837");
            for(float y=baseY+1.45f;y<baseY+h-.6f;y+=2.75f){
                float edge=x-side*3.74f;
                for(int j=0;j<2;j++){
                    float zz=z+(j-.5f)*1.95f;
                    blocks.Plank(edge,y,zz,.055f,.96f,1.05f,"#4b5857");
                    blocks.Plank(edge-side*.04f,y-.52f,zz,.12f,.10f,1.20f,"#b6a68e");
                    blocks.Plank(edge-side*.04f,y,zz,.08f,.92f,.037f,"#969286");
                }
                blocks.Plank(edge,y+1.23f,z,.08f,.12f,4.32f,"#958a78");
            }
        }
        Place(blocks,"#9a9a93",districtRoot);
    }
}
