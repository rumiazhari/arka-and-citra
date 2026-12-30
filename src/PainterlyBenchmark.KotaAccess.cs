using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Kulsum's rendered capsule radius is 0.2847 m. Movement is subdivided
    // so a thin sliding panel cannot be crossed in a single physics update.
    private const float Body=.29f;
    private HousePlan? visitPlan;
    private int level;
    private int flight=-1; // lower endpoint of the occupied flight
    private bool Indoors=>visitPlan is {} p && (level>0 || flight>=0 || Geometry2D.IsPointInPolygon(feet,p.Home.V));
    private void LeaveHouse(){
        if(visitPlan is {} active){
            active.Home.Open=false;KAV2DoorBounce(null);LuruskanTetangga(null);
            // In play the household goes on living behind its door; elsewhere
            // the rooms are put away at once.
            if(!HuniTitipkan(active)){PintuKe(active.Home,false,true);HuniBongkar(active);}
        }
        visitPlan=null;level=0;flight=-1;lantai=0;naik=-1;
    }
    private (Persil? front,Space? room) NearestLeaf(){
        if(flight>=0 || DiAtas)return (null,null);
        bool inside=Indoors;
        var h=inside?visitPlan!.Home:around.MinBy(p=>p.Door.DistanceSquaredTo(feet));
        float d=level==0 && h!=null?h.Door.DistanceTo(feet):999;
        Space? nearest=null;
        if(inside)foreach(var bay in visitPlan!.Levels[level]){
            if(!bay.Pintu || Abs(bay.Local(feet).X)>bay.W*.5f+.15f)continue;
            var q=bay.Local(feet).Abs();float distance=new Vector2(Max(0,q.X-bay.W*.5f),q.Y).Length()+.1f*q.X;
            if(distance>=d)continue;
            nearest=bay;d=distance;
        }
        if(d>1.32f)return (null,null);
        return nearest!=null?(null,nearest):(h,null);
    }
    private void UseLeaf(){
        var (h,room)=NearestLeaf();
        if(room!=null){
            if(room.Open && Abs((feet-room.C).Dot(room.D))<Body+.06f)return;
            room.Open=!room.Open;
            PasangDaun(room);
            if(visitPlan!=null)KAV2DoorBounce(visitPlan);
            return;
        }
        if(h==null || h.Entry==null)return;
        if(h.Open && Abs((feet-h.Door).Dot(h.Out))<Body+.03f)return;
        bool buka=!(h.Open||visitPlan?.Home!=h&&h.BukaKe>0);
        if(visitPlan?.Home!=h){
            LeaveHouse();
            HuniKunjungi(HuniAmbil(h)??FitPersil(h));
        }
        h.Open=buka;PintuKe(h,buka,!pintuHidup);HuniPintuPemain(h,buka);
        if(!h.Open && !Indoors)LeaveHouse();
        else KAV2DoorBounce(visitPlan);
        ShowStorey();
    }
    private void HuniKunjungi(HousePlan plan){
        visitPlan=plan;BangunRumah(plan);LuruskanTetangga(plan);
    }

    private static bool HitsSpace(Space bay,Vector2 pos){
        if(bay.Lunak || bay.Pintu && bay.Open)return false;
        var t=bay.Local(pos).Abs()-new Vector2(bay.W*.5f,bay.L*.5f);
        return new Vector2(Max(0,t.X),Max(0,t.Y)).LengthSquared()<Body*Body;
    }
    private static float ServiceDepth(Space b)=>b.Kind switch{
        "WC" or "Wudu"=>.65f,_=>Min(1.27f,b.L-.91f)
    };
    private bool InsideClear(Vector2 to,out int next,out int stair){
        next=level;stair=flight;
        if(visitPlan is not {} active)return true;
        if(active.Flight is {} s){
            float half=s.L/2;
            var a=s.Local(feet);var b=s.Local(to);
            if(flight>=0){
                if(Abs(b.X)>s.W/2-Body-.025f)return false;
                if(b.Y<=-half){next=flight;stair=-1;}
                if(b.Y>=half){next=flight+1;stair=-1;}
                if(stair>=0)return true;
            }else if(new Vector2(Max(0,Abs(b.X)-s.W/2),Max(0,Abs(b.Y)-half)).Length()<Body){
                bool low=a.Y<=-half && level<active.Home.Floors-1;
                bool high=a.Y>=half && level>0;
                if(!low && !high)return false;
                float side=Max(0,s.W/2-Abs(b.X)-.025f),end=Max(0,Abs(b.Y)-half);
                if(side*side+end*end<Body*Body)return false;
                if(Abs(b.Y)<half)stair=low?level:level-1;
            }
        }
        foreach(var bay in active.Levels[next])if(HitsSpace(bay,to))return false;
        return stair>=0||!HuniTerhalang(active,next,to);
    }
    // The street as everybody else walks it, whichever floor Arka is on.
    private bool CanWalkLuar(Vector2 q){
        if(visitPlan==null&&level==0)return CanWalk(q);
        var (p,l,f)=(visitPlan,level,flight);visitPlan=null;level=0;flight=-1;bool boleh=CanWalk(q);(visitPlan,level,flight)=(p,l,f);return boleh;
    }
    private bool StrideKota(Vector2 delta){
        int count=Math.Max(1,(int)Ceiling(delta.Length()/.075f));
        var origin=feet;
        for(int i=0;i<count;i++){
            var to=DiAtas?feet+delta/count:origin+delta*((i+1f)/count);
            if(DiAtas || !Indoors && TkMasukTangga(to,delta)){
                if(DiAtas && feet!=to && !TkLangkah(to,delta))return i>0;
                origin=feet-delta*((i+1f)/count);continue;
            }
            if(!CanWalk(to) && !(HuniMasuki(to,delta) && CanWalk(to)) || !InsideClear(to,out int f,out int s))return i>0;
            feet=to;level=f;flight=s;
        }
        return true;
    }
    private Vector3 WalkingPoint(){
        if(DiAtas)return TkTitik();
        var p=GroundAt(feet,.075f);
        if(!Indoors)p.Y=KaShoulderFloor(feet,KaRaiseFeetToDeck(feet,p.Y));
        if(visitPlan is not {} a)return p;
        if(flight>=0 && a.Flight is {} s)
            p.Y=a.Base+a.Rise*(flight+.5f+s.Local(feet).Y/s.L);
        else if(Indoors)p.Y=a.Base+level*a.Rise;
        else if(a.Home.Open)p.Y=Mathf.Lerp(p.Y,a.Base,1-Mathf.SmoothStep(0,.44f,feet.DistanceTo(a.Home.Door)));
        return p;
    }
}
