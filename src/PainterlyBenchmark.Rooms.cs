using Godot;
using System.Collections.Generic;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private sealed record RoomBay(Node3D Floor,Node3D Screen,Node3D Leaf,Vector3 Shut,
        Vector3 Open,bool Wet,float Width,float Depth,Lot Owner);
    private readonly List<RoomBay> bays=new();

    // Local +Z faces the reception area. Keep the west stair and its landing clear.
    private void Enclose(Lot lot,Node3D floor,bool wet,float x,float width,float depth)
    {
        var bay=Group(wet?"KamarMandi":"KamarTidur",new(x,0,-lot.D+.16f),floor);
        var screen=Group("Privacy",Vector3.Zero,bay);
        if(!wet && lot.Style%2==0) Hanging(screen,new(.135f,2.12f,depth-.09f),false);
        float gap=wet?.84f:1.02f;
        var plaster=new Joinery();
        void Panel(float cx,float cy,float cz,float w,float h,float d){
            plaster.Plank(cx,cy,cz,w,h,d);
            Solid(screen,new(cx,cy,cz),new(w,h,d));
        }
        Panel(.045f,1.36f,depth/2,.09f,2.72f,depth);
        if(wet)Panel(width-.045f,1.36f,depth/2,.09f,2.72f,depth);
        float edge=.1f+gap;
        Panel((edge+width)/2,1.36f,depth,width-edge,2.72f,.09f);
        Panel(edge/2,2.19f,depth,edge,.14f,.09f);
        for(int i=0;i<6;i++)plaster.Plank(.06f+i*(edge-.12f)/5,2.49f,depth,.043f,.46f,.09f);
        Place(plaster,wet?"#759f97":lot.Paint,screen,.46f,wet?FinishKind.Ceramic:FinishKind.Limewash);
        var shut=new Vector3(.1f+gap/2,0,depth+.093f);
        var open=shut+Vector3.Right*(gap+.025f);
        var leaf=Group("PintuGeser",open,screen);
        var slats=new Joinery();
        for(int i=0;i<8;i++)slats.Plank(((i+.5f)/8-.5f)*gap,1.055f,0,gap/8-.002f,2.08f,.043f);
        foreach(float y in new[]{.15f,1.15f,1.96f})slats.Plank(0,y,.031f,gap,.075f,.023f);
        slats.Beam(new(-gap*.39f,.83f,.061f),new(-gap*.39f,1.08f,.061f),.023f);
        Place(slats,wet?"#486b60":"#91623e",leaf,kind:FinishKind.Wood);
        Solid(leaf,new(0,1.055f,0),new(gap,2.08f,.05f));
        bays.Add(new(bay,screen,leaf,shut,open,wet,width,depth,lot));
        DressBay(bays[^1]);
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
        var door=bays.Where(b=>b.Floor.IsVisibleInTree()).OrderBy(b=>
            b.Screen.ToGlobal(b.Shut).DistanceSquaredTo(walker.Position)).FirstOrDefault();
        if(door==null)return;
        var p=door.Screen.ToLocal(walker.Position)-door.Shut;
        if(p.Length()>1.55f || Mathf.Abs(p.Z)<.45f)return;
        door.Leaf.Position=door.Leaf.Position==door.Open?door.Shut:door.Open;
    }

    private void RoomCutaway(Vector3 p,bool overview)
    {
        foreach(var b in bays){
            var q=b.Floor.ToLocal(p);
            b.Screen.Visible=overview || q.Y<-.1f || q.Y>2.9f ||
                q.X<-.4f || q.X>b.Width+.4f || q.Z<-.3f || q.Z>b.Depth+.32f;
        }
    }
}
