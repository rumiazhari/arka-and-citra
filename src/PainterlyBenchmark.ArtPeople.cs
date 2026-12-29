using Godot;
using System;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // The clinic family uses the same procedural people as the kampung.
    private void BuildArtPerson(string name,Vector3 pos,float h,string coat)
    {
        var who=Population.Resident.All[name=="Mother"?0:name=="Arka"?1:2];
        var p=Population.Figure.Create(who with{Cm=Mathf.RoundToInt(h*100)},Population.Kit.Satchel);
        p.CollisionLayer=p.CollisionMask=0;world.AddChild(p);p.Name=name;p.Position=pos;p.RotationDegrees=new Vector3(0,-35,0);p.Pose(Population.Activity.Stand,0);
    }
}
