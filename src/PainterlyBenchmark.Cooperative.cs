using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly List<(Lot owner,Vector3 outlet,Vector3 inlet)> harvest=new();
    private void CatchRoof(Lot l,Node3D shelter,float span)
    {
        // Coordinates in the tarp frame. Pickup falls from its low hem to
        // the existing tank lid, above the solar rack and clear of the flight.
        var metals=new Joinery();
        var lip=new Vector3(span,2.026f,2.09f);
        var tank=new Vector3(l.W-2.88f,1.861f,.51f);
        var bend=new Vector3(tank.X,1.952f,lip.Z);
        harvest.Add((l,lip,tank));
        metals.Beam(new(0,2.061f,2.09f),lip,.061f,"#748284",10);
        metals.Beam(lip,bend,.037f);
        metals.Beam(bend,tank,.037f);
        metals.Beam(tank-Vector3.Up*.035f,tank+Vector3.Up*.052f,.078f,"#354547");
        // Bolted galvanized carrier and mesh strainer above the first elbow.
        foreach(float x in new[]{0,span}){
            metals.Plank(x,1.959f,2.076f,.073f,.045f,.204f);
            metals.Beam(new(x,1.76f,2.07f),new(x,1.95f,2.16f),.014f);
        }
        for(int j=0;j<6;j++)metals.Plank(span-.16f+j*.032f,2.084f,2.09f,.011f,.012f,.117f,"#463c2c");
        metals.Beam(new(tank.X,1.038f,tank.Z+.65f),bend,.015f,"#656853");
        Place(metals,"#a3987d",shelter,kind:FinishKind.Iron);
        if(elapsedDays<30)return;
        // Raised seed tray under the sheet. Short axis stays inside the post line.
        float w=Min(span-.12f,1.28f);
        var bed=new Joinery();var greens=new Joinery();
        bed.Plank(w/2+.06f,.487f,.56f,w,.085f,.47f,"#725240");
        foreach(float x in new[]{.11f,w+.01f})foreach(float z in new[]{.39f,.73f})
            bed.Plank(x,.227f,z,.067f,.454f,.066f,"#80593b");
        foreach(float z in new[]{.35f,.77f})bed.Plank(w/2+.06f,.364f,z,w,.091f,.036f,"#41807c");
        int n=(int)(w/.213f);
        for(int j=0;j<n;j++){
            var a=new Vector3(.06f+(j+.5f)*w/n,.53f,.56f);
            Spin(bed,a,j%3==0?"#ae6644":"#46483b",(0,0),(.074f,0),(.098f,.166f),(.096f,.181f),(.084f,.181f),(.083f,.151f),(0,.151f));
            for(int k=0;k<(mobileBudget?5:11);k++){
                float t=2.4f*k+j;
                var stem=a+Vector3.Up*.152f;
                float height=(elapsedDays>=90?.21f:.076f)*(.67f+Fleck(j,k,l.Style));
                greens.Shape.Leaf(stem,stem+new Vector3(Cos(t)*.107f,height,Sin(t)*.11f),.044f,
                    new Color(k%3==1?"#9aab52":"#47763d"));
            }
        }
        Place(bed,"#e8c7a5",shelter,kind:FinishKind.Wood);
        Place(greens,"#d7e2b2",shelter,kind:FinishKind.Leaf);
        Solid(shelter,new(w/2+.06f,.39f,.56f),new(w,.78f,.47f));
    }

    private void RebuildBench(Lot l,Node3D room)
    {
        // Reuse the outer strip of the mechanic's bench, facing the customer.
        var kit=new Joinery();
        var c=new Vector3(.77f,.88f,-1.91f);
        foreach(float s in new[]{-1,1}){
            float z=c.Z+s*.254f;
            foreach(float dx in new[]{-.279f,.279f}){
                var foot=new Vector3(c.X+dx,c.Y+.019f,z);
                kit.Plank(foot.X,c.Y+.009f,z,.063f,.018f,.06f,"#292828");
                kit.Beam(foot,foot+Vector3.Up*.492f,.019f,"#424039");
            }
            foreach(float h in new[]{.019f,.512f})
                kit.Beam(new(c.X-.28f,c.Y+h,z),new(c.X+.28f,c.Y+h,z),.019f,"#484338");
            kit.Beam(new(c.X+s*.28f,c.Y+.019f,c.Z-.255f),new(c.X+s*.28f,c.Y+.019f,c.Z+.255f),.019f);
        }
        kit.Plank(c.X,c.Y+.451f,c.Z,.52f,.11f,.47f,"#b04d35");
        kit.Beam(c+Vector3.Up*.504f,c+Vector3.Up*.547f,.052f,"#323934");
        kit.Plank(c.X,c.Y+.073f,c.Z,.53f,.076f,.491f,"#6a7268");
        kit.Beam(c+new Vector3(-.21f,.242f,0),c+new Vector3(.237f,.242f,0),.137f,"#736250",16);
        kit.Plank(c.X+.217f,c.Y+.249f,c.Z,.079f,.242f,.42f,"#364340");
        for(int j=0;j<6;j++)kit.Plank(c.X+.258f,c.Y+.167f+j*.027f,c.Z-.089f,.014f,.009f,.166f,"#aa9375");
        foreach(float dz in new[]{.046f,.143f})
            kit.Beam(c+new Vector3(.256f,.25f,dz),c+new Vector3(.268f,.25f,dz),.039f,"#151b22",12);
        Supported(l.Id,room,kit,new(.355f,-3.01f,.83f,1.49f),.88f,FinishKind.Iron);
    }

    // Small fittings remain readable on foot without spending the same
    // budget on the far side of the district. Hysteresis prevents flicker.
    private void Fittings(Joinery mesh,Node3D parent,string tint)
    {
        var m=Authored(mesh.Shape,Vector3.Zero,tint,parent,.57f,FinishKind.Iron);
        m.VisibilityRangeEnd=mobileBudget?39:58;
        m.VisibilityRangeEndMargin=4;
        m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }

    private void Relays()
    {
        var roof=lots.Single(l=>l.Id=="Pojok");
        var post=new Joinery();
        // A shallow spun dish, braces and LNB on the front parapet.
        var foot=new Vector3(roof.W-1.11f,.842f,-.094f);
        var hub=foot+Vector3.Up*.84f;
        post.Plank(foot.X,foot.Y,foot.Z,.22f,.044f,.16f);
        post.Beam(foot,hub,.036f);
        post.Beam(foot+Vector3.Left*.48f,hub,.018f);
        var axis=new Vector3(.18f,.61f,.77f).Normalized();
        var u=axis.Cross(Vector3.Up).Normalized();var v=axis.Cross(u);
        Vector3 Dish(int i,float r)=>hub+axis*(.134f*r*r)+
            (u*Cos(i*Mathf.Tau/24)+v*Sin(i*Mathf.Tau/24))*.414f*r;
        for(int i=0;i<24;i++){
            var pigment=new Color(i%6==0?"#a49880":"#bcc4bb");
            post.Shape.Tri(hub,Dish(i,.5f),Dish(i+1,.5f),pigment);
            post.Shape.Quad(Dish(i,.5f),Dish(i,1),Dish(i+1,1),Dish(i+1,.5f),pigment);
            if(i%8==0)post.Beam(Dish(i,1),hub+axis*.46f,.009f);
        }
        post.Beam(hub+axis*.42f,hub+axis*.52f,.048f,"#333633");
        Place(post,"#ded5bb",roof.Cap,kind:FinishKind.Iron);

        foreach(int index in new[]{1,3,7,9}){
            var p=poleBases[index];
            var head=Group("Penerangan",new(p.X,4.28f,p.Y));
            var fixture=new Joinery();
            var tip=new Vector3(.59f,.26f,.14f);
            fixture.Beam(Vector3.Zero,tip,.033f);
            fixture.Beam(Vector3.Down*.24f,tip*.71f,.017f);
            bool broken=elapsedDays>=30 && index==1;
            var end=tip+new Vector3(.34f,broken?-.33f:0,0);
            fixture.Beam(tip,end,.074f,"#6d7167");
            if(!broken)fixture.Plank(end.X-.16f,end.Y-.071f,end.Z,.274f,.018f,.106f,"#dfdbc7");
            else fixture.Beam(end,end-Vector3.Up*.216f,.009f,"#3e3530");
            Fittings(fixture,head,"#b5aa91");
        }
        if(elapsedDays<7)return;
        var home=lots[0];
        var cable=new Joinery();
        // Surface-run DC pair, isolated from the utility feed. Follows the corner pier.
        foreach(float x in new[]{.052f,.089f}){
            cable.Beam(new(x,1.7f,.166f),new(x,2.974f,.166f),.01f,"#372f26");
            cable.Beam(new(x,2.974f,.166f),new(x,2.974f,0),.01f,"#372f26");
        }
        cable.Plank(.103f,1.56f,.183f,.183f,.29f,.09f,"#b3ae96");
        for(int j=0;j<3;j++)cable.Plank(.055f+.052f*j,1.56f,.232f,.039f,.073f,.023f,j==0?"#a34328":"#303a36");
        Fittings(cable,home.Levels[0].near,"#d7c8a5");
    }

    private void CheckAdaptation()
    {
        Expect(harvest.Count==(elapsedDays>=7?3:0) && harvest.All(h=>
            h.outlet.Y>h.inlet.Y && h.inlet.X>0 && h.owner.Cap.GetNode<Node3D>("RainShelter")
            .ToGlobal(h.inlet).DistanceTo(h.owner.Point(h.owner.W-1,h.owner.Floors*Rise+1.861f,1-h.owner.D))<.01f),
            $"tank connections {harvest.Count} aligned and falling");
        if(outage)Expect(lots.All(l=>l.Root.GetNodeOrNull<OmniLight3D>("Pendant")?.Visible!=true),"grid disconnected");
    }
}
