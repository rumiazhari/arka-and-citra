using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool traceRoutes;
    private void AuditEntrance(Persil h){
        var key=BlockOf(h.Door);
        var a=h.Door+h.Out*.42f;
        var b=h.Door-h.Out*.42f;
        if(!Geometry2D.IsPointInPolygon(b,h.V) || Geometry2D.IsPointInPolygon(a,h.V))
            throw new InvalidOperationException("Wrong entrance orientation");
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
            if(blocks.TryGetValue(key+new Vector2I(x,z),out var block))
            foreach(var q in block){
                if(q.Centre.DistanceSquaredTo(h.Door)>400)continue;
                if(q!=h && q.Door.DistanceTo(a)<.421f)throw new InvalidOperationException("Competing entry");
                for(int i=q==h?1:0;i<q.V.Length;i++){
                    var s=q.V[i];var t=q.V[(i+1)%q.V.Length];
                    if(Geometry2D.GetClosestPointsBetweenSegments(s,t,a,b) is var line &&
                        line[0].DistanceTo(line[1])<Body)
                        throw new InvalidOperationException($"Passage blocked by {q.Key}");
                }
            }
    }
    // Walk the runtime capsule, not the lattice: through the front door, over
    // every threshold in both directions, along every flight of stairs.
    private int AuditJalan(HousePlan plan,bool semua){
        var h=plan.Home;int pintu=0;
        around.Clear();around.Add(h);
        visitPlan=plan;level=0;flight=-1;h.Open=true;
        void Ke(Vector2 end,string label){
            if(!StrideKota(end-feet) || feet.DistanceTo(end)>.002f)
                throw new InvalidOperationException($"Blocked {label} {feet.DistanceTo(end):F2} m, floor {level} at {plan.Lokal(feet)} to {plan.Lokal(end)}: {string.Join(',',plan.Levels[level].Where(b=>HitsSpace(b,feet+(end-feet).Normalized()*.074f)).Select(b=>b.Kind+b.Kotak))} | {string.Join(' ',plan.Denah[level].Ruang.Select(r=>r.Jenis+r.R+r.Pintu.Lubang))}");
        }
        try{
            feet=h.Door+h.Out*.42f;Ke(h.Door-h.Out*.42f,"entrance");
            if(NearestLeaf() is not {front:{} depan} || depan!=h)throw new InvalidOperationException("Front latch out of reach");
            for(level=0;level<h.Floors;level++){
                foreach(var b in plan.Levels[level].Where(b=>b.Pintu)){
                    if(!new[]{(0f,.40f),(0,.34f),(-.2f,.36f),(.2f,.36f),(-.3f,.40f),(.3f,.40f)}.Any(q=>{feet=b.At(q.Item1,-q.Item2);return !plan.Levels[level].Any(o=>HitsSpace(o,feet))&&NearestLeaf().room==b;}))
                        throw new InvalidOperationException("Latch outside "+b.Nama);
                    feet=b.C-b.D*.40f;b.Open=false;StrideKota(b.D*.80f);if((feet-b.C).Dot(b.D)>-.2f)throw new InvalidOperationException("Closed door lets through "+b.Nama);
                    feet=b.C-b.D*.40f;b.Open=true;Ke(b.C+b.D*.40f,"door "+b.Nama);
                    Ke(b.C-b.D*.40f,"door back "+b.Nama);pintu++;
                }
                if(semua){
                    var k=plan.Kisi[level];feet=level==0?h.Door-h.Out*.42f:plan.Flight!.Landing;
                    foreach(var p in k.Wajib){
                        var rute=k.Rute(p)??throw new InvalidOperationException("No route");
                        foreach(var q in rute)Ke(plan.Dunia(q.x,q.z),"route");
                        for(int i=rute.Count-1;i>=0;i--)Ke(plan.Dunia(rute[i].x,rute[i].z),"route back");
                    }
                }
                if(level<h.Floors-1){var s=plan.Flight!;int ini=level;feet=s.Pad;Ke(s.Landing,"up");Ke(s.Pad,"down");level=ini;}
            }
        }finally{LeaveHouse();around.Clear();}
        return pintu;
    }
    private static void AuditBentuk(HousePlan plan){
        var h=plan.Home;
        for(int f=0;f<h.Floors;f++){
            var l=plan.Denah[f];var padat=plan.Levels[f].Where(b=>!b.Lunak&&!b.Pintu).ToList();
            foreach(var r in l.Ruang){
                if(!l.DiDalam(r.R))throw new InvalidOperationException($"{r.Jenis} outside the walls");
                foreach(var q in l.Ruang)if(q!=r&&q.R.Kena(r.R))throw new InvalidOperationException($"{r.Jenis} overlaps {q.Jenis}");
                if(l.Tangga is {} t&&t.Kena(r.R))throw new InvalidOperationException($"{r.Jenis} in the stairwell");
            }
            for(int i=0;i<padat.Count;i++){
                var b=padat[i];
                if(!l.DiDalam(b.Kotak))throw new InvalidOperationException($"{b.Kind} through the wall");
                if(b.Sekat)continue;
                for(int j=0;j<padat.Count;j++)if(j!=i&&(j<i||padat[j].Sekat)&&padat[j].Kotak.Kena(b.Kotak,.006f))
                    throw new InvalidOperationException($"{b.Kind}@{b.Ruang} inside {padat[j].Kind} {b.Kotak} {padat[j].Kotak} | {string.Join(' ',l.Ruang.Select(r=>r.Jenis+r.R))} D={l.D} K={l.Kiri},{l.Kanan}");
            }
            if(!plan.Kisi[f].Lolos())throw new InvalidOperationException("Unreachable place on floor "+f);
        }
    }
    private void AuditPlans(){
        int errors=0,orang=0,tempat=0,diRumah=0,pintu=0,hunian=0;long mebelan=0;int potong=0,dari=1;
        var bagian=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--bagian="));
        if(bagian!=null){var p=bagian[9..].Split('/');potong=int.Parse(p[0]);dari=int.Parse(p[1]);}
        var awal=new Dictionary<Persil,string>();
        static string Jejak(HousePlan p)=>string.Join(";",p.Levels.Select(l=>string.Join(",",l.Select(b=>b.Kind+b.Kotak))));
        var totals=new SortedDictionary<string,int>();var jenis=new SortedDictionary<string,int>();
        void Add(string k)=>totals[k]=totals.GetValueOrDefault(k)+1;
        var satu=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--rumah="))?[8..].Split(',').Select(int.Parse).ToHashSet();
        for(int no=potong;no<parcels.Count;no+=dari){
            var h=parcels[no];if(satu!=null&&!satu.Contains(h.Key))continue;
            try{
                if(h.Width<h.EntryWidth || RimDistance(h.V,h.Door-h.Out*.42f)<.37f)throw new InvalidOperationException("Entry width");
                AuditEntrance(h);
                var p=FitPersil(h);
                if(satu!=null)foreach(var l in p.Denah)GD.Print(FormattableString.Invariant($"DENAH {h.Key}/{l.F} orang={h.People} W={l.W:F2} D={l.D:F2} pintu={p.Lokal(h.Door).x:F2} tangga={l.Tangga}\n")+string.Join('\n',l.Ruang.Select(r=>$"  ruang {r.Jenis} {r.R} pintu {r.Pintu}")
                    .Concat(p.Levels[l.F].Where(b=>!b.Sekat&&!b.Pintu).Select(b=>$"  isi {b.Kind} {b.Kotak} muat {b.Muat}")).Concat(p.Warga.Where(w=>!w.Pergi&&w.Lantai==l.F).Select(w=>FormattableString.Invariant($"  orang {w.Umur} {w.Laku} {p.Lokal(w.Di).x:F2},{p.Lokal(w.Di).z:F2}")))));
                if(awal.Count<60)awal[h]=Jejak(p);
                AuditBentuk(p);pintu+=AuditJalan(p,no%9==0);
                var ruang=p.Denah.SelectMany(l=>l.Ruang).ToList();
                foreach(var r in ruang)Add(r.Jenis);
                foreach(var b in p.Levels.SelectMany(l=>l))if(!b.Sekat&&!b.Pintu){jenis[b.Kind]=jenis.GetValueOrDefault(b.Kind)+1;mebelan++;}
                if(h.Use==0){
                    hunian++;bool wc=ruang.Any(r=>r.Jenis=="WC"),dapur=ruang.Any(r=>r.Jenis=="Dapur"),kamar=ruang.Any(r=>r.Jenis is "Kamar" or "Bilik");
                    Add(wc&&dapur&&kamar?"rumahLengkap":wc&&dapur?"rumahTanpaKamar":wc?"rumahTanpaDapur":"rumahTanpaWC");
                    if(!p.Levels[0].Any(b=>b.Kind.StartsWith("Kompor")))throw new InvalidOperationException("No stove");
                    int muat=p.Levels.Sum(l=>l.Sum(b=>b.Muat)),ada=p.Warga.Count(w=>!w.Pergi);
                    if(muat<h.People)throw new InvalidOperationException($"{h.People} people, {muat} sleeping places");
                    if(p.Warga.Count!=h.People)throw new InvalidOperationException("Household does not match the register");
                    if(h.People>0&&ada==0)throw new InvalidOperationException("Nobody could be placed at home");
                    orang+=h.People;tempat+=muat;diRumah+=ada;
                }else if(!p.Warga.Any(w=>!w.Pergi))throw new InvalidOperationException("Unstaffed "+Toko[h.Use]);
                if(h.Use>=14)GD.Print($"SITE {Toko[h.Use]}: {string.Join(" / ",p.Denah.Select(l=>string.Join(",",l.Ruang.Select(r=>r.Jenis))))} orang={p.Warga.Count(w=>!w.Pergi)}");
            }catch(Exception e){errors++;if(errors<40)GD.Print($"ERRORKEY {h.Key} use={h.Use} w={h.Width:F2} fl={h.Floors} orang={h.People} {e.Message}");}
        }
        // Visiting other homes first must never change a home.
        foreach(var (h,j) in awal)if(Jejak(FitPersil(h))!=j){errors++;GD.Print($"ERRORKEY {h.Key} differs on the second visit");}
        if(potong==0)V2CheckRoomWindows();
        GD.Print($"RUANG {string.Join(' ',totals.Select(k=>k.Key+"="+k.Value))}");
        GD.Print($"PERABOT jenis={jenis.Count} {string.Join(' ',jenis.Select(k=>k.Key+"="+k.Value))}");
        GD.Print($"PLANS parcels={parcels.Count} bagian={potong}/{dari} errors={errors} hunian={hunian} orang={orang} tempat_tidur={tempat} di_rumah={diRumah} pintu={pintu} perabot={mebelan}");
        if(errors>0)throw new InvalidOperationException("Interior geometry audit failed");
    }
}
