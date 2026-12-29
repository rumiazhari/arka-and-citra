using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

// Street front: what people nail, paste, paint, hang and patch onto a house
// after the mason has left. Every piece is chosen from the parcel key, so a
// wall looks the same on every visit.
public partial class PainterlyBenchmark
{
    private sealed class LuRumah(Node3D akar){
        public readonly Node3D Akar=akar;public readonly List<Gantung> Ayun=new();public readonly List<Tempel> Tempelan=new();public readonly List<Tali> Jemuran=new();
        public MeshInstance3D? Kertas;
    }
    private readonly List<LuRumah> luSemua=new();
    private readonly Dictionary<string,int> luHitung=new();
    private void LuCatat(string s,int n=1)=>luHitung[s]=luHitung.GetValueOrDefault(s)+n;

    // Straight box in facade coordinates; no world-axis assumptions.
    private static void LuKotak(Joinery j,Func<float,float,float,Vector3> P,float x0,float x1,float y0,float y1,float z0,float z1,Color c){
        var s=j.Shape;
        s.FlatQuad(P(x1,y0,z1),P(x0,y0,z1),P(x0,y1,z1),P(x1,y1,z1),c);s.FlatQuad(P(x0,y0,z0),P(x1,y0,z0),P(x1,y1,z0),P(x0,y1,z0),c.Darkened(.2f));
        s.FlatQuad(P(x0,y0,z1),P(x0,y0,z0),P(x0,y1,z0),P(x0,y1,z1),c.Darkened(.12f));s.FlatQuad(P(x1,y0,z0),P(x1,y0,z1),P(x1,y1,z1),P(x1,y1,z0),c.Darkened(.12f));
        s.FlatQuad(P(x1,y1,z1),P(x0,y1,z1),P(x0,y1,z0),P(x1,y1,z0),c.Lightened(.06f));s.FlatQuad(P(x1,y0,z0),P(x0,y0,z0),P(x0,y0,z1),P(x1,y0,z1),c.Darkened(.3f));
    }
    private static readonly HashSet<string> LuNeon=["papan3.0","papan4.1","papan6.1","papan10.0","papan11.1"];
    private static readonly Color LuHangat=new("#ffcf86"),LuPutih=new("#e9f4ff");

    // ---- the board over a shop, replacing bare lettering ---------------------
    private void LuPapan(Persil h,Joinery besi,Cetakan c,Func<float,float,float,Vector3> F,float tengah,float dasar,float z,float muat){
        int n=0;while(cetakPeta.ContainsKey($"papan{h.Use}.{n}"))n++;if(n==0)return;
        string id=$"papan{h.Use}.{(int)(Acak(h.Key,1200)*n)%n}";
        float w=Min(muat,h.Use>=14?3.7f:3.0f),t=w*.25f;bool neon=LuNeon.Contains(id);
        Vector3 P(float x,float y,float zz)=>F(tengah-x,dasar+y,zz); // reader's right is +x
        float tebal=neon?.15f:.035f;
        LuKotak(besi,P,-w/2-.02f,w/2+.02f,-.02f,t+.02f,z-tebal,z,new Color(neon?"#a7abad":"#54493d"));
        c.Lembar(id,P(-w/2,0,z+.012f),P(w/2,0,z+.012f),P(w/2,t,z+.012f),P(-w/2,t,z+.012f),neon?Bh2.Neon:h.Key%3==0||h.Use>=14?Bh2.Enamel:Bh2.Vinil,h.Use>=14?.2f:.15f+.42f*Acak(h.Key,1201),Acak(h.Key,1202),6,2);
        foreach(float s in new[]{-.42f,.42f}){besi.Beam(P(w*s,t*.9f,z-tebal),P(w*s,t*.9f+.22f,.02f),.014f,"#3b3632",4);besi.Beam(P(w*s,.05f,z-tebal),P(w*s,.02f,.02f),.014f,"#3b3632",4);}
        if(!neon && w>1.5f)foreach(float s in w>2.4f?new[]{-.27f,.27f}:new[]{0f}){ // goose-neck floods
            var a=P(w*s,t+.02f,z-.02f);var b=P(w*s,t+.24f,z+.16f);var e=P(w*s,t+.19f,z+.34f);besi.Beam(a,b,.010f,"#2b2927",4);besi.Beam(b,e,.010f,"#2b2927",4);
            c.Putar(e+Vector3.Down*.09f,new("#3d4a42"),0,.1f,9,(.085f,0),(.06f,.055f),(.02f,.085f),(0,.09f));c.Putar(e+Vector3.Down*.10f,LuHangat,.55f,.1f,8,(0,-.02f),(.032f,0),(.03f,.03f));
        }
        LuCatat("papan toko");
    }

    // ---- one house front and its open sides ----------------------------------
    private void LuRumahkan(Persil h,Node3D root,LuRumah lu,Func<Vector3,Vector3> lean,float baseY,float rise,float top){
        int seed=h.Key;float w=h.Width,road=h.RoadWidth,ew=h.EntryWidth;var u=h.V[0].DirectionTo(h.V[1]);var n=h.Out;float yaw=Atan2(n.X,n.Y);
        var besi=new Joinery();var papan=new Joinery();var seng=new Joinery();var ubin=new Joinery();var cetak=new Cetakan{Lean=lean};
        foreach(var j in new[]{besi,papan,seng,ubin})j.Shape.Lean=lean;
        Vector3 P(float x,float y,float z){var q=h.Door-u*x+n*z;return new(q.X,baseY+y,q.Y);} // x to the reader's right
        bool rumah=h.Use==0,toko=h.Use is >0 and <14;
        // what the wall already carries, so paper never covers a window
        var isi=new List<Rect2>{new(-ew/2-.09f,0,ew+.18f,2.36f)};
        bool jendela=w>=3.15f;float span=Min(1.41f,w*.306f);var saji=KAV2ServingOpening(h);
        if(jendela)foreach(int s in new[]{-1,1})isi.Add(new(w*.30f*s-span*.5f-.06f,.80f,span+.12f,1.42f));
        if(w>=2.55f)isi.Add(new(-1.03f,1.55f,.34f,.5f));

        // -- plates
        if(h.Families>0 && w>1.8f && h.RT>0){
            float x=w>=2.55f?.958f:ew/2+.20f,pw=.31f,ph=.19f,y=1.66f;if(x+pw/2>w/2)x=w/2-pw/2-.02f;
            LuKotak(besi,P,x-pw/2-.005f,x+pw/2+.005f,y-.005f,y+ph+.005f,.018f,.034f,new("#3a4a42"));
            cetak.Lembar("platRT",P(x-pw/2,y,.037f),P(x+pw/2,y,.037f),P(x+pw/2,y+ph,.037f),P(x-pw/2,y+ph,.037f),Bh2.Enamel,.25f+.4f*Acak(seed,1210),Acak(seed,1211));
            LuAngka($"{h.RT:00}",x-pw*.22f,y+ph*.10f,.044f,.083f);LuAngka($"{h.RW:00}",x+pw*.22f,y+ph*.10f,.044f,.083f);isi.Add(new(x-pw/2-.03f,y-.03f,pw+.06f,ph+.06f));LuCatat("plat RT/RW");
        }
        void LuAngka(string t,float x,float y,float a,float b,float z=.041f){for(int i=0;i<t.Length;i++){float l=x+(i-t.Length*.5f)*a;cetak.Lembar("angka"+t[i],P(l,y,z),P(l+a,y,z),P(l+a,y+b,z),P(l,y+b,z),Bh2.Enamel,.05f,.3f);}}
        if(w>1.7f && Acak(seed,1212)<.7f){
            float x=0,y=2.385f;string no=((seed*7)%148+1).ToString();cetak.Lembar("platNo",P(x-.10f,y,.03f),P(x+.10f,y,.03f),P(x+.10f,y+.133f,.03f),P(x-.10f,y+.133f,.03f),Bh2.Enamel,.3f,Acak(seed,1213));
            LuAngka(no,x,y+.012f,.050f,.070f,.033f);isi.Add(new(x-.12f,y-.02f,.24f,.17f));LuCatat("nomor rumah");
        }

        // -- iron: box grilles, woven wire, concertina gates, barbed wire
        if(rumah && jendela)foreach(int s in new[]{-1,1}){
            if(saji.Active&&-s==saji.Side||road<1.5f&&s>0)continue;float a=w*.30f*s,x0=a-span*.5f-.02f,x1=a+span*.5f+.02f,z=.17f;float pilih=Acak(seed,1220+s);bool luas=LuMilik(h.V[0],h.V[1]);
            if(luas&&pilih<.66f){ string cat=Pilih(["#2e2c2a","#e0d8c2","#365a4a","#7a3a26","#4a5a72"],seed,1222);
                foreach(float y in new[]{.92f,1.30f,1.72f,2.12f}){besi.Beam(P(x0,y,z),P(x1,y,z),.011f,cat,4);besi.Beam(P(x0,y,.01f),P(x0,y,z),.011f,cat,4);besi.Beam(P(x1,y,.01f),P(x1,y,z),.011f,cat,4);}
                int bar=(int)(span/.115f);for(int i=0;i<=bar;i++){float x=Mathf.Lerp(x0,x1,i/(float)bar);besi.Beam(P(x,.92f,z),P(x,2.12f,z),.0085f,cat,4);besi.Beam(P(x,.92f,.02f),P(x,.92f,z),.0085f,cat,4);}
                if(seed%3==0)for(int i=0;i<bar;i+=2){float x=Mathf.Lerp(x0,x1,(i+.5f)/bar);for(int m=0;m<8;m++){float t0=m*Tau/8,t1=(m+1)*Tau/8,r=.045f;besi.Beam(P(x+r*Cos(t0),1.51f+r*2*Sin(t0),z),P(x+r*Cos(t1),1.51f+r*2*Sin(t1),z),.006f,cat,3);}}
                LuCatat("teralis kotak");
            }else if(!luas&&pilih<.36f){
                foreach(var (p,q) in new[]{(P(x0,.9f,.10f),P(x1,.9f,.10f)),(P(x0,2.13f,.10f),P(x1,2.13f,.10f)),(P(x0,.9f,.10f),P(x0,2.13f,.10f)),(P(x1,.9f,.10f),P(x1,2.13f,.10f))})papan.Beam(p,q,.017f,"#7a5f42",4);
                cetak.Lembar("",P(x0,.9f,.103f),P(x1,.9f,.103f),P(x1,2.13f,.103f),P(x0,2.13f,.103f),Bh2.Kawat,Acak(seed,1224),Acak(seed,1225),1,1,null,null,new(x1-x0,1.23f));LuCatat("kawat jendela");
            }else if(luas&&pilih>.80f){ // the shutter went long ago; a sheet of tin hangs in its place
                var g=LuAyun(lu,root,lean(P(a,2.17f,.10f)),yaw,0,.78f,"lembar lepas",Bunyi.Logam);g.Jari=.62f;g.Batas=new(0,.7f);g.Angin=1.5f;g.Tengah=new(0,-.64f,0);g.Redam=1.1f;LuLembaran(g.Poros,span+.08f,1.27f,seed*3+s);LuCatat("lembar lepas");
            }
        }
        if(toko && w>ew+.55f){ // folding gate, pushed open against both jambs
            string cat=Pilih(["#8c8f8d","#5a7a86","#7c8a5a","#a0552e"],seed,1226);
            foreach(int s in new[]{-1,1}){float x0=ew/2+.03f;for(int i=0;i<6;i++){float x=s*(x0+i*.040f);besi.Beam(P(x,.05f,.075f),P(x,2.22f,.075f),.0095f,cat,4);}
                for(int j=0;j<6;j++)for(int d=0;d<2;d++){float y=.18f+j*.36f;besi.Beam(P(s*x0,y+(d==0?0:.30f),.082f),P(s*(x0+.20f),y+(d==0?.30f:0),.082f),.0065f,cat,3);}
                isi.Add(new(s>0?x0-.02f:-x0-.23f,0,.25f,2.26f));}
            besi.Beam(P(-ew/2-.25f,2.25f,.075f),P(ew/2+.25f,2.25f,.075f),.022f,cat,4);LuCatat("pintu harmonika");
        }
        if(h.Tingkat>1 && h.Selasar==0 && Acak(seed,1228)<.13f){ // barbed coil on the string course
            int loops=(int)(w/.13f);Vector3 K(float i){float a=i*Tau/6;return P(-w/2+w*i/(loops*6f),rise-.02f+.085f*Sin(a),.13f+.085f*Cos(a));}
            for(int i=0;i<loops*6;i++)besi.Beam(K(i),K(i+1),.0045f,"#76706a",3);
            for(int i=2;i<loops*6;i+=5){var k0=K(i);besi.Beam(k0+new Vector3(-.018f,.018f,0),k0+new Vector3(.018f,-.018f,0),.0035f,"#8a847c",3);}
            for(float x=-w/2+.1f;x<w/2;x+=.9f)besi.Beam(P(x,rise-.12f,.01f),P(x,rise+.12f,.16f),.010f,"#4b443d",4);LuCatat("kawat duri");
        }

        // -- lamps: whatever socket and shade came to hand
        float tudung=rumah?Min(.48f,road*.26f):Min(1.07f,road*.26f);
        if(Acak(seed,1230)<(rumah?.62f:.92f)){
            int lampu=toko&&w>3f?2:1;
            for(int i=0;i<lampu;i++){
                float x=lampu==2?(i*2-1)*Min(w*.27f,.95f):(Acak(seed,1231)<.5f?-1:1)*Min(w*.5f-.2f,ew*.5f+.12f);
                float z=Mathf.Clamp(tudung*.62f,.15f,.55f),y=2.44f-.06f*Acak(seed,1232+i);
                besi.Beam(P(x,y+.10f,.01f),P(x,y,z),.009f,"#3c3530",4);LuLampu(lu,root,lean(P(x,y,z)),yaw,seed*13+i,.12f+.14f*Acak(seed,1234+i));
                for(int k=0;k<4;k++)besi.Beam(P(x+(k%2)*.02f,y+.10f+k*.16f,.02f),P(x+((k+1)%2)*.02f,y+.10f+(k+1)*.16f,.02f),.005f,"#1c1b1a",3);
            }
        }

        // -- blade sign across the lane, swinging on its arm
        string bilah="bilah"+h.Use;
        if(cetakPeta.ContainsKey(bilah) && road>1.55f && h.Selasar==0 && h.Tingkat>1 && Acak(seed,1240)<.72f){
            float x=(seed%2==0?1:-1)*(w/2-.16f),y=3.98f,jauh=Min(.62f,road*.22f);besi.Beam(P(x,y,.0f),P(x,y,jauh),.014f,"#33302d",5);besi.Beam(P(x,y+.30f,.0f),P(x,y,jauh*.8f),.009f,"#33302d",4);
            float bw=jauh-.10f,bh=bw*2;var g=LuAyun(lu,root,lean(P(x,y,.05f+bw/2)),yaw,1,bh*.55f,"papan gantung",Bunyi.Logam);g.Jari=bh*.5f;g.Batas=new(-.9f,.9f);g.Angin=.9f;
            var b=new Cetakan();foreach(int s in new[]{-1,1})b.Lembar(bilah,new(s*.012f,-.09f-bh,s*bw/2),new(s*.012f,-.09f-bh,-s*bw/2),new(s*.012f,-.09f,-s*bw/2),new(s*.012f,-.09f,s*bw/2),Bh2.Enamel,.25f+.5f*Acak(seed,1241),Acak(seed,1242),1,1);
            var rantai=new Joinery();foreach(int s in new[]{-1,1})rantai.Beam(new(0,0,s*bw*.38f),new(0,-.09f,s*bw*.38f),.006f,"#5a5550",3);rantai.Plank(0,-.09f-bh/2,0,.018f,bh+.02f,bw+.02f,"#4a453f");
            CetakPasang(b,g.Poros,"Muka");Place(rantai,"#6d675f",g.Poros,.4f,FinishKind.Iron);g.Tengah=new(0,-.09f-bh/2,0);LuCatat("papan gantung");
        }
        // -- menu board and price star
        if(h.Use is 1 or 3 or 8 or 12 or 13 && w>2.6f){
            float s=seed%2==0?1:-1,x=s*Min(w/2-.24f,ew/2+.48f);
            var g=LuAyun(lu,root,lean(P(x,1.96f,.09f)),yaw,0,.30f,"papan menu",Bunyi.Kayu);g.Jari=.26f;g.Batas=new(0,.8f);g.Angin=.35f;g.Tengah=new(0,-.30f,0);
            var b=new Cetakan();b.Lembar("menu",new(-.17f,-.50f,.012f),new(.17f,-.50f,.012f),new(.17f,-.075f,.012f),new(-.17f,-.075f,.012f),Bh2.Enamel,.15f,Acak(seed,1244));
            var tl=new Joinery();tl.Plank(0,-.2875f,0,.36f,.445f,.018f,"#7a5230");tl.Beam(new(-.12f,-.07f,0),new(0,0,0),.004f,"#d8cfb8",3);tl.Beam(new(.12f,-.07f,0),new(0,0,0),.004f,"#d8cfb8",3);
            CetakPasang(b,g.Poros,"Muka");Place(tl,"#8a6a45",g.Poros,.4f,FinishKind.Wood);isi.Add(new(x-.2f,1.4f,.4f,.6f));LuCatat("papan menu");
        }

        // -- paper and paint on the front wall
        LuTempelkan(lu,cetak,lean,(x,y,z)=>P(x,y,z),new Rect2(-w/2+.08f,.42f,w-.16f,1.68f),isi,seed*3+1,rumah?(int)(1.8f+5.5f*Acak(seed,1250)):3+(int)(5*Acak(seed,1250)));

        // -- clothes on wire hangers, hooked wherever there is a nail
        if(rumah&&LuMilik(h.V[0],h.V[1]))for(int i=0;i<2;i++)if(Acak(seed,1252+i)<.62f)LuHanger(lu,besi,P,new Rect2(-w/2+.08f,.42f,w-.16f,1.68f),isi,seed*5+i,lean);
        // -- found flooring at the threshold: planks, a road plate, broken tile
        if(h.Teras==false && road>1.2f && h.Use<15)LuPijakan(h,seed,papan,besi,ubin,cetak,Min(.62f,road*.26f));

        // -- sheets thrown across a narrow lane, bunting, string lights
        bool cucian=rumah && road is >1.1f and <4.4f && Acak(seed,94)<.42f && h.Tingkat>1 && h.Selasar==0;
        bool terbuka=h.Selasar==0 && TkDekat(h.Door+n*road*.5f,1.1f)==0;
        if(terbuka && !cucian && road is >1.25f and <3.4f && w>1.9f && Acak(seed,1260)<.24f)LuKanopi(P,seed,w,road,seng,papan,cetak);
        else if(terbuka && road is >1.4f and <7f && Acak(seed,1261)<.30f)LuUmbul(P,seed,w,road,besi,cetak);

        // -- open side walls
        var teluk=KAV2SideBaysFor(h);
        for(int i=1;i<h.V.Length;i++){
            var a=h.V[i];var b=h.V[(i+1)%h.V.Length];float L=a.DistanceTo(b);if(L<1.2f||teluk[i].Active)continue;
            var ax=a.DirectionTo(b);var o=ax.Orthogonal();var mid=(a+b)*.5f;
            if(KAV2WallMate(h,mid+o*.35f)!=null||TkIsiDi(mid+o*.35f)!=null||KAV2WallMate(h,mid+o*.8f)!=null)continue;
            Vector3 S(float x,float y,float z){var q=mid-ax*x+o*z;return new(q.X,baseY+y,q.Y);}
            var penuh=new List<Rect2>();if(L>2.3f)penuh.Add(new(-.56f,1.10f,1.12f,.86f));int s2=seed*29+i;float hadap=Atan2(o.X,o.Y);bool milik=LuMilik(a,b);
            // tin or ply over the damp patch, some of it hanging by one row of nails
            if(milik && L>1.9f){
                float pw=.62f+.5f*Acak(s2,2),ph=.95f+.65f*Acak(s2,3),x=(Acak(s2,4)<.5f?-1:1)*(L/2-pw/2-.12f);if(L<=2.3f||Abs(x)-pw/2>.6f||ph<1.0f){
                    float y=.12f;bool lepas=Acak(s2,5)<.6f;penuh.Add(new(x-pw/2-.03f,y,pw+.06f,ph+.06f));
                    if(lepas){
                        var g=LuAyun(lu,root,lean(S(x,y+ph,.035f)),hadap,0,ph*.62f,"lembar lepas",Bunyi.Logam);g.Jari=Max(pw,ph)*.55f;g.Batas=new(0,.62f);g.Angin=1.5f;g.Tengah=new(0,-ph/2,0);g.Redam=1.1f;
                        LuLembaran(g.Poros,pw,ph,s2);LuCatat("lembar lepas");
                    }else{var g=Group("Tambal",lean(S(x,y+ph,.03f)),root);g.Rotation=new(0,hadap,0);LuLembaran(g,pw,ph,s2);LuCatat("lembar terpaku");}
                }
            }
            if(Acak(s2,6)<.42f){float x=L*.5f-.22f,y=2.38f;if(Acak(s2,7)<.5f)x=-x;besi.Beam(S(x,y+.16f,.01f),S(x,y,.34f),.010f,"#3c3530",4);LuLampu(lu,root,lean(S(x,y,.34f)),hadap,s2,.10f);}
            if(milik)for(int k=0;k<2;k++)if(Acak(s2,9+k)<.6f)LuHanger(lu,besi,S,new Rect2(-L/2+.08f,.40f,L-.16f,1.75f),penuh,s2*3+k,lean);
            LuTempelkan(lu,cetak,lean,S,new Rect2(-L/2+.08f,.40f,L-.16f,1.75f),penuh,s2,2+(int)(L*2.1f*Acak(s2,8)));
        }
        // -- advertising on the roof, visible down the whole street
        LuReklame(h,P,besi,cetak,top-baseY);
        Place(besi,"#6a635b",root,.45f,FinishKind.Iron);Place(papan,"#8b6a47",root,.55f,FinishKind.Wood);Place(seng,"#8d8b84",root,.62f,FinishKind.Zinc);Place(ubin,"#d9cbb2",root,.39f,FinishKind.Ceramic);
        CetakPasang(cetak,root,"Cetak");
    }

    // A wall is either nailed full of pots or hung with sheets and clothes. Both
    // builders ask here, so neither has to wait for the other.
    private static bool LuMilik(Vector2 a,Vector2 b){var m=a+b;return Acak((int)Round(m.X*20)*31+(int)Round(m.Y*20)*17,1290)<.45f;}
    // Corrugated tin, ply or a cut banner, hung from its top edge at the origin.
    private void LuLembaran(Node3D poros,float w,float t,int seed){
        float r=Acak(seed,20);
        if(r<.55f){
            var j=new Joinery();var dye=new Color(Pilih(KuSeng,seed,21));int n=(int)(w/.076f)*2;
            for(int i=0;i<n;i++){float x0=-w/2+w*i/n,x1=-w/2+w*(i+1)/n,z0=i%2==0?.004f:.020f,z1=i%2==0?.020f:.004f;float d0=.03f*Sin(x0*9+seed),d1=.03f*Sin(x1*9+seed);
                j.Shape.FlatQuad(new(x0,-t+d0,z0),new(x0,0,z0),new(x1,0,z1),new(x1,-t+d1,z1),dye.Darkened(i%2*.08f));}
            Place(j,"#9a9890",poros,.35f+.5f*Acak(seed,22),FinishKind.Zinc);
        }else if(r<.78f){
            var j=new Joinery();j.Plank(0,-t/2,.012f,w,t,.012f,Pilih(KuPapan,seed,21));Place(j,"#a5835a",poros,.7f,FinishKind.Wood);
            var c=new Cetakan();if(Acak(seed,23)<.6f){string id=Acak(seed,24)<.5f?"cat0":"goni";float a=w*.86f,b=id=="goni"?a:a*.318f;c.Lembar(id,new(-a/2,-t*.5f-b/2,.021f),new(a/2,-t*.5f-b/2,.021f),new(a/2,-t*.5f+b/2,.021f),new(-a/2,-t*.5f+b/2,.021f),id=="goni"?Bh2.Kain:Bh2.CatDinding,.45f,Acak(seed,25));CetakPasang(c,poros,"Cat",false);}
        }else{
            var c=new Cetakan();var id=CetakPilih("spanduk",seed,26);var uv=cetakPeta[id].Uv;float porsi=Min(1,w/t/ (cetakPeta[id].W/cetakPeta[id].H));float geser=(1-porsi)*Acak(seed,27);
            c.Lembar(new Rect2(uv.Position+new Vector2(uv.Size.X*geser,0),new(uv.Size.X*porsi,uv.Size.Y)),new(-w/2,-t,.012f),new(w/2,-t,.012f),new(w/2,0,.012f),new(-w/2,0,.012f),Bh2.Vinil,.75f,Acak(seed,28),5,5,(x,y)=>.018f*Sin(x*7+seed)*(1-y),(x,y)=>(1-y)*.25f);CetakPasang(c,poros,"Terpal");
        }
        var paku=new Joinery();for(int i=0;i<4;i++)paku.Plank(-w*.42f+w*.28f*i,-.02f,.026f,.022f,.022f,.006f,"#3a322b");Place(paku,"#5a5148",poros,.4f,FinishKind.Iron);
    }

    // ---- paper on walls ------------------------------------------------------
    // Bill posters work in clusters: a fresh sheet goes beside or over an old one.
    private void LuTempelkan(LuRumah lu,Cetakan cat,Func<Vector3,Vector3> lean,Func<float,float,float,Vector3> P,Rect2 bidang,List<Rect2> penuh,int seed,int jumlah){
        if(bidang.Size.X<.35f)return;
        if(bidang.Size.X>1.3f && Acak(seed,40)<.52f){ // stencil or marker straight on the plaster
            string id=CetakPilih("cat",seed,41);var c=cetakPeta[id];float cw=Min(bidang.Size.X*.7f,id=="cat4"?.55f:1.05f),ch=cw*c.H/c.W;
            for(int k=0;k<26;k++){float x=bidang.Position.X+cw/2+(bidang.Size.X-cw)*Acak(seed,1500+k),y=bidang.Position.Y-.14f+(bidang.Size.Y+.14f-ch)*Acak(seed,1540+k);var r=new Rect2(x-cw/2,y,cw,ch);
                if(penuh.Any(q=>q.Intersects(r)))continue;cat.Lembar(id,P(x-cw/2,y,.012f),P(x+cw/2,y,.012f),P(x+cw/2,y+ch,.012f),P(x-cw/2,y+ch,.012f),Bh2.CatDinding,.25f+.4f*Acak(seed,62),Acak(seed,63));penuh.Add(r);LuCatat("cat dinding");break;}
        }
        Vector2? akhir=null;int lapis=0;var baru=new List<Rect2>();
        for(int k=0;k<jumlah*12 && lapis<jumlah;k++){
            bool kecil=Acak(seed,70+k)<.42f;string id=CetakPilih(kecil?"nota":"poster",seed,110+k);var c=cetakPeta[id];
            float pw=kecil?.26f+.08f*Acak(seed,150+k):.31f+.12f*Acak(seed,150+k),ph=pw*c.H/c.W;
            var pusat=akhir is {} l && Acak(seed,190+k)<.72f?l+new Vector2((Acak(seed,230+k)-.5f)*pw*2.3f,(Acak(seed,270+k)-.5f)*.34f):
                new Vector2(bidang.Position.X+bidang.Size.X*Acak(seed,310+k),Mathf.Lerp(k%3==2?.50f:1.0f,k%3==2?1.0f:1.78f,Acak(seed,350+k)));
            var r=new Rect2(pusat-new Vector2(pw,ph)*.5f,new(pw,ph));
            if(!bidang.Encloses(r)||penuh.Any(q=>q.Intersects(r)))continue;
            if(baru.Any(q=>q.Intersects(r)&&q.Intersection(r).Area>r.Area*.45f))continue; // overlap, never bury
            baru.Add(r);akhir=pusat;float a=(Acak(seed,390+k)-.5f)*.15f,z=.014f+.0022f*lapis;
            Vector3 T(float x,float y){var d=new Vector2(x*pw*.5f,y*ph*.5f).Rotated(a);return lean(P(pusat.X+d.X,pusat.Y+d.Y,z));}
            float usia=Acak(seed,430+k);usia=usia<.35f?.10f+usia*.3f:.12f+usia*.62f;
            var t=new Tempel{Id=seed*97+k,Cetak=id,A=T(-1,-1),B=T(1,-1),C=T(1,1),D=T(-1,1),Usia=usia,Jari=Max(pw,ph)*.5f,Nama=kecil?"pengumuman":"poster",Rumah=lu};
            t.Pusat=(t.A+t.C)*.5f;lu.Tempelan.Add(t);lapis++;LuCatat(kecil?"kertas pengumuman":"poster");
        }
    }

    private void LuHanger(LuRumah lu,Joinery besi,Func<float,float,float,Vector3> P,Rect2 bidang,List<Rect2> penuh,int seed,Func<Vector3,Vector3> lean){
        var p=LuPakaian[(int)(Acak(seed,1)*10)];var c=cetakPeta["kain."+p.Id];float t=p.L*c.H/c.W,y=1.93f+.1f*Acak(seed,2);if(bidang.Size.X<p.L+.05f)return;
        for(int k=0;k<10;k++){
            float x=bidang.Position.X+p.L/2+(bidang.Size.X-p.L)*Acak(seed,3+k);var r=new Rect2(x-p.L*.42f,y-t,p.L*.84f,t+.12f);if(penuh.Any(q=>q.Intersects(r)))continue;penuh.Add(r);
            var a=P(x-p.L/2,y,.055f);var b=P(x+p.L/2,y,.055f);var tali=new Tali(lean(a),lean(b),lu);var kain=new Cucian{P=p,Id=seed*16+977,A=lean(a),B=lean(b),L=p.L,T=t,Seed=Acak(seed,20),Tembok=lean(P(x,y-t/2,.016f)),TembokN=(P(x,y,1)-P(x,y,0)).Normalized()};
            kain.Pegang=[true,true];kain.Jatuh=luJemur.GetValueOrDefault(kain.Id);if(kain.Jatuh==1)kain.Pegang[^1]=false;if(kain.Jatuh==2)Array.Fill(kain.Pegang,false);LkAwal(kain);tali.Isi.Add(kain);lu.Jemuran.Add(tali);
            var puncak=P(x,y+.03f,.048f);besi.Beam(P(x-p.L*.19f,y-.022f,.048f),puncak,.0035f,"#c9c4b4",3);besi.Beam(P(x+p.L*.19f,y-.022f,.048f),puncak,.0035f,"#c9c4b4",3);besi.Beam(puncak,P(x,y+.075f,.01f),.0035f,"#c9c4b4",3);LuCatat("baju di gantungan");return;
        }
    }

    // ---- ground --------------------------------------------------------------
    private void LuPijakan(Persil h,int seed,Joinery papan,Joinery seng,Joinery ubin,Cetakan cetak,float z){
        if(Acak(seed,1270)>.66f)return;var u=h.V[0].DirectionTo(h.V[1]);var n=h.Out;float w=Min(h.Width-.1f,.95f+.5f*Acak(seed,1271));int jenis=(int)(Acak(seed,1272)*5);
        Vector3 G(float x,float zz,float y=0){var q=h.Door-u*x+n*(.05f+zz);return new(q.X,BrgPijak(q)+y,q.Y);}
        if(KAV2WallMate(h,h.Door+n*(z+.05f))!=null)return;
        void Atas(Joinery j,float x0,float x1,float z0,float z1,float t,Color c){
            j.Shape.FlatQuad(G(x1,z0,t),G(x1,z1,t),G(x0,z1,t),G(x0,z0,t),c);j.Shape.FlatQuad(G(x1,z1),G(x0,z1),G(x0,z1,t),G(x1,z1,t),c.Darkened(.25f));
            j.Shape.FlatQuad(G(x1,z0),G(x1,z1),G(x1,z1,t),G(x1,z0,t),c.Darkened(.2f));j.Shape.FlatQuad(G(x0,z1),G(x0,z0),G(x0,z0,t),G(x0,z1,t),c.Darkened(.2f));}
        if(jenis==0){for(int i=0;i<4;i++){float a=z*i/4,g=.02f*(Acak(seed,1273+i)-.5f);Atas(papan,-w/2+g,w/2+g*2,a+.006f,a+z/4-.006f,.022f,new Color(Pilih(KuPapan,seed,1277+i)));}LuCatat("pijakan papan");}
        else if(jenis==1){Atas(seng,-w/2,w/2,0,z,.010f,new("#6f6a62"));for(int i=0;i<(int)(w/.09f);i++)for(int j=0;j<(int)(z/.09f);j++){float x=-w/2+.05f+i*.09f,q=.045f+j*.09f,d=.018f*((i+j)%2*2-1);KaUpTri(seng.Shape,G(x-.02f,q-d,.0135f),G(x+.02f,q+d,.0135f),G(x+.012f,q+d-.008f,.0135f),new("#8d887e"));}LuCatat("pijakan pelat");}
        else if(jenis==2){Atas(papan,-w/2,w/2,0,z,.013f,new Color(Pilih(KuPapan,seed,1281)).Darkened(.1f));LuCatat("pijakan triplek");}
        else if(jenis==3){ // whatever tiles were left over
            float s=.20f;int a=(int)(w/s),b=Math.Max(1,(int)(z/s));for(int i=0;i<a;i++)for(int j=0;j<b;j++){if(Acak(seed+i*7+j,1282)<.14f)continue;float x=-a*s/2+i*s,q=j*s;
                Atas(ubin,x+.004f,x+s-.004f,q+.004f,q+s-.004f,.012f,new Color(Pilih(["#d9d2bf","#4f7f88","#b5573a","#d8c07a","#7a8f6a","#e6dfd0"],seed+i+j*3,1283)));}LuCatat("pijakan ubin sisa");}
        else{var id=CetakPilih("spanduk",seed,1284);var uv=cetakPeta[id].Uv;uv.Size=new(uv.Size.X*.55f,uv.Size.Y);
            cetak.Lembar(uv,G(-w/2,z,.009f),G(w/2,z,.009f),G(w/2,0,.009f),G(-w/2,0,.009f),Bh2.Vinil,.9f,Acak(seed,1285),6,3,(x,y)=>.004f*Sin(x*17)*Sin(y*9));LuCatat("alas spanduk bekas");}
    }

    // ---- over the lane -------------------------------------------------------
    private void LuKanopi(Func<float,float,float,Vector3> P,int seed,float w,float road,Joinery seng,Joinery papan,Cetakan cetak){
        float cw=Min(w*.92f,1.7f+1.0f*Acak(seed,1300)),y0=3.02f+.16f*Acak(seed,1301),y1=y0-.10f-.12f*Acak(seed,1302),far=road+.02f;int jenis=(int)(Acak(seed,1303)*3);
        foreach(float s in new[]{-.5f,0,.5f})papan.Beam(P(cw*s,y0-.05f,.01f),P(cw*s,y1-.05f,far),.024f,"#9a7c49",5);
        foreach(float t in new[]{.12f,.88f})papan.Beam(P(-cw*.56f,Mathf.Lerp(y0,y1,t)-.02f,far*t),P(cw*.56f,Mathf.Lerp(y0,y1,t)-.02f,far*t),.018f,"#8d6f40",5);
        if(jenis==0){int n=(int)(cw/.076f)*2;var dye=new Color(Pilih(KuSeng,seed,1304));for(int i=0;i<n;i++){float a=-cw/2+cw*i/n,b=-cw/2+cw*(i+1)/n,za=i%2==0?0:.018f,zb=i%2==0?.018f:0;
                Vector3 A=P(a,y0+za,.02f),B=P(b,y0+zb,.02f),C=P(b,y1+zb,far),D=P(a,y1+za,far);if(i%22 is 9 or 10)continue;seng.Shape.FlatQuad(A,B,C,D,dye.Darkened(i%2*.07f));seng.Shape.FlatQuad(D,C,B,A,dye.Darkened(.45f));}LuCatat("atap seng gang");}
        else{
            string id=jenis==1?CetakPilih("spanduk",seed,1305):"goni";bool lebar=jenis==1;float sag=.10f+.07f*Acak(seed,1306);
            var a=P(-cw/2,y0,.02f);var b=P(cw/2,y0,.02f);var c=P(cw/2,y1,far);var d=P(-cw/2,y1,far);
            if(lebar)cetak.Lembar(id,a,b,c,d,Bh2.Vinil,.55f,Acak(seed,1307),8,6,(x,y)=>sag*Sin(PI*y)*(1+.25f*Sin(x*11)),(x,y)=>.35f*Sin(PI*y));
            else{var dye=new Color(Pilih(KuTerpal,seed,1308));const int n=8,m=5;Vector3 T(int i,int j){float x=i/(float)n,y=j/(float)m;return a.Lerp(b,x).Lerp(d.Lerp(c,x),y)+Vector3.Down*sag*Sin(PI*y)*(1+.3f*Sin(x*13+seed));}
                for(int i=0;i<n;i++)for(int j=0;j<m;j++){float g0=.25f*Sin(PI*j/m),g1=.25f*Sin(PI*(j+1)/m);cetak.Segi(T(i,j),T(i+1,j),T(i+1,j+1),dye.Darkened(.06f*((i+j)%2)),0,0,g0,g0,g1);cetak.Segi(T(i,j),T(i+1,j+1),T(i,j+1),dye.Darkened(.06f*((i+j)%2)),0,0,g0,g1,g1);}}
            LuCatat(lebar?"atap spanduk bekas":"atap terpal gang");
        }
    }
    private void LuUmbul(Func<float,float,float,Vector3> P,int seed,float w,float road,Joinery besi,Cetakan cetak){
        float x0=w*(Acak(seed,1310)-.5f)*.7f,x1=x0+1.2f*(Acak(seed,1311)-.5f),y=3.15f+.35f*Acak(seed,1312);bool lampu=Acak(seed,1313)<.38f;float sag=.16f+.05f*road;
        Vector3 At(float t)=>P(Mathf.Lerp(x0,x1,t),y-sag*4*t*(1-t),.02f+(road+.02f)*t);int n=Math.Max(4,(int)(road/(lampu?.42f:.20f)));
        for(int i=0;i<n;i++)besi.Beam(At(i/(float)n),At((i+1f)/n),lampu?.007f:.004f,lampu?"#1c1b1a":"#d8d2c2",3);
        for(int i=0;i<n;i++){
            if(lampu){var p=At((i+.5f)/n);var c=new Color(Pilih(["#ffd070","#ff6a4a","#6fd08a","#6aa8ff","#ffd070"],seed+i,1314));cetak.Putar(p+Vector3.Down*.045f,new("#22201e"),0,.2f,6,(.013f,0),(.013f,.045f));cetak.Putar(p+Vector3.Down*.10f,c,.42f,i==2?.95f:.2f,8,(0,0),(.022f,.008f),(.028f,.028f),(.013f,.056f));}
            else{var a=At((i+.12f)/n);var b=At((i+.88f)/n);string[] warna=seed%3!=0?["#d3221c","#f2efe6"]:["#e0382c","#f0bd22","#2f8f54","#2f74c0","#e76fa0"];cetak.Segi(a,(a+b)*.5f+Vector3.Down*.21f,b,new(warna[i%warna.Length]),0,.2f,0,.9f,0);}
        }
        LuCatat(lampu?"lampu hias gang":"umbul-umbul");
    }

    // ---- billboards ----------------------------------------------------------
    private bool LuPunyaReklame(Persil h)=>h.Use<14 && h.Width>3.6f && Acak(h.Key,1320)<.20f;
    private void LuReklame(Persil h,Func<float,float,float,Vector3> P,Joinery besi,Cetakan cetak,float tinggi){
        if(!LuPunyaReklame(h)||h.Teras)return;if(h.RoadWidth==0)h.RoadWidth=KAV2RoadWidthAt(h.Door+h.Out*.35f);if(h.RoadWidth<3.6f)return;
        float w=Min(h.Width*.94f,4.4f),t=w*480/1024f,y=tinggi+.95f,z=-.35f;string id=CetakPilih("reklame",h.Key,1321);
        cetak.Lembar(id,P(-w/2,y,z),P(w/2,y,z),P(w/2,y+t,z),P(-w/2,y+t,z),Bh2.Vinil,.15f+.45f*Acak(h.Key,1322),Acak(h.Key,1323),8,4,(x,yy)=>.02f*Sin(PI*x)*Sin(PI*yy));
        foreach(float s in new[]{-.5f,-.17f,.17f,.5f}){besi.Beam(P(w*s,tinggi-.2f,z-.07f),P(w*s,y+t+.05f,z-.07f),.028f,"#6b5a4b",4);besi.Beam(P(w*s,tinggi-.1f,z-1.0f),P(w*s,y+t*.7f,z-.08f),.022f,"#6b5a4b",4);}
        foreach(float f in new[]{0,.5f,1f})besi.Beam(P(-w/2-.05f,y+t*f,z-.05f),P(w/2+.05f,y+t*f,z-.05f),.024f,"#6b5a4b",4);
        foreach(float s in new[]{-.3f,.3f}){besi.Beam(P(w*s,y,z),P(w*s,y-.12f,z+.55f),.013f,"#3a3632",4);cetak.Putar(P(w*s,y-.12f,z+.55f),LuPutih,.5f,.1f,6,(0,0),(.05f,.02f),(.05f,.05f),(0,.06f));}
        LuCatat("reklame atap");
    }
    // Streets in KotaStreets: every service pole is a notice board.
    private void LuTiang(Vector3 kaki,Vector3 arah,int seed,Node3D root){
        var c=new Cetakan();var u=Vector3.Up.Cross(arah).Normalized();
        for(int i=0;i<3+(int)(3*Acak(seed,1330));i++){
            float a=(Acak(seed,1331+i)-.5f)*2.6f;var o=arah.Rotated(Vector3.Up,a);var k=o.Cross(Vector3.Up).Normalized()*-1;bool kecil=Acak(seed,1340+i)<.6f;string id=CetakPilih(kecil?"nota":"poster",seed,1350+i);var q=cetakPeta[id];
            float w=.24f,t=w*q.H/q.W,y=1.05f+.30f*i+.1f*Acak(seed,1360+i);const float r=.098f;
            // paper wraps the round pole instead of floating in front of it
            const int n=6;for(int m=0;m<n;m++){float f0=m/(float)n,f1=(m+1f)/n;Vector3 T(float f,float yy){float b=a+(f-.5f)*w/r;return kaki+arah.Rotated(Vector3.Up,b)*(r+.002f*i)+Vector3.Up*(y+yy);}
                var uv=q.Uv;uv=new(uv.Position+new Vector2(uv.Size.X*f0,0),new(uv.Size.X/n,uv.Size.Y));c.Lembar(uv,T(f0,0),T(f1,0),T(f1,t),T(f0,t),kecil&&i==0?Bh2.Vinil:Bh2.Vinil,.55f*Acak(seed,1370+i),.3f);}
        }
        CetakPasang(c,root,"Tiang",false);LuCatat("tiang bertempel");
    }
}
