using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Optional massing for unassigned plots. The footprint, sill and facing
    // come from the same contract used for the production handoff.
    private void ReviewBlock(Act1Survey.Plot plot,Node3D root){
        var corners=plot.Footprint;
        float w=corners[0].DistanceTo(corners[1]),d=corners[0].DistanceTo(corners[3]);
        float h=2.86f*plot.Floors;
        var n=Group(plot.Id,new(corners[0].X,plot.Ground,corners[0].Y),root);
        n.RotateY(Mathf.DegToRad(plot.Yaw));
        var door=n.ToLocal(plot.Door);
        var center=new Vector3(w/2,h/2,-d/2);
        Solid(n,center,new(w,h,d));
        int k=reviewBlocks.Count;
        var j=new Joinery();
        string[] lime=["#d6b99c","#abb7a1","#ceb8a6","#a3bdb5","#c1bda6","#cf996e"];
        j.Plank(w/2,h/2,-d/2,w,h,d,lime[k%lime.Length]);
        j.Plank(w/2,.17f,-d/2,w+.032f,.34f,d+.032f,"#706655");
        for(int l=0;l<plot.Floors;l++){
            float y=l*2.86f;
            j.Plank(w/2,y+2.81f,-d/2,w+.21f,.17f,d+.35f,"#918573");
            for(int i=0;i<4;i++){
                float x=w*(i+.5f)/4;
                if(l==0&&Abs(x-door.X)<1.25f)continue;
                j.Plank(x,y+1.49f,.045f,1.12f,1.26f,.106f,"#564e40");
                j.Plank(x,y+1.49f,.111f,.98f,1.10f,.03f,"#344648");
                j.Plank(x,y+1.49f,.132f,.046f,1.11f,.03f,"#866e53");
                j.Plank(x,y+2.2f,.18f,1.4f,.075f,.51f,"#636f67");
            }
            // The public stairs face these backs. Keep simple high vents
            // separate from the door and window sockets on the front.
            for(int i=0;i<3;i++){
                float u=(i+.5f)*w/3;
                j.Plank(u,y+1.83f,-d-.025f,1.24f,.61f,.062f,"#434c4a");
                for(int r=0;r<4;r++)j.Plank(u,y+1.62f+r*.148f,-d-.072f,1.16f,.074f,.08f,"#839183");
            }
            foreach(float x in new[]{-.012f,w+.012f})foreach(float z in new[]{-1.4f,-d+1.4f})
                j.Plank(x,y+1.81f,z,.05f,.59f,.92f,"#53615d");
        }
        j.Plank(door.X,door.Y+1.06f,.05f,1.14f,2.12f,.11f,"#3d3a35");
        j.Plank(door.X,door.Y+1.02f,.11f,.94f,2.02f,.04f,k%2==0?"#567a78":"#905f40");
        j.Plank(door.X,door.Y+2.24f,.36f,1.81f,.1f,.96f,"#6f7c79");
        if(door.Y>.1f){
            j.Plank(door.X,.15f,.31f,1.38f,.3f,.62f,"#948573");
            j.Plank(door.X,.075f,.82f,1.38f,.15f,.4f,"#ae9f88");
            Solid(n,new(door.X,.15f,.22f),new(1.38f,.30f,.44f));
            Slope(n,new(door.X,.30f,.44f),1.38f,.76f,.30f);
        }
        float pitch=k%3==0?.48f:1.15f;
        for(int i=0;i<20;i++){
            float x0=-.21f+i*(w+.42f)/20,x1=x0+(w+.42f)/20;
            var ridge=new Vector3(0,h+pitch,-d/2);
            foreach(float z in new[]{.32f,-d-.32f})
                j.Shape.FlatQuad(new(x0,h,z),new(x1,h,z),ridge+Vector3.Right*x1,ridge+Vector3.Right*x0,
                    new Color(k%3==0?"#728184":"#b35131").Darkened(.045f*(i%3)));
        }
        foreach(float x in new[]{0,w})
            j.Shape.FlatTri(new(x,h,.32f),new(x,h+pitch,-d/2),new(x,h,-d-.32f),new(lime[k%lime.Length]));
        Place(j,"#bcb29e",n,.48f,FinishKind.Wood);
        reviewBlocks.Add((n,new Aabb(new(-.25f,0,-d-.35f),new(w+.5f,h+pitch,d+1.2f))));
    }
    private void RiverCutaway(Vector3 p,bool overview){
        foreach(var (shell,box) in reviewBlocks)
            shell.Visible=overview||!box.IntersectsSegment(shell.ToLocal(p+Vector3.Up*.83f),shell.ToLocal(p+viewAxis*19));
    }
}
