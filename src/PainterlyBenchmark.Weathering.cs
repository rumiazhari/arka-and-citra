using Godot;
using System;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void BuildWeathering()
    {
        var clinic=world.GetNode<Node3D>("Clinic");
        // Small irregular plaster losses and damp streaks, only on visible inner surfaces.
        for(int i=0;i<95;i++){
            float x=R(-4.5f,4.5f), y=R(.25f,2.78f);
            if(y>1.0f&&y<2.55f&&(Math.Abs(x+2.25f)<.83f||Math.Abs(x-1f)<.83f))continue;
            var patch=Box(new Vector3(x,y,-3.027f),new Vector3(R(.05f,.28f),R(.035f,.22f),.008f),i%3==0?"#776e5e":"#a39d89",clinic,.68f);
            patch.RotationDegrees=new Vector3(0,0,R(-18,18));
        }
        for(int i=0;i<64;i++){
            float z=R(-3f,3f), y=R(.25f,2.8f);
            var patch=Box(new Vector3(-4.576f,y,z),new Vector3(.009f,R(.04f,.22f),R(.05f,.33f)),i%3==0?"#796e5e":"#a09a85",clinic);
            patch.RotationDegrees=new Vector3(R(-20,20),0,0);
        }
        for(int i=0;i<105;i++){
            float x=R(-10,10),z=R(2.5f,7f);
            if(z>3.1f&&z<6.3f)continue;
            var leaf=Ball(new Vector3(x,.038f,z),new Vector3(R(.07f,.18f),.014f,R(.04f,.12f)),i%3==0?"#97774b":"#74754c");
            leaf.RotationDegrees=new Vector3(0,R(0,360),0);
        }
        for(int i=0;i<18;i++){
            float x=R(-5.1f,5.1f),z=R(-5.3f,-4.95f);
            Ball(new Vector3(x,.20f,z),new Vector3(R(.3f,.7f),R(.25f,.6f),R(.3f,.6f)),"#526748");
        }
        // Bench and scattered abandoned containers at clinic entrance.
        var bench=Group("EntranceBench",new Vector3(-4.9f,.04f,1.7f));
        Box(new Vector3(0,.47f,0),new Vector3(.45f,.09f,1.75f),"#89785a",bench);
        Box(new Vector3(-.22f,.76f,0),new Vector3(.06f,.35f,1.75f),"#8e8061",bench);
        foreach(float z in new[]{-.65f,.65f})Box(new Vector3(0,.22f,z),new Vector3(.33f,.44f,.085f),"#515e57",bench);
        var bin=Group("WasteBin",new Vector3(4.95f,0,1.58f));
        Cylinder(new Vector3(0,.35f,0),.25f,.67f,"#657568",bin,.29f);
        Cylinder(new Vector3(0,.70f,0),.30f,.06f,"#53665a",bin);
    }
}
