using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra.Population;

public partial class CharacterAtlas
{
    private void TestPopulation()
    {
        int failures=0, builds=0, poses=0, maxVertices=0;
        float weightError=0;
        void Check(bool ok,string reason)
        {
            if(ok) return;
            failures++;
            GD.Print($"P03B FAIL {reason}");
        }
        var people=Resident.All;
        Check(people.Length>=29 && people.Select(p=>p.Name).Distinct().Count()==people.Length,"unique roster");
        Check(people[1].Age==16 && people[2].Age==7,"lead ages");
        var timer=System.Diagnostics.Stopwatch.StartNew();
        foreach(var p in people)
        {
            Check(p==people[p.Id] && p.Role.Length>0 && p.Home.Length>0 && p.Note.Length>0,p.Name);
            var texture=GD.Load<Texture2D>(p.Sheet);
            Check(texture.GetWidth()*7==texture.GetHeight()*4,p.Sheet);
            foreach(var layer in Enum.GetValues<Kit>())
            {
                var model=Figure.Create(p,layer,(Condition)((int)layer%3));
                AddChild(model);
                builds++;
                var rig=model.Rig;
                maxVertices=Math.Max(maxVertices,model.Vertices);
                Check(rig.GetBoneCount()==15 && model.Vertices>1500 && model.Agent.Height==p.Height,p.Name+" structure");
                foreach(var part in rig.GetChildren().OfType<MeshInstance3D>())
                {
                    Check(part.Skin.GetBindCount()==15 && part.GetNode(part.Skeleton)==rig,part.Name);
                    var arrays=part.Mesh.SurfaceGetArrays(0);
                    var weights=arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                    var bones=arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
                    bool valid=weights.Length==4*((ArrayMesh)part.Mesh).SurfaceGetArrayLen(0) && bones.All(b=>b>=0 && b<15);
                    for(int i=0;i<weights.Length;i+=4)
                        weightError=Math.Max(weightError,Math.Abs(weights[i]+weights[i+1]+weights[i+2]+weights[i+3]-1));
                    Check(valid,p.Name+" weights "+part.Name);
                }
                foreach(var expression in Enum.GetValues<Mood>()) model.Expression(expression);
                foreach(var clip in Enum.GetValues<Activity>())
                    for(int f=0;f<8;f++)
                    {
                        model.Pose(clip,f*.117f);
                        poses++;
                        for(int i=0;i<15;i++)
                        {
                            var transform=rig.GetBoneGlobalPose(i);
                            Check(transform.IsFinite() && transform.Origin.Y>=-.001f && transform.Origin.Y<p.Height*1.2f,
                                $"{p.Name} {clip} bone {i}");
                        }
                    }
                model.Free();
            }
        }
        GD.Print($"Max packed weight deviation {weightError}");
        Check(weightError<=1.01f/65535,"16-bit pair rounding limit");
        GD.Print($"P03B_RESULT:{(failures==0?"PASS":"FAIL")} failures={failures} builds={builds} poses={poses} max_vertices={maxVertices} test_ms={timer.ElapsedMilliseconds}");
        GetTree().Quit(failures==0?0:1);
    }
}
