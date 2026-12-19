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
        (531444,0,"puskesmas-daftar","Daftar")];

    private void CaptureRooms(){
        var (id,f,name,focus)=RoomViews[reviewIndex/2];bool eye=reviewIndex%2!=0;
        if(reviewFrame++==0){
            var h=parcels.First(p=>p.Key==id);
            if(visitPlan?.Home!=h){
                LeaveHouse();feet=h.Door+h.Out*.46f;StreamKota();UseLeaf();
            }
            var plan=visitPlan!;
            if(plan.Home!=h)throw new InvalidOperationException($"Unexpected entrance for {id}");
            level=f;
            foreach(var bay in plan.Levels[f])if(bay.Enclosed)bay.Open=true;
            var b=focus=="Tangga"?plan.Flight!:plan.Levels[f].FirstOrDefault(b=>b.Kind==focus)??plan.Levels[f].First();
            feet=b.Pad;
            if(eye){
                float best=0;
                int span=focus=="Usaha"?11:6;
                for(int j=-span;j<=span;j++){
                    var direction=(-b.D).Rotated(j*.14f);
                    for(float r=.12f;r<3.45f;r+=.12f){
                        var p=b.Pad+direction*r;
                        if(!CanWalk(p)|| !Geometry2D.IsPointInPolygon(p,h.V) || plan.Flight is {} s &&
                            Abs(s.Local(p).X)<s.W/2 && Abs(s.Local(p).Y)<s.L/2)break;
                        float score=r-.065f*Abs(j-2);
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
            if(!eye){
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
            return;
        }
        if(reviewFrame<3)return;
        using var img=GetViewport().GetTexture().GetImage();
        string label=name+(eye?"-fp":"-iso");
        if(img.SavePng(ReviewFile(label+".png"))!=Error.Ok)throw new InvalidOperationException(label);
        GD.Print($"KOTA_ROOM {label}");
        reviewFrame=0;
        if(++reviewIndex>=RoomViews.Length*2)GetTree().Quit();
    }
}
