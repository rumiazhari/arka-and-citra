using Godot;
using System;
namespace ArkaAndCitra.Population;

public partial class CharacterAtlas
{
    private readonly PanelContainer left=new(), right=new();
    private readonly Label nameplate=new(), role=new(), note=new(), details=new(), count=new();
    private readonly TextureRect portrait=new() { ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
        CustomMinimumSize=new Vector2(214,214), SizeFlagsHorizontal=Control.SizeFlags.ShrinkCenter };
    private readonly ShaderMaterial illustration=new();
    private readonly SystemFont serif=new() { FontNames=["Georgia","Liberation Serif","DejaVu Serif"] };
    private readonly Button[] rows=new Button[Resident.All.Length];
    private readonly Button[] settings=new Button[4];
    private readonly ScrollContainer register=new() { SizeFlagsVertical=Control.SizeFlags.ExpandFill,
        HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };

    private static StyleBoxFlat Paper(string color,int x,int y) => new() {
        BgColor=new Color(color),ContentMarginLeft=x,ContentMarginRight=x,ContentMarginTop=y,ContentMarginBottom=y };
    private Label Text(Control box, Label label,string copy,int size,string color,bool title=false)
    {
        label.Text=copy;
        label.AddThemeFontSizeOverride("font_size",size);
        if(title) label.AddThemeFontOverride("font",serif);
        label.AddThemeColorOverride("font_color",new Color(color));
        box.AddChild(label);
        return label;
    }

    private static Button ActionButton(Control box,string caption,Action onClick)
    {
        var button=new Button { Text=caption,Alignment=HorizontalAlignment.Left,
            MouseDefaultCursorShape=Control.CursorShape.PointingHand,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
        button.AddThemeStyleboxOverride("normal",Paper("213331",10,6));
        button.AddThemeStyleboxOverride("hover",Paper("41534c",10,6));
        button.AddThemeStyleboxOverride("pressed",Paper("774832",10,6));
        button.AddThemeColorOverride("font_color",new Color("ede1c9"));
        button.AddThemeFontSizeOverride("font_size",14);
        button.Pressed+=onClick;
        box.AddChild(button);
        return button;
    }

    private void BuildPanel()
    {
        var ui=new CanvasLayer();
        AddChild(ui);
        VBoxContainer Panel(PanelContainer panel,bool end)
        {
            ui.AddChild(panel);
            panel.SetAnchorsAndOffsetsPreset(end?Control.LayoutPreset.RightWide:Control.LayoutPreset.LeftWide);
            if(end) panel.OffsetLeft=-314; else panel.OffsetRight=232;
            panel.AddThemeStyleboxOverride("panel",Paper(end?"142322":"101e20",18,14));
            var body=new VBoxContainer();
            body.AddThemeConstantOverride("separation",6);
            panel.AddChild(body);
            return body;
        }
        var list=Panel(left,false);
        Text(list,new Label(),"K A M P U N G    /    03",12,"edb57e");
        Text(list,new Label(),"Character Atlas",26,"f7edda",true);
        list.AddChild(register);
        var choices=new VBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
        register.AddChild(choices);
        choices.AddThemeConstantOverride("separation",2);
        foreach(var p in Resident.All)
        {
            if(p.Id is 0 or 4 or 5)
                Text(choices,new Label(),p.Id switch { 0=>"FAMILY", 4=>"ON THE ROAD", _=>"NEIGHBOURHOOD" },12,"91bcb0");
            rows[p.Id]=ActionButton(choices,$"{p.Id+1:00}     {p.Name}",()=>Select(p.Id));
        }
        var bar=new HBoxContainer();
        list.AddChild(bar);
        ActionButton(bar,"‹  Prev",()=>Step(-1));
        ActionButton(bar,"Next  ›",()=>Step(1));
        ActionButton(list,"View   /   Eye level · P02",()=>{ elevated=!elevated; Frame(); });
        ActionButton(list,"Reset rotation & zoom",()=>{ turntable.Rotation=Vector3.Zero; zoom=1; Frame(); });
        Text(list,new Label(),"Drag to turn   /   Wheel to zoom",12,"acbbb5");

        var card=Panel(right,true);
        Text(card,count,"",12,"edb57e");
        illustration.Shader=GD.Load<Shader>("res://assets/population/portrait.gdshader");
        portrait.Material=illustration;
        card.AddChild(portrait);
        Text(card,nameplate,"",30,"fff0ce",true);
        Text(card,role,"",15,"9fd0be").AutowrapMode=TextServer.AutowrapMode.WordSmart;
        Text(card,details,"",13,"dbb182").AutowrapMode=TextServer.AutowrapMode.WordSmart;
        Text(card,note,"",16,"e3ded0",true).AutowrapMode=TextServer.AutowrapMode.WordSmart;
        note.SizeFlagsVertical=Control.SizeFlags.ExpandFill;
        settings[0]=ActionButton(card,"",()=>{ mood=(Mood)(((int)mood+1)%7);actor.Expression(mood);UpdateCard(); });
        settings[1]=ActionButton(card,"",()=>{ kit=(Kit)(((int)kit+1)%4);Select(index); });
        settings[2]=ActionButton(card,"",()=>{ health=(Condition)(((int)health+1)%Enum.GetValues<Condition>().Length);Select(index); });
        settings[3]=ActionButton(card,"",()=>{ activity=(Activity)(((int)activity+1)%8);elapsed=0;UpdateCard(); });
        var play=new HBoxContainer();
        card.AddChild(play);
        ActionButton(play,"Pause / Play",()=>paused=!paused);
        ActionButton(play,"Step frame",()=>{paused=true;elapsed+=1f/30;});
    }

    private void Step(int n)
    {
        Select(index+n);
        register.EnsureControlVisible(rows[index]);
    }

    private void UpdateCard()
    {
        var p=actor.Person;
        foreach(var row in rows) row.AddThemeStyleboxOverride("normal",Paper(row==rows[index]?"884830":"213331",10,6));
        count.Text=$"N° {index+1:D2}    /    {p.Home.ToUpperInvariant()}";
        if(inspect) count.Text=original?"ORIGINAL   /   B to compare":"STUDY   /   B to compare";
        nameplate.Text=p.Name+(p.Age==0?"":$"   ·   {p.Age}");
        role.Text=p.Role;
        details.Text=$"{p.Cm} cm    /    {p.Top}   ·   {p.Bottom}   ·   {(p.Sandals?"Sandals":"Shoes")}";
        note.Text=p.Note;
        portrait.Texture=GD.Load<Texture2D>(p.Sheet);
        illustration.SetShaderParameter("tile",new Vector2(p.Id%4,(int)mood));
        Figure.ApplyCondition(illustration,health);
        illustration.SetShaderParameter("kit",(int)kit);
        settings[0].Text=$"Expression     /     {mood}    ›";
        settings[1].Text=$"Layer                /     {kit}    ›";
        settings[2].Text=$"Condition       /     {health}    ›";
        settings[3].Text=$"Motion            /     {activity}    ›";
    }

    public override void _UnhandledInput(InputEvent ev)
    {
        if(capture || motion || benchmark) return;
        if(ev is InputEventKey { Pressed:true } key)
        {
            if(inspect)
            {
                if(key.Keycode==Key.B && !key.Echo) { original=!original; Select(0); }
                return;
            }
            if(key.Keycode==Key.Left) Step(-1);
            if(key.Keycode==Key.Right) Step(1);
        }
        if(ev is InputEventMouseMotion drag && drag.ButtonMask.HasFlag(MouseButtonMask.Left))
            turntable.RotateY(drag.Relative.X*.012f);
        if(ev is InputEventMouseButton { Pressed:true } wheel)
        {
            if(wheel.ButtonIndex==MouseButton.WheelUp) zoom=Mathf.Max(.34f,zoom-.08f);
            if(wheel.ButtonIndex==MouseButton.WheelDown) zoom=Mathf.Min(1.5f,zoom+.08f);
            Frame();
        }
    }
}
