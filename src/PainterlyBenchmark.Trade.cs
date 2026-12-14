using System.Linq;
using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Support coordinates are in the enclosing fixture's frame, measured at its top.
    private readonly List<(string label,Aabb bounds,Rect2 support,float top)> stockChecks=new();
    private void Supported(string label,Node3D parent,Joinery batch,Rect2 area,float top,FinishKind material)
    {
        var mesh=Authored(batch.Shape,Vector3.Zero,"#fff4df",parent,.32f,material);
        stockChecks.Add((label,mesh.Mesh.GetAabb(),area,top));
    }

    // Rolled rims and hollow sections use a closed radial profile in metres.
    private static void Spin(Joinery batch,Vector3 origin,string pigment,params (float r,float y)[] profile)
    {
        var color=new Color(pigment);
        for(int i=0;i<16;i++){
            Vector3 At(int k,int j){
                var (r,y)=profile[j];
                return origin+new Vector3(Cos(k*Mathf.Tau/16)*r,y,Sin(k*Mathf.Tau/16)*r);
            }
            for(int j=1;j<profile.Length;j++){
                var tint=j==profile.Length-1?color.Darkened(.25f):color;
                if(profile[j-1].r==0)batch.Shape.Tri(At(i,j-1),At(i+1,j),At(i,j),tint);
                else if(profile[j].r==0)batch.Shape.Tri(At(i,j-1),At(i+1,j-1),At(i,j),tint);
                else batch.Shape.Quad(At(i,j-1),At(i+1,j-1),At(i+1,j),At(i,j),tint);
            }
        }
    }

    private void Cookware(FloorPlan plan,Node3D run,float width,float hob)
    {
        var pan=new Joinery();
        var origin=new Vector3(hob,1.0375f,.34f);
        if(plan.Use==Household.Boarding || plan.Lot.Style%3==0){
            Spin(pan,origin,"#79797a",(0,0),(.147f,0),(.154f,.168f),(.16f,.178f),(.15f,.19f),(.05f,.218f),(0,.218f));
            pan.Plank(hob,1.266f,.34f,.108f,.025f,.028f,"#3b342e");
        }else{
            Spin(pan,origin,"#46423f",(0,0),(.125f,0),(.148f,.026f),(.193f,.112f),(.182f,.112f),(.121f,.012f),(0,.012f));
            foreach(float s in new[]{-1,1}){
                var edge=origin+Vector3.Right*s*.183f+Vector3.Up*.102f;
                pan.Beam(edge,edge+new Vector3(.071f*s,.025f,0),.015f,"#645449");
            }
        }
        Supported("Kompor",run,pan,new(0,0,width,.64f),origin.Y,FinishKind.Iron);
        var tools=new Joinery();
        tools.Plank(.615f,1.456f,.049f,.486f,.042f,.033f,"#554236");
        for(int i=0;i<2+plan.Lot.Style%2;i++){
            float x=.486f+i*.127f;
            tools.Beam(new(x,1.456f,.059f),new(x,1.456f,.11f),.009f,"#716659");
            tools.Beam(new(x,1.456f,.102f),new(x,1.297f,.102f),.014f,"#ab7242");
            tools.Plank(x,1.273f,.103f,i==0?.079f:.057f,.069f,.012f,"#949994");
        }
        Place(tools,"#f5e2c0",run,kind:FinishKind.Wood);
    }

    private readonly List<(Lot owner,Aabb bounds)> hangingStock=new();
    private void Merchandise(Lot lot,Node3D room)
    {
        var packets=new Joinery();var jars=new Joinery();
        float w=lot.W;
        // Two ceiling hangers keep even the longest strip over the counter.
        const float rail=-1.82f;
        packets.Plank(w-1.45f,2.304f,rail,1.72f,.034f,.035f,"#614d39");
        foreach(float x in new[]{w-2.24f,w-.66f})
            packets.Beam(new(x,2.3f,rail),new(x,2.969f,rail),.012f,"#635243");
        for(int i=0;i<8;i++){
            float x=w-2.16f+i*.205f;
            string label=((i+lot.Style)%4) switch{0=>"#a5402e",1=>"#c69b48",2=>"#4e8073",_=>"#ab6242"};
            for(int j=0;j<2+(lot.Style+i*3)%4;j++){
                float y=2.209f-j*.168f;
                packets.Plank(x,y,rail,.149f,.162f,.035f,label);
                packets.Plank(x,y+.082f,rail,.154f,.015f,.022f,"#cfc099");
                packets.Plank(x,y+.027f,rail+.02f,.126f,.028f,.007f,"#e6c783");
                packets.Plank(x,y-.037f,rail+.02f,.064f,.05f,.007f,"#724533");
            }
        }
        for(int i=0;i<(lot.Id=="Kios"?3:5);i++){
            float x=w-2+i*.27f, height=.236f+.039f*(i%3);
            var p=new Vector3(x,.94f,-2);
            Spin(jars,p,i%2==0?"#ceaa67":"#ac7751",(0,0),(.101f,0),(.12f,.022f),(.12f,height),(.094f,height+.036f),(0,height+.036f));
            jars.Beam(p+Vector3.Up*(height+.036f),p+Vector3.Up*(height+.063f),.105f,"#843d2d",16);
            jars.Plank(x,1.06f,-1.877f,.122f,.071f,.011f,"#efe5be");
        }
        Supported("Toples",room,jars,new(w-2.515f,-2.39f,2.13f,.74f),.94f,FinishKind.Ceramic);
        var stock=Authored(packets.Shape,Vector3.Zero,"#f7eddb",room,.36f,FinishKind.Fabric);
        hangingStock.Add((lot,stock.Mesh.GetAabb()));
    }

    private void BenchWork(FloorPlan plan,Node3D room,float x,float y,float length)
    {
        var tools=new Joinery();
        float z=-1.88f;
        if(plan.Lot.Id=="Jahit"){
            for(int j=0;j<4;j++){
                var a=new Vector3(x+.24f,y,z-.53f+j*.104f);
                tools.Beam(a,a+Vector3.Up*.126f,.041f,j%2==0?"#96453b":"#42867e",12);
                tools.Beam(a+Vector3.Up*.126f,a+Vector3.Up*.145f,.018f);
            }
            // Handwheel on the driven end of the sewing head.
            Vector3 Rim(int i)=>new(x+.088f*Cos(i*Mathf.Tau/16),y+.274f+.088f*Sin(i*Mathf.Tau/16),z+.37f);
            for(int j=0;j<16;j++){
                tools.Beam(Rim(j),Rim(j+1),.01f,"#343534");
                if(j%4==0)tools.Beam(Rim(j),new(x,y+.274f,z+.37f),.006f);
            }
            tools.Beam(new(x,y+.274f,z+.30f),new(x,y+.274f,z+.38f),.017f);
        }else if(plan.Lot.Id=="Apotek"){
            for(int j=0;j<5;j++){
                var p=new Vector3(x+.16f,y,z-.49f+j*.116f);
                Spin(tools,p,"#82522c",(0,0),(.044f,0),(.044f,.101f),(.024f,.123f),(.024f,.148f),(0,.148f));
                tools.Beam(p+Vector3.Up*.145f,p+Vector3.Up*.169f,.029f,"#ddd6af");
            }
        }else{
            for(int i=0;i<=plan.Level;i++)
                tools.Plank(x+.084f,y+.015f+i*.03f,z-.24f,.28f,.03f,.32f,i%2==0?"#365e61":"#ce935d");
            Spin(tools,new(x,y,z+.28f),"#bb8c56",(0,0),(.048f,0),(.06f,.134f),(.05f,.134f),(.04f,.01f),(0,.01f));
            for(int i=-1;i<=1;i++)tools.Beam(new(x,.011f+y,z+.28f),new(x+i*.046f,.216f+y,z+.28f),.006f);
        }
        Supported(plan.Lot.Id,room,tools,new(x-.36f,z-length/2,.72f,length),y,FinishKind.Wood);
    }

    private void WashKit(Lot lot,Node3D wash)
    {
        var kit=new Joinery();
        // Narrow sill along the splashback, out of the basin and tap swing.
        kit.Plank(0,1.166f,.065f,.757f,.028f,.13f,"#7e7762");
        foreach(float x in new[]{-.27f,.24f}){
            var p=new Vector3(x,1.18f,.064f);
            Spin(kit,p,x<0?History(lot).Glaze:"#b8b690",(0,0),(.051f,0),(.052f,.164f),(.026f,.198f),(.026f,.218f),(0,.218f));
            kit.Beam(p+Vector3.Up*.218f,p+Vector3.Up*.242f,.029f,"#903b30");
        }
        kit.Plank(-.1f,1.197f,.065f,.121f,.034f,.08f,"#e8c881");
        Place(kit,"#f2e5c9",wash,kind:FinishKind.Ceramic);
    }

    private void NightWatch(Node3D room,float centre)
    {
        Radio(room,new(centre+.79f,.45f,-2.06f));
        var shift=new Joinery();
        // Ledger under a pencil, enamel mugs beside the radio.
        shift.Plank(centre,.464f,-1.85f,.45f,.028f,.31f,"#29464b");
        foreach(float s in new[]{-1,1}){
            float x=centre+.108f*s;
            shift.Plank(x,.481f,-1.85f,.209f,.006f,.297f,"#d9bc83");
            for(int j=0;j<6;j++)shift.Plank(x,.485f,-1.94f+j*.034f,.174f,.002f,.002f,"#89715b");
            var a=new Vector3(centre-.8f+s*.117f,.45f,-1.91f+s*.053f);
            Spin(shift,a,s>0?"#70a5a2":"#e2d6b3",(0,0),(.043f,0),(.052f,.11f),(.046f,.11f),(.04f,.01f),(0,.01f));
            var edge=a+Vector3.Right*.045f;
            for(int j=0;j<8;j++){
                Vector3 Handle(int k)=>edge+new Vector3(.039f*Sin(k*Mathf.Pi/8),.064f+.032f*Cos(k*Mathf.Pi/8),0);
                shift.Beam(Handle(j),Handle(j+1),.005f,"#a58c66");
            }
        }
        shift.Beam(new(centre-.18f,.493f,-1.93f),new(centre-.08f,.493f,-1.79f),.007f,"#bc6742");
        Supported("Jadwal",room,shift,new(centre-1.6f,-2.30f,3.2f,.74f),.45f,FinishKind.Paint);
    }

    private void CheckStock()
    {
        Expect(hangingStock.Count==2+RiverCatalogue.Modules.Count(p=>p.Open && p.Function==RiverCatalogue.Use.Commerce && p.Trade==RiverCatalogue.Kit.Tea) && hangingStock.TrueForAll(entry=>{
            var (lot,b)=entry;
            return b.Position.X>lot.W-2.49f && b.End.X<lot.W-.41f &&
                b.Position.Z>-2.37f && b.End.Z< -1.67f &&
                b.Position.Y>1.4f && b.End.Y>2.95f && b.End.Y<=Rise;
        }),"pendant strips confined to counters above jars");
        int misses=0;
        foreach(var (label,box,top,y) in stockChecks){
            var footprint=new Rect2(box.Position.X,box.Position.Z,box.Size.X,box.Size.Z);
            if(top.Grow(.001f).Encloses(footprint) && Abs(box.Position.Y-y)<.002f)continue;
            misses++;
            GD.Print($"Unsupported {label} {box} on {top} at {y}");
        }
        Expect(stockChecks.Count>=30 && misses==0,$"stock over supports {stockChecks.Count-misses}/{stockChecks.Count}");
    }
}
