using Godot;
using System.Collections.Generic;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Rectangles are in metres from the rear left corner of each enclosed bay.
    // Reserve the door throat before placing floor-supported objects.
    private int placedKits;
    private void Pantry(Node3D home)
    {
        // Counter top at 1.001 m. Keep the tap, wash bowl and both burners free.
        var cook=Group("PenanakNasi",new(2.22f,1.002f,-7.21f),home);
        Cylinder(new(0,.127f,0),.14f,.254f,"#e1ceaa",cook,.162f);
        Cylinder(new(0,.264f,0),.166f,.023f,"#47453b",cook);
        Cylinder(new(0,.282f,0),.156f,.016f,"#ba6f49",cook,.108f);
        Box(new(0,.306f,0),new(.106f,.034f,.041f),"#493c34",cook);
        Box(new(0,.107f,.154f),new(.089f,.082f,.022f),"#8f5642",cook);
        var spice=new Joinery();
        for(int j=0;j<4;j++){
            float x=2.53f+j*.136f;
            float h=1.14f+(j%2)*.057f;
            spice.Beam(new(x,1.002f,-7.53f),new(x,h,-7.53f),.055f,
                j==2?"#b65430":"#d8ad67",12);
            spice.Beam(new(x,h,-7.53f),new(x,h+.025f,-7.53f),.057f,"#486b63",12);
        }
        spice.Beam(new(3.94f,1.17f,-7.3f),new(4.29f,1.23f,-7.35f),.023f,"#62412e");
        Place(spice,"#eeddb8",home);
        Cylinder(new(3.83f,1.14f,-7.27f),.092f,.102f,"#383b39",home,.209f);
        Cylinder(new(3.83f,1.194f,-7.27f),.19f,.006f,"#252825",home);
        Sign(home,"GILIRAN AIR\nPAGI   06.00\nSORE  16.00",new(2.61f,1.58f,-7.66f),.067f);
    }

    private void WaterStand(Node3D room,float x,float z)
    {
        var n=Group("Galon",new(x,0,z),room);
        Box(new(0,.4f,0),new(.34f,.8f,.36f),"#b8bcab",n);
        Solid(n,new(0,.4f,0),new(.34f,.8f,.36f));
        Box(new(0,.55f,.185f),new(.26f,.28f,.016f),"#43585a",n);
        Box(new(0,.42f,.23f),new(.26f,.023f,.116f),"#919987",n);
        Cylinder(new(0,.88f,0),.05f,.16f,"#517e97",n,.143f);
        Cylinder(new(0,1.11f,0),.143f,.3f,"#56849c",n);
        foreach(float y in new[]{.98f,1.07f,1.21f,1.26f})
            Cylinder(new(0,y,0),.148f,.018f,"#679aad",n);
        Box(new(0,.657f,.216f),new(.052f,.054f,.087f),"#8fa7a8",n);
    }

    // Short-range emergency strip wired to a salvaged battery above splash height.
    private void StripLight(Node3D room,float x)
    {
        var unit=Group("LampuDarurat",new(x,2.16f,.021f),room);
        var casework=new Joinery();
        casework.Plank(0,0,.036f,.44f,.112f,.072f);
        casework.Plank(.32f,.16f,.042f,.116f,.21f,.084f);
        casework.Beam(new(.32f,.055f,.04f),new(.32f,0,.04f),.006f);
        casework.Beam(new(.32f,0,.04f),new(.22f,0,.04f),.006f);
        Place(casework,"#504c41",unit,kind:FinishKind.Iron);
        unit.AddChild(new MeshInstance3D{
            Mesh=new BoxMesh{Size=new(.364f,.062f,.027f)},Position=new(0,0,.083f),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride=new StandardMaterial3D{EmissionEnabled=true,Emission=new Color("#ffedcb"),EmissionEnergyMultiplier=2.2f}
        });
        unit.AddChild(new OmniLight3D{Position=new(0,0,.21f),LightColor=new Color("#ffedcb"),
            LightEnergy=1.43f,OmniRange=3.3f,OmniAttenuation=1.21f,ShadowEnabled=true,
            LightVolumetricFogEnergy=.04f,ShadowNormalBias=.6f});
    }

    // The common ground slab also carries the lane. Form a raised sill above
    // it, with a 36 mm drop into the wet tray. Pitch both walking faces.
    private void WetFinish(RoomBay bay)
    {
        float depth=bay.Depth;
        var tile=new Joinery();
        float end=depth-.22f;
        for(int x=0;x<9;x++)for(int z=0;z<9;z++)
            tile.Plank(.10f+(x+.5f)*1.74f/9,.016f,(z+.5f)*end/9,.19f,.016f,end/9-.004f,
                (x+z+bay.Owner.Style)%7==0?"#719d90":"#bdd2c4");
        Solid(bay.Floor,new(.97f,-.006f,end/2),new(1.74f,.06f,end));

        void Slope(float start,float h0,float finish,float h1){
            var ramp=Group("Ambang",new(.59f,(h0+h1)/2,(start+finish)/2),bay.Floor);
            ramp.RotateX(Mathf.Atan2(h0-h1,finish-start));
            float length=new Vector2(finish-start,h1-h0).Length();
            var sill=new Joinery();
            sill.Plank(0,-.034f,0,.86f,.068f,length);
            Solid(ramp,new(0,-.034f,0),new(.86f,.068f,length));
            Place(sill,"#708f87",ramp,kind:FinishKind.Ceramic);
        }
        Slope(end,.024f,depth,.06f);
        Slope(depth,.06f,depth+.30f,0);
        tile.Plank(1.43f,.016f,depth-.13f,.82f,.016f,.18f);
        tile.Plank(.13f,.016f,depth-.13f,.06f,.016f,.18f);
        Place(tile,"#e7e2ce",bay.Floor,.21f,FinishKind.Ceramic);
        var lining=new Joinery();
        for(int j=0;j<6;j++){
            string tint=j==5?"#4d8178":j%2==0?"#b4cdb5":"#d8deca";
            for(int i=0;i<9;i++){
                lining.Plank(.1f+(i+.5f)*1.74f/9,.12f+j*.2f,.011f,.19f,.196f,.022f,tint);
                foreach(float x in new[]{.11f,1.83f})
                    lining.Plank(x,.12f+j*.2f,(i+.5f)*(depth-.05f)/9,.02f,.196f,(depth-.05f)/9-.004f,tint);
            }
        }
        // The wall lining follows its partition through the cutaway.
        Place(lining,"#e7e2ce",bay.Screen,.21f,FinishKind.Ceramic);
    }

    private void SquatPan(Node3D pan)
    {
        var clay=new Joinery();
        // Ribbed footrests flank a tapered ceramic bowl. A raised hood faces
        // the rear wall. The trap is inset below the rim, above the floor.
        foreach(float x in new[]{.082f,.508f}){
            clay.Plank(x,.066f,.355f,.164f,.084f,.68f);
            for(int i=0;i<10;i++)clay.Plank(x,.116f,.182f+i*.041f,.13f,.016f,.019f,"#c5baa2");
        }
        for(int i=0;i<24;i++){
            Vector3 Ring(int j,float rx,float rz,float height,float hood=0){
                float a=j*Mathf.Tau/24;
                return new(.295f+rx*Mathf.Cos(a),height+hood*Mathf.Max(0,-Mathf.Sin(a)*3-2),.355f+rz*Mathf.Sin(a));
            }
            var outer=Ring(i,.187f,.344f,.106f,.096f);
            var lip=Ring(i,.131f,.274f,.119f,.085f);
            var trap=Ring(i,.068f,.114f,.045f);
            var outerNext=Ring(i+1,.187f,.344f,.106f,.096f);
            var lipNext=Ring(i+1,.131f,.274f,.119f,.085f);
            var trapNext=Ring(i+1,.068f,.114f,.045f);
            clay.Shape.Quad(outer,outerNext,lipNext,lip,Colors.White);
            clay.Shape.Quad(lip,lipNext,trapNext,trap,new Color("#89978d"));
            clay.Shape.Quad(Ring(i,.187f,.344f,.024f),Ring(i+1,.187f,.344f,.024f),outerNext,outer,new Color("#c4c4aa"));
            clay.Shape.Tri(new(.295f,.044f,.355f),trap,trapNext,new Color("#394749"));
        }
        Place(clay,"#ede5cf",pan,.13f,FinishKind.Ceramic);
        Solid(pan,new(.295f,.063f,.355f),new(.59f,.09f,.71f));
    }

    private void DressBay(RoomBay bay,bool bunks)
    {
        var floor=bay.Floor;
        if(bay.Owner.Id=="Kulsum" || (bay.Wet && bay.Owner.Id=="Serambi") || bunks)
            StripLight(floor,bay.Width*.52f);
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
            if(bunks)return; // Keep the upper mattress clear of the headwall shelf.
            var rack=new Joinery();
            var headwall=Group("Ambalan",new(bay.Width-2.39f,0,0),floor);
            rack.Plank(1.38f,1.32f,.145f,1.53f,.06f,.29f);
            foreach(float x in new[]{.76f,2f})rack.Beam(new(x,1.04f,.02f),new(x,1.29f,.24f),.021f);
            if(seed%3!=2){
                for(int i=0;i<3;i++)rack.Plank(.95f,1.395f+.085f*i,.15f,.47f,.082f,.25f,
                    i==1?"#a66144":"#719588");
                Radio(headwall,new(1.64f,1.35f,.15f));
            }else{
                for(int j=0;j<5;j++)rack.Plank(.75f+j*.083f,1.49f,.14f,.078f,.28f,.16f,j%2==0?"#ba4532":"#708276");
                Sign(headwall,"CATATAN RT",new(1.67f,1.65f,.04f),.073f);
            }
            Place(rack,"#c9b48a",headwall,kind:FinishKind.Wood);
            return;
        }
        var porcelain=new Joinery();
        WetFinish(bay);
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
        if(pan!=null)SquatPan(pan);
        porcelain.Plank(1.44f,.027f,1.16f,.167f,.006f,.16f,"#a2b5a4");
        for(int i=0;i<6;i++)porcelain.Plank(1.38f+.023f*i,.032f,1.16f,.014f,.006f,.14f,"#31434a");
        Access(bay.Owner,"Kloset",floor,.59f,1.28f);
        Access(bay.Owner,"Bak mandi",floor,1.34f,1.27f);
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
