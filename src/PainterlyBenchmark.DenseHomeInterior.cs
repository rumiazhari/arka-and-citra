using Godot;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private const string DenseHomePilotId="DI-19";
    private const float DenseHomeOpening=1.02f,DenseHomeDeck=.028f,DenseHomeHead=2.10f;
    private sealed record DenseHomeInterior(
        Node3D Plan,Node3D Door,Node3D Roof,Node3D Walls,Node3D Floor,Node3D Furnishings,MeshInstance3D DoorCue,
        Vector3 Open,Vector3 Closed,Vector3 Lane,Vector3 Entry,Vector3 Aisle,Vector3 Bedside,Vector3 TableSide,
        float Width,float Depth,float Height);
    private DenseHomeInterior? denseHomePilot;

    // DI-19 already has a board main room and a rear-set, lower lean-to wing.
    // Retain both masses; hollow only the existing primary volume, not the wing.
    private void BuildDenseHomeInterior(Node3D house,float x,float z,float w,float d,float h,int seed,int roofKind)
    {
        var plan=Group("BoardHome",new(x,0,z),house);
        var floor=Group("BoardHomeFloor",Vector3.Zero,plan);
        var walls=Group("BoardHomeWalls",Vector3.Zero,plan);
        var roof=Group("BoardHomeRoof",Vector3.Zero,plan);
        var furniture=Group("BoardHomeFurnishings",Vector3.Zero,plan);
        float doorX=w*.48f,left=doorX-DenseHomeOpening/2,right=doorX+DenseHomeOpening/2;

        // A modest raised plank floor, with its top above the terrain collider
        // so support checks can distinguish the deck from its foundation.
        const float sillRun=.145f;
        Solid(floor,new(w/2,DenseHomeDeck-.06f,-(d+sillRun)/2),new(w,.12f,d-sillRun));
        var sill=Group("BoardHomeSill",new(doorX,DenseHomeDeck/2,-sillRun/2),floor);
        sill.RotateX(Atan(DenseHomeDeck/sillRun));
        Solid(sill,new(0,-.032f,0),new(DenseHomeOpening+.086f,.064f,
            Sqrt(sillRun*sillRun+DenseHomeDeck*DenseHomeDeck)+.008f));
        var planks=new Joinery();
        var sillFrontLeft=new Vector3(left-.04f,.001f,0);var sillFrontRight=new Vector3(right+.04f,.001f,0);
        var sillBackLeft=new Vector3(left-.04f,DenseHomeDeck+.001f,-sillRun);
        var sillBackRight=new Vector3(right+.04f,DenseHomeDeck+.001f,-sillRun);
        planks.Shape.FlatQuad(sillBackLeft,sillBackRight,sillFrontRight,sillFrontLeft,new Color("#928061"));
        int rows=(int)Ceiling(w/.173f);
        for(int i=0;i<rows;i++){
            float u=w*(i+.5f)/rows;
            string paint=i%3==0?"#8f7a5f":i%4==1?"#796651":"#a08b6c";
            planks.Plank(u,DenseHomeDeck-.034f,-(d+sillRun)/2,w/rows-.004f,.068f,d-sillRun,paint);
        }
        Place(planks,"#baaa8e",floor,.48f,FinishKind.Wood);

        var body=new Joinery();var baseboards=new Joinery();var frame=new Joinery();
        void Panel(float a,float b,float z0,float z1,float bot,float top)
        {
            bool parallelX=Abs(z1-z0)<.001f;
            float len=parallelX?b-a:z1-z0,height=top-bot;
            var center=new Vector3((a+b)/2,bot+height/2,(z0+z1)/2);
            Solid(walls,center,new(parallelX?len:.11f,height,parallelX?.11f:len));
            int count=(int)Ceiling(len/.218f);
            for(int i=0;i<count;i++){
                float offset=len*((i+.5f)/count-.5f),panelW=len/count-.003f;
                var p=center+(parallelX?Vector3.Right:Vector3.Back)*offset;
                string paint=Pick(ScrapWood,seed+i*3+(int)(center.Z*59)+(int)(center.X*8));
                body.Plank(p.X,p.Y,p.Z,parallelX?panelW:.103f,height,parallelX?.103f:panelW,paint);
            }
            if(bot<=DenseHomeDeck)
                baseboards.Plank(center.X,.086f,center.Z,parallelX?len:.117f,.172f,parallelX?.117f:len,"#7d6952");
        }

        // Walls stay within the prior collision envelope. The front lintel
        // is the only section across the real opening, at 2.10 m above deck.
        Panel(.052f,w-.052f,-d+.056f,-d+.056f,DenseHomeDeck,h);
        Panel(.056f,.056f,-d+.060f,-.059f,DenseHomeDeck,h);
        Panel(w-.056f,w-.056f,-d+.06f,-.059f,DenseHomeDeck,h);
        Panel(.056f,left,-.054f,-.054f,DenseHomeDeck,h);
        Panel(right,w-.056f,-.054f,-.054f,DenseHomeDeck,h);
        Panel(left,right,-.054f,-.054f,DenseHomeHead+DenseHomeDeck,h);
        foreach(float jamb in new[]{left-.035f,right+.035f})
            frame.Plank(jamb,(DenseHomeHead+DenseHomeDeck)/2,.005f,.065f,DenseHomeHead+DenseHomeDeck,.14f,"#a68b6b");
        frame.Plank(doorX,DenseHomeHead+DenseHomeDeck+.036f,.003f,DenseHomeOpening+.145f,.072f,.15f,"#8f7351");
        // Retain the original dark, louvred wash-side window and framing.
        float sash=w*.20f;
        body.Plank(sash,1.385f,.010f,.66f,.69f,.033f,"#404941");
        for(int j=0;j<7;j++)
            frame.Plank(sash,1.105f+j*.093f,.039f,.622f,.066f,.065f,Pick(ScrapWood,seed+3+j));
        foreach(float rail in new[]{1.00f,1.76f})
            frame.Plank(sash,rail,.037f,.77f,.081f,.097f,"#987e5e");
        foreach(float jamb in new[]{sash-.36f,sash+.36f})
            frame.Plank(jamb,1.38f,.04f,.078f,.74f,.092f,"#857051");
        Place(body,"#b4a188",walls,.49f,FinishKind.Wood);
        Place(frame,"#a89980",walls,.51f,FinishKind.Wood);
        Place(baseboards,"#a18b70",plan,.47f,FinishKind.Wood);

        var steel=new Joinery();var fascia=new Joinery();
        OrganicRoof(steel,fascia,0,0,w,d,h,seed,roofKind);
        Place(steel,"#bcaf99",roof,.52f,FinishKind.Zinc);
        Place(fascia,"#b4a188",roof,.49f,FinishKind.Wood);

        // Park the working door behind the right return, never in the path.
        var closed=new Vector3(doorX,DenseHomeDeck,-.145f);
        var open=closed+Vector3.Right*(DenseHomeOpening+.06f);
        var door=Group("PintuGeser",open,plan);
        var leaf=new Joinery();var track=new Joinery();
        for(int i=0;i<8;i++)
            leaf.Plank(((i+.5f)/8-.5f)*DenseHomeOpening,1.045f,0,DenseHomeOpening/8-.003f,2.046f,.064f,
                i==2?"#796e58":i%3==0?"#61796f":"#6e8375");
        foreach(float f in new[]{.18f,1.08f,1.92f})leaf.Plank(0,f,-.034f,DenseHomeOpening,.073f,.028f,"#6a5541");
        foreach(float e in new[]{-.058f,.051f})
            leaf.Beam(new(-.34f,.94f,e),new(-.34f,1.13f,e),.022f,"#aaa080",7);
        Place(leaf,"#b0a290",door,.47f,FinishKind.Wood);
        Solid(door,new(0,1.045f,0),new(DenseHomeOpening,2.046f,.081f));
        track.Plank(doorX+.54f,DenseHomeHead+DenseHomeDeck,-.119f,2.18f,.062f,.061f,"#5c5341");
        Place(track,"#9d9279",walls,.50f,FinishKind.Iron);
        var doorCue=Box(closed+Vector3.Up*.082f,new(DenseHomeOpening,.089f,.080f),"#63796f",plan);
        doorCue.Visible=false;

        var wood=new Joinery();var fabric=new Joinery();var ware=new Joinery();
        const float bedX=.72f,bedZ=-3.12f,bedW=1.0f,bedL=1.96f;
        foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
            wood.Plank(bedX+sx*.421f,DenseHomeDeck+.145f,bedZ+sz*.88f,.09f,.29f,.09f,"#74604a");
        wood.Plank(bedX,DenseHomeDeck+.281f,bedZ,bedW,.133f,bedL,"#826d51");
        wood.Plank(bedX,DenseHomeDeck+.455f,bedZ-.943f,bedW,.36f,.068f,"#8c7554");
        fabric.Plank(bedX,DenseHomeDeck+.387f,bedZ,bedW-.043f,.116f,bedL-.08f,"#c6b79d");
        fabric.Plank(bedX,DenseHomeDeck+.463f,bedZ-.706f,.64f,.067f,.294f,"#d5c4a3");
        for(int i=0;i<13;i++)
            fabric.Plank(bedX,DenseHomeDeck+.453f,bedZ-.40f+i*.101f,bedW-.03f,.020f,.104f,i%5 is 0 or 1?"#b09c6e":"#58726a");
        Solid(furniture,new(bedX,DenseHomeDeck+.253f,bedZ),new(bedW,.506f,bedL));

        const float tableX=3.42f,tableZ=-2.82f,tableW=.72f,tableD=.66f,th=.72f;
        foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
            wood.Plank(tableX+sx*.303f,DenseHomeDeck+.323f,tableZ+sz*.277f,.057f,.65f,.057f,"#65523d");
        for(int j=0;j<5;j++)
            wood.Plank(tableX,DenseHomeDeck+th-.041f,tableZ+(j-2)*.132f,tableW,.082f,.129f,Pick(ScrapWood,seed+j));
        Solid(furniture,new(tableX,DenseHomeDeck+th/2,tableZ),new(tableW,th,tableD));
        var cup=new Vector3(tableX-.19f,DenseHomeDeck+th,tableZ-.112f);
        Spin(ware,cup,"#59746d",(.043f,0),(.051f,.101f),(.043f,.104f),(.037f,.014f),(.005f,.014f));
        wood.Plank(tableX+.103f,DenseHomeDeck+th+.016f,tableZ+.14f,.191f,.030f,.176f,"#c7b28c");
        fabric.Plank(tableX+.103f,DenseHomeDeck+th+.035f,tableZ+.126f,.186f,.009f,.167f,"#8b785a");

        // Household storage chest kept under the rear wall, off the turn.
        const float chestX=1.77f,chestZ=-3.98f,chestW=.67f,chestD=.42f,chestH=.48f;
        wood.Plank(chestX,DenseHomeDeck+chestH*.5f,chestZ,chestW,chestH,chestD,"#71634d");
        wood.Plank(chestX,DenseHomeDeck+chestH,chestZ,chestW+.032f,.051f,chestD+.053f,"#a38b65");
        ware.Plank(chestX,DenseHomeDeck+.321f,chestZ+.22f,.057f,.084f,.032f,"#9d9277");
        Solid(furniture,new(chestX,DenseHomeDeck+chestH*.5f,chestZ),new(chestW,chestH,chestD));

        // Thin printed/woven mat follows the walkable deck, no new collider.
        float runnerX=doorX;
        fabric.Plank(runnerX,DenseHomeDeck+.009f,-1.48f,.95f,.018f,1.23f,"#8c775a");
        for(int j=0;j<7;j++)
            fabric.Plank(runnerX,DenseHomeDeck+.020f,-2.025f+j*.182f,.89f,.006f,.027f,
                j%2==0?"#6f7c67":"#a58f65");

        var pendant=new Vector3(2.80f,1.99f,-2.31f);
        ware.Beam(pendant,pendant+Vector3.Up*.24f,.016f,"#4c4c42",7);
        Spin(ware,pendant,"#b3a47f",(.118f,0),(.115f,.052f),(.058f,.102f),(.01f,.103f));
        furniture.AddChild(new OmniLight3D{Name="BoardHomeLight",Position=pendant-Vector3.Up*.085f,
            LightColor=new Color("#e9d7a9"),LightEnergy=.45f,OmniRange=3.48f,OmniAttenuation=1.39f});
        Place(wood,"#b3a68e",furniture,.54f,FinishKind.Wood);
        Place(fabric,"#c6bca5",furniture,.36f,FinishKind.Fabric);
        Place(ware,"#a59c86",furniture,.48f,FinishKind.Paint);

        denseHomePilot=new(plan,door,roof,walls,floor,furniture,doorCue,open,closed,
            new(doorX,0,1.02f),new(doorX,DenseHomeDeck,-.66f),new(doorX,DenseHomeDeck,-1.58f),
            new(1.66f,DenseHomeDeck,-3.06f),new(2.59f,DenseHomeDeck,-2.82f),w,d,h);
    }

    private bool TrySlideDenseHomeDoor()
    {
        if(denseHomePilot is not {} home)return false;
        var q=home.Plan.ToLocal(walker.GlobalPosition);
        float x=q.X-home.Closed.X,z=q.Z-home.Closed.Z;
        if(Abs(x)>.82f || Abs(q.Y-DenseHomeDeck)>.30f || Abs(z)>1.17f)return false;
        // Reject a reach through the frontage beside the opening.
        if(q.Z>0 && Abs(x)*(-home.Closed.Z)/z>DenseHomeOpening*.5f-.025f)return false;
        // World-space visual and collider share the same leaf node. Do not
        // sweep its track across the standing player hull.
        const float radius=.265f;
        if(q.X>=home.Closed.X-DenseHomeOpening*.5f-radius &&
           q.X<=home.Open.X+DenseHomeOpening*.5f+radius &&
           Abs(z)<radius+.051f)return true;
        home.Door.Position=home.Door.Position==home.Open?home.Closed:home.Open;
        RefreshDenseHomeDoorCue(home);
        return true;
    }

    private static void RefreshDenseHomeDoorCue(DenseHomeInterior home)
    {
        home.DoorCue.Visible=!home.Walls.Visible && home.Door.Position==home.Closed;
    }

    private void DenseHomeCutaway(Node3D owner,Vector3 actor,bool overview,bool show)
    {
        if(denseHomePilot is not {} home || home.Plan.GetParent<Node3D>()!=owner)return;
        var q=home.Plan.ToLocal(actor);
        bool inside=q.X>.04f && q.X<home.Width-.04f && q.Z<.04f &&
            q.Z> -home.Depth-.04f && q.Y>-.10f && q.Y<home.Height+.04f;
        bool shell=overview || (!inside && show);
        home.Roof.Visible=shell;
        home.Walls.Visible=shell;
        foreach(var mesh in home.Door.GetChildren())
            if(mesh is MeshInstance3D visibleLeaf)visibleLeaf.Visible=shell;
        RefreshDenseHomeDoorCue(home);
    }
}

