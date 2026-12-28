using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private int tkBlokDibangun;private double tkMsTerlama;
    private void TkAlirkan(){
        // While walking, one block is rebuilt per step at most, nearest first.
        // Only a hole close to the player (an arrival) is filled at once.
        (Vector2I K,TkPetak Q,float D)? next=null;
        foreach(var (k,q) in tkPetak){
            var c=new Vector2(k.X*16+8,k.Y*16+8);float d=c.DistanceTo(feet);
            if(d>104){q.Shell?.QueueFree();q.Shell=null;continue;}
            if(d>92 && q.Shell==null)continue;
            bool detail=d<(q.Detail?43:37);
            if(q.Shell!=null && q.Detail==detail)continue;
            if(q.Shell==null && d<72){q.Detail=detail;TkBangun(k,q);continue;}
            if(next==null || d<next.Value.D)next=(k,q,d);
        }
        if(next is not {} n)return;
        n.Q.Shell?.QueueFree();n.Q.Detail=n.D<37;
        long begin=System.Diagnostics.Stopwatch.GetTimestamp();TkBangun(n.K,n.Q);
        tkBlokDibangun++;tkMsTerlama=Math.Max(tkMsTerlama,System.Diagnostics.Stopwatch.GetElapsedTime(begin).TotalMilliseconds);
    }
    private void TkBangun(Vector2I key,TkPetak q){
        var root=q.Shell=Group($"Tingkat{key.X}_{key.Y}",Vector3.Zero);
        KuKit k;Joinery beton,atap;
        if(q.Detail){k=new KuKit{Detail=true,Seng=new(),Papan=new(),Tembok=new(),Kain=new(),Besi=new(),Cat=new()};beton=new();atap=new();beton.Shape.Dak=true;}
        else{var one=new Joinery();atap=new();k=new KuKit{Seng=one,Papan=one,Tembok=one,Kain=one,Besi=one,Cat=one};beton=one;}
        foreach(var s in q.Isi)TkIsian(s,k,atap);
        foreach(var d in q.Dek)TkLantai(d,k,beton);
        for(int l=1;l<=2;l++)foreach(var e in q.Tepi[l])TkPagar(l,e,k);
        foreach(var t in q.Tangga)TkAnakTangga(t,k,beton);
        foreach(var r in q.Kamar)TkKamarLompat(r,k);
        Place(atap,"#8d8b84",root,.66f,FinishKind.Zinc);
        if(!q.Detail){Place(k.Tembok,"#a09484",root,.5f,FinishKind.Concrete);return;}
        Place(k.Seng,"#8d8b84",root,.62f,FinishKind.Zinc);
        Place(k.Papan,"#8b6a47",root,.55f,FinishKind.Wood);
        Place(k.Tembok,"#8a8478",root,.55f,FinishKind.Concrete);
        Place(beton,"#8f897c",root,.62f,FinishKind.Concrete);
        Place(k.Kain,"#c8bfae",root,.40f,FinishKind.Fabric);
        Place(k.Besi,"#4b443d",root,.50f,FinishKind.Iron);
        Place(k.Cat,"#8f8a80",root,.45f,FinishKind.Paint);
    }
    // World height of whatever solid stands at a point; -inf on open ground.
    private float TkMassa(Vector2 p,TkSisipan self){
        float best=float.NegativeInfinity;
        if(KAV2WallMate(null!,p) is {} h)best=KAV2RoofWorld(h,p,false);
        if(TkIsiDi(p) is {} s && s!=self)best=Max(best,Grade(s.Box.GetCenter())+s.Tall);
        return best;
    }
    // A room squeezed between neighbours. Only faces that see daylight exist.
    private void TkIsian(TkSisipan s,KuKit k,Joinery atap){
        var v=s.V;var c=s.Box.GetCenter();float ground=Grade(c),top=ground+s.Tall;
        var fall=Vector2.FromAngle(s.Fall);float slope=.05f+.12f*Acak(s.Seed,1);
        float reach=v.Max(p=>Abs((p-c).Dot(fall)));slope=Min(slope,.34f/Max(.2f,reach));
        float Atap(Vector2 p)=>top-slope*(p-c).Dot(fall);
        var paint=new Color(s.Kind==2?Pilih(["#9a5a40","#8c4c36","#a4664a"],s.Seed,2):Pilih(Plaster,s.Seed,2)).Darkened(.10f+.2f*Acak(s.Seed,3));
        int storeys=Math.Max(1,(int)Round(s.Tall/2.95f));float rise=s.Tall/storeys;
        for(int i=0;i<v.Length;i++){
            var a=v[i];var b=v[(i+1)%v.Length];float L=a.DistanceTo(b);if(L<.05f)continue;
            var u=a.DirectionTo(b);var o=u.Orthogonal();
            float cover=TkMassa((a+b)*.5f+o*.10f,s),foot=cover>ground+.6f?cover-.25f:Min(Grade(a),Grade(b))-.1f;
            if(foot>Min(Atap(a),Atap(b))-.06f)continue;
            Vector3 P(float t,float y,float z=0){var p=a+u*t+o*z;return new(p.X,y,p.Y);}
            bool buried=foot>ground;
            if(s.Kind<2 && L>.5f && !buried)for(int f=0;f<storeys;f++)
                KumuhDinding(k,a,b,f==0?foot:ground+rise*f,f==storeys-1?Min(Atap(a),Atap(b)):ground+rise*(f+1),s.Seed+i*17+f*5);
            else k.Tembok.Shape.FlatQuad(P(0,foot),P(L,foot),P(L,Atap(b)),P(0,Atap(a)),paint);
            if(!k.Detail || L<1.15f || buried)continue;
            if(s.Kind>=2)for(int f=0;f<storeys;f++){
                float y=ground+rise*f,x=L*(.34f+.32f*Acak(s.Seed,i*7+f)),w=Min(.42f,L*.3f);
                bool pintu=f==0 && L>1.5f && Acak(s.Seed,i+20)<.6f;
                float y0=y+(pintu?.03f:1.02f),y1=y+(pintu?2.02f:1.95f);if(y1>Min(Atap(a),Atap(b))-.1f)continue;
                k.Cat.Shape.FlatQuad(P(x-w,y0,.02f),P(x+w,y0,.02f),P(x+w,y1,.02f),P(x-w,y1,.02f),new(pintu?Pilih(Awnings,s.Seed,i+4):"#1b1f1e"));
                foreach(float e in new[]{x-w,x+w})k.Papan.Beam(P(e,y0,.03f),P(e,y1,.03f),.03f,"#6f5238",4);
                k.Papan.Beam(P(x-w,y1,.03f),P(x+w,y1,.03f),.03f,"#6f5238",4);
                if(pintu)continue;
                for(int j=1;j<5;j++){float t=Mathf.Lerp(x-w,x+w,j/5f);k.Besi.Beam(P(t,y0,.04f),P(t,y1,.04f),.010f,"#3f3a33",3);}
                k.Kain.Shape.FlatQuad(P(x-w,y0+.05f,.024f),P(x-w*.1f,y0+.05f,.024f),P(x-w*.1f,y1,.024f),P(x-w,y1,.024f),new(Pilih(KuBaju,s.Seed,i+f+30)));
            }
            for(int f=1;f<storeys && s.Kind>=2;f++)k.Tembok.Shape.FlatQuad(P(0,ground+rise*f-.12f,.03f),P(L,ground+rise*f-.12f,.03f),P(L,ground+rise*f+.03f,.03f),P(0,ground+rise*f+.03f,.03f),new("#827b6d"));
            if(Acak(s.Seed,i+40)<.4f)k.Cat.Beam(P(L*.12f,foot+.1f,.05f),P(L*.13f,Atap(a)-.1f,.05f),.035f,"#8b8e8c",6);
        }
        var tris=Geometry2D.TriangulatePolygon(v);var sheet=new Color(Pilih(KuSeng,s.Seed,5));
        for(int j=0;j+2<tris.Length;j+=3){
            Vector3 T(Vector2 p)=>new(p.X,Atap(p),p.Y);
            KaUpTri(atap.Shape,T(v[tris[j]]),T(v[tris[j+1]]),T(v[tris[j+2]]),sheet.Darkened(.07f*(j/3%2)));
        }
        if(!k.Detail || tris.Length==0)return;
        var m=(v[tris[0]]+v[tris[1]]+v[tris[2]])/3;var q=new Vector3(m.X,Atap(m)+.05f,m.Y);
        float junk=Acak(s.Seed,6);
        if(TkDekat(m,.9f)>0)return;
        if(junk<.12f && RimDistance(v,m)>.5f)KumuhTandon(k,q,.35f,s.Seed);
        else if(junk<.45f)k.Tembok.Plank(q.X,q.Y+.03f,q.Z,.20f,.10f,.10f,"#8c4a33");
        else if(junk<.6f)Spin(k.Cat,q-Vector3.Up*.03f,"#1d1c1b",(.19f,0),(.29f,.03f),(.30f,.09f),(.19f,.13f),(.17f,.03f));
        else if(junk<.75f && RimDistance(v,m)>.35f)for(int i=0;i<3;i++)k.Papan.Beam(q+new Vector3(-.5f,.02f+.03f*i,.1f*i),q+new Vector3(.5f,.02f+.03f*i,.12f*i-.1f),.03f,Pilih(KuPapan,s.Seed,i+50),4);
    }
    private void TkLantai(TkDek d,KuKit k,Joinery beton){
        float H=tkTinggi[d.Level];int style=(int)(Acak(d.Id/3,71)*3);var v=d.V;
        bool papan=d.Kind==1 || d.Kind==0 && style==0;var batch=papan?k.Papan:beton;
        var dye=new Color(papan?Pilih(KuPapan,d.Id,72):d.Kind==2?"#8a8375":Pilih(["#8d877a","#99907f","#7d786d"],d.Id/3,72));
        Vector3 T(Vector2 p,float y)=>new(p.X,Grade(p)+H+y,p.Y);
        var tris=Geometry2D.TriangulatePolygon(v);
        for(int j=0;j+2<tris.Length;j+=3){
            Vector2 a=v[tris[j]],b=v[tris[j+1]],c=v[tris[j+2]];
            KaUpTri(batch.Shape,T(a,.07f),T(b,.07f),T(c,.07f),dye);
            // soffit, seen by everyone in the lane below
            var A=T(a,-.08f);var B=T(b,-.08f);var C=T(c,-.08f);
            if((B-A).Cross(C-A).Y<=0)(B,C)=(C,B);
            batch.Shape.FlatTri(A,B,C,dye.Darkened(.32f));
        }
        for(int i=0;i<v.Length;i++){
            var a=v[i];var b=v[(i+1)%v.Length];
            batch.Shape.FlatQuad(T(a,-.08f),T(b,-.08f),T(b,.07f),T(a,.07f),dye.Darkened(.16f));
        }
        if(!k.Detail)return;
        if(d.Kind==2){TkTeras(d,k,T);return;}
        if(v.Length!=4)return;
        // boards or formwork joints, then the beams that carry them
        int longest=Enumerable.Range(0,2).MaxBy(i=>v[i].DistanceTo(v[i+1])+v[(i+2)%4].DistanceTo(v[(i+3)%4]));
        Vector2 p0=v[longest],p1=v[longest+1],q0=v[(longest+3)%4],q1=v[(longest+2)%4];
        float len=Max(p0.DistanceTo(p1),q0.DistanceTo(q1));
        if(papan){
            int boards=Math.Clamp((int)(len/.24f),2,22);
            for(int i=0;i<boards;i++){
                float s=(i+.05f)/boards,e=(i+.95f)/boards;var tint=new Color(Pilih(KuPapan,d.Id,80+i%7));
                KaUpQuad(k.Papan.Shape,T(p0.Lerp(p1,s),.082f),T(p0.Lerp(p1,e),.082f),T(q0.Lerp(q1,e),.082f),T(q0.Lerp(q1,s),.082f),tint);
            }
        }
        foreach(float t in new[]{.12f,.88f})
            k.Papan.Beam(T(p0.Lerp(q0,t),-.13f),T(p1.Lerp(q1,t),-.13f),.05f,"#54402d",4);
        if(d.Kind==0 && Acak(d.Id/2,75)<.42f && len>1.2f){
            // Rain sheet over the walkway, hung from the wall above it.
            var tint=Pilih(KuSeng,d.Id,76);float hi=2.30f+.12f*Acak(d.Id,77);
            bool wallP=TkMassa((p0+p1)*.5f+(p0-q0).Normalized()*.3f,null!)>TkMassa((q0+q1)*.5f+(q0-p0).Normalized()*.3f,null!);
            float a=wallP?hi+.18f:hi,b=wallP?hi:hi+.18f;
            Vector3 A=T(p0,a),B=T(p1,a),C=T(q1,b),D=T(q0,b);
            KaUpQuad(k.Seng.Shape,A,B,C,D,new(tint));
            var e=new Vector3(0,-.02f,0);if((B+e-A-e).Cross(C-A).Y>0)k.Seng.Shape.FlatQuad(A+e,B+e,C+e,D+e,new Color(tint).Darkened(.4f));
            else k.Seng.Shape.FlatQuad(A+e,D+e,C+e,B+e,new Color(tint).Darkened(.4f));
            var f0=wallP?q0:p0;var f1=wallP?q1:p1;
            k.Papan.Beam(T(f0,.9f),T(f0,Min(a,b)),.028f,"#6b5138",4);k.Papan.Beam(T(f0,Min(a,b)-.03f),T(f1,Min(a,b)-.03f),.028f,"#6b5138",4);
        }
    }
    // Roof terrace: the yard this kampung does not have on the ground.
    private void TkTeras(TkDek d,KuKit k,Func<Vector2,float,Vector3> T){
        {
            var v=d.V;var c=v.Aggregate(Vector2.Zero,(s,p)=>s+p)/v.Length;
            int edge=Enumerable.Range(0,v.Length).MaxBy(i=>v[i].DistanceSquaredTo(v[(i+1)%v.Length]));
            var u=v[edge].DirectionTo(v[(edge+1)%v.Length]);var tegak=u.Orthogonal();
            for(int line=-1;line<=1;line++){
                var m=c+tegak*line*.95f;float reach=0;
                while(reach<2.3f && new[]{-1,1}.All(q=>Geometry2D.IsPointInPolygon(m+u*q*(reach+.35f),v)))reach+=.1f;
                if(reach<.8f)continue;var a=m-u*reach;var b=m+u*reach;
                KumuhJemuran(k,T(a,1.98f),T(b,1.94f),d.Id*5+line,.88f);
                foreach(var p in new[]{a,b})k.Besi.Beam(T(p,.07f),T(p,2.03f),.024f,"#6d6358",4);
            }
            foreach(var (p,radius,jenis,seed) in TkPerabot(d)){
                var b=T(p,.07f);
                if(jenis==0){ // pigeon loft
                    k.Papan.Plank(b.X,b.Y+.55f,b.Z,.07f,1.1f,.07f,"#6b5138");
                    k.Papan.Plank(b.X,b.Y+1.42f,b.Z,.66f,.66f,.52f,Pilih(KuPapan,seed,1));
                    for(int n=0;n<4;n++)k.Cat.Plank(b.X-.16f+.32f*(n%2),b.Y+1.27f+.30f*(n/2),b.Z+.255f,.17f,.19f,.03f,"#17140f");
                    k.Seng.Plank(b.X,b.Y+1.79f,b.Z,.84f,.04f,.72f,Pilih(KuSeng,seed,2));
                }else if(jenis==1){ // herbs in paint pails
                    for(int n=0;n<4;n++){
                        var g=b+new Vector3(.17f*Cos(n*1.7f),0,.17f*Sin(n*1.7f));
                        Spin(k.Cat,g,Pilih(["#c9c2ae","#3a6b94","#a5432f","#4b4c4a"],seed,n),(.09f,0),(.115f,.21f),(.10f,.21f),(.09f,.17f),(0,.17f));
                        for(int l=0;l<7;l++)k.Kain.Shape.Leaf(g+Vector3.Up*.18f,g+new Vector3(.20f*Cos(l*.9f+n),.38f+.09f*(l%3),.20f*Sin(l*.9f+n)),.045f,new(l%2==0?"#5c7d3f":"#7b954c"));
                    }
                }else if(jenis==2){ // sofa carried up when the front room flooded
                    k.Kain.Shape.Flex=null;
                    k.Kain.Plank(b.X,b.Y+.22f,b.Z,.62f,.34f,.60f,Pilih(["#7b3a36","#5a6b52","#7a6748"],seed,3));
                    k.Kain.Plank(b.X,b.Y+.58f,b.Z-.25f,.62f,.52f,.14f,Pilih(["#7b3a36","#5a6b52","#7a6748"],seed,3));
                }else if(jenis==3)KumuhTandon(k,b,.45f,seed);
                else for(int n=0;n<3;n++){ // sand sacks and blocks for the next storey
                    k.Tembok.Plank(b.X+.05f*n,b.Y+.09f+.17f*n,b.Z,.56f-.08f*n,.16f,.34f,n%2==0?"#a49a82":"#8f8874");
                }
            }
        }
    }
    // One list for drawing and for collision.
    private readonly Dictionary<int,(Vector2 P,float R,int Jenis,int Seed)[]> tkPerabot=new();
    private (Vector2 P,float R,int Jenis,int Seed)[] TkPerabot(TkDek d){
        if(tkPerabot.TryGetValue(d.Id,out var known))return known;
        var list=new List<(Vector2,float,int,int)>();var v=d.V;var c=v.Aggregate(Vector2.Zero,(s,p)=>s+p)/v.Length;
        if(d.Kind==2)for(int i=0;i<v.Length;i++){
            // In the corners and against the parapet, never on the way in.
            foreach(float t in new[]{.0f,.5f}){
                int seed=d.Id*13+i*5+(t>0?1:0);if(Acak(seed,1)>(t>0?.55f:.85f))continue;
                var a=t==0?v[i]:v[i].Lerp(v[(i+1)%v.Length],t);
                var p=a.MoveToward(c,t==0?.62f:.42f);float radius=.36f;
                bool jalan=false;
                foreach(var o in tkDek)if(o.Level==d.Level && o!=d && o.Box.Grow(.75f+radius).HasPoint(p) && TkRapat(o.V,p,.75f)){jalan=true;break;}
                if(jalan || list.Any(q=>q.Item1.DistanceTo(p)<1.35f))continue;
                list.Add((p,radius,(int)(Acak(seed,2)*5)%5,seed));
            }
        }
        return tkPerabot[d.Id]=list.ToArray();
    }
    private void TkPagar(int level,TkTepi e,KuKit k){
        float L=e.A.DistanceTo(e.B);if(L<.10f || e.Jenis==2)return;
        var u=e.A.DirectionTo(e.B);var o=u.Orthogonal();float H=tkTinggi[level]+.07f;
        int seed=(int)(Mathf.PosMod(e.A.X*13.7f+e.A.Y*7.3f,9999));
        Vector3 P(float t,float y,float z=0){var p=e.A+u*t+o*z;return new(p.X,Grade(p)+H+y,p.Y);}
        if(e.Jenis==1){
            if(!k.Detail || L<1.5f || Acak(seed,1)>.72f)return;
            // Somebody's front door is up here.
            float x=L*(.3f+.4f*Acak(seed,2)),w=.40f;string leaf=Pilih(Awnings,seed,3);
            k.Cat.Shape.FlatQuad(P(x-w,.02f,-.02f),P(x+w,.02f,-.02f),P(x+w,1.98f,-.02f),P(x-w,1.98f,-.02f),new(leaf));
            // same leaf again facing the walkway
            k.Cat.Shape.FlatQuad(P(x+w,.02f,-.03f),P(x-w,.02f,-.03f),P(x-w,1.98f,-.03f),P(x+w,1.98f,-.03f),new(leaf));
            foreach(float s in new[]{-w,w})k.Papan.Beam(P(x+s,.02f,-.04f),P(x+s,2.02f,-.04f),.035f,"#5b432f",4);
            k.Papan.Beam(P(x-w,2.02f,-.04f),P(x+w,2.02f,-.04f),.035f,"#5b432f",4);
            for(int i=0;i<3;i++)Spin(k.Cat,P(x+w+.18f+.1f*i,.0f,-.12f-.07f*(i%2)),Pilih(["#8a4c37","#3f6d86","#b0aa99"],seed,i+5),(.05f,0),(.075f,.10f),(.07f,.11f),(0,.10f));
            return;
        }
        int type=(int)(Acak((int)(e.A.X/7)*31+(int)(e.A.Y/7),8)*4);
        string tint=type==0?"#5d7a6c":type==1?"#8a6a44":type==2?"#6a4436":"#6c6f6c";var bar=type==1?k.Papan:k.Besi;
        int sides=k.Detail?5:3;
        bar.Beam(P(0,.96f),P(L,.96f),.032f,tint,sides);
        int posts=Math.Max(1,(int)Ceiling(L/(k.Detail?1.05f:2.4f)));
        for(int i=0;i<=posts;i++)bar.Beam(P(L*i/posts,-.12f),P(L*i/posts,.96f),.030f,tint,sides);
        if(!k.Detail)return;
        if(type==2 && L>.8f)KumuhDinding(k,e.A,e.B,P(0,.06f).Y,P(0,.80f).Y,seed);
        else{
            bar.Beam(P(0,.50f),P(L,.50f),.020f,tint,4);
            if(type!=1)for(float t=.16f;t<L;t+=.16f)bar.Beam(P(t,.02f),P(t,.94f),.009f,tint,3);
        }
        // brace back to the wall that carries the walkway
        for(float t=.6f;t<L-.2f;t+=2.1f){
            var back=e.A+u*t-o*.98f;
            if(TkMassa(back,null!)<Grade(back)+H-.9f)continue;
            k.Papan.Beam(P(t,-.17f,-.05f),P(t,-.80f,-.93f),.042f,"#54402d",4);
        }
        float x0=0;int n=0;
        while(x0<L-.4f && n<8){
            float w=.34f+.3f*Acak(seed,20+n);
            if(Acak(seed,30+n)<.42f && x0+w<L){
                var dye=new Color(Pilih(KuBaju,seed,40+n));float hem=.96f-.42f-.32f*Acak(seed,50+n);
                k.Kain.Shape.FlatQuad(P(x0,hem,.045f),P(x0+w,hem,.045f),P(x0+w,.985f,.03f),P(x0,.985f,.03f),dye);
                k.Kain.Shape.FlatQuad(P(x0+w,hem+.1f,-.045f),P(x0,hem+.1f,-.045f),P(x0,.985f,-.03f),P(x0+w,.985f,-.03f),dye.Darkened(.1f));
            }
            x0+=w+.12f+.5f*Acak(seed,60+n);n++;
        }
    }
    private void TkAnakTangga(TkTangga t,KuKit k,Joinery beton){
        float low=t.From==0?Grade(t.A)+.05f:Grade(t.A)+tkTinggi[t.From]+.07f,high=Grade(t.B)+tkTinggi[t.From+1]+.07f;
        int steps=(int)Round((high-low)/.215f);bool cor=Acak(t.Id,3)<.45f && t.From==0;float w=t.W*.5f;
        Vector3 P(float x,float f,float y=0){var p=t.World(x,f*t.L);return new(p.X,Mathf.Lerp(low,high,f)+y,p.Y);}
        var batch=cor?beton:k.Papan;
        for(int i=0;i<steps;i++){
            float a=i/(float)steps,b=(i+1f)/steps,y=Mathf.Lerp(low,high,b);
            Vector3 S(float x,float f,float h){var p=t.World(x,f*t.L);return new(p.X,h,p.Y);}
            var dye=new Color(cor?(i%3==0?"#8f897c":"#99927f"):Pilih(KuPapan,t.Id,i));float back=y-(high-low)/steps;
            KaUpQuad(batch.Shape,S(-w,a,y),S(w,a,y),S(w,b+.02f,y),S(-w,b+.02f,y),dye);
            TkDua(batch.Shape,S(-w,a,cor?back:y-.045f),S(w,a,cor?back:y-.045f),S(w,a,y),S(-w,a,y),dye.Darkened(.22f));
        }
        foreach(int s in new[]{-1,1}){
            TkDua(batch.Shape,P(s*w,0,-.10f),P(s*w,1,-.30f),P(s*w,1,.03f),P(s*w,0,.21f),new(cor?"#857f72":"#5e472f"));
            k.Besi.Beam(P(s*w,.02f,1.02f),P(s*w,1,.98f),.028f,"#5d5a50",5);
            for(int i=0;i<5;i++)k.Besi.Beam(P(s*w,.03f+.235f*i,.05f),P(s*w,.03f+.235f*i,1.0f),.018f,"#5d5a50",4);
        }
        TkDua(batch.Shape,P(-w,0,-.10f),P(w,0,-.10f),P(w,1,-.30f),P(-w,1,-.30f),new(cor?"#6a655b":"#4d3a28"));
        if(t.From>0)return;
        // The dead triangle under a stair is always somebody's store.
        for(int s=-1;s<=1;s+=2){
            var A=t.World(s*(w-.03f),t.L*.42f);var B=t.World(s*(w-.03f),t.L);
            var g0=GroundAt(A,.04f);var g1=GroundAt(B,.04f);
            TkDua(k.Seng.Shape,g0,g1,new(B.X,high-.32f,B.Y),new(A.X,Mathf.Lerp(low,high,.42f)-.18f,A.Y),new(Pilih(KuSeng,t.Id,s+4)));
        }
        var e0=t.World(-w+.03f,t.L*.98f);var e1=t.World(w-.03f,t.L*.98f);
        TkDua(k.Papan.Shape,GroundAt(e0,.04f),GroundAt(e1,.04f),new(e1.X,high-.3f,e1.Y),new(e0.X,high-.3f,e0.Y),new(Pilih(KuPapan,t.Id,9)));
    }
    private static void TkDua(Sculpt m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){m.FlatQuad(a,b,c,d,tint);m.FlatQuad(d,c,b,a,tint);}
    // A room built across the lane, from one party wall to the other.
    private void TkKamarLompat(TkKamar r,KuKit k){
        var u=r.P.DirectionTo(r.Q);var n=u.Orthogonal()*(r.Half+.02f);
        Vector2[] ring=[r.P-n,r.P+n,r.Q+n,r.Q-n];
        if((ring[1]-ring[0]).Cross(ring[2]-ring[1])<0)Array.Reverse(ring);
        float low=Max(Grade(r.P),Grade(r.Q))+3.02f,rise=2.42f;
        Vector3 T(Vector2 p,float y)=>new(p.X,y,p.Y);
        k.Papan.Shape.FlatQuad(T(ring[3],low),T(ring[2],low),T(ring[1],low),T(ring[0],low),new("#4a3927"));
        k.Papan.Shape.FlatQuad(T(ring[0],low),T(ring[1],low),T(ring[2],low),T(ring[3],low),new("#4a3927"));
        for(int f=0;f<r.Tall;f++)for(int i=0;i<4;i++)
            KumuhDinding(k,ring[i],ring[(i+1)%4],low+rise*f-.06f,low+rise*(f+1),r.Seed+i*13+f*7);
        KumuhAtapSeng(k,ring,low+rise*r.Tall+.12f,u*(Acak(r.Seed,2)<.5f?1:-1),.09f+.07f*Acak(r.Seed,3),r.Seed);
        if(!k.Detail)return;
        int beams=Math.Max(2,(int)(r.P.DistanceTo(r.Q)/.8f));
        for(int i=0;i<=beams;i++){var c=r.P.Lerp(r.Q,i/(float)beams);k.Papan.Beam(T(c-n,low-.07f),T(c+n,low-.07f),.055f,i%3==0?"#5f4a35":"#473626",4);}
        // One bare bulb: the passage underneath is dark at noon.
        var m=(r.P+r.Q)*.5f;k.Besi.Beam(T(m,low-.05f),T(m,low-.34f),.006f,"#191817",3);
        Spin(k.Cat,T(m,low-.44f),"#f4e2a4",(.02f,0),(.036f,.03f),(.03f,.07f),(.014f,.10f),(0,.105f));
    }
}
