using Godot;
using System.Collections.Generic;
using static System.MathF;
using static ArkaAndCitra.RiverCatalogue;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly List<Lot> riverLots=new();
    private void RiverHood(Plot p,Node3D n,Joinery steel)
    {
        var sheets=new Joinery();
        float reach=p.Awning;
        int strips=2*(int)Ceiling(p.W/.131f);
        float height=2.34f;
        Vector3 P(int i,bool eave)=>new(.015f+i*(p.W-.03f)/strips,
            (eave?height:2.54f)+.031f*(i%2),eave?reach:.04f);
        for(int i=0;i<strips;i++){
            bool patch=i/12==(p.Number%3);
            var dye=new Color(patch?"#ba835a":p.Number%3==1?"#678d84":"#919891");
            sheets.Shape.FlatQuad(P(i,false),P(i+1,false),P(i+1,true),P(i,true),dye);
            if(p.Function==Use.Commerce)
                sheets.Plank((i+.5f)*p.W/strips,height-.073f,reach,p.W/strips,.142f,.018f,
                    i/4%2==0?"#e0bf83":"#a33726");
        }
        steel.Plank(p.W/2,height-.026f,reach-.012f,p.W-.04f,.07f,.056f);
        steel.Plank(p.W/2,2.493f,.054f,p.W-.04f,.085f,.11f);
        for(int j=0;j<5;j++){
            float x=.156f+(p.W-.312f)*j/4;
            steel.Beam(new(x,2.496f,.04f),new(x,height-.03f,reach),.029f);
        }
        Place(sheets,"#dbd5bf",n,.6f,FinishKind.Zinc);
    }

    private void RiverBack(Lot l,Plot p,Node3D n,int level)
    {
        float w=p.W,d=p.D;
        var render=new Joinery();var cast=new Joinery();var timber=new Joinery();
        bool bank=p.District==Zone.Bank;
        bool patch=level==p.Storeys-1 && level>0 && p.Number%3!=0;
        void Wall(float x,float y,float z,float width,float height,float depth){
            render.Plank(x,y,z,width,height,depth);
            if(p.Enterable)Solid(n,new(x,y,z),new(width,height,depth));
        }
        foreach(float x in new[]{.071f,w-.071f}){
            bool sideEntry=p.UpperSideDoor && level==1 && x>1f;
            float front=Plot.SideDoorZ+Plot.SideDoorWidth/2;
            float back=Plot.SideDoorZ-Plot.SideDoorWidth/2;
            if(sideEntry){
                // Break the wall only over the existing exterior landing.
                Wall(x,1.5f,(-.15f+front)/2,.142f,3,-.15f-front);
                Wall(x,1.5f,(-d+.15f+back)/2,.142f,3,back+d-.15f);
                Wall(x,2.59f,Plot.SideDoorZ,.142f,.82f,Plot.SideDoorWidth);
                foreach(float z in new[]{front,back})
                    timber.Plank(w+.036f,1.085f,z,.10f,2.17f,.06f,"#675540");
                timber.Plank(w+.039f,2.19f,Plot.SideDoorZ,.107f,.073f,Plot.SideDoorWidth+.10f,"#9c8867");
            }else Wall(x,1.5f,-d/2,.142f,3,d-.30f);
            float outX=x<1?.014f:w-.014f;
            for(int i=0;i<=3;i++){
                float z=-.20f-(d-.40f)*i/3;
                if(!sideEntry || z<back-.08f || z>front+.08f)
                    cast.Plank(outX,1.48f,z,.113f,2.96f,.155f,"#a49578");
            }
            cast.Plank(outX,2.906f,-d/2,.125f,.179f,d-.26f);
            if(patch)for(int i=0;i<22;i++){
                float y=.128f+i*.126f;
                string tone=i%7==0?"#856448":"#987453";
                if(sideEntry && y<2.18f){
                    timber.Plank(outX,y,(-.23f+front)/2,.06f,.119f,-.23f-front,tone);
                    timber.Plank(outX,y,(-d+.23f+back)/2,.06f,.119f,back+d-.23f,tone);
                }else timber.Plank(outX,y,-d/2,.06f,.119f,d-.46f,tone);
            }
            else if(level==0){
                for(int j=0;j<7;j++){
                    int count=10-j;
                    float start=p.Number%2==0?1.04f:d-3.12f;
                    for(int k=0;k<count;k++)cast.Plank(outX,.052f+j*.088f,-start-k*.207f-.102f*(j%2),
                        .046f,.079f,.199f,(k+2*j)%5==0?"#a65d3f":"#8b5039");
                }
            }
        }
        float middle=w*.60f;
        Wall(middle/2,1.5f,-d+.075f,middle,3,.15f);
        Wall((w+middle+1.24f)/2,1.5f,-d+.075f,w-middle-1.24f,3,.15f);
        Wall(middle+.62f,2.65f,-d+.075f,1.24f,.7f,.15f);
        bool access=bank && level==0 && !p.Open;
        // Newly accessible landward homes and the MCK retain the boarded
        // riverside panel, closed to passage. Keep the exterior deck as built.
        if(access && p.Enterable)Solid(n,new(middle+.62f,1.15f,-d+.075f),new(1.24f,2.3f,.15f));
        if(!access){
            Wall(middle+.62f,.48f,-d+.075f,1.24f,.96f,.15f);
            if(p.Enterable)Solid(n,new(middle+.62f,1.63f,-d+.06f),new(1.24f,1.34f,.05f));
            timber.Plank(middle+.62f,.978f,-d-.04f,1.37f,.075f,.234f);
            Box(new(middle+.62f,1.61f,-d+.119f),new(1.21f,1.34f,.019f),"#4d6969",n);
        }
        for(int j=0;j<=6;j++){
            float x=middle+j*1.24f/6;
            timber.Plank(x,access?1.14f:1.63f,-d+.02f,access?.201f:.033f,access?2.28f:1.34f,.089f);
        }
        timber.Plank(middle+.62f,2.32f,-d-.04f,1.38f,.08f,.24f);
        if(bank && level==0){
            // Sorting side is two risers lower than the dry return at the service door.
            float split=w*.42f;
            for(int i=0;i<9;i++){
                float z=-d-.057f-i*.117f;
                timber.Plank(split/2,-p.Drop-.048f,z,split-.10f,.096f,.11f);
                timber.Plank((split+w)/2,-.048f,z,w-split-.10f,.096f,.11f);
                timber.Plank(split,-.048f,z,.103f,.096f,.11f);
                if(p.Drop>0)timber.Plank(split-.194f,-.203f,z,.285f,.086f,.11f);
            }
            Solid(n,new(split/2-.20f,-p.Drop-.055f,-d-.53f),new(split-.52f,.11f,1.06f));
            Solid(n,new((split+w)/2,-.055f,-d-.53f),new(w-split-.02f,.11f,1.06f));
            if(p.Drop>0){
                var step=Group("WashStep",new(split,-.16f,-d-.53f),n);
                step.RotateY(-Mathf.Pi/2);
                Solid(step,new(0,-.047f,.18f),new(1.03f,.08f,.57f),.727f);
            }else Solid(n,new(split-.22f,-.055f,-d-.53f),new(.48f,.11f,1.06f));
            foreach(float x in new[]{.19f,split,w-.19f}){
                float drop=x<split?p.Drop:0;
                cast.Plank(x,-(p.Lift+drop)/2,-d-.879f,.192f,p.Lift-drop,.195f);
                timber.Beam(new(x,-p.Lift+.08f,-d-.88f),new(x,-.10f-drop,-d-.15f),.049f);
                timber.Plank(x,.49f-drop/2,-d-.998f,.066f,.98f+drop,.068f);
            }
            foreach(float y in new[]{.38f,.93f})timber.Plank(w/2,y,-d-1,w-.20f,.055f,.075f);
            Solid(n,new(w/2,.48f,-d-1),new(w-.2f,.96f,.08f));
            if(p.Number%2==0)Laundry(n,new(split+.1f,0,-d-.91f),new(w-.22f,0,-d-.91f));
        }
        Place(render,p.Paint,n,bank?.74f:.45f,FinishKind.Limewash);
        Place(cast,"#ddd4c1",n,.66f,FinishKind.Concrete);
        Place(timber,"#9e7954",n,.49f,FinishKind.Wood);
    }
}
