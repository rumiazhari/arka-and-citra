using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // These new candidate-only shots complement (not replace) the unchanged
    // entrance comparison. The camera does not clip through the front to get inside.
    private void V2AisleStart(bool pictures)
    {
        v2Pictures=pictures;v2Route=V2Aisles().GetEnumerator();
        if(!pictures)V2ProofTick();
    }
    private IEnumerable<V2Pose> V2Aisles()
    {
        foreach(var (key,depth,name) in new[]{(915266,1.78f,"rumah-sesudah-tiga-langkah"),(604423,2.22f,"lorong-pasar-dalam")}){
            var h=parcels.Single(p=>p.Key==key);LeaveHouse();var outside=h.Door+h.Out*.49f;
            feet=outside;lastBlock=new(-500,-500);StreamKota();SetFirstPerson(true);
            void Need(bool ok,string why){if(!ok)throw new InvalidOperationException($"Aisle camera {key}: {why} at {feet}");}
            void Go(Vector2 dest){Need(StrideKota(dest-feet) && feet.DistanceTo(dest)<.003f,"blocked approach");}
            void Use(){using var e=new InputEventKey{Keycode=Key.E,Pressed=true};KotaInput(e);}
            Need(!h.Open && !CanWalk(h.Door) && CanWalk(feet),"closed arrival");
            Use();Need(h.Open && visitPlan?.Home==h,"wrong entrance");
            Go(h.Door-h.Out*.42f);float maju=depth; // furniture decides how far straight ahead is free
            while(maju>.5f&&visitPlan!.Levels[0].Any(b=>HitsSpace(b,h.Door-h.Out*maju)))maju-=.05f;
            StrideKota(h.Door-h.Out*maju-feet);Need(Indoors && CanWalk(feet),"eye point not usable");
            var plan=visitPlan!;Vector2 target;string detail;
            if(key==915266){
                var kitchen=plan.Levels[0].First(b=>b.Kind.StartsWith("Kompor"));
                target=kitchen.C;detail=kitchen.Kind;
                if(target.DistanceTo(feet)<.67f)target-=h.Out*.72f;
            }else{
                var bay=plan.Levels[0].Where(b=>b.Kind=="Lapak" && (b.C-h.Door).Dot(-h.Out)>3.5f)
                    .OrderBy(b=>Mathf.Abs(Mathf.Abs((-h.Out).AngleTo(feet.DirectionTo(b.C)))-Mathf.DegToRad(25)))
                    .ThenBy(b=>b.C.X).ThenBy(b=>b.C.Y).FirstOrDefault();
                Need(bay!=null,"no rear vendor in the actual plan");target=bay!.C;detail=bay.Kind;
            }
            float y=plan.Base+(key==915266?.82f:.89f)-Grade(target);
            GD.Print("KAV2_AISLE "+JsonSerializer.Serialize(new{id=key,view=name,depth,focus=detail,camera_x=feet.X,camera_z=feet.Y,target_x=target.X,target_z=target.Y}));
            yield return new(name,target,y);
            Go(h.Door-h.Out*.42f);Go(outside);Use();Need(!h.Open&&visitPlan==null&&!Indoors,"return outside");
        }
        GD.Print("KAV2_AISLES actual_entrances=2 walked_inside=2 returns=2");
    }
}
