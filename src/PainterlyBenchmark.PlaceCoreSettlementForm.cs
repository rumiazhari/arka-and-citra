using Godot;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void PlaceCoreSettlementForm(){
        var cloth=new Joinery(); var frames=new Joinery(); var grade=new Joinery();
        // All three elements start at the surveyed shop fronts; nothing is
        // planted in the continuous walking strip or story thresholds.
        void Shade(string id,float start,float end,float sweep,float h,int edge){
            var p=lots.Single(l=>l.Id==id);
            int n=(int)Ceiling((end-start)/.34f);
            Vector3 High(float u)=>p.Point(u,h+.24f,-.06f);
            Vector3 Outer(float u){
                float f=(u-start)/(end-start);
                float outZ=edge==0?sweep*(.40f+.60f*Sin(f*PI)):sweep*(.40f+.60f*f);
                return p.Point(u,h-(edge==0?.14f*Sin(f*PI):.19f*f),outZ);
            }
            string[] fabric=edge==0?["#a4835a","#996d57","#a48968","#7d8777"]:["#788d89","#91a29b","#a09c84","#8b8b76"];
            for(int i=0;i<n;i++){
                float x=Mathf.Lerp(start,end,i/(float)n),z=Mathf.Lerp(start,end,(i+1f)/n);
                var c=new Color(fabric[(i/2+edge)%fabric.Length]);var a=High(x);var b=High(z);
                var q=Outer(z);var d=Outer(x);
                cloth.Shape.FlatQuad(a,b,q,d,c);
                Vector3 down=Vector3.Down*.015f;
                cloth.Shape.FlatQuad(d+down,q+down,b+down,a+down,c.Darkened(.2f));
                if(i%3==0)frames.Beam(a,d,.024f,"#736550",5);
                frames.Beam(d,q,.020f,"#726957",5);
            }
        }
        Shade("Warung",.24f,4.76f,1.18f,2.59f,0);
        Shade("Jahit",.40f,4.80f,.86f,2.77f,1);
        Shade("DapurBarat",.55f,4.31f,1.01f,2.66f,1);
        Shade("Atelier",.79f,5.27f,1.27f,2.69f,0);
        Shade("Bengkel",.29f,6.10f,1.48f,2.86f,1);
        Shade("TambalBan",.78f,5.45f,1.18f,2.75f,1);

        // Tapered sunlit prayer forecourt: unlike the tight work-fronts it
        // stays open above. The shape follows the angled house face.
        foreach(var (id,rows,fan) in new[]{("Mushola",8,.18f),("Utara",5,.08f),("PosRonda",6,.23f)}){
        var hall=lots.Single(l=>l.Id==id);
        string[] stone=["#baaa8d","#a99b85","#b7a88e","#c4b49e","#b4aa94"];
        for(int row=0;row<rows;row++){
            float z=.12f+row*.246f,lo=.55f+fan*row,hi=hall.W-.54f-.10f*row;
            for(float u=lo+.12f;u<hi;u+=.29f){
                Vector3 q=hall.Point(u,0,z);float y=GroundY(q.X,q.Z)+.048f;
                var l=hall.Point(u-.13f,0,z-.112f);var r=hall.Point(u+.13f,0,z-.112f);
                var b=hall.Point(u+.13f,0,z+.112f);var a=hall.Point(u-.13f,0,z+.112f);
                Vector3 F(Vector3 v)=>new(v.X,y,v.Z);
                grade.Shape.FlatQuad(F(l),F(r),F(b),F(a),new Color(stone[((int)(u*13)+row*3)%stone.Length]));
            }
        }
        }
        Place(cloth,"#c9bda0",districtRoot,.47f,FinishKind.Paint);
        Place(frames,"#ab9d81",districtRoot,.58f,FinishKind.Wood);
        Place(grade,"#ccbea6",districtRoot,.69f,FinishKind.Ceramic);
        GD.Print("PLACE FORMS Gang Utara, Gang Tengah, and Jalan: opposite domestic and workshop eaves with open shared courts");
    }
}
