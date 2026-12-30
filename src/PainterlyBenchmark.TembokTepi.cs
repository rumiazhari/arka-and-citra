using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

// The belt between the last houses and the ring wall. People never leave free
// ground empty: it is fenced into gardens, drying lines, scrap yards, pens and
// graves. Behind them a wire fence, then weeds and a wet ditch, then concrete.
// u runs along the ring, v from the kampung edge (0) to the wall face (7.5).
public partial class PainterlyBenchmark
{
    private enum TpLahan{Kebun,Jemuran,Rongsok,Buangan,Kandang,Kolam,Makam,Lapangan,Tandon,Liar,Taman,Kayu}
    private const float TpPagar=.62f,TpKawat=5.15f; // front fence, wire fence
    private sealed class TpPetak(TpLahan jenis,float dari,float ke,int id){
        public readonly TpLahan Jenis=jenis;public readonly float Dari=dari,Ke=ke;public readonly int Id=id;public Vector2 Pusat;
        public float L=>Ke-Dari;public Node3D? Akar;
        // Yards that belong to one household or trade are locked.
        public bool Terbuka=>Jenis is TpLahan.Jemuran or TpLahan.Lapangan or TpLahan.Taman;
    }
    private readonly List<TpPetak> tpPetak=new();
    private readonly List<(float a,float b,bool Buka)> tpSela=new();
    private float[] tpJarak=[];private float tpTotal;
    private readonly Dictionary<Vector2I,List<(Vector2 A,Vector2 B,float R)>> tpHalang=new();
    private readonly Dictionary<(Species,bool),ArrayMesh> tpPohon=new();private ShaderMaterial? tpDaun;

    private Vector2 TpDi(float s,float v){
        s=Mathf.PosMod(s,tpTotal);int i=Array.BinarySearch(tpJarak,s);if(i<0)i=~i-1;i=Math.Clamp(i,0,tbRuas.Count-1);
        return tbRuas[i].Di(s-tpJarak[i],v-TbSela);
    }
    private float TpDekat(Vector2 p){
        float best=float.MaxValue,s=0;for(int i=0;i<tbRuas.Count;i++){var r=tbRuas[i];float t=Mathf.Clamp((p-r.A).Dot(r.U),0,r.L),d=r.Di(t,0).DistanceSquaredTo(p);if(d<best){best=d;s=tpJarak[i]+t;}}
        return s;
    }
    private void TpHalangi(Vector2 a,Vector2 b,float r=0){
        var lo=TkSel(new Vector2(Min(a.X,b.X),Min(a.Y,b.Y))-Vector2.One*(r+Body));var hi=TkSel(new Vector2(Max(a.X,b.X),Max(a.Y,b.Y))+Vector2.One*(r+Body));
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++){var k=new Vector2I(x,y);if(!tpHalang.TryGetValue(k,out var l))tpHalang[k]=l=new();l.Add((a,b,r));}
    }
    private bool TpBoleh(Vector2 p){
        if(tpHalang.TryGetValue(TkSel(p),out var l))foreach(var (a,b,r) in l){float d=Body*.8f+r;if(Geometry2D.GetClosestPointToSegment(p,a,b).DistanceSquaredTo(p)<d*d)return false;}
        return true;
    }
    // Lots are laid out once for the whole ring; meshes follow the walker.
    private void TpDenah(List<(Vector2 p,float w)> ujung){
        tpJarak=new float[tbRuas.Count];for(int i=0;i<tbRuas.Count;i++){tpJarak[i]=tpTotal;tpTotal+=tbRuas[i].L;}
        for(int i=0;i<4;i++)tpSela.Add((tpJarak[i]-8.6f,tpJarak[i]+8.6f,false));
        for(int i=0;i<tbRuas.Count;i++)foreach(var l in tbRuas[i].Lubang){float m=l.Jenis==TbBukaan.Air?3.5f:l.Jenis==TbBukaan.Kerja?6.5f:4;tpSela.Add((tpJarak[i]+l.Dari-m,tpJarak[i]+l.Ke+m,true));}
        foreach(var (p,w) in ujung){float s=TpDekat(p);tpSela.Add((s-w/2-.5f,s+w/2+.5f,true));}
        float barat=TpDekat(new(Kali(400)-75,400));tpSela.Add((barat-1.6f,barat+1.6f,true));
        // Every so often a footpath squeezes through to the wall.
        for(float s=90;s<tpTotal;s+=170)if(!tpSela.Any(q=>s>q.a-14&&s<q.b+14))tpSela.Add((s-.8f,s+.8f,true));
        tpSela.Sort((a,b)=>a.a.CompareTo(b.a));
        float at=0;int id=0;TpLahan lalu=TpLahan.Liar;
        void Isi(float a,float b){
            while(b-a>3){
                float w=Min(b-a,8+9*Acak(id,801));if(b-a-w<6)w=b-a;if(w>19)w=(b-a)/2;
                bool jalanRaya=TpDi(a,0).X>eastLimit-1;
                TpLahan[] pilih=w<6?[TpLahan.Liar,TpLahan.Kebun,TpLahan.Kayu]:jalanRaya
                    ?[TpLahan.Kebun,TpLahan.Rongsok,TpLahan.Kayu,TpLahan.Tandon,TpLahan.Taman,TpLahan.Liar,TpLahan.Lapangan,TpLahan.Rongsok,TpLahan.Buangan,TpLahan.Kebun]
                    :[TpLahan.Kebun,TpLahan.Jemuran,TpLahan.Kebun,TpLahan.Kandang,TpLahan.Rongsok,TpLahan.Kolam,TpLahan.Lapangan,TpLahan.Makam,TpLahan.Liar,TpLahan.Taman,TpLahan.Jemuran,TpLahan.Buangan,TpLahan.Kayu,TpLahan.Tandon];
                int k=(int)(Acak(id,802)*pilih.Length)%pilih.Length;while(pilih[k]==lalu)k=(k+1)%pilih.Length;
                if(pilih[k]==TpLahan.Lapangan&&w<11)k=0;lalu=pilih[k];
                var q=new TpPetak(pilih[k],a,a+w,id++){Pusat=TpDi(a+w/2,3)};tpPetak.Add(q);TpPagari(q);a+=w;
            }
        }
        foreach(var (a,b,_) in tpSela){if(a>at)Isi(at,a);at=Max(at,b);}
        if(tpTotal-8.6f>at)Isi(at,tpTotal-8.6f);
        // Fallen ends beside passages and round the corners are only weeds.
        foreach(var (a,b,buka) in tpSela)if(!buka){TpHalangi(TpDi(a,TpKawat),TpDi((a+b)/2,TpKawat));TpHalangi(TpDi((a+b)/2,TpKawat),TpDi(b,TpKawat));}
        foreach(var q in tpPetak){
            if(!tpPetak.Any(o=>Abs(o.Ke-q.Dari)<.01f))TpHalangi(TpDi(q.Dari,TpPagar),TpDi(q.Dari,TbSela));
            if(!tpPetak.Any(o=>Abs(o.Dari-q.Ke)<.01f))TpHalangi(TpDi(q.Ke,TpPagar),TpDi(q.Ke,TbSela));
        }
        GD.Print($"TEPI_TEMBOK petak={tpPetak.Count} jenis={string.Join(',',tpPetak.GroupBy(p=>p.Jenis).OrderBy(g=>g.Key).Select(g=>$"{g.Key}:{g.Count()}"))} terisi={tpPetak.Sum(p=>p.L)/tpTotal:P0}");
    }
    private void TpPagari(TpPetak q){
        Vector2 W(float u,float v)=>TpDi(q.Dari+u,v);
        void Garis(float u0,float v0,float u1,float v1){int n=Math.Max(1,(int)(Abs(u1-u0)/4));for(int i=0;i<n;i++)TpHalangi(W(Mathf.Lerp(u0,u1,i/(float)n),Mathf.Lerp(v0,v1,i/(float)n)),W(Mathf.Lerp(u0,u1,(i+1f)/n),Mathf.Lerp(v0,v1,(i+1f)/n)));}
        Garis(0,TpKawat,q.L,TpKawat);Garis(0,TpPagar,0,TpKawat);Garis(q.L,TpPagar,q.L,TpKawat);
        if(q.Terbuka){Garis(0,TpPagar,q.L/2-.9f,TpPagar);Garis(q.L/2+.9f,TpPagar,q.L,TpPagar);}else Garis(0,TpPagar,q.L,TpPagar);
    }
    private void TpAlirkan(bool semua){
        int made=0;
        foreach(var q in tpPetak){
            float d=q.Pusat.DistanceTo(feet);
            if(q.Akar!=null){if(d>92){q.Akar.QueueFree();q.Akar=null;}}
            else if(d<74&&(semua||made++<1))TpBangun(q);
        }
    }
    private MeshInstance3D TpPohon(Node3D akar,Species jenis,Vector3 at,float besar,float yaw){
        bool rendah=tier==Tier.Low;if(!tpPohon.TryGetValue((jenis,rendah),out var mesh))tpPohon[(jenis,rendah)]=mesh=Specimen(jenis,rendah&&jenis<=Species.Bambu);
        if(tpDaun==null){tpDaun=(ShaderMaterial)Mat("#c3c98f",.42f,FinishKind.Leaf);movingMaterials.Add(tpDaun);}
        var m=new MeshInstance3D{Mesh=mesh,MaterialOverride=tpDaun,VisibilityRangeEnd=jenis<=Species.Bambu?92:34,Transform=new(new Basis(Vector3.Up,yaw).Scaled(Vector3.One*besar),at)};
        if(jenis>Species.Bambu)m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;akar.AddChild(m);return m;
    }
    private void TpBangun(TpPetak q){
        int id=q.Id*61+7;float L=q.L;var akar=q.Akar=Group("Tepi"+q.Id,Vector3.Zero);
        Sculpt hijau=new(),beton=new(),seng=new();Joinery kayu=new(),besi=new(),cat=new(),tanah=new(),daun=new();var kawat=new Cetakan();var lu=new LuRumah(akar);
        float A(int s)=>Acak(id,s);
        Vector3 W(float u,float v,float y=0){var p=TpDi(q.Dari+u,v);return GroundAt(p,y+.03f);}
        float Yaw(float u,float v){var a=TpDi(q.Dari+u,v);var b=TpDi(q.Dari+u,v+.3f);return Atan2(b.X-a.X,b.Y-a.Y);}
        void Balok(Sculpt s,float u0,float u1,float v0,float v1,float y0,float y1,string w,float miring=0){
            var c=new Color(w);Vector3 P(int a,int b,int e)=>W(a==0?u0:u1,b==0?v0:v1,(e==0?y0:y1)+(b==1?miring:0));
            Vector3 n=(P(0,1,0)-P(0,0,0)).Normalized(),t=(P(1,0,0)-P(0,0,0)).Normalized();
            TbBidang(s,P(0,0,0),P(1,0,0),P(1,0,1),P(0,0,1),-n,c);TbBidang(s,P(0,1,0),P(1,1,0),P(1,1,1),P(0,1,1),n,c);
            TbBidang(s,P(0,0,1),P(1,0,1),P(1,1,1),P(0,1,1),Vector3.Up,c);TbBidang(s,P(0,0,0),P(1,0,0),P(1,1,0),P(0,1,0),Vector3.Down,c.Darkened(.3f));
            TbBidang(s,P(0,0,0),P(0,1,0),P(0,1,1),P(0,0,1),-t,c);TbBidang(s,P(1,0,0),P(1,1,0),P(1,1,1),P(1,0,1),t,c);
        }
        void Taruh(Brg b,float u,float v,float y=0,float putar=0,int ragam=0,float besar=1,Vector3 guling=default){
            var d=brgData[b];var bs=new Basis(Vector3.Up,Yaw(u,v)+putar);if(guling!=default)bs*=Basis.FromEuler(guling);
            akar.AddChild(new MeshInstance3D{Mesh=BrgDapat(b,ragam).Jala,MaterialOverride=BrgMaterial(d.Bahan),Transform=new(bs.Scaled(Vector3.One*besar),W(u,v,y)),VisibilityRangeEnd=46});
        }
        void Rumput(float u,float v,float tinggi,int n,int k){
            var c=W(u,v,-.04f);for(int i=0;i<n;i++){float a=Tau*Acak(id*17+k,i+20),r=tinggi*(.25f+.5f*Acak(id*17+k,i+40)),h=tinggi*(.55f+.5f*Acak(id*17+k,i+60));var o=c+new Vector3(Cos(a),0,Sin(a))*.09f;
                hijau.Flex=p=>.16f*Max(0,p.Y-c.Y);
                hijau.Leaf(o,o+new Vector3(Cos(a)*r,h,Sin(a)*r),.022f+.03f*tinggi,new(Pilih(["#5e7a3c","#76903f","#8d9a48","#a59a54","#4f6b38"],id*17+k,i+80)));}
            hijau.Flex=null;
        }
        void Tiang(Joinery j,float u,float v,float y0,float y1,float r,string w)=>j.Beam(W(u,v,y0),W(u,v,y1),r,w,6);
        // Ground: trodden sand by the lane, turf or soil in the lot, dark damp by the wall.
        {
            var alas=new Sculpt();float hijauan=q.Jenis switch{TpLahan.Lapangan or TpLahan.Makam or TpLahan.Taman=>.85f,TpLahan.Liar=>1,TpLahan.Jemuran=>.6f,TpLahan.Kebun or TpLahan.Kandang=>.35f,_=>.15f};
            int nu=(int)Ceiling(L/.8f);const int nv=11;
            Color Rona(int i,int j){
                float v=TbSela*j/nv,n=Acak(q.Id*977+i,810+j);if(i==0||i==nu)n=Acak((int)((q.Dari+(i==0?0:L))*10),810+j);
                var pasir=new Color("#b6a27c");var rumput=new Color("#5b7d2e").Lerp(new("#8b9440"),n);var lumpur=new Color("#4a4f2c").Lerp(new("#5d7431"),n);
                float tengah=Mathf.SmoothStep(.4f,1.3f,v)*(hijauan*(.7f+.6f*n)),luar=Mathf.SmoothStep(4.4f,5.9f,v);
                return pasir.Lerp(new Color("#8a7150"),Mathf.SmoothStep(.4f,1.3f,v)*.7f).Lerp(rumput,Mathf.Clamp(tengah,0,1)).Lerp(lumpur,luar);
            }
            for(int i=0;i<nu;i++)for(int j=0;j<nv;j++){
                Vector3 P(int a,int b){var p=TpDi(q.Dari+L*a/nu,TbSela*b/nv);return GroundAt(p,.034f+(b is 0 or nv?0:.05f*Acak(q.Id*31+a,840+b)*(a is 0||a==nu?0:1)));}
                alas.Gradasi(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),Rona(i,j),Rona(i+1,j),Rona(i+1,j+1),Rona(i,j+1));
            }
            var m=Authored(alas,Vector3.Zero,"#d6c9a8",akar,.55f,FinishKind.Soil);m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        // Wire fence on concrete posts all along the back, barbed on top.
        {
            int n=(int)Ceiling(L/2.6f);for(int i=0;i<=n;i++){float u=L*i/n;if(i==n&&tpPetak.Any(o=>Abs(o.Dari-q.Ke)<.01f))break;
                besi.Beam(W(u,TpKawat,-.1f),W(u,TpKawat,2.15f),.045f,"#a5a195",5);besi.Beam(W(u,TpKawat,2.12f),W(u,TpKawat-.34f,2.5f),.032f,"#a5a195",5);}
            for(int i=0;i<n;i++){
                float a=L*i/n,b=L*(i+1)/n;for(int k=0;k<3;k++){float f=k/2f;besi.Beam(W(a,TpKawat-.12f-.2f*f,2.24f+.24f*f),W(b,TpKawat-.12f-.2f*f,2.24f+.24f*f),.008f,"#6f5f4e",3);}
                besi.Beam(W(a,TpKawat,2.05f),W(b,TpKawat,2.05f),.014f,"#7e6a57",4);
                float kendur=.12f*Acak(id+i,861);bool robek=Acak(id+i,862)<.10f;
                kawat.Lembar("",W(a,TpKawat,.05f),W(b,TpKawat,.05f),W(b,TpKawat,robek?1.1f:2.05f),W(a,TpKawat,2.05f-kendur),Bh2.Kawat,.55f+.4f*Acak(id+i,863),Acak(id+i,864),1,1,null,null,new(b-a,2));
            }
        }
        // Behind it: weeds, a shallow ditch and creepers finding the joints.
        for(int k=0;k<L*9;k++){float u=L*Acak(id+k,871),v=TpKawat+.15f+2.05f*Acak(id+k,872);Rumput(u,v,.45f+.6f*Acak(id+k,873)*(v>6?1.1f:.8f),tier==Tier.Low?4:7,k);}
        TbBidang(beton,W(0,6.95f,.012f),W(L,6.95f,.012f),W(L,7.32f,.012f),W(0,7.32f,.012f),Vector3.Up,new("#3f4033"));
        for(int k=0;k<L/3.2f;k++)if(Acak(id+k,875)<.55f){
            float u=L*Acak(id+k,876),t=.8f+2.4f*Acak(id+k,877);var a=W(u,TbSela-.05f);
            for(int i=0;i<3+(int)(t*3);i++){float y=t*Acak(id+k*13,i+900),x=(Acak(id+k*13,i+930)-.5f)*1.5f*(1-y/(t+.6f));var p=W(Mathf.Clamp(u+x,0,L),TbSela-.05f,y);
                daun.Shape.Leaf(p,p+new Vector3(.06f*Sin(i),-.22f,.06f*Cos(i))+(W(u,TbSela-.3f)-a)*.5f,.10f,new(Pilih(["#4b6a37","#5f7d3f","#3f5a34"],id+k,i+960)));}
            daun.Beam(a,W(u+.1f,TbSela-.04f,t*.9f),.012f,"#5a4a34",3);
        }
        for(int k=0;k<L/2;k++){float u=L*Acak(id+k,881),v=5.4f+1.9f*Acak(id+k,882);Taruh(Pilih2([Brg.Bungkus,Brg.BotolPlastik,Brg.Kaleng,Brg.BatuKali,Brg.KantongSampah,Brg.Bata],id+k),u,v,0,Tau*Acak(id+k,883),k);}
        // Side and front fences in whatever the holder could find.
        int pagar=q.Jenis switch{TpLahan.Kebun or TpLahan.Kandang=>1,TpLahan.Rongsok or TpLahan.Kayu=>2,TpLahan.Tandon=>3,TpLahan.Buangan or TpLahan.Makam=>4,TpLahan.Liar=>A(890)<.5f?2:1,TpLahan.Kolam=>A(890)<.5f?1:3,_=>0};
        void Pagar(float u0,float v0,float u1,float v1,int jenis,int salt){
            float len=new Vector2(u1-u0,v1-v0).Length();if(len<.2f)return;Vector3 F(float t,float y,float geser=0)=>W(Mathf.Lerp(u0,u1,t)+(v1-v0)/len*geser,Mathf.Lerp(v0,v1,t)-(u1-u0)/len*geser,y);
            if(jenis==0){ // painted stakes and a single rail
                int n=Math.Max(1,(int)(len/1.5f));for(int i=0;i<=n;i++)kayu.Beam(F(i/(float)n,-.05f),F(i/(float)n,.62f),.035f,i%2==0?"#d9d2bd":"#5f8f86",5);for(int i=0;i<n;i++)kayu.Beam(F(i/(float)n,.52f),F((i+1f)/n,.52f),.022f,"#b9a888",5);
            }else if(jenis==1){ // split bamboo
                int n=(int)(len/.135f);for(int i=0;i<=n;i++){float h=1.0f+.32f*Acak(salt+i,891);if(Acak(salt+i,892)<.05f)continue;var a=F(i/(float)n,-.05f);kayu.Beam(a,F(Mathf.Clamp(i/(float)n+.02f*(Acak(salt+i,893)-.5f),0,1),h),.017f,Pilih(["#a8935c","#8d7a4c","#b8a470","#7a6a48"],salt+i,894),4);}
                foreach(float y in new[]{.32f,.86f})kayu.Beam(F(0,y,.03f),F(1,y,.03f),.02f,"#8d7a4c",5);
            }else if(jenis==2){ // reused roofing sheets
                for(float x=0;x<len-.05f;){float w=Min(len-x,.62f+.35f*Acak(salt+(int)(x*10),895)),h=1.55f+.5f*Acak(salt+(int)(x*10),896);
                    var c=new Color(Pilih(KuSeng,salt+(int)(x*10),897));float g=.03f*Acak(salt+(int)(x*10),898);
                    int m=5;for(int i=0;i<m;i++){float a=(x+w*i/m)/len,b=(x+w*(i+1)/m)/len,ga=g+(i%2==0?0:.035f),gb=g+(i%2==0?.035f:0);
                        seng.FlatQuad(F(a,.02f,ga),F(b,.02f,gb),F(b,h,gb),F(a,h,ga),c.Darkened(i%2*.12f));seng.FlatQuad(F(a,h,ga),F(b,h,gb),F(b,.02f,gb),F(a,.02f,ga),c.Darkened(.1f+i%2*.12f));}
                    if(Acak(salt+(int)(x*10),899)<.5f)kayu.Beam(F(Mathf.Clamp(x/len,0,1),-.05f,-.03f),F(Mathf.Clamp(x/len,0,1),h+.1f,-.03f),.03f,"#6f5a40",5);x+=w-.03f;}
            }else if(jenis==3){ // proper wire with a lock
                int n=Math.Max(1,(int)(len/2.2f));for(int i=0;i<=n;i++)besi.Beam(F(i/(float)n,-.05f),F(i/(float)n,1.95f),.028f,"#5f7a68",6);
                besi.Beam(F(0,1.92f),F(1,1.92f),.02f,"#5f7a68",5);kawat.Lembar("",F(0,.05f),F(1,.05f),F(1,1.92f),F(0,1.92f),Bh2.Kawat,.35f,Acak(salt,864),1,1,null,null,new(len,1.87f));
            }else{ // low block wall, unplastered
                int n=(int)Ceiling(len/.42f);for(int baris=0;baris<4;baris++)for(int i=0;i<n;i++){if(baris==3&&Acak(salt+i,901)<.45f)continue;
                    float a=Mathf.Clamp((i+(baris%2)*.5f)/n,0,1),b=Mathf.Clamp((i+.95f+(baris%2)*.5f)/n,0,1);if(b-a<.01f)continue;var c=new Color(Pilih(["#a5a196","#938f84","#b0aa9b","#8a867a"],salt+i*5+baris,902));float y0=baris*.2f,y1=y0+.188f;
                    foreach(int s in new[]{-1,1})TbBidang(beton,F(a,y0,.05f*s),F(b,y0,.05f*s),F(b,y1,.05f*s),F(a,y1,.05f*s),(F(a,0,.05f*s)-F(a,0)).Normalized(),c);
                    TbBidang(beton,F(a,y1,-.05f),F(b,y1,-.05f),F(b,y1,.05f),F(a,y1,.05f),Vector3.Up,c);foreach(var (t,s) in new[]{(a,-1f),(b,1f)})TbBidang(beton,F(t,y0,-.05f),F(t,y0,.05f),F(t,y1,.05f),F(t,y1,-.05f),(F(1,0)-F(0,0)).Normalized()*s,c);}
            }
        }
        float pintu=q.Terbuka?.9f:0;
        Pagar(0,TpPagar,L/2-pintu,TpPagar,pagar,id);Pagar(L/2+pintu,TpPagar,L,TpPagar,pagar,id+500);
        Pagar(0,TpPagar+.05f,0,TpKawat-.05f,pagar==0?1:pagar,id+900);
        if(!tpPetak.Any(o=>Abs(o.Dari-q.Ke)<.01f)){Pagar(L,TpPagar+.05f,L,TpKawat-.05f,pagar==0?1:pagar,id+1300);}
        if(!q.Terbuka&&pagar>1){ // a gate leaf with chain
            float g=L*(.3f+.4f*A(903));Balok(cat.Shape,g-.5f,g+.5f,TpPagar-.09f,TpPagar-.05f,.08f,1.75f,Pilih(["#4f6f66","#7a4a32","#5a6a7c"],id,904));Tiang(besi,g-.53f,TpPagar-.07f,0,1.9f,.03f,"#6d6a60");Tiang(besi,g+.53f,TpPagar-.07f,0,1.9f,.03f,"#6d6a60");besi.Beam(W(g+.36f,TpPagar-.12f,.95f),W(g+.6f,TpPagar-.12f,.92f),.018f,"#3b3a36",5);
        }
        switch(q.Jenis){
        case TpLahan.Kebun:
            for(int b=0;b<4;b++){float v=1.15f+b*.95f;int tanam=(int)(Acak(id+b,910)*5);
                Balok(tanah.Shape,.5f,L-.5f,v,v+.55f,-.02f,.13f,b%2==0?"#6d5138":"#7a5c40");
                for(float u=.7f;u<L-.6f;u+=tanam==0?.9f:.42f){int s=id*7+b*97+(int)(u*20);if(Acak(s,911)<.08f)continue;var c=W(u,v+.27f,.12f);
                    if(tanam==0){Tiang(kayu,u,v+.27f,.1f,1.65f,.013f,"#9a8656");for(int i=0;i<11;i++){float a=i*2.4f;var p=c+Vector3.Up*(.15f+.13f*i);daun.Shape.Leaf(p,p+new Vector3(Cos(a)*.24f,-.03f,Sin(a)*.24f),.085f,new(i%3==0?"#7f9c47":"#55773a"));}} // climbing beans
                    else if(tanam==1){daun.Beam(c,c+Vector3.Up*.95f,.014f,"#8c6f55",4);for(int i=0;i<7;i++){float a=i*2.4f;var p=c+Vector3.Up*(.55f+.06f*i);for(int k=-1;k<2;k++)daun.Shape.Leaf(p,p+new Vector3(Cos(a+k*.5f)*.34f,.04f,Sin(a+k*.5f)*.34f),.045f,new(i%2==0?"#5f7f3b":"#4c6c36"));}} // cassava
                    else if(tanam==2){for(int i=0;i<9;i++){float a=i*2.4f;var p=c+Vector3.Up*(.2f+.05f*(i%3));daun.Shape.Leaf(c,p+new Vector3(Cos(a)*.17f,.05f,Sin(a)*.17f),.05f,new("#4f7538"));if(i%3==0)daun.Beam(p+new Vector3(Cos(a)*.1f,.02f,Sin(a)*.1f),p+new Vector3(Cos(a)*.1f,-.07f,Sin(a)*.1f),.010f,"#c0341f",4);}} // chilli
                    else for(int i=0;i<8;i++){float a=i*2.4f;daun.Shape.Leaf(c,c+new Vector3(Cos(a)*.16f,.13f+.05f*(i%3),Sin(a)*.16f),.062f,new(tanam==3?i%2==0?"#8fb04c":"#75983f":i%2==0?"#5d8a4a":"#7d4a5a"));} // greens
                }}
            TpPohon(akar,A(912)<.6f?Species.Pisang:Species.Pepaya,W(L-1f,4.5f),.95f,A(913)*6);if(L>10)TpPohon(akar,Species.Pisang,W(1.2f,4.6f),.8f,A(914)*6);
            Taruh(Brg.Ember,.8f,.95f,0,1,id);Taruh(Brg.Jerigen,1.2f,.95f,0,2,id+1);break;
        case TpLahan.Jemuran:
            for(int b=0;b<3;b++){float v=1.5f+b*1.35f;int n=Math.Max(1,(int)(L/4.2f));for(int i=0;i<=n;i++){float u=.7f+(L-1.4f)*i/n;Tiang(kayu,u,v,-.05f,1.98f,.032f,"#8d7650");kayu.Beam(W(u,v-.28f,1.9f),W(u,v+.28f,1.9f),.02f,"#8d7650",5);}
                for(int i=0;i<n;i++){float a=.7f+(L-1.4f)*i/n,e=.7f+(L-1.4f)*(i+1)/n;var p=W(a,v,1.9f);var r=W(e,v,1.9f);besi.Beam(p,r+Vector3.Down*.0f,.006f,"#c9c4b4",3);LuTali(lu,p,r,id*5+b*31+i,.78f,cat);}}
            Taruh(Brg.Ember,1,1,0,0,id);Taruh(Brg.Keranjang,L-1.2f,1.1f,0,1,id);Taruh(Brg.BangkuPlastik,L-1.8f,4.4f,0,1,id);break;
        case TpLahan.Rongsok:
            Tiang(kayu,.5f,4.8f,0,2.5f,.05f,"#6f5a40");Tiang(kayu,3.6f,4.8f,0,2.5f,.05f,"#6f5a40");Tiang(kayu,.5f,2.6f,0,2.1f,.05f,"#6f5a40");Tiang(kayu,3.6f,2.6f,0,2.1f,.05f,"#6f5a40");Balok(seng,.2f,3.9f,2.3f,5f,2.1f,2.14f,Pilih(KuSeng,id,920),.42f);
            for(int k=0;k<L*4.2f;k++){int s=id+k*7;float t=Acak(s,921),u=.7f+(L-1.4f)*Acak(s,922),v=1.3f+3.3f*Acak(s,923),r=Abs(u-L*.62f)/(L*.4f);float y=Max(0,.75f*(1-r))*Acak(s,924);
                Taruh(Pilih2([Brg.BanBekas,Brg.Besi,Brg.MesinRongsok,Brg.Drum,Brg.KulkasRusak,Brg.MesinCuci,Brg.SengBekas,Brg.Karung,Brg.Kardus,Brg.TvTabung,Brg.GulunganKabel,Brg.Velg,Brg.Karung,Brg.KipasAngin,Brg.KratBotol],s),u,v,y,Tau*t,k,1,y>.2f?new(.5f*(t-.5f),0,.9f*(Acak(s,925)-.5f)):default);}
            Taruh(Brg.GerobakDorong,L-1.6f,1.6f,0,1.2f,id);break;
        case TpLahan.Buangan:
            {float cu=L/2,cv=3.4f;for(int k=0;k<9;k++){float a=k*Tau/9,b=(k+1)*Tau/9;Vector3 E(float t,float r,float y)=>W(Mathf.Clamp(cu+Cos(t)*r*L*.36f,.2f,L-.2f),Mathf.Clamp(cv+Sin(t)*r*1.5f,1,4.9f),y);
                foreach(var (r0,y0,r1,y1) in new[]{(1f,0f,.62f,.55f),(.62f,.55f,.2f,.95f),(.2f,.95f,0f,1f)})tanah.Shape.Quad(E(a,r0,y0),E(a,r1,y1*(.85f+.3f*Acak(id+k,930))),E(b,r1,y1*(.85f+.3f*Acak(id+(k+1)%9,930))),E(b,r0,y0),new(k%2==0?"#5d5344":"#6b5f4c"));}
            for(int k=0;k<L*9;k++){int s=id+k*11;float a=Tau*Acak(s,931),r=Sqrt(Acak(s,932));float y=r>.62f?.55f*(1-r)/.38f:r>.2f?.55f+.4f*(.62f-r)/.42f:.95f;
                Taruh(Pilih2([Brg.KantongSampah,Brg.KantongSampah,Brg.Bungkus,Brg.Karung,Brg.BotolPlastik,Brg.Styrofoam,Brg.Kardus,Brg.KainTergeletak,Brg.KantongSampah,Brg.Koran,Brg.GelasPlastik],s),Mathf.Clamp(cu+Cos(a)*r*L*.36f,.3f,L-.3f),Mathf.Clamp(cv+Sin(a)*r*1.5f,1,4.8f),y*.92f,Tau*Acak(s,933),k);}
            Taruh(Brg.GerobakDorong,1.3f,1.4f,0,.6f,id);Taruh(Brg.SapuLidi,1.9f,1.0f,.02f,.3f,0,1,new(1.5f,0,0));break;}
        case TpLahan.Kandang:
            {float w=Min(L-1.6f,6.5f);for(int i=0;i<=3;i++)foreach(float v in new[]{2.8f,4.6f})Tiang(kayu,.8f+w*i/3,v,0,v<3?1.65f:2.05f,.05f,"#7a6344");
            Balok(kayu.Shape,.8f,.8f+w,2.8f,4.6f,.50f,.56f,"#8d7650");for(float y=.72f;y<1.3f;y+=.2f){kayu.Beam(W(.8f,2.8f,y),W(.8f+w,2.8f,y),.02f,"#a08a5c",5);foreach(float u in new[]{.8f,.8f+w})kayu.Beam(W(u,2.8f,y),W(u,4.6f,y),.02f,"#a08a5c",5);}
            for(float u=.9f;u<.8f+w;u+=.32f)kayu.Beam(W(u,2.8f,.55f),W(u,2.8f,1.32f),.016f,"#a08a5c",4);
            Balok(seng,.5f,1.1f+w,2.45f,4.85f,1.66f,1.70f,Pilih(KuSeng,id,940),.45f);Balok(kayu.Shape,1.2f,.8f+w*.7f,2.5f,2.72f,.62f,.80f,"#6b5238");
            for(int k=0;k<14;k++){float u=1+w*Acak(id+k,941);var p=W(u,2.6f,.8f);daun.Shape.Leaf(p,p+new Vector3(.2f*Sin(k),.10f,.2f*Cos(k)),.03f,new("#7f9447"));}
            for(int k=0;k<2+(int)(L/5);k++)Taruh(Brg.KurunganAyam,1.2f+1.5f*k,1.35f+.3f*(k%2),0,k,id+k);Taruh(Brg.Karung,L-.9f,4.3f,0,1,id);Taruh(Brg.Baskom,L-1.3f,1.5f,0,0,id);TpPohon(akar,Species.Pisang,W(L-.9f,3.4f),.85f,2);break;}
        case TpLahan.Kolam:
            {int n=Math.Max(1,(int)(L/4.5f));for(int i=0;i<n;i++){float a=.6f+(L-.6f)*i/n,b=(L-.6f)*(i+1)/n+.1f;string t=i%2==0?"#2f5f8f":"#2f6a5a";
                Balok(cat.Shape,a,b,1.2f,1.3f,0,.72f,t);Balok(cat.Shape,a,b,4.4f,4.5f,0,.72f,t);Balok(cat.Shape,a,a+.1f,1.3f,4.4f,0,.72f,t);Balok(cat.Shape,b-.1f,b,1.3f,4.4f,0,.72f,t);
                TbBidang(besi.Shape,W(a+.1f,1.3f,.58f),W(b-.1f,1.3f,.58f),W(b-.1f,4.4f,.58f),W(a+.1f,4.4f,.58f),Vector3.Up,new("#35402c"));
                for(float u=a;u<b;u+=.95f){Tiang(kayu,u,1.15f,0,.86f,.028f,"#8d7650");Tiang(kayu,u,4.55f,0,.86f,.028f,"#8d7650");}kayu.Beam(W(a,1.15f,.76f),W(b,1.15f,.76f),.022f,"#a08a5c",5);
                besi.Beam(W(a+.4f,4.6f,1.2f),W(a+.4f,3.9f,.62f),.03f,"#c9cfd0",6);
                for(int k=0;k<9;k++){var p=W(Mathf.Lerp(a+.3f,b-.3f,Acak(id+k+i*20,950)),Mathf.Lerp(1.5f,4.2f,Acak(id+k+i*20,951)),.59f);for(int e=0;e<5;e++)daun.Shape.Leaf(p,p+new Vector3(.13f*Cos(e*1.25f),.045f,.13f*Sin(e*1.25f)),.05f,new("#6f9a45"));}}
            Taruh(Brg.Ember,L/2,.95f,0,0,id);Taruh(Brg.Karung,L-.5f,.98f,0,1,id+1);break;}
        case TpLahan.Makam:
            {for(float u=.9f;u<L-.8f;u+=1.15f)for(int b=0;b<2;b++){int s=id+(int)(u*10)+b*300;if(Acak(s,960)<.16f)continue;float v=1.05f+b*2.05f,g=.05f*(Acak(s,961)-.5f);string w=Pilih(["#b9b4a4","#a9b6ae","#8f9a8a","#c4bba6"],s,962);
                Balok(beton,u-.33f+g,u+.33f+g,v,v+1.6f,0,.17f,w);Balok(tanah.Shape,u-.22f+g,u+.22f+g,v+.12f,v+1.48f,.16f,.20f,"#5f6b3c");Balok(beton,u-.17f+g,u+.17f+g,v+1.44f,v+1.52f,.17f,.62f+.1f*Acak(s,963),w);Balok(beton,u-.12f+g,u+.12f+g,v+.06f,v+.12f,.17f,.42f,w);
                if(Acak(s,964)<.5f)for(int k=0;k<7;k++){var p=W(u+g+.15f*Sin(k*2),v+.4f+.13f*k,.21f);daun.Shape.Leaf(p,p+new Vector3(.05f,.02f,.03f),.03f,new(k%2==0?"#d8a5b0":"#efe6d2"));}}
            TpPohon(akar,Species.Mangga,W(L*.5f,4.6f),1.05f,A(965)*6);for(int k=0;k<L*4;k++)Rumput(L*Acak(id+k,966),.8f+4*Acak(id+k,967),.16f+.14f*Acak(id+k,968),4,k+700);break;}
        case TpLahan.Lapangan:
            foreach(float u in new[]{.75f,L-.75f}){Tiang(kayu,u,2f,0,1.35f,.04f,"#e3dcc8");Tiang(kayu,u,3.8f,0,1.35f,.04f,"#e3dcc8");kayu.Beam(W(u,2,1.35f),W(u,3.8f,1.35f),.035f,"#e3dcc8",5);kawat.Lembar("",W(u+(u<2?-.5f:.5f),2,.05f),W(u+(u<2?-.5f:.5f),3.8f,.05f),W(u,3.8f,1.33f),W(u,2,1.33f),Bh2.Kawat,.1f,.5f,1,1,null,null,new(1.8f,1.4f));}
            for(int k=0;k<L*11;k++){float u=L*Acak(id+k,970),v=.8f+4.2f*Acak(id+k,971);if(Abs(v-2.9f)<1f&&Abs(u-L/2)<L*.36f)continue;Rumput(u,v,.16f+.16f*Acak(id+k,972),5,k+700);}
            Taruh(Brg.BangkuPanjang,L/2+2.4f,4.7f,0,0,id);Taruh(Brg.Sandal,1.3f,1.3f,0,1,id);break;
        case TpLahan.Tandon:
            {float u=L*.62f,v=3.2f;foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})besi.Beam(W(u+a*.95f,v+b*.95f,0),W(u+a*.8f,v+b*.8f,3.1f),.055f,"#6c7f86",6);
            foreach(float y in new[]{1.1f,2.2f})for(int k=0;k<4;k++){(float x,float z)[] c=[(-1,-1),(1,-1),(1,1),(-1,1)];float m=.95f-.05f*y;var p=c[k];var r=c[(k+1)%4];besi.Beam(W(u+p.x*m,v+p.z*m,y),W(u+r.x*m,v+r.z*m,y),.03f,"#6c7f86",5);besi.Beam(W(u+p.x*m,v+p.z*m,y-1),W(u+r.x*m,v+r.z*m,y),.018f,"#6c7f86",4);}
            Balok(besi.Shape,u-1,u+1,v-1,v+1,3.1f,3.2f,"#59696e");var t=W(u,v,3.2f);cat.Shape.Tube([t,t+Vector3.Up*.12f,t+Vector3.Up*1.45f,t+Vector3.Up*1.7f,t+Vector3.Up*1.85f],[.82f,.88f,.88f,.62f,.24f],new("#c98a2e"),14,0);
            besi.Beam(W(u+.7f,v-.7f,3.2f),W(u+.9f,v-.9f,0),.03f,"#c9cfd0",6);float x0=.8f,x1=Min(3.2f,u-1.3f);if(x1>x0+1){Balok(beton,x0,x1,2.6f,4.6f,0,2.1f,"#b7b2a2");Balok(seng,x0-.2f,x1+.2f,2.35f,4.8f,2.1f,2.15f,Pilih(KuSeng,id,975),.25f);Balok(cat.Shape,x0+.3f,x0+1.05f,2.56f,2.6f,0,1.75f,"#4a6a72");}
            besi.Beam(W(x1,3.6f,.35f),W(u,3.6f,.35f),.045f,"#5a7f9a",7);for(int k=0;k<L*2;k++)Rumput(L*Acak(id+k,976),.9f+4*Acak(id+k,977),.25f,5,k+700);break;}
        case TpLahan.Liar:
            for(int k=0;k<L*7;k++)Rumput(L*Acak(id+k,980),.75f+4.2f*Acak(id+k,981),.3f+.6f*Acak(id+k,982),tier==Tier.Low?4:7,k+700);
            for(int k=0;k<1+L/5;k++)TpPohon(akar,Pilih2([Species.Bambu,Species.Mangga,Species.Pisang,Species.Pepaya,Species.Kelapa],id+k),W(1.1f+(L-2.2f)*Acak(id+k,983),2.2f+2.2f*Acak(id+k,984)),.8f+.35f*Acak(id+k,985),k);
            for(int k=0;k<L;k++)Taruh(Pilih2([Brg.Batako,Brg.Bata,Brg.BatuKali,Brg.BanBekas,Brg.Genteng,Brg.KasurBekas],id+k*3),L*Acak(id+k,986),1+3.6f*Acak(id+k,987),0,k,k,1,new(brgData[Pilih2([Brg.Batako,Brg.Bata,Brg.BatuKali,Brg.BanBekas,Brg.Genteng,Brg.KasurBekas],id+k*3)].Sandar?1.4f:0,0,0));
            for(int k=0;k<L/2;k++)TpPohon(akar,Species.Shrub,W(L*Acak(id+k,988),1+3.8f*Acak(id+k,989)),1.2f+Acak(id+k,990),k);break;
        case TpLahan.Taman:
            {string[] w=["#c4483a","#e0b52e","#3f7fae","#5c9a5a","#e8e0cc"];for(int k=0;k<L/1.3f;k++){float u=.6f+k*1.3f;if(Abs(u-L/2)<1.2f)continue;var p=W(u,1f,.02f);var c=new Color(w[(k+q.Id)%5]);
                Vector3[] ring=Enumerable.Range(0,11).Select(i=>p+new Vector3(.25f*Cos(i*Tau/10),.02f,.25f*Sin(i*Tau/10))).ToArray();cat.Shape.Tube(ring,Enumerable.Repeat(.09f,11).ToArray(),c,6,0);
                for(int i=0;i<9;i++){float a=i*2.4f;daun.Shape.Leaf(p,p+new Vector3(.2f*Cos(a),.3f+.06f*(i%3),.2f*Sin(a)),.05f,new(i%2==0?"#5d8344":"#7c9a4b"));}daun.Shape.Leaf(p+Vector3.Up*.34f,p+new Vector3(.09f,.42f,0),.05f,new(w[(k+2)%5]));daun.Shape.Leaf(p+Vector3.Up*.34f,p+new Vector3(-.09f,.42f,.03f),.05f,new(w[(k+2)%5]));}
            foreach(float u in new[]{L*.25f,L*.75f}){TpPohon(akar,Species.Mangga,W(u,3.7f),1.1f,u);Balok(kayu.Shape,u-.85f,u+.85f,2.35f,2.72f,.36f,.42f,"#8f6d47");foreach(float o in new[]{-.65f,.65f})Balok(beton,u+o-.09f,u+o+.09f,2.38f,2.69f,0,.36f,"#aaa598");}
            for(int k=0;k<L*11;k++){float u=L*Acak(id+k,991),v=.8f+4.2f*Acak(id+k,992);if(Abs(u-L/2)<.9f&&v<3)continue;Rumput(u,v,.16f+.16f*Acak(id+k,993),5,k+700);}break;}
        case TpLahan.Kayu:
            {float w=Min(L-1.2f,4.6f);Tiang(kayu,.7f,2.2f,0,2.2f,.05f,"#6f5a40");Tiang(kayu,.7f+w,2.2f,0,2.2f,.05f,"#6f5a40");Tiang(kayu,.7f,4.7f,0,2.6f,.05f,"#6f5a40");Tiang(kayu,.7f+w,4.7f,0,2.6f,.05f,"#6f5a40");Balok(seng,.4f,1f+w,1.9f,4.95f,2.2f,2.24f,Pilih(KuSeng,id,995),.45f);
            for(int k=0;k<34;k++){int b=k/9;kayu.Beam(W(.9f,3f+(k%9)*.17f+b*.05f,.12f+b*.14f),W(.5f+w*(.9f+.1f*Acak(id+k,996)),3f+(k%9)*.17f+b*.05f,.12f+b*.14f),.055f,Pilih(["#b39a5e","#9c8850","#8a9a58","#c2ab70"],id+k,997),6);}
            if(L>7)for(int k=0;k<26;k++){float u=w+1.7f+(k%4)*.42f;if(u>L-.4f)continue;Balok(beton,u,u+.38f,3.3f+(k/4%3)*.3f,3.4f+(k/4%3)*.3f+.16f,k/12*.2f,k/12*.2f+.19f,k%3==0?"#a5a196":"#938f84");}
            for(int k=0;k<12;k++)kayu.Beam(W(L-.7f-.09f*k,TpKawat-.1f,1.9f+.3f*Acak(id+k,998)),W(L-.8f-.09f*k,TpKawat-.75f,0),.035f,"#a98a5c",5);Taruh(Brg.KotakPerkakas,w,1.5f,0,.4f,id);break;}
        }
        void Pasang(Sculpt s,string w,float tua,FinishKind k,float jauh,bool bayang=true){if(s.Triangles==0)return;var m=Authored(s,Vector3.Zero,w,akar,tua,k);m.VisibilityRangeEnd=jauh;if(!bayang)m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;}
        Pasang(hijau,"#c7cc90",.42f,FinishKind.Leaf,tier==Tier.Low?38:52,false);Pasang(daun.Shape,"#cdd39a",.4f,FinishKind.Leaf,70);Pasang(kayu.Shape,"#d8c8a8",.5f,FinishKind.Wood,0);
        Pasang(besi.Shape,"#c9c6bb",.6f,FinishKind.Iron,0);Pasang(cat.Shape,"#d8d2c4",.6f,FinishKind.Paint,0);Pasang(tanah.Shape,"#d3b793",.6f,FinishKind.Soil,0);Pasang(beton,"#d0ccc0",.6f,FinishKind.Concrete,0);Pasang(seng,"#d8d4ca",.7f,FinishKind.Zinc,0);
        CetakPasang(kawat,akar,"Kawat",tier!=Tier.Low);if(lu.Jemuran.Count>0){luSemua.Add(lu);luCahayaKotor=true;}
        // Thrown things meet the fences too.
        var badan=FsBadan();float dasar=Grade(q.Pusat);
        void Kotak(float u0,float v0,float u1,float v1,float h){var a=TpDi(q.Dari+u0,v0);var b=TpDi(q.Dari+u1,v1);if(a.DistanceTo(b)>.1f)FsKotak(badan,(a+b)/2,a.DirectionTo(b),a.DistanceTo(b),.08f,dasar-.2f,dasar+h);}
        float ht=pagar switch{0=>.55f,1=>1.1f,2=>1.8f,3=>1.9f,_=>.75f};int bagi=Math.Max(1,(int)(L/5));for(int i=0;i<bagi;i++)Kotak(L*i/bagi,TpKawat,L*(i+1)/bagi,TpKawat,2.1f);
        Kotak(0,TpPagar,L/2-pintu,TpPagar,ht);Kotak(L/2+pintu,TpPagar,L,TpPagar,ht);Kotak(0,TpPagar,0,TpKawat,Max(1,ht));Kotak(L,TpPagar,L,TpKawat,Max(1,ht));akar.AddChild(badan);
    }
    private static T Pilih2<T>(T[] a,int key)=>a[(int)(Acak(key,1007)*a.Length)%a.Length];
}
