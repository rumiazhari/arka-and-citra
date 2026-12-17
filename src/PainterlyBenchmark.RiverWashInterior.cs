using Godot;
using System.Collections.Generic;
using static System.MathF;
using static ArkaAndCitra.RiverCatalogue;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly List<(Lot lot,Vector3[] wash,Vector3[][] booths)> mckRoutes=new();

    // Shared MCK, not a household bathroom duplicated into a larger building.
    // The existing surveyed shell, footing, porch and sign are reused. The
    // rear remains closed. Field reference: Ellisa et al. (2023), Cikini
    // observations of curtained bathing, doors on WCs, washing and bak/gayung.
    private void RiverWashInterior(Lot l,Plot p,Node3D room)
    {
        var tiles=new Joinery();
        var fittings=new Joinery();
        var pipe=new Joinery();
        var cloth=new Joinery();
        var booths=new List<Vector3[]>();
        Vector3 Point(float x,float z)=>l.Point(x,0,z);

        // Paint and ceramic stay inside the original ground plane. No hidden
        // threshold lip or change to the original porch slope.
        void TileFloor(Joinery batch,float left,float right,float front,float back,bool wet,int seed){
            const float tile=.245f;
            int nx=(int)Ceiling((right-left)/tile),nz=(int)Ceiling((front-back)/tile);
            float dx=(right-left)/nx,dz=(front-back)/nz;
            string[] hues=wet?["#a9b9ac","#9dab9f","#bac4b6","#829a91"]:["#b6b4a3","#b4aa95","#a4a294","#c8c0a9"];
            for(int j=0;j<nz;j++)for(int k=0;k<nx;k++)
                batch.Plank(left+(k+.5f)*dx,.017f,back+(j+.5f)*dz,dx-.007f,.012f,dz-.007f,
                    hues[(seed+k/2+j*3+(k*j)%7)%hues.Length]);
        }
        void Drain(Joinery body,float x,float z,float y){
            body.Plank(x,y,z,.156f,.012f,.149f,"#58645b");
            foreach(float u in new[]{-.053f,-.027f,0,.026f,.052f})
                body.Plank(x+u,y+.007f,z,.009f,.002f,.112f,"#282f29");
        }
        void Dipper(Vector3 o,string color){
            Spin(fittings,o,color,(.063f,0),(.093f,.077f),(.096f,.086f),(.086f,.087f),(.059f,.010f),(.01f,.010f));
            fittings.Plank(o.X+.157f,o.Y+.071f,o.Z,.177f,.023f,.042f,color);
            fittings.Plank(o.X+.246f,o.Y+.068f,o.Z,.028f,.037f,.050f,color);
        }
        void Tap(Vector3 a,float length,bool alongX){
            var direction=alongX?Vector3.Right:Vector3.Back;
            var b=a+direction*length;
            pipe.Beam(a,b,.024f,"#8d9381",8);
            pipe.Beam(b,b-Vector3.Up*.084f,.021f,"#a3a390",8);
            pipe.Beam(a+direction*(.07f*System.MathF.Sign(length)),a+direction*(.07f*System.MathF.Sign(length))+Vector3.Up*.081f,.022f,"#737c6c",8);
            var c=a+direction*(.07f*System.MathF.Sign(length))+Vector3.Up*.087f;
            pipe.Beam(c-Vector3.Back*.038f,c+Vector3.Back*.038f,.013f,"#a6a28f",6);
        }
        TileFloor(tiles,.153f,3.43f,-.120f,-3.30f,false,3);
        TileFloor(tiles,3.43f,4.907f,-2.13f,-3.30f,false,3);
        TileFloor(tiles,3.43f,4.907f,-.120f,-2.13f,true,5);
        // Dry common approach/cuci bench against the west wall: a trough, not
        // a prop placed in the walking line. Bowl rim and dirty tile glazing
        // read as an area the community maintains.
        var basin=Group("BakCuciBersama",new(.158f,0,-2.174f),room);
        var glaze=new Joinery();
        glaze.Plank(.276f,.323f,.69f,.545f,.646f,1.38f,"#759389");
        glaze.Plank(.278f,.703f,.69f,.42f,.026f,1.254f,"#596f63");
        foreach(float z in new[]{.039f,1.341f})
            glaze.Plank(.276f,.76f,z,.545f,.26f,.077f,"#c0c8b7");
        foreach(float x in new[]{.039f,.514f})
            glaze.Plank(x,.76f,.69f,.077f,.26f,1.38f,"#d4d2bc");
        for(int j=0;j<7;j++)
            glaze.Plank(.550f,.445f,.107f+j*.194f,.012f,.684f,.187f,j%3==1?"#899f89":"#a3ad96");
        Solid(basin,new(.276f,.445f,.69f),new(.554f,.89f,1.38f));
        Place(glaze,"#d4d1ba",basin,.28f,FinishKind.Ceramic);
        Tap(new(.171f,1.044f,-1.91f),.337f,true);
        Tap(new(.171f,1.044f,-1.14f),.337f,true);
        Drain(tiles,.454f,-1.50f,.727f);
        Dipper(new(.306f,.898f,-.87f),"#a34f43");
        fittings.Plank(.217f,.900f,-2.10f,.102f,.028f,.064f,"#d9c8a7");
        pipe.Beam(new(.18f,.77f,-.78f),new(.18f,.09f,-.78f),.033f,"#8b9182",8);

        // Separate wash/bath space with an offset privacy return. A bather
        // enters from the hall end, around the screen, rather than through a
        // curtain collider; the screen occludes the view from the frontage.
        var screen=Group("SekatMandi",new(3.36f,0,-1.91f),room);
        var screenBatch=new Joinery();
        screenBatch.Plank(.045f,1.05f,.902f,.09f,2.10f,1.804f,"#94a89a");
        Solid(screen,new(.045f,1.05f,.902f),new(.09f,2.10f,1.804f));
        for(int j=0;j<6;j++)for(int k=0;k<8;k++)
            screenBatch.Plank(.096f,.103f+j*.195f,.109f+k*.222f,.014f,.189f,.213f,
                j==5?"#688282":(j+k)%3==0?"#a3b7a4":"#c5c9b6");
        Place(screenBatch,"#c5c8b3",screen,.37f,FinishKind.Limewash);
        dividers.Add((screen,new Aabb(new(0,0,0),new(.11f,2.11f,1.81f))));
        var lowWall=new Joinery();
        lowWall.Plank(3.405f,.063f,-1.008f,.117f,.126f,1.804f,"#7c9183");
        Place(lowWall,"#bab6a0",room,.38f,FinishKind.Ceramic);
        // Narrow infill between the doorless bath and the frontage window:
        // maintain sight obstruction but don't cover its wall-side ventilation.
        var endScreen=Group("LayarKain",new(3.46f,0,-.22f),room);
        for(int j=0;j<11;j++){
            float a=j/11f,b=(j+1)/11f;
            Vector3 Hem(float t,float h)=>new(t*1.40f,h+.033f*Cos(t*16),.017f*Sin(t*28));
            var c=new Color(j%3==1?"#8e8273":"#657d78");
            var aTop=Hem(a,2.08f);var bTop=Hem(b,2.08f);
            var aEnd=Hem(a,.74f);var bEnd=Hem(b,.74f);
            cloth.Shape.FlatQuad(aTop,bTop,bEnd,aEnd,c);
            var gap=Vector3.Back*.002f;
            cloth.Shape.FlatQuad(aEnd+gap,bEnd+gap,bTop+gap,aTop+gap,c.Darkened(.07f));
        }
        var rod=new Joinery();
        rod.Beam(new(-.017f,2.101f,0),new(1.43f,2.101f,0),.019f,"#6d7468",6);
        Place(rod,"#a2a090",endScreen,.40f,FinishKind.Iron);
        Place(cloth,"#a0a59a",endScreen,.47f,FinishKind.Fabric);
        dividers.Add((endScreen,new Aabb(new(0,.72f,-.03f),new(1.44f,1.42f,.07f))));
        var bath=Group("BakMandi",new(4.24f,0,-.982f),room);
        var bak=new Joinery();
        bak.Plank(.322f,.270f,.412f,.644f,.54f,.824f,"#70958d");
        bak.Plank(.322f,.594f,.412f,.505f,.017f,.682f,"#3b5d54");
        foreach(float x in new[]{.036f,.608f})bak.Plank(x,.674f,.412f,.072f,.264f,.824f,"#83a29a");
        foreach(float z in new[]{.04f,.784f})bak.Plank(.322f,.674f,z,.644f,.264f,.08f,"#a2b7ac");
        Solid(bath,new(.322f,.403f,.412f),new(.644f,.806f,.824f));
        Place(bak,"#cad0bf",bath,.32f,FinishKind.Ceramic);
        Tap(new(4.892f,1.034f,-.59f),-.29f,true);
        Dipper(new(4.33f,.808f,-.923f),"#b18442");
        Drain(tiles,4.67f,-1.58f,.027f);
        // A wall-mounted maintenance board is visible at the actual entrance,
        // not dumped as more ground clutter (Cikini case 13).
        var notice=Group("PapanPerawatan",new(3.318f,1.555f,-.91f),room);
        notice.RotateY(-PI*.5f);
        Box(new(0,.052f,0),new(.72f,.34f,.038f),"#9b8c70",notice);
        Sign(notice,"JADWAL BERSIH",new(0,.103f,.024f),.073f);
        Sign(notice,"PAGI / SORE",new(0,-.029f,.024f),.067f);
        Box(new(.347f,-.275f,.05f),new(.23f,.182f,.118f),"#6c795f",notice);

        void WC(string name,float x,float width,int seed){
            const float rear=-5.55f,depth=2.19f,gap=.90f,jamb=.18f,head=2.13f,height=2.75f;
            var bay=Group(name,new(x,0,rear),room);
            var privacy=Group("Privacy",Vector3.Zero,bay);
            var wall=new Joinery();
            var low=new Joinery();
            void Panel(float px,float py,float pz,float w,float h,float d){
                wall.Plank(px,py,pz,w,h,d,"#b2bcac");
                Solid(privacy,new(px,py,pz),new(w,h,d));
            }
            float edge=jamb+gap;
            Panel(.045f,height*.5f,depth*.5f,.09f,height,depth);
            Panel(width-.045f,height*.5f,depth*.5f,.09f,height,depth);
            Panel(jamb*.5f,height*.5f,depth,jamb,height,.10f);
            Panel((edge+width)*.5f,height*.5f,depth,width-edge,height,.10f);
            Panel(jamb+gap*.5f,head+.09f,depth,gap,.18f,.10f);
            Panel(jamb+gap*.5f,height-.045f,depth,gap,.09f,.10f);
            for(int j=0;j<5;j++)wall.Plank(jamb+gap*.5f,2.347f+.066f*j,depth+.027f,gap,.043f,.081f,"#617770");
            for(int k=0;k<9;k++)for(int j=0;j<5;j++){
                float tileRun=.104f+k*.221f;
                string color=j==4?"#719188":(seed+j+k)%3==0?"#9eafa1":"#c2c9b7";
                wall.Plank(.095f,.103f+j*.193f,tileRun,.012f,.189f,.216f,color);
                wall.Plank(width-.095f,.103f+j*.193f,tileRun,.012f,.189f,.216f,color);
                wall.Plank(.174f+k*.221f,.103f+j*.193f,.026f,.213f,.189f,.022f,color);
            }
            foreach(float a in new[]{.044f,width-.044f})
                low.Plank(a,.06f,depth*.5f,.105f,.12f,depth,"#7c9183");
            low.Plank(jamb*.5f,.06f,depth,jamb,.12f,.113f,"#7c9183");
            low.Plank((edge+width)*.5f,.06f,depth,width-edge,.12f,.113f,"#7c9183");
            Place(wall,"#c3c7b1",privacy,.36f,FinishKind.Limewash);
            Place(low,"#a1a395",bay,.39f,FinishKind.Ceramic);

            var shut=new Vector3(jamb+gap*.5f,0,depth+.102f);
            var parked=shut+Vector3.Right*(gap+.044f);
            var leaf=Group("PintuGeser",parked,privacy);
            var timber=new Joinery();
            string colorDoor=seed==0?"#59776c":"#697b72";
            for(int j=0;j<8;j++)
                timber.Plank(-gap*.5f+(j+.5f)*gap/8,1.074f,0,gap/8-.004f,2.078f,.048f,colorDoor);
            foreach(float y in new[]{.16f,1.12f,1.95f})timber.Plank(0,y,.028f,gap,.064f,.027f,"#829086");
            foreach(float z in new[]{-.041f,.049f})
                timber.Beam(new(-.329f,.843f,z),new(-.329f,1.041f,z),.017f,"#575a4f",6);
            Solid(leaf,new(0,1.074f,0),new(gap,2.078f,.05f));
            Place(timber,"#aaad9a",leaf,.53f,FinishKind.Wood);
            var rail=new Joinery();
            rail.Plank(jamb+gap,2.168f,depth+.112f,gap*2+.14f,.047f,.059f,"#73786b");
            Place(rail,"#a4a58c",privacy,.47f,FinishKind.Iron);
            var baseDoor=Box(shut+Vector3.Up*.072f,new(gap,.091f,.051f),colorDoor,bay);
            baseDoor.Visible=false;
            bays.Add(new(bay,privacy,leaf,shut,parked,true,width,depth,l,baseDoor));

            var porcelain=new Joinery();
            TileFloor(porcelain,.104f,width-.104f,depth-.058f,.057f,true,seed);
            Drain(porcelain,1.14f,1.37f,.028f);
            Place(porcelain,"#cdd1bc",bay,.26f,FinishKind.Ceramic);
            SquatPan(Group("KlosetJongkok",new(.336f,0,.238f),bay));
            var bucket=new Vector3(x+1.68f,.028f,rear+.498f);
            Spin(fittings,bucket,seed==0?"#708b7a":"#627f87",(.135f,0),(.203f,.33f),(.213f,.349f),(.195f,.352f),(.13f,.043f),(.01f,.042f));
            Dipper(bucket+new Vector3(.038f,.336f,0),seed==0?"#a2654e":"#a9834d");
            Tap(new(x+1.68f,.753f,rear+.168f),.252f,false);
            float u=x+shut.X;
            booths.Add([Point(1.78f,-2.46f),Point(u,-2.59f),Point(u,-3.73f),Point(u,-4.20f)]);
        }
        WC("WCBarat",.16f,2.30f,0);
        WC("WCTimur",2.56f,2.32f,1);
        Place(tiles,"#c2c3af",room,.26f,FinishKind.Ceramic);
        Place(fittings,"#b8b6a1",room,.30f,FinishKind.Paint);
        Place(pipe,"#a6a896",room,.49f,FinishKind.Iron);
        room.AddChild(new OmniLight3D
        {
            Name="MckLamp",Position=new(2.23f,2.64f,-2.12f),
            LightColor=new Color("#f3e5b9"),LightEnergy=.93f,OmniRange=5.1f,OmniAttenuation=1.42f
        });
        mckRoutes.Add((l,
            [Point(p.Entry,.52f),Point(p.Entry,-.66f),Point(1.24f,-1.52f),
             Point(1.78f,-2.46f),Point(3.83f,-2.46f),Point(3.83f,-1.32f)],
            booths.ToArray()));
    }
}
