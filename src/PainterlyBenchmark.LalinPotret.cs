using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Review plates of the traffic: --gambar-lalin [--bidik=0,3] [--klip=60].
// The street runs until the wanted moment happens by itself, then it is framed.
public partial class PainterlyBenchmark
{
    private async void LlPotret(){
        try{
            var arg=OS.GetCmdlineUserArgs();string? Nilai(string k)=>arg.FirstOrDefault(a=>a.StartsWith(k))?[k.Length..];int klip=int.Parse(Nilai("--klip=")??"0");
            Akibat? paksa=null;bool? dorong=null;
            Kendaraan? Cari(Func<Kendaraan,bool> f)=>trafik.Where(v=>v.Active&&v.At.DistanceTo(feet) is >3.5f and <15&&f(v)).OrderBy(v=>v.At.DistanceTo(feet)).FirstOrDefault();
            Kendaraan? Jalan(Predicate<Roda> r)=>Cari(v=>r(v.Jenis)&&v.Kini==Tahap.Jalan&&v.Speed>.75f*Min(v.Pace,2)&&v.Putar<=0&&v.Distance>1.5f);
            Vector2? Celaka(Akibat a,int tahap,float t){paksa=a;return llInsiden.Count>0&&llInsiden[0].Akibat==a&&llInsiden[0].Tahap>=tahap&&llInsiden[0].T>t&&llInsiden[0].Pusat.DistanceTo(feet)<18?llInsiden[0].Pusat:null;}
            Vector2? Protesan(bool d,int tahap){dorong=d;foreach(var p in llProtes)if(p.Dorong==d&&p.Tahap==tahap&&p.T>.6f&&p.V.At.DistanceTo(feet)<16)return p.V.At;return null;}
            // name, stop, distance, eye height, look height, field of view, moment
            (string N,int Stop,float D,float Y,float L,float Fov,Func<Vector2?> Saat)[] rencana=[
                ("motor",4,2.9f,1.15f,.85f,58,()=>Jalan(r=>r is Roda.Bebek or Roda.Matic)?.At),("sepeda",0,2.8f,1.0f,.80f,58,()=>Jalan(r=>r==Roda.Sepeda)?.At),("becak",7,3.6f,1.35f,.85f,60,()=>Jalan(r=>r==Roda.Becak)?.At),
                ("gerobak",4,3.5f,1.4f,.9f,60,()=>Jalan(r=>r==Roda.Gerobak)?.At),("angkot",4,4.8f,1.45f,1.0f,60,()=>Jalan(r=>r>=Roda.Angkot)?.At),
                ("turun",4,2.9f,1.3f,.85f,58,()=>Cari(v=>v.RodaDua&&v.Kini==Tahap.Turun&&v.Awak.Any(a=>a.U is >.05f and <.2f))?.At),("antar",2,3.2f,1.4f,.9f,60,()=>Cari(v=>v.RodaDua&&v.Kini==Tahap.Urus&&v.Tuju is {Apa:Urusan.Antar}&&v.Awak[0].Langkah==3)?.At),
                ("parkir",5,4.6f,2.5f,.4f,64,()=>llKantong.Where(g=>g.P.DistanceTo(feet)<20&&g.Isi.Any(q=>q.Isi is {Kini:Tahap.Urus})).Select(g=>(Vector2?)g.P).FirstOrDefault()),
                ("cekcok",4,4.3f,2.5f,1.0f,60,()=>Celaka(Akibat.Ribut,3,3)),("tolong",0,3.4f,1.6f,.6f,62,()=>Celaka(Akibat.Tolong,3,1.2f)),("gotong",4,4.2f,2.0f,.6f,66,()=>Celaka(Akibat.Gotong,5,1)),("wafat",0,4.2f,2.0f,.6f,66,()=>Celaka(Akibat.Wafat,5,1)),
                ("dorong",4,3.0f,1.6f,.7f,62,()=>Protesan(true,3)),("panggil",2,3.0f,1.6f,.9f,62,()=>Protesan(false,1)),
                ("hindar",4,3.8f,1.7f,.8f,64,()=>neighbours.Where(n=>n.Actor.Visible&&n.Lompat>.2f&&LlDi(n).DistanceTo(feet) is >3 and <15).Select(n=>(Vector2?)LlDi(n)).FirstOrDefault()),
                ("jualan",7,3.4f,1.6f,1.0f,62,()=>Cari(v=>v.Jenis==Roda.Gerobak&&v.Kini==Tahap.Urus&&v.Awak[0].Langkah==2)?.At),
                ("ramai",4,7.5f,3.1f,.6f,64,()=>trafik.Where(v=>v.Active&&v.At.DistanceTo(feet)<13).Select(v=>v.At).Where(p=>trafik.Count(o=>o.Active&&o.At.DistanceTo(p)<7)>=4).Select(p=>(Vector2?)p).FirstOrDefault()),
                ("tabrak",4,4.0f,1.7f,.6f,64,()=>Celaka(Akibat.Tolong,0,-1))];
            guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);SetPhysicsProcess(false);
            foreach(int i in (Nilai("--bidik=")??string.Join(",",Enumerable.Range(0,rencana.Length))).Split(',').Select(int.Parse)){
                var r=rencana[i];Vector2? di=null;paksa=null;dorong=null;RenderingServer.RenderLoopEnabled=false;
                foreach(int stop in new[]{r.Stop,4,0,7,2,5}){
                    Arrive(stop);
                    for(int k=0;k<1500&&di==null;k++){
                        LlLaju(.1f);di=r.Saat();if(paksa!=null){llPaksa=paksa;if(llInsiden.Count==0)llJedaInsiden=0;}else llJedaInsiden=50;
                        if(dorong!=null&&llProtes.Count==0&&k%10==0)foreach(var v in trafik)if(v.Active&&v.At.DistanceTo(feet)<14&&v.Kini==Tahap.Urus&&v.RodaDua&&v.Awak[0].Darat&&v.Awak[0].Ada&&LlAjak(v.At,5,v) is {} w){LlLepas(w);v.Sembarang=true;LlAdukan(v,w,null);foreach(var x in llProtes)x.Dorong=dorong.Value;break;}
                    }
                    if(di!=null)break;
                }
                if(di is not {} p){GD.Print($"LALIN_POTRET {r.N} tidak terjadi");continue;}
                // Eye: the clearest direction around the subject.
                Vector2 mata=p+new Vector2(r.D,0);float top=-99;for(int s=0;s<24;s++){var u=Vector2.FromAngle(s*Tau/24);float d=.6f;while(d<r.D&&(r.Y>4||(d<.9f?CanWalkBebas(p+u*d):CanWalk(p+u*(d+.25f)))&&!trafik.Any(v=>v.Active&&v.At.DistanceTo(p)>1.3f&&Geometry2D.GetClosestPointToSegment(p+u*(d+.2f),v.F,v.R).DistanceTo(p+u*(d+.2f))<v.Setengah+.35f)&&!pemain.Any(n=>n.Tubuh.Visible&&d>1.2f&&n.At.DistanceTo(p+u*(d+.2f))<.5f)&&!neighbours.Any(n=>n.Actor.Visible&&d>1.4f&&LlDi(n).DistanceTo(p+u*(d+.2f))<.55f)))d+=.15f;float lintang=trafik.Where(v=>v.Active&&v.At.DistanceTo(p)<1.2f).Select(v=>Abs(v.Arah.Orthogonal().Dot(u))*.5f+(v.Arah.Dot(u)>0?.35f:0)).FirstOrDefault();var e=p+u*(d-.1f);if(!CanWalk(e)||!nearbyStreets.Any(r=>Geometry2D.GetClosestPointToSegment(e,junctions[r.from].Point,junctions[r.to].Point).DistanceTo(e)<LebarRuas(r.from,r.to)*.5f+.2f))lintang-=9;if(d+lintang>top){top=d+lintang;mata=p+u*Min(d-.1f,r.D);}}
                camera.Fov=r.Fov;var lihat=new Vector3(p.X,BrgPijak(p)+r.L,p.Y);camera.Position=new(mata.X,BrgPijak(mata)+r.Y,mata.Y);camera.LookAt(lihat);foreach(var h in around)if(h.Shell!=null)h.Shell.Visible=true;walker.Visible=false;RenderingServer.RenderLoopEnabled=true;
                for(int k=0;k<12;k++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                Simpan($"lalin-{r.N}.jpg");
                for(int k=0;k<klip;k++){LlLaju(.1f);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);Simpan($"{r.N}-{k:000}.jpg");}
                GD.Print($"LALIN_POTRET {r.N}");
            }
            GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        void Simpan(string n){using var img=GetViewport().GetTexture().GetImage();img.SaveJpg(ReviewFile(n),.92f);}
    }
}
