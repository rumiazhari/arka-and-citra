using Godot;
using System.Collections.Generic;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private sealed record RoomBay(Node3D Floor,Node3D Screen,Node3D Leaf,Vector3 Shut,
        Vector3 Open,bool Wet,float Width,float Depth,Lot Owner,MeshInstance3D DoorBase);
    private readonly List<RoomBay> bays=new();

    // The panel slides against the public face. Leave the full opening
    // between the jambs and keep the runner within the return wall.
    private void Enclose(FloorPlan plan,Node3D floor,bool wet,BayPlan bounds)
    {
        var lot=plan.Lot;
        float width=bounds.Width,depth=bounds.Depth;
        var bay=Group(wet?"KamarMandi":"KamarTidur",new(bounds.Left,0,plan.Rear),floor);
        var screen=Group("Privacy",Vector3.Zero,bay);
        float thickness=wet?.10f:.08f;
        float gap=wet?.86f:Mathf.Min(.98f,(width-.22f)/2);
        const float jamb=.16f,head=2.12f,height=2.83f;
        float edge=jamb+gap;
        var plaster=new Joinery();
        void Panel(float cx,float cy,float cz,float w,float h,float d){
            plaster.Plank(cx,cy,cz,w,h,d);
            Solid(screen,new(cx,cy,cz),new(w,h,d));
        }
        Panel(thickness/2,height/2,depth/2,thickness,height,depth);
        if(wet)Panel(width-thickness/2,height/2,depth/2,thickness,height,depth);
        Panel((edge+width)/2,height/2,depth,width-edge,height,thickness);
        Panel(jamb/2,head/2,depth,jamb,head,thickness);
        Panel(edge/2,head+.07f,depth,edge,.14f,thickness);
        Panel(edge/2,height-.088f,depth,edge,.176f,thickness);
        Place(plaster,lot.Paint,screen,.46f,FinishKind.Limewash);

        // Retain the wall footprint when the upper screen is cut away.
        // The opening stays legible even with both adjacent screens hidden.
        var baseboard=new Joinery();
        baseboard.Plank(thickness/2,.064f,depth/2,thickness+.018f,.128f,depth);
        if(wet)baseboard.Plank(width-thickness/2,.064f,depth/2,thickness+.018f,.128f,depth);
        baseboard.Plank((edge+width)/2,.064f,depth,width-edge,.128f,thickness+.022f);
        baseboard.Plank(jamb/2,.064f,depth,jamb,.128f,thickness+.022f);
        Place(baseboard,wet?"#547e73":"#855e41",bay,kind:wet?FinishKind.Ceramic:FinishKind.Wood);

        var frame=new Joinery();
        foreach(float x in new[]{jamb-.032f,edge+.032f})
            frame.Plank(x,head/2,depth,.064f,head,thickness+.044f);
        frame.Plank(jamb+gap/2,head+.032f,depth,gap+.19f,.064f,thickness+.05f);
        frame.Plank(jamb+gap,2.157f,depth+.104f,2*gap+.10f,.067f,.071f);
        // Above-door jalusi, angled to maintain privacy from the landing.
        for(int i=0;i<5;i++){
            float y=2.26f+i*.074f;
            var a=new Vector3(jamb,y,depth-.052f);
            var u=Vector3.Right*gap;var v=new Vector3(0,.072f,.104f);
            frame.Shape.Quad(a,a+u,a+u+v,a+v,new Color("#cab388"));
            frame.Shape.Quad(a+v,a+u+v,a+u,a,new Color("#987652"));
        }
        foreach(float x in new[]{jamb/2,edge-.018f})
            frame.Plank(x,2.445f,depth,x<jamb?jamb:.036f,.38f,.11f);
        Place(frame,"#8e6847",screen,kind:FinishKind.Wood);
        if(!wet && !plan.Wardrobe && lot.Style%2==0)Hanging(screen,new(edge+.08f,2.12f,depth-.09f),false);

        var shut=new Vector3(jamb+gap/2,0,depth+.099f);
        var open=shut+Vector3.Right*(gap+.035f);
        var leaf=Group("PintuGeser",open,screen);
        var slats=new Joinery();
        float bottom=wet?.066f:.025f;
        for(int i=0;i<8;i++)slats.Plank(((i+.5f)/8-.5f)*gap, (2.115f+bottom)/2,0,gap/8-.002f,2.115f-bottom,.043f);
        foreach(float y in new[]{.15f,1.15f,1.96f})slats.Plank(0,y,.031f,gap,.075f,.023f);
        foreach(float z in new[]{-.036f,.061f})
            slats.Beam(new(-gap*.39f,.83f,z),new(-gap*.39f,1.08f,z),.016f);
        Place(slats,wet?"#486b60":"#91623e",leaf,kind:FinishKind.Wood);
        Solid(leaf,new(0,(2.115f+bottom)/2,0),new(gap,2.115f-bottom,.05f));
        var doorBase=Box(shut+Vector3.Up*.105f,new(gap,.114f,.048f),wet?"#486b60":"#91623e",bay);
        doorBase.Visible=false;
        bays.Add(new(bay,screen,leaf,shut,open,wet,width,depth,lot,doorBase));
        if(!wet)SleepingRoom(plan,bays[^1]);
        DressBay(bays[^1],plan.Bunks);
    }

    private readonly List<Node3D> shutters=new();
    private static void ShiftShutter(Node3D panel)
    {
        // Slide the louvred section along the inner track behind the grille.
        panel.Position=new(panel.Position.X==0?panel.GetMeta("travel").AsSingle():0,0,0);
    }

    private void Window()
    {
        var panel=shutters.OrderBy(s=>s.ToGlobal(s.GetMeta("centre").AsVector3())
            .DistanceSquaredTo(walker.Position+Vector3.Up*1.5f)).FirstOrDefault();
        if(panel!=null && panel.ToGlobal(panel.GetMeta("centre").AsVector3())
            .DistanceTo(walker.Position+Vector3.Up*1.5f)<1.65f)ShiftShutter(panel);
    }

    private void SlideDoor()
    {
        if(TrySlideShorePilotDoor())return;
        if(TrySlideDenseHomeDoor())return;
        var door=bays.Where(b=>b.Floor.IsVisibleInTree()).OrderBy(b=>
            b.Screen.ToGlobal(b.Shut).DistanceSquaredTo(walker.Position)).FirstOrDefault();
        if(door==null)return;
        var p=door.Screen.ToLocal(walker.Position)-door.Shut;
        if(p.Length()>1.55f || Mathf.Abs(p.X)>.76f || Mathf.Abs(p.Y)>.3f)return;
        // A walker pressed against the closed leaf must still be able to
        // reopen it. Neither direction may sweep through the capsule.
        if(Mathf.Abs(p.Z)<(door.Leaf.Position==door.Open?.32f:.28f))return;
        door.Leaf.Position=door.Leaf.Position==door.Open?door.Shut:door.Open;
        door.DoorBase.Visible=!door.Screen.Visible && door.Leaf.Position==door.Shut;
    }

    private bool ObscuresWalker(Node3D floor,Vector3 feet,Aabb bounds)
    {
        var start=feet+Vector3.Up*.4f;
        var ray=floor.GlobalBasis.Inverse()*viewAxis;
        return bounds.Grow(.14f).IntersectsSegment(start,start+ray*6);
    }

    private void RoomCutaway(Vector3 p,bool overview)
    {
        foreach(var (node,bounds) in dividers){
            var local=node.ToLocal(p);
            node.Visible=overview || local.Y<-.1f || local.Y>2.9f || !ObscuresWalker(node,local,bounds);
        }
        foreach(var b in bays){
            var q=b.Floor.ToLocal(p);
            var room=new Aabb(new(0,0,0),new(b.Width,2.82f,b.Depth));
            b.Screen.Visible=overview || q.Y<-.1f || q.Y>2.9f ||
                (!room.Grow(.32f).HasPoint(q) && !ObscuresWalker(b.Floor,q,room));
            b.DoorBase.Visible=!b.Screen.Visible && b.Leaf.Position==b.Shut;
        }
    }
}
