using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.MathF;
namespace ArkaAndCitra;

// Runs the real solver and the real walking code, then reports measured
// numbers: settling, pushing, lifting, throwing, breaking, contact of hands
// and seats, tidying up, and lanes that stay open. Also takes review plates.
public partial class PainterlyBenchmark
{
    private List<(double Warga,double Barang)>? cekMs;
    private Vector2? cekArah; // stands in for the keyboard
    private bool brgPotret,cekSepi; // cekSepi empties the lanes so only the solver moves things
    private async Task Tik(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    private static void Pasti(bool ok,string what){if(!ok)throw new InvalidOperationException("BARANG: "+what);}
    // People are bodies too: nobody stands inside anybody else.
    private readonly List<string> cekTembus=new();private int cekPasang;
    private void CekTembus(){
        var orang=pemain.Where(p=>p.Tubuh.Visible).Select(p=>($"{p.Peran}{p.Id}{(p.A==null?"":"-"+p.A.Jenis)}",p.At,p.Lantai)).Concat(neighbours.Where(n=>n.Actor.Visible).Select((n,i)=>($"lewat{i}{(n.Station==null?"":"-"+"diam")}",new Vector2(n.Actor.Position.X,n.Actor.Position.Z),0))).ToArray();
        for(int i=0;i<orang.Length;i++)for(int j=0;j<i;j++)if(orang[i].Item3==orang[j].Item3){cekPasang++;if(orang[i].Item2.DistanceTo(orang[j].Item2)<.24f)cekTembus.Add($"{orang[i].Item1}+{orang[j].Item1}");}
    }
    private void CekTembusHasil(string di){
        var lama=cekTembus.GroupBy(s=>s).OrderByDescending(g=>g.Count()).ToArray();
        GD.Print($"BARANG_BADAN di={di} saling_tembus={lama.Length} contoh={string.Join(" ",lama.Take(6).Select(g=>g.Key+"x"+g.Count()))}");
        Pasti(!cekTembus.Any(s=>s.Contains("Adegan")||s.Contains("Kuli")||s.Contains("Sapu")||s.Contains("Anak"))&&(lama.Length==0||lama[0].Count()<6),$"orang saling menembus di {di}");
    }
    private int Terkubur()=>brgAktif.Count(b=>b.Lantai==0&&!BrgDiKali(b.Di)&&b.T.Origin.Y<BrgPijak(b.Di)-.05f);
    private void CekPindah(Vector2 p,float yaw){LeaveHouse();BrgBangun();feet=p;lastBlock=new(-500,-500);StreamKota();walker.Position=WalkingPoint();walker.Rotation=new(0,yaw,0);lookYaw=yaw+PI;BrgAlirkan(true);FsAlirkan(true);}
    private async void BrgPeriksa(bool lanjut){
        try{
            // 0. Every solid must agree with what is drawn, foot and height.
            foreach(var k in brgData.Keys){
                var (jala,bagian)=(BrgDapat(k,0).Jala.GetAabb(),BrgDapat(k,0).Bagian);Pasti(bagian.Count>0,$"{k} tanpa badan padat");
                float lo=99,hi=-99;foreach(var (s,t) in bagian){var a=t*s.GetDebugMesh().GetAabb();lo=Min(lo,a.Position.Y);hi=Max(hi,a.End.Y);}
                if(k!=Brg.Motor)Pasti(Abs(lo-jala.Position.Y)<.045f&&Abs(lo)<.03f,$"{k}: kaki padat {lo:F3}, kaki terlihat {jala.Position.Y:F3}");
            }
            // 1. Lanes: nothing heavy stands on a walking line at any public stop.
            string[] args=OS.GetCmdlineUserArgs();bool singkat=args.Contains("--tenang");
            int barangTotal=0,orang=0,terhalang=0,titik=0;var macam=new HashSet<Brg>();var adegan=new HashSet<Kegiatan>();
            foreach(int stop in singkat?[]:Enumerable.Range(0,destinations.Count)){
                Arrive(stop);
                var near=brgPetak.Values.Where(p=>p.Tampil).SelectMany(p=>p.Isi).Where(b=>!b.Hilang).ToArray();
                barangTotal+=near.Count(b=>b.Di.DistanceTo(feet)<20);orang+=neighbours.Count(n=>n.Actor.Visible&&n.Actor.Position.DistanceTo(walker.Position)<20)+pemain.Count(p=>p.Tubuh.Visible&&p.At.DistanceTo(feet)<20)+tkWarga.Count(w=>w.Actor.Visible&&w.Actor.Position.DistanceTo(walker.Position)<20);
                foreach(var b in near)macam.Add(b.Jenis);foreach(var a in HidupAdegan(3))adegan.Add(a.Jenis);
                foreach(var b in near)if(b.Lantai==0&&b.Paku==null&&brgData[b.Jenis].Lapis==FsBerat&&brgJalan.TryGetValue(TkSel(b.Di),out var lines)){titik++;if(lines.Any(l=>Geometry2D.GetClosestPointToSegment(b.Di,l.A,l.B).DistanceTo(b.Di)<.38f))terhalang++;}
            }
            if(!singkat){Pasti(terhalang==0,$"{terhalang} barang berat berdiri di garis jalan");
            Pasti(macam.Count>=70,$"hanya {macam.Count} jenis barang tampil");Pasti(adegan.Count>=10,$"hanya {adegan.Count} kegiatan");
            GD.Print($"BARANG_PADAT per_lokasi={barangTotal/destinations.Count} orang_radius20={orang/destinations.Count} jenis={macam.Count}/{brgData.Count} kegiatan={adegan.Count} titik_jalan={titik} terhalang=0");}

            // 2. Everything in the ring is woken at once: it must already be at rest.
            cekSepi=true;Arrive(4);foreach(var n in neighbours)n.Actor.Visible=false;foreach(var n in tkWarga)n.Actor.Visible=false;foreach(var v in trafik){v.Active=false;v.Root.Visible=false;}HidupReset();await Tik(30);
            foreach(var b in brgAktif.ToArray())if(b.Badan is {Freeze:false} body)body.Sleeping=false;
            var awal=brgAktif.Where(b=>b.Pemakai==null&&!b.Sementara).ToDictionary(b=>b,b=>b.T);await Tik(150);
            var geser=awal.Where(p=>!p.Key.Hilang&&p.Key.Badan!=null&&brgData[p.Key.Jenis].Lapis!=FsHelai).Select(p=>(p.Key,D:p.Key.Badan!.GlobalPosition.DistanceTo(p.Value.Origin))).OrderBy(p=>p.D).ToArray();
            int diam=geser.Count(g=>g.D<.05f);float rasio=diam/(float)Max(1,geser.Length);
            foreach(var g in geser.Where(g=>g.D>.05f).Take(12))GD.Print($"  geser {g.Key.Jenis} rumah={g.Key.Rumah.Origin} sejauh={g.D:F2} dekat={string.Join(',',brgAktif.Where(o=>o!=g.Key&&new Vector2(o.Rumah.Origin.X-g.Key.Rumah.Origin.X,o.Rumah.Origin.Z-g.Key.Rumah.Origin.Z).Length()<.3f).Select(o=>o.Jenis))}");
            GD.Print($"BARANG_TENANG badan={geser.Length} diam={rasio:P0} median={geser[geser.Length/2].D*1000:F1}mm terjepit={brgBocor} terkubur={Terkubur()}");
            Pasti(geser.Length>60&&rasio>.90f,"tumpukan tidak stabil saat dibangunkan");Pasti(brgBocor==0&&Terkubur()==0,"barang menembus tanah saat diam");

            // 3. Pushing: a chair yields, a parked motorbike does not.
            async Task<(float Barang,float Orang)> Dorongan(Brg k,float detik){
                var tempat=feet;for(int i=0;i<900;i++){var q=destinations[4]+Vector2.FromAngle(i*2.4f)*(.35f*Sqrt(i));if(Enumerable.Range(0,9).All(j=>CanWalk(q+Vector2.Right*(.35f*j)))&&brgAktif.All(b=>b.Di.DistanceTo(q+Vector2.Right*1.4f)>1.6f||brgData[b.Jenis].Massa<1)){tempat=q;break;}}
                CekPindah(tempat,PI/2);await Tik(4);
                var b=new Benda(k,0,new(new Basis(Vector3.Up,k==Brg.Motor?0:.4f),GroundAt(tempat+Vector2.Right*1.05f,.055f)),0){Sementara=true};BrgHidupkan(b,false);await Tik(25);
                var from=b.Badan!.GlobalPosition;var me=feet;cekArah=Vector2.Right;await Tik((int)(detik*60));cekArah=null;float d=b.Badan.GlobalPosition.DistanceTo(from),o=feet.DistanceTo(me);await Tik(20);BrgHapus(b);return(d,o);
            }
            foreach(var n in neighbours)n.Actor.Visible=false;
            var kursi=await Dorongan(Brg.KursiPlastik,1f);var motor=await Dorongan(Brg.Motor,1f);
            GD.Print($"BARANG_DORONG kursi={kursi.Barang:F2}m pemain={kursi.Orang:F2}m motor={motor.Barang:F2}m pemain={motor.Orang:F2}m");
            Pasti(kursi.Barang>.45f,"kursi tidak terdorong");Pasti(motor.Barang<.15f&&motor.Orang<1.0f,"motor 96 kg terdorong atau tertembus");

            cekSepi=false;
            // 4. Lift, hold, throw, break.
            var ember=new Benda(Brg.Ember,1,new(Basis.Identity,GroundAt(feet+Vector2.Right*.7f,.06f)),0){Sementara=true};BrgHidupkan(ember,false);walker.Rotation=new(0,PI/2,0);lookYaw=PI*1.5f;lookPitch=-1.05f;await Tik(10);
            BrgAmbil();Pasti(pegang!=null,"tidak bisa mengambil benda di depan");var dipegang=pegang!;lookPitch=0;await Tik(70);float tinggi=dipegang.Badan!.GlobalPosition.Y-walker.Position.Y;
            BrgLempar();float v0=dipegang.Badan.LinearVelocity.Length(),janji=BrgLajuLempar(brgData[dipegang.Jenis].Massa);var asal=dipegang.Badan.GlobalPosition;await Tik(100);float jauh=dipegang.Hilang?0:dipegang.Badan!=null?dipegang.Badan.GlobalPosition.DistanceTo(asal):dipegang.T.Origin.DistanceTo(asal);
            int pecah=brgPecahJumlah;var vas=new Benda(Brg.VasBunga,0,new(Basis.Identity,GroundAt(feet+Vector2.Right*.8f,2.2f)),0){Sementara=true};BrgHidupkan(vas,false);await Tik(70);
            GD.Print($"BARANG_TANGAN tinggi={tinggi:F2}m lempar={v0:F1}/{janji:F1}m/s jarak={jauh:F1}m vas_pecah={brgPecahJumlah-pecah}");
            Pasti(tinggi>.45f&&Abs(v0-janji)<.4f&&jauh>1,"angkat atau lempar tidak bekerja");Pasti(brgPecahJumlah==pecah+1&&vas.Hilang,"vas jatuh 2,2 m tidak pecah");

            // A seat takes the player, and a hung thing comes off its nail.
            var duduki=new Benda(Brg.KursiPlastik,0,new(Basis.Identity,GroundAt(feet+Vector2.Right*.8f,.06f)),0){Sementara=true};BrgHidupkan(duduki,false);walker.Rotation=new(0,PI/2,0);lookYaw=PI*1.5f;lookPitch=-.9f;await Tik(20);
            BrgDuduk();await Tik(30);bool terduduk=dudukDi==duduki;float selisih=new Vector2(walker.Position.X-duduki.Di.X,walker.Position.Z-duduki.Di.Y).Length();BrgBangun();await Tik(10);BrgHapus(duduki);
            var gantung=brgAktif.FirstOrDefault(b=>b.Paku!=null&&b.Badan!=null);bool ayun=false,lepas=false;
            if(gantung!=null){var paku=gantung.Paku!.Value;gantung.Badan!.Sleeping=false;gantung.Badan.ApplyCentralImpulse(new Vector3(.8f,0,.8f)*gantung.Badan.Mass);await Tik(120);ayun=gantung.Badan.GlobalPosition.DistanceTo(paku)<1.4f&&gantung.Badan.GlobalPosition.Y<paku.Y+.3f&&gantung.Badan.GlobalPosition.Y>paku.Y-1.4f;BrgCabut(gantung);gantung.Badan.Sleeping=false;await Tik(90);lepas=gantung.Badan!=null&&gantung.Badan.GlobalPosition.Y<paku.Y-.4f;}
            GD.Print($"BARANG_DUDUK pemain={terduduk} meleset={selisih*100:F1}cm gantungan={gantung?.Jenis} berayun={ayun} lepas_paku={lepas}");
            Pasti(terduduk&&selisih<.05f,"pemain tidak duduk di kursi");Pasti(ayun&&lepas,"gantungan tidak berayun atau tidak bisa dilepas");

            // 5. Residents: a minute of real play and work beside a chess table.
            var meja=BrgCariAdegan(Kegiatan.Catur);Pasti(meja.A!=null,"tidak ada meja catur di sekitar titik umum");
            CekPindah(meja.Mata,meja.Yaw);HidupReset();HidupLangkah(0);await Tik(60);
            var catur=meja.A!;Pasti(catur.Slot[0].Isi!=null&&catur.Slot[1].Isi!=null,"kursi catur kosong");
            int awalLangkah=hidupLangkahCatur;hidupSisaRaih=0;Engine.TimeScale=1;await Tik(60*26);
            float duduk=catur.Slot.Where(s=>s.Kursi!=null&&s.Isi!=null).Max(s=>Abs(s.Isi!.Tubuh.Position.Y-s.Kursi!.T.Origin.Y)+new Vector2(s.Isi.Tubuh.Position.X-s.Kursi.T.Origin.X,s.Isi.Tubuh.Position.Z-s.Kursi.T.Origin.Z).Length());
            int langkah=hidupLangkahCatur-awalLangkah;float Bidak(int i)=>catur.Alat[4+i].T.Origin.DistanceTo(catur.Alat[1].T*catur.Seharusnya![i]);
            // A piece knocked over in play must be stood up again by the players themselves.
            int tegak=0;while(tegak<40&&Enumerable.Range(0,32).Any(i=>Bidak(i)>.022f)){tegak++;await Tik(30);}
            float bidak=Enumerable.Range(0,32).Where(i=>catur.Antre.All(q=>q.Bidak!=i)).Max(i=>catur.Alat[4+i].T.Origin.DistanceTo(catur.Alat[1].T*catur.Seharusnya![i]));
            GD.Print($"BARANG_CATUR langkah={langkah} sisa_raih={hidupSisaRaih*100:F1}cm bidak_meleset={bidak*1000:F1}mm menegakkan={tegak*.5f:F1}s duduk_meleset={duduk*100:F1}cm");
            Pasti(langkah>=4,"pemain catur tidak melangkah");Pasti(bidak<.022f,"bidak tidak di petaknya");Pasti(hidupSisaRaih<.05f,$"tangan tidak sampai ke benda ({hidupSisaRaih:F2} m)");Pasti(duduk<.03f,"warga tidak duduk di kursinya");
            // Knock a chair away; the pair must notice, fetch it and resume.
            var korban=catur.Slot[1].Kursi!;int rapi=hidupRapi;korban.Badan!.Sleeping=false;BrgMuatan(korban,0);korban.Badan.LinearVelocity=new Vector3(catur.Pusat.DirectionTo(korban.Di).X,.35f,catur.Pusat.DirectionTo(korban.Di).Y)*2.4f;await Tik(40);bool sadar=catur.Rusak;
            int tunggu=0;cekTembus.Clear();while((catur.Rusak||korban.Tergeser)&&tunggu++<60){await Tik(30);CekTembus();}CekTembusHasil("rapi");
            GD.Print($"BARANG_RAPI sadar={sadar} kembali={!korban.Tergeser} dalam={tunggu*.5f:F1}s dirapikan={hidupRapi-rapi} dipindah_kuli={hidupPindah} tendang={hidupTendang} sapuan={hidupSapuan} terjepit={brgBocor} terkubur={Terkubur()}");
            
            foreach(var b in brgAktif.Where(b=>b.Lantai==0&&!BrgDiKali(b.Di)&&b.T.Origin.Y<BrgPijak(b.Di)-.05f))GD.Print($"  geser TERKUBUR {b.Jenis} rumah={b.Rumah.Origin} di={b.T.Origin} up={b.T.Basis.Y} pijak={BrgPijak(b.Di):F2} beku={b.Badan!.Freeze} tidur={b.Badan.Sleeping}");
            Pasti(sadar&&!korban.Tergeser&&!catur.Rusak,"kursi yang jatuh tidak dikembalikan");Pasti(Terkubur()==0&&brgBocor<25,"barang terkubur atau terlalu sering terjepit");
            // Walk on: cost of people, goods and streaming per 1/60 s step.
            var ms=cekMs=new();var pulang=feet;cekArah=Vector2.Right;await Tik(60);cekArah=Vector2.Left;await Tik(60);cekArah=null;cekMs=null;CekPindah(pulang,meja.Yaw);await Tik(30);
            double P95(Func<(double Warga,double Barang),double> f){var l=ms.Select(f).Order().ToArray();return l[l.Length*95/100];}
            GD.Print($"BARANG_WAKTU warga_p95={P95(m=>m.Warga):F2}ms barang_p95={P95(m=>m.Barang):F2}ms barang_maks={ms.Max(m=>m.Barang):F1}ms badan_aktif={brgAktif.Count} bangun={brgAktif.Count(b=>!b.Badan!.Sleeping)}");
            // 6. Children: the ball is only ever moved by a foot that reaches it.
            hidupTendang=0;int coba=0;for(;coba<destinations.Count&&hidupTendang<3;coba++){Arrive((coba+7)%destinations.Count);await Tik(30);cekTembus.Clear();for(int i=0;i<16;i++){await Tik(30);CekTembus();}CekTembusHasil($"jalan{coba}");}
            GD.Print($"BARANG_BOLA tendangan={hidupTendang} lokasi_dicoba={coba}");Pasti(hidupTendang>=3,"anak-anak tidak menendang bola");
            GD.Print("BARANG PASS");
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);return;}
        if(!lanjut)GetTree().Quit();
    }
    // A scene of this kind with open air for a lens, searched from public stops.
    private (Adegan? A,Vector2 Mata,float Yaw) BrgCariAdegan(Kegiatan jenis,int lompat=0,int lantaiMin=0){
        foreach(var stop in destinations){
            var c=BrgSel(stop);
            for(int r=0;r<=5;r++)for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++){
                if(Math.Max(Math.Abs(i),Math.Abs(j))!=r)continue;var k=c+new Vector2I(i,j);if(!brgPetak.TryGetValue(k,out var p))p=BrgIsi(k);
                foreach(var a in p.Adegan){
                    if(a.Jenis!=jenis||a.Lantai<lantaiMin||a.Slot.Count==0)continue;
                    foreach(float d in new[]{2.7f,2.2f,1.8f})for(int m=0;m<16;m++){ // finely stepped: some partitions are a hand thick
                        var eye=a.Pusat+Vector2.FromAngle(m*Tau/16)*d;bool ok=a.Lantai>0?TkDekBebas(eye,a.Lantai):CanWalkBebas(eye);
                        for(float t=0;t<1&&ok;t+=.02f){var q=eye.Lerp(a.Pusat,t);if(KAV2WallMate(null!,q)!=null||TkIsiDi(q)!=null)ok=false;}
                        if(!ok||lompat-->0)continue;var dir=eye.DirectionTo(a.Pusat);return(a,eye,Atan2(dir.X,dir.Y));
                    }
                }
            }
        }
        return(null,default,0);
    }
    private bool CanWalkBebas(Vector2 p)=>KAV2WallMate(null!,p)==null&&TkIsiDi(p)==null&&TkTanahBebas(p)&&KADensityClear(p);

    private int potretKe;private float potretT;private Action? potretKamera;
    private void BrgPotretLangkah(){
        var picks=potretPilih??Enumerable.Range(0,16).ToArray();int shot=picks[potretKe];
        if(frames++==0){
            potretKamera=null;Vector2 eye=default,look=default;float ey=1.55f,ly=.7f,fov=62;int level=0;
            Kegiatan[] daftar=[Kegiatan.Catur,Kegiatan.Ngopi,Kegiatan.Cuci,Kegiatan.Pilah,Kegiatan.Tukang,Kegiatan.Siram,Kegiatan.Masak,Kegiatan.Jahit,Kegiatan.Santai];
            SetFirstPerson(true);
            if(shot<9){var f=BrgCariAdegan(daftar[shot],shot==8?3:0);if(f.A==null){GD.PrintErr($"tanpa adegan {daftar[shot]}");Lanjut();return;}GD.Print($"POTRET {f.A.Jenis} lantai={f.A.Lantai} pusat={f.A.Pusat} mata={f.Mata}");eye=f.Mata;look=f.A.Pusat;level=f.A.Lantai;ly=.62f;ey=1.5f;fov=56;CekPindah(eye,f.Yaw);if(level>0)lantai=level;}
            else{
                int stop=shot switch{9=>4,10=>5,11=>0,12=>3,13=>7,14=>8,_=>6};Arrive(stop);
                var road=paths.Where(q=>q.a.DistanceTo(feet)<26&&q.a.DistanceTo(q.b)>5).OrderByDescending(q=>brgPetak.Where(p=>p.Value.Tampil).SelectMany(p=>p.Value.Isi).Count(b=>brgData[b.Jenis].R>.1f&&b.Di.DistanceTo(q.a.Lerp(q.b,.5f))<4)).First();
                eye=road.a;look=road.b;CekPindah(eye,0);HidupReset();
                if(shot==14){ey=7.5f;ly=.3f;fov=68;}
            }
            HidupReset();HidupLangkah(0);foreach(var n in neighbours)n.Actor.Visible=false;StreetCrowd(0);
            potretKamera=()=>{foreach(var n in neighbours)if(new Vector2(n.Actor.Position.X-eye.X,n.Actor.Position.Z-eye.Y).Length()<1.5f)n.Actor.Visible=false;
                foreach(var v in trafik)if(v.At.DistanceTo(eye)<3){v.Active=false;v.Root.Visible=false;}
                guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;camera.Fov=fov;camera.Position=new(eye.X,BrgAlas(eye,level)+ey,eye.Y);camera.LookAt(new(look.X,BrgAlas(look,level)+ly,look.Y));};
        }
        potretKamera?.Invoke();
        if(frames<(shot==0?22:16))return; // drawn at 10 fps, six physics steps each
        using(var img=GetViewport().GetTexture().GetImage())img.SaveJpg(ReviewFile($"barang-{shot:00}.jpg"),.94f);
        Lanjut();
        void Lanjut(){frames=0;if(++potretKe==picks.Length){brgPotret=false;GetTree().Quit();}}
    }
}
