using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Runs the real traffic and crowd code for some minutes of street time and
// measures it: bodies apart, hands and soles on the machine, errands finished,
// bays used, people stepping aside, every kind of collision played to its end.
public partial class PainterlyBenchmark
{
    private void LlLaju(float detik,Action? tiap=null){const float dt=1/30f;for(int i=0;i<(int)(detik*30);i++){idleTime+=dt;StreetCrowd(dt);TkKerumunan(dt);KotaTrafik(dt);HidupLangkah(dt);tiap?.Invoke();}}
    private async void LlPeriksa(){
        static void Harus(bool ok,string apa){if(!ok)throw new InvalidOperationException("LALIN: "+apa);}
        try{
            await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);SetPhysicsProcess(false);
            var arg=OS.GetCmdlineUserArgs();int bagian=arg.Contains("--bagian=1")?1:arg.Contains("--bagian=2")?2:arg.Contains("--bagian=3")?3:0;
            int cekKend=0,tumpuk=0,cekOrang=0,tembus=0,gerak=0,kiri=0;float tangan=0,sol=0,macet=0;var macam=new HashSet<Roda>();var diam=new Dictionary<Kendaraan,float>();var dulu=new Dictionary<Kendaraan,Vector2>();var contoh=new Dictionary<string,int>();string kunciTangan="",kunciSol="",kunciMacet="";
            void Ukur(){
                foreach(var v in trafik){
                    if(!v.Active)continue;macam.Add(v.Jenis);if(v.Kini==Tahap.Jalan&&v.Speed>.4f&&v.Distance>1.6f&&LebarRuas(v.From,v.To)>2.2f){gerak++;if(v.S>0)kiri++;}
                    float t=v.Kini==Tahap.Jalan&&dulu.GetValueOrDefault(v,v.F).DistanceTo(v.F)<.35f?diam.GetValueOrDefault(v)+1/30f:0;diam[v]=t;if(t==0||!dulu.ContainsKey(v))dulu[v]=v.F;if(v.At.DistanceTo(feet)<30&&t>macet){macet=t;kunciMacet=$"{v.Jenis} w={LebarRuas(v.From,v.To):F1} oleh={(v.Depan.K!=null?v.Depan.K.Jenis+"/"+v.Depan.K.Kini+(v.Depan.Orang?"-awak":""):v.Depan.N!=null?"orang diam="+v.Depan.N.Stationary+" kendali="+v.Depan.N.Kendali?.GetType().Name+" stasiun="+(v.Depan.N.Station!=null):v.Depan.Main?"pemain":v.Depan.Orang?"warga":"?")} S={v.S:F2} diam={v.Diam:F1} putar={v.Putar:F1}";}
                    foreach(var o in trafik){if(o==v||!o.Active||o.At.DistanceSquaredTo(v.At)>30||trafik.IndexOf(o)<trafik.IndexOf(v))continue;cekKend++;float best=9;LlCakram(v,v.F,v.R,(p,r)=>LlCakram(o,o.F,o.R,(q,s)=>best=Min(best,p.DistanceTo(q)-r-s)));if(best<-.14f){tumpuk++;var kunci=$"{v.Jenis}/{v.Kini}{(v.Putar>0?"-putar":"")}+{o.Jenis}/{o.Kini}{(o.Putar>0?"-putar":"")}";contoh[kunci]=contoh.GetValueOrDefault(kunci)+1;}}
                    foreach(var n in neighbours){if(!n.Actor.Visible||n.Kendali!=null)continue;var p=LlDi(n);if(p.DistanceSquaredTo(v.At)>9)continue;cekOrang++;if(LlAdaKendaraan(p,-.06f)==v){tembus++;var kunci=$"orang{(n.Stationary?"-diam":n.Hindar>0?"-hindar":"")}+{v.Jenis}/{v.Kini}{(v.Putar>0?"-putar":"")}";contoh[kunci]=contoh.GetValueOrDefault(kunci)+1;}}
                    if(v.Kini==Tahap.Jalan&&v.At.DistanceTo(feet)<20&&v.Awak[0] is {Darat:false,U:<=0} a&&v.Jenis!=Roda.Gerobak){
                        var X=v.Root.GlobalTransform;for(int i=0;i<2;i++){{float e=a.F.Telapak(i).DistanceTo(X*LlGagang(v,i));if(e>tangan){tangan=e;kunciTangan=$"{v.Jenis}{i}-orang{a.F.Person.Id}-setir{v.Setir:F1}";}}if(!(i==1&&v.RodaDua&&v.Berhenti>0)){float e=a.F.Tapak(i).DistanceTo(X*LlInjakan(v,i));if(e>sol){sol=e;kunciSol=$"{v.Jenis}{i}-orang{a.F.Person.Id}-henti{v.Berhenti:F1}-umur{v.Waktu:F1}";}}}}
                }
            }
            if(bagian is 0 or 1){
                LlCekRute();
                int resmi=0;foreach(int stop in arg.Contains("--tenang")?new[]{0}:new[]{0,2,4,5,7}){
                    Arrive(stop);var lama=idleTime;for(int k=0;k<42;k++){LlLaju(1,Ukur);resmi+=trafik.Count(v=>v.Active&&v.Slot is {Resmi:true});}
                    GD.Print($"LALIN_LOKASI {stop} aktif={trafik.Count(v=>v.Active)} jalan={trafik.Count(v=>v.Active&&v.Kini==Tahap.Jalan&&v.Speed>.3f)} parkir={trafik.Count(v=>v.Active&&v.Kini==Tahap.Urus)} kantong_dekat={llKantong.Count(g=>g.P.DistanceTo(feet)<30)}");
                    GD.Print("LALIN_ISI "+string.Join(" ",trafik.Where(v=>v.Active&&v.Kini is not Tahap.Jalan).Select(v=>$"{v.Jenis}:{v.Kini}:{v.Tuju?.Apa}:{v.Awak[0].Langkah}/{(v.Awak.Length>1?v.Awak[1].Langkah:-1)}:{v.Waktu:F0}s")));
                }
                GD.Print($"LALIN_TERTIB jenis={macam.Count} kiri={(gerak>0?100*kiri/gerak:0)}% tumpuk={tumpuk}/{cekKend} tembus={tembus}/{cekOrang} macet_maks={macet:F1}s ({kunciMacet}) tangan={tangan*100:F1}cm ({kunciTangan}) sol={sol*100:F1}cm ({kunciSol}) {string.Join(" ",contoh.OrderByDescending(c=>c.Value).Take(9).Select(c=>c.Key+"x"+c.Value))}");
                GD.Print($"LALIN_RINCI kantong={llKantong.Count} {string.Join(" ",llCatat.OrderByDescending(c=>c.Value).Select(c=>c.Key+"="+c.Value))}");
                GD.Print($"LALIN_KEGIATAN urusan={llHitungAntar} parkir={llHitungParkir} resmi_detik={resmi} sembarang={llHitungSalah} hindar={llHitungHindar} lompat={llHitungLompat} klakson={llHitungKlakson} putar={llHitungPutar} cari_jalan_lain={llHitungLain} papasan={llHitungPapasan} protes={llHitungProtes} dorong={llHitungDorong} panggil={llHitungPanggil} celaka={string.Join(",",llHitungAkibat)}");
                Harus(macam.Count>=7,$"hanya {macam.Count} jenis kendaraan");Harus(gerak>0&&kiri>gerak*.7f,"kendaraan tidak di lajur kiri");Harus(tumpuk<=cekKend*.004f,$"kendaraan bertumpuk {tumpuk}/{cekKend}");Harus(tembus<=cekOrang*.004f,$"orang di dalam kendaraan {tembus}/{cekOrang}");
                Harus(tangan<.05f,$"tangan lepas dari setang {tangan:F3} m");Harus(sol<.06f,$"kaki lepas dari pijakan {sol:F3} m");Harus(macet<26,$"macet {macet:F0} detik");
                Harus(llHitungPutar==0,$"{llHitungPutar} kendaraan putar balik di tengah jalan");Harus(llHitungAntar>=8&&llHitungParkir>=12,"kendaraan tidak punya kegiatan");Harus(resmi>0,"tempat parkir tidak terpakai");Harus(llHitungHindar>=10,"orang tidak menghindar");
            }
            if(bagian is 0 or 2){
                // Each ending is forced once; contact itself still has to happen by motion.
                foreach(var a in Enum.GetValues<Akibat>()){
                    llPaksa=a;int awal=llHitungAkibat[(int)a];bool selesai=false;Kendaraan? v=null;float t=0,laju=0;
                    foreach(int stop in new[]{4,0,2,7}){Arrive(stop);for(int k=0;k<160&&!selesai;k++){if(llInsiden.Count==0&&v==null)llJedaInsiden=0;LlLaju(.5f,()=>{if(llInsiden.Count>0&&v==null){v=llInsiden[0].V;laju=llInsiden[0].Laju;Harus(llInsiden[0].Akibat==a,"akibat tertukar");}});if(v!=null){t+=.5f;if(llInsiden.Count==0&&(!v.Active||v.Kini==Tahap.Jalan))selesai=true;}else if(k>90)break;}if(selesai)break;}
                    GD.Print($"LALIN_CELAKA {a} laju={laju:F2}m/s selesai={selesai} lama={t:F0}s");Harus(selesai&&llHitungAkibat[(int)a]>awal,$"insiden {a} tidak selesai (v={v?.Kini})");
                }
                llPaksa=null;llJedaInsiden=9999;
                foreach(bool dorong in new[]{false,true}){
                    int p0=llHitungPanggil,d0=llHitungDorong;bool selesai=false;
                    foreach(int stop in new[]{4,0,2,7,11}){Arrive(stop);
                        for(int k=0;k<140&&!selesai;k++){
                            if(llProtes.Count==0)foreach(var v in trafik)if(v.Active&&v.Kini==Tahap.Urus&&v.RodaDua&&v.Protes==null&&v.Awak[0].Darat&&v.Awak[0].Ada&&LlAjak(v.At,5,v) is {} w){LlLepas(w);v.Sembarang=true;LlAdukan(v,w,null);foreach(var x in llProtes)x.Dorong=dorong;break;}
                            LlLaju(.5f);if(llProtes.Count==0&&(dorong?llHitungDorong>d0:llHitungPanggil>p0))selesai=true;}
                        if(selesai)break;}
                    GD.Print($"LALIN_PARKIR {(dorong?"didorong":"dipanggil")} selesai={selesai}");Harus(selesai,"parkir sembarangan tidak dibereskan");
                }
                Harus(Abs(LlRisiko(50/3.6f)/LlRisiko(40/3.6f))>2&&LlRisiko(50/3.6f)/LlRisiko(30/3.6f)>5,"kurva risiko");
            }
            if(bagian is 0 or 3)await LlPeriksaGerak(Harus);
            GD.Print("LALIN PASS");GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
