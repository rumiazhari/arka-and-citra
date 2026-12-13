using Godot;
using System;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void BuildArtVan()
    {
        var van=Group("Van",new Vector3(-2.6f,.03f,4.65f));
        string cream="#bcb19a", dark="#4c5654", glass="#5b7174";
        var hull=new Sculpt();
        hull.LoftX(new[]{-2.40f,-2.30f,-1.95f,.66f,1.30f,1.74f,2.15f,2.25f},
            new[]{.62f,.42f,.42f,.42f,.42f,.45f,.55f,.64f},
            new[]{1.68f,1.94f,2.02f,2.02f,1.91f,1.48f,1.10f,.98f},
            new[]{.76f,.90f,.92f,.92f,.88f,.88f,.84f,.75f},Colors.White);
        Authored(hull,Vector3.Zero,cream,van,.7f);
        // Broad curved front glazing, side panels, weathered rubber and lamp assemblies.
        var wind=new Sculpt();
        wind.Quad(new(1.365f,1.89f,-.69f),new(1.365f,1.89f,.69f),new(1.76f,1.45f,.77f),new(1.76f,1.45f,-.77f),Colors.White);
        Authored(wind,Vector3.Zero,glass,van,.22f);
        foreach(float s in new[]{-1f,1f}){
            float z=s*.929f;
            var window=new Sculpt();
            window.Quad(new(-2.10f,1.20f,z),new(-.28f,1.20f,z),new(-.28f,1.79f,z),new(-2.10f,1.79f,z),Colors.White);
            window.Quad(new(.1f,1.20f,z),new(.85f,1.20f,z),new(1.31f,1.49f,s*.882f),new(.1f,1.80f,z),new Color("#b8c6c4"));
            Authored(window,Vector3.Zero,glass,van,.3f);
            for(int j=0;j<3;j++)Box(new Vector3(-2.10f+j*.91f,1.50f,z+s*.012f),new Vector3(.042f,.61f,.04f),dark,van);
            Box(new Vector3(-.52f,.93f,z),new Vector3(3.46f,.09f,.026f),"#8c7958",van,.8f);
            Box(new Vector3(-.08f,1.15f,z),new Vector3(.15f,.04f,.06f),dark,van);
            Box(new Vector3(.99f,1.12f,z),new Vector3(.16f,.045f,.05f),dark,van);
            Box(new Vector3(1.28f,1.48f,s*1.02f),new Vector3(.17f,.25f,.12f),"#46514e",van);
            foreach(float x in new[]{-1.51f,1.35f}){
                var t=Cylinder(new Vector3(x,.38f,s*.89f),.39f,.27f,"#303632",van);t.RotationDegrees=new Vector3(90,0,0);
                var hub=Cylinder(new Vector3(x,.38f,s*1.04f),.22f,.04f,"#98998a",van);hub.RotationDegrees=new Vector3(90,0,0);
                for(int k=0;k<6;k++){
                    float a=k*Mathf.Tau/6;var lug=Ball(new Vector3(x+.12f*MathF.Cos(a),.38f+.12f*MathF.Sin(a),s*1.065f),new Vector3(.04f,.04f,.02f),"#4c5049",van);
                }
            }
        }
        Box(new Vector3(2.25f,.72f,0),new Vector3(.14f,.21f,1.56f),dark,van);
        Box(new Vector3(2.20f,.96f,0),new Vector3(.04f,.18f,.77f),"#414741",van);
        foreach(float z in new[]{-.61f,.61f})Box(new Vector3(2.20f,1.0f,z),new Vector3(.04f,.20f,.32f),"#c9c2a5",van);
        foreach(float z in new[]{-.69f,.69f})Box(new Vector3(-.63f,2.13f,z),new Vector3(3.05f,.07f,.07f),dark,van);
        for(int j=0;j<7;j++)Box(new Vector3(-1.98f+j*.46f,2.13f,0),new Vector3(.065f,.07f,1.41f),dark,van);
        // Irregular soft bundles with straps rather than rectangular crates.
        for(int b=0;b<3;b++){
            float x=-1.65f+b*.78f;var bag=new Sculpt();
            bag.LoftX(new[]{x-.35f,x-.25f,x+.16f,x+.32f},new[]{2.18f,2.16f,2.16f,2.18f},new[]{2.34f,2.53f,2.49f,2.32f},new[]{.34f,.44f,.41f,.28f},Colors.White);
            Authored(bag,Vector3.Zero,new[]{"#7d7961","#938067","#777e62"}[b],van,.7f);
            Box(new Vector3(x,2.48f,0),new Vector3(.045f,.028f,.88f),"#444941",van);
        }
        var logo=new Label3D{Text="S E R V I S",FontSize=44,PixelSize=.004f,Modulate=new Color("#536e62"),OutlineSize=0,Position=new Vector3(-.88f,1.07f,.951f)};van.AddChild(logo);
        // irregular paint chips on visible side, each with hand-shaped perimeter.
        var rust=new Sculpt();
        for(int i=0;i<90;i++){
            float x=R(-2.15f,.65f),y=R(.56f,1.10f);
            JaggedPatch(rust,new Vector3(x,y,.938f),Vector3.Right,Vector3.Up,R(.025f,.12f),R(.015f,.06f),Shade("#a17c57"),6);
        }
        Authored(rust,Vector3.Zero,"#a58d72",van,.6f);
    }
    private void JaggedPatch(Sculpt mesh,Vector3 p,Vector3 u,Vector3 v,float w,float h,Color c,int n=8)
    {
        var outline=new Vector3[n];
        for(int i=0;i<n;i++){
            float a=i*Mathf.Tau/n;
            outline[i]=p+u*(MathF.Cos(a)*w*R(.62f,1.25f))+v*(MathF.Sin(a)*h*R(.62f,1.25f));
        }
        for(int i=0;i<n;i++)mesh.Tri(p,outline[i],outline[(i+1)%n],c);
    }
    private void BuildArtDamage()
    {
        var clinic=world.GetNode<Node3D>("Clinic");
        var damage=new Sculpt();var masonry=new Sculpt();var rubble=new Sculpt();
        // Clusters of irregular plaster delamination exposing individual masonry courses.
        foreach(var spot in new[]{new Vector2(-3.8f,.85f),new Vector2(-.75f,2.05f),new Vector2(3.35f,.85f),new Vector2(3.75f,2.2f)}){
            JaggedPatch(damage,new Vector3(spot.X,spot.Y,-3.024f),Vector3.Right,Vector3.Up,.58f,.46f,new Color("#b6a28b"),11);damageCount++;
            for(int row=-2;row<=2;row++)for(int col=-2;col<=2;col++){
                float x=spot.X+col*.20f+(row%2)*.10f,y=spot.Y+row*.15f;
                if(MathF.Pow((x-spot.X)/.54f,2)+MathF.Pow((y-spot.Y)/.41f,2)>1)continue;
                JaggedPatch(masonry,new Vector3(x,y,-3.016f),Vector3.Right,Vector3.Up,.086f,.057f,Shade("#ab7756"),6);damageCount++;
            }
        }
        // Left wall with water streaks and peeling paint, variable edge widths.
        for(int i=0;i<42;i++){
            float z=R(-2.9f,1.22f),y=R(.4f,2.78f);
            JaggedPatch(damage,new Vector3(-4.573f,y,z),Vector3.Forward,Vector3.Up,R(.035f,.21f),R(.045f,.36f),Shade(i%3==0?"#8b8b72":"#c0b8a2"),7);damageCount++;
        }
        // Branching cracks represented as continuous tapered strips, not scattered bars.
        for(int n=0;n<7;n++){
            var p=new Vector3(R(-4.5f,4.5f),.022f,R(2.75f,6.9f));
            for(int j=0;j<8;j++){
                var q=p+new Vector3(R(.08f,.30f),0,R(-.20f,.25f));
                Vector3 side=(q-p).Cross(Vector3.Up).Normalized()*R(.009f,.016f);
                rubble.Quad(p-side,p+side,q+side*.4f,q-side*.4f,new Color("#545751"));p=q;damageCount++;
            }
        }
        Authored(damage,Vector3.Zero,"#aaa08c",clinic,.78f);
        Authored(masonry,Vector3.Zero,"#c2a28b",clinic,.63f);
        Authored(rubble,Vector3.Zero,"#74776e",world,.45f);
        // Ragged broken glazing: triangular residual shards with gaps.
        var shards=new Sculpt();var frame=new Sculpt();
        var origin=new Vector3(1f,1.85f,-3.005f);
        for(int j=0;j<13;j++){
            float x=R(-.72f,.72f),y=R(-.59f,.59f);
            if(MathF.Abs(x)<.40f&&MathF.Abs(y)<.31f)continue;
            shards.Tri(origin+new Vector3(x,y,0),origin+new Vector3(x+R(-.10f,.10f),y+R(-.12f,.12f),0),origin+new Vector3(x*.55f,y*.55f,0),Shade("#a5bbb7"));
        }
        Authored(shards,Vector3.Zero,"#7c9695",clinic,.2f);
        // Draped fabric on examination bed, with uneven folded edge.
        var cloth=new Sculpt();
        for(int x=0;x<12;x++)for(int z=0;z<8;z++){
            Vector3 Point(int i,int k){
                float xx=-2.48f+i*.115f,zz=-.68f+k*.106f;
                float drop=(k==8?.13f:0)+(i==12?.035f:0);
                return new Vector3(xx,.984f+MathF.Sin(i*1.1f+k*.66f)*.016f-drop,zz);
            }
            cloth.Quad(Point(x,z),Point(x+1,z),Point(x+1,z+1),Point(x,z+1),Shade("#c9c2aa",.1f));
        }
        Authored(cloth,Vector3.Zero,"#e2d8bd",clinic,.55f);
        // Fallen masonry fragments along the damaged wall base.
        var chunks=new Sculpt();
        for(int j=0;j<45;j++){
            float x=R(-4.25f,4.25f),z=R(-3.01f,-2.74f),r=R(.035f,.105f);
            var p=new Vector3(x,.225f,z); var t=p+Vector3.Up*r*.9f;
            for(int k=0;k<5;k++){
                float a=k*Mathf.Tau/5,b=(k+1)*Mathf.Tau/5;
                chunks.Tri(t,p+new Vector3(MathF.Cos(a)*r,0,MathF.Sin(a)*r),p+new Vector3(MathF.Cos(b)*r,0,MathF.Sin(b)*r),Shade("#baa88d"));
            }
        }
        Authored(chunks,Vector3.Zero,"#b3a28a",clinic,.75f);
    }
}
