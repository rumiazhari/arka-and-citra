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
    private Label? mobileStick;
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
        if(!mobileMode || dt<=0 || dt>.25) return;
        mobileClock+=dt; mobileMs+=dt*1000; mobileFrames++;
        if(mobileClock<3) return;
        double mean=mobileMs/mobileFrames;
        mobileScale=NextMobileScale(mobileScale,mean);
        GetViewport().Scaling3DScale=mobileScale;
        mobileClock=mobileMs=0; mobileFrames=0;
    }
    private static float NextMobileScale(float scale,double ms) =>
        Mathf.Clamp(scale+(ms>38?-.05f:ms<34?.05f:0),.55f,1f);

    // Normalized controls keep both camera modes accessible on landscape phones.
    private void SetupMobileControls()
    {
        var layer=new CanvasLayer{Layer=20}; AddChild(layer);
        var root=new Control{MouseFilter=Control.MouseFilterEnum.Ignore}; layer.AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Label Tile(string title,float x,float y,float w,float h)
        {
            var label=new Label{Text=title,HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center,MouseFilter=Control.MouseFilterEnum.Ignore};
            label.AddThemeFontSizeOverride("font_size",24);
            label.AddThemeColorOverride("font_color",Colors.White);
            label.AddThemeColorOverride("font_shadow_color",Colors.Black);
            label.AddThemeConstantOverride("shadow_offset_x",2);
            label.AddThemeConstantOverride("shadow_offset_y",2);
            label.AddThemeStyleboxOverride("normal",new StyleBoxFlat{BgColor=new Color(.05f,.09f,.08f,.65f),CornerRadiusTopLeft=10,CornerRadiusTopRight=10,CornerRadiusBottomLeft=10,CornerRadiusBottomRight=10});
            root.AddChild(label);
            label.AnchorLeft=x; label.AnchorTop=y; label.AnchorRight=x+w; label.AnchorBottom=y+h;
            label.OffsetLeft=label.OffsetTop=label.OffsetRight=label.OffsetBottom=0;
            return label;
        }
        if(kampung)
        {
            mobileStick=Tile("MOVE",.03f,.64f,.28f,.30f);
            Tile("LOOK / DRAG",.63f,.65f,.34f,.29f);
            Tile("VIEW",.04f,.04f,.14f,.12f);
            Tile("DOOR",.21f,.04f,.14f,.12f);
            Tile("WINDOW",.38f,.04f,.14f,.12f);
            Tile("NUDGE",.55f,.04f,.14f,.12f);
            Tile("CLINIC",.72f,.04f,.14f,.12f);
            Tile("+",.84f,.22f,.12f,.13f);
            Tile("-",.84f,.37f,.12f,.13f);
        }
        else
        {
            Tile("KAMPUNG",.04f,.04f,.21f,.13f);
            Tile("ROOF",.29f,.04f,.18f,.13f);
            Tile("DIALOGUE",.51f,.04f,.23f,.13f);
        }
    }
    private static int MobileAction(Vector2 p,bool village)
    {
        if(!village && p.Y>=.04f && p.Y<=.17f)
        { if(p.X>=.04f&&p.X<=.25f)return 10; if(p.X>=.29f&&p.X<=.47f)return 11; if(p.X>=.51f&&p.X<=.74f)return 12; }
        if(!village)return 0;
        if(p.Y>=.04f&&p.Y<=.16f)
        {
            for(int i=0;i<5;i++){float left=.04f+.17f*i; if(p.X>=left&&p.X<=left+.14f)return i+1;}
        }
        if(p.X>=.84f&&p.X<=.96f){if(p.Y>=.22f&&p.Y<=.35f)return 6;if(p.Y>=.37f&&p.Y<=.50f)return 7;}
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
                else if(kampung && p.Y>.55f){
                    if(p.X<.5f && moveFinger<0){moveFinger=touch.Index;moveOrigin=p;moveStick=Vector2.Zero;}
                    else if(p.X>=.5f && lookFinger<0)lookFinger=touch.Index;
                }
            }
            GetViewport().SetInputAsHandled();
        }
        else if(ev is InputEventScreenDrag drag)
        {
            if(drag.Index==moveFinger)moveStick=MobileStick(drag.Position/size-moveOrigin);
            else if(drag.Index==lookFinger && firstPerson){
                var rel=drag.Relative/size;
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
        Check(MobileAction(new(.10f,.10f),true)==1 && MobileAction(new(.44f,.10f),true)==3,"camera and window controls");
        Check(MobileAction(new(.10f,.10f),false)==10 && MobileAction(new(.50f,.5f),true)==0,"clinic routing and empty area");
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
