using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Continue the older eastern canal as a stepped spillway beyond the gate.
    // Hydraulic accounting still ends at Canal(2).
    private Vector3 Spill(int i){
        var tail=Canal(22);
        float t=i/60f;
        return new(Mathf.Lerp(tail.X,82,t),Mathf.Lerp(tail.Y,District.WaterY,t),
            Mathf.Lerp(22,District.Bank(82)+.12f,t));
    }
    private void RiverDrainage(){
        var s=new Sculpt();
        for(int i=0;i<60;i++){
            var a=Spill(i);var b=Spill(i+1);
            var u=Vector3.Right*1.15f;
            s.Quad(a-u,b-u,b+u,a+u,new("#60766b"));
            foreach(int sign in new[]{-1,1}){
                Vector3 Rim(Vector3 p)=>new(p.X+sign*3,SiteElevation(78,p.Z),p.Z);
                s.Quad(a+sign*u,b+sign*u,Rim(b),Rim(a),new("#716553"));
            }
        }
        Authored(s,Vector3.Zero,"#958f78",districtRoot,.41f);
        // Short frontage runs and delivery pipes follow the public steps.
        foreach(int x in new[]{-39,-13,8,31}){
            float line=x-1.44f;
            for(int level=0;level<3;level++){
                float y=level*Mid,z=level==0?38:level==1?57.52f:75;
                for(int k=0;k<22;k++){
                    float at=line-k*.49f;
                    float h=y+.015f+k*.001f;
                    riverPaving.Plank(at,h,z,.491f,.021f,.17f,"#384544");
                    foreach(float side in new[]{-1,1})
                        riverPaving.Plank(at,h,z+.103f*side,.479f,.045f,.042f,"#978c75");
                    if(k%4==0)for(int j=0;j<7;j++)handrails.Plank(at-.15f+j*.05f,h+.019f,z,.022f,.02f,.228f,"#5f5948");
                }
                var start=new Vector3(line,y+.015f,z);
                var end=level==2?new Vector3(line,Low-.64f,District.Bank(line)+.75f):
                    new Vector3(line,y+Mid-.13f,level==0?57.52f:75);
                handrails.Beam(start,end,.078f,"#817964",9);
                if(level!=2)continue;
                var lip=end+Vector3.Back*.36f;
                handrails.Beam(end-Vector3.Back*1.2f,lip,.16f,"#877d66",12);
                handrails.Beam(lip,lip+Vector3.Back*.012f,.128f,"#242b24",12);
                handrails.Beam(lip,new(lip.X,District.WaterY,lip.Z+.24f),.036f,"#74785c");
            }
        }
    }
}
