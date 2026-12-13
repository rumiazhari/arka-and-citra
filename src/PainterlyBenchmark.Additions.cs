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
        if(l.Id!="PosRonda"){
            if(l.Style%3!=1||level>0)Shutter(w*.32f,1.37f);
            if(l.Style%2==0)Shutter(w*.73f,1.2f);
            for(int j=0;j<6;j++)vent.Plank(w-.57f-j*.225f,2.63f,-d-.013f,.156f,.113f,.048f);
        }
        sill.Plank(w/2,2.907f,-d-.024f,w,.187f,.1f);
        wood.Plank(w/2,.24f,-d-.02f,w,.48f,.06f);
        vent.Beam(new(.22f,0,-d-.09f),new(.22f,3,-d-.09f),.047f);
        Place(sill,"#cdc3a7",back);
        Place(vent,"#354746",back);
        Place(wood,l.Style%2==1?"#446c69":"#77513c",back);
        if(l.Id is not ("Warung" or "Anggrek" or "Biru" or "TukangKayu" or "Teras" or "KosTimur" or "Kios" or "Jambu" or "Kenanga" or "Pagar" or "Mushola"))return;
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
        }
        end.Beam(new(w+.1f,0,-.28f),new(w+.1f,3,-.28f),.064f);
        Place(end,"#8c8c76",side);Place(shutters,"#344f50",side);
    }

    // Additions occupy the narrow strips behind the original row, open to
    // the road or wash court. Each has its own roof pitch and return wall.
    private void LeanTo(Lot l,Node3D parent,float start,float width,float depth)
    {
        var n=Group("WashCourt",new(start,0,-l.D),parent);
        var sheet=new Joinery();var wall=new Joinery();var posts=new Joinery();
        for(int i=0;i<30;i++){
            float x=width*i/30;
            float h=i%2==0?.046f:0;
            sheet.Shape.Quad(new(x,2.72f+h,0),new(x+width/30,2.766f-h,0),
                new(x+width/30,2.34f-h,-depth),new(x,2.294f+h,-depth),Shade(i<9?"#eca36d":"#c8ccc2"));
        }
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
        Place(wall,l.Paint,n);Place(posts,"#525044",n);Place(sheet,"#858a85",n);
    }

    private void Additions()
    {
        foreach(var l in lots){
            var back=l.Root.Basis.Z.Dot(new Vector3(1,0,1))>0?l.Levels[0].walls:l.Levels[0].near;
            switch(l.Id){
                case "Teras": LeanTo(l,back,.12f,3.62f,1.85f);break;
                case "Melati": LeanTo(l,back,3.1f,2.57f,.98f);break;
                case "Kost": LeanTo(l,back,2.64f,2.41f,1.24f);break;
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
                Place(aerial,"#4b514e",l.Cap);
            }
        }
        // Beyond the playable perimeter the party walls continue into the next RT.
        var rim=Group("NeighbouringBlocks",Vector3.Zero);
        void Row(float x,float z,float yaw,params float[] spans){
            var row=Group("Lane",new(x,0,z),rim);
            row.RotationDegrees=new(0,yaw,0);
            float shift=0;
            for(int j=0;j<spans.Length;j++){
                float width=Abs(spans[j]);
                float h=(spans[j]<0?6.23f:3.19f)+.16f*(j%3);
                var n=Group("Eaves",new(shift,0,-.53f*(j%3)),row);
                var shell=new Joinery();
                float d=7.2f+j%4*.72f;
                shell.Plank(width/2,h/2,-d/2,width,h,d);
                shell.Plank(width/2,.47f,-.02f,width,.94f,.14f,"#688479");
                for(int k=0;k<width-1;k+=2){
                    shell.Plank(k+.92f,h-1.37f,.07f,1.14f,1.31f,.12f,"#34434a");
                    shell.Plank(k+.92f,h-.63f,.16f,1.42f,.09f,.4f);
                }
                Place(shell,new[]{"#cbb893","#80a49a","#c6bcb6","#aca395","#d09873"}[j%5],n);
                var lot=new Lot("Background",n,width,d,1,new[]{"genteng","seng","limas"}[j%3],"#ac9c86",j+1);
                lot.Cap=Group("Tiles",Vector3.Up*h,n);
                if((j+(int)Abs(z))%5==0){
                    Box(new(width/2,.11f,-d/2),new(width,.22f,d),"#908975",lot.Cap);
                    Tank(lot.Cap,width-.93f,-d+.95f);
                    Laundry(lot.Cap,new(.3f,.2f,-1),new(width-.4f,.2f,-1));
                }else Roof(lot);
                var rooflet=new Joinery();
                for(int i=0;i<24;i++){
                    float x0=width*i/24,x1=width*(i+1)/24;
                    float drop=i%2*.055f;
                    rooflet.Shape.Quad(new(x0,2.61f+drop,0),new(x1,2.665f-drop,0),
                        new(x1,2.27f-drop,1.18f),new(x0,2.215f+drop,1.18f),Colors.White);
                }
                Place(rooflet,j%2==0?"#546f7b":"#927763",n);
                shift+=width;
            }
        }
        Row(-28,-24,-4,5,-6,5,5,-7);
        Row(1,-27,0,6,-4,8,5,-6);
        Row(30,29,180,7,6,-6,5,-4,6,7,-6,5,-8);
        Row(31.6f,-25,-86,6,5,-5,6,-5);
        Row(28.96f,1.97f,-95,5,-5);
        Row(30,17,-84,-5,6);
        Row(-30,5,97,5,-8,5,-6,4);
        Row(-31.3f,28,85,-6,5,6);
        Row(-30,-41,0,-5,6,8,-4,7,-6,5,-6,7,6);
        Row(30,41,180,5,-7,5,6,-7,4,6,-8,5,-7);
        Row(44,-26,-86,-6,7,-5,8,-6,6);
        Row(42,16,-90,6,-7);
        Row(-42,2,95,7,-6,5,7,-4);
        Row(-43,27,85,5,-8,5);
        Row(-54,-30,0,-6,5,7,-6);
        Row(30,-31,0,6,-5,7,-6);
        Row(54,31,180,-5,7,6,-6);
        Row(-30,31,180,6,-7,5,6);
        Row(-60,-24,-90,6,-5,7,6,-6,5,6,-5,6);
        Row(60,27,90,6,-7,4,-6,7,6,-5,5,6);
    }
}
