using Godot;
using System.Collections.Generic;
using System.Linq;
using System;
using ArkaAndCitra.Population;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private readonly record struct KAV2TradeSpot(Vector2 P,Vector2 Face,Activity Pose);
    private readonly Dictionary<int,List<KAV2TradeSpot>> kav2TradePoses=new();
    private List<KAV2TradeSpot> KAV2FindTradeSpots(Persil h,KAV2Front bay)
    {
        var fits=new List<KAV2TradeSpot>();
        var neighbors=KAV2NearParcels(h);
        float outer=Mathf.Sign(bay.X);
        Activity pose=h.Use switch{
            2 or 9=>Activity.Crouch,
            6 or 7=>Activity.Fold,
            5 or 11 or 14=>Activity.Carry,
            _=>Activity.Stand
        };
        // Work from the end of a table when there is room; then try its
        // outer front quarter. Neither stance is plotted at the entrance.
        (Vector2 p, Vector2 work)[] tests=[
            (bay.At(outer*(bay.W*.50f+Body+.088f),0),bay.At(outer*bay.W*.38f,0)),
            (bay.At(outer*bay.W*.27f,bay.D*.50f+Body+.105f),bay.At(outer*bay.W*.27f,bay.D*.18f)),
            (bay.At(-outer*bay.W*.28f,bay.D*.50f+Body+.105f),bay.At(-outer*bay.W*.28f,bay.D*.18f))];
        foreach(var (p,t) in tests){
            if(!KADensityClear(p)||bay.Touch(p,Body+.022f))continue;
            bool safe=true;
            foreach(var edge in KAV2StreetEdges(p))
                if(KADensityDistance(p,edge.a,edge.b)<Body*2+.103f){safe=false;break;}
            if(safe)for(int j=1;j<KALinksWalk.Length;j++){
                if(KADensityDistance(p,KALinksWalk[j-1],KALinksWalk[j])<Body*2+.11f){safe=false;break;}
            }
            if(safe)foreach(var n in neighbors){
                if(KADensityDistance(p,n.Door-n.Out*.10f,n.Door+n.Out*1.50f)<Body*2+.10f ||
                    Geometry2D.IsPointInPolygon(p,n.V)){safe=false;break;}
                if(n.Centre.DistanceSquaredTo(p)>225)continue;
                for(int j=0;j<n.V.Length;j++)
                    if(KADensityDistance(p,n.V[j],n.V[(j+1)%n.V.Length])<Body+.05f){safe=false;break;}
                if(!safe)break;
            }
            if(safe)foreach(var c in kav2Courts.Values){
                if(KADensityDistance(p,c.At(0,.31f),c.Seed.Toward)<Body*2+.105f){safe=false;break;}
            }
            if(safe){
                float reach=p.DistanceTo(t);
                if(reach<.32f||reach>.87f)continue;
                fits.Add(new(p,p.DirectionTo(t),pose));
            }
        }
        return fits;
    }
    private void KAV2CheckTradeStances()
    {
        int sample=0,possible=0;
        var kinds=new HashSet<int>();
        foreach(var g in parcels.Where(h=>kav2FrontByParcel.TryGetValue(h.Key,out var b)&&b!=null)
                                 .GroupBy(h=>h.Use)){
            // Three examples per observed trade, rather than a full new
            // district scan in the ordinary route smoke.
            foreach(var h in g.OrderBy(h=>h.Key).Take(3)){
                sample++;var b=kav2FrontByParcel[h.Key]!;
                var fits=KAV2FindTradeSpots(h,b);
                foreach(var t in fits){
                    if(Abs(t.Face.Length()-1)>.004f || b.Touch(t.P,Body+.018f) ||
                       KADensityDistance(t.P,h.Door-h.Out*.1f,h.Door+h.Out*1.5f)<Body*2+.095f)
                        throw new InvalidOperationException($"KAV2 pekerja di jalur/benda {h.Key}");
                }
                if(fits.Count>0){possible++;kinds.Add(h.Use);}
            }
        }
        if(possible<4 || kinds.Count<3)throw new InvalidOperationException($"KAV2 pedagang aman terlalu sedikit: {possible}/{sample}");
        GD.Print($"KAV2TRADE contoh={sample} posisi_layak={possible} jenis={kinds.Count} pintu=aman");
    }
    private bool KAV2TradeStance(Persil h,out Vector2 p,out Vector2 f,out Activity pose)
    {
        p=f=default;pose=Activity.Stand;
        if(h.Shell==null||!h.Detail||h.Use<1||h.Use>14||
           !kav2FrontByParcel.TryGetValue(h.Key,out var bay)||bay==null)return false;
        if(!kav2TradePoses.TryGetValue(h.Key,out var possible)){
            possible=KAV2FindTradeSpots(h,bay);kav2TradePoses.Add(h.Key,possible);
        }
        // Recheck current runtime movement and neighbours/player, including
        // folded doors and any later integration of a physical forecourt.
        foreach(var t in possible)if(RoomForPerson(t.P)){
            p=t.P;f=t.Face;pose=t.Pose;return true;
        }
        return false;
    }
}
