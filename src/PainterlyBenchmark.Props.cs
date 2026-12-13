using Godot;
using System;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void BuildVan()
    {
        var van=Group("Van",new Vector3(-2.6f,.03f,4.65f));
        string cream="#bcb19a", dark="#4c5654", glass="#60777a";
        Box(new Vector3(0,.60f,0),new Vector3(4.55f,.38f,1.74f),dark,van);
        Box(new Vector3(-.5f,1.26f,0),new Vector3(3.46f,1.40f,1.75f),cream,van);
        Box(new Vector3(1.63f,.94f,0),new Vector3(.9f,.76f,1.73f),cream,van);
        var nose=Box(new Vector3(1.38f,1.60f,0),new Vector3(.73f,.85f,1.67f),cream,van);nose.RotationDegrees=new Vector3(0,0,-14);
        var windshield=Box(new Vector3(1.72f,1.58f,0),new Vector3(.07f,.66f,1.51f),glass,van);windshield.RotationDegrees=new Vector3(0,0,-14);
        Box(new Vector3(-.50f,1.99f,0),new Vector3(3.5f,.13f,1.72f),"#c9bea3",van);
        foreach(float z in new[]{-.89f,.89f}){
            Box(new Vector3(-.65f,1.51f,z),new Vector3(1.68f,.56f,.026f),glass,van);
            Box(new Vector3(.93f,1.49f,z),new Vector3(.67f,.55f,.032f),glass,van);
            Box(new Vector3(-.51f,.89f,z),new Vector3(3.3f,.11f,.03f),"#6f8275",van);
            Box(new Vector3(.58f,1.02f,z),new Vector3(.17f,.045f,.045f),dark,van);
            foreach(float x in new[]{-1.45f,1.24f}){
                var tire=Cylinder(new Vector3(x,.36f,z),.36f,.23f,"#343b38",van);tire.RotationDegrees=new Vector3(90,0,0);
                var hub=Cylinder(new Vector3(x,.36f,z+Math.Sign(z)*.13f),.17f,.04f,"#999b8e",van);hub.RotationDegrees=new Vector3(90,0,0);
            }
        }
        Box(new Vector3(2.09f,.72f,0),new Vector3(.06f,.3f,1.55f),dark,van);
        foreach(float z in new[]{-.59f,.59f})Box(new Vector3(2.13f,.98f,z),new Vector3(.06f,.20f,.36f),"#d7c7a2",van);
        foreach(float z in new[]{-.7f,.7f})Box(new Vector3(-.55f,2.15f,z),new Vector3(3.1f,.07f,.07f),dark,van);
        for(int i=0;i<6;i++)Box(new Vector3(-1.9f+i*.54f,2.14f,0),new Vector3(.065f,.07f,1.45f),dark,van);
        Box(new Vector3(-1.35f,2.29f,.1f),new Vector3(.82f,.31f,.8f),"#7b7861",van);
        Box(new Vector3(-.33f,2.27f,-.16f),new Vector3(.85f,.25f,.73f),"#8a7958",van);
        var logo=new Label3D{Text="S E R V I S",FontSize=44,PixelSize=.004f,Modulate=new Color("#4b655a"),OutlineSize=0,Position=new Vector3(-.65f,1.03f,.923f)};
        van.AddChild(logo);
    }
    private void BuildVegetation()
    {
        for(int i=0;i<23;i++){
            float x=R(-15,15),z=R(-11,11);
            if((Math.Abs(x)<6.3f&&z>-6.5f&&z<2.7f)||(z>2.3f&&z<7.4f))continue;
            float h=R(2.0f,4.1f);
            var tree=Group("Tree"+i,new Vector3(x,0,z));
            Cylinder(new Vector3(0,h*.39f,0),.13f,h*.78f,"#72614c",tree,.075f);
            for(int j=0;j<24;j++){
                float a=j*2.39f;
                Ball(new Vector3(MathF.Cos(a)*h*R(.11f,.30f),h*.72f+R(-.35f,.65f),MathF.Sin(a)*h*R(.11f,.30f)),
                    new Vector3(h*R(.16f,.35f),h*R(.20f,.43f),h*R(.16f,.35f)),
                    new[]{"#53674a","#6c7950","#425b45","#919161"}[j%4],tree);
            }
        }
        for(int i=0;i<190;i++){
            float x=R(-15,15),z=R(-11,11);
            if((Math.Abs(x)<5.3f&&z>-5.5f&&z<2.3f)||(z>2.3f&&z<7.3f))continue;
            for(int j=0;j<3;j++){
                var leaf=Box(new Vector3(x+R(-.12f,.12f),.12f,z+R(-.12f,.12f)),new Vector3(.055f,R(.16f,.34f),.025f),new[]{"#657a4c","#7f8c5c","#a19d6b"}[j]);
                leaf.RotationDegrees=new Vector3(R(-35,35),R(0,360),R(-35,35));
            }
        }
    }
    private void Person(string name,Vector3 pos,float h,string coat)
    {
        var p=Group(name,pos);p.RotationDegrees=new Vector3(0,-35,0);
        foreach(float x in new[]{-.09f,.09f}){
            Cylinder(new Vector3(x*h,.26f*h,0),h*.055f,h*.43f,"#4c514b",p,h*.063f);
            Ball(new Vector3(x*h,.045f*h,.04f*h),new Vector3(h*.125f,h*.08f,h*.20f),"#393f3c",p);
        }
        Ball(new Vector3(0,.64f*h,0),new Vector3(.26f*h,.36f*h,.18f*h),coat,p);
        foreach(float s in new[]{-1f,1f}){
            var arm=Cylinder(new Vector3(s*.15f*h,.60f*h,0),h*.035f,h*.30f,coat,p);arm.RotationDegrees=new Vector3(0,0,s*12);
            Ball(new Vector3(s*.18f*h,.435f*h,0),new Vector3(.075f*h,.10f*h,.07f*h),"#c0987d",p);
        }
        Cylinder(new Vector3(0,.82f*h,0),.045f*h,.09f*h,"#b99477",p);
        Ball(new Vector3(0,.91f*h,0),new Vector3(.145f*h,.18f*h,.145f*h),"#c6a489",p);
        Ball(new Vector3(0,.975f*h,-.025f*h),new Vector3(.153f*h,.11f*h,.16f*h),"#493e34",p);
        if(name=="Mother")Ball(new Vector3(0,.86f*h,-.07f*h),new Vector3(.15f*h,.22f*h,.09f*h),"#493e34",p);
        if(name=="Citra")Ball(new Vector3(0,.87f*h,-.07f*h),new Vector3(.16f*h,.25f*h,.10f*h),"#594538",p);
    }
    private void BuildUI()
    {
        var ui=new CanvasLayer();AddChild(ui);
        var panel=new ColorRect{Color=new Color("#202a26e8"),MouseFilter=Control.MouseFilterEnum.Ignore};
        ui.AddChild(panel);panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);panel.OffsetBottom=48;
        var title=new Label{Text="ARKA AND CITRA    /    KLINIK  —  DAY 01   •   OVERCAST"};
        panel.AddChild(title);title.Position=new Vector2(22,13);title.AddThemeColorOverride("font_color",new Color("#e3d6b7"));title.AddThemeFontSizeOverride("font_size",19);
        var bottom=new ColorRect{Color=new Color("#202a26ed"),MouseFilter=Control.MouseFilterEnum.Ignore};
        ui.AddChild(bottom);bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);bottom.OffsetTop=-64;
        var status=new Label{Text="MOTHER  ·  Tired       ARKA  ·  On watch       CITRA  ·  Uneasy"};
        bottom.AddChild(status);status.Position=new Vector2(22,9);status.AddThemeFontSizeOverride("font_size",18);status.AddThemeColorOverride("font_color",new Color("#ddd2b7"));
        caption=new Label{Text="P02  |  Artistic environment   •   R: roof   •   D: dialogue preview   •   Wheel: zoom"};
        bottom.AddChild(caption);caption.Position=new Vector2(22,36);caption.AddThemeFontSizeOverride("font_size",14);caption.AddThemeColorOverride("font_color",new Color("#aeb9ab"));
        dialogue=new PanelContainer{Visible=false};
        ui.AddChild(dialogue);
        dialogue.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.RightWide);
        dialogue.OffsetLeft=-355; dialogue.OffsetTop=65; dialogue.OffsetRight=-16; dialogue.OffsetBottom=-82;
        var bg=new StyleBoxFlat{BgColor=new Color("#202a26f2"),ContentMarginLeft=20,ContentMarginRight=20,ContentMarginTop=18,ContentMarginBottom=18,BorderColor=new Color("#817b65"),BorderWidthLeft=1,BorderWidthRight=1,BorderWidthTop=1,BorderWidthBottom=1};
        dialogue.AddThemeStyleboxOverride("panel",bg);
        var column=new VBoxContainer();column.AddThemeConstantOverride("separation",14);dialogue.AddChild(column);
        var speaker=new Label{Text="ARKA  /  16"};speaker.AddThemeFontSizeOverride("font_size",22);speaker.AddThemeColorOverride("font_color",new Color("#e2c69b"));column.AddChild(speaker);
        var words=new Label{Text="Bu... tempat ini terlalu sepi. Apa kita harus tetap di sini?",AutowrapMode=TextServer.AutowrapMode.WordSmart};words.AddThemeFontSizeOverride("font_size",19);column.AddChild(words);
        foreach(var line in new[]{"1. We need medicine.","2. You are right. We should leave.","3. What are you afraid of?"}){
            var label=new Label{Text=line,AutowrapMode=TextServer.AutowrapMode.WordSmart};label.AddThemeColorOverride("font_color",new Color("#ddd2b7"));column.AddChild(label);
        }
        var note=new Label{Text="Layout study only — D to close",AutowrapMode=TextServer.AutowrapMode.WordSmart};note.AddThemeFontSizeOverride("font_size",13);column.AddChild(note);
    }
    public override void _UnhandledInput(InputEvent ev)
    {
        if(ev is InputEventKey key && key.Pressed && !key.Echo && key.Keycode==Key.R)occluders.Visible=!occluders.Visible;
        if(ev is InputEventKey dialogueKey && dialogueKey.Pressed && !dialogueKey.Echo && dialogueKey.Keycode==Key.D)dialogue.Visible=!dialogue.Visible;
        if(ev is InputEventMouseButton mb && mb.Pressed){
            if(mb.ButtonIndex==MouseButton.WheelUp)camera.Size=Mathf.Clamp(camera.Size-1,10,23);
            if(mb.ButtonIndex==MouseButton.WheelDown)camera.Size=Mathf.Clamp(camera.Size+1,10,23);
        }
    }
}
