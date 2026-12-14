using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Flush slot drains inside the existing road lip, with a grate at each sag.
    private readonly List<(Vector3 start,Vector3 end,Vector3 across,Frontage site)> roadSlots=new();
    private void RoadInlets(Joinery buried)
    {
        var j=new Joinery();
        Vector3 Normal(int i)=>(carriageway[i+1]-carriageway[i-1]).Normalized().Cross(Vector3.Up);
        foreach(int side in new[]{-1,1})for(int i=3;i<=7;i++){
            var a=carriageway[i-1]+Normal(i-1)*(side*1.99f);
            var b=carriageway[i]+Normal(i)*(side*1.99f);
            var cross=(b-a).Normalized().Cross(Vector3.Up);
            float run=a.DistanceTo(b);
            var high=a+Vector3.Up*(.004f+.0018f*run);
            var low=b+Vector3.Up*.004f;
            int junction=collector.FindIndex(p=>p.X==carriageway[i].X);
            var site=new Frontage($"Jalan-{i}-{side}",Service.Neglected,run*2.12,run,.0018,junction,0,0);
            roadSlots.Add((high,low,cross,site));
            buried.Beam(low,low-Vector3.Up*.32f,.084f);
            buried.Beam(low-Vector3.Up*.32f,collector[junction],.084f);
            int slabs=(int)Ceiling(run/.48f);
            for(int k=0;k<slabs;k++){
                var u=a.Lerp(b,k/(float)slabs);var v=a.Lerp(b,(k+.98f)/slabs);
                foreach(int edge in new[]{-1,1}){
                    var d=edge*.122f*cross+Vector3.Up*.052f;
                    j.Beam(u+d,v+d,.027f,k%3==0?"#786f5c":"#aca592",5);
                }
                if(k==slabs-1||k%8==2)for(int bar=0;bar<9;bar++){
                    var p=u.Lerp(v,bar/9f)+Vector3.Up*.069f;
                    j.Beam(p-cross*.13f,p+cross*.13f,.014f,"#473f39",5);
                }
            }
        }
        Place(j,"#a9a692",world,.7f,FinishKind.Concrete);
    }
    private void StreetRunoff()
    {
        var j=new Joinery();
        for(int i=0;i<roadSlots.Count;i++){
            var (a,b,cross,_)=roadSlots[i];
            var cell=sanitation.Cells[bridges.Count+i];
            Vector3 t=Vector3.Up*(float)cell.Depth;
            Vector3 d=cross*.105f;
            j.Shape.Quad(a+t-d,b+t-d,b+t+d,a+t+d,new(cell.Depth>0?"#50605a":"#453d31"));
            if(cell.Flood>0){
                var edge=cross*(i<5?1:-1);
                var extent=edge*Min(1.46f,.23f+(float)cell.Flood*12);
                var mid=a.Lerp(b,.34f);
                var y=Vector3.Up*(float)cell.Flood;
                j.Shape.Quad(mid+y,mid+extent*.21f+y,b+extent+y,b+y,new("#665e42"));
            }
            int caught=(int)System.Math.Min(9,cell.Trapped*12);
            for(int k=0;k<caught;k++){
                var p=b.Lerp(a,(.18f+.065f*k)/(float)cell.Site.Length)+Vector3.Up*.078f;
                Drop(k%2==0?Scrap.Leaf:Scrap.Sachet,p,k*2.4f,.8f);
            }
        }
        var mesh=Authored(j.Shape,Vector3.Zero,"#929283",surfaceLayer,.35f);
        mesh.MaterialOverride=waterPaint;
    }
}
