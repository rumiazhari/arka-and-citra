using Godot;
namespace ArkaAndCitra.Population;
public partial class CharacterAtlas
{
    private bool benchmark, inspect, original;
    private int shot;
    private static readonly (string Name,float Angle,float Size,float Focus,Activity Clip)[] Views =
    [
        ("before",0,1.18f,.5f,Activity.Stand),("front",0,1.18f,.5f,Activity.Stand),
        ("face",10,.225f,.914f,Activity.Stand),("profile",90,1.18f,.5f,Activity.Stand),
        ("rear",180,1.18f,.5f,Activity.Stand),("quarter",-35,1.18f,.5f,Activity.Stand),
        ("clothing",8,.58f,.643f,Activity.Stand),("walk",43,1.22f,.5f,Activity.Walk),
        ("sit",65,1.12f,.42f,Activity.Sit),("crouch",-58,1.1f,.41f,Activity.Crouch),
        ("carry",35,1.15f,.5f,Activity.Carry)
    ];

    private void SetupStudy()
    {
        var view=Views[shot];
        left.Hide();
        activity=view.Clip;
        elapsed=activity==Activity.Stand ? 0 : .31f;
        settings[0].GetParent<Control>().GetChild<Control>(-1).Hide();
        foreach(var button in settings) button.Hide();
        count.Text="KULSUM    /    "+view.Name.ToUpperInvariant();
        turntable.RotationDegrees=new Vector3(0,view.Angle,0);
        actor.Pose(activity,elapsed);
        camera.Size=view.Size*actor.Person.Height;
        camera.Rotation=Vector3.Zero;
        camera.Position=new Vector3(right.Size.X*camera.Size/(2*GetViewport().GetVisibleRect().Size.Y),
            view.Focus*actor.Person.Height,10);
    }

    private void CaptureStudy()
    {
        if(++reviewFrame<4) return;
        reviewFrame=0;
        using var frame=GetViewport().GetTexture().GetImage();
        var name=Views[shot].Name;
        if(frame.SavePng($"user://kulsum-{name}.png")!=Error.Ok){GetTree().Quit(1);return;}
        GD.Print("KULSUM_FRAME "+name);
        if(++shot==Views.Length){GetTree().Quit();return;}
        Select(0);
        SetupStudy();
    }
}
