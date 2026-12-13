using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void Neighbourhood()
    {
        var street=Group("Jalan",Vector3.Zero);
        var asphalt=new Joinery();var lip=new Joinery(); var water=new Joinery();
        Vector3[] bends={new(-48,0,5),new(-29,0,8),new(-19,0,10.4f),new(-11,0,13.17f),new(0,0,14.3f),new(11,0,14.25f),new(28,0,14),new(48,0,11)};
        Vector3 Normal(int i)=>(bends[System.Math.Min(i+1,bends.Length-1)]-
            bends[System.Math.Max(i-1,0)]).Normalized().Cross(Vector3.Up);
        for(int i=1;i<bends.Length;i++){
            var p=bends[i-1];var q=bends[i];var cross=Normal(i-1);var next=Normal(i);
            asphalt.Shape.Quad(p-cross*2.12f,q-next*2.12f,q+next*2.12f,p+cross*2.12f,Colors.White);
            foreach(float s in new[]{-1,1}){
                var a=p+cross*s*2.19f;var b=q+next*s*2.19f;
                lip.Beam(a,b,.075f,"#c8bc99",4);
            }
        }
        void Feeder(params Vector2[] points){
            for(int i=1;i<points.Length;i++){
                var a=new Vector3(points[i-1].X,-.004f,points[i-1].Y);
                var b=new Vector3(points[i].X,-.004f,points[i].Y);
                var u=(b-a).Normalized();var v=u.Cross(Vector3.Up)*1.28f;
                asphalt.Shape.Quad(a-v-u*.12f,b-v+u*.12f,b+v+u*.12f,a+v-u*.12f,Colors.White);
            }
        }
        Feeder(new(-28,8),new(-27,-7),new(-26,-22),new(3,-21.8f),new(8,-26),new(26,-25.5f),new(29,-19),new(27.8f,2),new(29.6f,14));
        Feeder(new(-28,8),new(-28.6f,22),new(-20,25.4f),new(-8,27.74f),new(16,27.6f),new(26.7f,27),new(28,14));
        Place(asphalt,"#464f51",street,.48f);
        // Twin concrete lips enclose a silt-dark channel; doorways get footbridges.
        foreach(var l in lots){
            if(l.Id=="PosRonda")continue;
            var gutter=Group("Drain",Vector3.Zero,l.Root);
            var g=new Joinery();
            foreach(float z in new[]{.18f,.51f})g.Plank(l.W/2,.038f,z,l.W,.09f,.083f);
            float door=l.W*(l.Style%3==1?.63f:.39f);
            if(l.Id is "Bengkel" or "Warung" or "Mushola" or "TukangKayu" or "Kios")door=l.W/2;
            g.Plank(door,.065f,.36f,1.42f,.058f,.68f);
            Place(g,"#837e70",gutter);
            water.Shape.Quad(l.Point(0,.012f,.2f),l.Point(l.W,.012f,.2f),l.Point(l.W,.012f,.5f),l.Point(0,.012f,.5f),new Color("#73918a"));
            if(l.Style%3!=2){
                Pot(l.Root,new(l.W-.47f,0,.76f),.6f);
                Pot(l.Root,new(l.W-1,0,.71f),.38f);
            }
        }
        Place(water,"#304846",world);
        Place(lip,"#a09a89",world);
        var pump=Group("WaterPoint",new(10,0,-1.52f));
        Tank(pump,0,0);
        var pipe=new Joinery();
        pipe.Beam(new(0,.3f,0),new(-1.1f,.3f,0),.062f);
        pipe.Beam(new(-1.1f,.3f,0),new(-1.1f,1.1f,0),.055f);
        pipe.Beam(new(-1.1f,1,0),new(-1.1f,1,.48f),.044f);
        pipe.Beam(new(-1.1f,1,.48f),new(-1.1f,.91f,.48f),.042f);
        Place(pipe,"#728c83",pump);
        Cylinder(new(-1.1f,.19f,.48f),.21f,.37f,"#4c898e",pump,.26f);
        Solid(pump,new(-1,.46f,.18f),new(.57f,.95f,.77f));
        Bike(world,new(-2,0,-.22f),1.57f);
        Bike(world,new(15,0,11.2f),1.41f);
        Bike(world,new(11.5f,0,-2),.95f);
        Minibus();
        Park("Hatchback",19.4f,15.57f,1,"#a04d39");
        Park("Angkutan",-13.5f,13.73f,163,"#709397");
        Park("NeighbourCar",35,12.1f,9,"#cdbf91");
        Cables();
        foreach(var p in new Vector3[]{new(-29,0,-14),new(-30,0,1),new(-27,0,24),new(-13,0,28.9f),
            new(6,0,28.8f),new(29,0,23),new(30,0,5),new(30,0,-14),new(-8,0,-23.6f),new(3,0,-26.7f)})ShadeTree(p);
        foreach(var p in new Vector3[]{new(-12.52f,0,.12f),new(13.94f,0,-1.4f),new(-12.88f,0,7.95f),
            new(5.62f,0,-12.8f),new(-21,0,-1.6f),new(-3.86f,0,17.63f),new(25.4f,0,1.2f),
            new(24.8f,0,-10.5f),new(-24,0,-14),new(17,0,17.18f)})ShadeTree(p);
    }

    private int cableConflicts;
    private void Cables(){
        var wires=new Joinery();var poles=new Joinery();
        Vector3[] line={new(-27,0,-2.08f),new(-14,0,.46f),new(-7.3f,0,.55f),new(5.43f,0,.04f),new(14.6f,0,-.41f),new(26,0,-.13f),
            new(25.65f,0,12.39f),new(12.3f,0,12.27f),new(5.52f,0,12.31f),new(-9,0,11.5f),new(-16,0,14.05f)};
        void Span(Vector3 a,Vector3 b,float slack,float radius){
            Vector3 P(float t)=>a.Lerp(b,t)-Vector3.Up*(slack*4*t*(1-t));
            foreach(var lot in lots){
                var envelope=new Aabb(new(-.1f,0,-lot.D-.2f),new(lot.W+.2f,14,lot.D+.69f));
                if(envelope.IntersectsSegment(lot.Root.ToLocal(a),lot.Root.ToLocal(b)))cableConflicts++;
            }
            for(int j=0;j<15;j++)wires.Beam(P(j/15f),P((j+1)/15f),radius,"#ffffff",4);
        }
        for(int i=0;i<line.Length;i++){
            var p=line[i];
            poles.Beam(p,p+Vector3.Up*6.4f,.092f);
            Solid(world,p+Vector3.Up*3,new(.2f,6,.2f));
            poles.Plank(p.X,6,p.Z,.11f,.088f,1.22f);
            wires.Plank(p.X,2.34f,p.Z,.28f,.51f,.32f);
            poles.Plank(p.X,5.23f,p.Z,.09f,.088f,.86f);
            for(int j=0;j<4;j++){
                var offset=new Vector3(0,j==3?5.43f:6.2f,j==3?.33f:(j-1)*.48f);
                var pin=p+offset;
                wires.Beam(pin-Vector3.Up*.19f,pin,.042f);
                poles.Beam(pin-Vector3.Up*.08f,pin,.066f);
                if(i>0)Span(line[i-1]+offset,pin,.43f+j*.12f,.014f);
            }
        }
        Span(line[3]+new Vector3(0,5.43f,.33f),line[8]+new Vector3(0,5.43f,.33f),.87f,.023f);
        Place(wires,"#242c2d",world);Place(poles,"#70685c",world);
    }

    private void Pot(Node3D n,Vector3 p,float scale){
        var pot=Group("Pot",p,n);
        Cylinder(Vector3.Up*.28f*scale,scale*.27f,scale*.54f,"#a76040",pot,scale*.39f);
        var leaves=new Sculpt();
        for(int j=0;j<22;j++){
            var d=new Vector3(Cos(j*2.4f),0,Sin(j*2.4f));
            var root=Vector3.Up*.54f*scale;
            leaves.Leaf(root,root+(d*R(.36f,.92f)+Vector3.Up*R(.32f,1.52f))*scale,scale*.145f,Shade(j%3==0?"#b5ba58":"#749950"));
        }
        Authored(leaves,Vector3.Zero,"#799054",pot);
        Solid(pot,Vector3.Up*.25f*scale,Vector3.One*.51f*scale);
    }

    private void ShadeTree(Vector3 p){
        var tree=Group("FruitTree",p);
        var bark=new Sculpt();var foliage=new Sculpt();
        float h=R(3.4f,5.9f);
        bark.Tube(new[]{Vector3.Zero,new Vector3(.12f,1,0),Vector3.Up*h*.74f},new[]{.18f,.12f,.073f},Colors.White);
        for(int j=0;j<14;j++){
            var tip=new Vector3(Cos(j*2.4f)*R(.53f,1.61f),h+R(-.94f,.12f),Sin(j*2.4f)*R(.63f,1.34f));
            bark.Tube(new[]{Vector3.Up*(h*.56f),tip},new[]{.072f,.012f},Colors.White,6);
            for(int k=0;k<160;k++){
                var a=tip+new Vector3(R(-.69f,.69f),R(-.46f,.43f),R(-.68f,.68f));
                foliage.Leaf(a,a+new Vector3(Cos(k)*.46f,R(-.31f,.21f),Sin(k)*.46f),.134f,Shade(k%2==0?"#c3be72":"#699454"));
            }
        }
        Solid(tree,Vector3.Up,new(.31f,2,.31f));
        Authored(bark,Vector3.Zero,"#674b39",tree); Authored(foliage,Vector3.Zero,"#738956",tree);
    }
}
