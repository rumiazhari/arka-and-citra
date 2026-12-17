using Godot;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private const string DenseHomePilotId="DI-19";
    private const float DenseHomeOpening=1.02f,DenseHomeDeck=.028f,DenseHomeHead=2.10f;
    private sealed record DenseHomeInterior(
        Node3D Plan,Node3D Door,Node3D Roof,Node3D Walls,Node3D Floor,Node3D Furnishings,MeshInstance3D DoorCue,
        Vector3 Open,Vector3 Closed,Vector3 Lane,Vector3 Entry,Vector3 Aisle,Vector3 Bedside,Vector3 TableSide,
        float Width,float Depth,float Height,string Id,DenseKitchenInterior? Kitchen,Vector3[] KitchenRoute);
    private sealed record DenseKitchenSpec(float X,float Z,float W,float D,float Height,int Seed,int RoofKind);
    private sealed record DenseKitchenInterior(Node3D Plan,Node3D Walls,Node3D Roof,Node3D Floor,Node3D Furnishings,Aabb Bounds);
    private readonly List<DenseHomeInterior> denseHomeInteriors=new();
    private readonly Dictionary<Node3D,DenseHomeInterior> denseByOwner=new();
    private DenseHomeInterior? denseHomePilot;
    private static bool IsDenseHomeInterior(string id)=>id is DenseHomePilotId or "DI-21" or "DI-23";

    // DI-19 already has a board main room and a rear-set, lower lean-to wing.
    // Retain both masses; hollow only the existing primary volume, not the wing.
    private void BuildDenseHomeInterior(string id,Node3D house,float x,float z,float w,float d,float h,int seed,int roofKind,DenseKitchenSpec? kitchen)
    {
        bool infill=!IsDenseHomeInterior(id), narrow=w<3.15f;
        bool brickHome=id=="DI-21", petak=id=="DI-23";
        float head=Min(DenseHomeHead,h-DenseHomeDeck-.045f);
        const float portal=-2.20f,portalHalf=.57f;
        var plan=Group("BoardHome",new(x,0,z),house);
        var floor=Group("BoardHomeFloor",Vector3.Zero,plan);
        var walls=Group("BoardHomeWalls",Vector3.Zero,plan);
        var roof=Group("BoardHomeRoof",Vector3.Zero,plan);
        var furniture=Group("BoardHomeFurnishings",Vector3.Zero,plan);
        float doorX=infill?(narrow?.63f:id=="DI-29"?1.22f:w*.46f):w*.48f,left=doorX-DenseHomeOpening/2,right=doorX+DenseHomeOpening/2;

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

        var body=new Joinery();var baseboards=new Joinery();var frame=new Joinery();var finish=new Joinery();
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
                if((brickHome || infill && seed%3==2) && bot<.86f){
                    float upper=Min(top,.86f);
                    finish.Plank(p.X,(bot+upper)*.5f,p.Z,parallelX?panelW+.0015f:.104f,upper-bot,
                        parallelX?.104f:panelW+.0015f, i%5==0?"#9c735e":"#8b7967");
                    if(top>upper)
                        body.Plank(p.X,(upper+top)*.5f,p.Z,parallelX?panelW:.103f,top-upper,parallelX?.103f:panelW,paint);
                }else if(petak || infill && seed%3==1){
                    for(int rib=0;rib<4;rib++){
                        var at=p+(parallelX?Vector3.Right:Vector3.Back)*((rib-1.5f)*panelW/4);
                        float thickness=.092f+(rib%2)*.024f;
                        finish.Plank(at.X,at.Y,at.Z,parallelX?panelW/4:thickness,height,parallelX?thickness:panelW/4,
                            Pick(ScrapMetal,seed+i/3+(int)(center.X*4)+(int)(center.Z*7)));
                    }
                }else body.Plank(p.X,p.Y,p.Z,parallelX?panelW:.103f,height,parallelX?.103f:panelW,paint);
            }
            if(bot<=DenseHomeDeck)
                baseboards.Plank(center.X,.086f,center.Z,parallelX?len:.117f,.172f,parallelX?.117f:len,"#7d6952");
        }

        // Walls stay within the prior collision envelope. The front lintel
        // is the only section across the real opening, at 2.10 m above deck.
        Panel(.052f,w-.052f,-d+.056f,-d+.056f,DenseHomeDeck,h);
        // Inset occluders in full panels only. The camera can still see out
        // through the slider and through the DI-21 side opening.
        void Occlude(float u,float v,float width,float depth){
            walls.AddChild(new OccluderInstance3D{
                Position=new(u,h/2,v),
                Occluder=new BoxOccluder3D{Size=new(width,h-.18f,depth)}
            });
        }
        Occlude(w/2,-d+.056f,w-.24f,.042f);
        Occlude(.056f,-d/2,.042f,d-.24f);
        if(kitchen==null)Occlude(w-.056f,-d/2,.042f,d-.24f);
        Panel(.056f,.056f,-d+.060f,-.059f,DenseHomeDeck,h);
        if(kitchen==null)Panel(w-.056f,w-.056f,-d+.06f,-.059f,DenseHomeDeck,h);
        else{
            Panel(w-.056f,w-.056f,-d+.06f,portal-portalHalf,DenseHomeDeck,h);
            Panel(w-.056f,w-.056f,portal+portalHalf,-.059f,DenseHomeDeck,h);
            Panel(w-.056f,w-.056f,portal-portalHalf,portal+portalHalf,head+DenseHomeDeck,h);
            foreach(float edge in new[]{portal-portalHalf-.031f,portal+portalHalf+.031f})
                frame.Plank(w-.062f,(head+DenseHomeDeck)/2,edge,.151f,head+DenseHomeDeck,.052f,"#907850");
            frame.Plank(w-.062f,head+DenseHomeDeck+.017f,portal,.164f,.052f,portalHalf*2+.13f,"#877455");
        }
        Panel(.056f,left,-.054f,-.054f,DenseHomeDeck,h);
        Panel(right,w-.056f,-.054f,-.054f,DenseHomeDeck,h);
        Panel(left,right,-.054f,-.054f,head+DenseHomeDeck,h);
        foreach(float jamb in new[]{left-.035f,right+.035f})
            frame.Plank(jamb,(head+DenseHomeDeck)/2,.005f,.065f,head+DenseHomeDeck,.14f,"#a68b6b");
        frame.Plank(doorX,head+DenseHomeDeck+.036f,.003f,DenseHomeOpening+.145f,.072f,.15f,"#8f7351");
        // Retain the original dark, louvred wash-side window and framing.
        float sash=infill?(narrow?w-.55f:w*.16f):w*.20f;
        body.Plank(sash,1.385f,.010f,.66f,.69f,.033f,"#404941");
        for(int j=0;j<7;j++)
            frame.Plank(sash,1.105f+j*.093f,.039f,.622f,.066f,.065f,Pick(ScrapWood,seed+3+j));
        foreach(float rail in new[]{1.00f,1.76f})
            frame.Plank(sash,rail,.037f,.77f,.081f,.097f,"#987e5e");
        foreach(float jamb in new[]{sash-.36f,sash+.36f})
            frame.Plank(jamb,1.38f,.04f,.078f,.74f,.092f,"#857051");
        Place(body,"#b4a188",walls,.49f,FinishKind.Wood);
        if(brickHome || petak || infill && seed%3!=0)Place(finish,(brickHome || infill && seed%3==2)?"#b5a393":"#c1b5a1",walls,.53f,brickHome?FinishKind.Concrete:FinishKind.Zinc);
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
            leaf.Plank(((i+.5f)/8-.5f)*DenseHomeOpening,head*.5f-.005f,0,DenseHomeOpening/8-.003f,head-.054f,.064f,
                i==2?"#796e58":i%3==0?"#61796f":"#6e8375");
        foreach(float f in new[]{.18f,1.08f,1.92f})leaf.Plank(0,f,-.034f,DenseHomeOpening,.073f,.028f,"#6a5541");
        foreach(float e in new[]{-.058f,.051f})
            leaf.Beam(new(-.34f,.94f,e),new(-.34f,1.13f,e),.022f,"#aaa080",7);
        Place(leaf,"#b0a290",door,.47f,FinishKind.Wood);
        Solid(door,new(0,head*.5f-.005f,0),new(DenseHomeOpening,head-.054f,.081f));
        track.Plank(doorX+.54f,head+DenseHomeDeck,-.119f,2.18f,.062f,.061f,"#5c5341");
        Place(track,"#9d9279",walls,.50f,FinishKind.Iron);
        var doorCue=Box(closed+Vector3.Up*.082f,new(DenseHomeOpening,.089f,.080f),"#63796f",plan);
        doorCue.Visible=false;

        var wood=new Joinery();var fabric=new Joinery();var ware=new Joinery();
        var site=System.Array.Find(DenseSites,p=>p.Id==id)!;
        float bedX=brickHome?.63f:petak?.69f:.72f,bedZ=brickHome?-2.76f:petak?-2.12f:-3.12f;
        float bedW=brickHome?.91f:petak?.94f:1f,bedL=brickHome?1.84f:petak?1.78f:1.96f;
        if(infill){
            bedX=narrow?w-.58f:id=="DI-29"?.535f:.59f;
            bedW=id=="DI-29"?.74f:.81f;
            bedL=1.85f;
            bedZ=-d+1.13f;
        }
        if(infill){
            FitStreetRoom(site,furniture,w,d,doorX,seed,wood,fabric,ware);
            // A painted lower lining protects the bed and the work bench.
            // Hang lightweight storage above the existing table footprint.
            string accent=site.Paint;
            float back=-d+.129f;
            wood.Plank(w/2,.59f,back,w-.25f,1.1f,.025f,accent);
            wood.Plank(w/2,1.15f,back+.018f,w-.24f,.052f,.034f,"#66533c");
            float hook=narrow?.56f:w-.61f;
            for(int i=0;i<2;i++){
                float py=1.22f+i*.41f;
                wood.Plank(hook,py,back+.137f,.77f,.049f,.277f,"#856749");
                foreach(float dx in new[]{-.29f,.29f})
                    steelBrace(hook+dx,py);
                if(i==0){
                    for(int j=-1;j<=1;j++)
                        Spin(ware,new(hook+j*.202f,py+.025f,back+.132f),j==0?accent:"#aa9469",
                            (.077f,0),(.082f,.12f+j*.026f),(.067f,.13f+j*.026f),(0,.13f+j*.026f));
                }else{
                    for(int j=0;j<3;j++)
                        fabric.Plank(hook-.121f,py+.054f+.059f*j,back+.139f,.41f,.058f,.24f,
                            j==1?accent:"#a78c6b");
                }
            }
            void steelBrace(float u,float py)=>ware.Beam(new(u,py-.18f,back+.028f),new(u,py-.02f,back+.24f),.012f,"#54554b");
            if(site.Signage.Length==0){
                // A family keepsakes board or a paper wall calendar above the pillow.
                float u=bedX,v=1.58f;
                wood.Plank(u,v,back+.03f,.54f,.65f,.045f,"#694832");
                fabric.Plank(u,v,back+.057f,.49f,.60f,.014f,"#ddd0ac");
                fabric.Plank(u,v+.19f,back+.069f,.47f,.19f,.014f,accent);
                if(seed%2==0){
                    for(int row=0;row<5;row++)for(int col=0;col<7;col++)
                        fabric.Plank(u+(col-3)*.059f,v+.034f-row*.065f,back+.069f,.031f,.032f,.008f,
                            col==0?"#9b4936":"#524f41");
                }else{
                    for(int j=-1;j<=1;j++){
                        float cx=u+j*.143f;
                        fabric.Plank(cx,v-.06f,back+.069f,.124f,.21f,.013f,j==0?"#896a4f":"#527473");
                        fabric.Plank(cx,v-.217f,back+.071f,.096f,.009f,.012f,"#65594c");
                    }
                }
            }
        }
        if(site.Signage.Length>0)
            DressTrade(site,bedX,bedZ,furniture,wood,fabric,ware);
        else{
        foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
            wood.Plank(bedX+sx*(bedW*.5f-.079f),DenseHomeDeck+.145f,bedZ+sz*(bedL*.5f-.100f),.09f,.29f,.09f,"#74604a");
        wood.Plank(bedX,DenseHomeDeck+.281f,bedZ,bedW,.133f,bedL,"#826d51");
        wood.Plank(bedX,DenseHomeDeck+.455f,bedZ-bedL*.5f+.037f,bedW,.36f,.068f,"#8c7554");
        fabric.Plank(bedX,DenseHomeDeck+.387f,bedZ,bedW-.043f,.116f,bedL-.08f,"#c6b79d");
        fabric.Plank(bedX,DenseHomeDeck+.463f,bedZ-bedL*.5f+.274f,.64f,.067f,.294f,"#d5c4a3");
        for(int i=0;i<13;i++)
            fabric.Plank(bedX,DenseHomeDeck+.453f,bedZ-.40f+i*.101f,bedW-.03f,.020f,.104f,i%5 is 0 or 1?"#b09c6e":infill?site.Paint:"#58726a");
        Solid(furniture,new(bedX,DenseHomeDeck+.253f,bedZ),new(bedW,.506f,bedL));

        }
        if(kitchen==null){
        float tableX=petak?2.88f:3.42f,tableZ=petak?-2.34f:-2.82f;
        if(infill){
            tableX=narrow?.57f:w-.62f;
            tableZ=-d+.63f;
        }
        const float tableW=.72f,tableD=.66f,th=.72f;
        foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
            wood.Plank(tableX+sx*.303f,DenseHomeDeck+.323f,tableZ+sz*.277f,.057f,.65f,.057f,"#65523d");
        for(int j=0;j<5;j++)
            wood.Plank(tableX,DenseHomeDeck+th-.041f,tableZ+(j-2)*.132f,tableW,.082f,.129f,Pick(ScrapWood,seed+j));
        Solid(furniture,new(tableX,DenseHomeDeck+th/2,tableZ),new(tableW,th,tableD));
        if(infill)ShoreDomesticDetail(furniture,id,new(tableX,DenseHomeDeck+th,tableZ),new(tableW,tableD));
        else{
        var cup=new Vector3(tableX-.19f,DenseHomeDeck+th,tableZ-.112f);
        Spin(ware,cup,"#59746d",(.043f,0),(.051f,.101f),(.043f,.104f),(.037f,.014f),(.005f,.014f));
        wood.Plank(tableX+.103f,DenseHomeDeck+th+.016f,tableZ+.14f,.191f,.030f,.176f,"#c7b28c");
        fabric.Plank(tableX+.103f,DenseHomeDeck+th+.035f,tableZ+.126f,.186f,.009f,.167f,"#8b785a");

        }
        // Household storage chest kept under the rear wall, off the turn.
        float chestX=petak?2.92f:1.77f,chestZ=petak?-1.06f:-3.98f;
        if(infill){
            chestX=tableX;
            chestZ=tableZ+.63f;
        }
        const float chestW=.67f,chestD=.42f,chestH=.48f;
        if(!narrow){
        wood.Plank(chestX,DenseHomeDeck+chestH*.5f,chestZ,chestW,chestH,chestD,"#71634d");
        wood.Plank(chestX,DenseHomeDeck+chestH,chestZ,chestW+.032f,.051f,chestD+.053f,"#a38b65");
        ware.Plank(chestX,DenseHomeDeck+.321f,chestZ+.22f,.057f,.084f,.032f,"#9d9277");
        Solid(furniture,new(chestX,DenseHomeDeck+chestH*.5f,chestZ),new(chestW,chestH,chestD));
        }

        }
        // Thin printed/woven mat follows the walkable deck, no new collider.
        float runnerX=doorX;
        fabric.Plank(runnerX,DenseHomeDeck+.009f,-1.48f,.95f,.018f,1.23f,"#8c775a");
        for(int j=0;j<7;j++)
            fabric.Plank(runnerX,DenseHomeDeck+.020f,-2.025f+j*.182f,.89f,.006f,.027f,
                j%2==0?"#6f7c67":"#a58f65");

        var pendant=new Vector3(brickHome?1.82f:petak?2.30f:2.80f,brickHome?1.86f:1.99f,-2.31f);
        if(infill)pendant=new(doorX,h-.24f,-d*.5f);
        ware.Beam(pendant,pendant+Vector3.Up*.24f,.016f,"#4c4c42",7);
        Spin(ware,pendant,"#b3a47f",(.118f,0),(.115f,.052f),(.058f,.102f),(.01f,.103f));
        furniture.AddChild(new OmniLight3D{Name="BoardHomeLight",Position=pendant-Vector3.Up*.085f,
            LightColor=new Color("#e9d7a9"),LightEnergy=infill?.86f:.45f,OmniRange=infill?4.2f:3.48f,OmniAttenuation=1.39f});
        Place(wood,"#b3a68e",furniture,.54f,FinishKind.Wood);
        Place(fabric,"#c6bca5",furniture,.36f,FinishKind.Fabric);
        Place(ware,"#a59c86",furniture,.48f,FinishKind.Paint);

        DenseKitchenInterior? wing=kitchen!=null?BuildDenseKitchen(house,kitchen,z,portal,portalHalf,head):null;
        float kitchenZ=kitchen!=null?kitchen.Z-z:0;
        Vector3 tableSide=kitchen!=null?new(w+1.70f,DenseHomeDeck,kitchenZ-2.53f)
            :petak?new(2.15f,DenseHomeDeck,-2.34f):new(2.59f,DenseHomeDeck,-2.82f);
        Vector3[] kitchenRoute=kitchen!=null?[
            new(1.55f,DenseHomeDeck,portal),new(w+.64f,DenseHomeDeck,portal),
            new(w+1.70f,DenseHomeDeck,portal),tableSide,new(w+1.70f,DenseHomeDeck,kitchenZ-2.93f)
        ]:[];
        var home=new DenseHomeInterior(plan,door,roof,walls,floor,furniture,doorCue,open,closed,
            new(doorX,0,1.02f),new(doorX,DenseHomeDeck,-.66f),new(brickHome?1.55f:doorX,DenseHomeDeck,brickHome?-1.46f:petak?-1.36f:-1.58f),
            brickHome?new(1.48f,DenseHomeDeck,-2.78f):petak?new(1.54f,DenseHomeDeck,-2.19f):new(1.66f,DenseHomeDeck,-3.06f),
            tableSide,w,d,h,id,wing,kitchenRoute);
        if(infill){
            float walkX=narrow?.71f:doorX,tableZ=-d+.63f;
            home=home with {
                Lane=new(doorX,0,.67f-z),
                Aisle=new(walkX,DenseHomeDeck,-1.05f),
                Bedside=new(narrow?walkX:1.42f,DenseHomeDeck,narrow?bedZ+.34f:bedZ),
                TableSide=new(narrow?walkX:w-1.44f,DenseHomeDeck,narrow?tableZ+.67f:tableZ)
            };
        }
        denseHomeInteriors.Add(home);
        denseByOwner.Add(house,home);
        if(id==DenseHomePilotId)denseHomePilot=home;
    }

    // DI-21 main uses the original front aperture. Its large bamboo wing is
    // connected via the real side-wall opening; it is not a second building
    // counted by an imitation frontage. Local deck and wing deck are level.
    private DenseKitchenInterior BuildDenseKitchen(Node3D house,DenseKitchenSpec k,float mainZ,float portal,float portalHalf,float mainHead)
    {
        var kitchen=Group("BambooKitchen",new(k.X,0,k.Z),house);
        var floor=Group("BambooKitchenFloor",Vector3.Zero,kitchen);
        var walls=Group("BambooKitchenWalls",Vector3.Zero,kitchen);
        var roof=Group("BambooKitchenRoof",Vector3.Zero,kitchen);
        var fixtures=Group("BambooKitchenFurnishings",Vector3.Zero,kitchen);
        float w=k.W,d=k.D,h=k.Height,offset=k.Z-mainZ, center=portal-offset;
        float head=Min(mainHead,h-DenseHomeDeck-.042f);
        Solid(floor,new(w*.5f,DenseHomeDeck-.06f,-d*.5f),new(w,.12f,d));
        var deck=new Joinery();
        int lines=(int)Ceiling(w/.246f);
        for(int i=0;i<lines;i++)
            deck.Plank((i+.5f)*w/lines,DenseHomeDeck-.039f,-d/2,w/lines-.007f,.078f,d,
                i%4==0?"#8e7b62":"#a08a6b");
        Place(deck,"#b6a78c",floor,.51f,FinishKind.Wood);

        var siding=new Joinery();var posts=new Joinery();var skirtings=new Joinery();
        void Wall(float x0,float x1,float z0,float z1,float bottom,float top)
        {
            bool alongX=x1>x0;
            float length=alongX?x1-x0:z1-z0,hSpan=top-bottom;
            var c=new Vector3((x0+x1)*.5f,(bottom+top)*.5f,(z0+z1)*.5f);
            Solid(walls,c,new(alongX?length:.105f,hSpan,alongX?.105f:length));
            int n=(int)Ceiling(length/.092f);
            for(int i=0;i<n;i++){
                float distance=((i+.5f)/n-.5f)*length;
                var p=c+(alongX?Vector3.Right:Vector3.Back)*distance;
                string col=i%7==0?"#877355":i%3==1?"#ab9975":"#b3a17d";
                float th=.092f+.014f*(i%2);
                siding.Plank(p.X,p.Y,p.Z,alongX?length/n-.003f:th,hSpan,alongX?th:length/n-.003f,col);
            }
            if(bottom<DenseHomeDeck+.011f){
                skirtings.Plank(c.X,.112f,c.Z,alongX?length:.113f,.224f,alongX?.113f:length,"#887860");
                foreach(float y in new[]{.41f,1.13f,1.72f})
                    posts.Plank(c.X,y,c.Z,alongX?length:.119f,.054f,alongX?.119f:length,"#7f7259");
            }
        }
        Wall(.053f,w-.053f,-.053f,-.053f,DenseHomeDeck,h);
        Wall(.053f,w-.053f,-d+.053f,-d+.053f,DenseHomeDeck,h);
        Wall(w-.054f,w-.054f,-d+.053f,-.052f,DenseHomeDeck,h);
        Wall(.054f,.054f,-d+.053f,center-portalHalf,DenseHomeDeck,h);
        Wall(.054f,.054f,center+portalHalf,-.052f,DenseHomeDeck,h);
        Wall(.054f,.054f,center-portalHalf,center+portalHalf,DenseHomeDeck+head,h);
        // The front of the cooking wing reads as a louvred work window,
        // not as an apparently working second exterior door.
        float vent=w*.47f;
        posts.Plank(vent,1.41f,.012f,1.26f,.61f,.057f,"#45493e");
        foreach(float ventY in new[]{1.10f,1.75f})
            posts.Plank(vent,ventY,.038f,1.36f,.082f,.098f,"#796447");
        for(int j=0;j<6;j++)
            posts.Plank(vent,1.16f+j*.104f,.054f,1.17f,.066f,.059f,j%2==0?"#a99367":"#998760");
        Place(siding,"#bbab87",walls,.58f,FinishKind.Wood);
        Place(posts,"#ad9a7b",walls,.57f,FinishKind.Wood);
        Place(skirtings,"#9e8d74",kitchen,.47f,FinishKind.Wood);

        var sheets=new Joinery();var fascia=new Joinery();
        OrganicRoof(sheets,fascia,0,0,w,d,h,k.Seed,k.RoofKind);
        Place(sheets,"#b4aa99",roof,.51f,FinishKind.Zinc);
        Place(fascia,"#b2a48a",roof,.53f,FinishKind.Wood);

        var wood=new Joinery();var ceramic=new Joinery();var iron=new Joinery();
        float rear=-d+.31f,y=DenseHomeDeck;
        const float counterH=.84f,counterDepth=.48f;
        wood.Plank(w*.5f,y+.41f,rear,w-.41f,.79f,counterDepth,"#7b6950");
        for(int i=0;i<16;i++)
            wood.Plank(.23f+(w-.46f)*(i+.5f)/16,y+counterH-.024f,rear,
                (w-.47f)/16,.048f,counterDepth+.071f, i%5==0?"#aa9170":"#90795c");
        Solid(fixtures,new(w*.5f,y+counterH*.5f,rear),new(w-.40f,counterH,counterDepth+.069f));
        // Bak, kettle and the stove occupy one worktop, not the turn aisle.
        float basin=w*.35f;
        ceramic.Plank(basin,y+.86f,rear,.58f,.056f,.419f,"#75948c");
        foreach(float u in new[]{basin-.275f,basin+.275f})
            ceramic.Plank(u,y+.974f,rear,.064f,.222f,.434f,"#9aaba0");
        foreach(float u in new[]{rear-.194f,rear+.194f})
            ceramic.Plank(basin,y+.97f,u,.53f,.208f,.063f,"#a5af9f");
        iron.Beam(new(basin+.08f,y+.92f,rear-.197f),new(basin+.08f,y+1.17f,rear-.197f),.028f,"#77847b");
        iron.Beam(new(basin+.08f,y+1.17f,rear-.197f),new(basin+.08f,y+1.15f,rear-.052f),.021f,"#77847b");
        float stove=w*.69f;
        iron.Plank(stove,y+.909f,rear,.64f,.126f,.371f,"#66736c");
        foreach(float dx in new[]{-.173f,.165f})
            Spin(iron,new(stove+dx,y+.976f,rear),"#404641",(.117f,0),(.104f,.040f),(.075f,.044f),(.020f,.012f));
        Spin(iron,new(stove+.165f,y+1.006f,rear),"#6f786b",
            (.08f,0),(.123f,.05f),(.111f,.158f),(.091f,.18f),(.038f,.19f));
        iron.Beam(new(stove+.08f,y+1.117f,rear),new(stove+.012f,y+1.181f,rear),.034f,"#747563");
        foreach(float dx in new[]{-.175f,.167f})
            iron.Plank(stove+dx,y+.904f,rear+.203f,.043f,.038f,.031f,"#403f37");

        const float tx=2.43f,tz=-2.53f,tw=.68f,td=.55f,th=.74f;
        foreach(float xx in new[]{tx-.27f,tx+.27f})foreach(float zz in new[]{tz-.21f,tz+.21f})
            wood.Plank(xx,y+.34f,zz,.065f,.68f,.063f,"#775f48");
        for(int i=0;i<4;i++)
            wood.Plank(tx,y+th-.04f,tz+(i-1.5f)*.131f,tw,.078f,.128f,Pick(ScrapWood,k.Seed+i));
        Solid(fixtures,new(tx,y+th*.5f,tz),new(tw,th,td));
        Spin(ceramic,new(tx+.097f,y+th,tz+.065f),"#93a69a",
            (.090f,0),(.148f,.063f),(.151f,.073f),(.137f,.076f),(.068f,.022f),(.006f,.021f));
        Spin(ceramic,new(tx-.14f,y+th,tz-.075f),"#ab9171",
            (.042f,0),(.049f,.096f),(.047f,.101f),(.038f,.013f),(.003f,.013f));
        var lightAt=new Vector3(w*.57f,1.88f,-1.59f);
        iron.Beam(lightAt,lightAt+Vector3.Up*.17f,.013f,"#636153");
        Spin(iron,lightAt,"#a69e81",(.113f,0),(.103f,.05f),(.025f,.083f),(0,.083f));
        fixtures.AddChild(new OmniLight3D{Name="BambooKitchenLight",Position=lightAt-Vector3.Up*.06f,
            LightColor=new Color("#edddb5"),LightEnergy=.43f,OmniRange=3.5f,OmniAttenuation=1.33f});
        Place(wood,"#b2a78c",fixtures,.51f,FinishKind.Wood);
        Place(ceramic,"#acb29f",fixtures,.31f,FinishKind.Ceramic);
        Place(iron,"#a49e87",fixtures,.45f,FinishKind.Iron);
        return new(kitchen,walls,roof,floor,fixtures,new Aabb(new(k.X,-.10f,offset-d-.03f),new(w,h+.15f,d+.06f)));
    }

    private bool TrySlideDenseHomeDoor()
    {
        DenseHomeInterior? winner=null;
        Vector3 at=default;
        float best=float.MaxValue;
        var feet=walker.GlobalPosition;
        foreach(var home in denseHomeInteriors){
            var local=home.Plan.ToLocal(feet);
            float x=local.X-home.Closed.X,z=local.Z-home.Closed.Z;
            if(Abs(x)>.82f || Abs(local.Y-DenseHomeDeck)>.30f || Abs(z)>1.17f)continue;
            // Reject a reach through the frontage beside the opening,
            // and only rank doors whose actor-side range actually permits use.
            if(local.Z>0 && Abs(x)*(-home.Closed.Z)/z>DenseHomeOpening*.5f-.025f)continue;
            float score=local.DistanceSquaredTo(home.Closed);
            if(score>=best)continue;
            best=score;winner=home;at=local;
        }
        if(winner is not {} target)return false;
        const float radius=.265f;
        if(at.X>=target.Closed.X-DenseHomeOpening*.5f-radius &&
           at.X<=target.Open.X+DenseHomeOpening*.5f+radius &&
           Abs(at.Z-target.Closed.Z)<radius+.051f)return true;
        target.Door.Position=target.Door.Position==target.Open?target.Closed:target.Open;
        RefreshDenseHomeDoorCue(target);
        return true;
    }

    private static void RefreshDenseHomeDoorCue(DenseHomeInterior home)
    {
        home.DoorCue.Visible=!home.Walls.Visible && home.Door.Position==home.Closed;
    }

    private void DenseHomeCutaway(Node3D owner,Vector3 actor,bool overview,bool show)
    {
        if(!denseByOwner.TryGetValue(owner,out var home))return;
        var q=home.Plan.ToLocal(actor);
        bool inside=q.X>.04f && q.X<home.Width-.04f && q.Z<.04f &&
            q.Z> -home.Depth-.04f && q.Y>-.10f && q.Y<home.Height+.04f;
        if(home.Kitchen is {} wing)inside|=wing.Bounds.HasPoint(q);
        bool shell=overview || (!inside && show);
        home.Roof.Visible=shell;
        home.Walls.Visible=shell;
        if(home.Kitchen is {} kitchen){
            kitchen.Roof.Visible=shell;
            kitchen.Walls.Visible=shell;
        }
        foreach(var mesh in home.Door.GetChildren())
            if(mesh is MeshInstance3D visibleLeaf)visibleLeaf.Visible=shell;
        RefreshDenseHomeDoorCue(home);
    }
}
