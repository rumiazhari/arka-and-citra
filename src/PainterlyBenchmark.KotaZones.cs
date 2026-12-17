using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool traceRoutes;
    private HousePlan FitPersil(Persil h){
        float area=0;
        for(int i=1;i<h.V.Length-1;i++)area+=.5f*(h.V[i]-h.V[0]).Cross(h.V[i+1]-h.V[0]);
        var axes=Enumerable.Range(0,h.V.Length)
            .OrderByDescending(i=>h.V[i].DistanceSquaredTo(h.V[(i+1)%h.V.Length]))
            .Select(i=>h.V[i].DirectionTo(h.V[(i+1)%h.V.Length])).Prepend(h.V[0].DirectionTo(h.V[1]));
        var tried=new List<Vector2>();
        // A second pass reuses the best wall directions with the shortest
        // run and a guarded upper end for very narrow two-family plots.
        var directions=axes.Concat(Enumerable.Range(1,6).Select(i=>h.Out.Rotated(i*.24f)));
        IEnumerable<(Vector2 axis,bool retry)> Choices(){
            foreach(var a in directions){
                if(tried.Any(t=>Abs(t.Dot(a))>.9999f || Abs(t.Dot(a))<.01f))continue;
                tried.Add(a);yield return (a,false);
            }
            if(h.Use<14)foreach(var a in tried)yield return (a,true);
        }
        HousePlan? best=null;int high=-1;
        foreach(var (axis,retry) in Choices()){
            // Retry a wet core against the back wall before allocating a
            // counter or bed. Keep the better of the two complete plans.
            bool serviceFirst=retry || tried.Count>=4;
            var g=new BayGrid(h,axis);
            var plan=new HousePlan(h){Base=h.V.Max(Grade)+.105f,Flood=h.Door.X-Kali(h.Door.Y)<90};
            if(h.Floors>1){
                foreach(var size in retry?new[]{(4,8)}:serviceFirst ?
                    new[]{(4,10),(4,8)}:area<22 || tried.Count>=3?
                    new[]{(4,14),(4,12),(4,10),(4,8)}:
                    new[]{(6,16),(6,14),(4,16),(4,14),(4,12),(4,10),(4,8)}){
                    plan.Flight=g.Fit("Tangga",size.Item1,size.Item2,0);
                    if(plan.Flight!=null)break;
                }
                if(plan.Flight==null)continue;
            }
            bool small=area<18;int score=0,goal=0;
            for(int f=0;f<h.Floors;f++){
                // In the tightest rentals only the arrival end of the top
                // stair is a landing. The opposite end has a permanent guard.
                bool terminal=tried.Count>=3 && f>0 && f==h.Floors-1 && h.Families>1;
                if(f>0)g.Reset(plan.Flight,terminal);
                var list=plan.Levels[f];
                bool Put(string type,float weight,params (int w,int d)[] shapes){
                    foreach(var (w,d) in shapes){
                        if(g.Fit(type,w,d,weight) is not {} bay)continue;
                        list.Add(bay);return true;
                    }
                    return false;
                }
                void Record(){
                    if(!traceRoutes)return;
                    var goals=list.Select(b=>b.Pad);
                    if(plan.Flight is {} s)goals=terminal?goals.Append(s.Landing):goals.Append(s.Pad).Append(s.Landing);
                    plan.Routes.Add(g.Routes(goals));
                }
                void Need(bool made,int priority){goal+=priority;if(made)score+=priority;}
                if(h.Use>=14){
                    string focus=h.Use switch{14=>"Lapak",16=>"Sajadah",17=>"Kelas",19=>"Daftar",21=>"Obat",22=>"Buku",_=>"Loket"};
                    if(h.Use==21)Need(Put("Loket",-.98f,(10,6),(8,4)),5);
                    if(h.Use==19)Need(Put("Periksa",1,(14,12),(12,10),(10,10)),5);
                    if(h.Use==16)Need(Put("Wudu",.7f,(10,10),(8,10),(6,8)),5);
                    Need(Put(focus,h.Use==17?1:-.5f,(14,8),(10,6),(8,4),(6,4)),5);
                    for(int j=0;j<5;j++)
                        if(!Put(h.Use switch{16=>"Sajadah",14=>"Lapak",17=>"Murid",22=>"Baca",21=>"Obat",_=>"Tunggu"},0,
                            (10,6),(8,4),(6,4)))break;
                    Record();continue;
                }
                bool shop=h.Use>0 && f==0;
                bool compact=tried.Count>=3 || area<12;
                bool rental=f>0 && h.Families>1;
                bool Cook()=>Put("Dapur",1,(8,4),(6,4),(6,2),(4,2),(2,2));
                bool Sit()=>Put("Tamu",shop?.4f:-.8f,(8,4),(6,4),(4,2),(2,2));
                bool Wash()=>Put("WC",1,(8,10),(8,8),(6,8));
                bool Fold()=>Put("Lipat",.8f,(10,4),(8,4),(6,4),(4,2),(2,2));
                if(serviceFirst && f==0)Need(Put("WC",1,(6,8)),small?5:12);
                if(shop)Need(compact?Put("Usaha",-1,(6,4),(4,2),(2,2)):Put("Usaha",-1,(10,6),(8,4),(6,4),(4,2)),100);
                if(f==0 && !small && !compact)Need(Wash(),12);
                if(f==0 && compact)Need(Put("Dapur",1,(4,2),(2,2)),100);
                bool sleep=f>0 || h.Floors==1;
                bool Bedroom()=>terminal && (retry || tried.Count>=5)?Put("Kamar",.62f,(6,6)):
                    serviceFirst && f==0?Put(small?"Tirai":"Kamar",.64f,(8,8),(6,8)) :
                    rental && tried.Count>=3?Put("Kamar",.64f,(6,8)):
                    compact || rental && area<24 ?
                    Put(small&&f==0?"Tirai":"Kamar",.64f,(10,8),(8,8),(6,8)):
                    Put(small&&f==0?"Tirai":"Kamar",.64f,(14,12),(12,10),(10,10),(10,8),(8,8));
                if(sleep){
                    if(Bedroom())Need(true,18);
                    else {
                        Need(false,18);
                        Need(Fold(),100);
                    }
                }
                if(f==0){
                    if(!compact)Need(Cook(),100);
                    if(!serviceFirst && (small || compact))Need(Wash(),small?5:12);
                }
                if(sleep && (f>0 && h.Families>1 || h.People>4 && area>24)){
                    if(!Bedroom() && rental && h.Floors==2)Need(Put("Kamar",-.2f,(8,8),(6,8),(6,6)),26);
                }
                Need(Sit(),f==0?45:1);
                if(f==0 && plan.Shared)Put("Cuci",1,(4,2),(2,2));
                if(area>23)Put("Lemari",.45f,(6,4),(4,2));
                if(area>32)Put("Meja",0,(8,6),(6,4));
                Record();
            }
            int rank=score-goal+1000;
            if(h.Families>1 && plan.Levels.Skip(1).Sum(l=>l.Count(b=>b.Kind=="Kamar"))<2)rank-=250;
            if(rank>high){best=plan;high=rank;}
            if(rank==1000 || tried.Count>=3 && high>=999 || area<10 && tried.Count>=4 && high>975)break;
        }
        return best??throw new InvalidOperationException($"Tangga tidak muat {h.Key}");
    }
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
    // Test the runtime capsule and door selector on both sides without
    // constructing a scene for every parcel. Neighbour edges are tested
    // separately by AuditEntrance.
    private void AuditThresholds(HousePlan plan){
        var h=plan.Home;
        around.Clear();around.Add(h);
        visitPlan=plan;level=0;flight=-1;h.Open=true;
        void Cross(Vector2 end,string label){
            if(!StrideKota(end-feet) || feet.DistanceTo(end)>.002f)
                throw new InvalidOperationException("Blocked "+label);
        }
        try{
            feet=h.Door+h.Out*.42f;
            Cross(h.Door-h.Out*.42f,"entrance");
            if(NearestLeaf().front!=h)throw new InvalidOperationException("Interior latch");
            Cross(h.Door+h.Out*.42f,"exit");
            for(level=0;level<h.Floors;level++){
                foreach(var bay in plan.Levels[level].Where(b=>b.Enclosed)){
                    feet=bay.Pad;
                    Cross(bay.Front-bay.D*.315f,bay.Kind);
                    if(NearestLeaf().room!=bay)throw new InvalidOperationException("Outside latch "+bay.Kind);
                    bay.Open=true;
                    Cross(bay.Front+bay.D*.51f,bay.Kind);
                    if(NearestLeaf().room!=bay)throw new InvalidOperationException("Inside latch "+bay.Kind);
                    Cross(bay.Pad,bay.Kind);bay.Open=false;
                }
                if(level<h.Floors-1){
                    var stair=plan.Flight!;
                    feet=stair.Pad;
                    Cross(stair.Landing,"up");
                    Cross(stair.Pad,"down");
                }
            }
        }finally{LeaveHouse();around.Clear();}
    }
    private void AuditPlans(){
        traceRoutes=true;
        int errors=0;
        var totals=new Dictionary<string,int>();
        void Add(string k)=>totals[k]=totals.GetValueOrDefault(k)+1;
        foreach(var h in parcels){
            try{
                if(h.Width<h.EntryWidth || RimDistance(h.V,h.Door-h.Out*.42f)<.37f)
                    throw new InvalidOperationException("Entry width");
                AuditEntrance(h);
                var p=FitPersil(h);
                VerifyFootprints(p);
                AuditThresholds(p);
                if(h.Use<14){
                    if(p.Shared){
                        Add("mck");
                        float area=0;
                        for(int i=1;i<h.V.Length-1;i++)area+=.5f*(h.V[i]-h.V[0]).Cross(h.V[i+1]-h.V[0]);
                        if(area>=18)Add("mckLuas");
                    }
                    if(p.Shared && h.Floors>1)Add("mckBertingkat");
                    if(!p.Levels[0].Any(b=>b.Kind=="Dapur"))throw new InvalidOperationException("Missing kitchen");
                    if(h.Use>0&&!p.Levels[0].Any(b=>b.Kind=="Usaha"))throw new InvalidOperationException("Missing shop");
                    if(!p.Levels[0].Any(b=>b.Kind=="Tamu"))Add("tikar");
                    if(h.Families>1 && p.Levels.Skip(1).Sum(l=>l.Count(b=>b.Kind=="Kamar"))<2)throw new InvalidOperationException("Missing rental rooms");
                    if(!p.Levels.Last().Any(b=>b.Kind is "Kamar" or "Lipat" or "Tirai"))Add("gulung");
                }
                if(h.Floors>1 && p.Flight==null)throw new InvalidOperationException("Missing stairs");
                if(p.Flight!=null)Add($"run{p.Flight.L:0.0}");
                if(h.Use>=14)GD.Print($"SITE {h.Use} {string.Join(',',p.Levels[0].Select(b=>b.Kind))}");
            }catch(Exception e){errors++;if(errors<30)GD.Print($"ERRORKEY {h.Key} {e.Message}");}
        }

        GD.Print($"PLANS parcels={parcels.Count} errors={errors} {string.Join(',',totals)}");
        if(errors>0)throw new InvalidOperationException("Interior geometry audit failed");
    }
}
