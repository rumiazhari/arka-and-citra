using Godot;
using System;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Tie the grade to the foundation and both asphalt shoulders.
    private static float Grade(float x,float z)
    {
        float bank=Mathf.SmoothStep(0,2.3f,Min(Abs(z-4.8f)-2.45f,Max(Abs(x)-4.85f,Abs(z+1.8f)-3.3f)));
        return -.02f+bank*(.14f+.08f*Sin(x*1.7f+z)+.065f*Cos(z*2.3f-x*.6f)+.034f*Sin(x*4-z*3));
    }

    private void BuildVerge()
    {
        var ground=new Sculpt();
        Vector3 Sample(int i,int j){
            float x=i*.25f,z=j*.25f;
            return new(x,Grade(x,z),z);
        }
        for(int i=-76;i<76;i++)
        for(int j=-76;j<76;j++){
            var p=Sample(i,j);
            float vein=Sin(p.X*.91f+p.Z*.6f)+.5f*Cos(p.Z*2.4f)+p.Y*3;
            float mud=Mathf.SmoothStep(.15f,.8f,Abs(Abs(p.Z-4.8f)-2.5f));
            var c=new Color("#ae8554").Lerp(new Color("#c3b574").Lerp(new Color("#527456"),Mathf.SmoothStep(-1,1.3f,vein)),mud);
            ground.Quad(p,Sample(i+1,j),Sample(i+1,j+1),Sample(i,j+1),c.Darkened(R(0,.09f)));
        }
        Authored(ground,Vector3.Zero,"#92936c",world,.65f).Name = "TerrainSurface";
        var curb=new Sculpt();
        var weeds=new Sculpt();
        var stems=new Sculpt();
        foreach(float side in new[]{-1f,1f})
        for(int i=-23;i<23;i++){
            float x=i*.82f,z=4.8f+side*2.36f;
            bool split=i%7==2 || i%5==-2;
            float h=split?.025f:R(.06f,.082f);
            // Section with chamfered top and spalled end.
            Vector2[] section={new(-.116f,-.024f),new(-.116f,h-.019f),new(-.086f,h),new(.085f,h),new(.116f,h-.024f),new(.116f,-.024f)};
            Vector3 P(int k,bool end)=>new(x+(end?.805f-(split?k*.045f:0):0),section[k].Y,z+section[k].X);
            var stone=Shade("#cbc4ac");
            for(int k=0;k<5;k++){
                curb.Quad(P(k,false),P(k+1,false),P(k+1,true),P(k,true),stone);
                if(k>0)foreach(bool end in new[]{true,false})
                    curb.Tri(P(0,end),P(k,end),P(k+1,end),stone.Darkened(.27f));
            }
            if(!split && i%3!=0)continue;
            for(int j=0;j<10;j++){
                float xx=x+R(-.55f,.75f),zz=z+side*R(.14f,.84f);
                if(side<0 && xx>-2 && xx<1)continue;
                var root=new Vector3(xx,Grade(xx,zz),zz);
                for(int b=0;b<9;b++){
                    float a=b*2.4f+xx;
                    var d=new Vector3(Cos(a),0,Sin(a));
                    var across=d.Cross(Vector3.Up);
                    float scale=R(.16f,.57f);
                    Vector3 Path(float t)=>root+scale*(d*t*.84f+Vector3.Up*(1.95f*t-1.51f*t*t));
                    var c=Shade(b%3==0?"#c6ad55":"#6c9651");
                    for(int k=0;k<6;k++){
                        float t=k/6f,u=(k+1)/6f;
                        Vector3 Edge(float f)=>Path(f)+across*(.002f+.036f*Sin(f*3.14f));
                        weeds.Quad(Path(t),Edge(t),Edge(u),Path(u),c.Darkened(.36f*(1-t)));
                    }
                    if(b==0 && j%2==0){
                        var tip=root+Vector3.Up*scale*1.24f+d*.14f;
                        stems.Tube(new[]{root,tip},new[]{.009f,.004f},new Color("#918352"),4);
                        for(int k=0;k<6;k++){
                            float angle=k*Mathf.Tau/6;
                            stems.Leaf(tip,tip+new Vector3(Cos(angle)*.066f,.03f,Sin(angle)*.066f),.025f,new Color("#ffd07a"));
                        }
                    }
                }
            }
        }
        Authored(curb,Vector3.Zero,"#aca48d",world,.73f);
        Authored(weeds,Vector3.Zero,"#a9b87b",world,.22f);
        Authored(stems,Vector3.Zero,"#ebbd72",world,.2f);
    }
}
