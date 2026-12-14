using Godot;
using static System.MathF;
using static ArkaAndCitra.RiverCatalogue;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void RiverRoom(Lot l,Plot p,Node3D room,int i)
    {
        var plan=PlanHome(l,i,p.Function==Use.Commerce?Household.ShopFlat:p.Function==Use.Rental?
            Household.Boarding:p.Trade is Kit.Loom or Kit.Books?Household.HomeBusiness:Household.Family);
        homes.Add(plan);
        if(plan.Bath is {} bath){ Enclose(plan,room,true,bath); ServiceRun(plan,room); }
        if(plan.Bedroom is {} bed)Enclose(plan,room,false,bed);
        CommonRoom(plan,room);
        var bench=new Joinery();
        if(i==0 && p.Function==Use.Commerce){
            float x=p.W-1.45f;
            bench.Plank(x,.90f,-2.02f,2.13f,.08f,.74f);
            for(int j=0;j<16;j++)
                bench.Plank(x-1+j*.133f,.43f,-1.70f,.13f,.86f,.053f,j%4==0?"#597e78":"#825338");
            foreach(int side in new[]{-1,1})bench.Plank(x+side,.43f,-2.02f,.074f,.86f,.69f);
            Solid(room,new(x,.47f,-2.02f),new(2.13f,.94f,.74f));
            if(p.Trade==Kit.Tea)Merchandise(l,room);
            else{
                for(int j=0;j<6;j++){
                    float u=x-.84f+j*.32f;
                    Spin(bench,new(u,.94f,-2),"#363734",(.119f,0),(.119f,.19f),(.075f,.19f),(.075f,0));
                    bench.Plank(u,1.04f,-1.88f,.112f,.058f,.012f,"#d6ba83");
                }
                Bike(room,new(p.W-1.37f,0,-3.09f),PI/2);
            }
        }
        float cx=p.W*.52f;
        bench.Beam(new(cx,2.46f,-2.59f),new(cx,3,-2.59f),.009f);
        Spin(bench,new(cx,2.42f,-2.59f),"#66766c",(.18f,0),(.185f,.02f),(.046f,.105f),(0,.108f));
        room.AddChild(new OmniLight3D{Position=new(cx,2.32f,-2.59f),LightColor=LampTint,LightEnergy=1.28f,OmniRange=4.3f});
        Place(bench,"#d6bd9c",room,kind:FinishKind.Wood);
    }

    private void RiverLife(Lot l,Plot p)
    {
        var n=l.Levels[0].near;
        var stock=Group("Frontage",Vector3.Zero,n);
        var rack=new Joinery();var goods=new Joinery();
        float x=p.Entry>p.W/2?1.18f:p.W-1.18f;
        const float z=.46f;
        string label=p.Number switch {
            1=>"ONDERDIL",3=>"GUDANG",4=>"JILID • FOTOKOPI",7=>"SETRIKA",
            11=>"PERMAK",18=>"POMPA",24=>"WARUNG TEH",25=>"MCK",
            _ when p.Function==Use.Rental && p.Number%2==0=>"KOS",_=>""};
        if(label!=""){
            float width=Min(2.18f,.174f*label.Length+.47f);
            float u=p.Function==Use.Commerce?p.W/2:x;
            rack.Plank(u,2.384f,p.Awning+.046f,width,.444f,.061f,"#eee1ae");
            rack.Plank(u,2.384f,p.Awning+.08f,width-.045f,.393f,.016f,p.Function==Use.Water?"#365f68":"#843f2d");
            Sign(n,label,new(u,2.383f,p.Awning+.095f),Min(.217f,width/label.Length*1.41f));
        }
        bool low=p.Trade is Kit.Filter or Kit.Wash or Kit.Cold or Kit.Vacant;
        float y=low?0:.64f;
        if(!low){
            foreach(float u in new[]{x-.62f,x+.62f})foreach(float v in new[]{z-.17f,z+.17f})
                rack.Plank(u,.301f,v,.048f,.602f,.046f);
            for(int j=0;j<4;j++)rack.Plank(x,.615f,z-.165f+j*.11f,1.39f,.05f,.105f);
            rack.Beam(new(x-.62f,.09f,z-.17f),new(x+.62f,.54f,z-.17f),.025f);
        }
        Solid(n,new(x,.39f,z),new(1.39f,.78f,.46f));
        switch(p.Trade){
            case Kit.Nets:
                rack.Plank(x,1.98f,.214f,1.52f,.043f,.057f);
                foreach(int s in new[]{-1,1}){
                    rack.Beam(new(x+s*.69f,1.98f,.214f),new(x+s*.69f,2.33f,.56f),.016f);
                    for(int j=0;j<14;j++){
                        float u=x-.64f+j*.095f;
                        for(int k=0;k<8;k++){
                            Vector3 At(int m)=>new(u+s*m*.031f,1.98f-m*.128f,.214f+.21f*Sin(m*.33f));
                            goods.Beam(At(k),At(k+1),.004f,"#576f64");
                        }
                    }
                }
                break;
            case Kit.Linen:case Kit.Loom:case Kit.Books:
                for(int i=0;i<3;i++)for(int j=0;j<2+(i+p.Number)%5;j++){
                    float u=x-.435f+i*.435f+.014f*Sin(j*5);
                    goods.Plank(u,y+.034f+j*.069f,z,.39f,.067f,.347f,(i+j)%3==0?"#b24b33":"#4a706c");
                    goods.Plank(u,y+.034f+j*.069f,z+.175f,.37f,.046f,.008f,p.Trade==Kit.Books?"#ded0aa":"#ae9265");
                }
                break;
            case Kit.Cold:case Kit.Store:case Kit.Vacant:
                for(int i=0;i<2;i++){
                    float u=x-.327f+i*.654f;
                    foreach(int s in new[]{-1,1}){
                        goods.Plank(u+s*.288f,y+.23f,z,.046f,.46f,.39f);
                        for(int j=0;j<4;j++)goods.Plank(u,y+.056f+j*.111f,z+s*.2f,.61f,.092f,.022f,
                            p.Trade==Kit.Cold?"#8bada6":"#9e7959");
                    }
                    if(p.Trade!=Kit.Vacant)goods.Plank(u,y+.465f,z,.621f,.038f,.421f);
                }
                break;
            default:
                int count=low?2:p.Trade==Kit.Nursery?5:3;
                for(int i=0;i<count;i++){
                    var o=new Vector3(x+((i+.5f)/count-.5f)*1.28f,y,z);
                    float r=low?.215f:count==5?.108f:.154f;
                    float h=p.Trade switch{Kit.Filter=>.91f,Kit.Cycle=>.104f,Kit.Wash=>.42f,_=>.215f+i%2*.09f};
                    string tint=p.Trade switch{Kit.Cycle=>"#323534",Kit.Nursery=>"#985332",Kit.Cook=>"#84837c",_=>i%2==0?"#477680":"#bf7c3f"};
                    Spin(goods,o,tint,(0,0),(.84f*r,0),(r,h*.85f),(r+.01f,h-.012f),(r,h),(.88f*r,h),(.84f*r,h*.6f),(0,h*.6f));
                    if(p.Trade==Kit.Nursery)for(int j=0;j<9;j++){
                        var v=new Vector3(Cos(j*2.4f),0,Sin(j*2.4f));var a=o+Vector3.Up*h*.71f;
                        var b=a+v*.089f+Vector3.Up*(.092f+.014f*j);
                        var t=v.Cross(Vector3.Up)*.037f;
                        goods.Shape.FlatQuad(a,b+t,b+v*.084f+Vector3.Up*.041f,b-t,new Color(j%2==0?"#71834b":"#4d6b44"));
                    }
                    if(p.Trade is Kit.Cook or Kit.Tea or Kit.Filter or Kit.Shop)
                        Spin(goods,o+Vector3.Up*h,"#c6ad80",(r,0),(r,.022f),(.035f,.041f),(.035f,.076f),(0,.076f));
                }
                break;
        }
        Place(rack,"#f0dbb4",n,kind:FinishKind.Wood);
        Place(goods,"#eddfcc",stock,kind:FinishKind.Paint);
        foreach(var child in stock.GetChildren())if(child is MeshInstance3D mesh)
            mesh.VisibilityRangeEnd=mobileBudget?24:49;
    }
}
