using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private sealed record Approach(Lot Lot,string Use,Vector3 Point);
    private readonly List<Approach> approaches=new();
    private void Access(Lot lot,string use,Node3D parent,float x,float z)
        => approaches.Add(new(lot,use,parent.ToGlobal(new(x,0,z))));

    // Counter axes run along the wall (+X), with working space in front (+Z).
    // Leave a turning square in front of the WC before starting a side run.
    private void ServiceRun(FloorPlan plan,Node3D room)
    {
        var lot=plan.Lot;
        var bath=plan.Bath!;
        if(lot.Id=="Kulsum"){
            // The opening house has its own pantry, cooker and crockery.
            Access(lot,"Bak cuci",room,1.7f,-6.34f);
            Access(lot,"Kompor",room,3.56f,-6.34f);
            return;
        }
        var run=Group("Dapur",plan.Single?new(.15f,0,-1.12f):new(.26f,0,plan.Rear),room);
        float width=bath.Left-.38f;
        if(plan.Single){
            run.RotateY(Mathf.Pi/2);
            width=-plan.Rear-bath.Depth-1.26f-1.12f;
            if(plan.Bedroom!.Left>bath.Left+bath.Width+.9f){
                float mid=(bath.Left+bath.Width+plan.Bedroom.Left)/2;
                WashTrough(lot,room,new(mid,0,plan.Rear));
            }
        }else if(width>=3.12f && !lot.Terrace){
            width-=.94f;
            WashTrough(lot,room,new(.26f+width+.49f,0,plan.Rear));
        }
        width=Min(width,3.34f);
        var masonry=new Joinery();var timber=new Joinery();var metal=new Joinery();
        bool simple=plan.Finish==FitOut.Simple;
        // Cast counter with an inset sink and a tiled upstand.
        const float top=.86f;
        masonry.Plank(.08f,.815f,.32f,.16f,.09f,.64f);
        masonry.Plank((width+.72f)/2,.815f,.32f,width-.72f,.09f,.64f);
        Basin(masonry,metal,.44f,top);
        masonry.Plank(width/2,1.16f,.008f,width,.6f,.016f,"#aaa289");
        int tiles=(int)(width/.19f);
        for(int i=0;i<tiles;i++)for(int j=0;j<3;j++)
            masonry.Plank((i+.5f)*width/tiles,.96f+j*.2f,.017f,width/tiles-.005f,.195f,.032f,
                j==2 && (i+lot.Style)%3==0?"#598782":"#eee7cf");
        foreach(float x in new[]{.044f,.763f,width-.044f})
            masonry.Plank(x,.39f,.29f,.088f,.78f,.58f);
        timber.Plank(width/2,.13f,.31f,width-.09f,.06f,.52f);
        if(simple){
            metal.Beam(new(.44f,.16f,.34f),new(.44f,.72f,.34f),.04f);
            for(int i=0;i<3;i++)metal.Beam(new(1.12f,.17f+i*.054f,.35f),new(1.12f,.22f+i*.054f,.35f),.22f,"#cac4b7",14);
        }else{
            int count=(int)Ceiling(width/.55f);
            for(int i=0;i<count;i++){
                float x=(i+.5f)*width/count;
                timber.Plank(x,.455f,.59f,width/count-.012f,.635f,.045f);
                metal.Plank(x,.71f,.628f,.135f,.025f,.032f);
                if(plan.Finish==FitOut.BuiltIn)timber.Plank(x,1.983f,.169f,width/count-.008f,.58f,.33f,"#b3c6af");
            }
        }
        if(plan.Finish!=FitOut.BuiltIn){
            timber.Plank(width/2,1.66f,.14f,width,.042f,.28f);
            foreach(float x in new[]{.13f,width-.13f})metal.Beam(new(x,1.44f,0),new(x,1.64f,.24f),.013f);
            for(int i=0;i<5;i++)masonry.Plank(.18f+i*.12f,1.754f,.14f,.104f,.142f,.14f,i%2==0?"#78a3a1":"#e1ad74");
        }
        if(plan.Finish==FitOut.BuiltIn || plan.Single && simple)
            ShelfLamp(run,new(width/2,plan.Finish==FitOut.BuiltIn?1.665f:1.611f,.21f));
        int hobs=simple || width<1.94f?1:2;
        float hob=width-.39f;
        metal.Plank(hob-(hobs-1)*.208f,.919f,.34f,hobs*.427f,.114f,.42f,"#83948e");
        for(int i=0;i<hobs;i++){
            float x=hob-i*.416f;
            metal.Beam(new(x,.97f,.34f),new(x,1.008f,.34f),.136f,"#352f2b",14);
            metal.Beam(new(x,.919f,.55f),new(x,.919f,.58f),.035f);
            foreach(int side in new[]{-1,1})metal.Plank(x+side*.117f,1.017f,.34f,.018f,.041f,.31f);
        }
        Cookware(plan,run,width,hob);
        Solid(run,new(width/2,.43f,.32f),new(width,.86f,.64f));
        Place(masonry,"#e0d7bb",run,.26f,FinishKind.Ceramic);
        Place(timber,simple?"#976241":"#976f54",run,kind:FinishKind.Wood);
        Place(metal,"#545b56",run,kind:FinishKind.Iron);
        Access(lot,"Bak cuci",run,.52f,1.12f);
        Access(lot,"Kompor",run,hob-.11f,1.12f);
    }

    // A short work light under the shelf. The cone ends at the toe kick.
    private void ShelfLamp(Node3D parent,Vector3 mount,bool sideWall=false)
    {
        var lamp=Group("LampuKerja",mount,parent);
        if(sideWall)lamp.RotateY(-Mathf.Pi/2);
        Box(Vector3.Zero,new(.57f,.052f,.078f),"#494943",lamp);
        lamp.AddChild(new MeshInstance3D{
            Mesh=new BoxMesh{Size=new(.51f,.016f,.058f)},Position=new(0,-.031f,0),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride=new StandardMaterial3D{EmissionEnabled=true,Emission=new Color("#ffeac3")}
        });
        lamp.AddChild(new SpotLight3D{
            Position=new(0,-.064f,.044f),Rotation=new(sideWall?-1.93f:-1.54f,0,0),
            LightColor=new Color("#ffedcf"),LightEnergy=sideWall?1.25f:.44f,SpotRange=1.77f,
            SpotAngle=sideWall?73:82,SpotAttenuation=1.23f,ShadowEnabled=true,LightVolumetricFogEnergy=0
        });
    }

    private static void Basin(Joinery rim,Joinery metal,float x,float height)
    {
        foreach(float z in new[]{.066f,.595f})rim.Plank(x,height-.045f,z,.56f,.09f,z<.1f?.132f:.09f);
        foreach(float side in new[]{-1,1})rim.Plank(x+side*.26f,height-.09f,.341f,.04f,.18f,.42f);
        foreach(float z in new[]{.123f,.56f})metal.Plank(x,height-.13f,z,.48f,.09f,.02f);
        metal.Plank(x,height-.177f,.34f,.5f,.025f,.45f,"#7c9f9c");
        metal.Beam(new(x,height-.169f,.34f),new(x,height-.16f,.34f),.043f);
        metal.Beam(new(x,height,.08f),new(x,height+.32f,.08f),.021f);
        metal.Beam(new(x,height+.32f,.08f),new(x,height+.32f,.34f),.02f);
        metal.Beam(new(x,height+.32f,.34f),new(x,height+.255f,.34f),.019f);
        metal.Plank(x,height+.18f,.109f,.134f,.024f,.032f,"#c97149");
    }

    private void WashTrough(Lot lot,Node3D room,Vector3 point,bool terrace=false)
    {
        var wash=Group("TempatCuci",point,room);
        if(terrace)wash.RotateY(-Mathf.Pi/2);
        var concrete=new Joinery();var pipes=new Joinery();
        foreach(float side in new[]{-1,1})concrete.Plank(side*.336f,.29f,.32f,.112f,.58f,.64f);
        concrete.Plank(0,.586f,.038f,.79f,1.15f,.072f,"#86aca5");
        WashKit(lot,wash);
        Basin(concrete,pipes,0,.58f);
        for(int i=0;i<9;i++)concrete.Plank(.341f,.591f,.14f+i*.053f,.093f,.021f,.024f);
        concrete.Plank(0,.35f,.32f,.56f,.104f,.62f);
        pipes.Beam(new(0,.025f,.34f),new(0,.32f,.34f),.04f);
        Solid(wash,new(0,.29f,.32f),new(.79f,.58f,.64f));
        Place(concrete,"#bbbda9",wash,kind:FinishKind.Concrete);
        Place(pipes,"#565e5e",wash,kind:FinishKind.Iron);
        Access(lot,"Cuci",wash,0,1.1f);
    }
}
