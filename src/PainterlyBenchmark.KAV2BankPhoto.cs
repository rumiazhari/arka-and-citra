using Godot;
using System;
using System.Text.Json;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Standalone camera instrument valid on BOTH the untouched survey and its
    // candidate. Relies on no new art tags/IDs: coordinates, lens & eye match.
    private async void KAV2BankPhotoStart(bool images)
    {
        try{
            SetPhysicsProcess(false);SetProcess(false);LeaveHouse();SetFirstPerson(true);
            guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;
            int n=0;
            foreach(var f in new[]{
                (Name:"utara-alur",Z:223.65f,FromWest:7.45f,Target:new Vector2(-350.94f,214.9f),H:.68f),
                (Name:"selatan-jemur",Z:601.28f,FromWest:5.9f,Target:new Vector2(-374.52f,591.85f),H:.67f)}){
                // East bank arrival -> uninterrupted walking sweep to the
                // photographed standing position on an existing original bridge.
                feet=new(Kali(f.Z)+.51f,f.Z);lastBlock=new(-500,-500);StreamKota();
                var stand=new Vector2(Kali(f.Z)-25+f.FromWest,f.Z);
                var from=feet;int steps=Math.Max(1,Mathf.CeilToInt(stand.DistanceTo(from)/.26f));
                for(int k=1;k<=steps;k++){
                    var p=from.Lerp(stand,k/(float)steps);
                    if(!CanWalk(feet)||!StrideKota(p-feet)||feet.DistanceTo(p)>.003f)throw new InvalidOperationException("Bridge eye cannot be reached "+f.Name);
                    if(BlockOf(feet)!=lastBlock)StreamKota();
                }
                StreamKota();walker.Position=WalkingPoint();KotaCamera();camera.Fov=68;
                camera.LookAt(GroundAt(f.Target,f.H));
                var at=camera.Position;var dir=-camera.Basis.Z;
                GD.Print("KAV2_BANK_POSE "+JsonSerializer.Serialize(new{view=f.Name,x=at.X,y=at.Y,z=at.Z,eye=at.Y-walker.Position.Y,fx=dir.X,fy=dir.Y,fz=dir.Z,fov=camera.Fov,walked=steps,dist=from.DistanceTo(feet)}));
                if(images){
                    if(DisplayServer.GetName()=="headless")throw new InvalidOperationException("Pictures require a real rendering display");
                    // True engine draws after moving the camera. Don't use a
                    // screenshot of a stale frame or synthetic replacement.
                    for(int k=0;k<4;k++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var frame=GetViewport().GetTexture().GetImage();
                    if(frame.SavePng(ReviewFile("kav2-tepi-"+f.Name+".png"))!=Error.Ok)throw new InvalidOperationException("Cannot save "+f.Name);
                }
                n++;
            }
            GD.Print($"KAV2_BANK_CAMERAS reachable={n} rendered={(images?n:0)} matched_optics=true");GetTree().Quit();
        }catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
