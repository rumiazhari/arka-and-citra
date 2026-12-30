using Godot;
using System.Linq;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool firstPerson;
    private float lookYaw, lookPitch;
    private float isoNear;
    private Label? cameraHelp;
    private readonly System.Collections.Generic.Dictionary<MeshInstance3D,GeometryInstance3D.ShadowCastingSetting> selfShadows=new();

    private void SetupView(string[] args)
    {
        isoNear=camera.Near;
        if(checking || shot>=0 || recordVisit) return;
        var overlay=new CanvasLayer();
        AddChild(overlay);
        cameraHelp=new Label { Position=new Vector2(16,12), MouseFilter=Control.MouseFilterEnum.Ignore };
        cameraHelp.AddThemeColorOverride("font_shadow_color",Colors.Black);
        cameraHelp.AddThemeConstantOverride("shadow_offset_x",2);
        cameraHelp.AddThemeConstantOverride("shadow_offset_y",2);
        overlay.AddChild(cameraHelp);
        UpdateViewHelp();
        SetFirstPerson(true); // the only view of the game; the other remains for checks and plans
    }

    private void UpdateViewHelp()
    {
        if(cameraHelp!=null) cameraHelp.Text=firstPerson
            ? "FIRST PERSON  |  WASD / arrows · Mouse look · Esc release · Click recapture · E door · R shutter · F nudge"
            : "ISOMETRIC  |  WASD / arrows · Wheel zoom · F3 clinic · E door · R shutter · F nudge";
    }

    private void SetFirstPerson(bool enabled)
    {
        if(firstPerson==enabled)return;
        firstPerson=enabled;
        GetViewport().UseOcclusionCulling=enabled && !mobileBudget && DisplayServer.GetName()!="headless";
        if(enabled){
            // Figure faces local +Z; Camera3D looks along local -Z.
            lookYaw=walker.Rotation.Y+Mathf.Pi;
            lookPitch=0;
            bool kepala=walker.FindChild("Likeness",true,false)!=null;
            foreach(var mesh in walker.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()){
                // Everything below the neck stays in sight; the head would only be in the way.
                if(kepala && mesh.Name!="Likeness")continue;
                selfShadows[mesh]=mesh.CastShadow;
                mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
            }
            camera.Projection=Camera3D.ProjectionType.Perspective;
            camera.Fov=75;
            camera.Near=.05f;
            if(!kota)Cutaway(walker.Position,true);
        }else{
            foreach(var pair in selfShadows)pair.Key.CastShadow=pair.Value;
            selfShadows.Clear();
            camera.Projection=Camera3D.ProjectionType.Orthogonal;
            camera.Near=isoNear;
        }
        if(worldShot<0 && DisplayServer.GetName()!="headless") Input.MouseMode=enabled?Input.MouseModeEnum.Captured:Input.MouseModeEnum.Visible;
        if(kota)KotaCamera();else FrameWalk();
        UpdateViewHelp();
    }

    private Vector3 FirstPersonDirection(float forward,float right)
    {
        var basis=new Basis(Vector3.Up,lookYaw);
        return (-basis.Z*forward+basis.X*right).Normalized();
    }

    private void FirstPersonFrame()
    {
        camera.Position=RagaMata();
        camera.Rotation=new Vector3(lookPitch,lookYaw,0);if(kota)LlKamera();
    }

    private bool ViewInput(InputEvent ev)
    {
        if(ev is InputEventKey {Pressed:true,Echo:false} key){
            if(firstPerson && key.Keycode==Key.Escape){Input.MouseMode=Input.MouseModeEnum.Visible;return true;}
        }
        if(!firstPerson)return false;
        if(ev is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} && Input.MouseMode!=Input.MouseModeEnum.Captured){
            Input.MouseMode=Input.MouseModeEnum.Captured;return true;
        }
        if(ev is InputEventMouseMotion motion && Input.MouseMode==Input.MouseModeEnum.Captured){
            lookYaw=Mathf.Wrap(lookYaw-motion.ScreenRelative.X*.0025f,-Mathf.Pi,Mathf.Pi);
            lookPitch=Mathf.Clamp(lookPitch-motion.ScreenRelative.Y*.0025f,-1.48f,1.48f);
            FirstPersonFrame();
            return true;
        }
        return false;
    }

    private void CheckFirstPerson()
    {
        isoNear=camera.Near;
        var original=walker.Position;
        var home=lots[0];
        var hidden=walker.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToDictionary(m=>m,m=>m.CastShadow);
        SetFirstPerson(true);
        Expect(camera.Projection==Camera3D.ProjectionType.Perspective && camera.Position.Y>original.Y+1.3f,"first person eye-level perspective");
        Expect(lots.All(l=>l.Cap.Visible && l.Levels.All(v=>v.slab.Visible&&v.walls.Visible&&v.near.Visible&&v.fittings.Visible)) && perimeter.All(p=>p.Visible),"first person full building visibility");
        Expect(selfShadows.Count>0&&hidden.Keys.All(m=>(m.CastShadow==GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)==selfShadows.ContainsKey(m)),"first person head hidden but casts shadows");
        lookYaw=0;
        Expect(FirstPersonDirection(1,0).IsEqualApprox(Vector3.Forward)&&FirstPersonDirection(0,1).IsEqualApprox(Vector3.Right)&&Mathf.IsEqualApprox(FirstPersonDirection(1,1).Length(),1),"first person camera-relative normalized movement");
        SetFirstPerson(false);
        Expect(camera.Projection==Camera3D.ProjectionType.Orthogonal && walker.Position.IsEqualApprox(original)&&hidden.All(p=>p.Key.CastShadow==p.Value),"isometric toggle restores camera and body without teleport");
    }
}
