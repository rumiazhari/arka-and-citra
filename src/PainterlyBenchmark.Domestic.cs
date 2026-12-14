using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly List<(Node3D node,Aabb bounds)> dividers=new();

    // Partition the public end with a masonry dado and a timber screen.
    // In stacked houses the opening returns along the stair, away from the WC.
    private Node3D Sekat(Node3D room,float left,float right,float z,bool privateBack)
    {
        float width=right-left;
        var panel=Group("Sekat",new(left,0,z),room);
        var wood=new Joinery();var render=new Joinery();
        float baseHeight=privateBack?1.23f:.82f;
        render.Plank(width/2,baseHeight/2,0,width,baseHeight,.105f);
        wood.Plank(width/2,baseHeight,0,width+.02f,.071f,.156f);
        wood.Plank(width/2,2.746f,0,width,.128f,.103f);
        foreach(float x in new[]{.036f,width-.036f})wood.Plank(x,1.4f,0,.072f,2.8f,.128f);
        int count=(int)(width/.116f);
        for(int i=1;i<count;i++){
            float x=i*width/count;
            wood.Plank(x,(2.69f+baseHeight)/2,i%2==0?.022f:-.022f,privateBack?.082f:.046f,2.69f-baseHeight,.072f);
        }
        if(privateBack)wood.Plank(width/2,1.78f,0,width,.066f,.131f);
        Place(wood,"#916747",panel,kind:FinishKind.Wood);
        Place(render,"#c7b997",panel,kind:FinishKind.Limewash);
        Solid(panel,new(width/2,1.4f,0),new(width,2.8f,.145f));
        dividers.Add((panel,new(new(0,0,-.08f),new(width,2.81f,.16f))));
        return panel;
    }

    private void FamilyBoard(Node3D panel)
    {
        // Keep drawings out of the stair headroom, on the family face
        // of the screen between the sitting area and the dining table.
        var pinboard=Group("Papan",new(1.01f,1.59f,-.10f),panel);
        pinboard.RotateY(Mathf.Pi/2);
        var board=new Joinery();
        board.Plank(0,0,0,.052f,.87f,1.48f);
        for(int k=0;k<4;k++){
            board.Plank(.044f,0,.54f-k*.36f,.025f,.59f,.33f,k%2==0?"#f5dcaa":"#dcdbbb");
            board.Plank(.063f,.25f,.54f-k*.36f,.015f,.04f,.04f,"#672f26");
        }
        Place(board,"#bc9874",pinboard,kind:FinishKind.Wood);
    }

    private void CommonRoom(FloorPlan plan,Node3D room)
    {
        var lot=plan.Lot;
        float w=lot.W;
        bool ground=plan.Level==0,boarder=plan.Use==Household.Boarding;
        bool work=plan.WorkFront || boarder && !ground;
        bool shop=plan.Use==Household.ShopFlat && ground;
        var area=Group(shop || work?"RuangKerja":ground?"RuangTamu":"RuangKeluarga",Vector3.Zero,room);
        if(ground && !plan.Single){
            float depth=shop?3.85f:lot.Id=="Kulsum"?3.15f:plan.WorkFront?2.98f:2.7f;
            float start=Max(2.64f,w-(plan.WorkFront || shop?2.72f:2.19f));
            var panel=Sekat(area,start,w-.15f,-depth,plan.WorkFront || shop || boarder);
            if(lot.Id=="Kulsum")FamilyBoard(panel);
            if(shop)return;
            // The woven family mat continues to be walkable. Keep its edge
            // short of the kitchen and leave space to operate the WC panel.
            var family=Group("RuangKeluarga",new(w-1.56f,0,-depth-.81f),area);
            if(lot.Id!="Kulsum")Tikar(family,2.28f,1.21f,boarder);
            Access(lot,"Keluarga",area,w-1.83f,-depth-.68f);
        }else if(plan.Single){
            Sekat(area,.15f,1.01f,-1.015f,false);
            if(lot.D>7.45f)Sekat(area,w-2.09f,w-.15f,-2.65f,false);
        }
        var wood=new Joinery();var cloth=new Joinery();
        float x=w-.53f;
        if(work){
            // An end-on worktop leaves a client on the lane side of the
            // return. Boarding rooms get a shallower desk and books above it.
            float height=lot.Id=="Apotek"?.94f:.76f;
            float length=boarder?1.14f:1.57f;
            wood.Plank(x,height-.035f,-1.88f,.72f,.07f,length);
            foreach(int side in new[]{-1,1})wood.Plank(x,height/2,-1.88f+side*(length/2-.054f),.62f,height,.052f);
            Solid(area,new(x,height/2,-1.88f),new(.72f,height,length));
            for(int i=0;i<(lot.Id=="Apotek"?3:1);i++){
                float y=1.38f+i*.34f;
                wood.Plank(w-.29f,y,-1.88f,.29f,.044f,length);
                for(int j=0;j<7;j++)cloth.Plank(w-.3f,y+.122f,-2.31f+j*.14f,.18f,.2f,.117f,
                    (i+j)%3==0?"#5d877a":"#dbc698");
            }
            if(lot.Id=="Jahit"){
                wood.Plank(x,.79f,-1.78f,.34f,.06f,.58f,"#282623");
                wood.Plank(x,.92f,-1.58f,.13f,.28f,.12f,"#29261f");
                wood.Plank(x,1.045f,-1.76f,.124f,.091f,.45f,"#29261f");
                wood.Beam(new(x,1,-1.94f),new(x,.845f,-1.94f),.009f);
            }
            if(boarder)Cabinet(area,w-.385f,-2.86f,.52f);
        }else{
            bool low=plan.Finish==FitOut.Simple || !ground && plan.Level>1;
            float height=low?.23f:.38f;
            wood.Plank(x,height-.05f,-1.84f,.72f,.1f,1.49f);
            foreach(float z in new[]{-2.48f,-1.2f})wood.Plank(x,height/2,z,.64f,height,.072f);
            Solid(area,new(x,(height+.12f)/2,-1.84f),new(.72f,height+.12f,1.49f));
            cloth.Plank(x,height+.072f,-1.84f,.71f,.144f,1.48f,low?"#c3a665":"#71a393");
            if(!low)cloth.Plank(w-.25f,height+.34f,-1.84f,.15f,.54f,1.49f,"#59877a");
            if(lot.Id!="Kulsum"){
                var mat=Group("Tikar",new(w-1.63f,0,-1.83f),area);
                Tikar(mat,1.32f,1.51f,low);
            }
        }
        Place(wood,"#865e43",area,kind:FinishKind.Wood);
        Place(cloth,"#e9d9bc",area,kind:FinishKind.Fabric);
        Access(lot,area.Name,area,w-1.39f,-1.83f);
    }

    private void Tikar(Node3D area,float w,float d,bool rush)
    {
        var weave=new Joinery();
        weave.Plank(0,.017f,0,w,.012f,d,rush?"#c89e60":"#567e74");
        for(int i=0;i<24;i++){
            float z=d*((i+.5f)/24-.5f);
            weave.Plank(0,.025f,z,w-.07f,.004f,i%6==0?.026f:.009f,i%6==0?"#eac587":"#b58e63");
        }
        foreach(int s in new[]{-1,1})weave.Plank(s*(w/2-.067f),.028f,0,.044f,.004f,d,"#793d32");
        Place(weave,"#dfccaa",area,kind:FinishKind.Fabric);
    }

    private void Cabinet(Node3D room,float x,float z,float length)
    {
        var unit=Group("Lemari",new(x,0,z),room);
        var wood=new Joinery();
        wood.Plank(0,.94f,0,.442f,1.88f,length);
        foreach(int s in new[]{-1,1}){
            wood.Plank(-.229f,.978f,length*s/4,.036f,1.69f,length/2-.014f,"#c1a37b");
            wood.Plank(-.26f,1.054f,s*.047f,.033f,.16f,.022f,"#5a4d3c");
        }
        Place(wood,"#855b42",unit,kind:FinishKind.Wood);
        Solid(unit,new(-.014f,.94f,0),new(.48f,1.88f,length));
    }

    // Close off only the low triangular wedge under the first flight. Above
    // it the next flight needs the same air space for its ascending walker.
    private void StairCupboard(Node3D room)
    {
        var unit=Group("Gudang",Vector3.Zero,room);
        var wood=new Joinery();
        const int doors=8;
        const float step=.397f;
        for(int i=0;i<doors;i++){
            float z=-Start-(i+.5f)*step;
            float h=(i+.5f)*step*Rise/Run-.09f;
            wood.Plank(1.25f,h/2,z,.068f,h,step-.006f,i%2==0?"#cea979":"#f1ddbc");
            if(i>=2)wood.Plank(1.302f,Min(.93f,h-.18f),z+(i%2==0?-.13f:.13f),.042f,.108f,.023f,"#473933");
            // Recede behind each tread and below the walking ramp.
            if(i>0){
                float safe=i*step*Rise/Run-.15f;
                Solid(unit,new(.72f,safe/2,z),new(1.14f,safe,step));
            }
        }
        wood.Plank(.72f,1.053f,-Start-doors*step,1.14f,2.106f,.052f);
        Place(wood,"#916d51",unit,kind:FinishKind.Wood);
    }
}
