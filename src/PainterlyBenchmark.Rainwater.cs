using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly List<(Node3D roof,Vector3 low,Vector3 high,int hangers)> gutters=new();
    private readonly List<(Lot lot,Node3D parent,int level)> leaders=new();

    // Folded zinc U-section. The invert falls towards 'low' and returns up at the ends.
    private void Trough(Node3D parent,Joinery metal,Vector3 low,Vector3 end,float width=.145f)
    {
        var high=end+Vector3.Up*(low.DistanceTo(end)/160);
        var side=(end-low).Normalized().Cross(Vector3.Up)*(width/2);
        var lip=Vector3.Up*.103f;
        var tint=new Color("#adaea5");
        metal.Shape.FlatQuad(low-side,high-side,high+side,low+side,tint.Darkened(.28f));
        foreach(var s in new[]{side,-side}){
            metal.Shape.FlatQuad(low+s,high+s,high+s+lip,low+s+lip,tint);
            metal.Beam(low+s+lip,high+s+lip,.011f);
        }
        foreach(var p in new[]{low,high})metal.Shape.FlatQuad(p-side,p+side,p+side+lip,p-side+lip,tint);
        int intervals=(int)Ceiling(low.DistanceTo(high)/.78f);
        for(int j=0;j<=intervals;j++){
            var p=low.Lerp(high,j/(float)intervals);
            metal.Beam(p-side,p+side,.014f,"#585c55");
            metal.Beam(p-side,p-side+lip,.014f,"#585c55");
            metal.Beam(p+side,p+side+lip,.014f,"#585c55");
        }
        gutters.Add((parent,low,high,intervals+1));
    }

    private void EaveStructure(Lot l,bool turned,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 left,Vector3 right)
    {
        float w=l.W;
        var zinc=new Joinery();
        var wood=new Joinery();
        foreach(var (p,q) in new[]{(a,left),(b,right),(c,left),(d,right)}){
            // A segmented clay cap crosses both hip cuts. Seng has a narrower folded edge.
            if(l.Roof=="seng")continue;
            int pieces=(int)Ceiling(p.DistanceTo(q)/.36f);
            for(int j=1;j<pieces;j++){
                var at=p.Lerp(q,(float)j/pieces);
                wood.Beam(at,at+(q-p).Normalized()*.042f,.093f,"#c87651",8);
            }
        }
        if(!turned){
            foreach(bool front in new[]{true,false}){
                float edge=front?a.Z:c.Z;
                float wall=front?0:-l.D;
                float sign=front?1:-1;
                wood.Plank(w/2,-.012f,edge-sign*.058f,w-.04f,.139f,.078f,"#754938");
                wood.Plank(w/2,.009f,(wall+edge)*.5f,w-.04f,.035f,Abs(edge-wall)-.04f,"#ceaf80");
                int n=(int)Ceiling((w-.28f)/.57f);
                for(int i=0;i<=n;i++){
                    float x=.14f+(w-.28f)*i/n;
                    wood.Plank(x,-.043f,(edge+wall)/2,.068f,.095f,Abs(edge-wall)+.024f,"#886448");
                }
            }
            Trough(l.Cap,zinc,new(.06f,-.133f,a.Z+.052f),new(w-.06f,-.133f,a.Z+.052f));
            zinc.Beam(new(.26f,-.129f,a.Z+.05f),new(.26f,-.196f,.178f),.047f);
            if(l.Cap.Position.Y>0)zinc.Beam(new(.26f,-.196f,.178f),new(.26f,-l.Cap.Position.Y,.178f),.046f);
        }else{
            // Party-line roofs collect inside the boundary. Do not throw eaves over neighbours.
            bool rearSpan=l.Cap.Position.Z<-.01f;
            float start=rearSpan?w-.034f:.034f;
            float finish=rearSpan?.034f:w-.034f;
            float outlet=rearSpan?w+.09f:-.178f;
            foreach(var (edge,sign) in new[]{(0f,-1f),(-l.D,1f)}){
                float z=edge+sign*.095f;
                zinc.Plank(w/2,.068f,edge+sign*.016f,w,.202f,.03f);
                Trough(l.Cap,zinc,new(start,.002f,z),new(finish,.002f,z),.12f);
                zinc.Plank(w/2,-.013f,z,w,.026f,.16f);
                zinc.Beam(new(start,.012f,z),new(outlet,-.074f,z),.037f);
                zinc.Beam(new(outlet,-.074f,z),new(outlet,sign<0?-.125f:-.17f,z),.037f);
            }
            // Turning local X towards the rear puts the low end at the left facade pier.
            float tap=-l.D+(rearSpan?.22f:.26f);
            zinc.Beam(new(outlet,-.125f,-.095f),new(outlet,-.17f,tap),.039f);
            zinc.Beam(new(outlet,-.17f,tap),new(outlet,-.17f,-l.D+.095f),.039f);
        }
        Place(wood,"#f4e3cc",l.Cap,kind:FinishKind.Wood);
        Place(zinc,"#899493",l.Cap,kind:FinishKind.Zinc);
    }

    private void Leader(Lot l,Node3D node,int level)
    {
        leaders.Add((l,node,level));
        var pipe=new Joinery();
        Vector3 At(float y)=>new(.26f,y,.178f);
        pipe.Beam(At(level==0?.29f:0),At(Rise),.046f,"#ddd7bd",10);
        foreach(float y in new[]{.52f,2.02f}){
            pipe.Beam(At(y),At(y+.055f),.055f,"#79776a",10);
            pipe.Plank(.26f,y+.026f,.075f,.072f,.044f,.15f);
        }
        if(level==l.Floors-1 && l.Roof=="kubah")
            pipe.Plank(.26f,3.035f,.179f,.153f,.125f,.235f);
        if(level==0){
            pipe.Beam(At(.29f),new(.26f,.178f,.34f),.046f);
            pipe.Beam(new(.26f,.178f,.34f),new(.26f,.067f,.34f),.046f);
        }
        Place(pipe,"#98a4a2",node,kind:FinishKind.Zinc);
    }

    private void Dak(Lot l)
    {
        var cast=new Joinery();
        var rail=new Joinery();
        // Coping overhangs the parapet on its inward edge, a second rail guards the drop.
        void Guard(Vector3 a,Vector3 b){
            float span=a.DistanceTo(b);
            int n=(int)Ceiling(span/1.35f);
            var up=Vector3.Up;
            var v=b-a;
            cast.Plank((a.X+b.X)/2,.813f,(a.Z+b.Z)/2,Abs(v.X)+.168f,.066f,v.Z==0?.168f:Abs(v.Z)-.168f);
            rail.Beam(a+up*1.035f,b+up*1.035f,.027f);
            for(int i=0;i<n;i++){
                var pin=a.Lerp(b,(float)i/n);
                rail.Beam(pin+up*.84f,pin+up*1.035f,.024f);
                rail.Plank(pin.X,.856f,pin.Z,.1f,.024f,.1f);
            }
        }
        var a=new Vector3(.09f,0,-.09f);var b=new Vector3(l.W-.09f,0,-.09f);
        var drop=Vector3.Forward*(l.D-.18f);
        Guard(a,b);Guard(b,b+drop);Guard(b+drop,a+drop);Guard(a+drop,a);
        rail.Plank(.26f,.064f,.048f,.164f,.128f,.375f);
        rail.Beam(new(.26f,.072f,.178f),new(.26f,0,.178f),.055f);
        // Open-sided cover over the exposed stair flight. Supports stay on the parapet and guard.
        var roof=new Joinery();
        foreach(float z in new[]{-Start,-Start-Run}){
            rail.Beam(new(.09f,.85f,z),new(.09f,2.26f,z),.036f);
            rail.Beam(new(1.34f,.9f,z),new(1.34f,2.56f,z),.036f);
            rail.Beam(new(.09f,2.26f,z),new(1.34f,2.56f,z),.043f);
        }
        foreach(float x in new[]{.09f,.71f,1.34f}){
            float y=2.26f+(x-.09f)*.24f;
            rail.Beam(new(x,y,-Start+.18f),new(x,y,-Start-Run-.18f),.037f);
        }
        for(int i=0;i<56;i++){
            Vector3 Sheet(int j,float x)=>new(x,2.284f+x*.24f+.036f*(j%2),-Start+.18f-j*(Run+.36f)/56);
            roof.Shape.FlatQuad(Sheet(i,.012f),Sheet(i,1.43f),Sheet(i+1,1.43f),Sheet(i+1,.012f),
                new Color(i<12?"#b9b4a5":"#82979b"));
        }
        Place(cast,"#cfc4ae",l.Cap,kind:FinishKind.Concrete);
        Place(rail,"#4d5753",l.Cap,kind:FinishKind.Iron);
        Place(roof,"#ded9ca",l.Cap,kind:FinishKind.Zinc);
    }
}
