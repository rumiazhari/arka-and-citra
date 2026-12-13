using Godot;
using System;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static StandardMaterial3D Limewash() => new()
    {
        AlbedoTexture = GD.Load<Texture2D>("res://assets/clinic/lime.webp"),
        RoughnessTexture = GD.Load<Texture2D>("res://assets/clinic/rough.webp"),
        Uv1Triplanar = true, Uv1WorldTriplanar = true,
        Uv1Scale = Vector3.One * .32f, AlbedoColor = new Color("#dbcebb")
    };

    private void Rupture(Node3D clinic)
    {
        // The surviving pier steps down to a breach. Courses have
        // split ends, with mortar recessed behind the fired faces.
        var bricks = new Sculpt();
        var iron = new Sculpt();
        for(int row=0;row<17;row++)
        {
            float y=.2f+row*.17f;
            int count = row<3 ? 6 : row<6 ? 4 : row<10 ? 2 : 1;
            Box(new(-4.7f,y+.085f,1.29f+count*.163f-.09f),new(.185f,.17f,count*.326f-.18f),"#716854",clinic);
            for(int i=0;i<count;i++)
            {
                float a=1.29f+i*.326f, b=a+.322f;
                if(i==count-1 && row>=3) b-=R(.02f,.14f);
                var c=Shade(row<4?"#819384":"#bc7957",.22f);
                Vector3 P(float z,float dy,float dx)=>new(-4.7f+dx,y+dy,z);
                float end=b-R(.01f,.06f);
                foreach(float x in new[]{-.115f,.115f})
                    bricks.Quad(P(a,0,x),P(b,0,x),P(end,.16f,x),P(a,.16f,x),c);
                bricks.Quad(P(a,.16f,-.115f),P(end,.16f,-.115f),P(end,.16f,.115f),P(a,.16f,.115f),c.Lightened(.22f));
                bricks.Quad(P(b,0,-.115f),P(b,0,.115f),P(end,.16f,.115f),P(end,.16f,-.115f),c.Darkened(.26f));
            }
        }
        for(int j=0;j<3;j++){
            float z=2.02f+j*.38f;
            iron.Tube(new Vector3[]{new(-4.7f,.62f,z),new(-4.69f,1.25f,z),new(-4.54f,1.51f,z+.14f)},new[]{.016f,.015f,.012f},Colors.White);
        }
        for(int i=0;i<22;i++){
            float x=R(-4.55f,-3.25f),z=R(1.45f,2.91f);
            var chip=new Sculpt();
            chip.LoftX(new[]{-.14f,.06f,.13f},new[]{0f,0,0},new[]{.11f,.14f,.06f},new[]{.07f,.1f,.06f},Colors.White);
            Authored(chip,new(x,.20f,z),i%3==0?"#c7b694":"#995841",clinic).RotateY(R(-3,3));
        }
        Authored(bricks,Vector3.Zero,"#e4b69e",clinic);
        Authored(iron,Vector3.Zero,"#744435",clinic);
    }

    private void RoofSheets(Node3D roof)
    {
        var tin=new Sculpt();
        for(int side=-1;side<=1;side+=2)
        for(int bay=0;bay<12;bay++){
            float x=-5.04f+bay*.84f;
            var c=Shade(bay%5==0?"#995c43":"#78918c");
            Vector3 Point(int i,float t)=>new(x+i*.035f,4.18f-t*.29f+(i%4==1?.045f:0),side*t);
            for(int i=0;i<24;i++){
                float edge=side==1 && bay==1 ? R(1.4f,2.2f):3.65f;
                tin.Quad(Point(i,0),Point(i+1,0),Point(i+1,edge),Point(i,edge),c);
            }
            if(bay%2==0)tin.Tube(new Vector3[]{new(x,4.12f,0),new(x,3.08f,side*3.6f)},new[]{.075f,.065f},new Color("#73523c"),4);
        }
        tin.Tube(new[]{new Vector3(-5.1f,4.2f,0),new Vector3(5.1f,4.2f,0)},new[]{.105f,.105f},Colors.White);
        foreach(float x in new[]{-4.7f,4.7f})
            tin.Tri(new(x,3.1f,-3.25f),new(x,4.16f,0),new(x,3.1f,3.25f),new Color("#dec39a"));
        Authored(tin,Vector3.Zero,"#a6a499",roof);
    }

    private void Triage(Node3D clinic)
    {
        var frame=new Sculpt();
        var linen=new Sculpt();
        var rail=new Vector3[]{new(-3.5f,2.29f,-3),new(-3.5f,2.29f,.57f),new(-3.38f,2.29f,.69f),new(-1.8f,2.29f,.69f)};
        frame.Tube(rail,new[]{.024f,.024f,.024f,.024f},Colors.White);
        frame.Tube(new[]{rail[^1],new Vector3(-1.8f,.2f,.69f)},new[]{.026f,.032f},Colors.White);
        Vector3 Fold(int i,int k){
            float t=k/12f;
            return new(-3.5f+.079f*MathF.Sin(i*.87f+t)+t*t*.075f,2.27f-t*(1.79f+.05f*MathF.Cos(i*.32f)),.52f-i*(.032f+.009f*t));
        }
        for(int i=0;i<47;i++)
        for(int k=0;k<12;k++)
            linen.Quad(Fold(i,k),Fold(i+1,k),Fold(i+1,k+1),Fold(i,k+1),new Color(k==10?"#396e69":"#aad6c2").Darkened(.13f+.12f*MathF.Sin(i*.87f)));
        Authored(frame,Vector3.Zero,"#69766c",clinic);
        Authored(linen,Vector3.Zero,"#8bb4a6",clinic);
        var bottles=new Sculpt();
        for(int i=0;i<12;i++){
            float x=3.13f+i%4*.12f, y=.26f+i/4*.39f;
            Vector3 P(float h)=>new(x,y+h,-2.3f);
            bottles.Tube(new[]{P(0),P(.14f),P(.17f),P(.22f)},new[]{.046f,.046f,.022f,.022f},new Color("#8e502c"));
            bottles.Tube(new[]{P(.04f),P(.12f)},new[]{.048f,.048f},Colors.White);
        }
        Authored(bottles,Vector3.Zero,"#ddb782",clinic);
    }
}
