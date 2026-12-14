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
        }
        Place(pots,"#b69b75",districtRoot);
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
        for(int k=0;k<6;k++)Lane(-55,55,75.52f+k*.28f,Low,k);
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
        // Set back the commercial skyline behind the opposite neighbourhood.
        for(int i=-10;i<=10;i++){
            float x=i*8.35f,z=124+Sin(i*1.5f)*8;
            float h=12+Abs(Sin(i*5.44f))*21;
            distant.Plank(x,Low+h/2,z,7.35f,h,7,i%2==0?"#989e9c":"#848c8e");
            distant.Plank(x,Low+h,z,4,2.16f,4,"#777d7c");
            for(float y=2.65f;y<h;y+=2.8f)
                distant.Plank(x,Low+y,z-3.54f,6.99f,1.17f,.12f,"#505f67");
        }
        for(int i=-9;i<=9;i++){
            float x=i*7.31f;
            if(Abs(x-13)<4)continue;
            float z=104+Cos(i*5)*.64f,h=i%3==0?5.79f:3.05f;
            walls.Plank(x,Low+h/2,z,6.75f,h,5.19f,i%2==0?"#ae9877":"#859a91");
            walls.Plank(x,Low+h,z,7.12f,.17f,6.46f,i%3==0?"#914e35":"#49585d");
            for(int k=-2;k<3;k++)
                walls.Plank(x+k*1.38f,Low+1.46f,z-2.63f,.95f,1.74f,.084f,"#394749");
        }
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
