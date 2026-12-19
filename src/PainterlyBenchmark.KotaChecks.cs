using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static void VerifyFootprints(HousePlan plan){
        foreach(var levelBays in plan.Levels){
            var occupied=new List<Space>(levelBays);
            if(plan.Flight!=null)occupied.Add(plan.Flight);
            for(int i=0;i<occupied.Count;i++){
                var b=occupied[i];
                if(b.Enclosed || b==plan.Flight){
                    bool left=b.Exterior(plan.Home,b.At(-b.W/2,-b.L/2),b.At(-b.W/2,b.L/2));
                    bool right=b.Exterior(plan.Home,b.At(b.W/2,-b.L/2),b.At(b.W/2,b.L/2));
                    bool rear=b.Exterior(plan.Home,b.At(-b.W/2,b.L/2),b.At(b.W/2,b.L/2));
                    if(!left && !right && (b==plan.Flight || !rear))
                        throw new InvalidOperationException($"Detached {b.Kind} {plan.Home.Key}");
                    if(b.Enclosed && b.L-ServiceDepth(b)<.90f)
                        throw new InvalidOperationException($"No standing room {plan.Home.Key}");
                }
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                    if(!Geometry2D.IsPointInPolygon(b.At(x*(b.W/2-.002f),z*(b.L/2-.002f)),plan.Home.V))
                        throw new InvalidOperationException($"Outside {b.Kind} {plan.Home.Key}");
                for(int j=0;j<i;j++){
                    var q=occupied[j];var t=b.Local(q.C).Abs();
                    bool across=Abs(q.D.Dot(b.U))>.5f;
                    if(t.X*2<b.W+(across?q.L:q.W)-.001f && t.Y*2<b.L+(across?q.W:q.L)-.001f)
                        throw new InvalidOperationException($"Overlap {b.Kind} {q.Kind} {plan.Home.Key}");
                }
            }
        }
    }
    private void CheckKotaInteriors(){
        traceRoutes=true;
        int tested=0,flights=0,doors=0,streetWalks=0;
        var v2RoomEvidence=new Dictionary<string,int>();
        // Two metres along the actual street centre, then across to each door.
        var centres=new Dictionary<int,(Vector2 start,Vector2 turn)>{
            [511549]=(new(-263.29090f,668.05376f),new(-265.04546f,667.09380f)),
            [456705]=(new(-324.97156f,630.00118f),new(-323.97553f,628.26684f)),
            [94588]=(new(-305.22387f,601.93729f),new(-307.22345f,601.89650f)),
            [640844]=(new(-202.54097f,213.19801f),new(-204.51830f,213.49826f)),
            [531444]=(new(135.42631f,120.05208f),new(133.57450f,120.80760f))
        };
        var cases=new[]{119553,511549,33515,456705,654709,94588,669497,411913,232206}
            .Select(id=>parcels.First(h=>h.Key==id))
            .Concat(Enumerable.Range(1,12).Select(use=>parcels.First(h=>h.Use==use && h.Floors==2)))
            .Concat(parcels.Where(h=>h.Use>=14));
        foreach(var h in cases){
            void Require(bool ok,string why){
                if(!ok)throw new InvalidOperationException($"Interior {h.Key} lantai {level+1}: {why} at {feet}");
            }
            void E(Key code=Key.E){
                using var key=new InputEventKey{Keycode=code,Pressed=true};
                KotaInput(key);
            }
            void Go(Vector2 p,string label){
                Require(StrideKota(p-feet) && feet.DistanceTo(p)<.002f,label);
            }
            void Path(Vector2[] points,bool reverse=false){
                foreach(var p in reverse?points.Reverse():points.AsEnumerable())Go(p,"jalur");
            }
            // Keep neighbours in collision queries. Only the test household
            // needs a rendered shell here, so distant districts can stay unloaded.
            LeaveHouse();around.Clear();
            around.AddRange(parcels.Where(p=>p.Centre.DistanceTo(h.Centre)<26));
            feet=h.Door+h.Out*.49f;
            bool checkStreet=centres.TryGetValue(h.Key,out var street);
            if(checkStreet){
                feet=street.start;
                lastBlock=new(-500,-500);
                StreamKota();
                Require(CanWalk(feet),"jalan awal");
                Go(street.turn,"sepanjang gang");
                Go(h.Door+h.Out*.49f,"jalan ke ambang");
            }
            if(h.Entry==null){DropHouse(h);h.Detail=true;RaiseHouse(h);}
            Require(CanWalk(feet) && !CanWalk(h.Door),"ambang tertutup");
            E();Require(h.Open && h.Inside!=null,"buka dari gang");
            var plan=visitPlan!;
            KAV2VerifyDoorBounce(h,true);KAV2CheckFloorCourses(plan);V2CheckLiningMesh(plan);
            VerifyFootprints(plan);
            CheckV2RoomGeometry(plan,v2RoomEvidence);
            Require(dryFinishes.Count>0 && dryFinishes.Values.All(m=>m.GetShaderParameter("rainfall").AsSingle()==0),"hujan di dalam");
            Require(plasterCeiling!=null && plasterCeiling.GetShaderParameter("soffit").AsBool() &&
                plasterCeiling.GetShaderParameter("rainfall").AsSingle()==0,"plafon");
            if(V2WorkingShop(h))V2AuditWorkSite(plan);
            else if(h.Use<14)Require(plan.Levels[0].Any(b=>b.Kind=="Dapur"),"dapur");
            if(h.Use is >0 and <14)Require(plan.Levels[0].Any(b=>b.Kind=="Usaha"),"zona usaha");
            if(h.Use>=14)Require(plan.Levels.All(l=>l.All(b=>b.Kind is not ("Kamar" or "Lipat" or "Tirai"))),"hunian di fasilitas");
            if(h.Families>1)Require(plan.Levels.Skip(1).Sum(l=>l.Count(b=>b.Kind=="Kamar"))>=2,"kontrakan");
            Go(h.Door,"masuk");E();Require(h.Open,"anti jepit");
            var start=h.Door-h.Out*.42f;
            Go(start,"serambi");
            Go(h.Door-h.Out*.345f,"sisi dalam");E();Require(!h.Open && !CanWalk(h.Door),"tutup dari dalam");
            KAV2VerifyDoorBounce(h,false);
            E();Require(h.Open,"buka dari dalam");KAV2VerifyDoorBounce(h,true);Go(start,"kembali");
            var s=plan.Flight;
            for(int f=0;f<h.Floors;f++){
                walker.Position=WalkingPoint();
                if(firstPerson)E(Key.V);
                KotaCamera();
                Require(storeys[f].Low.IsVisibleInTree() && !storeys[f].Full.Visible &&
                    storeys.Count(s=>s.Root.Visible)==1 && !h.Shell!.Visible,"potongan");
                Require(storeys[f].Flight.Scale.Y<.11f,"tinggi potongan tangga");
                if(h.Use==19)Require(!storeys[f].Full.GetNode<Node3D>("Rel tirai dan tanda").IsVisibleInTree(),"tanda klinik");
                E(Key.V);
                Require(storeys[f].Flight.Scale.Y==1 && storeys[f].Full.HasNode("Plafon"),"tangga dan plafon");
                Require(storeys[f].Full.IsVisibleInTree() && !storeys[f].Low.Visible,"orang pertama");
                var route=plan.Routes[f];
                if(f>0)Path(route[s!.Landing],true);
                foreach(var bay in plan.Levels[f]){
                    Path(route[bay.Pad]);
                    if(bay.Enclosed){
                        Require(!CanWalk(bay.Front),"sekat tertutup");
                        Go(bay.Front-bay.D*.315f,"depan "+bay.Kind);
                        E();Require(bay.Open,"buka "+bay.Kind);
                        Go(bay.Front,"ambang");E();Require(bay.Open,"anti jepit sekat");
                        Go(bay.Front+bay.D*.51f,"dalam "+bay.Kind);
                        E();Require(!bay.Open,"tutup "+bay.Kind);
                        E();Require(bay.Open,"buka dari kamar");
                        Go(bay.Pad,"keluar "+bay.Kind);doors++;
                    }else if(bay.Kind!="Sajadah")Require(!CanWalk(bay.C),"perabot "+bay.Kind);
                    Path(route[bay.Pad],true);
                }
                if(f==h.Floors-1)break;
                Path(route[s!.Pad]);
                Go(s.C,"naik");Require(flight==f && Abs(WalkingPoint().Y-plan.Base-(f+.5f)*plan.Rise)<.01f,"elevasi");
                Go(s.Landing,"bordes");Require(level==f+1 && flight<0,"lantai atas");flights++;
            }
            for(int f=h.Floors-1;f>0;f--){
                Path(plan.Routes[f][s!.Landing]);Go(s.Pad,"turun");Require(level==f-1,"lantai bawah");
                Path(plan.Routes[f-1][s.Pad],true);
            }
            Go(h.Door+h.Out*.49f,"pulang");E();Require(!h.Open && h.Inside==null,"lepas");
            if(checkStreet){
                Go(street.turn,"ambang ke tengah jalan");
                Go(street.start,"balik menyusuri gang");
                Go(street.turn,"kembali ke fasad");
                Go(h.Door+h.Out*.49f,"kunjungan kedua");
                streetWalks++;
            }
            E();Require(h.Open && h.Inside!=null,"kunjungan ulang");
            LeaveHouse();Require(storeys.Count==0 && visitPlan==null && h.Inside==null,"bersihkan interior");
            GD.Print($"PERSIL {h.Key} use={h.Use} floors={h.Floors} {string.Join('/',plan.Levels.Select(l=>string.Join(',',l.Select(b=>b.Kind))))}");
            tested++;
        }
        FinishV2RoomChecks(v2RoomEvidence);
        CheckV2ArrivalRooms();
        if(streetWalks!=centres.Count)throw new InvalidOperationException($"Street samples {streetWalks}/{centres.Count}");
        V2FinishLiningChecks();V2ReportSkySashes();
        GD.Print($"KAV2_MATERIAL doorway_open_close={tested} tiled_floor_homes={tested}");
        GD.Print($"STREET_ROOM sampel={streetWalks} kembali=ok");
        GD.Print($"INTERIOR sampel={tested} tangga={flights} pintu={doors} kembali=ok");
    }
}
