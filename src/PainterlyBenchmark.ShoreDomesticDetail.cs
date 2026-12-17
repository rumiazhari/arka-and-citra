using Godot;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // A compact room can change uses without changing its furniture plan.
    // Cite Ellisa, Coping with Crowding (Cikini field cases, plans pp. 204–206):
    // shared multipurpose and storage surfaces, not a decorative object count.
    // Kits are invented composites, not claims about named residents.
    private enum ShoreDomesticUse { Everyday, ClothCare, WaterAndMeals, Lessons, Tailoring, Tea, Packing, Refill }

    private void ShoreDomesticDetail(Node3D room,string id,Vector3 tableTop,Vector2 tableSize,
        Vector3? shelfTop=null,Vector2? shelfSize=null)
    {
        // Keep the baseline render and existing furnishings of this hand-built
        // room. The other pilots deliberately use different tabletop functions.
        if(id=="Kali-1-20")return;
        // The two banks and the upper alleys share trades. Assign each
        // surface explicitly so changing construction order cannot move a kit.
        var use=id switch {
            "Kali-1-02" or "Kali-1-08" or "Kali-1-14" or "Kali-1-23" or "Kali-2-31" or "Kali-2-38" or "Kali-2-47" or "Kali-2-50" or "DI-04" or "DI-13" or "DI-29" => ShoreDomesticUse.Lessons,
            "Kali-1-03" or "Kali-1-06" or "Kali-1-11" or "Kali-1-16" or "Kali-1-25" or "Kali-2-29" or "Kali-2-36" or "Kali-2-42" or "Kali-2-51" or "DI-02" or "DI-15" or "DI-27" => ShoreDomesticUse.Tailoring,
            "Kali-1-01" or "Kali-1-12" or "Kali-1-19" or "Kali-1-22" or "Kali-2-30" or "Kali-2-35" or "Kali-2-44" or "Kali-2-52" or "DI-07" or "DI-24" => ShoreDomesticUse.ClothCare,
            "Kali-1-04" or "Kali-1-09" or "Kali-1-15" or "Kali-1-26" or "Kali-2-28" or "Kali-2-37" or "Kali-2-45" or "Kali-2-53" or "DI-11" or "DI-18" or "DI-31" => ShoreDomesticUse.WaterAndMeals,
            "Kali-1-05" or "Kali-1-13" or "Kali-1-21" or "Kali-1-27" or "Kali-2-34" or "Kali-2-43" or "Kali-2-49" or "DI-05" or "DI-16" or "DI-32" => ShoreDomesticUse.Tea,
            "Kali-1-07" or "Kali-1-17" or "Kali-1-24" or "Kali-2-32" or "Kali-2-40" or "Kali-2-46" or "Kali-2-54" or "DI-09" or "DI-25" or "DI-33" => ShoreDomesticUse.Packing,
            "Kali-1-10" or "Kali-1-18" or "Kali-2-33" or "Kali-2-39" or "Kali-2-41" or "Kali-2-48" or "DI-22" or "DI-28" => ShoreDomesticUse.Refill,
            _=>ShoreDomesticUse.Everyday
        };
        workSurfaces[id]=use.ToString();
        int seed=0;
        foreach(char c in id) seed=(seed*43+c)%9973;
        string[] enamel=["#8eaa9e","#d4c7a5","#a9735f","#77928d"];
        string[] textile=["#6f827d","#9b8067","#a87058","#918878"];
        var cloth=new Joinery();var ware=new Joinery();var metal=new Joinery();
        int placed=0;

        // Only already existing support rectangles are attachable, using +X
        // right, +Z toward the doorway. No new furniture, rail or wall support
        // is implied when dimensions are absent. Negative Y is never used.
        void DressSurface(Vector3 origin,Vector2 size,bool shelf)
        {
            if(!origin.IsFinite()||!size.IsFinite()||size.X<.13f||size.Y<.14f)return;
            var safe=new Rect2(new Vector2(origin.X,origin.Z)-size*.5f+new Vector2(.012f,.012f),
                size-new Vector2(.024f,.024f));
            var booked=new List<Rect2>();
            Vector3 At(float u,float v)=>origin+new Vector3(u*size.X,.002f,v*size.Y);
            bool Reserve(Vector3 q,float w,float d){
                var rect=new Rect2(q.X-w*.5f,q.Z-d*.5f,w,d);
                if(w<=0||d<=0||!safe.Encloses(rect)||booked.Exists(other=>other.Grow(.010f).Intersects(rect)))
                    return false;
                booked.Add(rect);
                placed++;
                return true;
            }
            void Cup(Vector3 q,float r,int dye){
                if(!Reserve(q,2*r,2*r))return;
                float h=r*1.54f;
                string color=Pick(enamel,seed+dye);
                Spin(ware,q,color,(r*.72f,0),(r*.98f,h*.85f),(r,h),
                    (r*.86f,h),(r*.60f,.015f),(.003f,.015f));
                Spin(ware,q,"#52685e",(r*.98f,h*.92f),(r,h*.97f),(r,h));
            }
            void Stack(Vector3 q,float r,int layers){
                if(!Reserve(q,r*2,r*2))return;
                for(int j=0;j<layers;j++){
                    var p=q+Vector3.Up*(j*.014f);
                    float width=r*(1-.047f*j);
                    Spin(ware,p,j%2==0?"#dbc9ab":"#aebfae",
                        (0,0),(width*.51f,0),(width*.76f,.008f),(width,.022f),(width*.956f,.026f),
                        (width*.70f,.014f),(.003f,.014f));
                    Spin(ware,p,"#779180",(width,.022f),(width*.963f,.026f));
                }
            }
            void Bottle(Vector3 q,float r,float h,string pigment){
                if(!Reserve(q,r*2,r*2))return;
                Spin(ware,q,pigment,(r*.78f,0),(r,.023f),(r,h*.71f),
                    (r*.78f,h*.91f),(r*.47f,h*.94f),(r*.47f,h),(0,h));
                Spin(ware,q,"#8b8a76",(r*.45f,h),(r*.55f,h+.010f),(r*.55f,h+.025f),(0,h+.025f));
            }
            void Tin(Vector3 q,float r){
                if(!Reserve(q,r*2,r*2))return;
                Spin(metal,q,"#9b865e",(0,0),(r*.95f,0),(r,.043f),(r*.96f,.048f),(0,.049f));
                Spin(metal,q,"#797969",(r*.92f,.040f),(r,.043f),(r,.050f),(r*.90f,.053f),(0,.053f));
            }
            void Fold(Vector3 q,float w,float d,bool patterned){
                if(!Reserve(q,w,d))return;
                string col=Pick(textile,seed+(shelf?2:0));
                for(int j=0;j<3;j++){
                    float inset=j*.008f;
                    cloth.Plank(q.X+inset*.22f,q.Y+.010f+j*.014f,q.Z-inset*.22f,
                        w-inset,.019f,d-inset,j==1?"#a2967b":col);
                }
                if(patterned){
                    for(int j=0;j<4;j++)
                        cloth.Plank(q.X,q.Y+.049f,q.Z+d*(.22f+j*.055f),
                            w*.88f,.005f,d*.018f,j%2==0?"#b9a67c":"#63756a");
                    for(int j=0;j<8;j++)
                        cloth.Beam(q+new Vector3(w*(j/8f-.43f),.017f,d*.43f),
                            q+new Vector3(w*(j/8f-.41f),.010f,d*.48f),.0035f,"#ad987d",4);
                }
            }
            void SoapTray(Vector3 q){
                float w=Min(.173f,size.X*.70f),d=Min(.107f,size.Y*.30f);
                if(!Reserve(q,w,d))return;
                metal.Plank(q.X,q.Y+.013f,q.Z,w,.026f,d,"#8f987b");
                metal.Plank(q.X,q.Y+.038f,q.Z,w*.56f,.031f,d*.54f,"#cec29b");
                for(int j=-1;j<=1;j++)
                    metal.Plank(q.X+w*.25f+j*w*.045f,q.Y+.026f,q.Z,.008f,.003f,d*.70f,"#565f50");
            }
            if(shelf){
                // Retain storage above the floor, not a new collidable shelf.
                Fold(At(-.19f,-.06f),Min(.201f,size.X*.42f),Min(.131f,size.Y*.69f),true);
                Tin(At(.25f,.09f),Min(.060f,Min(size.X*.16f,size.Y*.31f)));
                return;
            }
            switch(use){
                case ShoreDomesticUse.Lessons:
                    var paper=At(0,-.12f);
                    float pw=Min(.225f,size.X*.77f),pd=Min(.183f,size.Y*.56f);
                    if(Reserve(paper,pw,pd)){
                        cloth.Plank(paper.X,paper.Y+.008f,paper.Z,pw,.016f,pd,"#486161");
                        cloth.Plank(paper.X,paper.Y+.019f,paper.Z,pw*.94f,.009f,pd*.95f,"#d6c7a4");
                        for(int j=0;j<6;j++)
                            cloth.Plank(paper.X-pw*.13f,paper.Y+.024f,paper.Z+(j-3)*pd*.12f,
                                pw*(j==5?.21f:.53f),.002f,.003f,"#787364");
                        metal.Beam(paper+new Vector3(pw*.27f,.028f,-pd*.4f),
                            paper+new Vector3(pw*.38f,.028f,pd*.37f),.005f,"#b47640");
                    }
                    Tin(At(.09f,.32f),Min(.046f,size.Y*.11f));
                    break;
                case ShoreDomesticUse.Tailoring:
                    Fold(At(.06f,-.21f),Min(.21f,size.X*.7f),Min(.17f,size.Y*.4f),true);
                    for(int j=-1;j<=1;j++){
                        var spool=At(.24f*j,.21f);
                        float r=Min(.026f,size.X*.09f);
                        if(Reserve(spool,2*r,2*r))
                            Spin(ware,spool,Pick(textile,seed+j+1),(r,0),(r,.008f),(r*.73f,.01f),
                                (r*.73f,.058f),(r,.06f),(r,.068f),(0,.068f));
                    }
                    break;
                case ShoreDomesticUse.Tea:
                    Bottle(At(.08f,-.20f),Min(.064f,size.X*.25f),.205f,"#866345");
                    Cup(At(-.20f,.23f),Min(.052f,size.X*.18f),1);
                    Cup(At(.20f,.23f),Min(.052f,size.X*.18f),2);
                    break;
                case ShoreDomesticUse.Packing:
                    for(int j=-1;j<=1;j++){
                        var box=At(.06f*j,.26f*j);
                        float bw=Min(size.X*.62f,.18f),bd=Min(.12f,size.Y*.21f);
                        if(!Reserve(box,bw,bd))continue;
                        cloth.Plank(box.X,box.Y+.034f,box.Z,bw,.068f,bd,j==1?"#9d724a":"#a79462");
                        cloth.Plank(box.X,box.Y+.035f,box.Z,.009f,.072f,bd+.002f,"#d2be89");
                    }
                    break;
                case ShoreDomesticUse.Refill:
                    Bottle(At(0,-.16f),Min(.102f,Min(size.X*.39f,size.Y*.26f)),.29f,"#578483");
                    Tin(At(-.08f,.29f),Min(.065f,size.Y*.13f));
                    break;
                case ShoreDomesticUse.ClothCare:
                    // Near-bank wash deck's dry folding and cloth-care area.
                    Fold(At(-.035f,-.23f),Min(.217f,size.X*.77f),Min(.221f,size.Y*.34f),true);
                    SoapTray(At(.10f,.055f));
                    Tin(At(-.11f,.312f),Min(.074f,size.X*.29f));
                    break;
                case ShoreDomesticUse.WaterAndMeals:
                    // Far-bank share: covered refill jar, enamel cup and two
                    // cleaned plates stacked to give the table back for work.
                    Stack(At(-.12f,-.24f),Min(.135f,size.X*.36f),3);
                    Bottle(At(.18f,.24f),Min(.086f,size.X*.23f),.151f,"#6c8f83");
                    Cup(At(-.22f,.26f),Min(.050f,size.X*.18f),1);
                    break;
                default:
                    Fold(At(-.14f,-.22f),Min(.18f,size.X*.63f),Min(.172f,size.Y*.38f),seed%3==0);
                    Cup(At(.18f,.21f),Min(.053f,Min(size.X*.25f,size.Y*.24f)),0);
                    break;
            }
        }
        DressSurface(tableTop,tableSize,false);
        if(shelfTop is {} top && shelfSize is {} size)
            DressSurface(top,size,true);
        if(placed==0)return;
        var content=Group("BendaRumah",Vector3.Zero,room);
        if(cloth.Shape.Triangles>0)Place(cloth,"#b6ad96",content,.48f,FinishKind.Fabric);
        if(ware.Shape.Triangles>0)Place(ware,"#d7cfb7",content,.36f,FinishKind.Ceramic);
        if(metal.Shape.Triangles>0)Place(metal,"#b8b095",content,.44f,FinishKind.Paint);
        GD.Print($"SHORE DOMESTIC {id} {use} supported_objects={placed}");
    }
}
