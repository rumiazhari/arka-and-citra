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

    private void CheckAdaptation()
    {
        Expect(harvest.Count==(elapsedDays>=7?3:0) && harvest.All(h=>
            h.outlet.Y>h.inlet.Y && h.inlet.X>0 && h.owner.Cap.GetNode<Node3D>("RainShelter")
            .ToGlobal(h.inlet).DistanceTo(h.owner.Point(h.owner.W-1,h.owner.Floors*Rise+1.861f,1-h.owner.D))<.01f),
            $"tank connections {harvest.Count} aligned and falling");
        if(outage)Expect(lots.All(l=>l.Root.GetNodeOrNull<OmniLight3D>("Pendant")?.Visible!=true),"grid disconnected");
    }
}
