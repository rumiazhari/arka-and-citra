using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark {
    private bool roomProof;
    private int reviewFrame,reviewIndex;
    private static readonly (int id,int floor,string view,string focus)[] RoomViews=[
        (511549,0,"petak","Tirai"),(456705,0,"bantaran-1","Tangga"),
        (456705,1,"bantaran-2","Kamar"),(94588,0,"warung","Usaha"),
        (94588,1,"warung-atas","Kamar"),(640844,0,"musala","Wudu"),
        (531444,0,"puskesmas","Periksa"),
        (511549,0,"petak-belajar","Tamu"),(456705,0,"bantaran-makan","Tamu"),
        (531444,0,"puskesmas-daftar","Daftar"),
        (511549,0,"petak-belajar-dekat","Tamu"),(456705,0,"bantaran-makan-dekat","Tamu"),
        (94588,0,"warung-dagang-dekat","Usaha"),(531444,0,"puskesmas-daftar-dekat","Daftar")];

    private void CaptureRooms(){
        int i=reviewIndex/2;
        var (id,f,name,focus)=v2ProofSet!=null
            ?(v2ProofSet[i].Key,v2ProofSet[i].Floor,v2ProofSet[i].Name,v2ProofSet[i].Kind)
            :RoomViews[i];
        bool eye=reviewIndex%2!=0;
        if(reviewFrame++==0){
            var h=parcels.First(p=>p.Key==id);
            if(visitPlan?.Home!=h){
                LeaveHouse();feet=h.Door+h.Out*.46f;StreamKota();UseLeaf();
            }
            var plan=visitPlan!;
            if(plan.Home!=h)throw new InvalidOperationException($"Unexpected entrance for {id}");
            level=f;
            foreach(var bay in plan.Levels[f])if(bay.Enclosed)bay.Open=true;
            KAV2DoorBounce(plan); // proof changed partition leaves without going through E

            bool detail=name.EndsWith("-dekat",StringComparison.Ordinal);
            var b=focus=="Tangga"?plan.Flight!:plan.Levels[f].FirstOrDefault(b=>b.Kind==focus);
            if(detail && b==null)throw new InvalidOperationException($"Fokus {focus} tidak ditemukan di {id}");
            b??=plan.Levels[f].First();
            feet=b.Pad;
            if(eye){
                float best=detail?float.NegativeInfinity:0;
                int span=focus=="Usaha"?11:6;
                float limit=detail?1.32f:3.45f;
                float targetDistance=Mathf.Clamp(b.W*.78f+.15f,.92f,1.90f);
                for(int j=-span;j<=span;j++){
                    var direction=(-b.D).Rotated(j*.14f);
                    for(float r=.12f;r<limit;r+=.12f){
                        var p=b.Pad+direction*r;
                        if(!CanWalk(p)|| !Geometry2D.IsPointInPolygon(p,h.V) || plan.Flight is {} s &&
                            Abs(s.Local(p).X)<s.W/2 && Abs(s.Local(p).Y)<s.L/2)break;
                        float score=detail?-Abs(p.DistanceTo(b.C)-targetDistance)-.043f*Abs(j-2)
                            :r-.065f*Abs(j-2);
                        if(score>best){best=score;feet=p;}
                    }
                }
            }
            if(eye && focus=="Periksa"){
                feet=b.Front+b.D*.48f+b.U*.23f;
                if(!CanWalk(feet) || !InsideClear(feet,out _,out _))
                    throw new InvalidOperationException("Bilik periksa tidak terjangkau");
            }
            walker.Position=WalkingPoint();
            SetFirstPerson(eye);KotaCamera();guide.Visible=false;
            if(cameraHelp!=null)cameraHelp.Visible=false;
            if(detail && eye){
                float y=v2ProofSet!=null?v2ProofSet[i].Piece switch{
                    "etalase-lauk" or "etalase-kue"=>.99f,"seduh-kopi" or "gerobak-mi"=>.86f,
                    "gudang-karung"=>.51f,"mesin-cuci"=>.51f,"timbang-beras"=>.89f,"terima-cucian"=>.85f,
                    "lemari-sekat"=>1.04f,"mesin-jahit"=>.86f,"bak-cuci"=>.68f,_=>.75f
                }:focus switch{"Tamu"=>.48f,"Usaha"=>1.08f,"Daftar"=>1.14f,_=>.83f};
                if(!CanWalk(feet) || !InsideClear(feet,out _,out _))
                    throw new InvalidOperationException($"Kamera {name} di luar jalur");
                camera.Fov=focus=="Tamu"?61:68;
                var at=b.C+b.D*(b.L*.08f);
                camera.LookAt(new(at.X,plan.Base+f*plan.Rise+y,at.Y));
                PrintRoomDetail(plan,b,f,name);
            }else if(detail){
                float height=plan.Base+f*plan.Rise+.37f;
                var target=new Vector3(b.C.X,height,b.C.Y);
                camera.Size=Mathf.Clamp(Max(b.W,b.L)*1.34f,2.15f,4.75f);
                var offset=-b.D*11+b.U*8;
                camera.Position=target+new Vector3(offset.X,23,offset.Y);
                camera.LookAt(target);
            }else if(!eye){
                var target=new Vector3(h.Centre.X,plan.Base+f*plan.Rise+.43f,h.Centre.Y);
                camera.Size=Max(5,h.V.Max(p=>p.DistanceTo(h.Centre))*1.78f);
                if(name is "petak-belajar" or "bantaran-makan" or "puskesmas-daftar"){
                    target=new Vector3(b.C.X,target.Y,b.C.Y);
                    camera.Size=Max(3.8f,camera.Size*.63f);
                    camera.Position=target+new Vector3(13,34,23);
                }else camera.Position=target+new Vector3(16,39,19);
                camera.LookAt(target);
            }else{
                camera.Fov=focus is "Usaha" or "Periksa"?86:78;
                var at=b.C;
                camera.LookAt(new(at.X,plan.Base+f*plan.Rise+(focus=="Tangga"?1.36f:.83f),at.Y));
            }
            if(v2ProofSet!=null){
                var t=v2ProofSet[i];
                bool hit=storeys[f].Root.GetChildren().OfType<Node3D>().Any(n=>n.HasMeta("kav2_piece") &&
                    n.GetMeta("kav2_piece").AsString()==t.Piece && new Vector2(n.Position.X,n.Position.Z).DistanceSquaredTo(b.C)<.00001f);
                if(!hit)throw new InvalidOperationException($"View {name}: requested furnishing missing, refusing wrong image");
                GD.Print($"KAV2_ROOM_CAMERA {name}-{(eye?"fp":"iso")} id={id} piece={t.Piece}");
            }
            return;
        }
        if(reviewFrame<3)return;
        using var img=GetViewport().GetTexture().GetImage();
        string label=name+(eye?"-fp":"-iso");
        if(img.SavePng(ReviewFile(label+".png"))!=Error.Ok)throw new InvalidOperationException(label);
        GD.Print($"KOTA_ROOM {label}");
        reviewFrame=0;
        if(++reviewIndex>=(v2ProofSet?.Length??RoomViews.Length)*2)GetTree().Quit();
    }

    // Track real room groups if the recipe chose to author metadata; material
    // batches or primitives are not a proxy for the number of furnishings.
    private void PrintRoomDetail(HousePlan plan,Space b,int floor,string name){
        var h=plan.Home;float area=0;
        for(int i=0;i<h.V.Length;i++)
            area+=(h.V[i]-h.Centre).Cross(h.V[(i+1)%h.V.Length]-h.Centre);
        area=Abs(area)*.5f;
        float reserved=plan.Levels[floor].Sum(v=>v.W*v.L)+(plan.Flight is {} s?s.W*s.L:0);
        if(!plan.Routes[floor].TryGetValue(b.Pad,out var path))
            throw new InvalidOperationException($"Jalur {name} tidak tercatat");
        var room=storeys[floor].Root.GetNodeOrNull<Node3D>(b.Kind);
        int batches=room?.GetChildren().Count(v=>v is MeshInstance3D)??0;
        string groups=room?.GetMeta("ka_den_groups","").AsString()??"";
        var labelled=groups.Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
        GD.Print(FormattableString.Invariant($"KA_DETAIL {name} id={h.Key} recipe={b.Kind} bay={b.W*b.L:F2}m2 reserved={reserved:F2}m2 floor={area:F2}m2 route_points={path.Length} batches={batches} object_groups={labelled.Length} labels={groups}"));
    }
}
