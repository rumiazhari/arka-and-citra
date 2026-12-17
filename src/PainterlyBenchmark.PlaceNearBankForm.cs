using Godot;
using System.Linq;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void PlaceNearBankForm()
    {
        var place=Group("NearBankLandingClusters",Vector3.Zero,districtRoot);
        var earth=new Joinery();var masonry=new Joinery();var edging=new Joinery();
        var principalApron=new Joinery();
        var benchTimber=new Joinery();
        int hardEdges=0;

        void Patch(Joinery g,Vector2[] rim,float raise,string tint,int seed)
        {
            Vector2 center=Vector2.Zero;
            foreach(var v in rim)center+=v;
            center/=rim.Length;
            Vector3 Point(Vector2 p,float y)=>new(p.X,Low+y,p.Y);
            var c=new Color(tint);
            for(int i=0;i<rim.Length;i++){
                int next=(i+1)%rim.Length;
                var a=rim[i];var b=rim[next];
                if((a-center).Cross(b-center)<0)(a,b)=(b,a);
                g.Shape.FlatTri(Point(center,raise+.006f),Point(a,raise),Point(b,raise),
                    c.Darkened(.045f*Fr(seed,i,7)));
            }
        }

        bool SafeHardEdge(Rect2 edge)
        {
            var buffer=edge.Grow(.46f);
            foreach(var p in District.Plots.Skip(50)){
                var door=p.Door;
                if(buffer.Intersects(new Rect2(door.X-.83f,73.04f,1.66f,2.83f)))return false;
            }
            foreach(var b in District.Bridges)
                if(buffer.Intersects(new Rect2(b.X-b.Width/2-1.2f,73,b.Width+2.4f,8)))return false;
            foreach(var h in ShoreInteriorRoutes.Values){
                Vector3 p=h.Plan.ToGlobal(h.Lane),q=h.Plan.ToGlobal(h.Toe);
                if(p.Z>88)continue;
                var min=new Vector2(Mathf.Min(p.X,q.X),Mathf.Min(p.Z,q.Z));
                var max=new Vector2(Mathf.Max(p.X,q.X),Mathf.Max(p.Z,q.Z));
                if(buffer.Intersects(new Rect2(min,max-min).Grow(.76f)))return false;
            }
            foreach(var p in DenseSites){
                if(Mathf.Abs(p.Y-Low)>.01f)continue;
                if(buffer.Intersects(new Rect2(p.X+p.W/2-.73f,p.Z-.05f,1.46f,1.90f)))return false;
            }
            if(organicYards.Any(y=>Mathf.Abs(y.y-Low)<.01f&&buffer.Intersects(y.area)))return false;
            return true;
        }

        void SideWall(float x,float z,float width,float depth,float height)
        {
            var area=new Rect2(x-width/2,z-depth/2,width,depth);
            if(!SafeHardEdge(area))return;
            Solid(place,new(x,Low+height/2,z),new(width,height,depth));
            hardEdges++;
            for(int j=0;j<3;j++)edging.Plank(x,Low+(j+.5f)*height/3,z,width-.018f,height/3-.012f,depth-.012f,
                j==1?"#8e7965":"#ab9378");
            benchTimber.Plank(x,Low+height-.024f,z,width,.048f,depth,"#988162");
        }

        // Western pocket between the existing RB19/RB20 houses. Deep,
        // one-sided sitting court with an open land/riverside center line.
        Patch(earth,[new(-42.06f,73.13f),new(-41.57f,72.86f),new(-38.06f,72.97f),new(-37.68f,74.54f),
            new(-38.60f,75.50f),new(-41.47f,75.46f),new(-42.04f,74.86f)],.016f,"#ae9477",110);
        for(int j=0;j<5;j++){
            float x=-41.55f+j*.693f,z=74.02f+.045f*(j%3);
            Patch(masonry,[new(x,z),new(x+.54f,z-.04f),new(x+.62f,z+.73f),new(x-.02f,z+.79f)],
                .029f,j%2==0?"#a29985":"#b4a68d",119+j);
        }
        SideWall(-41.78f,74.48f,.38f,1.38f,.413f);
        SideWall(-41.29f,73.98f,.61f,.34f,.355f);

        // The taller MCK stoop already owns this threshold. Bring two
        // shared routes together in a flared, unobstructed paved forecourt,
        // stopping before the bridge's own deck begins.
        Vector2 BridgeSide(float x,float z)=>new(x,Mathf.Min(z,District.Bank(x)-.96f));
        Patch(principalApron,[new(7.81f,75.48f),new(9.10f,75.18f),new(17.47f,75.17f),
            new(18.02f,75.57f),BridgeSide(15.62f,78.12f),BridgeSide(13f,78.52f),
            BridgeSide(10.56f,78.17f)],.019f,"#a99a80",320);
        for(int row=0;row<4;row++){
            float z=75.74f+.50f*row,side=3.20f-.34f*row;
            for(int col=-4;col<=4;col++){
                float x=13.02f+col*.64f+.09f*(row%2);
                if(Mathf.Abs(x-13)>side||z+.34f>District.Bank(x)-.99f)continue;
                Patch(masonry,[new(x-.304f,z),new(x+.299f,z-.052f),new(x+.313f,z+.304f),
                    new(x-.283f,z+.338f)],.028f,(row+col)%3==0?"#a49785":"#bbb098",330+row*9+col);
            }
        }
        foreach(float x in new[]{9.31f,16.79f}){
            var d=new Joinery();
            d.Beam(new(x,Low+.027f,75.48f),new(Mathf.Lerp(x,13,.48f),Low+.031f,77.18f),.024f,"#746651");
            Place(d,"#a9a191",place,.58f,FinishKind.Iron);
        }

        // East: narrow linked apron rather than a square, with a stepped
        // side edge and two breaks for the original lower house approaches.
        for(int j=0;j<7;j++){
            float x=39.22f+j*2.02f;
            float s=74.24f+.16f*Mathf.Sin(j*1.19f);
            float e=Mathf.Min(75.64f,District.Bank(x+1)-.94f);
            Patch(earth,[new(x,s+.04f),new(x+1.91f,s+.19f),new(x+1.98f,e-.08f),new(x-.03f,e)],
                .020f,j%2==0?"#ac8f70":"#a48266",560+j);
            for(int k=0;k<3;k++){
                float px=x+.185f+k*.61f;
                Patch(masonry,[new(px,s+.435f),new(px+.47f,s+.41f),new(px+.54f,e-.16f),
                    new(px+.04f,e-.13f)],.027f,k==1?"#a99d87":"#b19b80",590+j*3+k);
            }
        }
        SideWall(46.97f,73.98f,1.34f,.29f,.178f);
        SideWall(54.59f,74.28f,.59f,.31f,.157f);

        // Tie the three spatial rhythms together without narrowing the
        // entire 110 m towpath into one new hard and uninterrupted edge.
        for(int i=-53;i<53;i++){
            if((i+53)%8>4 || District.Bridges.Any(b=>Mathf.Abs(i+.5f-b.X)<b.Width/2+1.35f))continue;
            if((i>=-42&&i<=-38)||(i>=8&&i<=18)||i>=39)continue;
            float z=District.Bank(i)-1.34f+.32f*Mathf.Sin(i*.223f);
            float e=District.Bank(i+1)-1.34f+.32f*Mathf.Sin((i+1)*.223f);
            Patch(earth,[new(i+.04f,z),new(i+.94f,e),new(i+.97f,e+.21f),new(i+.06f,z+.25f)],
                .014f,i< -23?"#90816a":i<18?"#a49883":"#9c8268",830+i);
        }

        var apron=Authored(principalApron.Shape,Vector3.Zero,"#a99d88",place,.61f,FinishKind.Concrete);
        apron.Name="MckPrincipalConcreteApron";
        GroundSurface(apron,GroundKind.Concrete,"#a99d88",.06f);
        Place(earth,"#b6a489",place,.63f,FinishKind.Asphalt);
        Place(masonry,"#c2b29a",place,.54f,FinishKind.Concrete);
        Place(edging,"#af9881",place,.62f,FinishKind.Concrete);
        Place(benchTimber,"#b1a17f",place,.53f,FinishKind.Wood);
        GD.Print($"NEAR BANK FORMS courts=3 hard_edges={hardEdges}");
    }
}
