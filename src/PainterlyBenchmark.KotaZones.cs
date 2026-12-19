using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool traceRoutes;
    // Subdivide along the actual frontage. In this coordinate frame the
    // block is [0,width] x [0,depth], with at most one rear extension.
    private HousePlan FitPersil(Persil h){
        var along=h.V[0].DirectionTo(h.V[1]);var back=-h.Out;
        float X(Vector2 p)=>(p-h.V[0]).Dot(along);
        float Z(Vector2 p)=>(p-h.V[0]).Dot(back);
        Vector2 Point(float x,float z)=>h.V[0]+along*x+back*z;
        float w=h.Width,d=h.V.Skip(2).Min(Z),end=h.V.Max(Z);
        var rear=h.V.Where(a=>Z(a)>end-.002f);
        float left=Max(0,rear.Min(X)),right=Min(w,rear.Max(X));
        float area=w*d+(right-left)*(end-d);
        bool wing=end-d>.1f,deep=d>=4.5f;
        var plan=new HousePlan(h){Base=h.V.Max(Grade)+.105f,Flood=h.Door.X-Kali(h.Door.Y)<90};
        if(h.Floors>1){
            // Leave a full return at each end. A shallow house turns the
            // flight through 90 degrees and follows the long back wall.
            float run=Min(3.48f,(deep?d:w)-(wing && h.Families>1?2.65f:2.12f));
            plan.Flight=deep?new("Tangga",Point(.51f,1.06f+run/2),back,1.02f,run)
                            :new("Tangga",Point(1.06f+run/2,d-.51f),along,1.02f,run);
        }
        for(int f=0;f<h.Floors;f++){
            var grid=new FloorGrid(h,along,f>0?plan.Flight!.Landing:null);
            var list=plan.Levels[f];
            if(h.Key==915266 && f==0)grid.KeepAisle(h.Door,back,1.88f,.12f);
            if(h.Key==604423)grid.KeepAisle(h.Door,back,Min(4.84f,d-.45f),.29f);
            if(plan.Flight is {} steps && !grid.Place(steps,f==h.Floors-1))
                throw new InvalidOperationException($"Stair clearance {h.Key}");
            Vector2? preferFurniture=null; // set only after kitchen/bed/entry are committed
            bool Put(string kind,float weight,params (int w,int d)[] sizes){
                foreach(var size in sizes){
                    Space? dry=kind=="Cuci" ? list.FirstOrDefault(b=>b.Kind=="Tamu") : null;
                    if(grid.Fixture(kind,size.w,size.d,weight,prefer:preferFurniture,dry:dry) is not {} fixture)continue;
                    list.Add(fixture);return true;
                }
                return false;
            }
            bool AgainstWall(string kind,float side,params (int w,int d)[] sizes){
                foreach(var size in sizes){
                    if(grid.Fixture(kind,size.w,size.d,side,wall:true,prefer:preferFurniture) is not {} furniture)continue;
                    list.Add(furniture);return true;
                }
                return false;
            }
            // A room is a cut from a wing or a corner of the shell. The
            // fourth side is the wall across the cut, with its own door.
            bool Cut(string kind,float x0,float z0,float x1,float z1,Vector2 facing){
                float a=x1-x0,b=z1-z0;
                if(x0<-.001f || z0<-.001f || x1>w+.001f || z1>end+.001f)return false;
                if(z1>d+.001f && (x0<left-.001f || x1>right+.001f))return false;
                // Keep the throat of an unoccupied wing open when
                // partitioning the main block alongside it.
                if(wing && Abs(z1-d)<.001f && Max(x0-left,right-x1)<.9f)return false;
                if(f==0 && z0<.95f && x0<w/2+.56f && x1>w/2-.56f)return false;
                bool lateral=Abs(facing.Dot(along))>.5f;
                var room=new Space(kind,Point((x0+x1)/2,(z0+z1)/2),facing,lateral?b:a,lateral?a:b);
                if(room.W<1.29f || room.L<1.59f)return false;
                if(kind is "Kamar" or "Tirai" or "Periksa" && (room.W<2.14f || room.L<(f>0?1.70f:1.98f)))return false;
                if(!grid.Place(room))return false;
                list.Add(room);return true;
            }
            bool Wing(string kind,float depth){
                if(!wing || right-left<2.14f)return false;
                return Cut(kind,left,Min(d,end-depth),right,end,back);
            }
            bool Wash(){
                if(Wing("WC",1.68f))return true;
                if(h.Floors==1 && w<4.1f && Cut("WC",0,d-1.68f,1.36f,d,back))return true;
                foreach(float width in new[]{1.76f,1.36f}){
                    float z=d-(width>1.5f?2.02f:1.68f);
                    if(Cut("WC",0,z,width,d,back) || Cut("WC",w-width,z,w,d,back))return true;
                    if(f==0 && w>4.1f && Cut("WC",w-width,0,w,d-z,-back))return true;
                }
                return false;
            }
            bool Bedroom(bool second){
                string kind=f==0 && area<18?"Tirai":"Kamar";
                // The top landing needs only the descending end. A narrow
                // house can run a full bedroom alongside the stairwell,
                // opening at the far end instead of losing a side aisle.
                if(!second && f>0 && f==h.Floors-1 && h.Families==1){
                    if(deep && w<3.97f && Cut(kind,1.02f,0,w,Min(4,d-1.06f),-back))return true;
                    if(!deep && Cut(kind,0,0,Min(4,w-1.06f),d-1.02f,-along))return true;
                }
                if(!second && (Wing(kind,2.74f) || Wing(kind,2.04f)))return true;
                // Two independent cuts from the far side of the landing.
                // Doors open onto the common corridor, never the next room.
                if(f>0 && deep){
                    float wide=Min(3.52f,w-1.99f);
                    float length=Min(3.68f,h.Families>1?d*.5f:d-.95f);
                    if(!second && Cut(kind,w-wide,d-length,w,d,along))return true;
                    if(Cut(kind,w-wide,0,w,length,along))return true;
                }
                foreach(var (width,length) in new[]{(3.36f,3.24f),(2.84f,2.71f),(2.36f,2.32f),(2.16f,2.04f)}){
                    if(!second && Cut(kind,w-width,d-length,w,d,back))return true;
                    if(Cut(kind,0,d-length,width,d,back))return true;
                    if(Cut(kind,w-width,0,w,length,-back))return true;
                    if(Cut(kind,0,0,width,length,-back))return true;
                }
                return false;
            }
            if(h.Use>=14){
                string focus=h.Use switch{14=>"Lapak",16=>"Sajadah",17=>"Kelas",19=>"Daftar",21=>"Obat",22=>"Buku",_=>"Loket"};
                if(h.Use==21)Put("Loket",-.98f,(10,6),(8,4));
                if(h.Use is 16 or 19){
                    string kind=h.Use==16?"Wudu":"Periksa";
                    if(!Wing(kind,h.Use==16?2.12f:3.38f) && !Cut(kind,w-3.1f,d-3,w,d,back))
                        throw new InvalidOperationException("Missing "+kind);
                }
                Put(focus,h.Use==17?1:-.5f,(14,8),(10,6),(8,4),(6,4));
                for(int j=0;j<6;j++)
                    if(!Put(h.Use switch{16=>"Sajadah",14=>"Lapak",17=>"Murid",22=>"Baca",21=>"Obat",_=>"Tunggu"},0,
                        (10,6),(8,4),(6,4)))break;
            }else if(V2FoodShop(h)){
                V2PlanFood(h,f,area,Put,Wash);
            }else if(V2WorkingShop(h)){
                // Cash/drop-off counter fronts the public approach. Behind it
                // the actual primary operation has priority over spare storage.
                if(f==0 && !Put("Usaha",-1,(10,6),(8,4),(6,4),(4,2),(2,2)))
                    throw new InvalidOperationException("No shop counter "+h.Key);
                string primary=h.Use==5?"GudangBeras":f==0?"MesinCuci":"Jemur";
                bool station=Put(primary,.70f,(10,6),(8,4),(4,4),(4,2),(2,2));
                if(f>0 && !station)throw new InvalidOperationException("No upper service station "+h.Key);
                if(f==0 && area>=26)Wash();
                Put(h.Use==5?"KemasBeras":"Sortir",.12f,(8,4),(6,4),(4,2));
                if(area>26 && h.Use==6 && f==0)Put("Jemur",.84f,(8,4),(6,4),(4,2));
                if(f>0 && area>24)AgainstWall(primary,.45f,(8,4),(6,4),(4,2));
            }else{
                bool shop=h.Use>0 && f==0,sleep=f>0 || h.Floors==1;
                if(shop)Put("Usaha",-1,(10,6),(8,4),(6,4),(4,2),(2,2));
                bool narrowStore=shop && area<21;
                if(narrowStore)Put("Dapur",1,(6,2),(4,2),(2,2));
                // Long single-storey terraces share one side passage.
                // Service and sleeping doors open independently onto it.
                if(f==0 && h.Floors==1 && !wing && d>=5.30f && w<4.15f && !shop){
                    float x=Max(1.02f,w-2.78f);
                    if(Cut("WC",x,d-1.64f,w,d,along))
                        Cut(area<18?"Tirai":"Kamar",x,Max(1.34f,d-4.96f),w,d-1.64f,along);
                }
                // L-shaped RW06 household: put sleeping space in the projecting
                // rear-left wing, WC in the right rear corner. The joining
                // region is a sitting/kitchen room, not a closed door staring
                // back at a newly arrived player.
                if(f==0 && h.Key==915266){
                    if(!Cut("Tirai",left,end-2.34f,left+2.15f,end,back) ||
                       !Cut("WC",w-1.36f,d-1.68f,w,d,back))
                        throw new InvalidOperationException("KAV2 rear-wing living plan did not fit");
                }
                if(f==0 && plan.Shared && (h.Floors>1 || !wing && w>=3.52f))Wash();
                if(sleep){
                    if(!list.Any(b=>b.Kind is "Kamar" or "Tirai") && !Bedroom(false))Put("Lipat",.8f,(10,4),(8,4),(6,4),(4,2),(2,2));
                    if(f>0 && h.Families>1 || h.People>4 && area>34)Bedroom(true);
                }
                if(f==0){
                    if(plan.Shared && h.Floors==1 && (w>=3.52f || wing))Wash();
                    // One side of the shared room doubles as a working kitchen;
                    // keep its approach accessible from the long front aisle.
                    if(h.Key==915266)preferFurniture=Point(w*.59f,2.40f);
                    if(!narrowStore)Put("Dapur",1,(8,4),(6,4),(6,2),(4,2),(2,2));
                    if(h.Key==915266)preferFurniture=Point(1.02f,1.41f);

                }
                Put("Tamu",shop?.4f:-.8f,(8,4),(6,4),(4,2),(2,2));
                preferFurniture=null;
                if(f==0 && plan.Shared)Put("Cuci",1,(4,2),(2,2));
                // Furniture marks the boundary between a sleeping edge and the
                // social front. Optional desks favour an actual sash; tiny/no-window
                // terraces fall back to the original fit rather than inventing light.
                bool inhabited=KAHabited(h);
                Vector2? daylight=inhabited?V2WindowFocus(h,f):null;
                preferFurniture=inhabited?list.FirstOrDefault(b=>b.Kind is "Kamar" or "Tirai" or "Lipat")?.Front:null;
                if(area>23)Put("Lemari",.45f,(6,4),(4,2));
                preferFurniture=daylight;
                if(area>32)Put("Meja",0,(8,6),(6,4));
                preferFurniture=null;
                // Core fixtures are already committed to this floor. Each
                // additional object earns both a pad and a connected route.
                if(h.People>0){
                    AgainstWall("RakDinding",.60f,(6,2),(4,2),(2,2));
                    if(area>19)AgainstWall("BangkuDinding",-.45f,(8,2),(6,2),(4,2));
                    preferFurniture=daylight;
                    if(area>29)AgainstWall("MejaSamping",.28f,(6,4),(6,2),(4,2));
                    preferFurniture=null;
                    if(area>46)AgainstWall("RakDinding",-.25f,(6,2),(4,2));
                }
            }
            if(traceRoutes){
                var goals=list.Select(b=>b.Pad);
                if(plan.Flight is {} s){
                    goals=goals.Append(s.Landing);
                    if(f<h.Floors-1)goals=goals.Append(s.Pad);
                }
                plan.Routes.Add(grid.Routes(goals));
            }
        }
        return plan;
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
                throw new InvalidOperationException($"Blocked {label} {feet.DistanceTo(end)} lt={level} {string.Join(',',plan.Levels[level].Where(b=>HitsSpace(b,feet+(end-feet).Normalized()*.074f)).Select(b=>b.Kind))}");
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
        int errors=0,homesV2=0,shopsV2=0;
        var v2Bays=new Dictionary<string,int>();
        var v2First=new Dictionary<string,string>();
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
                if(V2WorkingShop(h)){
                    V2AuditWorkSite(p);Add(h.Use switch{5=>"tokoBerasSiang",6=>"laundrySiang",1=>"wartegSiang",3=>"kopiSiang",8=>"miSiang",12=>"kueSiang",_=>"usahaSiang"});
                }else if(h.Use<14){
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
                    if(p.Levels.Last().Any(b=>b.Kind=="Lipat"))Add("lipat");
                    if(p.Levels.Last().Any(b=>b.Kind=="Lipat") && h.Floors>1)Add("lipatAtas");
                    if(!p.Levels.Last().Any(b=>b.Kind is "Kamar" or "Lipat" or "Tirai"))Add("gulung");
                }
                if(h.Floors>1 && p.Flight==null)throw new InvalidOperationException("Missing stairs");
                if(p.Flight!=null)Add("bertingkat");
                if(h.Families>1)Add("kontrakan");
                foreach(var rooms in p.Levels)foreach(var space in rooms)
                    if(space.Enclosed || space.Kind is "RakDinding" or "BangkuDinding" or "MejaSamping")Add(space.Kind);
                bool revised=false;
                for(int f=0;f<p.Levels.Length;f++)
                    foreach(var b in p.Levels[f]){
                        var kind=KAHabited(h) && b.Kind is "Kamar" or "Tirai"
                            ?V2BedLabel(V2BedOf(h,b,f)):V2PieceOf(h,b,f);
                        if(kind==null)continue;
                        revised=true;v2Bays[kind]=v2Bays.GetValueOrDefault(kind)+1;
                        v2First.TryAdd(kind,$"{h.Key}/{f}/{b.Kind}");
                    }
                if(revised){if(KAHabited(h))homesV2++;else shopsV2++;}
                if(h.Use>=14)GD.Print($"SITE {h.Use} {string.Join(',',p.Levels[0].Select(b=>b.Kind))}");
            }catch(Exception e){errors++;if(errors<30)GD.Print($"ERRORKEY {h.Key} {e.Message}");}
        }

        GD.Print($"KAV2_ROOM_PLAN homes={homesV2} day_shops={shopsV2} "+string.Join(" ",v2Bays.OrderBy(k=>k.Key).Select(k=>$"{k.Key}={k.Value}")));
        GD.Print("KAV2_PLAN_EXAMPLES "+string.Join(" ",v2First.OrderBy(k=>k.Key).Select(k=>$"{k.Key}={k.Value}")));
        V2CheckRoomWindows();
        GD.Print($"PLANS parcels={parcels.Count} errors={errors} {string.Join(',',totals)}");
        if(errors>0)throw new InvalidOperationException("Interior geometry audit failed");
    }
}
