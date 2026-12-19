using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Additional views; never add these to the fixed comparison series. The
    // manifests describe actual built pieces, not a precomposed diorama.
    private readonly record struct V2ProofRoom(int Key,string Kind,string Piece,string Name,int Floor=0);
    private V2ProofRoom[]? v2ProofSet;
    private V2ProofRoom[] FindV2ProofRooms(){
        (string kind,string label,int prefer,Func<Persil,bool> pred)[] wanted=[
            ("dapur-rendah","v2-dapur-dekat",456705,KAHabited),
            ("mesin-jahit","v2-jahit-dekat",336526,h=>h.Use==7),
            ("lemari-sekat","v2-lemari-dekat",33515,KAHabited),
            ("bak-cuci","v2-cuci-dekat",0,h=>KAHabited(h)&&h.Use==0)];
        var picked=new List<V2ProofRoom>(4);
        foreach(var (kind,label,prefer,pred) in wanted){
            bool found=false;
            foreach(var h in parcels.Where(pred).OrderByDescending(p=>p.Key==prefer).ThenBy(p=>p.Key)){
                if(picked.Any(p=>p.Key==h.Key))continue;
                var p=FitPersil(h);
                var b=p.Levels[0].FirstOrDefault(b=>V2PieceOf(h,b,0)==kind &&
                    (kind!="mesin-jahit" || b.Kind=="Usaha"));
                if(b==null)continue;
                picked.Add(new(h.Key,b.Kind,kind,label));found=true;break;
            }
            if(!found)throw new InvalidOperationException("No actual household/trade candidate for "+kind);
        }
        return picked.ToArray();
    }

    private void CheckV2ProofRooms(){
        traceRoutes=true;
        V2CheckLaneWindows();
        var chosen=v2ProofSet??=FindV2ProofRooms();
        var counts=new Dictionary<string,int>();int walked=0;
        foreach(var t in chosen){
            var h=parcels.First(v=>v.Key==t.Key);
            LeaveHouse();feet=h.Door+h.Out*.49f;
            around.Clear();around.AddRange(parcels.Where(z=>z.Centre.DistanceSquaredTo(h.Centre)<26*26));
            if(h.Entry==null){DropHouse(h);h.Detail=true;RaiseHouse(h);}
            if(!CanWalk(feet) || CanWalk(h.Door))throw new InvalidOperationException("Proof threshold not closed: "+t.Key);
            UseLeaf();var p=visitPlan;
            if(p==null || !h.Open || p.Home!=h)throw new InvalidOperationException("Proof wrong entrance: "+t.Key);
            var b=p.Levels[0].FirstOrDefault(s=>s.Kind==t.Kind&&V2PieceOf(h,s,0)==t.Piece)
                ??throw new InvalidOperationException("Proof missing bay "+t.Piece);
            var fixture=storeys[0].Root.GetChildren().OfType<Node3D>().FirstOrDefault(n=>
                n.HasMeta("kav2_piece")&&n.GetMeta("kav2_piece").AsString()==t.Piece&&
                new Vector2(n.Position.X,n.Position.Z).DistanceSquaredTo(b.C)<.00001f);
            if(fixture==null)throw new InvalidOperationException("Proof missing mesh "+t.Piece);
            CheckV2RoomGeometry(p,counts);
            V2CheckDailyStorage(p,b,fixture);
            var path=p.Routes[0][b.Pad];
            void Move(Vector2 v){
                if(!StrideKota(v-feet)||feet.DistanceSquaredTo(v)>.002f*.002f)
                    throw new InvalidOperationException($"V2 route {t.Piece} {t.Key} blocked at {feet}");
            }
            Move(h.Door);Move(h.Door-h.Out*.42f);
            foreach(var v in path)Move(v);
            if(!CanWalk(b.Pad)||CanWalk(b.C))throw new InvalidOperationException($"V2 furniture solidity {t.Key}/{t.Piece}");
            foreach(var v in path.Reverse())Move(v);
            Move(h.Door+h.Out*.49f);UseLeaf();
            if(h.Open || h.Inside!=null)throw new InvalidOperationException("Proof home left loaded: "+t.Key);
            GD.Print($"KAV2_ROOM_VISIT {t.Name} id={t.Key} piece={t.Piece} bay={t.Kind} path={path.Length} return=ok");
            walked++;
        }
        if(walked!=4 || counts.GetValueOrDefault("bak-cuci")<1)throw new InvalidOperationException("Wet room proof incomplete");
        GD.Print($"KAV2_ROOM_VISITS samples={walked} returned={walked} wash=ok");
        LeaveHouse();around.Clear();
    }
}
