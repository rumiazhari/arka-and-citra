using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // The street finish survives later vertical extensions. No economic or
    // character state is inferred from these architectural choices.
    private enum BaseCourse { Tegel, Repointed, Board, Screed }
    private sealed record Build(BaseCourse Base,string Glaze,string Trim,float Exposure);
    private static Build History(Lot l)=>l.Id switch{
        "ACT1-RB-01" or "ACT1-RB-07" or "ACT1-RB-25" or "ACT1-RB-28"=>new(BaseCourse.Tegel,"#528581","#315258",.22f),
        "ACT1-RB-04" or "ACT1-RB-24" or "ACT1-RB-15"=>new(BaseCourse.Tegel,"#c89d56","#694328",.31f),
        "ACT1-RB-03" or "ACT1-RB-11" or "ACT1-RB-16" or "ACT1-RB-19" or "ACT1-RB-23"=>new(BaseCourse.Board,"#86583e","#653f31",.5f),
        "ACT1-RB-02" or "ACT1-RB-10" or "ACT1-RB-17" or "ACT1-RB-21" or "ACT1-RB-22"=>new(BaseCourse.Repointed,"#b77955","#73463a",.63f),
        "Kulsum" or "Mushola" or "Apotek" =>new(BaseCourse.Tegel,"#558781","#345650",.16f),
        "Warung" or "Melati" or "Paviliun" or "Kios"=>new(BaseCourse.Tegel,"#b98144","#724b35",.39f),
        "Anggrek" or "Biru" or "Kenanga" or "Teras"=>new(BaseCourse.Tegel,"#59768a","#50595b",.26f),
        "TukangKayu" or "Atelier" or "Jahit"=>new(BaseCourse.Board,"#af7853","#684332",.27f),
        "Serambi" or "Kebun" or "Jambu" or "PosRonda"=>new(BaseCourse.Board,"#818568","#455e57",.55f),
        "Ujung" or "DapurBarat" or "Kost" or "Pipa"=>new(BaseCourse.Repointed,"#b45f40","#795844",.71f),
        "Mangga" or "Lurik" or "TambalBan"=>new(BaseCourse.Repointed,"#a0684a","#454e4b",.44f),
        "Bengkel" or "KosTimur" or "Pagar"=>new(BaseCourse.Screed,"#686f65","#414747",.6f),
        _=>new(BaseCourse.Screed,"#9d9884","#54716c",.3f)
    };
    private readonly List<(Lot owner,float left,float right)> skirts=new();
    private void Dado(Lot lot,Node3D face,float a,float b)
    {
        var h=History(lot);
        var skin=new Joinery();
        var bed=new Joinery();
        foreach(var (lo,hi) in new[]{(.21f,a-.083f),(b+.083f,lot.W-.21f)}){
            if(hi<=lo)continue;
            skirts.Add((lot,lo,hi));
            float w=hi-lo,mid=(lo+hi)/2;
            float height=h.Base==BaseCourse.Board?.624f:h.Base==BaseCourse.Tegel?.6f:.48f;
            bed.Plank(mid,height/2,.009f,w,height,.022f);
            bed.Plank(mid,height+.019f,.026f,w,.038f,.067f);
            if(h.Base==BaseCourse.Board){
                int n=(int)Ceiling(w/.143f);
                for(int i=0;i<n;i++)
                    skin.Plank(lo+(i+.5f)*w/n,.34f,.033f,w/n-.005f,.558f,.032f,
                        i==lot.Style%n?"#edce9c":h.Glaze);
                foreach(float y in new[]{.08f,.56f})skin.Plank(mid,y,.055f,w,.049f,.018f,h.Trim);
            }else if(h.Base==BaseCourse.Screed){
                skin.Plank(mid,.236f,.025f,w,.461f,.019f,h.Glaze);
                skin.Plank(mid,.085f,.042f,w,.132f,.028f,"#565e59");
            }else{
                bool tile=h.Base==BaseCourse.Tegel;
                int n=System.Math.Max(1,(int)Round(w/(tile?.20f:.221f))),rows=tile?3:6;
                for(int j=0;j<rows;j++){
                    float shift=tile?0:(j%2)*.5f;
                    for(int i=0;i<n+shift;i++){
                        float x=lo+Max(0,i-shift)*w/n,end=lo+Min(n,i+1-shift)*w/n;
                        float y=(j+.5f)*height/rows;
                        int tone=(i+3*j+lot.Style)%7;
                        string color=tile?(j==2 && tone%2==0?"#ded0aa":h.Glaze):
                            tone==0?"#8f5943":tone==2?"#ca8356":h.Glaze;
                        skin.Plank((x+end)/2,y,.03f,end-x-.006f,height/rows-(tile?.005f:.009f),.022f,color);
                        if(tile && j==2 && tone%2==0){
                            if(lot.Style%2==1){
                                skin.Plank((x+end)/2,y,.044f,end-x-.015f,.041f,.008f,h.Trim);
                                continue;
                            }
                            var c=new Vector3((x+end)/2,y,.043f);
                            var u=Vector3.Right*Min(.059f,(end-x)*.39f);
                            var v=Vector3.Up*.068f;
                            skin.Shape.FlatQuad(c-u,c+v,c+u,c-v,new Color(h.Trim));
                        }
                    }
                }
            }
        }
        Place(bed,"#998f7c",face,kind:FinishKind.Concrete);
        Place(skin,"#f7e8d4",face,h.Exposure,h.Base switch{
            BaseCourse.Tegel=>FinishKind.Ceramic, BaseCourse.Board=>FinishKind.Wood,
            BaseCourse.Repointed=>FinishKind.Clay,_=>FinishKind.Concrete});
    }

    // Give stitched kapok cushions a rolled crown and a bound perimeter.
    private static void Cushion(Joinery batch,Vector3 centre,float width,float depth,float height,string dye)
    {
        var cloth=batch.Shape;
        Vector3 P(int i,int row){
            float t=i*Mathf.Tau/24;
            float v=row*Mathf.Pi/8;
            float Signed(float x)=>CopySign(Pow(Abs(x),.42f),x);
            float r=Pow(Max(0,Sin(v)),.48f);
            return centre+new Vector3(width*.5f*r*Signed(Cos(t)),height*.5f*Signed(Cos(v)),
                depth*.5f*r*Signed(Sin(t)));
        }
        var color=new Color(dye);
        for(int i=0;i<24;i++){
            for(int j=1;j<7;j++)
                cloth.Quad(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),j==4?color.Darkened(.12f):color);
            cloth.Tri(P(i,1),P(i+1,1),centre+Vector3.Up*height/2,color);
            cloth.Tri(P(i+1,7),P(i,7),centre-Vector3.Up*height/2,color);
        }
    }
}
