using Godot;
using System;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

// --cek-tembok proves the ring is closed; --gambar-tembok [--bidik=0,1] takes plates.
public partial class PainterlyBenchmark
{
    private void TbPeriksa(){
        static void Harus(bool ok,string apa){if(!ok)throw new InvalidOperationException("TEMBOK: "+apa);}
        try{
            // 1. One closed line round everything that people walk on.
            for(int i=0;i<tbRuas.Count;i++)Harus(tbRuas[i].B.IsEqualApprox(tbRuas[(i+1)%tbRuas.Count].A),"ruas putus");
            var cincin=tbRuas.Select(r=>r.A).ToArray();
            Harus(junctions.All(j=>Geometry2D.IsPointInPolygon(j.Point,cincin)),"jalur warga keluar tembok");
            Harus(parcels.All(h=>h.V.All(p=>Geometry2D.IsPointInPolygon(p,cincin))),"bangunan di luar tembok");
            // 2. No standing place on, in or just beyond the wall, all the way round.
            int titik=0;float keliling=0;
            foreach(var r in tbRuas){
                keliling+=r.L;
                for(float s=0;s<=r.L;s+=.1f)for(float d=-.15f;d<=TbTebal+3;d+=.15f){titik++;Harus(!CanWalk(r.Di(s,d)),$"celah di {r.Di(s,d)}");}
            }
            // One movement step must be shorter than the wall is thick.
            Harus(.033f*5.4f<TbTebal,"langkah menembus tembok");
            // 3. Roofs: across and up.
            float loncat=float.MaxValue,naik=float.MaxValue,atap=0;
            foreach(var h in parcels){
                float dekat=tbRuas.Min(r=>h.V.Min(p=>Geometry2D.GetClosestPointToSegment(p,r.A,r.B).DistanceTo(p)));
                loncat=Min(loncat,dekat);float puncak=Grade(h.Centre)+3.2f+3.05f*(h.Tingkat-1)+1;atap=Max(atap,puncak);
                if(dekat<25)naik=Min(naik,TbPuncak+TbPagarAtas-puncak);
            }
            Harus(loncat>8.95f,$"atap terdekat {loncat:F2} m, bisa dilompati");Harus(naik>3&&atap<TbPuncak,"tembok kurang tinggi");
            // 4. The river: bars from bank to bank, narrower than a head, below the bed.
            foreach(var r in new[]{tbRuas[0],tbRuas[2]}){
                var l=r.Lubang.First(l=>l.Jenis==TbBukaan.Air);float petak=(l.Ke-l.Dari-3.6f)/4,celah=petak/Ceiling(petak/TbJarak)-2*TbJeruji;
                Harus(Abs(l.Ke-l.Dari-25)<.01f&&celah<.14f&&TbDasarAir<-7.6f,"jeruji kali berlubang");
                GD.Print($"TEMBOK_AIR lebar={l.Ke-l.Dari:F1}m celah={celah*100:F1}cm bersih={(4*petak-(tbHitung[0]/2)*2*TbJeruji)/25:P0}");
            }
            // 5. The strip itself is open to the player, by every main street.
            int sampai=0;
            foreach(var t in TbTempat()){
                TbKunjung(Array.FindIndex(TbTempat(),q=>q.Nama==t.Nama));Harus(CanWalk(feet),$"tidak bisa berdiri di {t.Nama}");
                Harus(neighbours.Count>0&&TbTempat().Length==6,"tempat kunjungan");
                if(t.Nama.StartsWith("Pintu Air"))continue;
                var arah=t.Nama switch{"Gerbang Kerja"=>Vector2.Right,"Pintu Barang"=>Vector2.Up,"Jalan Buntu"=>Vector2.Down,_=>Vector2.Left};
                var p=feet;int langkah=0;while(langkah++<400&&CanWalk(p+arah*.1f))p+=arah*.1f;
                float sisa=tbRuas.Min(r=>Geometry2D.GetClosestPointToSegment(p,r.A,r.B).DistanceTo(p));GD.Print($"TEMBOK_JALAN {t.Nama}: berhenti {sisa:F2} m dari muka tembok");
                if(t.Nama is "Jalan Buntu" or "Tembok Barat"){Harus(sisa<.5f,$"{t.Nama} terhalang sebelum tembok");}
                sampai++;
            }
            GD.Print($"TEMBOK PASS keliling={keliling:F0}m titik_uji={titik} atap_terdekat={loncat:F2}m atap_tertinggi={atap:F1}m sisa_tinggi={naik:F1}m jalan={sampai}");
            GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    private bool tbPotret;private int tbKe;
    private void TbPotretLangkah(){
        // name, first person, feet, look, eye height, look height, fov or ortho size
        (string n,bool fp,Vector2 di,Vector2 ke,float mata,float bidik,float fov)[] rencana=[
            ("gerbang-kerja",true,new(eastLimit-10.5f,TbPintuZ+3.2f),new(eastLimit+TbSela,TbPintuZ-1),1.6f,4.6f,72),
            ("jalan-raya",true,new(284,520),new(294,470),1.6f,7.5f,72),
            ("pintu-air-hilir",true,new(Kali(3)+.6f,2.5f),new(Kali(0)-14,-TbSela),1.6f,4.2f,82),
            ("jeruji",true,new(Kali(1)+.8f,-2),new(Kali(0)-9,-TbSela),1.6f,-1.0f,66),
            ("pintu-barang",true,new(TbBarangX-2,17),new(TbBarangX+1,-TbSela),1.6f,6.5f,74),
            ("jalan-buntu",true,new(283,829),new(287,850+TbSela),1.6f,6f,74),
            ("barat",true,new(Kali(400)-74,400),new(Kali(372)-80,372),1.6f,8f,74),
            ("dari-jembatan",true,new(Kali(601)-12,601),new(Kali(850)-12,850),1.6f,8f,66),
            ("iso-gerbang",false,new(eastLimit-3,TbPintuZ+1),default,0,0,30),
            ("iso-pintu-air",false,new(Kali(6)+4,6),default,0,0,38),
            ("iso-barat",false,new(Kali(400)-74,400),default,0,0,40),
            ("pasar",true,destinations[0],new(eastLimit,460),1.6f,6f,70),
            ("peta",true,destinations[0],new(eastLimit,460),1.6f,6f,70)];
        var pilih=potretPilih??Enumerable.Range(0,rencana.Length).ToArray();var p=rencana[pilih[tbKe]];
        if(frames++==0){SetFirstPerson(p.fp);if(!p.fp)viewSize=p.fov;Arrive(0);LuPergi(p.di,p.fp?p.ke:p.di+Vector2.Down);foreach(var q in neighbours)q.Actor.Visible=false;KotaTrafikReset();StreetCrowd(0);
            if(p.n=="peta")KotaInput(new InputEventKey{Keycode=Key.M,Pressed=true});}
        guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;KotaCamera();guide.Visible=false;
        if(p.fp){camera.Fov=p.fov;camera.Position=GroundAt(p.di,p.mata);camera.LookAt(GroundAt(p.ke,p.bidik));foreach(var q in neighbours)if(new Vector2(q.Actor.Position.X,q.Actor.Position.Z).DistanceTo(p.di)<2)q.Actor.Visible=false;}
        if(frames<8)return;
        using(var img=GetViewport().GetTexture().GetImage())img.SaveJpg(ReviewFile($"tembok-{pilih[tbKe]:00}-{p.n}{(tembok?"":"-lama")}.jpg"),.93f);
        frames=0;if(++tbKe==pilih.Length){tbPotret=false;GetTree().Quit();}
    }
}
