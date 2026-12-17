using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Both faces of a hand-painted timber board share a single solid backing.
    private void LaneBoard(Vector3 center,float span,string downhill,string uphill,string pigment){
        handrails.Plank(center.X,center.Y,center.Z,span,.317f,.066f,"#ab9465");
        foreach(int face in new[]{-1,1}){
            var pivot=Group("PapanGang",center+Vector3.Back*(face*.04f),districtRoot);
            if(face<0)pivot.RotateY(PI);
            string text=face<0?downhill:uphill;
            handrails.Plank(center.X,center.Y,center.Z+face*.035f,span-.044f,.276f,.008f,pigment);
            Sign(pivot,text,new(0,0,.008f),Min(.16f,(span-.14f)/text.Length*1.36f));
            foreach(int end in new[]{-1,1})
                handrails.Plank(center.X+end*(span/2-.052f),center.Y,center.Z+face*.044f,.023f,.024f,.018f,"#bfb18d");
        }
    }

    private void SlopeLanding(Vector3 origin,float width,int seed,string id){
        // Old fragments of glazed wall tile reset as a bright anti-slip border.
        // Keep the centre of the gang continuous for carts.
        string[] hues=id switch {
            "S03" or "S08"=>["#76908c","#a7b199","#d3b889"],
            "S01" or "S06"=>["#a55f42","#98614a","#c18c59"],
            _=>["#818276","#847467","#a89c84"]
        };
        foreach(int side in new[]{-1,1}){
            for(int row=0;row<3;row++)
                for(int j=0;j<4;j++){
                    float u=origin.X+side*(width*.5f-.105f-j*.175f);
                    float v=origin.Z-.16f-row*.185f;
                    if(Fr(seed,j+side,row+12)<.13f)continue;
                    riverPaving.Plank(u,origin.Y+.027f,v,.162f,.023f,.174f,Pick(hues,j+row+3));
                }
        }
        if(id is not ("S01" or "S03" or "S06" or "S08"))return;
        bool west=origin.X<0, upper=origin.Y>-.2f;
        float px=origin.X+(west?-1:1)*width/2;
        var basePoint=new Vector3(px,origin.Y,origin.Z);
        handrails.Beam(basePoint,basePoint+Vector3.Up*2.27f,.045f,"#78533b",7);
        for(int j=0;j<4;j++)
            handrails.Plank(px,origin.Y+.33f+j*.109f,origin.Z,.092f,.074f,.092f,j%2==0?"#eee1bd":"#9c4131");
        LaneBoard(basePoint+Vector3.Up*2.09f,1.34f,upper?"TURUN KE KALI":west?"GANG BARAT":"TEPI KALI",
            upper?"JALAN RAYA":"NAIK KE JALAN",west?"#6a4836":"#335953");
    }

    private void ServiceCrossing(Act1Survey.Crossing bridge,float a,float b){
        // A former utility crossing, with a strapped water main and a
        // flood staff on its outer edge. All support stands on the rail.
        float x=bridge.X,half=bridge.Width/2,edge=x-half;
        float main=edge-.147f;
        handrails.Beam(new(main,Low+.37f,a),new(main,Low+.37f,b),.092f,"#477976",12);
        foreach(float end in new[]{a,b}){
            handrails.Beam(new(main,Low+.37f,end),new(main,Low-.23f,end),.093f,"#527878",12);
            handrails.Beam(new(edge,Low+.87f,end),new(edge,Low+2.74f,end),.052f,"#63543c",7);
            handrails.Beam(new(x+half,Low+.87f,end),new(x+half,Low+2.74f,end),.052f,"#63543c",7);
            handrails.Plank(x,Low+2.69f,end,bridge.Width+.28f,.082f,.113f,"#724b34");
        }
        LaneBoard(new(x,Low+2.48f,a),bridge.Width-.05f,"TUNTUN MOTOR","GANG BARAT","#8d4935");
        for(int j=0;j<=10;j++){
            float v=Mathf.Lerp(a,b,j/10f);
            handrails.Beam(new(main,Low+.37f,v-.025f),new(main,Low+.37f,v+.025f),.111f,"#775d42",9);
            handrails.Plank(edge-.064f,Low+.26f,v,.286f,.042f,.054f,"#614d39");
            handrails.Plank(edge-.064f,Low+.14f,v,.038f,.24f,.054f,"#614d39");
        }
        for(int i=0;i<26;i++){
            float u=Mathf.Lerp(a,b,i/26f),v=Mathf.Lerp(a,b,(i+1)/26f);
            float Height(float f)=>Low+2.78f-.41f*Sin(f*PI);
            handrails.Beam(new(edge,Height(i/26f),u),new(edge,Height((i+1)/26f),v),.015f,"#474538",5);
        }
        float gauge=x+half+.063f,gz=a+(b-a)/3;
        float y0=District.WaterY-.1f;
        handrails.Plank(gauge,y0+1.11f,gz,.134f,2.22f,.078f,"#d3c992");
        for(int j=0;j<22;j++){
            float y=y0+j*.10f;
            string hue=j<9?"#425551":j<15?"#cf932e":"#a23328";
            handrails.Plank(gauge,y,gz-.046f,j%5==0?.13f:.074f,.029f,.019f,hue);
        }
        handrails.Beam(new(gauge,Low+.58f,gz),new(x+half,Low+.58f,gz),.055f,"#605447");
    }
}
