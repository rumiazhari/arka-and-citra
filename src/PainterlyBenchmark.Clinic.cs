using Godot;
using System;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private Node3D Group(string name, Vector3 pos, Node3D? parent=null)
    {
        var n=new Node3D{Name=name,Position=pos};(parent??world).AddChild(n);return n;
    }
    private void BuildTerrain()
    {
        Box(new Vector3(0,-.22f,0),new Vector3(33,.4f,29),"#777d5e",wear:.85f);
        Box(new Vector3(0,-.015f,4.8f),new Vector3(33,.055f,4.5f),"#565c59",wear:.8f);
        Box(new Vector3(0,.023f,2.48f),new Vector3(33,.08f,.25f),"#9a9a83");
        Box(new Vector3(0,.023f,7.12f),new Vector3(33,.08f,.25f),"#9a9a83");
        for(int i=-10;i<=10;i++)Box(new Vector3(i*1.6f,.026f,4.8f),new Vector3(.88f,.012f,.065f),"#b7ad86",wear:.8f);
        for(int i=0;i<35;i++){
            float x=R(-15,15),z=R(2.65f,6.9f);
            var crack=Box(new Vector3(x,.026f,z),new Vector3(R(.15f,.8f),.012f,R(.012f,.04f)),"#434a46");
            crack.RotationDegrees=new Vector3(0,R(0,180),0);
        }
        for(int i=0;i<75;i++){
            float x=R(-15,15),z=R(-12,12);
            if((Math.Abs(x)<5.5f&&z>-5.5f&&z<2.5f)||(z>2.3f&&z<7.3f))continue;
            var p=Ball(new Vector3(x,.025f,z),new Vector3(R(.15f,.65f),R(.03f,.1f),R(.15f,.5f)),"#a4997f");
            p.RotationDegrees=new Vector3(0,R(0,360),0);
        }
    }
    private void BuildClinic()
    {
        var clinic=Group("Clinic",new Vector3(0,0,-1.8f));
        Box(new Vector3(0,.02f,0),new Vector3(9.7f,.18f,6.6f),"#777b70",clinic);
        Box(new Vector3(0,.13f,0),new Vector3(9.4f,.10f,6.3f),"#a49c83",clinic);
        for(int x=0;x<18;x++)for(int z=0;z<12;z++)
            Box(new Vector3(-4.45f+x*.52f,.188f,-2.9f+z*.52f),new Vector3(.502f,.022f,.502f),(x==1||z==1||x==16||z==10)?"#547974":((x+z)%7==0)?"#8f8c76":"#b2aa93",clinic,.65f);
        string plaster="#b0a894",lower="#79877e",trim="#6d756c";
        var wash=Limewash();
        // Walls on the far side stay tall; the camera-facing sides can be toggled.
        void Wall(float x,float z,float w,float d,float h,Node3D parent)
        {
            var shell=Box(new Vector3(x,.2f+h/2,z),new Vector3(w,h,d),plaster,parent,.65f);
            shell.MaterialOverride=wash;
            Box(new Vector3(x,.51f,z),new Vector3(w+.015f,.62f,d+.015f),lower,parent,.6f);
            Box(new Vector3(x,.22f,z),new Vector3(w+.025f,.1f,d+.025f),trim,parent);
        }
        // Back wall segmented around two glazed windows.
        Wall(-3.85f,-3.15f,1.7f,.22f,2.9f,clinic);
        Wall(-.6f,-3.15f,1.6f,.22f,2.9f,clinic);
        Wall(3.25f,-3.15f,2.9f,.22f,2.9f,clinic);
        foreach(float x in new[]{-2.2f,1.0f}){
            Wall(x,-3.15f,1.6f,.22f,.9f,clinic);
            Box(new Vector3(x,2.83f,-3.15f),new Vector3(1.6f,.54f,.22f),plaster,clinic).MaterialOverride=wash;
            if(x<0)Box(new Vector3(x,1.85f,-3.15f),new Vector3(1.54f,1.46f,.065f),"#607b80",clinic,.2f);
            for(int j=-1;j<=1;j++)Box(new Vector3(x+j*.77f,1.85f,-2.99f),new Vector3(.045f,1.5f,.07f),trim,clinic);
            Box(new Vector3(x,1.85f,-2.99f),new Vector3(1.6f,.055f,.07f),trim,clinic);
            Box(new Vector3(x,1.14f,-2.95f),new Vector3(1.75f,.1f,.3f),"#a6a28e",clinic);
        }
        Wall(-4.7f,-.98f,.22f,4.54f,2.9f,clinic);
        Rupture(clinic);
        Wall(0.1f,-2.1f,.16f,2.1f,2.4f,clinic);
        Wall(-3.1f,3.15f,3.2f,.23f,.32f,clinic);
        Wall(2.5f,3.15f,4.4f,.23f,.32f,clinic);
        Wall(4.7f,0,.23f,6.5f,.32f,clinic);
        var roof=Group("ClinicRoof",new Vector3(0,0,-1.8f),occluders);
        RoofSheets(roof);
        foreach(var (x,w) in new[]{(-3.1f,3.2f),(2.5f,4.4f)})
            Box(new(x,1.95f,3.15f),new(w,2.3f,.23f),plaster,roof).MaterialOverride=wash;
        Box(new(-.6f,2.78f,3.15f),new(1.8f,.64f,.23f),trim,roof);
        Box(new(4.7f,1.95f,0),new(.23f,2.3f,6.5f),plaster,roof).MaterialOverride=wash;
        Triage(clinic);
        // Medical furniture.
        Box(new(3.35f,.85f,-2.84f),new(2.1f,1.30f,.06f),"#484d42",clinic);
        for(int j=0;j<=3;j++)Box(new(2.33f+j*.68f,.85f,-2.52f),new(.055f,1.32f,.68f),trim,clinic);
        for(int j=0;j<4;j++)Box(new(3.35f,.24f+j*.39f,-2.52f),new(2.1f,.04f,.68f),lower,clinic);
        for(int i=0;i<3;i+=2){
            Box(new Vector3(2.67f+i*.68f,.88f,-2.16f),new Vector3(.62f,1.13f,.045f),"#b0b2a2",clinic);
            Box(new Vector3(2.89f+i*.68f,.87f,-2.12f),new Vector3(.07f,.21f,.045f),"#454f49",clinic);
        }
        Box(new Vector3(3.35f,1.58f,-2.52f),new Vector3(2.18f,.09f,.72f),"#d0c7ad",clinic);
        // Open shelving with medicine cartons and bottles.
        for(int i=0;i<4;i++){
            float y=.38f+i*.48f;
            Box(new Vector3(-3.98f,y,-1.5f),new Vector3(.55f,.075f,1.65f),"#929789",clinic);
            for(int j=0;j<5;j++){
                if(rng.NextDouble()<.22)continue;
                Box(new Vector3(-3.96f,y+.15f,-2.15f+j*.3f),new Vector3(.24f,R(.14f,.26f),.18f),j%2==0?"#d2c2a3":"#7b9290",clinic);
            }
        }
        foreach(float z in new[]{-2.28f,-.72f})Box(new Vector3(-4.02f,1.1f,z),new Vector3(.06f,1.9f,.07f),"#636e63",clinic);
        // Examination table, desk, sink, chair.
        foreach(float x in new[]{-2.95f,-1.3f})foreach(float z in new[]{-.55f,.02f})Cylinder(new Vector3(x,.49f,z),.055f,.63f,"#737b76",clinic);
        Box(new Vector3(-2.15f,.87f,-.28f),new Vector3(1.97f,.17f,.85f),"#d0c9b1",clinic);
        Box(new Vector3(-2.78f,1.0f,-.28f),new Vector3(.55f,.15f,.74f),"#e1d8be",clinic);
        Box(new Vector3(2.15f,.79f,1.24f),new Vector3(1.8f,.12f,.8f),"#9d8564",clinic);
        for(int i=0;i<4;i++)Box(new Vector3(1.45f+(i%2)*1.4f,.47f,.95f+(i/2)*.58f),new Vector3(.12f,.6f,.12f),"#6d6453",clinic);
        Box(new Vector3(2.28f,.89f,1.18f),new Vector3(.34f,.035f,.25f),"#d3c6a0",clinic);
        Box(new Vector3(2.1f,.55f,2.18f),new Vector3(.52f,.09f,.48f),"#747b6e",clinic);
        Box(new Vector3(2.1f,.87f,2.4f),new Vector3(.48f,.48f,.08f),"#747b6e",clinic);
        Cylinder(new Vector3(2.1f,.35f,2.18f),.055f,.3f,"#626e67",clinic);
        Box(new Vector3(-.6f,.08f,3.6f),new Vector3(2.4f,.25f,.8f),"#a5a38c",clinic);
        // Original clinic signage on the ground-facing facade.
        var sign=new Label3D { Text="KLINIK",FontSize=72,PixelSize=.0045f,Modulate=new Color("#ddd0a9"),OutlineSize=4,Position=new Vector3(-2.5f,2.42f,-2.94f)};
        clinic.AddChild(sign);
        for(int i=0;i<29;i++){
            float x=R(-4.3f,4.3f),z=R(-2.8f,2.8f);
            var debris=Box(new Vector3(x,.235f,z),new Vector3(R(.07f,.30f),.035f,R(.07f,.22f)),i%2==0?"#8a8777":"#c5b99b",clinic);
            debris.RotationDegrees=new Vector3(0,R(0,360),0);
        }
    }
}
