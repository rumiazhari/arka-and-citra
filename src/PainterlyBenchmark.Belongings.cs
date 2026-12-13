using Godot;
using System.Collections.Generic;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Rectangles are in metres from the rear left corner of each enclosed bay.
    // Reserve the door throat before placing floor-supported objects.
    private int placedKits;
    private void DressBay(RoomBay bay)
    {
        var floor=bay.Floor;
        var used=new List<Rect2>{new(.07f,bay.Depth-.64f,1.07f,.64f)};
        Node3D? Fit(string label,Rect2 area){
            if(!new Rect2(.09f,0,bay.Width-.18f,bay.Depth).Encloses(area) ||
               used.Exists(r=>r.Intersects(area)))return null;
            used.Add(area);
            placedKits++;
            return Group(label,new(area.Position.X,0,area.Position.Y),floor);
        }
        var seed=bay.Owner.Style;
        var dye=(seed%3) switch {0=>"#397878",1=>"#cc8743",_=>"#875554"};
        if(!bay.Wet){
            // Existing family bed occupies the right side. Hang the rack above its head.
            var rack=new Joinery();
            rack.Plank(1.38f,1.32f,.145f,1.53f,.06f,.29f);
            foreach(float x in new[]{.76f,2f})rack.Beam(new(x,1.04f,.02f),new(x,1.29f,.24f),.021f);
            if(seed%3!=2){
                for(int i=0;i<3;i++)rack.Plank(.95f,1.395f+.085f*i,.15f,.47f,.082f,.25f,
                    i==1?"#a66144":"#719588");
                Radio(floor,new(1.64f,1.35f,.15f));
            }else{
                for(int j=0;j<5;j++)rack.Plank(.75f+j*.083f,1.49f,.14f,.078f,.28f,.16f,j%2==0?"#ba4532":"#708276");
                Sign(floor,"CATATAN RT",new(1.67f,1.65f,.04f),.073f);
            }
            Place(rack,"#c9b48a",floor,kind:FinishKind.Wood);
            return;
        }
        var porcelain=new Joinery();
        for(int x=0;x<9;x++)for(int z=0;z<8;z++)
            porcelain.Plank(.09f+(x+.5f)*.194f,.025f,(z+.5f)*bay.Depth/8,.19f,.024f,bay.Depth/8-.004f,
                (x+z+seed)%7==0?"#719d90":"#bdd2c4");
        var bath=Fit("BakMandi",new(1.13f,.06f,.65f,.71f));
        if(bath!=null){
            foreach(float x in new[]{.036f,.614f})Box(new(x,.38f,.355f),new(.072f,.76f,.71f),"#689b91",bath);
            foreach(float z in new[]{.035f,.675f})Box(new(.325f,.38f,z),new(.51f,.76f,.07f),"#98bca2",bath);
            Box(new(.325f,seed%2==0?.61f:.29f,.355f),new(.50f,.016f,.56f),"#335955",bath);
            Solid(bath,new(.325f,.38f,.355f),new(.65f,.76f,.71f));
            Cylinder(new(.35f,.82f,.66f),.087f,.12f,dye,bath,.108f);
            Box(new(.53f,.865f,.66f),new(.22f,.027f,.044f),dye,bath);
            porcelain.Beam(new(1.53f,1.1f,0),new(1.53f,1.1f,.26f),.023f);
            porcelain.Beam(new(1.53f,1.1f,.26f),new(1.53f,1.02f,.26f),.023f);
        }
        var pan=Fit("Kloset",new(.22f,.12f,.59f,.71f));
        if(pan!=null){
            Box(new(.295f,.079f,.355f),new(.59f,.086f,.71f),"#dbd7c2",pan);
            Ball(new(.295f,.125f,.35f),new(.119f,.014f,.257f),"#555d52",pan);
            foreach(float x in new[]{.08f,.51f})for(int j=0;j<8;j++)
                Box(new(x,.132f,.2f+j*.044f),new(.119f,.018f,.021f),"#bebba2",pan);
        }
        for(int i=0;i<6;i++)porcelain.Plank(1.37f+.023f*i,.041f,1.16f,.014f,.006f,.14f,"#31434a");
        Place(porcelain,"#ede3cb",floor,kind:FinishKind.Ceramic);
    }

    private void Radio(Node3D parent,Vector3 point){
        var box=Group("Radio",point,parent);
        Box(new(0,.103f,0),new(.34f,.206f,.14f),"#443e36",box);
        Box(new(.079f,.158f,.072f),new(.134f,.046f,.01f),"#bfa46d",box);
        for(int j=0;j<8;j++)Box(new(-.14f+j*.019f,.1f,.074f),new(.009f,.14f,.012f),"#191f1e",box);
        foreach(float x in new[]{.054f,.119f})Cylinder(new(x,.066f,.082f),.024f,.027f,"#aa9c76",box).RotateX(Mathf.Pi/2);
        Cylinder(new(-.124f,.39f,0),.004f,.38f,"#a1a390",box);
    }

    private void CounterKit(Lot lot,Node3D room){
        var shop=Group("Kas",new(lot.W-1.45f,.94f,-2.02f),room);
        if(lot.Id is "Kios" or "Warung"){
            Box(new(0,.17f,.34f),new(1.28f,.34f,.035f),"#344940",shop);
            Sign(shop,lot.Id=="Kios"?"ISI ULANG  •  1 GALON":"BERAS  ½ kg  •  TUKAR",new(0,.175f,.365f),.085f);
            for(int i=0;i<3;i++)Cylinder(new(-.89f,.024f+i*.048f,.22f),.097f,.047f,"#b99258",shop);
        }else{
            Radio(shop,new(-.66f,0,.09f));
            for(int i=0;i<4;i++){
                var wheel=new MeshInstance3D{Mesh=new TorusMesh{InnerRadius=.265f,OuterRadius=.405f},
                    MaterialOverride=Mat("#343433",.73f),Position=new(.38f,.038f+i*.075f,0)};
                shop.AddChild(wheel);
            }
        }
    }
}
