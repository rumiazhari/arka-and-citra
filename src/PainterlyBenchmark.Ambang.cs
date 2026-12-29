using Godot;
using ArkaAndCitra.Population;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Life behind the open doors. The afternoon is hot, so most people are at
// home: nearby houses leave the door open and somebody can be seen inside,
// sitting on a mat, folding clothes or shelling beans on a stool.
public partial class PainterlyBenchmark
{
    private readonly List<(Figure F,Node3D Tikar,Node3D Bangku)> ambang=new();
    private readonly Persil?[] ambangRumah=new Persil?[18];
    private float ambangAtur;
    private int AmbangJumlah=>tier==Tier.Low?10:tier==Tier.Medium?14:18;
    private void AmbangMulai(){
        for(int i=0;i<AmbangJumlah;i++){
            var (who,kit,busana)=KotaSosok(3000+i);var f=Figure.Create(who,kit,Condition.Well,busana is Busana.Caping or Busana.Bakul?Busana.Biasa:busana);
            f.CollisionLayer=f.CollisionMask=0;f.Visible=false;world.AddChild(f);
            var tikar=new Node3D{Visible=false};world.AddChild(tikar);
            Box(new(0,.008f,0),new(1.15f,.016f,.95f),i%3==0?"#5c7a4f":i%3==1?"#a2553f":"#46658a",tikar);
            var bangku=new Node3D{Visible=false};world.AddChild(bangku);
            Box(new(0,.19f,0),new(.34f,.38f,.30f),i%2==0?"#2f6f8f":"#b0452f",bangku);
            ambang.Add((f,tikar,bangku));
        }
    }
    private void AmbangLangkah(float dt){
        if(ambang.Count==0)return;
        if((ambangAtur-=dt)<=0||dt==0){
            ambangAtur=.6f;
            var pilih=around.Where(h=>h.Use==0&&h.People>0&&h.Detail&&h.Entry!=null&&h.Width>2.2f&&visitPlan?.Home!=h&&Acak(h.Key,77)<.55f&&h.Door.DistanceSquaredTo(feet)<26*26)
                .OrderBy(h=>h.Door.DistanceSquaredTo(feet)).Take(ambang.Count).ToList();
            for(int i=0;i<ambang.Count;i++){
                if(ambangRumah[i] is not {} h)continue;
                if(pilih.Contains(h))continue;
                if(h.Entry!=null&&visitPlan?.Home!=h)h.Entry.Visible=true;
                ambangRumah[i]=null;ambang[i].F.Visible=ambang[i].Tikar.Visible=ambang[i].Bangku.Visible=false;
            }
            foreach(var h in pilih){
                int i=System.Array.IndexOf(ambangRumah,h);
                if(i<0){i=System.Array.FindIndex(ambangRumah,0,ambang.Count,r=>r==null);if(i<0)break;ambangRumah[i]=h;}
                var (f,tikar,bangku)=ambang[i];
                var p=h.Door-h.Out*.85f+h.Out.Orthogonal()*(Acak(h.Key,78)-.5f)*.3f;float y=Grade(h.Door)+.095f,yaw=Atan2(h.Out.X,h.Out.Y)+(Acak(h.Key,79)-.5f)*1.4f;
                int cara=h.Key%3;
                f.Position=new(p.X,y,p.Y);f.Rotation=new(0,yaw,0);tikar.Position=new(p.X,y,p.Y);tikar.Rotation=new(0,Atan2(h.Out.X,h.Out.Y),0);
                bangku.Position=new(p.X-Sin(yaw)*.08f,y,p.Y-Cos(yaw)*.08f);bangku.Rotation=new(0,yaw,0);
                f.Visible=tikar.Visible=true;bangku.Visible=cara==1;
                if(h.Entry!=null)h.Entry.Visible=false;
            }
        }
        for(int i=0;i<ambang.Count;i++){
            if(ambangRumah[i] is not {} h||!ambang[i].F.Visible)continue;
            var f=ambang[i].F;float t=idleTime+i*1.7f;
            switch(h.Key%3){
                case 0:f.Lesehan(0,t);break;
                case 1:f.DudukPada(.38f,.16f,t);f.TanganKerja(t,.7f);break;
                default:f.Pose(Activity.Fold,t);break;
            }
        }
    }
}
