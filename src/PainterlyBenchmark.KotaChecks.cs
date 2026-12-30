using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Every kind of furniture is drawn once and must stay in the box that the
    // planner kept free for it: nothing pokes through a wall or into the aisle.
    private void PeriksaPerabot(){
        int n=0,segitiga=0;var salah=new List<string>();var h=parcels.First(p=>p.Use==0&&p.People>2);var plan=FitPersil(h);
        foreach(var (jenis,u) in mebel)for(uint benih=1;benih<4;benih++){
            var g=new Pengrajin();var b=new Space(jenis,Vector2.Zero,Vector2.Down,u.w,u.l){Tinggi=u.t,Muat=2,Benih=benih*7919};var d=new Dadu(b.Benih);
            RbGambar(g,b,ref d,plan,0);if(g.Segitiga<12)throw new InvalidOperationException("Empty furniture "+jenis);
            var k=g.Kotak;segitiga+=g.Segitiga;
            float lebih=Max(Max(k.End.X-u.w/2,-u.w/2-k.Position.X),Max(k.End.Z-u.l/2,-u.l/2-k.Position.Z));
            if(lebih>.045f||k.Position.Y<-.02f||k.End.Y>2.65f)
                salah.Add(FormattableString.Invariant($"{jenis} leaves its {u.w:F2}x{u.l:F2} box: x {k.Position.X:F2}..{k.End.X:F2} y {k.Position.Y:F2}..{k.End.Y:F2} z {k.Position.Z:F2}..{k.End.Z:F2}"));
            n++;
        }
        if(salah.Count>0)throw new InvalidOperationException(string.Join("\n",salah));
        GD.Print($"PERABOT_BENTUK jenis={mebel.Count} contoh={n} segitiga={segitiga}");
    }
    private void CheckKotaInteriors(){
        traceRoutes=true;PeriksaPerabot();
        int tested=0,flights=0,doors=0,streetWalks=0,orang=0,tidur=0,titik=0;var buka=new List<double>();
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
            var jam=System.Diagnostics.Stopwatch.StartNew();E();buka.Add(jam.Elapsed.TotalMilliseconds);Require(h.Open && h.Inside!=null,"buka dari gang");
            var plan=visitPlan!;
            RbSelesaikan(true);PgSemua();KAV2VerifyDoorBounce(h,true);AuditBentuk(plan);
            for(int f=0;f<h.Floors;f++){
                var kamar=plan.Denah[f].Ruang;
                foreach(var nama in new[]{"Ubin","Perabot"})Require(storeys[f].Root.GetNodeOrNull<MeshInstance3D>(nama)?.Mesh!=null,nama+" belum dibangun");
                Require(storeys[f].Full.HasNode("Dinding")&&storeys[f].Low.HasNode("Dinding potong")&&storeys[f].Full.HasNode("Lampu"),"dinding dan lampu");
                Require(plan.Levels[f].Count(b=>b.Pintu)==kamar.Count(r=>r.Pintu.Daun!=null)&&plan.Levels[f].Where(b=>b.Pintu).All(b=>b.Leaf!=null),"daun pintu");
            }
            // Everybody placed at home has a body, inside the walls and on the right storey.
            foreach(var w in plan.Warga){
                if(w.Pergi){Require(w.Tubuh==null,"orang yang keluar");continue;}
                Require(w.Tubuh!=null&&Geometry2D.IsPointInPolygon(w.Di,h.V)&&w.Tubuh.GetParent()==storeys[w.Lantai].Root,"penghuni");orang++;
            }
            tidur+=plan.Levels.Sum(l=>l.Sum(b=>b.Muat));
            Require(dryFinishes.Count>0 && BahanDalam.All(m=>m.GetShaderParameter("rainfall").AsSingle()==0),"hujan di dalam");
            Require(plasterCeiling!=null && plasterCeiling.GetShaderParameter("soffit").AsBool() &&
                plasterCeiling.GetShaderParameter("rainfall").AsSingle()==0,"plafon");
            var semua=plan.Denah.SelectMany(l=>l.Ruang).ToArray();
            Require(h.Use is >0 and <14||semua.Any(r=>r.Jenis is "WC" or "Wudu"),"kamar mandi"); // a kiosk uses the neighbours' 
            if(h.Use==0){
                Require(plan.Levels[0].Any(b=>b.Kind.StartsWith("Kompor")),"dapur");
                Require(plan.Warga.Count==h.People&&plan.Levels.Sum(l=>l.Sum(b=>b.Muat))>=h.People,"tempat tidur");
            }else Require(orang>0&&plan.Levels.All(l=>l.All(b=>b.Muat==0||b.Ruang>=0)),"petugas");
            Go(h.Door,"masuk");E();Require(h.Open,"anti jepit");
            var start=h.Door-h.Out*.42f;
            Go(start,"serambi");
            Go(h.Door-h.Out*.345f,"sisi dalam");E();Require(!h.Open && !CanWalk(h.Door),"tutup dari dalam");
            KAV2VerifyDoorBounce(h,false);
            E();Require(h.Open,"buka dari dalam");KAV2VerifyDoorBounce(h,true);Go(start,"kembali");
            var s=plan.Flight;
            Vector2[] Rute(int f,Vector2 p)=>plan.Routes[f].MinBy(q=>q.Key.DistanceSquaredTo(p)).Value;
            for(int f=0;f<h.Floors;f++){
                walker.Position=WalkingPoint();
                if(firstPerson)SetFirstPerson(false);
                KotaCamera();
                Require(storeys[f].Low.IsVisibleInTree() && !storeys[f].Full.Visible &&
                    storeys.Count(s=>s.Root.Visible)==1 && !h.Shell!.Visible,"potongan");
                Require(storeys[f].Flight.Scale.Y<.11f,"tinggi potongan tangga");
                SetFirstPerson(true);
                Require(storeys[f].Flight.Scale.Y==1 && storeys[f].Full.HasNode("Plafon"),"tangga dan plafon");
                Require(storeys[f].Full.IsVisibleInTree() && !storeys[f].Low.Visible,"orang pertama");
                var route=plan.Routes[f];
                var bukaan=plan.Levels[f].Where(b=>b.Pintu).ToArray();
                foreach(var b in bukaan)b.Open=false;
                foreach(var b in bukaan){
                    // Through the open doors to this one, then use the latch from both sides.
                    foreach(var o in bukaan)o.Open=o!=b;
                    var depan=b.At(0,-.40f);
                    feet=depan;
                    StrideKota(b.D*.80f);Require((feet-b.C).Dot(b.D)<-.2f,"pintu tertutup "+b.Nama);
                    bool raih=false;
                    foreach(var (x,z) in new[]{(0f,.40f),(0,.34f),(-.2f,.36f),(.2f,.36f),(-.3f,.40f),(.3f,.40f)}){
                        feet=b.At(x,-z);if(plan.Levels[f].Any(o=>HitsSpace(o,feet))||NearestLeaf().room!=b)continue;raih=true;break;}
                    Require(raih,"gagang "+b.Nama);
                    E();Require(b.Open,"buka "+b.Nama);
                    feet=depan;Go(b.C,"ambang "+b.Nama);E();Require(b.Open,"anti jepit "+b.Nama);
                    Go(b.At(0,.40f),"dalam "+b.Nama);Go(depan,"keluar "+b.Nama);doors++;
                }
                foreach(var b in bukaan)b.Open=true;
                var awal=f==0?start:s!.Landing;feet=awal;
                foreach(var (tujuan,rute) in route){
                    Path(rute);Require(feet.DistanceTo(tujuan)<.15f,"tujuan");Path(rute,true);Go(awal,"kembali ke awal");titik++;
                }
                foreach(var b in plan.Levels[f])if(!b.Lunak&&!b.Pintu)Require(HitsSpace(b,b.C),"perabot tembus "+b.Kind);
                if(f==h.Floors-1)break;
                feet=awal;Path(Rute(f,s!.Pad));
                Go(s.C,"naik");Require(flight==f && Abs(WalkingPoint().Y-plan.Base-(f+.5f)*plan.Rise)<.01f,"elevasi");
                Go(s.Landing,"bordes");Require(level==f+1 && flight<0,"lantai atas");flights++;
            }
            for(int f=h.Floors-1;f>0;f--){
                feet=s!.Landing;Go(s.Pad,"turun");Require(level==f-1,"lantai bawah");
                Path(Rute(f-1,s.Pad),true);Go(f>1?s.Landing:start,"kembali ke tangga");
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
            GD.Print($"PERSIL {h.Key} use={h.Use} floors={h.Floors} orang={plan.Warga.Count(w=>w.Tubuh!=null)}/{h.People} ruang={string.Join('/',plan.Denah.Select(l=>string.Join(',',l.Ruang.Select(r=>r.Jenis))))}");
            tested++;
        }
        if(streetWalks!=centres.Count)throw new InvalidOperationException($"Street samples {streetWalks}/{centres.Count}");
        V2ReportSkySashes();
        GD.Print($"KAV2_MATERIAL doorway_open_close={tested} tiled_floor_homes={tested}");
        GD.Print($"PENGHUNI contoh_rumah={tested} terlihat={orang} tempat_tidur={tidur} tujuan_dijalani={titik} buka_pintu_ms={buka.Average():F0}/{buka.Max():F0}");
        GD.Print($"STREET_ROOM sampel={streetWalks} kembali=ok");
        GD.Print($"INTERIOR sampel={tested} tangga={flights} pintu={doors} kembali=ok");
    }
}
