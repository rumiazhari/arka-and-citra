using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using ArkaAndCitra.Population;
using static System.MathF;
namespace ArkaAndCitra;

// What people do at home from one minute to the next. Everybody uses the real
// furniture of the plan: they get up, walk round the goods, open the door or
// curtain in the way, turn, and only then sit, cook or lie down. Now and then
// somebody goes out through the front door or comes back in by it.
public partial class PainterlyBenchmark
{
    private sealed record Tempat(string Laku,Vector2 Di,Vector2 Hadap,float Tinggi,Space? Alas,int Nomor);
    private readonly record struct Sikap(string Laku,Transform3D T,float Tinggi,float Lama);
    private int huniPindah,huniPintuDalam,huniKeluar,huniPulang;

    private void HuniHidup(Hunian u,HousePlan plan,float dt){
        int sibuk=0;foreach(var p in plan.Warga)if(p.Tahap!=0)sibuk++;
        foreach(var p in plan.Warga)if(p.Tubuh is {} b&&!p.Pergi){bool mulai=sibuk<(plan==visitPlan?3:2);HuniGerak(u,plan,p,b,dt,mulai);if(p.Tahap!=0&&mulai)sibuk++;}
        // Comings and goings, a few each minute around the player.
        if((u.Acara-=dt)>0||u.Tahap<4||u.Lewat>0||u.Tamu>0||lintas.Count>=3)return;
        u.Acara=14+26*Rupa.U(plan.Home.Key,(int)(idleTime*3)&1023);
        int luar=0,dalam=0;foreach(var p in plan.Warga){if(p.Pergi)luar++;else dalam++;}
        bool pulang=luar>0&&(dalam<=1||luar>plan.Warga.Count*.34f||rng.Next(100)<58);
        if(pulang){
            var siapa=plan.Warga.Where(p=>p.Pergi&&p.Tubuh==null&&!wargaTerikat.Contains((plan.Home.Key,p.Benih))&&!lintas.Any(l=>l.P==p)).ToArray();
            if(siapa.Length>0)LintasPulang(u,siapa[rng.Next(siapa.Length)]);
        }else if(dalam>1){
            var siapa=plan.Warga.Where(p=>!p.Pergi&&p.Tahap==0&&p.Lantai==0&&p.Umur>=9&&p.Laku!="tidur"&&p.Tubuh!=null).ToArray();
            if(siapa.Length>0)HuniBerangkat(u,plan,siapa[rng.Next(siapa.Length)]);
        }
    }

    // ---- choosing what to do next ---------------------------------------------
    private static List<Tempat> HuniDaftar(HousePlan plan,int f){
        if(plan.Daftar[f] is {} ada)return ada;
        var q=new List<Tempat>();
        foreach(var s in plan.Levels[f]){
            var d=Dudukan(s);for(int i=0;i<d.Length;i++)q.Add(new(d[i].laku,s.At(d[i].a,d[i].b),s.U*d[i].ha+s.D*d[i].hb,d[i].t,s,i));
            if(s.Muat>0&&s.Kind!="KasurLipat")q.Add(new("tidur",s.C,s.U,TinggiKasur(s.Kind),s,-1));
            if(s.Kind.StartsWith("Kompor"))q.Add(new("masak",s.Front-s.D*.23f,s.D,0,s,-2));
            if(s.Kind is "LemariBaju" or "LemariBesar" or "Setrika" or "Cucian")q.Add(new("lipat",s.Front-s.D*.23f,s.D,0,s,-2));
            if(s.Kind is "Tikar" or "Karpet")foreach(int k in new[]{-1,1})if(s.W>.9f||k>0)q.Add(new("lesehan",s.At(s.W>.9f?k*s.W*.25f:0,0),s.W>.9f?-s.U*k:-s.D,0,s,k));
            if(s.Pintu&&s.Nama=="WC")q.Add(new("wc",plan.Dunia(plan.Denah[f].Ruang[s.Ruang].R.Cx,plan.Denah[f].Ruang[s.Ruang].R.Cz),-s.D,0,s,-3));
        }
        return plan.Daftar[f]=q;
    }
    private static float HuniMinat(Penghuni p,string laku)=>laku switch{
        "masak"=>p.Umur<15?0:p.Wanita?2.2f:.7f,"tidur"=>p.Umur>59?1.2f:p.Umur<10?.7f:.35f,"tulis"=>p.Umur<18?2.4f:.6f,"jahit"=>p.Umur<17?0:p.Wanita?2:.3f,
        "lipat"=>p.Umur<13?0:p.Wanita?1.3f:.4f,"wc"=>.7f,"lesehan"=>1.6f,"makan"=>1.2f,_=>1.8f};
    private static bool HuniTerisi(HousePlan plan,Penghuni aku,Tempat c){
        foreach(var q in plan.Warga){
            if(q==aku||q.Pergi||q.Lantai!=aku.Lantai)continue;
            if(Sama(q.Alas,q.Nomor,q.Di,q.Laku)||q.Ke is {} k&&Sama(k.Alas,k.Nomor,k.Di,k.Laku))return true;
        }
        return false;
        bool Sama(Space? s,int n,Vector2 di,string laku)=>di.DistanceSquaredTo(c.Di)<.42f*.42f||s!=null&&ReferenceEquals(s,c.Alas)&&(n==c.Nomor||n==-1||c.Nomor==-1);
    }
    private bool HuniCariTempat(HousePlan plan,Penghuni p){
        var daftar=HuniDaftar(plan,p.Lantai);if(daftar.Count==0)return false;
        for(int coba=0;coba<4;coba++){
            var jenis=daftar.Select(c=>c.Laku).Distinct().Where(l=>l!=p.Laku||l is "duduk" or "lesehan").ToArray();if(jenis.Length==0)return false;
            float jumlah=jenis.Sum(l=>HuniMinat(p,l)),x=(float)rng.NextDouble()*jumlah;string laku=jenis[^1];foreach(var l in jenis){x-=HuniMinat(p,l);if(x<=0){laku=l;break;}}
            var bisa=daftar.Where(c=>c.Laku==laku&&c.Di.DistanceSquaredTo(p.At)>.3f&&!HuniTerisi(plan,p,c)).ToArray();if(bisa.Length==0)continue;
            var pilih=bisa[rng.Next(bisa.Length)];
            if(plan==visitPlan&&Indoors&&level==p.Lantai&&pilih.Di.DistanceTo(feet)<.75f)continue;
            if(HuniRute(plan,p,HuniTumpu(pilih),pilih.Laku=="tidur"?1.7f:.95f) is not {} jalur)continue;
            p.Ke=pilih;HuniBangkit(plan,p,jalur);return true;
        }
        return false;
    }
    // Where to stand before settling: in front of a seat, at the edge of a bed.
    private static Vector2 HuniTumpu(Tempat c)=>c.Laku switch{"tidur" or "wc" or "masak" or "lipat"=>c.Di,"lesehan"=>c.Di,_=>c.Di+c.Hadap*(c.Alas!=null&&c.Hadap.Dot(c.Alas.D)>.5f?-.10f:.46f)};
    private List<Vector2>? HuniRute(HousePlan plan,Penghuni p,Vector2 ke,float jangkau){
        HuniAngkat(plan,p);var dari=p.Tahap==0&&p.Laku is not ("berdiri" or "tegak" or "masak" or "lipat" or "tidur" or "wc" or "lesehan")?p.Di+p.Hadap*.42f:p.At;
        var r=plan.Kisi[p.Lantai].Jalan(plan.Lokal(dari),plan.Lokal(ke),Max(jangkau,p.Laku=="tidur"?1.7f:.95f));
        if(r==null)return null;var q=r.Select(a=>plan.Dunia(a.x,a.z)).ToList();return q[0].DistanceTo(p.At)>1.75f?null:q;
    }
    // People who were set down as part of the plan stop being furniture.
    private static void HuniAngkat(HousePlan plan,Penghuni p){
        if(p.Badan is not {} b)return;plan.Levels[p.Lantai].RemoveAll(s=>ReferenceEquals(s,b));plan.Kisi[p.Lantai].Angkat(b.Kotak);p.Badan=null;
    }

    // ---- getting up and settling ------------------------------------------------
    private static Transform3D HuniTegak(Vector2 di,Vector2 hadap)=>new(new Basis(Vector3.Up,Atan2(hadap.X,hadap.Y)),new(di.X,0,di.Y));
    // The edge of a bed nearest to somebody standing beside it.
    private static (Vector2 di,Vector2 hadap) HuniTepi(Space s,Vector2 p){
        var q=s.Local(p);float w=s.W/2,l=s.L/2;
        if(Abs(q.X)-w>Abs(q.Y)-l){float k=q.X<0?-1:1;return(s.At(k*(w-.13f),Mathf.Clamp(q.Y,-Max(0,l-.3f),Max(0,l-.3f))),s.U*k);}
        else{float k=q.Y<0?-1:1;return(s.At(Mathf.Clamp(q.X,-Max(0,w-.3f),Max(0,w-.3f)),k*(l-.13f)),s.D*k);}
    }
    private void HuniBangkit(HousePlan plan,Penghuni p,List<Vector2> jalur){
        p.Bangkit=true;p.Jalur=jalur;p.Urut.Clear();p.U=0;var awal=jalur[0];var maju=jalur.Count>1?awal.DirectionTo(jalur[1]):p.Hadap;
        if(p.Laku=="tidur"&&p.Alas is {} s){var (di,hadap)=HuniTepi(s,awal);p.Urut.Enqueue(new("duduk",HuniTegak(di,hadap),TinggiKasur(s.Kind)-.04f,1.5f));p.Urut.Enqueue(new("berdiri",HuniTegak(awal,hadap),0,1.0f));}
        else if(p.Laku is "berdiri" or "tegak" or "masak" or "lipat" or "layan" or "wc")p.Urut.Enqueue(new("berdiri",HuniTegak(awal,maju),0,Max(.35f,awal.DistanceTo(p.At)*1.2f)));
        else p.Urut.Enqueue(new("berdiri",HuniTegak(awal,p.Hadap),0,p.Laku=="lesehan"?1.35f:1.0f));
        p.Tahap=1;huniPindah++;
    }
    private static void HuniMapan(Penghuni p,Figure b){
        var c=p.Ke!;p.Urut.Clear();p.U=0;p.Jalur=null;var di=p.At;
        if(c.Laku=="tidur"){var (e,hadap)=HuniTepi(c.Alas!,di);p.Urut.Enqueue(new("berdiri",HuniTegak(di,hadap),0,.5f));p.Urut.Enqueue(new("duduk",HuniTegak(e,hadap),c.Tinggi-.04f,1.1f));p.Urut.Enqueue(new("tidur",PgLetak("tidur",c.Di,c.Hadap,c.Tinggi,b),c.Tinggi,1.7f));}
        else{p.Urut.Enqueue(new("berdiri",HuniTegak(di,c.Hadap),0,.45f));p.Urut.Enqueue(new(c.Laku,PgLetak(c.Laku,c.Di,c.Hadap,c.Tinggi,b),c.Tinggi,c.Laku=="lesehan"?1.4f:1.0f));}
        p.Tahap=1;
    }
    private void HuniGerak(Hunian u,HousePlan plan,Penghuni p,Figure b,float dt,bool boleh){
        p.T+=dt;bool tampak=b.IsVisibleInTree();p.Toleh=Max(0,p.Toleh-dt);
        switch(p.Tahap){
            case 0:
                if(tampak){PgPose(p,b);if(p.Toleh>0&&p.Laku!="tidur")b.Lihat(((Figure)walker).GlobalPosition+Vector3.Up*1.5f,Min(1,p.Toleh)*.9f);}
                if((p.Sisa-=dt*(p.Toleh>0?0:1))<=0&&boleh&&!HuniCariTempat(plan,p))p.Sisa=5+rng.Next(8);
                break;
            case 1:{
                var s=p.Urut.Peek();if(p.U<=0){b.IngatSikap();p.Asal=b.Transform;}
                p.U=Min(1,p.U+dt/s.Lama);float w=p.U*p.U*(3-2*p.U);b.Transform=p.Asal.InterpolateWith(s.T,w).Orthonormalized();
                p.At=new(b.Position.X,b.Position.Z);if(s.Laku=="tidur")p.At=p.Ke?.Di??p.At;
                PgSikap(s.Laku,s.Tinggi,p.T,b);b.SisaSikap(1-w);
                if(p.U<1)break;
                p.U=0;p.Urut.Dequeue();if(p.Urut.Count>0)break;
                if(p.Jalur!=null){p.At=p.Jalur[0];p.Jalur.RemoveAt(0);p.Yaw=b.Rotation.Y;p.Fase=0;p.Macet=0;p.Tahap=2;p.Alas=null;p.Nomor=-9;p.Laku="berdiri";p.Tinggi=0;break;}
                var c=p.Ke!;p.Ke=null;p.Laku=c.Laku;p.Di=p.At=c.Di;p.Hadap=c.Hadap;p.Tinggi=c.Tinggi;p.Alas=c.Alas;p.Nomor=c.Nomor;p.Tahap=0;
                p.Sisa=c.Laku switch{"wc"=>10+rng.Next(9),"tidur"=>90+rng.Next(90),"lipat"=>14+rng.Next(16),"masak"=>30+rng.Next(40),_=>24+rng.Next(46)};break;}
            default:HuniJalan(plan,p,b,dt);break;
        }
    }
    private void HuniJalan(HousePlan plan,Penghuni p,Figure b,float dt){
        var jalur=p.Jalur!;
        while(jalur.Count>0&&jalur[0].DistanceSquaredTo(p.At)<.0036f)jalur.RemoveAt(0);
        if(jalur.Count==0){
            if(p.Pintu is {} sisa){HuniDaun(plan,sisa,false);p.Pintu=null;}
            p.Di=p.At;b.Berdiri(0,.02f,p.T);if(p.Usai is {} usai){p.Usai=null;p.Jalur=null;usai();}else if(p.Ke!=null)HuniMapan(p,b);else{p.Tahap=0;p.Sisa=0;p.Hadap=new(Sin(p.Yaw),Cos(p.Yaw));}
            return;
        }
        var d=p.At.DirectionTo(jalur[0]);float arah=Atan2(d.X,d.Y);
        // A shut door or curtain in the way is opened first, and shut again behind.
        foreach(var s in plan.Levels[p.Lantai]){
            if(!s.Pintu||s.Leaf==null)continue;float jauh=s.C.DistanceTo(p.At);
            if(ReferenceEquals(s,p.Pintu)){if(jauh>.62f&&(s.C-p.At).Dot(d)<0){HuniDaun(plan,s,false);p.Pintu=null;}continue;}
            if(s.Open||jauh>.85f||(s.C-p.At).Dot(d)<.1f||!HuniLewati(p,s))continue;
            p.Macet+=dt;p.Yaw=Mathf.LerpAngle(p.Yaw,arah,Min(1,dt*9));b.Rotation=new(0,p.Yaw,0);b.Berdiri(0,.05f,p.T);
            var pegang=s.At(-.26f*s.Engsel,0);b.Raih(0,b.GetParent<Node3D>().GlobalTransform*new Vector3(pegang.X,1.05f,pegang.Y),Halus(0,.35f,p.Macet));
            if(p.Macet>.45f){HuniDaun(plan,s,true);p.Pintu??=s;p.Macet=-.30f;}return;
        }
        if(p.Macet<0){p.Macet=Min(0,p.Macet+dt);b.Berdiri(0,.03f,p.T);return;}
        // Give way to the player and to others already walking there.
        bool tahan=plan==visitPlan&&Indoors&&level==p.Lantai&&flight<0&&Hadang(feet,.62f);
        if(!tahan&&p.Macet<2.2f)foreach(var o in plan.Warga)if(o!=p&&!o.Pergi&&o.Tahap==2&&o.Lantai==p.Lantai&&Hadang(o.At,.55f)&&(o.Benih<p.Benih||o.Macet>0)){tahan=true;break;}
        p.Yaw=Mathf.LerpAngle(p.Yaw,arah,Min(1,dt*9));
        if(tahan){p.Macet+=dt;b.Rotation=new(0,p.Yaw,0);b.Berdiri(0,.02f,p.T);return;}
        p.Macet=0;float laju=(p.Umur>59?.55f:p.Umur<12?.95f:.80f)*Max(.25f,Cos(Mathf.AngleDifference(p.Yaw,arah))),langkah=Min(jalur[0].DistanceTo(p.At),laju*dt);
        p.At+=d*langkah;p.Fase+=langkah/b.LangkahMeter;b.Position=new(p.At.X,0,p.At.Y);b.Rotation=new(0,p.Yaw,0);
        if(b.IsVisibleInTree()){b.Melangkah(p.Fase);b.SembunyikanAlat();}
        bool Hadang(Vector2 q,float r)=>q.DistanceSquaredTo(p.At)<r*r&&(q-p.At).Dot(d)>0;
    }
    private static bool HuniLewati(Penghuni p,Space s){
        var a=p.At;foreach(var b in p.Jalur!){if(Geometry2D.GetClosestPointToSegment(s.C,a,b).DistanceTo(s.C)<.33f)return true;a=b;if(a.DistanceTo(p.At)>1.6f)break;}return false;
    }
    private void HuniDaun(HousePlan plan,Space s,bool buka){
        if(s.Open==buka)return;
        if(!buka&&plan==visitPlan&&s.C.DistanceTo(feet)<.75f)return;
        foreach(var o in plan.Warga)if(!buka&&!o.Pergi&&o.Tubuh!=null&&o.Tahap==2&&o.At.DistanceTo(s.C)<.45f)return;
        s.Open=buka;PasangDaun(s);huniPintuDalam++;if(plan==visitPlan)KAV2DoorBounce(plan);
    }

    // ---- through the front door ---------------------------------------------------
    // Somebody between the rooms and the lane. The door is held for them.
    private sealed class Lintas(Hunian u,Penghuni p,Kaki k){public readonly Hunian U=u;public readonly Penghuni P=p;public readonly Kaki K=k;public bool Masuk;public int Tahap;public float T;public Vector2? Tikungan;public bool Pegang;}
    private readonly List<Lintas> lintas=new();
    private static Vector2 HuniDalam(Persil h)=>h.Door-h.Out*.62f;
    private void HuniBerangkat(Hunian u,HousePlan plan,Penghuni p){
        if(HuniRute(plan,p,HuniDalam(plan.Home),.8f) is not {} jalur)return;
        p.Ke=null;HuniBangkit(plan,p,jalur);
        p.Usai=()=>{
            var b=p.Tubuh!;b.Reparent(world);lintas.Add(new(u,p,new(b){At=p.At,Yaw=p.Yaw,Fase=p.Fase}));p.Tahap=0;p.Pergi=true;p.Alas=null;
            wargaUbah[(plan.Home.Key,p.Benih)]=true;
        };
    }
    private void LintasPulang(Hunian u,Penghuni p){
        var h=u.H;var depan=LlDepan(h);if(!CanWalkBebas(depan))return;
        // Along the door's own street, or round one corner into it: never across a block.
        var (ja,jb)=nearbyStreets.Select(r=>(r.from,r.to)).DefaultIfEmpty((-1,-1)).MinBy(r=>r.Item1<0?0:Geometry2D.GetClosestPointToSegment(depan,junctions[r.Item1].Point,junctions[r.Item2].Point).DistanceSquaredTo(depan));if(ja<0)return;
        var sekitar=nearbyStreets.Where(r=>r.from==ja||r.from==jb||r.to==ja||r.to==jb).ToArray();
        // Start from a spot nobody is looking at, within one walk of the door.
        for(int i=0;i<140;i++){
            if(sekitar.Length==0)return;var ruas=sekitar[rng.Next(sekitar.Length)];int a=ruas.from,b=ruas.to;var q=junctions[a].Point.Lerp(junctions[b].Point,(float)rng.NextDouble());
            float d=q.DistanceTo(depan);if(d>28||d<3||q.DistanceTo(feet)<3||Tampak(q,true)||!CanWalkBebas(q)||!RoomForPerson(q))continue;
            var f=Figure.Create(Warga.Buat(p.Benih,p.Umur,p.Wanita),p.Umur>16&&(p.Benih&3)==0?Kit.Satchel:Kit.Everyday,Condition.Well,Busana.Biasa);
            f.CollisionLayer=f.CollisionMask=0;world.AddChild(f);HuniLapis(f,3);var k=new Kaki(f){At=q,Yaw=Atan2(depan.X-q.X,depan.Y-q.Y)};LlTaruhOrang(k);
            bool sejalan=(a==ja||a==jb)&&(b==ja||b==jb);lintas.Add(new(u,p,k){Masuk=true,Tikungan=sejalan?null:junctions[a==ja||a==jb?a:b].Point});return;
        }
    }
    private void LintasPegang(Lintas l,bool pegang){if(l.Pegang==pegang)return;l.Pegang=pegang;l.U.Lewat+=pegang?1:-1;}
    private void LintasPutus(Lintas l){LintasPegang(l,false);lintas.Remove(l);if(IsInstanceValid(l.K.F))l.K.F.QueueFree();l.P.Tubuh=null;l.P.Pergi=true;}
    // Height from the lane up to the floor over the sill.
    private float HuniTinggi(HousePlan plan,Vector2 q){float s=(q-plan.Home.Door).Dot(plan.Home.Out);return Mathf.Lerp(plan.Base,BrgAlas(q,0),Mathf.SmoothStep(-.05f,.42f,s));}
    private bool HuniLurus(HousePlan plan,Kaki k,Vector2 ke,float dt,float laju){
        var d=ke-k.At;float l=d.Length();if(l<.03f){k.At=ke;return true;}d/=l;
        bool tahan=!DiAtas&&feet.DistanceTo(k.At)<.72f&&(feet-k.At).Dot(d)>0&&k.Macet<6;
        k.Yaw=Mathf.LerpAngle(k.Yaw,Atan2(d.X,d.Y),Min(1,dt*9));
        if(tahan){k.Macet+=dt;k.F.Berdiri(0,.02f,idleTime);}else{float s=Min(l,laju*dt);k.At+=d*s;k.Fase+=s/k.F.LangkahMeter;k.F.Melangkah(k.Fase);k.F.SembunyikanAlat();}
        k.F.Position=new(k.At.X,HuniTinggi(plan,k.At),k.At.Y);k.F.Rotation=new(0,k.Yaw,0);return false;
    }
    private void HuniMenunggu(HousePlan plan,Kaki k,float dt,float ulur){
        var h=plan.Home;var d=h.Door-k.At;k.Yaw=Mathf.LerpAngle(k.Yaw,Atan2(d.X,d.Y),Min(1,dt*8));k.F.Position=new(k.At.X,HuniTinggi(plan,k.At),k.At.Y);k.F.Rotation=new(0,k.Yaw,0);
        k.F.Berdiri(0,.05f,idleTime);k.F.Raih(0,new(h.Door.X,plan.Base+1.05f,h.Door.Y),ulur);
    }
    private void LintasLangkah(float dt){
        for(int i=lintas.Count-1;i>=0;i--){
            var l=lintas[i];var u=l.U;var h=u.H;var k=l.K;l.T+=dt;
            if(u.Plan is not {} plan||h.Inside==null){LintasPutus(l);continue;}
            if(l.Masuk)switch(l.Tahap){
                case 0:if(l.Tikungan is {} belok&&l.T<70){if(LlPergi(k,belok,dt,1.05f)||k.At.DistanceTo(belok)<.7f)l.Tikungan=null;break;}
                    if(LlPergi(k,LlDepan(h),dt,1.05f)){l.Tahap=1;l.T=0;}
                    else if(l.T>70){lintas.RemoveAt(i);wargaTerikat.Add((h.Key,l.P.Benih));HuniLepas(k,(h.Key,l.P.Benih));}break;
                case 1:LintasPegang(l,true);HuniMenunggu(plan,k,dt,h.Buka<.3f?Halus(.1f,.45f,l.T):0);if(h.Buka>.88f&&l.T>.3f)l.Tahap=2;break;
                case 2:if(!HuniLurus(plan,k,HuniDalam(h),dt,.95f))break;
                    LintasPegang(l,false);lintas.RemoveAt(i);var p=l.P;var b=k.F;b.Reparent(plan.Tampilan[0].Root);p.Tubuh=b;p.Pergi=false;p.Lantai=0;p.Bangkit=true;p.Badan=null;p.Laku="berdiri";p.Tinggi=0;p.Alas=null;p.Nomor=-9;
                    p.At=p.Di=k.At;p.Yaw=k.Yaw;p.Hadap=-h.Out;p.Tahap=0;p.Sisa=0;p.Ke=null;p.Jalur=null;p.Usai=null;wargaUbah[(h.Key,p.Benih)]=false;huniPulang++;break;
            }else switch(l.Tahap){
                case 0:LintasPegang(l,true);HuniMenunggu(plan,k,dt,h.Buka<.3f?Halus(0,.35f,l.T):0);if(h.Buka>.88f&&l.T>.3f)l.Tahap=1;break;
                case 1:if(!HuniLurus(plan,k,LlDepan(h),dt,1))break;
                    LintasPegang(l,false);lintas.RemoveAt(i);l.P.Tubuh=null;wargaTerikat.Add((h.Key,l.P.Benih));HuniLepas(k,(h.Key,l.P.Benih));huniKeluar++;break;
            }
        }
    }
    // From here on just another passer-by, until out of sight.
    private void HuniLepas(Kaki k,(int,int) siapa){var p=new Passer(k.F){Sementara=true,Siapa=siapa,Kendali=this,Kaki=k,StandingPose=Activity.Stand};neighbours.Add(p);LlLepas(p);}

    // ---- visitors of other people's errands ----------------------------------------
    private Hunian? HuniMinta(Persil h){
        if(visitPlan?.Home==h||h.Entry==null||!h.Detail||!pintuHidup)return null;
        var u=HuniDi(h);if(u==null){if(hunian.Count>=HunianJumlah+3)return null;u=HuniMulai(h,false);}u.Diminta=idleTime;return u;
    }
    // True once inside with the door shut again; the caller may then hide the guest.
    private bool HuniTamuMasuk(Persil h,Kaki k,ref int langkah,ref float t,float dt){
        if(langkah>=3)return true;t+=dt;if(HuniMinta(h) is not {Siap:true} u||u.Plan is not {} plan){k.F.Berdiri(0,.03f,idleTime);return false;}
        switch(langkah){
            case 0:u.Lewat++;langkah=1;t=0;break;
            case 1:HuniMenunggu(plan,k,dt,0);if(h.Buka>.88f)langkah=2;break;
            case 2:if(!HuniLurus(plan,k,h.Door-h.Out*.80f,dt,.95f))break;u.Lewat--;u.Tamu++;langkah=3;break;
        }
        return false;
    }
    private bool HuniTamuKeluar(Persil h,Kaki k,Vector2 depan,ref int langkah,float dt){
        if(HuniDi(h) is not {Plan:{} plan} u){k.At=depan;LlTaruhOrang(k);langkah=0;return true;}u.Diminta=idleTime;
        if(langkah is 0 or 3){if(langkah==3)u.Tamu--;u.Lewat++;langkah=4;k.At=h.Door-h.Out*.80f;k.Yaw=Atan2(h.Out.X,h.Out.Y);}
        if(langkah==4){HuniMenunggu(plan,k,dt,0);if(h.Buka>.88f)langkah=5;return false;}
        if(!HuniLurus(plan,k,depan,dt,1))return false;
        u.Lewat--;langkah=0;return true;
    }
    // The errand was called off half way: let go of the door.
    private void HuniTamuLupa(Persil h,ref int langkah){if(HuniDi(h) is {} u){if(langkah is 1 or 2 or 4 or 5)u.Lewat=Math.Max(0,u.Lewat-1);if(langkah==3)u.Tamu=Math.Max(0,u.Tamu-1);}langkah=0;}
}
