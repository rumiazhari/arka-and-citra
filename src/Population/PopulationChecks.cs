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
        Select(0);
        Step(-1);
        Check(index==Resident.All.Length-1 && nameplate.Text.Contains(actor.Person.Name),"roster wrap");
        Step(1);
        foreach(var button in settings) button.EmitSignal(BaseButton.SignalName.Pressed);
        Check(actor.Outfit==Kit.Satchel && actor.Health==Condition.Worn && activity==Activity.Walk &&
            illustration.GetShaderParameter("tile").AsVector2()==new Vector2(0,1),"preview selectors");
        using var wheel=new InputEventMouseButton { Pressed=true, ButtonIndex=MouseButton.WheelUp };
        float before=camera.Size;
        _UnhandledInput(wheel);
        Check(camera.Size<before,"atlas zoom");
        using var drag=new InputEventMouseMotion { Relative=new Vector2(100,0), ButtonMask=MouseButtonMask.Left };
        _UnhandledInput(drag);
        Check(Mathf.Abs(turntable.Rotation.Y)>1,"turntable drag");
        var people=Resident.All;
        Check(people.Length>=29 && people.Select(p=>p.Name).Distinct().Count()==people.Length,"unique roster");
        Check(people[1].Age==16 && people[2].Age==7,"lead ages");
        Check(people.Take(4).All(p=>p.Home=="Family") && people[3].Top==Shirt.Jacket &&
            people[4].Home=="On the road" && people[4].Role.Contains("Optional"),"opening family and road companion");
        var conditions=Enum.GetValues<Condition>();
        for(int i=0;i<conditions.Length;i++)
        {
            var expected=conditions[(i+1)%conditions.Length];
            var face=(ShaderMaterial)actor.Rig.GetNode<MeshInstance3D>("Likeness").MaterialOverride;
            Check(actor.Health==expected && health==expected,"condition selector cycle");
            foreach(var state in conditions.Skip(1))
            {
                string parameter=state==Condition.Bandaged ? "bandage" : state.ToString().ToLowerInvariant();
                Check(illustration.GetShaderParameter(parameter).AsBool()==(state==expected) &&
                    face.GetShaderParameter(parameter).AsBool()==(state==expected),"portrait and face "+parameter);
            }
            settings[2].EmitSignal(BaseButton.SignalName.Pressed);
        }
        var study=Figure.KulsumStudy();
        AddChild(study);
        var asset=study.Rig.GetNode<MeshInstance3D>("KulsumStudy");
        var surface=asset.Mesh.SurfaceGetArrays(0);
        var indices=surface[(int)Mesh.ArrayType.Bones].AsInt32Array();
        var influence=surface[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        var positions=surface[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var uv=surface[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var triangles=surface[(int)Mesh.ArrayType.Index].AsInt32Array();
        Check(uv.Length==positions.Length && uv.All(p=>p.IsFinite()) &&
            triangles.Length>0 && triangles.Length%3==0 && triangles.All(i=>i>=0 && i<positions.Length),
            "Kulsum pigment coordinates and triangle references");
        Check(indices.Length==influence.Length && influence.All(w=>w is >=0 and <=1) &&
            asset.Skin.GetBindCount()==15 && indices.All(b=>b>=0 && b<15) &&
            positions.Length*4==influence.Length && positions.All(p=>p.IsFinite()),"Kulsum study topology and bindings");
        for(int i=0;i<influence.Length;i+=4)
            weightError=Math.Max(weightError,Math.Abs(influence[i]+influence[i+1]-1));
        var palette=new Transform3D[15];
        float floor=float.MaxValue;
        foreach(var clip in Enum.GetValues<Activity>())
            for(int i=0;i<30;i++)
            {
                study.Pose(clip,i/30f);
                for(int j=0;j<15;j++)
                {
                    palette[j]=study.Rig.GetBoneGlobalPose(asset.Skin.GetBindBone(j))*asset.Skin.GetBindPose(j);
                    Check(palette[j].IsFinite(),"Kulsum joint pose");
                }
                // Exercise both packed influences in posed space, including the soles.
                if(i%5!=0) continue;
                float sole=float.MaxValue;
                for(int v=0;v<positions.Length;v++)
                {
                    int k=4*v;
                    var point=(palette[indices[k]]*positions[v])*influence[k]+
                        (palette[indices[k+1]]*positions[v])*influence[k+1];
                    sole=Math.Min(sole,point.Y);
                }
                floor=Math.Min(floor,sole);
                Check(float.IsFinite(sole) && Math.Abs(sole)<.025f,$"Kulsum {clip} sole {sole}");

            }
        GD.Print($"KULSUM_STUDY vertices={positions.Length} triangles={triangles.Length/3} lowest_m={floor:F4}");
        study.Free();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        foreach(var p in people)
        {
            Check(p==people[p.Id] && p.Role.Length>0 && p.Home.Length>0 && p.Note.Length>0,p.Name);
            var texture=GD.Load<Texture2D>(p.Sheet);
            Check(texture.GetWidth()*7==texture.GetHeight()*4,p.Sheet);
            foreach(var layer in Enum.GetValues<Kit>())
            {
                var model=Figure.Create(p,layer,(Condition)((p.Id+(int)layer)%conditions.Length));
                AddChild(model);
                builds++;
                var rig=model.Rig;
                maxVertices=Math.Max(maxVertices,model.Vertices);
                Check(rig.GetBoneCount()==15 && model.Vertices>1500 && model.Agent.Height==p.Height,p.Name+" structure");
                var skull=rig.GetBoneGlobalRest(rig.FindBone("Head")).Origin.Y;
                var pelvis=rig.GetBoneGlobalRest(rig.FindBone("Hips")).Origin.Y;
                Check(skull/p.Height is >.77f and <.89f && pelvis/p.Height is >.46f and <.53f,
                    p.Name+" anatomical landmarks");
                Check(model.GetChild<CollisionShape3D>(0).Shape is CapsuleShape3D capsule &&
                    Mathf.IsEqualApprox(capsule.Height,p.Height) && Mathf.IsEqualApprox(capsule.Radius,model.Agent.Radius),
                    p.Name+" clearance");
                foreach(var part in rig.GetChildren().OfType<MeshInstance3D>())
                {
                    if(part.Name=="Drape")
                    {
                        // Cloth hangs from the leg joints in the vertex stage, not from weights.
                        var pose=((ShaderMaterial)part.MaterialOverride).GetShaderParameter("kaki").AsVector4Array();
                        Check(pose.Length==8 && pose.All(v=>v.IsFinite()) && model.Lapisan.Count is 1 or 2,p.Name+" drape joints");
                        continue;
                    }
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
        // CPU sampling only. Exclude assembly, GPU rendering, physics and pathfinding.
        var crowd=people.Select(p=>Figure.Create(p)).ToArray();
        foreach(var person in crowd) AddChild(person);
        var samples=new double[120];
        var clock=new System.Diagnostics.Stopwatch();
        for(int frame=0;frame<samples.Length;frame++)
        {
            clock.Restart();
            foreach(var person in crowd)
                person.Pose((Activity)(person.Person.Id%8),frame/60f);
            samples[frame]=clock.Elapsed.TotalMilliseconds;
        }
        Array.Sort(samples);
        GD.Print($"P03B_CPU_POSE actors={crowd.Length} samples=120 median_ms={samples[59]:F3} p95_ms={samples[113]:F3}");
        foreach(var person in crowd) person.Free();
        // Release temporary resource wrappers before Godot tears down the test renderer.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GD.Print($"Max packed weight deviation {weightError}");
        Check(weightError<=1.01f/65535,"16-bit pair rounding limit");
        GD.Print($"P03B_RESULT:{(failures==0?"PASS":"FAIL")} failures={failures} builds={builds} poses={poses} max_vertices={maxVertices} test_ms={timer.ElapsedMilliseconds}");
        GetTree().Quit(failures==0?0:1);
    }
}
