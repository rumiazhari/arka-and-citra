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
    // Each row drops into a common invert, including the connection
    // from the previous terrace. The lip discharges above the water.
    private Vector3[] FrontDrain(float line,int level){
        float y=level*Mid,z=level==0?39.7f:level==1?59.4f:75.9f;
        float wall=level==0?41.21f:level==1?60.21f:District.Bank(line)+.3f;
        float end=level==0?59.4f:level==1?75.9f:wall+.45f;
        float bottom=level==2?Low-.57f:y+Mid-.19f;
        return [new(line,y+.015f,z),new(line,y-.26f,z),new(line,y-.34f,wall),
            new(line,bottom,wall),new(line,bottom-.07f,end)];
    }
    private float[] DrainLines()=>System.Array.ConvertAll(
        System.Array.FindAll(District.Stairs,f=>f.Top[2]==60),f=>f.Top[0]-1.44f);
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
        foreach(float line in DrainLines()){
            for(int level=0;level<3;level++){
                var points=FrontDrain(line,level);
                float y=level*Mid,z=points[0].Z;
                for(int k=0;k<22;k++){
                    float at=line-k*.49f;
                    float h=y+.015f+k*.001f;
                    riverPaving.Plank(at,h,z,.491f,.021f,.17f,"#384544");
                    foreach(float side in new[]{-1,1})
                        riverPaving.Plank(at,h,z+.103f*side,.479f,.045f,.042f,"#978c75");
                    if(k%4==0)for(int j=0;j<7;j++)handrails.Plank(at-.15f+j*.05f,h+.019f,z,.022f,.02f,.228f,"#5f5948");
                }
                var end=points[^1];
                handrails.Shape.Tube(points,[.078f,.078f,.078f,.078f,.078f],new("#817964"),9,0);
                // Bolted inspection covers at the head of each step drain.
                for(int i=-1;i<=1;i++){
                    float u=line-.48f+i*.12f;
                    handrails.Plank(u,y+.052f,z,.112f,.015f,.23f,"#596562");
                    foreach(float dz in new[]{-.08f,.08f})
                        handrails.Plank(u,y+.062f,z+dz,.024f,.011f,.025f,"#a0957e");
                }
                if(level!=2)continue;
                var lip=end+Vector3.Back*.36f;
                handrails.Beam(end-Vector3.Back*1.2f,lip,.16f,"#877d66",12);
                handrails.Beam(lip,lip+Vector3.Back*.012f,.128f,"#242b24",12);
                handrails.Beam(lip,new(lip.X,District.WaterY,lip.Z+.24f),.036f,"#74785c");
            }
        }
    }
}
