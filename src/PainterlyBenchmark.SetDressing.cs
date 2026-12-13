using Godot;
using System;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void BuildArtSetDressing()
    {
        var clinic=world.GetNode<Node3D>("Clinic");
        var soil=new Sculpt(); var litter=new Sculpt(); var ivy=new Sculpt(); var vines=new Sculpt();
        // Irregular soil boundaries with overlapping mottled edge pigment.
        foreach(var center in new[]{new Vector2(-5.5f,1.4f),new Vector2(5.8f,-1.5f),new Vector2(-7.6f,-2.8f),new Vector2(6.3f,8.4f),new Vector2(-7.7f,8.3f)}){
            for(int j=0;j<12;j++){
                var p=new Vector3(center.X+R(-.95f,.95f),.006f,center.Y+R(-.75f,.75f));
                JaggedPatch(soil,p,Vector3.Right,Vector3.Back,R(.16f,.68f),R(.13f,.51f),Shade("#9c9871"),10);
            }
        }
        // Small leaf litter, paper scraps, gravel along roadside edge.
        for(int i=0;i<360;i++){
            float x=R(-12,12),z=(i%2==0?2.65f:6.98f)+R(-.1f,.22f);
            var p=new Vector3(x,.035f,z);float a=R(0,Mathf.Tau);
            var d=new Vector3(MathF.Cos(a),0,MathF.Sin(a));
            litter.Leaf(p,p+d*R(.055f,.15f),R(.025f,.055f),Shade(i%5==0?"#b5ac8e":"#9d8a59"));
        }
        Authored(soil,Vector3.Zero,"#9f9a7c",world,.75f);
        Authored(litter,Vector3.Zero,"#b3a582",world,.6f);
        // Creepers along wall edges. Batched individually folded leaves and branching vines.
        foreach(float x in new[]{-4.36f,4.22f}){
            var p=new Vector3(x,.28f,-3.00f);
            for(int j=0;j<12;j++){
                var q=p+new Vector3(R(-.14f,.14f),.19f,R(.002f,.012f));vines.Tube(new[]{p,q},new[]{.014f,.008f},new Color("#746c4f"),5);
                for(int k=0;k<7;k++){
                    var root=p.Lerp(q,R(0,1))+new Vector3(R(-.055f,.055f),0,.02f);
                    var tip=root+new Vector3(R(-.21f,.21f),R(-.16f,.14f),R(.02f,.09f));
                    ivy.Leaf(root,tip,R(.035f,.075f),Shade("#87965e"));leafCount++;
                }
                p=q;
            }
        }
        Authored(vines,Vector3.Zero,"#7e7452",clinic,.8f);
        Authored(ivy,Vector3.Zero,"#a2ad78",clinic,.2f);
        // Old concrete entrance canopy retained as a silhouette without hiding the room.
        var entry=Group("EntranceCanopy",new Vector3(-1.0f,0,3.65f),clinic);
        foreach(float x in new[]{-.68f,.68f}){
            Box(new Vector3(x,1.32f,.40f),new Vector3(.07f,2.3f,.07f),"#6f6c57",entry,.75f);
            Box(new Vector3(x,2.43f,.1f),new Vector3(.08f,.1f,1.27f),"#655f4d",entry);
        }
        var awning=new Sculpt();
        for(int j=0;j<12;j++){
            float x=-.82f+j*.14f;
            if(j==3||j==8)continue;
            awning.Quad(new(x,2.55f,-.58f),new(x+.14f,2.53f,-.58f),new(x+.14f,2.39f,.66f),new(x,2.41f,.66f),Shade("#9a8a70"));
        }
        Authored(awning,Vector3.Zero,"#a1957b",entry,.75f);
        // Visible small items with human-scale silhouettes.
        var crates=Group("DiscardedSupplies",new Vector3(3.95f,.18f,.75f),clinic);
        for(int i=0;i<3;i++){
            float x=i*.26f;
            Box(new Vector3(x,.16f,0),new Vector3(.23f,.30f,.32f),"#887a5d",crates,.82f);
            Box(new Vector3(x,.32f,.01f),new Vector3(.24f,.025f,.33f),"#a19372",crates);
        }
        var bottles=Group("DiscardedBottles",new Vector3(2.33f,.88f,1.15f),clinic);
        for(int i=0;i<4;i++){
            float x=i*.13f-.3f;
            Cylinder(new Vector3(x,.08f,0),.036f,.15f,"#77918a",bottles,.035f);
            Cylinder(new Vector3(x,.177f,0),.018f,.046f,"#b7b19a",bottles);
        }
        // Low, irregular broken concrete edge with exposed aggregate; visible physical silhouette.
        var broken=new Sculpt();
        float[] profile={0,.13f,.06f,.23f,.12f,.29f,.16f,.23f,.08f,.18f,.09f,0};
        for(int i=0;i<profile.Length-1;i++){
            float x=1.8f+i*.16f,xx=x+.16f,ya=.51f+profile[i],yb=.51f+profile[i+1];
            broken.Quad(new(x,.49f,3.04f),new(xx,.49f,3.04f),new(xx,yb,3.04f),new(x,ya,3.04f),Shade("#b5ac93"));
            broken.Quad(new(x,ya,3.04f),new(xx,yb,3.04f),new(xx,yb,3.25f),new(x,ya,3.25f),Shade("#8c8673"));
            broken.Quad(new(x,ya,3.25f),new(xx,yb,3.25f),new(xx,.49f,3.25f),new(x,.49f,3.25f),Shade("#a49b87"));
            damageCount++;
        }
        Authored(broken,Vector3.Zero,"#b2a48c",clinic,.7f);
    }
}
