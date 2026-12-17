using Godot;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void PlaceUpperSettlementForm(){
        var aprons=new Joinery();
        void Bay(Node3D front,float left,float right,float depth,float apronStart,float apronEnd,bool raised,int use){
            var shell=new Joinery();var beam=new Joinery();
            float w=right-left;
            int n=(int)Ceiling(w/.29f);
            Vector3 At(float u,float t){
                float outZ=use switch{0=>depth*(.59f+.41f*u),1=>depth*(1-.11f*u),
                    2=>depth*(.93f+.07f*Cos(u*PI)),_=>depth*(.78f+.22f*Sin(u*PI))};
                float h=use switch{0=>3.04f+.21f*u-.57f*t,1=>2.96f+.13f*u-.36f*t,
                    2=>2.88f-.29f*t,_=>3.03f-.31f*t+.08f*Sin(u*PI)};
                return new(left+w*u,h,.17f+t*(outZ-.17f));
            }
            string[] metal=["#736e63","#626d6d","#7d6859","#8b8273","#686a60"];
            string[] covers=["#aaa394","#8d997f","#7c8889","#b0a28a"];
            for(int i=0;i<n;i++){
                float a=i/(float)n,b=(i+1f)/n;
                var c=new Color(Pick(use==3?covers:metal,i/3+use*7));
                var lift=Vector3.Up*(i%2==0?.018f:0);
                shell.Shape.FlatQuad(At(a,0)+lift,At(b,0)+lift,At(b,1)+lift,At(a,1)+lift,c);
                beam.Beam(At(a,0)+lift,At(a,1)+lift,use==3?.013f:.020f,"#635d51",5);
                beam.Beam(At(a,1),At(b,1),use==0?.064f:.033f,"#69604f",5);
            }
            foreach(float u in new[]{.07f,.57f,.94f}){
                float x=left+u*w;
                beam.Beam(new(x,2.15f,.08f),new(x,At(u,0).Y,.13f),.067f,"#6a5847",6);
                beam.Beam(new(x,2.23f,.12f),At(u,.73f)-Vector3.Up*.047f,.049f,"#605449",6);
            }
            Place(shell,use==3?"#9fa38b":"#a09582",front,.52f,use==3?FinishKind.Fabric:FinishKind.Zinc);
            Place(beam,"#958571",front,.56f,FinishKind.Iron);
            const int rows=4;
            int cols=(int)Ceiling(w/.38f);
            Vector3 P(int i,int j){
                float x=Mathf.Lerp(left,right,i/(float)cols);
                float z=Mathf.Lerp(apronStart,apronEnd,j/(float)rows);
                var p=front.ToGlobal(new(x+.024f*Sin(i*2.9f+j+use),0,z+.031f*Sin(i*.9f+j*.65f+use)));
                return new(p.X,(raised?p.Y:0)+.021f,p.Z);
            }
            for(int i=0;i<cols;i++)for(int j=0;j<rows;j++){
                var a=P(i,j);var b=P(i+1,j);var c=P(i+1,j+1);var d=P(i,j+1);
                if(Max(Max(a.Z,b.Z),Max(c.Z,d.Z))>=38.45f)continue;
                var tint=new Color(use switch{0=>j<2?"#685f54":"#827260",1=>(i+j*2)%5==0?"#8c7964":"#a89375",
                    2=>"#796e63",_=>"#85806b"});
                aprons.Shape.FlatQuad(a,b,c,d,tint.Darkened(.12f*Fr(use,i,j)));
            }
        }
        var west=denseBuildings.First(b=>b.site.Id=="DI-01").root;
        Bay(west,.28f,4.21f,1.69f,.83f,1.94f,false,0);
        var east=denseBuildings.First(b=>b.site.Id=="DI-03").root;
        Bay(east,.34f,2.43f,1.21f,.78f,1.68f,false,1);
        Bay(east,2.61f,5.72f,1.86f,.78f,2.37f,false,1);
        var parts=riverLots.Single(l=>l.Id=="ACT1-RB-01");
        Bay(parts.Levels[0].near,3.95f,6.32f,1.40f,.56f,.87f,true,2);
        var nursery=riverLots.Single(l=>l.Id=="ACT1-RB-06");
        Bay(nursery.Levels[0].near,.23f,2.39f,1.34f,.50f,.88f,true,3);
        Place(aprons,"#aa9b83",districtRoot,.68f,FinishKind.Asphalt);
        GD.Print("PLACE FORMS ridge: western repair canopy, eastern double market bay and nursery edge");
    }
}
