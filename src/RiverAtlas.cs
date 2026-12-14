using Godot;
namespace ArkaAndCitra;
public partial class RiverAtlas : PainterlyBenchmark
{
    public override void _Ready()=>AtlasStart();
    public override void _PhysicsProcess(double delta)=>AtlasPhysics((float)delta);
    public override void _Process(double delta)=>AtlasFrame((float)delta);
    public override void _UnhandledInput(InputEvent ev)=>AtlasKey(ev);
}
