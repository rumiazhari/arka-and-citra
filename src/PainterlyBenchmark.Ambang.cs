using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArkaAndCitra.Population;
using static System.MathF;
namespace ArkaAndCitra;

// Life behind the open doors. The afternoon is hot, so most people are at
// home. A few houses around the player are furnished for real, the same rooms
// and the same household that are met on going in, and their doors stand open
// or are opened by whoever passes. Everything else keeps its door shut.
public partial class PainterlyBenchmark
{
    private sealed class Hunian(Persil h){
        public readonly Persil H=h;public HousePlan? Plan;public Task<HousePlan>? Rancang;
        public int Tahap;            // 0 being drawn, 1 rooms, 2 goods, 3 people, 4 lived in
        public int Orang,Jeda;public bool Terbuka,Ingin;public int Lewat,Tamu;
        public float Acara=8,Diminta=-99; // next coming or going; last time a visitor asked
        public bool Siap=>Tahap>=3;
    }
    private readonly List<Hunian> hunian=new();
    private bool pintuHidup;private float hunianAtur;
    private int HunianJumlah=>tier==Tier.Low?4:tier==Tier.Medium?6:8;
    private float HunianJauh=>tier==Tier.Low?17:tier==Tier.Medium?20:24;
    private static bool HuniBisa(Persil h)=>h.Use==0&&h.People>0&&h.Detail&&h.Entry!=null&&h.Width>2.2f;
    private Hunian? HuniDi(Persil h){foreach(var u in hunian)if(u.H==h)return u;return null;}

    // ---- which houses, and building them a little at a time ------------------
    private void HuniLangkah(float dt){
        if(dt<=0)return;pintuHidup=true;
        if(visitPlan is {} sini&&HuniDi(sini.Home)==null)hunian.Add(new(sini.Home){Plan=sini,Tahap=3,Terbuka=false});
        if((hunianAtur-=dt)<=0){hunianAtur=.5f;HuniPilih();}
        // One piece of building work in a step, for the nearest house first.
        Hunian? kerja=null;float dekat=1e9f;
        foreach(var u in hunian){if(u.Tahap>=4)continue;float d=u.H.Door.DistanceSquaredTo(feet)-(idleTime-u.Diminta<20||u.Plan==visitPlan?900:0);if(d<dekat&&(u.Tahap>0||u.Rancang!.IsCompleted)){dekat=d;kerja=u;}}
        if(kerja!=null)HuniBangun(kerja);
        for(int i=hunian.Count-1;i>=0;i--){
            var u=hunian[i];var h=u.H;bool sendiri=u.Plan!=null&&u.Plan==visitPlan;
            PintuKe(h,u.Siap&&(u.Lewat>0||u.Terbuka&&u.Tamu==0)||sendiri&&h.Open);
            float jauh=h.Door.DistanceTo(feet);
            if(!sendiri&&(jauh>45||h.Shell==null||!u.Ingin&&u.Tamu==0&&u.Lewat==0&&idleTime-u.Diminta>12)){
                u.Terbuka=false;if(jauh<=45&&(h.Buka>0||lintas.Any(l=>l.U==u)))continue;
                HuniLupakan(u);continue;
            }
            if(u.Tahap>=3&&u.Plan is {} plan)HuniHidup(u,plan,dt);
        }
        LintasLangkah(dt);
    }
    private void HuniPilih(){
        foreach(var u in hunian)u.Ingin=false;
        float batas=HunianJauh;int sisa=HunianJumlah;
        foreach(var h in around.Where(h=>HuniBisa(h)&&visitPlan?.Home!=h&&Acak(h.Key,77)<.55f&&h.Door.DistanceSquaredTo(feet)<(batas+(HuniDi(h)!=null?5:0))*(batas+(HuniDi(h)!=null?5:0)))
            .OrderBy(h=>h.Door.DistanceTo(feet)-(HuniDi(h)!=null?4:0))){
            if(sisa--<=0)break;var u=HuniDi(h)??HuniMulai(h,Acak(h.Key,78)<.72f);u.Ingin=true;
        }
    }
    private Hunian HuniMulai(Persil h,bool terbuka){
        var u=new Hunian(h){Terbuka=terbuka,Acara=6+20*Acak(h.Key,79)};
        // Drawing the plan touches no scene node, so it can wait on another core.
        u.Rancang=Task.Run(()=>FitPersil(h));hunian.Add(u);return u;
    }
    private void HuniBangun(Hunian u){
        switch(u.Tahap){
            case 0:
                if(u.Rancang!.IsFaulted){GD.PushWarning($"Denah {u.H.Key}: {u.Rancang.Exception?.GetBaseException().Message}");hunian.Remove(u);return;}
                u.Plan=u.Rancang.Result;u.Tahap=1;break;
            case 1:BangunLantai(u.Plan!,0);u.H.Inside!.Visible=false;u.Tahap=2;break;
            case 2:if(u.Plan!.Perabotan==0)RbPerabot(u.Plan,0);HuniLapis(u.H.Inside!,2);HuniLampu(u.Plan,false);u.Tahap=3;break;
            default:{
                if(--u.Jeda>0)return;var w=u.Plan!.Warga;
                while(u.Orang<w.Count&&(w[u.Orang].Pergi||w[u.Orang].Tubuh!=null||w[u.Orang].Lantai>=u.Plan.Tampilan.Count))u.Orang++;
                if(u.Orang>=w.Count){if(u.Plan!=visitPlan||u.Plan.Perabotan>=u.H.Floors)u.Tahap=4;return;}
                PgBuat(u.Plan,w[u.Orang++]);u.Jeda=u.Plan==visitPlan?3:8;break;}
        }
    }
    private void HuniLupakan(Hunian u){
        foreach(var l in lintas.Where(l=>l.U==u).ToArray())LintasPutus(l);
        hunian.Remove(u);if(u.Plan!=null&&u.Plan!=visitPlan)HuniBongkar(u.Plan);PintuKe(u.H,false,true);
    }
    private void HuniBongkar(HousePlan plan){
        var h=plan.Home;plan.Tampilan.Clear();plan.Perabotan=0;foreach(var p in plan.Warga)p.Tubuh=null;
        foreach(var l in plan.Levels)foreach(var b in l)b.Leaf=null;
        if(h.Inside!=null){h.Inside.Hide();h.Inside.QueueFree();h.Inside=null;}
        h.Daun.RemoveAll(d=>!d.Luar);
    }
    private void HuniReset(){
        foreach(var l in lintas.ToArray())LintasPutus(l);
        foreach(var u in hunian.ToArray())if(u.Plan==null||u.Plan!=visitPlan)HuniLupakan(u);
        hunianAtur=0;
    }

    // ---- the player's own coming and going -----------------------------------
    // The rooms already standing behind a door are the ones walked into.
    private HousePlan? HuniAmbil(Persil h){
        if(HuniDi(h) is not {} u)return null;
        if(u.Plan is {} plan&&plan.Tampilan.Count>0){u.Orang=0;u.Tahap=Math.Min(u.Tahap,3);if(plan.Perabotan==0)RbPerabot(plan,0);return plan;}
        hunian.Remove(u);return null;
    }
    private bool HuniTitipkan(HousePlan plan){
        var h=plan.Home;var u=HuniDi(h);
        if(!pintuHidup||h.Shell==null||h.Door.DistanceTo(feet)>45){if(u!=null){foreach(var l in lintas.Where(l=>l.U==u).ToArray())LintasPutus(l);hunian.Remove(u);}return false;}
        if(u==null)hunian.Add(u=new(h){Plan=plan,Tahap=3});HuniLapis(h.Inside!,2);HuniLampu(plan,false);
        PintuKe(h,u.Terbuka||u.Lewat>0);return true;
    }
    private void HuniPintuPemain(Persil h,bool buka){if(!buka&&HuniDi(h) is {} u)u.Terbuka=false;}
    // Walking through a door that somebody left open needs no key press.
    private bool HuniMasuki(Vector2 ke,Vector2 delta){
        if(!pintuHidup||Indoors||DiAtas)return false;
        foreach(var u in hunian){
            var h=u.H;if(!u.Siap||h.Open||h.Buka<.8f||u.Plan==null||h.Door.DistanceSquaredTo(ke)>1||delta.Dot(h.Out)>=0)continue;
            if(Abs((ke-h.Door).Dot(h.Out.Orthogonal()))>h.EntryWidth*.5f)continue;
            LeaveHouse();HuniKunjungi(HuniAmbil(h)!);h.Open=true;KAV2DoorBounce(visitPlan);ShowStorey();return true;
        }
        return false;
    }
    private bool HuniTerhalang(HousePlan plan,int f,Vector2 ke){
        if(!pintuHidup)return false;
        foreach(var p in plan.Warga)if(p.Bangkit&&!p.Pergi&&p.Lantai==f&&p.Tubuh!=null){if(p.At.DistanceSquaredTo(ke)>1)continue;var dia=RagaOrang(p.Tubuh,p.At,p.Yaw);float d=RagaCelah(RagaSaya(ke),dia,out _);if(d<0&&d<RagaCelah(RagaSaya(feet),dia,out _)-1e-5f)return true;}
        return false;
    }
    // Rooms are only drawn while their door lets anyone look in.
    private void HuniTampil(){
        foreach(var u in hunian)if(u.Plan is {} p&&p.Home.Inside is {} n)n.Visible=p==visitPlan||p.Home.Buka>.004f&&p.Home.Shell is {Visible:true}&&(!Indoors||firstPerson);
    }
    // Lamps of a house seen from the street must not light the street.
    private static void HuniLapis(Node n,uint lapis){
        if(n is Figure)lapis|=3;
        if(n is GeometryInstance3D g)g.Layers=lapis;
        int jumlah=n.GetChildCount();for(int i=0;i<jumlah;i++)HuniLapis(n.GetChild(i),lapis);
    }
    private static void HuniLampu(HousePlan plan,bool semua){
        foreach(var s in plan.Tampilan)foreach(var a in s.Root.GetChildren())if(a is OmniLight3D l)l.LightCullMask=semua?0xfffffu:2u;
    }
    // A neighbour within speaking distance, seen through the open door.
    private Penghuni? HuniTetangga(float r){
        Penghuni? best=null;float d=r*r;
        foreach(var u in hunian)if(u.Plan is {} p&&(u.H.Buka>.8f||p==visitPlan))foreach(var w in p.Warga)
            if(!w.Pergi&&w.Tubuh is {} b&&w.Laku!="tidur"&&w.Laku!="wc"&&w.Lantai==(p==visitPlan?level:0)&&b.IsVisibleInTree()&&w.At.DistanceSquaredTo(feet) is var q&&q<d){d=q;best=w;}
        return best;
    }
}
