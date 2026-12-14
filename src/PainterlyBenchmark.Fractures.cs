using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Integer hash for repairs and missing pieces. Never consume the planting RNG.
    private static float Fleck(int x,int y,int seed)
    {
        uint v=unchecked((uint)(x*758429+y*71993+seed*160619));
        v=unchecked((v^(v>>16))*0x7feb352du);
        v=unchecked((v^(v>>15))*0x846ca68bu);
        return ((v^(v>>16))&65535)/65535f;
    }
    private void Spall(Lot l,Node3D parent,float x,float y)
    {
        var concrete=new Joinery();var rods=new Joinery();
        float extent=elapsedDays>=365?.37f:.19f;
        Vector3 Point(int i){
            float a=Mathf.Tau*(i%19)/19;
            float d=.57f+.43f*Fleck(i%19,1,l.Style);
            return new(x+.079f*Cos(a)*d,y+extent*Sin(a)*d,.119f);
        }
        var centre=new Vector3(x,y,.113f);
        for(int j=0;j<19;j++){
            var a=Point(j);var b=Point(j+1);
            concrete.Shape.FlatTri(a,b,centre,new Color(j%3==0?"#77624d":"#58524a"));
            concrete.Beam(a,b,.006f,"#b8a37c");
        }
        var crack=Point(4);
        for(int j=0;j<7;j++){
            var next=crack+new Vector3(.034f*(Fleck(j,7,l.Style)-.5f),.067f,0);
            concrete.Beam(crack,next,.004f,"#423731");
            crack=next;
        }
        if(elapsedDays>=365){
            foreach(float dx in new[]{-.022f,.023f})
                rods.Beam(new(x+dx,y-.2f,.126f),new(x+dx,y+.212f,.126f),.008f,"#7d482e");
            foreach(float dy in new[]{-.12f,.01f,.14f})
                rods.Beam(new(x-.039f,y+dy,.134f),new(x+.038f,y+dy,.134f),.004f,"#8e5635");
        }
        Place(concrete,"#e5d9c9",parent,kind:FinishKind.Concrete);
        Place(rods,"#af8565",parent,.91f,FinishKind.Iron);
    }

    private void Pane(Lot l,Node3D node,float left,float right,int level)
    {
        var glass=new Joinery();
        float span=right-left;
        if(level==0 && elapsedDays>=90 && Upkeep(l.Id)==Care.Vacant){
            float x=left+span/4;
            glass.Plank((left+x)/2,1.56f,-.119f,span/4,1.34f,.018f);
            glass.Plank(right-span/4,1.56f,-.119f,span/2,1.34f,.018f);
            // A single broken light. Retain the bars, lintel and collision plane.
            foreach(int side in new[]{-1,1}){
                float y=1.56f+.67f*side;
                Vector3 Tip(int i)=>new(x+span*i/28,y-side*(.146f+.35f*Fleck(i,side,l.Style)),-.119f);
                for(int i=0;i<7;i++){
                    var a=Tip(i);var b=Tip(i+1);
                    glass.Shape.FlatQuad(new(a.X,y,a.Z),a,b,new(b.X,y,b.Z),Colors.White);
                }
            }
        }else glass.Plank((left+right)/2,1.56f,-.119f,span,1.34f,.018f);
        Place(glass,"#5b7174",node,.13f,FinishKind.Pane);
    }

    private void LodgingNotice(Node3D front)
    {
        // Paper survives under the awning. Lower tabs curl away from wet masonry.
        var paper=new Joinery();
        float loss=elapsedDays>=365?.27f:elapsedDays>=90?.17f:elapsedDays>=30?.072f:elapsedDays>=7?.018f:0;
        for(int i=0;i<12;i++){
            float x=4.19f+i*.043f;
            float y=1.08f+loss*Fleck(i,0,10);
            float lip=.002f+loss*.18f*Fleck(i,6,10);
            var tint=new Color("#ebd097").Darkened(loss*.46f);
            paper.Shape.FlatQuad(new(x,1.77f,.009f),new(x+.043f,1.77f,.009f),
                new(x+.043f,y,lip),new(x,y,lip),tint);
            paper.Plank(x+.0215f,1.672f,.023f,.043f,.118f,.004f,"#7b4128");
        }
        for(int i=0;i<4;i++)
            paper.Plank(4.412f,1.55f-i*.035f,.027f,.282f+.073f*Fleck(i,2,10),.013f,.005f,"#514036");
        Place(paper,"#e1d4b9",front,kind:FinishKind.Fabric);
        Sign(front,"KOS",new(4.45f,1.67f,.029f),.088f);
    }

    private void StreetLoss()
    {
        if(elapsedDays<30)return;
        var bike=streetBikes[2];
        var parts=new Joinery();
        // A split seat and a wheel left on a repair block at the eastern bend.
        parts.Plank(0,.081f,-.13f,.252f,.16f,.29f,"#766c57");
        parts.Plank(.007f,.851f,-.37f,.18f,.009f,.15f,"#b69a68");
        for(int j=0;j<4;j++)parts.Plank(0,.858f,-.44f+j*.046f,.25f,.007f,.012f,"#5c5750");
        Place(parts,"#cfb58c",bike,kind:FinishKind.Fabric);
        if(elapsedDays<90)return;
        var patch=new Joinery();
        foreach(float x in new[]{-1.15f,-.8f}){
            patch.Plank(x,1.239f,.762f,.207f,.548f,.028f,"#765940");
            patch.Plank(x,1.43f,.78f,.026f,.026f,.015f,"#99968a");
        }
        patch.Plank(-.975f,1.085f,.789f,1.15f,.066f,.046f,"#644536");
        Place(patch,"#c9a77a",parked.Find(v=>v.body.Name=="Hatchback").body,kind:FinishKind.Wood);
    }
}
