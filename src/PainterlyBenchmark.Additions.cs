using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Exposed ends, selected on the plan. Keep shared faces blind.
    private void ServiceSide(Lot l,Node3D back,Node3D side,int level)
    {
        float w=l.W,d=l.D;
        var wood=new Joinery();var vent=new Joinery();var sill=new Joinery();
        void Shutter(float x,float span){
            vent.Plank(x,1.65f,-d-.024f,span,1.16f,.062f);
            foreach(float i in new[]{-1f,1f}){
                wood.Plank(x+i*span*.48f,1.65f,-d-.082f,.081f,1.21f,.09f);
                for(int j=0;j<8;j++)wood.Plank(x+i*span*.235f,1.168f+j*.137f,-d-.086f,span*.43f,.094f,.072f);
            }
            sill.Plank(x,1.037f,-d-.089f,span+.13f,.091f,.21f);
            sill.Plank(x,2.31f,-d-.131f,span+.2f,.087f,.31f);
        }
        // The low shop roof leaves the old party wall exposed above its ridge.
        // Keep it blind and key the new patch to the raised concrete tie beam.
        if(l.Id=="Kulsum" && level==1){
            var repair=new Joinery();
            repair.Plank(w+.035f,2.894f,-d/2,.104f,.19f,d-.12f);
            foreach(float z in new[]{-.22f,-d+.21f})
                repair.Plank(w+.024f,1.4f,z,.081f,2.8f,.173f);
            var fill=new Joinery();
            for(int j=0;j<8;j++){
                float length=1.68f+(j<4?.36f:0);
                float z=-d+1.63f+j*.059f;
                repair.Plank(w+.01f,2.74f-j*.083f,z,.043f,.082f,length,"#928d84");
                int count=j<4?8:6;
                for(int i=0;i<count;i++){
                    float at=z-length/2+.144f+i*.227f+.077f*(j%2);
                    fill.Plank(w+.035f,2.74f-j*.083f,at,.028f,.073f,.216f,
                        (i+j)%3==0?"#b17151":"#9c583c");
                }
            }
            Place(repair,"#d2cbb5",side,kind:FinishKind.Concrete);
            Place(fill,"#e9c2a0",side,kind:FinishKind.Brick);
        }
        bool gap=l.Id is "PosRonda" or "Anggrek";
        if(level==0)RecordProjection(l,"rear",0,w,-d,gap?-d-.08f:-d-.29f);
        if(!gap){
            if(l.Style%3!=1||level>0)Shutter(w*.32f,1.37f);
            if(l.Style%2==0)Shutter(w*.73f,1.2f);
            for(int j=0;j<6;j++)vent.Plank(w-.57f-j*.225f,2.63f,-d-.013f,.156f,.113f,.048f);
        }
        sill.Plank(w/2,2.907f,-d-.024f,w,.187f,.1f);
        sill.Plank(w/2,.24f,-d-.02f,w,.48f,.06f,"#938e79");
        if(!gap){
            vent.Beam(new(.22f,0,-d-.09f),new(.22f,3,-d-.09f),.047f);
            foreach(float y in new[]{.64f,2.15f}){
                vent.Plank(.22f,y,-d-.054f,.132f,.07f,.108f);
                vent.Beam(new(.22f,y,-d-.09f),new(.22f,y+.055f,-d-.09f),.057f);
            }
            if(level==0 && l.Style%3!=1){
                // Failed render at the damp plinth exposes staggered bata merah.
                var bond=new Joinery();
                float left=w*.53f;
                sill.Plank(left+.63f,.336f,-d-.025f,1.51f,.591f,.065f,"#b3a995");
                for(int row=0;row<8;row++){
                    int length=7-row/2;
                    for(int col=0;col<length;col++){
                        if(row>3 && col==length-1 && l.Style%2==1)continue;
                        float x=left+.213f*col+.106f*(row%2)+.065f*(row/2);
                        float y=.091f+row*.071f;
                        string tone=((row*3+col+l.Style)%4) switch{
                            0=>"#a35138",1=>"#c67d52",2=>"#8e503d",_=>"#bc6142"};
                        bond.Plank(x,y,-d-.063f,.204f,.062f,.033f,tone);
                    }
                }
                Place(bond,"#f0d1b6",back,.64f,FinishKind.Brick);
            }
        }
        Place(sill,"#cdc3a7",back,kind:FinishKind.Concrete);
        Place(vent,"#354746",back);
        Place(wood,l.Style%2==1?"#446c69":"#77513c",back,kind:FinishKind.Wood);
        if(l.Id is "Warung" or "Anggrek")return;
        if(l.Id is not ("Warung" or "Anggrek" or "Biru" or "TukangKayu" or "KosTimur" or "Kios" or "Kenanga" or "Pagar"))return;
        if(level==0)RecordProjection(l,"side",w,w+.37f,-d,-.15f);
        var end=new Joinery();
        var shutters=new Joinery();
        end.Plank(w+.022f,.31f,-d/2,.06f,.62f,d);
        end.Plank(w+.026f,2.92f,-d/2,.061f,.16f,d);
        for(int i=0;i<2;i++){
            float z=-d*(.31f+i*.39f);
            shutters.Plank(w+.035f,1.68f,z,.08f,1.17f,1.26f);
            for(int j=0;j<=7;j++)end.Plank(w+.102f,1.68f,z-.62f+j*.177f,.054f,1.21f,.031f);
            end.Plank(w+.16f,2.34f,z,.42f,.08f,1.52f);
            end.Plank(w+.071f,1.08f,z,.17f,.1f,1.44f);
            foreach(float dz in new[]{-.69f,.69f}){
                end.Plank(w+.047f,1.704f,z+dz,.12f,1.21f,.086f);
                shutters.Beam(new(w+.095f,2.08f,z+dz),new(w+.307f,2.32f,z+dz),.022f);
            }
        }
        end.Beam(new(w+.1f,0,-.28f),new(w+.1f,3,-.28f),.064f);
        Place(end,"#8c8c76",side);Place(shutters,"#344f50",side);
    }

    // Additions occupy the narrow strips behind the original row, open to
    // the road or wash court. Each has its own roof pitch and return wall.
    private void LeanTo(Lot l,Node3D parent,float start,float width,float depth)
    {
        RecordProjection(l,"wash court",start,start+width,-l.D,-l.D-depth);
        var n=Group("WashCourt",new(start,0,-l.D),parent);
        var sheet=new Joinery();var wall=new Joinery();var posts=new Joinery();
        for(int i=0;i<30;i++){
            float x=width*i/30;
            float h=i%2==0?.046f:0;
            sheet.Shape.Quad(new(x,2.72f+h,0),new(x+width/30,2.766f-h,0),
                new(x+width/30,2.34f-h,-depth),new(x,2.294f+h,-depth),Shade(i<9?"#eca36d":"#c8ccc2"));
        }
        // Tiled splashback with a raised outside stop and a vented timber service hatch.
        var tile=new Joinery();
        int courses=(int)((depth-.14f)/.16f);
        for(int row=0;row<6;row++)for(int col=0;col<courses;col++)
            tile.Plank(.142f,.918f+row*.16f,-.112f-col*.16f,.028f,.156f,.156f,
                row==4?"#54877e":(row+col)%5==0?"#aec5b4":"#dfd8bd");
        tile.Plank(.15f,1.822f,-courses*.08f-.03f,.047f,.043f,courses*.16f);
        Place(tile,"#dadac8",n,.21f,FinishKind.Ceramic);
        if(l.Id=="Warung"){
            float centre=width*.64f;
            var hatch=new Joinery();
            hatch.Plank(centre,1.578f,-.046f,1.03f,.88f,.11f,"#383c32");
            foreach(float x in new[]{centre-.52f,centre+.52f}){
                hatch.Plank(x,1.575f,-.105f,.085f,.94f,.125f);
                posts.Beam(new(x,1.77f,-.17f),new(x,1.976f,-.27f),.022f);
            }
            hatch.Plank(centre,2.039f,-.146f,1.2f,.083f,.305f);
            hatch.Plank(centre,1.111f,-.081f,1.17f,.093f,.218f);
            for(int row=0;row<8;row++){
                float y=1.193f+row*.101f;
                hatch.Shape.FlatQuad(new(centre-.48f,y,-.157f),new(centre+.48f,y,-.157f),
                    new(centre+.48f,y+.084f,-.107f),new(centre-.48f,y+.084f,-.107f),new Color("#91a897"));
            }
            Place(hatch,"#8a8970",n,kind:FinishKind.Wood);
        }
        // Bolt the high side to the masonry and carry each purlin onto the cross beam.
        posts.Plank(width/2,2.64f,-.065f,width,.136f,.115f);
        int bays=(int)Ceiling((width-.14f)/.85f);
        for(int j=0;j<=bays;j++){
            float x=.07f+(width-.14f)*j/bays;
            posts.Beam(new(x,2.685f,-.029f),new(x,2.265f,-depth+.042f),.044f);
        }
        posts.Beam(new(width-.07f,1.88f,-depth+.1f),new(width-.53f,2.25f,-depth+.1f),.036f);
        posts.Plank(width-.07f,.195f,-depth+.1f,.14f,.39f,.14f);
        sheet.Plank(width/2,2.773f,-.038f,width,.112f,.069f);
        sheet.Plank(width/2,2.307f,-depth+.029f,width,.093f,.056f);
        wall.Plank(.063f,1.14f,-depth*.5f,.126f,2.28f,depth);
        Solid(n,new(.063f,1.14f,-depth*.5f),new(.126f,2.28f,depth));
        wall.Plank(width/2,.055f,-depth*.5f,width,.12f,depth);
        posts.Plank(width-.07f,1.16f,-depth+.1f,.085f,2.32f,.086f);
        Solid(n,new(width-.07f,1.16f,-depth+.1f),new(.1f,2.32f,.1f));
        posts.Plank(width/2,2.25f,-depth+.1f,width,.115f,.11f);
        wall.Plank(.56f,.45f,-depth*.52f,.8f,.76f,depth*.68f);
        Solid(n,new(.56f,.45f,-depth*.52f),new(.8f,.76f,depth*.68f));
        posts.Plank(.58f,.844f,-depth*.52f,.67f,.04f,depth*.47f);
        posts.Beam(new(.4f,.84f,-.34f),new(.4f,1.17f,-.34f),.028f);
        posts.Beam(new(.4f,1.17f,-.34f),new(.4f,1.17f,-.56f),.028f);
        Place(wall,l.Paint,n,kind:FinishKind.Limewash);Place(posts,"#525044",n);Place(sheet,"#858a85",n,kind:FinishKind.Zinc);
    }

    private void Additions()
    {
        foreach(var l in lots){
            var back=l.Root.Basis.Z.Dot(new Vector3(1,0,1))>0?l.Levels[0].walls:l.Levels[0].near;
            switch(l.Id){
                case "Teras": LeanTo(l,back,.12f,3.62f,1.85f);break;
                case "Melati": LeanTo(l,back,3.1f,2.57f,.98f);break;
                case "Kost": LeanTo(l,back,2.64f,2.41f,1.14f);break;
                case "Bengkel": LeanTo(l,back,.36f,4.75f,1.23f);break;
                case "Warung": LeanTo(l,back,2.49f,2.36f,.94f);break;
                case "Serambi": LeanTo(l,back,.1f,3.46f,.92f);break;
                case "Belimbing": LeanTo(l,back,1.86f,4.23f,2.21f);break;
                case "Atelier": LeanTo(l,back,.24f,2.98f,3.15f);break;
                case "Ujung": LeanTo(l,back,1.19f,3.45f,1.8f);break;
            }
            if(l.Terrace||l.Style%4==1){
                var aerial=new Joinery();
                var stem=new Vector3(.46f,0,-l.D+.46f);
                aerial.Beam(stem,stem+Vector3.Up*3.28f,.029f);
                for(int j=0;j<6;j++){
                    var c=stem+new Vector3(j*.19f,3.23f,0);
                    aerial.Beam(c-Vector3.Back*(.48f-j*.046f),c+Vector3.Back*(.48f-j*.046f),.018f);
                }
                aerial.Beam(stem+Vector3.Up*3.23f,stem+new Vector3(1.11f,3.23f,0),.023f);
                Place(aerial,"#4b514e",l.Cap,kind:FinishKind.Iron);
            }
        }
        NeighbouringRT();
    }
}
