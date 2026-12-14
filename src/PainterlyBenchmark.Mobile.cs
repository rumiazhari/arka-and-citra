using Godot;
using System;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool mobileMode;
    private int moveFinger=-1, lookFinger=-1;
    private Vector2 moveOrigin, moveStick;
    private double mobileClock, mobileMs;
    private int mobileFrames;
    private float mobileScale=.8f;
    private Label? mobileView, mobileHint; private Control? mobileRoot, stickBase, stickKnob;
    private void ConfigureMobile()
    {
        Engine.MaxFps=30;
        GetViewport().Scaling3DScale=mobileScale;
        GetViewport().Msaa3D=Viewport.Msaa.Disabled;
        var env=Atmosphere;
        env.SsaoEnabled=false; env.SsilEnabled=false; env.SsrEnabled=false;
        env.VolumetricFogEnabled=false; env.SdfgiEnabled=false;
    }
    private void MobileFrame(double dt)
    {
        if(!mobileMode || dt<=0 || dt>.25) return; UpdateMobileHud();
        mobileClock+=dt; mobileMs+=dt*1000; mobileFrames++;
        if(mobileClock<3) return;
        double mean=mobileMs/mobileFrames;
        mobileScale=NextMobileScale(mobileScale,mean);
        GetViewport().Scaling3DScale=mobileScale;
        mobileClock=mobileMs=0; mobileFrames=0;
    }
    private static float NextMobileScale(float scale,double ms) =>
        Mathf.Clamp(scale+(ms>38?-.05f:ms<34?.05f:0),.55f,1f);

    // Portrait layout: shared geometry for rendering and hit testing.
    private static readonly (int action,string title,Rect2 rect)[] VillageControls = {
        (1,"View",new(.67f,.055f,.28f,.052f)),
        (5,"Clinic",new(.05f,.125f,.26f,.045f)),
        (6,"+",new(.76f,.13f,.19f,.055f)),
        (7,"−",new(.76f,.195f,.19f,.055f)),
        (2,"Door",new(.53f,.735f,.42f,.055f)),
        (3,"Window",new(.53f,.802f,.42f,.055f)),
        (4,"Nudge",new(.53f,.869f,.42f,.055f))
    };
    private static readonly (int action,string title,Rect2 rect)[] ClinicControls = {
        (10,"Kampung",new(.05f,.86f,.36f,.065f)),
        (11,"Roof",new(.43f,.86f,.24f,.065f)),
        (12,"Talk",new(.69f,.86f,.26f,.065f))
    };
    private static readonly Rect2 MoveArea = new(.025f,.70f,.48f,.25f);
    private static Rect2 FitCircle(Vector2 size,Vector2 center,float width)
    {
        float side=size.X*width;
        return new Rect2(center*size-new Vector2(side,side)/2,new Vector2(side,side));
    }
    private static StyleBoxFlat MobileStyle(string bg,string edge,int radius,int border=1)
        => new(){BgColor=new Color(bg),BorderColor=new Color(edge),BorderWidthLeft=border,BorderWidthRight=border,
            BorderWidthTop=border,BorderWidthBottom=border,CornerRadiusTopLeft=radius,CornerRadiusTopRight=radius,
            CornerRadiusBottomLeft=radius,CornerRadiusBottomRight=radius};
    private static void PlaceMobile(Control node,Rect2 rect)
    {
        node.AnchorLeft=rect.Position.X;node.AnchorTop=rect.Position.Y;
        node.AnchorRight=rect.End.X;node.AnchorBottom=rect.End.Y;
        node.OffsetLeft=node.OffsetTop=node.OffsetRight=node.OffsetBottom=0;
    }
    private void SetupMobileControls()
    {
        var layer=new CanvasLayer{Layer=20};AddChild(layer);
        var root=new Control{Name="PortraitHUD",MouseFilter=Control.MouseFilterEnum.Ignore};layer.AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);mobileRoot=root;
        var typography=new System.Collections.Generic.List<(Label node,float fraction)>();
        Label TextTile(string text,Rect2 rect,float fraction,string ink,bool panel=false,bool serif=false)
        {
            var label=new Label{Text=text,HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center,MouseFilter=Control.MouseFilterEnum.Ignore};
            if(serif)label.AddThemeFontOverride("font",display);
            label.AddThemeColorOverride("font_color",new Color(ink));
            if(panel)label.AddThemeStyleboxOverride("normal",MobileStyle("#182422db","#a9946e9c",12));
            root.AddChild(label);PlaceMobile(label,rect);typography.Add((label,fraction));return label;
        }
        var header=new Panel{MouseFilter=Control.MouseFilterEnum.Ignore};
        header.AddThemeStyleboxOverride("panel",MobileStyle("#14201de8","#aa93685e",14));
        root.AddChild(header);PlaceMobile(header,new(.035f,.037f,.93f,.078f));
        TextTile("ARKA & CITRA",new(.055f,.043f,.59f,.022f),.025f,"#d5b98a");
        TextTile(kampung?"Kampung":"Klinik",new(.055f,.064f,.59f,.044f),.059f,"#f4e5ca",false,true);
        if(!kampung)TextTile("FIELD NOTES",new(.68f,.06f,.26f,.04f),.026f,"#d5b98a");
        foreach(var item in kampung?VillageControls:ClinicControls)
        {
            var tile=TextTile(item.title,item.rect,.037f,"#f1e5ce",true);
            if(item.action==1)mobileView=tile;
        }
        if(kampung)
        {
            var basePanel=new Panel{MouseFilter=Control.MouseFilterEnum.Ignore};
            var knobPanel=new Panel{MouseFilter=Control.MouseFilterEnum.Ignore};
            root.AddChild(basePanel);root.AddChild(knobPanel);stickBase=basePanel;stickKnob=knobPanel;
            TextTile("MOVE",new(.05f,.91f,.42f,.027f),.025f,"#eadabd");
            mobileHint=TextTile("SWIPE TO LOOK",new(.12f,.675f,.76f,.03f),.028f,"#f1e5ce");
        }
        void Resize()
        {
            foreach(var (node,fraction) in typography)
                node.AddThemeFontSizeOverride("font_size",Mathf.Max(12,Mathf.RoundToInt(root.Size.X*fraction)));
            UpdateMobileHud();
        }
        root.Resized+=Resize;Resize();
    }
    private void UpdateMobileHud()
    {
        if(mobileRoot==null||mobileRoot.Size.X<=0||mobileRoot.Size.Y<=0)return;
        if(mobileView!=null)mobileView.Text=firstPerson?"Isometric":"Eye view";
        if(mobileHint!=null)mobileHint.Text=firstPerson?"SWIPE WORLD TO LOOK":"EXPLORE  ·  EYE VIEW FOR CAMERA";
        if(stickBase==null||stickKnob==null)return;
        var size=mobileRoot.Size;
        var center=new Vector2(.265f,.815f);
        var outer=FitCircle(size,center,.31f);
        stickBase.Position=outer.Position;stickBase.Size=outer.Size;
        var inner=FitCircle(size,center,.115f);
        stickKnob.Position=inner.Position+moveStick*outer.Size.X*.29f;stickKnob.Size=inner.Size;
        int outerRadius=Mathf.CeilToInt(outer.Size.X/2),innerRadius=Mathf.CeilToInt(inner.Size.X/2);
        if(stickBase.GetThemeStylebox("panel") is not StyleBoxFlat outerStyle || outerStyle.CornerRadiusTopLeft!=outerRadius)
            ((Panel)stickBase).AddThemeStyleboxOverride("panel",MobileStyle("#15211e66","#d6bd8d9c",outerRadius,2));
        if(stickKnob.GetThemeStylebox("panel") is not StyleBoxFlat innerStyle || innerStyle.CornerRadiusTopLeft!=innerRadius)
            ((Panel)stickKnob).AddThemeStyleboxOverride("panel",MobileStyle("#c5a976bd","#f4e5caaa",innerRadius,1));
    }
    private static int MobileAction(Vector2 p,bool village)
    {
        foreach(var item in village?VillageControls:ClinicControls)if(item.rect.HasPoint(p))return item.action;
        return 0;
    }
    private void MobileButton(int action)
    {
        switch(action){
            case 1:SetFirstPerson(!firstPerson);break;
            case 2:SlideDoor();break;
            case 3:Window();break;
            case 4:Nudge();break;
            case 5:if(firstPerson)SetFirstPerson(false);GetTree().SetMeta("visit",false);GetTree().ReloadCurrentScene();break;
            case 6:viewSize=Mathf.Max(6,viewSize-1);break;
            case 7:viewSize=Mathf.Min(30,viewSize+1);break;
            case 10:OpenKampung();break;
            case 11:occluders.Visible=!occluders.Visible;break;
            case 12:dialogue.Visible=!dialogue.Visible;Layout();break;
        }
    }
    private static Vector2 MobileStick(Vector2 delta) => (delta/.12f).LimitLength();
    private void ReleaseMobileTouch(int id)
    {
        if(id==moveFinger){moveFinger=-1;moveStick=Vector2.Zero;}
        if(id==lookFinger)lookFinger=-1;
    }
    public override void _Notification(int what)
    {
        if(what==NotificationApplicationFocusOut || what==NotificationApplicationPaused)
        { moveFinger=lookFinger=-1; moveStick=Vector2.Zero; }
    }
    public override void _Input(InputEvent ev)
    {
        if(!mobileMode)return;
        var size=GetViewport().GetVisibleRect().Size;
        if(size.X<=0||size.Y<=0)return;
        if(ev is InputEventScreenTouch touch)
        {
            var p=touch.Position/size;
            if(!touch.Pressed || touch.Canceled)ReleaseMobileTouch(touch.Index);
            else{
                int action=MobileAction(p,kampung);
                if(action!=0)MobileButton(action);
                else if(kampung && p.Y>.26f && p.Y<.95f){
                    if(MoveArea.HasPoint(p) && moveFinger<0){moveFinger=touch.Index;moveOrigin=p;moveStick=Vector2.Zero;}
                    else if(!MoveArea.HasPoint(p) && lookFinger<0)lookFinger=touch.Index;
                }
            }
            GetViewport().SetInputAsHandled();
        }
        else if(ev is InputEventScreenDrag drag)
        {
            if(drag.Index==moveFinger)moveStick=MobileStick((drag.Position-moveOrigin*size)/size.X);
            else if(drag.Index==lookFinger && firstPerson){
                var rel=drag.Relative/size.X;
                lookYaw=Mathf.Wrap(lookYaw-rel.X*4.5f,-Mathf.Pi,Mathf.Pi);
                lookPitch=Mathf.Clamp(lookPitch-rel.Y*3.4f,-1.48f,1.48f);
                FirstPersonFrame();
            }
            GetViewport().SetInputAsHandled();
        }
    }
    private Vector3 TouchDirection()
    {
        if(firstPerson)return FirstPersonDirection(-moveStick.Y,moveStick.X);
        var f=-camera.Basis.Z;f.Y=0;f=f.Normalized();
        return (f*-moveStick.Y+camera.Basis.X*moveStick.X).Normalized();
    }
    private void CheckMobile()
    {
        int errors=0;
        void Check(bool ok,string title){GD.Print($"MOBILE {(ok?"PASS":"FAIL")}: {title}");if(!ok)errors++;}
        Check(MobileAction(new(.80f,.08f),true)==1 && MobileAction(new(.74f,.83f),true)==3,"camera and window controls");
        Check(MobileAction(new(.20f,.89f),false)==10 && MobileAction(new(.50f,.5f),true)==0,"clinic routing and empty area");
        Check(FitCircle(new(1080,2340),new(.265f,.815f),.31f).Size.IsEqualApprox(new Vector2(334.8f,334.8f)),"portrait joystick aspect");
        Check(MobileStick(new(.5f,.5f)).Length()<=1.001f && MobileStick(Vector2.Zero)==Vector2.Zero,"joystick clamp");
        moveFinger=2;moveStick=Vector2.One;lookFinger=3;ReleaseMobileTouch(2);
        Check(moveStick==Vector2.Zero&&moveFinger==-1&&lookFinger==3,"independent touch release");ReleaseMobileTouch(3);
        Check(Mathf.IsEqualApprox(NextMobileScale(.55f,50),.55f)&&Mathf.IsEqualApprox(NextMobileScale(1,20),1)&&NextMobileScale(.8f,45)<.8f&&NextMobileScale(.8f,33)>.8f,"adaptive scale bounds");
        Check(!Atmosphere.SsaoEnabled&&!Atmosphere.SsilEnabled&&!Atmosphere.VolumetricFogEnabled && Engine.MaxFps==30,"mobile quality profile");
        SetFirstPerson(true);moveStick=new(0,-1);Check(TouchDirection().Length()>.99f,"first person movement");SetFirstPerson(false);Check(TouchDirection().Length()>.99f,"isometric movement");moveStick=Vector2.Zero;
        GD.Print($"MOBILE_SMOKE_RESULT:{(errors==0?"PASS":"FAIL")} failures={errors}");
        EndWorldRun(errors==0?0:1);
    }
}
