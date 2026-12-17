using Godot;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void PlaceUpperGroundRealism()
    {
        var resurfaced=new Joinery();var seams=new Joinery();
        (float x,float lateral,float width,float depth)[] repairs=[
            (-23.4f,.66f,1.42f,.36f),(-14.9f,-.70f,2.11f,.52f),
            (-8.4f,1.18f,.84f,.29f),(-1.3f,-.74f,1.18f,.49f),
            (7.6f,.58f,2.31f,.44f),(16.5f,-.62f,1.68f,.58f),(23.2f,.78f,2.62f,.43f)];
        bool Road(Vector3 p)=>roadSurvey.Any(poly=>Geometry2D.IsPointInPolygon(new(p.X,p.Z),poly));
        for(int i=0;i<repairs.Length;i++){
            var (cx,shift,w,d)=repairs[i];
            var c=new Vector3(cx,.0048f,Jalan(cx)+shift);
            Vector3 Rim(int j){
                float a=(j%12)*Mathf.Tau/12;
                float scale=.84f+.18f*Fr(i,j%12,12);
                float x=cx+Cos(a)*w*.50f*scale;
                return new(x,c.Y,Jalan(x)+shift+Sin(a)*d*scale+.075f*Cos(a));
            }
            if(!Road(c)||Enumerable.Range(0,12).Any(j=>!Road(Rim(j))))continue;
            for(int j=0;j<12;j++){
                var a=Rim(j);var b=Rim(j+1);
                resurfaced.Shape.FlatTri(c,a,b,new Color(i%3==1?"#696760":"#777269").Darkened(.11f*Fr(i,j,1)));
                if((j+i)%4==0)continue;
                var u=(b-a).Normalized();var n=u.Cross(Vector3.Up)*.009f;
                var lift=Vector3.Up*.0018f;
                seams.Shape.FlatQuad(a-n+lift,b-n+lift,b+n+lift,a+n+lift,new Color("#575650"));
            }
        }
        void Finish(Joinery batch,string name,string tint){
            if(batch.Shape.Triangles==0)return;
            var p=Authored(batch.Shape,Vector3.Zero,"#8d877a",world,.75f,FinishKind.Asphalt);
            p.Name=name;p.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            GroundSurface(p,GroundKind.Asphalt,tint,-.11f);
        }
        Finish(resurfaced,"JalanColdPatches","#64615b");
        Finish(seams,"JalanTarSeams","#57554f");
    }
}
