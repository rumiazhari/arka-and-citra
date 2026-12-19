using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private async void KAV2RunBridgeWalk(){
        try{
            if(kav2BridgeUses.Count!=2)throw new InvalidOperationException($"KAV2 bahu dagang tak terbangun ({string.Join(',',kav2BridgeUses.Select(x=>x.Yard))})");
            int venues=0,workers=0;
            LeaveHouse();
            foreach(var s in kav2BridgeUses.OrderBy(y=>y.LevelZ)){
                var h=parcels.Single(p=>p.Key==s.Home);
                if((s.LevelZ==224 && h.Use!=5)||(s.LevelZ==601 && h.Use!=6))
                    throw new InvalidOperationException($"KAV2 alamat usaha berubah {h.Key}");
                feet=new(Kali(s.LevelZ)+1.8f,s.LevelZ);lastBlock=new(-500,-500);StreamKota();
                if(!CanWalk(feet))throw new InvalidOperationException($"KAV2 mulut timur terhalang {s.LevelZ}");
                void Go(Vector2 v,string why){
                    var start=feet;int n=System.Math.Max(1,(int)System.Math.Ceiling(v.DistanceTo(start)/1.2f));
                    for(int i=1;i<=n;i++){
                        var p=start.Lerp(v,i/(float)n);
                        if(!StrideKota(p-feet)||feet.DistanceTo(p)>.003f||Indoors)
                            throw new InvalidOperationException($"KAV2 {s.LevelZ} {why} terhalang di {feet} -> {p}, dari {start} ke {v}");
                        StreamKota();
                    }
                }
                // Check both shoulder tracks of the real pedestrian deck, not
                // just the narrow centreline used by the approach route.
                int shoulderSamples=0;
                foreach(float dz in new[]{-.91f,.91f}){
                    float y=s.LevelZ+dz,edge=Kali(y);
                    for(int t=0;t<=85;t++){
                        var pt=new Vector2(edge+.31f-t*.302f,y);
                        if(!CanWalk(pt))throw new InvalidOperationException($"KAV2 sisi jembatan terhalang {s.LevelZ} {pt}");
                        shoulderSamples++;
                    }
                }
                var west=s.LevelZ==224? new Vector2(-359.13f,224):new Vector2(-377.78f,601);
                var storeFront=new Vector2(h.Door.X,s.LevelZ);
                Go(west,"menyeberang");Go(storeFront,"jalan usaha");
                Go(h.Door+h.Out*.49f,"pintu usaha");
                if(!h.Detail||h.Shell==null||!kav2FrontByParcel.TryGetValue(h.Key,out var bay)||bay==null)
                    throw new InvalidOperationException($"KAV2 tak ada fasad usaha {h.Key} lebar {h.Width}, jalan {h.RoadWidth}");
                if(!KAV2HitsFront(h,bay.P))throw new InvalidOperationException($"KAV2 meja tembus {h.Key}");
                Go(storeFront,"kembali dari pintu");
                // Certify that a current trade worker can stand outside the
                // door while also facing the readied scales/folding ledge.
                var stance=KAV2FindTradeSpots(h,bay).FirstOrDefault();
                if(stance==default || !CanWalk(stance.P))
                    throw new InvalidOperationException($"KAV2 stasiun pekerja kosong {h.Key} {stance}");
                Go(new(stance.P.X,s.LevelZ),"samping meja");Go(stance.P,"posisi pekerja");
                Go(new(stance.P.X,s.LevelZ),"mundur dari meja");workers++;
                Go(west,"kembali ke simpang");
                Go(s.LevelZ==224?new(-356.55f,220):new(-376.55f,605),"jalan tepi air");
                Go(s.To,"gang samping");Go(kav2ActivitySlots.Single(n=>n.YardId==s.Yard).P,"posisi kerja");
                if(s.Root==null || CanWalk(s.At(0,(s.Back+s.Front)/2)))
                    throw new InvalidOperationException($"KAV2 alat tidak nampak/padat {s.Yard}");
                bool posed=kav2ActivitySlots.Any(t=>t.YardId==s.Yard && t.P.DistanceTo(feet)<.007f && t.Face.Dot(-s.F)>.99f);
                if(!posed)throw new InvalidOperationException($"KAV2 posisi pekerja tidak terikat {s.Yard}");
                Go(s.To,"pulang dari pelataran");
                Go(s.LevelZ==224?new(-356.55f,220):new(-376.55f,605),"kembali ke sungai");
                Go(west,"pendekatan jembatan");Go(new(Kali(s.LevelZ)+1.8f,s.LevelZ),"pulang seberang");
                GD.Print($"KAV2BRIDGE z={s.LevelZ} usaha={h.Key} lahan={s.Yard} muat={(s.Yard==861?"beras":"bilas")} jalur=pp posisi_kerja=2 uji_bahu={shoulderSamples}");
                venues++;
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            GD.Print($"KAV2BRIDGES sambung={venues} toko={workers} sungai=lintas_hidup");GetTree().Quit();
        }catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
