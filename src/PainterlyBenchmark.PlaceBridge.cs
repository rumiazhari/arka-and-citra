using Godot;
using System.Linq;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // A small sheltered landing marks the crossing; all frame supports sit
    // on the existing bridge rails, and the paving is purely surface finish.
    private void PlaceBridgeVariation(){
        var crossing=District.Bridges.Single(b=>b.Id=="principal");
        float x=crossing.X, bank=District.Bank(x), half=crossing.Width*.5f;
        var apron=new Joinery();
        string[] clay=["#8a6954","#97755c","#846957","#a17f63","#a58c73"];
        for(int row=0;row<6;row++){
            float z=bank-2.70f+.30f*row;
            for(int i=-7;i<=7;i++){
                float cx=x+i*.29f+(row%2==0?0:.11f);
                if(System.MathF.Abs(cx-x)>2.08f-.07f*row)continue;
                apron.Plank(cx,Low+.046f+.001f*row,z,.274f,.014f,.282f,
                    clay[(i*3+row*7+110)%clay.Length]);
            }
        }
        Place(apron,"#b9a27e",districtRoot,.71f,FinishKind.Concrete);

        var timber=new Joinery();var roof=new Joinery();
        float z0=bank-.62f,z1=bank+1.42f;
        foreach(int side in new[]{-1,1}){
            float px=x+side*half, h=side<0?2.78f:2.57f;
            foreach(float z in new[]{z0+.22f,z1-.13f}){
                timber.Beam(new(px,Low+.91f,z),new(px,Low+h,z),.052f,"#695344",6);
                timber.Beam(new(px,Low+2.23f,z),new(px,Low+h,z+(z<bank?.33f:-.33f)),.034f,"#765f48",5);
            }
            timber.Beam(new(px,Low+h,z0-.08f),new(px,Low+h,z1+.07f),.058f,"#695847",6);
        }
        string[] repaired=["#838273","#929983","#80907d","#a9a593","#777c67"];
        for(int i=0;i<9;i++){
            float a=x-half-.16f+i*(2*half+.32f)/9,b=x-half-.16f+(i+1f)*(2*half+.32f)/9;
            float E(float px)=>Low+2.82f-(px-(x-half))/(2*half)*.21f;
            float tip=z0+.07f*Mathf.Sin(1.4f*i);
            Vector3 L(float px,float vz)=>new(px,E(px)-.10f*(vz-z0)/(z1-z0),vz);
            var c=new Color(repaired[i%repaired.Length]);
            var p=L(a,tip);var q=L(b,tip);var r=L(b,z1);var t=L(a,z1);
            roof.Shape.FlatQuad(p,q,r,t,c);
            roof.Shape.FlatQuad(t+Vector3.Down*.018f,r+Vector3.Down*.018f,q+Vector3.Down*.018f,p+Vector3.Down*.018f,c.Darkened(.15f));
            timber.Beam(q,r,.018f,"#747563",4);
        }
        Place(timber,"#ad987c",districtRoot,.68f,FinishKind.Wood);
        Place(roof,"#a29e88",districtRoot,.56f,FinishKind.Zinc);
    }
}
