using Godot;
using System;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool materialProof;
    private int proofIndex,proofFrames;
    private static readonly string[] ProofNames=["bata","bata-normal","aspal","konblok","pasar","seng","atap"];

    // Fixed views of the built district, not isolated swatches. Keep the
    // brick lighting, lens and view identical for the normal-only control.
    private void ProofCamera(){
        int stop=proofIndex is 0 or 1 or 3?11:0;
        if(stopIndex!=stop)Arrive(stop);
        SetFirstPerson(true);
        guide.Visible=false;
        if(cameraHelp!=null)cameraHelp.Visible=false;
        camera.Fov=62;
        void Frame(float x,float y,float z,float tx,float ty,float tz){
            camera.Position=GroundAt(new(x,z),y);
            camera.LookAt(GroundAt(new(tx,tz),ty));
        }
        switch(proofIndex){
            case 0:case 1:Frame(18.12f,1.03f,481.47f,16.85f,.85f,480.87f);break;
            case 2:Frame(53.2f,.51f,480.97f,51.5f,0,480.31f);break;
            case 3:Frame(18.74f,.64f,480.16f,18.54f,0,478.86f);break;
            case 4:
                camera.Fov=68;
                Frame(55.28f,1.46f,480.28f,49.7f,1.78f,479.12f);break;
            case 5:Frame(59.7f,4.95f,476.84f,55.4f,3.67f,475.42f);break;
            case 6:Frame(55,9.6f,481,49,6.7f,475);break;
        }
        foreach(var entry in materials.Values){
            var kind=(FinishKind)entry.GetShaderParameter("surface_id").AsInt32();
            entry.SetShaderParameter("parallax",HasParallax(kind) && !(proofIndex==1 && kind==FinishKind.Brick));
        }
    }

    private void CaptureMaterials(){
        if(budgetProof){CaptureBudgetProof();return;}
        if(proofFrames++==0){ProofCamera();return;}
        if(proofFrames<3)return;
        using var image=GetViewport().GetTexture().GetImage();
        string name=ProofNames[proofIndex]+(streetRain==1?"-wet":"");
        if(image.SavePng(ReviewFile(name+".png"))!=Error.Ok)
            throw new InvalidOperationException($"Could not write {name}");
        GD.Print($"KALI_INK {name} {image.GetSize()}");
        proofFrames=0;
        proofIndex++;
        if(streetRain==1 && proofIndex==1)proofIndex++; // one dry control is sufficient
        if(proofIndex==ProofNames.Length)GetTree().Quit();
    }
}
