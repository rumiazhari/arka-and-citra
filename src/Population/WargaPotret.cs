using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace ArkaAndCitra.Population;

// Review plates of generated people:
// --character-atlas --warga-potret [--mode=barisan|wajah|busana|gerak|ganti] [--mulai=N] [--keluar=file]
public partial class CharacterAtlas
{
    private async void WargaPotret(string[] args)
    {
        string Nilai(string k,string d)=>args.FirstOrDefault(a=>a.StartsWith(k))?[k.Length..]??d;
        string mode=Nilai("--mode=","barisan"),dir=OS.GetEnvironment("ARKA_REVIEW_DIR");int mulai=int.Parse(Nilai("--mulai=","0")),putar=int.Parse(Nilai("--putar=","0"));
        if(dir=="")dir=ProjectSettings.GlobalizePath("user://");
        var cam=new Camera3D{Current=true,Fov=30};AddChild(cam);var orang=new List<Figure>();
        Figure Tambah(Resident p,Busana b,Vector3 at,float yaw,Kit kit=Kit.Everyday){var f=Figure.Create(p,kit,Condition.Well,b);AddChild(f);f.Position=at;f.Rotation=new(0,yaw,0);orang.Add(f);return f;}
        var jam=System.Diagnostics.Stopwatch.StartNew();int n=mode is "barisan" or "busana"?18:mode=="wajah"?6:8;
        if(mode=="jilbab") // one of every way of wearing it, front or back
        {
            var ingin=new (Kerudung K,Figure.Gantung G)[]{(Kerudung.SegiEmpat,Figure.Gantung.Ujung2),(Kerudung.SegiEmpat,Figure.Gantung.Segitiga),(Kerudung.Pashmina,Figure.Gantung.Silang),(Kerudung.Khimar,Figure.Gantung.Sport),(Kerudung.Khimar,Figure.Gantung.Prancis),(Kerudung.Khimar,Figure.Gantung.Khimar),(Kerudung.Niqab,Figure.Gantung.Prancis),(Kerudung.Niqab,Figure.Gantung.Khimar)};
            int awal=args.Contains("--baris=2")?4:0;for(int i=awal,k=mulai;i<awal+4;k++)
            {
                var p=Warga.Buat(k,18+k%35,true);if(p.Rupa!.Kerudung!=ingin[i].K)continue;
                var f=Tambah(p,Busana.Biasa,new((i%4-1.5f)*.62f,-p.Height*.80f,0),Mathf.DegToRad(putar)+(i%2==0?.35f:-.25f));if(f.GayaJilbab!=ingin[i].G){orang.Remove(f);f.Free();continue;}
                f.Pose(Activity.Stand,i*.4f);i++;
            }
            n=0;
        }
        for(int i=0;i<n;i++)
        {
            int k=mulai+i;bool? w=mode=="wajah"||mode=="gerak"?i%2==0:null;
            var busana=mode=="busana"?(Busana)(i%11):Busana.Biasa;int umur=busana==Busana.Seragam?(i<11?9:14):mode is "wajah"?-1:busana!=Busana.Biasa?35:-1;
            if(mode=="wajah"&&args.Contains("--usia")){k=mulai;w=args.Contains("--putri");umur=new[]{7,13,17,28,48,74}[i];} // one identity through life
            if(mode=="satu"){k=mulai;w=k==7000?null:(k-7000)/13%3!=0;}
            var p=args.Contains("--roster")?Resident.All[k%Resident.All.Length]:Warga.Buat(k,mode=="satu"&&(k-7000)/13%6==0?8+(k-7000)/13%7:umur,w);
            int baris=mode is "barisan" or "busana"?i/9:0,kol=mode is "barisan" or "busana"?i%9:i;
            var at=mode=="wajah"?new Vector3((kol-2.5f)*.44f,-p.Height*.915f,-(i%2)*.001f):new Vector3((kol-(mode is "gerak" or "satu"?3.5f:4))*(mode is "gerak" or "satu"?1.05f:.84f),0,-baris*1.0f-(baris>0?.2f:0));
            if(baris>0&&mode!="wajah")at.X+=.42f;
            Tambah(p,busana,at,Mathf.DegToRad(putar)+(mode=="wajah"?(i%3-1)*.55f:mode is "gerak" or "satu"?.55f:0));
        }
        GD.Print($"WARGA bangun={jam.Elapsed.TotalMilliseconds/Math.Max(1,orang.Count):F1} ms/orang simpul={orang.Average(f=>f.Vertices):F0}");
        if(mode=="jilbab"){GetChildren().OfType<MeshInstance3D>().First().Visible=false;cam.Fov=24;cam.Position=new(0,-.45f,4.5f);cam.LookAt(new(0,-.45f,0));}
        else if(mode=="wajah"){GetChildren().OfType<MeshInstance3D>().First().Visible=false;cam.Fov=20;cam.Position=new(0,.02f,2.15f*2);cam.Fov=11.5f;cam.LookAt(new(0,-.05f,0));}
        else if(mode is "gerak" or "satu"){cam.Position=new(0,1.45f,9.3f);cam.LookAt(new(0,.80f,0));cam.Fov=20.5f;if(args.FirstOrDefault(a=>a.StartsWith("--dekat=")) is {} dk){float x=(int.Parse(dk[8..])-3.5f)*1.05f;cam.Position=new(x,1.45f,4);cam.LookAt(new(x,.72f,0));}}
        else{cam.Position=new(0,1.75f,9.0f);cam.LookAt(new(0,.92f,-.5f));cam.Fov=30;}
        for(int f=0;f<orang.Count;f++)
        {
            var o=orang[f];float t=f*.37f;
            if(mode=="satu")switch(f){case 0:o.Pose(Activity.Stand,0);break;case 1:o.Pose(Activity.Fold,.5f);break;case 2:o.DudukPada(.38f,.1f,0);break;case 3:o.Pose(Activity.Carry,0);break;case 4:o.Pose(Activity.Run,.17f);break;case 5:o.Pose(Activity.Sweep,.5f);break;case 6:o.Pose(Activity.Crouch,0);break;default:o.Beraksi(Gerak.Ngobrol,2.2f);break;}
            else if(mode=="gerak")switch(f){case 0:o.Pose(Activity.Walk,.26f);break;case 1:o.Pose(Activity.Walk,.80f);break;case 2:o.Pose(Activity.Sit,0);break;case 3:o.Pose(Activity.Run,.17f);break;case 4:o.Berdiri(1,.35f,0);break;case 5:o.Pose(Activity.Carry,0);break;case 6:o.Beraksi(Gerak.Ngobrol,2.2f);break;default:o.Beraksi(Gerak.Berkendara,0);break;}
            else o.Pose(Activity.Stand,t);
            if(mode=="wajah"&&args.Contains("--raut"))o.Expression((Mood)(f%7));
        }
        for(int k=0;k<3;k++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        using var img=GetViewport().GetTexture().GetImage();img.SaveJpg(System.IO.Path.Combine(dir,Nilai("--keluar=",mode)+".jpg"),.92f);
        GetTree().Quit();
    }
}
