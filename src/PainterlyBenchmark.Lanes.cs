using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly System.Collections.Generic.List<Vector2[]> roadSurvey=new();
    private readonly System.Collections.Generic.List<Vector2> poleBases=new();
    private readonly System.Collections.Generic.List<(Node3D body,Vector2 radius)> parked=new();
    private readonly System.Collections.Generic.List<Node3D> streetBikes=new();
    private Vector3[] carriageway=null!;
    private void Neighbourhood()
    {
        var street=Group("Jalan",Vector3.Zero);
        var asphalt=new Joinery();var lip=new Joinery(); var water=new Joinery();
        Vector3[] bends={new(-76,0,-2),new(-48,0,5),new(-29,0,9.6f),new(-19,0,12.1f),new(-11,0,13.4f),new(0,0,14.3f),new(11,0,14.25f),new(28,0,14),new(48,0,11),new(75,0,2)};
        carriageway=bends;
        Vector3 Normal(int i)=>(bends[System.Math.Min(i+1,bends.Length-1)]-
            bends[System.Math.Max(i-1,0)]).Normalized().Cross(Vector3.Up);
        for(int i=1;i<bends.Length;i++){
            var p=bends[i-1];var q=bends[i];var cross=Normal(i-1);var next=Normal(i);
            Vector2 Plan(Vector3 a)=>new(a.X,a.Z);
            roadSurvey.Add([Plan(p-cross*2.12f),Plan(q-next*2.12f),Plan(q+next*2.12f),Plan(p+cross*2.12f)]);
            asphalt.Shape.Quad(p-cross*2.12f,q-next*2.12f,q+next*2.12f,p+cross*2.12f,Colors.White);
            foreach(float s in new[]{-1,1}){
                var a=p+cross*s*2.19f;var b=q+next*s*2.19f;
                lip.Beam(a,b,.075f,"#c8bc99",4);
            }
        }
        Place(asphalt,"#464f51",street,.48f,kind:FinishKind.Asphalt);
        // Twin concrete lips enclose a silt-dark channel; doorways get footbridges.
        foreach(var l in lots){
            if(l.Id=="PosRonda")continue;
            var gutter=Group("Drain",Vector3.Zero,l.Root);
            var g=new Joinery();

            float door=l.Entry(0);
            float half=l.Shop?1.05f:.71f;
            float a=door-half,b=door+half;
            // Recess the beam seats at the crossing. Split covers lift out for desilting.
            foreach(float z in new[]{.18f,.51f}){
                g.Plank(a/2,.038f,z,a,.09f,.083f);
                g.Plank((b+l.W)/2,.038f,z,l.W-b,.09f,.083f);
                g.Plank(door,-.063f,z,half*2,.061f,.12f);
            }
            int covers=l.Shop?6:4;
            float step=half*2/covers;
            for(int i=0;i<covers;i++){
                float x=a+step*(i+.5f);
                g.Plank(x,-.004f,.35f,step-.006f,.057f,.702f,i==1&&l.Style%3==0?"#c3b1a1":"#eceae2");
                foreach(float z in new[]{.133f,.56f})
                    g.Plank(x,.025f,z,.079f,.003f,.02f,"#554f47");
            }
            bridges.Add((l,a,b));
            var grate=new Joinery();
            float drain=door<l.W/2?l.W-.92f:.87f;
            if(l.Shop)drain=l.W-.55f;
            for(int bar=-5;bar<=5;bar++)
                grate.Beam(new(drain+bar*.074f,.083f,.18f),new(drain+bar*.074f,.083f,.51f),.016f);
            Place(grate,"#485651",gutter,kind:FinishKind.Iron);
            Place(g,"#837e70",gutter,kind:FinishKind.Concrete);
            water.Shape.Quad(l.Point(0,.012f,.2f),l.Point(l.W,.012f,.2f),l.Point(l.W,.012f,.5f),l.Point(0,.012f,.5f),new Color("#73918a"));
            if(l.Style%3!=2){
                bool swap=l.W-1.2f<b || l.Id is "Kulsum" or "Apotek" or "Kios";
                Pot(l.Root,new(swap?.49f:l.W-.47f,0,.83f),.6f);
                Pot(l.Root,new(swap?.98f:l.W-1,0,.74f),.38f);
            }
        }
        Place(water,"#304846",world);
        Place(lip,"#a09a89",world,kind:FinishKind.Concrete);
        var pump=Group("WaterPoint",new(10,0,-1.52f));
        Tank(pump,0,0);
        var pipe=new Joinery();
        pipe.Beam(new(0,.3f,0),new(-1.1f,.3f,0),.062f);
        pipe.Beam(new(-1.1f,.3f,0),new(-1.1f,1.1f,0),.055f);
        pipe.Beam(new(-1.1f,1,0),new(-1.1f,1,.48f),.044f);
        pipe.Beam(new(-1.1f,1,.48f),new(-1.1f,.91f,.48f),.042f);
        Place(pipe,"#728c83",pump,kind:FinishKind.Iron);
        Cylinder(new(-1.1f,.19f,.48f),.21f,.37f,"#4c898e",pump,.26f);
        Solid(pump,new(-1,.46f,.18f),new(.57f,.95f,.77f));
        Bike(world,new(-2,0,-.22f),1.57f);
        Bike(world,new(14.4f,0,11.66f),1.57f);
        Bike(world,new(12.51f,0,-1.24f),1.46f);
        Minibus();
        Park("Hatchback",17.2f,15.29f,1,"#a04d39");
        Park("Angkutan",-18.38f,13.41f,169,"#709397");
        Park("NeighbourCar",35,14.09f,9,"#cdbf91");
        Cables();
        foreach(var p in new Vector3[]{new(-43,0,-11),new(-33.25f,0,-6.5f),new(-28,0,23),new(-28,0,28.25f),
            new(9,0,35),new(34.75f,0,24.5f),new(39,0,-.87f),new(30,0,-7.4f),new(-8,0,-30.1f),new(3,0,-30.5f),
            new(-48,0,16.9f),new(28.35f,0,-19.5f),new(-39.25f,0,-28.5f),new(30.75f,0,1.5f),
            new(14,0,26),new(-14,0,24),new(-10,0,25),new(23.25f,0,-22),new(19.75f,0,-22.75f),
            new(41,0,23),new(45.5f,0,-12.75f),new(-56,0,-12.25f),new(-53,0,16.25f)})ShadeTree(p);
        foreach(var p in new Vector3[]{new(-12.52f,0,.12f),new(13.94f,0,-1.4f),new(-13.2f,0,9.93f), // Clear Kebun's sink and landing.
            new(5.62f,0,-12.8f),new(-21,0,-1.6f),new(-4.65f,0,17.09f),new(25.4f,0,1.2f),
            new(24.8f,0,-10.5f),new(-24,0,-14),new(16.19f,0,17.51f)})ShadeTree(p);
    }

    private int cableConflicts;
    private readonly System.Collections.Generic.List<(Vector3 a,Vector3 b)> wireSegments=new();
    private void Cables(){
        var wires=new Joinery();var poles=new Joinery();
        Vector3[] line={new(-27,0,-2.08f),new(-14,0,.32f),new(-7.3f,0,.55f),new(5.43f,0,.04f),new(14.6f,0,-.41f),new(26,0,-.13f),
            new(25.65f,0,12.39f),new(12.3f,0,12.27f),new(5.52f,0,12.31f),new(-9,0,11.5f),new(-16,0,14.05f)};
        void Span(Vector3 a,Vector3 b,float slack,float radius){
            Vector3 P(float t)=>a.Lerp(b,t)-Vector3.Up*(slack*4*t*(1-t));
            foreach(var lot in lots){
                var envelope=new Aabb(new(-.1f,0,-lot.D-.2f),new(lot.W+.2f,14,lot.D+.69f));
                if(envelope.IntersectsSegment(lot.Root.ToLocal(a),lot.Root.ToLocal(b)))cableConflicts++;
            }
            wires.Shape.Flex=p=>.048f*Sin(Mathf.Pi*Mathf.Clamp((p-a).Dot(b-a)/(b-a).LengthSquared(),0,1));
            for(int j=0;j<15;j++){
                var start=P(j/15f);var end=P((j+1)/15f);
                wireSegments.Add((start,end));
                wires.Beam(start,end,radius,"#ffffff",4);
            }
            wires.Shape.Flex=null;
        }
        for(int i=0;i<line.Length;i++){
            // Keep surveyed wire pins clear of overhangs. Offset the stem at the kerb.
            var p=line[i];
            p.Z=i switch{6=>11.53f,7=>11.67f,8=>11.78f,9=>11.05f,10=>14.98f,_=>p.Z};
            poleBases.Add(new(p.X,p.Z));
            if(p!=line[i])foreach(float h in new[]{6f,5.23f})
                poles.Beam(p+Vector3.Up*h,line[i]+Vector3.Up*h,.055f);
            // Offset crossarms are triangulated back to the shaft above pedestrians.
            if(p!=line[i])poles.Beam(p+Vector3.Up*4.64f,line[i]+Vector3.Up*5.23f,.036f);
            poles.Plank(p.X,.18f,p.Z,.256f,.36f,.256f,"#aa9986");
            foreach(float y in new[]{2.13f,2.58f,5.21f,5.96f})
                poles.Beam(p+Vector3.Up*y,p+Vector3.Up*(y+.058f),.111f,"#585651",10);
            poles.Beam(p,p+Vector3.Up*6.4f,.092f);
            Solid(world,p+Vector3.Up*3,new(.2f,6,.2f));
            poles.Plank(p.X,6,line[i].Z,.11f,.088f,1.22f);
            wires.Plank(p.X,2.34f,p.Z,.28f,.51f,.32f);
            poles.Plank(p.X,5.23f,line[i].Z,.09f,.088f,.86f);
            for(int j=0;j<4;j++){
                var offset=new Vector3(0,j==3?5.43f:6.2f,j==3?.33f:(j-1)*.48f);
                Vector3 Arm(int index)=>index switch {
                    1 or 2=>new(0,offset.Y,offset.Z*.42f+.17f),
                    3=>new(0,offset.Y,offset.Z*.67f),
                    _=>offset
                };
                var pin=line[i]+Arm(i);
                wires.Beam(pin-Vector3.Up*.19f,pin,.042f);
                poles.Beam(pin-Vector3.Up*.08f,pin,.066f);
                for(int disk=0;disk<3;disk++){
                    var cap=pin-Vector3.Up*(.04f+disk*.05f);
                    poles.Beam(cap,cap+Vector3.Up*.022f,.087f,"#bad7cc",10);
                }
                if(i>0)Span(line[i-1]+Arm(i-1),pin,.43f+j*.12f,.014f);
            }
        }
        Span(line[3]+new Vector3(0,5.43f,.33f*.67f),line[8]+new Vector3(0,5.43f,.33f),.87f,.023f);
        Place(wires,"#242c2d",world);Place(poles,"#70685c",world,kind:FinishKind.Concrete);
    }

    private void Pot(Node3D n,Vector3 p,float scale){
        var pot=Group("Pot",p,n);
        Cylinder(Vector3.Up*.28f*scale,scale*.27f,scale*.54f,"#a76040",pot,scale*.39f);
        Cylinder(Vector3.Up*.535f*scale,scale*.42f,scale*.062f,"#cd8354",pot);
        Cylinder(Vector3.Up*.57f*scale,scale*.35f,scale*.018f,"#473327",pot);
        var leaves=new Sculpt();
        for(int j=0;j<22;j++){
            var d=new Vector3(Cos(j*2.4f),0,Sin(j*2.4f));
            var root=Vector3.Up*.54f*scale;
            var tip=root+(d*R(.36f,.92f)+Vector3.Up*R(.32f,1.52f))*scale;
            var tint=Shade(j%3==0?"#b5ba58":"#749950");
            Vector3 Blade(float t,float edge){
                float arch=Sin(t*Mathf.Pi);
                return root.Lerp(tip,t)+scale*arch*(Vector3.Up*(.42f-.056f*Abs(edge))+d.Cross(Vector3.Up)*(.13f*edge));
            }
            for(int k=0;k<5;k++)foreach(float edge in new[]{-1f,1f}){
                float a=k*.2f,b=(k+1)*.2f;
                var color=edge<0?tint:tint.Darkened(.16f);
                if(k==0)leaves.Tri(root,Blade(b,edge),Blade(b,0),color);
                else if(k==4)leaves.Tri(Blade(a,0),Blade(a,edge),tip,color);
                else leaves.Quad(Blade(a,0),Blade(a,edge),Blade(b,edge),Blade(b,0),color);
            }
        }
        Authored(leaves,Vector3.Zero,"#799054",pot,kind:FinishKind.Leaf);
        Solid(pot,Vector3.Up*.25f*scale,Vector3.One*.51f*scale);
    }

    private readonly System.Collections.Generic.List<Vector2> trunks=new();
    private void ShadeTree(Vector3 p){
        // Keep planted pits out of the crossing, including on rotated frontages.
        foreach(var lot in lots){
            var q=lot.Root.ToLocal(p);
            if(q.Z<0 || q.Z>1.24f || Abs(q.X-lot.Entry(0))>.84f)continue;
            float side=lot.Entry(0)>lot.W*.5f?.19f:.81f;
            p=lot.Point(side*lot.W,0,1.04f);
            break;
        }
        trunks.Add(new(p.X,p.Z));
        var tree=Group("FruitTree",p);
        var bark=new Sculpt();var foliage=new Sculpt();
        float h=R(3.4f,5.9f);
        bark.Tube(new[]{Vector3.Zero,new Vector3(.12f,1,0),Vector3.Up*h*.74f},new[]{.18f,.12f,.073f},Colors.White);
        for(int j=0;j<14;j++){
            var tip=new Vector3(Cos(j*2.4f)*R(.53f,1.61f),h+R(-.94f,.12f),Sin(j*2.4f)*R(.63f,1.34f));
            bark.Tube(new[]{Vector3.Up*(h*.56f),tip},new[]{.072f,.012f},Colors.White,6);
            for(int k=0;k<126;k++){
                var a=tip+new Vector3(R(-.69f,.69f),R(-.46f,.43f),R(-.68f,.68f));
                foliage.Leaf(a,a+new Vector3(Cos(k)*.46f,R(-.31f,.21f),Sin(k)*.46f),.134f,Shade(k%2==0?"#c3be72":"#699454"));
            }
        }
        Solid(tree,Vector3.Up,new(.31f,2,.31f));
        Authored(bark,Vector3.Zero,"#674b39",tree,kind:FinishKind.Wood); Authored(foliage,Vector3.Zero,"#738956",tree,kind:FinishKind.Leaf);
    }
}
