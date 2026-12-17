using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly List<Vector3> bankFaces=new();
    private void RiverReach(){
        using var river=new SurfaceTool();
        river.Begin(Godot.Mesh.PrimitiveType.Triangles);
        var bank=new Sculpt();
        var nearGround=new Sculpt();var farGround=new Sculpt();
        var gates=ShoreHomeGates();
        float water=District.WaterY;
        Vector3 Edge(int i,int side)=>new(District.Banks[i][0],Low,District.Banks[i][side]);
        for(int i=0;i<District.Banks.Length-1;i++){
            var a=Edge(i,1);var b=Edge(i+1,1);
            var c=Edge(i+1,2);var d=Edge(i,2);
            Vector3 Wet(Vector3 p)=>new(p.X,water,p.Z);
            // Distances to the surveyed banks interpolate continuously across the channel.
            void Surface(Vector3 p,float left,float right){
                river.SetNormal(Vector3.Up);
                river.SetUV(new Vector2(p.Z-left,right-p.Z));
                river.AddVertex(Wet(p));
            }
            Surface(a,a.Z,d.Z);Surface(b,b.Z,c.Z);Surface(c,b.Z,c.Z);
            Surface(a,a.Z,d.Z);Surface(c,b.Z,c.Z);Surface(d,a.Z,d.Z);
            for(int side=1;side<=2;side++){
                var u=Edge(i,side);var v=Edge(i+1,side);
                float sign=side==1?1:-1;
                float tie=side==1?76:101;
                Vector3 baseA=new(u.X,Low,tie),baseB=new(v.X,Low,tie);
                var col=new Color("#927957").Darkened(.055f*Sin(i*1.28f)+.065f);
                void Strip(Vector3 p,Vector3 q,Vector3 r,Vector3 s,Color tint,bool floor=false){
                    if(side==2){(p,q)=(q,p);(s,r)=(r,s);}
                    if(floor){
                        (side==1?nearGround:farGround).Quad(p,q,r,s,tint);
                        bankFaces.AddRange([p,q,r,p,r,s]);
                    }else bank.Quad(p,q,r,s,tint);
                }
                bool mouth=side==1&&u.X>=79&&u.X<85;
                if(mouth)continue;
                Strip(baseA,baseB,v,u,col,true);
                var offset=Vector3.Back*sign;
                bool Earth(int sample)=>(sample/8+side)%4==0;
                bool soil=Earth(i);
                // Both neighbours must use the same waterline vertex at
                // changes of construction or a wedge of sky shows through.
                float Projection(int sample)=>Earth(sample)&&Earth(sample-1)?.74f:.16f;
                var toeA=Wet(u)+offset*Projection(i);
                var toeB=Wet(v)+offset*Projection(i+1);
                Strip(u,v,toeB,toeA,soil?new("#896243"):new("#736955"));
                Vector3 Silt(Vector3 p)=>Wet(p)+offset*(1.05f+.45f*Sin(p.X*.52f))+Vector3.Down*.12f;
                Strip(toeA+Vector3.Up*.09f,toeB+Vector3.Up*.09f,Silt(v),Silt(u),new("#675234"));
                if(!soil){
                    for(int k=0;k<5;k++){
                        if(k==0 && i%13==0)continue;
                        var p=u.Lerp(toeA,k*.2f)+offset*.024f;
                        var q=v.Lerp(toeB,k*.2f)+offset*.024f;
                        Strip(p,q,q.Lerp(toeB,.188f/(1-k*.2f)),p.Lerp(toeA,.188f/(1-k*.2f)),
                            new Color(k==3?"#4d523b":i%4==0?"#827863":"#938c77").Darkened(.08f*(k%3)));
                    }
                    if(i%5==0)revetment.Beam(u,u+Vector3.Down*1.46f,.104f,"#81776a",5);
                }
                if(!District.Bridges.Any(h=>Abs(h.X-u.X-.5f)<h.Width/2+.15f))
                    RailAtShoreHomes(u-offset*.12f,v-offset*.12f,side,gates);
                if(i%17==2){
                    var pipe=u+Vector3.Down*.53f;
                    revetment.Beam(pipe-offset*.46f,pipe+offset*.79f,.142f,"#726758",12);
                    revetment.Beam(pipe+offset*.79f,pipe+offset*.801f,.116f,"#2a2922",12);
                    revetment.Beam(pipe+offset*.78f,Wet(pipe)+offset*1.03f,.034f,"#788374",6);
                    for(int k=0;k<12;k++){
                        float r=Sin(k*42);
                        var t=Wet(u)+offset*(1.06f+.23f*Cos(k))+Vector3.Right*(.65f*r);
                        bank.Leaf(t+Vector3.Up*.02f,t+new Vector3(.17f,.054f,.05f*r),.073f,new(k%3==0?"#c69c63":"#5e5d39"));
                    }
                }
            }
        }
        var floor=new StaticBody3D{Name="RiparianGround"};districtRoot.AddChild(floor);
        floor.AddChild(new CollisionShape3D{Shape=new ConcavePolygonShape3D{Data=bankFaces.ToArray()}});
        Authored(bank,Vector3.Zero,"#b2a486",districtRoot,.77f,FinishKind.Concrete);
        // Give the surveyed horizontal land two independent surfaces. The
        // revetment, mud slope, channel and original collision remain separate.
        var nearSoil=Authored(nearGround,Vector3.Zero,"#ab9b82",districtRoot,.77f,FinishKind.Asphalt);
        nearSoil.Name="NearBankGround";
        GroundSurface(nearSoil,GroundKind.Dirt,"#ab9b82",-.15f);
        var farSoil=Authored(farGround,Vector3.Zero,"#a7957e",districtRoot,.77f,FinishKind.Asphalt);
        farSoil.Name="FarBankGround";
        GroundSurface(farSoil,GroundKind.Dirt,"#a7957e",.08f);
        PlaceBankGroundTransition(gates);
        authoredMeshes++;
        var waterMesh=Mesh(river.Commit(),Vector3.Zero,"#786542",districtRoot);
        waterMesh.MaterialOverride=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/kali.gdshader")};
        Mesh(new BoxMesh{Size=new(176,2,64)},new(0,Low-1,133),"#766753",districtRoot,.73f,FinishKind.Concrete);
        foreach(var h in District.Bridges)Footbridge(h);
        foreach(int s in new[]{-1,1}){
            Rail(new(s*56,Low,76),new(s*56,Low,District.Bank(s*56)));
            Rail(new(s*56,Low,District.Bank(s*56,2)),new(s*56,Low,100));
        }
        Rail(new(-56,Low,100),new(56,Low,100));
    }
    private void Footbridge(Act1Survey.Crossing h){
        float a=District.Bank(h.X)-.87f,b=District.Bank(h.X,2)+.87f,len=b-a;
        var start=new Vector3(h.X,Low,a);
        Solid(districtRoot,start+new Vector3(0,-.076f,len/2),new(h.Width,.23f,len));
        int count=(int)Ceiling(len/.23f);
        for(int k=0;k<count;k++)
            riverPaving.Plank(h.X,Low-.02f,a+len*(k+.5f)/count,h.Width,.13f,len/count-.005f,
                h.Width>2?"#a79b85":k%4==0?"#83583f":"#926f50");
        foreach(int side in new[]{-1,1}){
            var p=start+Vector3.Right*(side*h.Width/2);
            Rail(p,p+Vector3.Back*len,1.09f);
            handrails.Plank(p.X,Low-.22f,a+len/2,.14f,.31f,len,"#553b2d");
            int bays=RailBays(len);
            for(int k=0;k<bays;k++){
                float t=len/bays;
                handrails.Beam(p+new Vector3(0,.08f,k*t),p+new Vector3(0,1.09f,(k+1)*t),.035f,"#9b573b");
                if(k==bays/3||k==bays-bays/3)revetment.Plank(p.X,Low-1,a+k*t,.27f,1.68f,.39f,"#726b61");
            }
        }
    }
}
