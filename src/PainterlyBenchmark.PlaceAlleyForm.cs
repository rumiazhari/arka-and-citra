using Godot;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Exclude packing in these new spaces, not in the whole surrounding alley.
    // The original nine grade cuts, door sills and bridge surfaces are unchanged.
    private static (Rect2 area,float y)[] AlleyFormReservations()=>[
        (new Rect2(-2.65f,47.30f,1.96f,1.87f),Mid),
        (new Rect2(10.43f,64.80f,2.07f,1.86f),Low)
    ];

    private void PlaceAlleyForm()
    {
        // Two differently angled pockets at the ends of the through lanes.
        // Neither footprint follows the grid of the surveyed buildings.
        Court("S03_LandingCourt",Mid,[
            new(-2.59f,47.46f),new(-1.68f,47.36f),new(-.78f,47.84f),
            new(-.82f,48.77f),new(-1.25f,49.10f),new(-2.50f,48.74f)
        ],"#92816c",.061f,0);
        Court("S08_FrontCourt",Low,[
            new(10.46f,65.34f),new(11.05f,64.86f),new(12.15f,65.02f),
            new(12.42f,65.66f),new(11.80f,66.60f),new(10.70f,66.54f)
        ],"#797466",.054f,1);

        void Court(string name,float y,Vector2[] outer,string baseColor,float deck,int seed){
            var root=Group(name,Vector3.Zero,districtRoot);
            var paving=new Joinery();
            var cap=new Joinery();
            var faces=new List<Vector3>();
            var col=new Color(baseColor);
            var center=Vector2.Zero;
            foreach(var p in outer)center+=p;
            center/=outer.Length;
            Vector3 P(Vector2 p,float lift)=>new(p.X,y+lift,p.Y);
            Vector3 Inner(int i)=>P(outer[i].Lerp(center,.30f+.085f*Fr(seed,i,8)),
                deck+.006f*Sin(i*2f+seed));
            void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint){
                faces.Add(a);faces.Add(b);faces.Add(c);
                paving.Shape.FlatTri(a,b,c,tint);
            }
            for(int i=0;i<outer.Length;i++){
                int j=(i+1)%outer.Length;
                var a=P(outer[i],.0025f);var b=P(outer[j],.0025f);
                var u=Inner(i);var v=Inner(j);
                var edge=col.Darkened(.13f+.10f*Fr(seed,i,6));
                Tri(a,b,v,edge);
                Tri(a,v,u,edge.Lightened(.024f));
                Tri(u,v,P(center,deck),col.Lightened(.055f*Fr(seed,i,11)));
            }
            // Actual continuous support under the shallow bevel and the court;
            // no step-up teleport and no added collision on the old slope.
            var floor=new StaticBody3D{Name="CourtGrade"};
            root.AddChild(floor);
            floor.AddChild(new CollisionShape3D{Shape=new ConcavePolygonShape3D{
                Data=faces.ToArray(),BackfaceCollision=true}});
            GroundSurface(Authored(paving.Shape,Vector3.Zero,"#a69980",root,.69f,FinishKind.Concrete),GroundKind.Concrete,baseColor,-.11f);

            // Build diagonal mass on the east side only. Both ends of each
            // court stay open to the existing landward route.
            void Wing(Vector2 from,Vector2 to,float height,float depth,string tone,int key){
                var span=to-from;
                var m=(from+to)*.5f;
                var wall=Group("DiagonalCourtWing",P(m,0),root);
                wall.RotateY(-Atan2(span.Y,span.X));
                var body=new Joinery();
                float len=span.Length();
                Solid(wall,new(0,height/2,0),new(len,height,depth));
                body.Plank(0,height/2,0,len,height,depth,tone);
                int strips=(int)Ceiling(len/.29f);
                for(int k=0;k<strips;k++){
                    float x=len*((k+.5f)/strips-.5f);
                    float dy=.03f*Sin(k*3.1f+key);
                    body.Plank(x,height+.018f+dy,0,len/strips-.008f,.061f,depth+.045f,
                        k%3==0?"#9b876c":"#837662");
                    body.Plank(x,height*.52f+(k%2)*.085f,-depth/2-.008f,
                        len/strips-.027f,.16f,.019f,k%3==0?"#66594a":"#918472");
                }
                Place(body,"#a18b71",wall,.80f,FinishKind.Concrete);
            }
            if(seed==0){
                Wing(new(-1.49f,48.15f),new(-.98f,48.52f),.88f,.20f,"#7f7061",31);
                Wing(new(-.98f,48.52f),new(-1.29f,48.95f),.43f,.24f,"#897763",84);
                cap.Plank(-1.155f,y+.435f,48.68f,.29f,.075f,.32f,"#847057");
            }else{
                Wing(new(11.89f,65.48f),new(12.22f,65.76f),.67f,.23f,"#6b685d",74);
                Wing(new(12.22f,65.76f),new(11.75f,66.38f),.35f,.25f,"#777560",11);
            }
            Place(cap,"#9b866d",root,.60f,FinishKind.Wood);
        }
    }
}
