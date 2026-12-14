using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // The collector is a buried centreline. Bend points keep it under Jalan.
    private readonly List<Vector3> collector=new();
    private static Vector3 Canal(float z)=>new(82+.53f*Sin(.35f*z),-1.64f-.009f*z,z);
    private static readonly (float z,float depth,float h)[] Paddies=[
        (-13,10,-.13f),(-4,8,-.2f),(8,8,-.19f),(17,10,-.29f)];
    private static float PlantSeat(float x,float z,float ground)
        =>x>95?Paddies.First(p=>Abs(z-p.z)<=p.depth/2).h+.155f:x>75?-.01f:ground;
    private static IEnumerable<Plant> FieldMargins()
    {
        // Windbreaks on existing dry ground and the far bund crest.
        var seed=new System.Random(178);
        for(int i=0;i<29;i++){
            float z=-17.5f+i*1.34f;
            if(z>-1.6f&&z<5.7f)continue;
            bool east=i%2==0;
            float x=east?95.8f:77.4f-seed.NextSingle()*1.55f;
            float y=PlantSeat(x,z,0);
            yield return new(i%5==0?Species.Kelapa:i%3==0?Species.Pisang:Species.Bambu,
                new(x,y,z),.69f+seed.NextSingle()*.55f,i*2.39f);
        }
    }
    private void Outfall()
    {
        var ties=drains.Select(d=>d.outlet).Where(p=>p.Y<0).ToArray();
        foreach(float x in ties.Select(p=>p.X).Concat(carriageway.Select(p=>p.X))
            .Where(x=>x>=ties.Min(p=>p.X)).Distinct().Order())
            collector.Add(new(x,-.84f-.008f*x,Jalan(x)));
        collector.Add(new(78,-1.464f,2));
        collector.Add(Canal(2));

        // Small open-ended study strip beyond the closed east portal.
        var soil=new Joinery();var stream=new Joinery();var works=new Joinery();
        var rng=new System.Random(1711);
        for(int z=-18;z<22;z++){
            var a=Canal(z);var b=Canal(z+1);
            var across=Vector3.Right*1.15f;
            stream.Shape.Quad(a-across,a+across,b+across,b-across,new("#577c73"));
            foreach(int side in new[]{-1,1}){
                Vector3 Toe(Vector3 p)=>p+side*across;
                Vector3 Rim(Vector3 p)=>new(p.X+side*2.78f,-.06f,p.Z);
                Vector3 Edge(Vector3 p)=>new(side<0?78:86,side<0?-.01f:-.06f,p.Z);
                var clay=new Color("#826747").Lightened(.11f*rng.NextSingle());
                var sod=new Color("#858646").Lightened(.13f*rng.NextSingle());
                void Strip(Vector3 u,Vector3 v,Vector3 w,Vector3 t,Color color){
                    if(side>0)soil.Shape.Quad(u,v,w,t,color);
                    else soil.Shape.Quad(v,u,t,w,color);
                }
                Vector3 Mark(Vector3 p)=>Toe(p).Lerp(Rim(p),.19f+.074f*Sin(p.Z*2.31f));
                Strip(Toe(a),Mark(a),Mark(b),Toe(b),clay.Darkened(.44f));
                Strip(Mark(a),Rim(a),Rim(b),Mark(b),clay);
                Strip(Rim(a),Edge(a),Edge(b),Rim(b),sod);
                if(z>=-1&&z<=4)continue;
                for(int k=0;k<39;k++){
                    float t=rng.NextSingle();
                    var foot=Rim(a).Lerp(Rim(b),t).Lerp(Toe(a).Lerp(Toe(b),t),.56f*rng.NextSingle());
                    soil.Shape.Leaf(foot,foot+new Vector3(side*.13f,.18f+.46f*rng.NextSingle(),.12f),.05f,sod);
                }
            }
        }
        // The upstream field track crosses over a box culvert.
        var intake=Canal(-18);
        works.Plank(intake.X,-.14f,-19.55f,12,.55f,3.1f,"#97825a");
        foreach(int side in new[]{-1,1})
            works.Plank(intake.X+side*2.45f,-1,-19.55f,3.1f,1.4f,3.1f,"#827966");
        works.Plank(intake.X,-1,-19.74f,2,1.4f,.12f,"#2f3831");
        stream.Shape.Quad(intake+new Vector3(-1,0,-1.7f),intake+new Vector3(1,0,-1.7f),
            intake+Vector3.Right,intake-Vector3.Right,new("#465952"));
        // Cross the water normal to the banks. Match the existing road's
        // terminal tangent exactly at the shared cross section.
        var end=carriageway[^1];
        var normal=(end-carriageway[^2]).Normalized().Cross(Vector3.Up)*2.12f;
        var deck=new Joinery();
        deck.Shape.Quad(end-normal,new(78,0,-.12f),new(78,0,4.12f),end+normal,Colors.White);
        deck.Plank(87,-.13f,2,18,.26f,4.24f);
        foreach(float x in new[]{79.55f,85.07f})
            works.Plank(x,-1,2,.48f,1.48f,4.5f,"#988971");
        foreach(float z in new[]{-.08f,4.08f}){
            works.Plank(82,.12f,z,8,.24f,.19f,"#c6bda2");
            for(int k=0;k<=5;k++)works.Plank(78.25f+k*1.5f,.53f,z,.16f,.68f,.16f,"#ede1bc");
            works.Plank(82,.91f,z,7.8f,.12f,.14f,"#c7ab6e");
        }
        // Silt apron and rectangular culvert mouth at the west abutment.
        var mouth=Canal(2)-Vector3.Right*1.45f;
        works.Plank(mouth.X,mouth.Y+.24f,2,.84f,.64f,1.18f,"#928d79");
        works.Plank(mouth.X+.43f,mouth.Y+.2f,2,.025f,.38f,.83f,"#303d39");
        // Two levels of bunded sawah, interrupted by the road causeway.
        foreach(var (z,depth,h) in Paddies){
            soil.Plank(91,h-.12f,z,10,.24f,depth,"#829565");
            foreach(float x in new[]{86.2f,95.8f})soil.Plank(x,h,z,.4f,.31f,depth,"#8c834e");
            soil.Plank(91,h,z+depth/2-.16f,10,.29f,.32f,"#968051");
            for(int i=0;i<19;i++)for(float j=.45f;j<depth-.45f;j+=.48f){
                var foot=new Vector3(86.65f+i*.48f,h,z-depth/2+j);
                for(int k=0;k<4;k++)soil.Shape.Leaf(foot,foot+Radial(k*1.68f)*.13f+
                    Vector3.Up*(.17f+.18f*rng.NextSingle()),.034f,new("#a6b447"));
            }
        }
        Place(deck,"#464f51",world,kind:FinishKind.Asphalt);
        Place(works,"#c4baa4",world,kind:FinishKind.Concrete);
        Place(soil,"#b5ad85",world);
        Place(stream,"#7e9f97",world,kind:FinishKind.Concrete);
    }
    private void CheckOutfall()
    {
        Expect(drains.Where(d=>d.outlet.Y<0).All(d=>collector.Contains(d.outlet)) &&
            collector.Zip(collector.Skip(1),(a,b)=>a.Y>b.Y).All(ok=>ok) &&
            collector.Last()==Canal(2) && Enumerable.Range(-18,40).All(z=>Canal(z).Y>Canal(z+1).Y),
            "all plot ties descend to the south-flowing canal");
    }
}
