using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark {
    private bool roomProof;
    private int reviewFrame,reviewIndex;
    // Rooms photographed for review: address, storey, file name, room ("" is
    // the open part of the storey). --ruang=key:storey:room,... picks others.
    private static readonly (int id,int floor,string view,string ruang)[] RoomViews=[
        (511549,0,"petak",""),(456705,0,"bantaran-1",""),(456705,1,"bantaran-2","Kamar"),
        (94588,0,"warung",""),(94588,1,"warung-atas",""),(640844,0,"musala",""),(531444,0,"puskesmas",""),(531444,0,"puskesmas-periksa","Periksa"),
        (511549,0,"petak-dapur","Dapur"),(456705,0,"bantaran-dapur","Dapur"),(456705,0,"bantaran-wc","WC")];
    private (int id,int floor,string view,string ruang)[]? ruangPilih;
    private (int id,int floor,string view,string ruang)[] Bidikan=>ruangPilih??=
        OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--ruang=",StringComparison.Ordinal)) is {} a
        ?a[8..].Split(',').Select(t=>t.Split(':')).Select(t=>{
            int f=t.Length>1?int.Parse(t[1]):0;string r=t.Length>2?t[2]:"";
            // "u3" is the first building of use 3, "u3.2" the third
            if(t[0][0]=='u'){var q=t[0][1..].Split('.');t[0]=parcels.Where(p=>p.Use==int.Parse(q[0])&&p.Floors>f&&(q.Length>2?p.People>=int.Parse(q[2]):true)).Skip(q.Length>1?int.Parse(q[1]):0).First().Key.ToString();}
            return (int.Parse(t[0]),f,$"{t[0]}-{f}{(r==""?"":"-"+r.ToLowerInvariant())}",r);}).ToArray():RoomViews;

    private void CaptureRooms(){
        var (id,f,name,ruang)=Bidikan[reviewIndex/2];bool eye=reviewIndex%2!=0;
        if(reviewFrame++==0){
            var h=parcels.First(p=>p.Key==id);
            if(visitPlan?.Home!=h){
                LeaveHouse();feet=h.Door+h.Out*.46f;StreamKota();UseLeaf();
                if(visitPlan?.Home!=h)throw new InvalidOperationException($"Unexpected entrance for {id}");
                RbSelesaikan(true);PgSemua();
            }
            var plan=visitPlan!;level=f;var l=plan.Denah[f];
            int no=ruang==""?-1:l.Ruang.FindIndex(r=>r.Jenis==ruang);
            foreach(var b in plan.Levels[f])if(b.Pintu){b.Open=!eye||b.Ruang==no||(b.Ruang&1)==0;PasangDaun(b,false);}
            KAV2DoorBounce(plan);
            // Stand where most of that room's furniture is in view.
            Vector2 mata=h.Door-h.Out*.42f,arah=-h.Out;float best=-1;
            for(float z=.3f;z<l.End;z+=.12f)for(float x=.3f;x<l.W;x+=.12f){
                if(l.Di(x,z)!=no)continue;var p=plan.Dunia(x,z);
                if(!Geometry2D.IsPointInPolygon(p,h.V)||!CanWalk(p)||plan.Levels[f].Any(b=>HitsSpace(b,p))||plan.Flight is {} s&&Abs(s.Local(p).X)<s.W/2+.2f&&Abs(s.Local(p).Y)<s.L/2+.2f)continue;
                for(int k=0;k<16;k++){
                    var d=Vector2.Right.Rotated(k*PI/8);float nilai=0;
                    foreach(var b in plan.Levels[f]){
                        if(b.Sekat||b.Pintu||b.Ruang!=no)continue;var v=b.C-p;float r=v.Length();
                        if(r<.7f||r>5||v.Dot(d)<r*.80f)continue;
                        if(plan.Levels[f].Any(q=>q.Sekat&&Geometry2D.SegmentIntersectsSegment(p,b.C,q.At(-q.W/2,0),q.At(q.W/2,0)).VariantType!=Variant.Type.Nil))continue;
                        nilai+=(b.Kind=="Orang"?2:b.Lunak?.3f:1)*(1-.12f*Abs(r-2));
                    }
                    if(nilai>best){best=nilai;mata=p;arah=d;}
                }
            }
            feet=mata;walker.Position=WalkingPoint();SetFirstPerson(eye);KotaCamera();ShowStorey();guide.Visible=false;
            if(cameraHelp!=null)cameraHelp.Visible=false;
            float lantaiY=plan.Base+f*plan.Rise;
            if(eye){
                camera.Fov=82;camera.Position=new(mata.X,lantaiY+1.52f,mata.Y);
                camera.LookAt(new(mata.X+arah.X*2,lantaiY+(ruang=="WC"?.55f:.98f),mata.Y+arah.Y*2));
            }else{
                var c=no>=0?plan.Dunia(l.Ruang[no].R.Cx,l.Ruang[no].R.Cz):h.Centre;
                camera.Size=no>=0?Max(l.Ruang[no].R.W,l.Ruang[no].R.L)*1.5f+1:Max(4.4f,h.V.Max(p=>p.DistanceTo(h.Centre))*1.62f);
                var target=new Vector3(c.X,lantaiY+.43f,c.Y);camera.Position=target+new Vector3(-h.Out.X*13+h.Out.Y*9,34,-h.Out.Y*13-h.Out.X*9)*-1f+Vector3.Up*68;camera.LookAt(target);
            }
            return;
        }
        if(reviewFrame<3)return;
        using var img=GetViewport().GetTexture().GetImage();
        string label=name+(eye?"-fp":"-iso");
        if(img.SavePng(ReviewFile(label+".png"))!=Error.Ok)throw new InvalidOperationException(label);
        GD.Print($"KOTA_ROOM {label} orang={visitPlan!.Warga.Count(w=>w.Tubuh!=null)}");
        reviewFrame=0;
        if(++reviewIndex>=Bidikan.Length*2)GetTree().Quit();
    }
}
