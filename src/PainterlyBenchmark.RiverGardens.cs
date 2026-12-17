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
        // Keep the live river-rail bench and its reserve. Two former rail
        // benches move to land-side recesses, out of the new guarded stoops.
        // Their outer edges stop at z=75.23, south of the z=75.9 towpath.
        (float x,float? recessZ)[] restStops=[(-44f,null),(-10.45f,74.98f),(17.65f,74.98f),(45f,null)];
        foreach(var (x,recessZ) in restStops){
            var seat=new Vector3(x,Low,recessZ??District.Bank(x)-1.16f);
            if(recessZ==null&&seat.Z<77.53f)continue;
            foreach(float off in new[]{-.92f,.92f})revetment.Plank(x+off,Low+.21f,seat.Z,.18f,.42f,.44f,"#7e735d");
            for(int k=-2;k<=2;k++)riverPaving.Plank(x,Low+.45f,seat.Z+k*.098f,2.55f,.083f,.092f,"#945d38");
            Solid(districtRoot,seat+Vector3.Up*.24f,new(2.55f,.48f,.5f));
        }
        PlaceUphillVariation();
        PlaceThresholdVariation();
        PlaceBridgeVariation();
        PlaceCoreSettlementForm();
        PlaceUpperSettlementForm();
        PlaceMiddleSettlementForm();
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
        FarBankStreetwall();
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
    // Exterior backcloth and surface finishes only: Kali owns the continuous
    // guard/collider at z=100, bridge handrails and the surveyed walking plane.
    // No pretend doors on the reachable side. Displayed volumes start beyond
    // that guard; the only overhangs toward the player are open-sided shade.
    private void FarBankStreetwall(){
        var shell=new Joinery();var roof=new Joinery();var joinery=new Joinery();var ground=new Joinery();
        string[] plaster=["#918267","#a29a83","#888b78","#9e896d","#7c8175","#a08b76","#877866"];
        string[] steel=["#706451","#636665","#897869","#816050","#606f6c","#827a69","#574f43"];
        string[] timber=["#574936","#685647","#7d6650","#837867","#5e564a"];
        // Authored cluster extents, not a periodic facade grid. v identifies
        // shared work frontage, wash recess, repair eave or solid end wall.
        (float left,float right,float front,float depth,float height,int v)[] cluster=[
            (-56.1f,-49.0f,100.40f,4.29f,3.38f,1),(-48.63f,-43.11f,100.75f,4.81f,3.10f,2),
            (-42.68f,-35.07f,100.28f,4.53f,2.85f,0),(-26.88f,-20.37f,100.47f,4.62f,3.30f,2),
            (-19.98f,-12.08f,100.30f,3.91f,2.98f,1),(-11.66f,-5.61f,101.28f,4.30f,3.97f,3),
            (-5.25f,2.41f,100.22f,4.83f,3.55f,0),(2.84f,8.41f,100.68f,3.79f,2.88f,2),
            (17.87f,24.73f,100.25f,4.71f,3.14f,0),(25.20f,32.46f,100.94f,4.85f,3.99f,3),
            (32.94f,41.15f,100.39f,3.77f,2.85f,1),(41.57f,47.34f,100.31f,4.60f,3.59f,2),
            (47.78f,55.98f,101.03f,4.47f,3.22f,0)
        ];
        bool ClearFacade(float left,float right)=>District.Bridges.All(q=>
            right<q.X-q.Width/2-2.25f || left>q.X+q.Width/2+2.25f);
        void Skin(float left,float right,float front,float depth,float height,int seed,bool upper){
            float w=right-left,x=(left+right)*.5f,z=front+depth*.5f;
            var wall=Pick(plaster,seed);
            shell.Plank(x,Low+height*.5f,z,w,height,depth,wall);
            shell.Plank(x,Low+.17f,front-.028f,w+.025f,.34f,.105f,Pick(plaster,seed+3));
            // Mismatched sheet repairs and shallow seams sit above a masonry toe.
            for(int i=0;i<(int)Ceiling(w/.37f);i++){
                if(Fr(seed,i,1)<.36f)continue;
                float px=left+.13f+i*.37f;
                if(px+.15f>right)continue;
                float h=.55f+.64f*Fr(seed,i,9), y=.40f+.84f*Fr(seed,i,3);
                joinery.Plank(px,Low+y+h*.5f,front-.041f,.27f,h,.044f,Pick(steel,seed+i));
            }
            int ventCount=upper?3:2;
            for(int i=0;i<ventCount;i++){
                float px=left+w*(i+1)/(ventCount+1),y=Low+height-.57f;
                shell.Plank(px,y,front-.034f,.51f,.37f,.055f,"#4b4c43");
                for(int j=0;j<4;j++)joinery.Plank(px,y+.11f-j*.074f,front-.068f,.48f,.034f,.055f,Pick(timber,seed+j));
            }
            // Asymmetric sheet roofs with bent edges and ribbed repairs.
            float ridge=front+depth*(.36f+.24f*Fr(seed,1,6)),rise=.35f+.53f*Fr(seed,1,7);
            int count=(int)Ceiling((w+.30f)/.47f);
            for(int i=0;i<count;i++){
                float xa=right+.15f-(w+.30f)*(i+1)/count,xb=right+.15f-(w+.30f)*i/count;
                float eve=Low+height+.051f+.035f*Fr(seed,i,4);
                float hi=eve+rise+.041f*Sin(i*.51f+seed);
                Color c0=new Color(Pick(steel,seed+i/4)),c1=new Color(Pick(steel,seed+i/3+2));
                roof.Shape.FlatQuad(new(xa,eve,front-.19f),new(xb,eve,front-.19f),new(xb,hi,ridge),new(xa,hi,ridge),c0);
                roof.Shape.FlatQuad(new(xa,hi,ridge),new(xb,hi,ridge),new(xb,eve,front+depth+.22f),new(xa,eve,front+depth+.22f),c1);
                roof.Beam(new(xb,eve+.015f,front-.19f),new(xb,hi+.015f,ridge),.023f,Pick(steel,seed+i/4),4);
                if(i%4==(seed%4)){
                    var a=new Vector3(xa+.04f,Mathf.Lerp(eve,hi,.29f)+.025f,Mathf.Lerp(front-.19f,ridge,.29f));
                    var b=new Vector3(xa+.034f,Mathf.Lerp(eve,hi,.68f)+.025f,Mathf.Lerp(front-.19f,ridge,.68f));
                    roof.Shape.FlatQuad(a,a+Vector3.Right*.34f,b+Vector3.Right*.34f,b,new Color(Pick(steel,seed+i+3)));
                }
            }
        }
        void Pad(float x,float z,float w,float d,int seed,Color color,float offset){
            var c=new Vector3(x,Low+offset,z);
            Vector3 Rim(int i){
                float phase=(i%13)*Mathf.Tau/13;
                float r=.82f+.21f*Fr(seed,i%13,4);
                return c+new Vector3(Cos(phase)*w*r,0,Sin(phase)*d*r);
            }
            for(int i=0;i<13;i++)ground.Shape.FlatTri(c,Rim(i),Rim(i+1),color.Darkened(.056f*Fr(seed,i,6)));
        }
        for(int i=0;i<cluster.Length;i++){
            var (a,b,z,d,h,v)=cluster[i];
            if(!ClearFacade(a-.22f,b+.22f))continue;
            int seed=1570+53*i;
            float x=(a+b)*.5f,w=b-a,cut=Mathf.Lerp(a,b,.43f+.16f*Fr(seed,3,4));
            // Offset the two halves in both ground plan and roof height.
            Skin(a,cut-.024f,z,d,h,seed,false);
            Skin(cut+.024f,b,z+.29f+.61f*Fr(seed,2,3),d-.44f,h+.53f+1.12f*Fr(seed,2,5),seed+7,true);
            float ra=a+.26f+.57f*Fr(seed,6,5),rb=b-.27f-.88f*Fr(seed,5,2);
            Skin(ra,rb,107.06f+.91f*Fr(seed,7,5),3.52f+.85f*Fr(seed,2,9),
                3.67f+1.31f*Fr(seed,9,3),seed+14,true);

            // Shelter from the existing workshop backs. All supports are on
            // the sealed side of the existing guard; the landing stays walkable.
            if(v!=3){
                float p=a+.67f+.45f*Fr(seed,1,2),q=b-.66f-.59f*Fr(seed,1,3);
                float nearZ=98.48f+.42f*Fr(seed,1,4),backZ=z+.13f;
                float low=Low+2.28f+.23f*Fr(seed,4,2),high=low+.55f;
                bool marketEdge=x>17f&&x<41f;
                bool repairEdge=x< -26f;
                // In the east a deep, open apron is framed by uneven shop
                // noses. West uses the shallow, repeated repair-bay rhythm.
                // Supports remain behind the surveyed boundary guard.
                float Nose(float u){
                    float t=Mathf.Clamp((u-p)/(q-p),0,1);
                    if(marketEdge)return nearZ-.74f*Sin(t*PI)-.22f*t;
                    if(repairEdge)return nearZ+.20f*(1-Abs(2*t-1));
                    return nearZ;
                }
                int panels=(int)Ceiling((q-p)/.46f);
                for(int j=0;j<panels;j++){
                    float left=Mathf.Lerp(p,q,j/(float)panels),right=Mathf.Lerp(p,q,(j+1f)/panels);
                    float raise=.026f*(j%2)-.035f*Sin(j*1.55f+seed);
                    var col=new Color(Pick(steel,seed+j/3+(v==1?1:0)));
                    roof.Shape.FlatQuad(new(left,low+raise,Nose(left)),new(right,low+raise,Nose(right)),
                        new(right,high,backZ),new(left,high,backZ),col);
                    roof.Beam(new(right,low+raise,Nose(right)),new(right,high,backZ),.023f,Pick(steel,seed+j/3),4);
                }
                foreach(float px in new[]{p+.12f,q-.12f}){
                    joinery.Beam(new(px,Low+.34f,100.21f),new(px,low+.16f,100.21f),.105f,Pick(timber,seed),6);
                    joinery.Beam(new(px,low-.12f,100.21f),new(px,low+.06f,Nose(px)+.12f),.081f,Pick(timber,seed+2),5);
                }
                for(int rib=0;rib<7;rib++){
                    float u=Mathf.Lerp(p,q,rib/7f),endRib=Mathf.Lerp(p,q,(rib+1f)/7f);
                    joinery.Beam(new(u,low-.02f,Nose(u)+.035f),new(endRib,low-.02f,Nose(endRib)+.035f),
                        .069f,Pick(timber,seed+1),5);
                }
            }
            // Scuffed microcourts and mixed brick fragments, deliberately
            // overlapping the broad surface visually but not its collisions.
            var dirt=new Color(v==1?"#84735c":v==2?"#807565":"#877860");
            float pathSide=Max(District.Bank(x,2)+1.65f,95.42f+.48f*Sin(i*1.91f));
            float outer=99.92f;
            for(int j=0;j<5;j++){
                float px=x+(.80f*(Fr(seed,j,8)-.5f))*w;
                float cz=Mathf.Lerp(pathSide,outer,.28f+.54f*Fr(seed,j,6));
                float maxD=Min(cz-pathSide,outer-cz)-.02f;
                if(maxD>.13f)
                    Pad(px,cz,Min(Min(px-a,b-px)-.08f,.96f+1.31f*Fr(seed,j,7)),Min(maxD,.70f+.75f*Fr(seed,j,5)),
                        seed+j,dirt.Lightened(.105f*Fr(seed,j,9)),.018f+.001f*j);
            }
            for(int j=0;j<13;j++){
                float px=a+.60f+(w-1.20f)*j/12;
                float zStone=98.67f+.28f*Sin(j*.76f+i)+.48f*Fr(seed,j,3);
                Pad(px,zStone,.29f+.23f*Fr(seed,j,6),.24f+.23f*Fr(seed,j,5),seed+31+j,
                    new Color(j%4==0?"#99846b":"#786957"),.025f+j*.0002f);
            }
        }
        // Visually link the exits with a scuffed, meandering towpath over the
        // sediment. Don't introduce solids or markings across bridge mouths.
        for(int i=-54;i<54;i++){
            float z=Max(District.Bank(i,2)+1.57f,96.44f)+.17f*Sin(i*.26f);
            float nz=Max(District.Bank(i+1,2)+1.57f,96.44f)+.17f*Sin((i+1)*.26f);
            float r=.59f+.24f*Fr(i,6,4),nr=.59f+.24f*Fr(i+1,6,4);
            if(!ClearFacade(i-.06f,i+1.06f))continue;
            var col=new Color("#9c8967").Darkened(.065f*Fr(i,3,6));
            ground.Shape.FlatQuad(new(i,Low+.013f,z-r),new(i+1,Low+.013f,nz-nr),new(i+1,Low+.013f,nz+nr),new(i,Low+.013f,z+r),col);
        }
        Place(shell,"#969184",districtRoot,.73f,FinishKind.Concrete);
        Place(roof,"#887f70",districtRoot,.59f,FinishKind.Iron);
        Place(joinery,"#7e7464",districtRoot,.63f,FinishKind.Wood);
        Place(ground,"#a1947b",districtRoot,.69f,FinishKind.Asphalt);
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


