using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void Furnish(Lot l,Node3D n,int level)
    {
        float w=l.W,d=l.D;
        var wood=new Joinery();var fabric=new Joinery();var dark=new Joinery();
        void Table(float x,float z,float width,float depth,float height){
            // Roundover and recessed apron within the existing table collider.
            wood.Plank(x,height-.038f,z,width-.038f,.076f,depth-.038f);
            foreach(float side in new[]{-1f,1f}){
                float edge=z+side*(depth/2-.02f);
                wood.Beam(new(x-width/2+.02f,height-.025f,edge),new(x+width/2-.02f,height-.025f,edge),.023f);
                wood.Plank(x,height-.114f,edge-side*.047f,width-.13f,.093f,.029f);
                float end=x+side*(width/2-.02f);
                wood.Beam(new(end,height-.025f,z-depth/2+.02f),new(end,height-.025f,z+depth/2-.02f),.023f);
            }
            foreach(float sx in new[]{-1,1})foreach(float sz in new[]{-1,1})
                wood.Plank(x+sx*(width/2-.06f),height/2,z+sz*(depth/2-.06f),.065f,height,.065f);
            Solid(n,new(x,height/2,z),new(width,height,depth));
        }
        void Shelf(float x,float z){
            foreach(float offset in new[]{-.84f,.84f})wood.Plank(x+offset,1,z,.065f,2,.42f);
            for(int i=0;i<5;i++){
                float y=.23f+i*.39f;
                wood.Plank(x,y,z,1.72f,.06f,.42f);
                for(int j=0;j<7;j++){
                    if((i+j+l.Style)%4==0)continue;
                    var p=new Vector3(x-.65f+j*.216f,y+.03f,z);
                    float h=R(.15f,.28f);
                    fabric.Shape.Tube(new[]{p,p+Vector3.Up*h,p+Vector3.Up*(h+.05f)},new[]{.086f,.084f,.046f},
                        new Color(new[]{"#b36d44","#e3ce91","#678781","#c49478"}[(i+j)%4]),8);
                }
            }
            Solid(n,new(x,1,z),new(1.72f,2,.42f));
        }
        if(l.Id=="Mushola"){
            for(int j=0;j<5;j++){
                float z=-1.6f-j*1.32f;
                dark.Plank(w/2,.025f,z,w-.86f,.021f,1.2f,"#47a383");
                foreach(float dz in new[]{-.52f,.52f})fabric.Plank(w/2,.041f,z+dz,w-.9f,.012f,.06f,"#e6ba64");
                for(int k=0;k<8;k++){
                    float x=1+k*.86f;
                    foreach(int s in new[]{-1,1})fabric.Beam(new(x,.046f,z-.44f),new(x+s*.34f,.046f,z-.17f),.016f,"#f5d394");
                }
            }
            Shelf(1.17f,-d+.44f);
            for(int i=0;i<4;i++)Table(w-1,-d+1.2f-i*.21f,.95f,.22f,.21f*(i+1));
        }else if(l.Id=="PosRonda"){
            Table(w/2,-1.93f,w-.6f,.8f,.45f);
            dark.Beam(new(.57f,1.13f,-.35f),new(.57f,1.97f,-.35f),.11f);
            dark.Plank(w/2,1.51f,-d+.18f,1.84f,1.02f,.07f);
            Sign(n,"JADWAL RONDA",new(w/2,1.82f,-d+.23f),.105f);
            for(int i=0;i<5;i++)fabric.Plank(w/2,1.67f-i*.13f,-d+.226f,1.65f,.011f,.01f);
        }else if(level==0 && l.Id is "Warung" or "Kios" or "Bengkel" or "TukangKayu" or "TambalBan"){
            if(l.Id=="Kios"){
                var flat=PlanHome(l,level);
                homes.Add(flat);
                Enclose(flat,n,true,flat.Bath!);
                ServiceRun(flat,n);
                Shelf(w-1.12f,-3.39f);
            }else{
                Shelf(w-1.3f,-d+.46f); Shelf(1.16f,-d+.46f);
            }
            Table(w-1.45f,-2.02f,2.13f,.74f,.94f);
            CounterKit(l,n);
            if(l.Id is "Warung" or "Kios"){
                for(int j=0;j<9;j++)for(int i=0;i<5;i++)
                    fabric.Plank(w-2.33f+j*.205f,2.19f-i*.177f,-.4f,.155f,.16f,.039f,
                        new[]{"#da5340","#facc5d","#74ad77"}[j%3]);
                for(int i=0;i<5;i++)fabric.Beam(new(w-2+i*.27f,.94f,-2f),new(w-2+i*.27f,1.29f,-2f),.12f,"#e8c279",12);
                for(int i=0;i<5;i++){
                    float x=w-2+i*.27f;
                    dark.Beam(new(x,1.29f,-2),new(x,1.324f,-2),.124f,"#be5142",12);
                    fabric.Beam(new(x,1.325f,-2),new(x,1.36f,-2),.035f);
                }
                if(l.Floors==1)Table(.69f,-2.3f,.5f,2.54f,.45f);
            }else{
                Table(.77f,-3,.83f,3,.88f);
                for(int j=0;j<6;j++)dark.Plank(.72f,.93f+j*.075f,-3,.34f,.07f,2.5f);
                Bike(n,new(2.52f,0,-2.7f),.48f);
            }
        }else{
            var plan=PlanHome(l,level);
            homes.Add(plan);
            if(plan.Bath is {} bath){
                Enclose(plan,n,true,bath);
                ServiceRun(plan,n);
            }
            if(plan.Bedroom is {} bed){
                Enclose(plan,n,false,bed);
                // Leave a full aisle on the latch side and a cross aisle at the foot.
                float width=plan.BedWidth,x=w-.20f-width/2,z=plan.Rear+1.29f;
                float height=plan.Finish==FitOut.Simple?.19f:.33f;
                Table(x,z,width,1.98f,height);
                fabric.Plank(x,height+.095f,z,width-.02f,.19f,1.96f);
                int pillows=width<1.3f?1:2;
                for(int i=0;i<pillows;i++)
                    fabric.Plank(x+(i-(pillows-1)*.5f)*.69f,height+.26f,z-.69f,.62f,.14f,.42f);
                for(int i=0;i<18;i++)
                    fabric.Plank(x,height+.207f,z+.015f+i*.052f,width,.032f,.052f,i%4==0?"#ddab66":"#597685");
            }
            Table(w-.55f,-2.07f,.74f,1.78f,.36f);
            fabric.Plank(w-.55f,.44f,-2.07f,.71f,.16f,1.74f,"#71a393");
            fabric.Plank(w-.25f,.71f,-2.07f,.15f,.54f,1.78f,"#59877a");
            if(l.Id=="Kulsum"){
                dark.Plank(3.25f,.024f,-2.54f,2.12f,.018f,1.47f,"#cb7044");
                for(int i=0;i<16;i++)fabric.Plank(3.25f,.039f,-3.22f+i*.09f,1.97f,.009f,.025f,"#f4d2a3");
                Table(3.32f,-2.6f,1.01f,.65f,.33f);
                fabric.Plank(3.34f,.346f,-2.6f,.52f,.02f,.39f);
                var portraits=new Joinery();
                for(int j=0;j<3;j++){
                    portraits.Plank(w-.18f,1.65f,-1.46f-j*.63f,.06f,.55f,.44f);
                    portraits.Plank(w-.22f,1.65f,-1.46f-j*.63f,.03f,.45f,.34f,j==1?"#9a714e":"#6f9282");
                }
                Place(portraits,"#b28856",l.Levels[level].near);
                if(level==0){
                    Table(w-.62f,-4.03f,.78f,1.44f,.75f);
                    for(int i=0;i<3;i++){
                        float cz=-4.42f+i*.39f;
                        fabric.Beam(new(w-.72f,.76f,cz),new(w-.72f,.793f,cz),.147f,"#d9ddd2",14);
                        dark.Beam(new(w-.48f,.76f,cz),new(w-.48f,.89f,cz),.053f);
                    }
                }
            }
        }
        Place(fabric,"#e4d4b3",n,kind:FinishKind.Fabric);Place(wood,"#936242",n,kind:FinishKind.Wood);Place(dark,"#485852",n);
        if(level==0 && l.Id is "Warung" or "Bengkel" or "PosRonda" or "Mushola" or "Jahit" or "TambalBan"){
            var sign=Group("Fascia",new(w/2,2.63f,.16f),l.Root.Basis.Z.Dot(new Vector3(1,0,1))>0?l.Levels[level].near:l.Levels[level].walls);
            string text=l.Id switch{"PosRonda"=>"POS RONDA","TambalBan"=>"TAMBAL BAN","Jahit"=>"JAHIT",_=>l.Id.ToUpperInvariant()};
            Box(Vector3.Zero,new(Min(w-.35f,3.15f),.46f,.11f),l.Id=="Warung"?"#ad4e32":"#27635d",sign);
            Sign(sign,text,new(0,0,.065f),.28f);
        }
    }

    private static void Sign(Node3D parent,string text,Vector3 point,float height){
        parent.AddChild(new Label3D{Text=text,Position=point,PixelSize=height/64,FontSize=64,OutlineSize=1,Modulate=new Color("#f5e8bf")});
    }
}
