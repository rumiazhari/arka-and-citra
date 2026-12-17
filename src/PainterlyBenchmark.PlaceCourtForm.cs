using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Build after the original forecourts and the wash fittings. Keep the
    // playable gang as the through route; an asymmetrical L holds a genuine
    // side room off it rather than walling off the lane or adding a new home.
    private void PlaceCourtForm(){
        if(districtRoot.GetNodeOrNull<Node3D>("PojokCuciBersama") is null)return;
        var chosen=organicYards.Where(v=>v.use=="forecourt"&&Abs(v.y-Low)<.01f&&
                Abs(v.area.GetCenter().X+18.80f)<.20f&&v.area.Position.Y>=97.84f&&v.area.End.Y<=99.72f)
            .Select(v=>(Rect2?)v.area).FirstOrDefault();
        if(chosen is not {} r||r.Size.X<2.90f||r.Size.Y<1.46f)return;
        if(YardReservations(ShoreFarApproachYards()).Any(q=>Abs(q.y-Low)<.01f&&q.area.Intersects(r)))return;
        Vector2 XZ(Vector3 p)=>new(p.X,p.Z);
        foreach(var home in ShoreInteriorRoutes.Values){
            var lane=home.Plan.ToGlobal(home.Lane);
            if(lane.Z<85)continue;
            var approach=new Rect2(XZ(home.Plan.ToGlobal(home.Landing)),Vector2.Zero)
                .Expand(XZ(home.Plan.ToGlobal(home.Toe))).Expand(XZ(lane)).Grow(.80f);
            if(approach.Intersects(r))return;
        }

        var c=r.GetCenter();
        float w=r.Size.X,d=r.Size.Y;
        Vector3 P(float u,float y,float v)=>new(c.X+w*u,Low+y,c.Y+d*v);
        // Protect a through-plane from the existing far-bank centerline to
        // the basin, keeping well outside the north/bridge reservations.
        var mouth=new Rect2(new Vector2(r.Position.X+.57f,r.Position.Y-.78f),
            new Vector2(w-1.14f,d*.65f+.78f));
        var walls=new (Vector3 center,Vector3 size)[]{
            (P(-.456f,.30f,-.015f),new(.158f,.60f,d*.86f)),
            (P(-.272f,.30f,.425f),new(w*.33f,.60f,.138f)),
            (P(.453f,.194f,.369f),new(.18f,.388f,d*.205f))
        };
        Rect2 Foot(Vector3 center,Vector3 size)=>new(XZ(center-size*.5f),new Vector2(size.X,size.Z));
        if(walls.Any(p=>!r.Encloses(Foot(p.center,p.size))||mouth.Intersects(Foot(p.center,p.size))))return;

        var root=Group("PojokCuciCourt",Vector3.Zero,districtRoot);
        var masonry=new Joinery();var timber=new Joinery();var roof=new Joinery();var paving=new Joinery();
        string[] brick=["#877361","#9d8169","#99765c","#a48870","#786b5c"];
        // The west edge is a physical low retaining wall, not a flat paint
        // cue. Wrap its brick courses around a longer rear return. The
        // east toe is low and short: keep sight into the nook near the seat.
        for(int k=0;k<walls.Length;k++){
            var (p,s)=walls[k];
            Solid(root,p,s);
            bool alongX=s.X>s.Z;
            float width=alongX?s.X:s.Z,thick=alongX?s.Z:s.X;
            int courses=k==2?3:5;
            float h=(s.Y-.045f)/courses;
            for(int j=0;j<courses;j++){
                int segments=(int)Ceiling(width/(j%2==0?.229f:.192f));
                float span=width/segments;
                for(int i=0;i<segments;i++){
                    var offset=(alongX?Vector3.Right:Vector3.Back)*((i+.5f)*span-width*.5f);
                    var brickPoint=p+offset+Vector3.Up*(-s.Y*.5f+(j+.5f)*h);
                    masonry.Plank(brickPoint.X,brickPoint.Y,brickPoint.Z,
                        alongX?span-.009f:thick,h-.009f,alongX?thick:span-.009f,Pick(brick,k*7+i+j));
                }
            }
            masonry.Plank(p.X,p.Y+s.Y*.5f-.024f,p.Z,s.X+.024f,.047f,s.Z+.021f,"#a49a82");
        }

        // Slatted west screen: broken line of sight rather than a rail or
        // tall blank wall. All boards are over the footprint of the curb.
        for(int i=0;i<9;i++){
            float v=-.32f+i*.087f;
            float h=1.06f+.36f*(i/8f)+.09f*Fr(2063,i,4);
            var a=P(-.456f,.57f,v);
            timber.Beam(a,P(-.452f,h,v+.008f),.034f,Pick(ScrapWood,802+i),5);
        }
        timber.Beam(P(-.456f,.94f,-.35f),P(-.456f,1.13f,.42f),.036f,"#7b674d",6);

        // Roof only over the recess and seat. The wash apron remains open
        // on the lane side and reads as a higher, separate part of the gang.
        // The lowest panel edge is above 2.10 m and adds no blocker.
        Vector3 Hood(float t,float f){
            float front=.02f+.085f*t+.024f*Sin(t*PI*2);
            return P(Mathf.Lerp(-.446f,.426f,t),2.122f+.19f*f+.068f*t,Mathf.Lerp(front,.456f,f));
        }
        foreach(float t in new[]{0f,1f}){
            var q=Hood(t,1);
            timber.Beam(new(q.X,Low+.55f,q.Z),q,.043f,"#897354",6);
            timber.Beam(q,Hood(t,0),.037f,"#746249",6);
        }
        timber.Beam(Hood(0,0),Hood(1,0),.041f,"#746248",7);
        timber.Beam(Hood(0,1),Hood(1,1),.052f,"#817157",7);
        for(int j=0;j<16;j++){
            float a=j/16f,b=(j+1)/16f;
            var shade=new Color(j is >=5 and <=7?"#aa9271":j>=12?"#8e7b61":"#65817b");
            Vector3 Q(float t,float f)=>Hood(t,f)+Vector3.Up*(j%2*.017f);
            roof.Shape.FlatQuad(Q(a,0),Q(b,0),Q(b,1),Q(a,1),shade);
            var under=Vector3.Down*.011f;
            roof.Shape.FlatQuad(Q(a,1)+under,Q(b,1)+under,Q(b,0)+under,Q(a,0)+under,shade.Darkened(.12f));
            roof.Beam(Q(b,0),Q(b,1),.017f,"#829187",5);
        }

        // A threshold with a diagonally widening mouth; flush with walking
        // grade and clear of the existing paving around the wash stand.
        Vector3 Edge(int i,bool back){
            float t=i/9f;
            return P(Mathf.Lerp(back?-.431f:-.33f,back?.409f:.31f,t),.064f,
                back?-.298f+.036f*Sin(t*PI):-.434f+.027f*Sin(t*PI*2));
        }
        for(int i=0;i<9;i++){
            var tone=new Color(i%3==0?"#a48968":"#a4967e");
            paving.Shape.FlatQuad(Edge(i,false),Edge(i+1,false),Edge(i+1,true),Edge(i,true),tone);
        }
        Place(masonry,"#b4a48d",root,.69f,FinishKind.Concrete);
        Place(timber,"#a99a81",root,.57f,FinishKind.Wood);
        Place(roof,"#a3a79a",root,.48f,FinishKind.Zinc);
        GroundSurface(Authored(paving.Shape,Vector3.Zero,"#b2a38e",root,.59f,FinishKind.Ceramic),GroundKind.Concrete,"#b2a38e",.12f);
        GD.Print($"COURT FORM west and rear returns with roof, bounds={r} clear_mouth={mouth} stand={P(0,0,-.21f)}");
    }
}
