using Godot;
using System.Linq;
namespace ArkaAndCitra;
public partial class Bootstrap : Node3D
{
    public override void _Ready()
    {
        // Export templates disallow command-line scene overrides. Keep the review entry opt-in.
        if (OS.GetCmdlineUserArgs().Contains("--character-atlas"))
        {
            GetTree().CallDeferred("change_scene_to_file", "res://scenes/CharacterAtlas.tscn");
            return;
        }
        if (!OS.GetCmdlineUserArgs().Contains("--p00-smoke-test")) { GetTree().CallDeferred("change_scene_to_file", "res://scenes/PainterlyBenchmark.tscn"); return; }
        int failures = 0;
        void Check(bool condition, string name)
        {
            GD.Print($"P00 {(condition ? "PASS" : "FAIL")}: {name}");
            if (!condition) failures++;
        }
        Check(ProjectSettings.GetSetting("application/config/name").AsString() == "Arka and Citra", "project identity");
        Check(ProjectSettings.GetSetting("rendering/renderer/rendering_method").AsString() == "forward_plus", "Forward+ configuration");
        Check(ProjectSettings.GetSetting("application/boot_splash/image").AsString() == "res://assets/branding/splash.png", "custom splash configured");
        Check(ResourceLoader.Exists("res://assets/branding/splash.png"), "custom splash resource");
        Check(GetNodeOrNull<Camera3D>("Camera")?.Projection == Camera3D.ProjectionType.Orthogonal, "orthographic camera");
        Check(GetNodeOrNull<DirectionalLight3D>("Light") != null, "scene lighting");
        Check(GetNodeOrNull<Label>("UI/Title")?.Text == "ARKA AND CITRA", "bootstrap UI");
        GD.Print($"P00_SMOKE_RESULT:{(failures == 0 ? "PASS" : "FAIL")} failures={failures}");
        GetTree().Quit(failures == 0 ? 0 : 1);
    }
}
