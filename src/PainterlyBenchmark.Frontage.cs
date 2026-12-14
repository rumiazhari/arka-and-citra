using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Roster are through-openings in the infill between the door head and ring beam.
    // Use one continuous collision band above the head, not a body per web.
    private static void Roster(Lot l,Joinery wall,Joinery web,Node3D face,int level)
    {
        float w=l.W;
        wall.Plank(w/2,2.35f,-.075f,w,.16f,.15f);
        wall.Plank(w/2,2.89f,-.075f,w,.22f,.15f);
        Solid(face,new(w/2,2.635f,-.075f),new(w,.73f,.15f));
        float margin=l.Style%3==1?.48f:.25f;
        foreach(float x in new[]{margin/2,w-margin/2})
            wall.Plank(x,2.605f,-.075f,margin,.35f,.15f);
        int bays=(int)((w-2*margin)/.344f);
        float pitch=(w-2*margin)/bays;
        for(int k=0;k<=bays;k++){
            float x=margin+pitch*k;
            web.Plank(x,2.605f,-.054f,.046f,.35f,.167f);
            if(k==bays)break;
            float mid=x+pitch/2;
            switch(l.Style%3){
                case 0:
                    foreach(float y in new[]{2.546f,2.664f})web.Plank(mid,y,-.043f,pitch-.046f,.043f,.128f);
                    break;
                case 1:
                    web.Plank(mid,2.605f,-.052f,pitch-.046f,.044f,.168f);
                    web.Plank(mid,2.605f,-.038f,.04f,.35f,.12f);
                    break;
                default:
                    float step=(k+level)%2==0?.056f:-.056f;
                    web.Plank(mid,2.605f+step,-.06f,pitch-.046f,.049f,.16f);
                    web.Plank(mid,2.605f-step,-.065f,.055f,.185f,.134f);
                    break;
            }
        }
    }

    private static float Projection(Lot l)=>l.Shop?1.1f:l.Style%2==0?.62f:.41f;
    private void Canopy(Lot l,Node3D node,Joinery steel)
    {
        float w=l.W, over=Projection(l);
        RecordProjection(l,"canopy",0,w,0,over);
        var skin=new Joinery();
        var timber=new Joinery();
        bool cloth=l.Id is "Warung" or "Kios";
        int strips=cloth?20:2*(int)Ceiling(w/.155f);
        float top=2.46f,edge=l.Shop?2.24f:2.32f;
        float Fold(int i)=>cloth?0:(i%2==0?.022f:0);
        Vector3 P(int i,bool outer)=>new(w*i/strips,(outer?edge:top)+Fold(i),outer?over:.064f);
        for(int i=0;i<strips;i++){
            string dye=cloth?(i%4<2?"#e7c891":"#a84e32"):
                (l.Style%4) switch {0=>"#73978d",1=>"#8c9aa3",2=>"#998977",_=>"#677e86"};
            skin.Shape.FlatQuad(P(i,false),P(i+1,false),P(i+1,true),P(i,true),new Color(dye));
            if(cloth)skin.Plank(w*(i+.5f)/strips,edge-.056f,over,w/strips,.112f,.018f,dye);
        }
        steel.Plank(w/2,top-.025f,.064f,w,.078f,.105f);
        steel.Plank(w/2,edge-.026f,over-.026f,w,.054f,.059f);
        timber.Plank(w/2,edge-.058f,over+.02f,w,.089f,.041f);
        int sections=(int)Ceiling((w-.74f)/1.45f);
        for(int i=0;i<=sections;i++){
            float x=.37f+(w-.74f)*i/sections;
            steel.Beam(new(x,top-.03f,.064f),new(x,edge-.03f,over),.028f);
            // Diagonal knees only at piers. Maintain headroom across the door.
            if(i==0||i==sections){
                steel.Plank(x,2.22f,.132f,.091f,.41f,.043f);
                steel.Beam(new(x,2.06f,.138f),new(x,edge-.024f,over-.045f),.025f);
            }
        }
        Place(skin,"#ffffff",node,.44f,cloth?FinishKind.Fabric:FinishKind.Zinc);
        if(!cloth)Place(timber,l.Style%2==0?"#3e6158":"#805239",node,kind:FinishKind.Wood);
    }

    private void MountBoard(Lot l,Node3D front)
    {
        if(front.GetNodeOrNull<Node3D>("Fascia") is not {} board)return;
        float half=Min(l.W-.35f,3.15f)/2;
        // Mount the board above the drip edge so a pedestrian sees the whole name.
        board.Position=new(l.W/2,2.535f,Projection(l)-.035f);
        var frame=new Joinery();
        foreach(float x in new[]{-half+.14f,half-.14f}){
            frame.Plank(x,-.096f,-.065f,.036f,.506f,.042f);
            frame.Beam(new(x,.158f,-.07f),new(x,-.015f,-board.Position.Z+.08f),.019f);
        }
        foreach(float y in new[]{-.22f,.22f})frame.Plank(0,y,.057f,half*2,.027f,.021f);
        Place(frame,"#47463c",board,kind:FinishKind.Iron);
    }

    private static void Balcony(float start,float end,float depth,Joinery metal,Joinery concrete)
    {
        float width=end-start;
        concrete.Plank((start+end)/2,-.102f,depth+.023f,width,.109f,.056f,"#c2b8a3");
        foreach(float x in new[]{start,end}){
            metal.Plank(x,.47f,depth,.057f,.94f,.057f);
            metal.Plank(x,.47f,.075f,.057f,.94f,.057f);
            for(float z=.17f;z<depth-.06f;z+=.126f)
                metal.Plank(x,.46f,z,.022f,.92f,.022f);
            metal.Plank(x,.14f,depth/2,.031f,.038f,depth);
        }
        metal.Plank((start+end)/2,.14f,depth,width,.038f,.034f);
        int bays=(int)Ceiling((width-.28f)/1.7f);
        for(int i=0;i<=bays;i++){
            float x=start+.14f+(width-.28f)*i/bays;
            // Stepped concrete corbels from the floor beam to the cantilever.
            concrete.Plank(x,-.214f,depth*.41f,.135f,.108f,depth*.82f);
            concrete.Plank(x,-.308f,depth*.22f,.132f,.08f,depth*.44f);
        }
    }
}
