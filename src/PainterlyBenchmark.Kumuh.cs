using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

// Incremental self-built mass. A Jakarta kampung house is never finished: a
// masonry room gets a slab, the slab gets starter bars, the starter bars wait
// under a plywood-and-seng room until there is money for the next floor.
// Every silhouette below follows one of those steps on the surveyed parcel.
public partial class PainterlyBenchmark
{
    private static readonly string[] KuSeng=["#8a8f8c","#73594a","#9b9d97","#54626b","#7d4a35","#a0a39a","#3f6b73","#5f6d5a"];
    private static readonly string[] KuPapan=["#8d6a45","#a5835a","#6b5038","#b0946b","#7a6a55","#4f6f78"];
    private static readonly string[] KuTerpal=["#1f5f9e","#2a6cae","#c9602b","#2e7a57","#1c4f86","#b5a77f"];
    private static readonly string[] KuBaju=["#b7312c","#e0d8c6","#2c4c86","#d29a2d","#3b7a57","#8b3f74","#2c2a2c","#d9698a","#6aa0b5","#e5c65a","#7b3a26","#4a5b2f"];

    private static float Acak(int key,int salt){
        unchecked{
            uint x=(uint)(key*374761393+salt*668265263);
            x=(x^(x>>13))*1274126177u;x^=x>>16;
            return (x&0xffffffu)/16777216f;
        }
    }
    private static string Pilih(string[] a,int key,int salt)=>a[(int)(Acak(key,salt)*a.Length)%a.Length];

    // Hand-set corner posts are 1-2 % out of plumb. Plan displacement grows
    // linearly with height, so all pieces of one house stay registered.
    private static Func<Vector3,Vector3> KumuhMiring(Persil h,float baseY){
        if(h.Use>=14)return p=>p;
        var u=h.V[0].DirectionTo(h.V[1]);
        var lean=u*(Acak(h.Key,1)-.5f)*.040f+h.Out*(Acak(h.Key,2)-.62f)*.022f;
        return p=>{float t=Max(0,p.Y-baseY-.3f);return new(p.X+lean.X*t,p.Y,p.Z+lean.Y*t);};
    }

    private static Vector2[] Potong(Vector2[] ring,Vector2 normal,float limit){
        var kept=new List<Vector2>();
        for(int i=0;i<ring.Length;i++){
            var a=ring[i];var b=ring[(i+1)%ring.Length];
            float da=a.Dot(normal)-limit,db=b.Dot(normal)-limit;
            if(da<=0)kept.Add(a);
            if((da<0 && db>0)||(da>0 && db<0))kept.Add(a.Lerp(b,da/(da-db)));
        }
        return kept.ToArray();
    }
    private static float Luas(Vector2[] ring){
        float s=0;for(int i=0;i<ring.Length;i++)s+=ring[i].Cross(ring[(i+1)%ring.Length]);
        return Abs(s)*.5f;
    }

    private sealed class KuKit{
        public required Joinery Seng,Papan,Tembok,Kain,Besi,Cat;
        public bool Detail;
    }

    // Any found sheet: seng, triplek, batako, old banner. Panel widths are
    // those of the stock (80 cm seng, 122 cm triplek), cut at the last one.
    private void KumuhDinding(KuKit k,Vector2 a,Vector2 b,float y0,float y1,int seed){
        float length=a.DistanceTo(b);if(length<.12f)return;
        var axis=a.DirectionTo(b);var outward=axis.Orthogonal();
        Vector3 P(float t,float y,float z=0){var p=a+axis*t+outward*z;return new(p.X,y,p.Y);}
        float at=0;int i=0;
        int hole=k.Detail?(int)(Acak(seed,90)*Max(1,length/1.1f)):-1;
        while(at<length-.01f && i<24){
            float kind=Acak(seed,100+i),w=kind<.55f?.80f:1.22f;
            if(!k.Detail)w=Max(w*1.6f,length/3);
            float end=length-at-w<.35f?length:at+w;
            float top=y1+(Acak(seed,140+i)-.5f)*.17f,z=(Acak(seed,160+i)-.35f)*.05f;
            var batch=kind<.55f?k.Seng:kind<.86f?k.Papan:k.Tembok;
            var dye=new Color(kind<.55f?Pilih(KuSeng,seed,180+i):kind<.86f?Pilih(KuPapan,seed,200+i):"#8f8a7e");
            if(i==hole && end-at>.6f && y1-y0>1.7f){
                float s=y0+.85f,l=y0+1.55f;
                batch.Shape.FlatQuad(P(at,y0,z),P(end,y0,z),P(end,s,z),P(at,s,z),dye);
                batch.Shape.FlatQuad(P(at,l,z),P(end,l,z),P(end,top,z),P(at,top,z),dye);
                k.Cat.Shape.FlatQuad(P(at,s,-.06f),P(end,s,-.06f),P(end,l,-.06f),P(at,l,-.06f),new("#14120f"));
                var cloth=new Color(Pilih(KuBaju,seed,230));
                k.Kain.Shape.FlatQuad(P(at,s+.02f,-.02f),P(at+(end-at)*.55f,s+.05f,.01f),P(at+(end-at)*.6f,l,-.02f),P(at,l,-.02f),cloth);
                for(int j=0;j<5;j++){float x=Mathf.Lerp(at+.05f,end-.05f,j/4f);k.Besi.Beam(P(x,s,z+.02f),P(x,l,z+.02f),.011f,"#4a4038",3);}
            }else batch.Shape.FlatQuad(P(at,y0,z),P(end,y0,z),P(end,top,z),P(at,top,z),dye);
            if(k.Detail){
                k.Papan.Beam(P(at,y0,z+.035f),P(at,top,z+.035f),.026f,"#5d452f",4);
                if(kind<.55f)k.Papan.Beam(P(at,y0+(y1-y0)*.5f,z+.03f),P(end,y0+(y1-y0)*.52f,z+.03f),.017f,"#6b5138",4);
            }
            at=end;i++;
        }
    }
    // A single-pitch sheet roof larger than the room it covers. Sheets lap
    // unevenly and carry whatever was heavy enough to hold them in the wind.
    private void KumuhAtapSeng(KuKit k,Vector2[] ring,float y,Vector2 fall,float slope,int seed){
        var c=ring.Aggregate(Vector2.Zero,(s,p)=>s+p)/ring.Length;
        var wide=ring.Select(p=>c+(p-c)*(1+.34f/Max(1.2f,(p-c).Length()))).ToArray();
        Vector3 At(Vector2 p,float lift=0)=>new(p.X,y-slope*(p-c).Dot(fall)+lift,p.Y);
        var across=fall.Orthogonal();
        float lo=wide.Min(p=>p.Dot(across)),hi=wide.Max(p=>p.Dot(across));
        int sheets=Math.Clamp((int)((hi-lo)/(k.Detail?.95f:2.4f)),1,9);
        for(int i=0;i<sheets;i++){
            float s=Mathf.Lerp(lo,hi,i/(float)sheets),e=Mathf.Lerp(lo,hi,(i+1f)/sheets)+.05f;
            var strip=Potong(Potong(wide,across,e),-across,-s);
            if(strip.Length<3)continue;
            var tint=new Color(Pilih(KuSeng,seed,i+20));float lift=.018f*(i%2)+.012f*Acak(seed,i+40);
            for(int j=2;j<strip.Length;j++)k.Seng.Shape.FlatTri(At(strip[0],lift),At(strip[j-1],lift),At(strip[j],lift),tint);
        }
        if(!k.Detail)return;
        for(int i=0;i<wide.Length;i++)k.Papan.Beam(At(wide[i],-.05f),At(wide[(i+1)%wide.Length],-.05f),.034f,"#584330",4);
        for(int i=0;i<4;i++){
            var p=c+(ring[i%ring.Length]-c)*(.25f+.5f*Acak(seed,60+i));var q=At(p,.07f);
            if(Acak(seed,70+i)<.35f)Spin(k.Cat,q-Vector3.Up*.05f,"#1d1c1b",(.19f,0),(.29f,.03f),(.30f,.09f),(.19f,.13f),(.17f,.03f));
            else k.Tembok.Plank(q.X,q.Y,q.Z,.20f,.10f,.10f,"#8c4a33");
        }
    }
    private void KumuhTandon(KuKit k,Vector3 foot,float lift,int seed){
        string dye=Acak(seed,5)<.62f?"#c9560f":Acak(seed,6)<.5f?"#2d5f94":"#b9b6ab";
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            k.Besi.Beam(foot+new Vector3(.36f*x,0,.36f*z),foot+new Vector3(.33f*x,lift,.33f*z),.026f,"#5f4a3a",4);
        k.Papan.Plank(foot.X,foot.Y+lift,foot.Z,.98f,.05f,.98f,"#6f553a");
        Spin(k.Cat,foot+Vector3.Up*(lift+.03f),dye,(0,0),(.46f,0),(.48f,.10f),(.455f,.13f),(.48f,.34f),(.455f,.37f),(.48f,.60f),(.455f,.63f),(.47f,.83f),(.30f,1.01f),(.17f,1.05f),(.17f,1.11f),(0,1.13f));
        k.Besi.Beam(foot+new Vector3(.47f,lift+.12f,0),foot+new Vector3(.52f,-.6f,.04f),.021f,"#8f9698",5);
    }
    private void KumuhBesiStek(KuKit k,Vector3 p,int seed){
        k.Tembok.Plank(p.X,p.Y+.26f,p.Z,.21f,.52f,.21f,"#8a857a");
        if(!k.Detail)return;
        for(int i=0;i<4;i++){
            var q=p+new Vector3(.065f*(i%2*2-1),.5f,.065f*(i/2*2-1));
            float height=.55f+.45f*Acak(seed,i);
            k.Besi.Beam(q,q+new Vector3(.10f*(Acak(seed,i+9)-.5f),height,.10f*(Acak(seed,i+19)-.5f)),.0085f,"#6d3822",3);
        }
    }
    // One catenary with clothes pegged on it; the line stays put, hems move.
    private void KumuhJemuran(KuKit k,Vector3 a,Vector3 b,int seed,float fill=.8f){
        float length=a.DistanceTo(b);if(length<.5f)return;
        Vector3 At(float t)=>a.Lerp(b,t)+Vector3.Down*(.05f*length*4*t*(1-t)*.5f);
        for(int i=0;i<5;i++)k.Besi.Beam(At(i/5f),At((i+1)/5f),.007f,"#c9c4b4",3);
        float x=.10f;int n=0;
        while(x<length-.35f && n<16){
            float w=.26f+.34f*Acak(seed,n+300),drop=.34f+.5f*Acak(seed,n+320);
            if(Acak(seed,n+340)<fill){
                var l=At(x/length);var r=At(Min(1,(x+w)/length));var dye=new Color(Pilih(KuBaju,seed,n+360));
                float hem=l.Y-drop;k.Kain.Shape.Flex=p=>Mathf.Clamp((l.Y-.04f-p.Y)*.22f,0,.2f);
                var d=Vector3.Down;
                if(Acak(seed,n+380)<.5f){ // shirt with two sleeves
                    k.Kain.Shape.FlatQuad(l+d*drop,r+d*drop,r,l,dye);
                    var s=(r-l)*.30f;
                    k.Kain.Shape.FlatTri(l,l-s+d*.23f,l+d*.20f,dye.Darkened(.12f));
                    k.Kain.Shape.FlatTri(r,r+d*.20f,r+s+d*.23f,dye.Darkened(.12f));
                }else k.Kain.Shape.FlatQuad(l+d*drop,r+d*(drop*.94f),r,l,dye);
                k.Kain.Shape.Flex=null;
            }
            x+=w+.05f+.10f*Acak(seed,n+400);n++;
        }
    }
    private static void KumuhTiang(Joinery j,Vector3 pole,int seed){
        // Spare fibre and telephone drop wire is coiled, not removed.
        for(int c=0;c<3;c++){
            float r=.20f+.09f*Acak(seed,c),y=4.45f+.42f*c;var mid=pole+new Vector3(.12f*(c-1),y,.13f);
            for(int i=0;i<9;i++){
                Vector3 P(int k)=>mid+new Vector3(r*Cos(k*Tau/9),r*Sin(k*Tau/9),.03f*Sin(k*2f));
                j.Beam(P(i),P(i+1),.024f,"#191817",3);
            }
        }
        j.Plank(pole.X,pole.Y+4.05f,pole.Z+.13f,.34f,.46f,.17f,"#77766c");
    }

    // Eaves that throw monsoon rain clear of the wall. Extends the same roof
    // plane past the parcel edge wherever no neighbour stands there.
    private void KumuhTeritis(Persil h,KAV2RoofSpine s,Joinery roof,float top,string tile){
        if(s.Kind==0){
            // Slab nosing instead: the poured deck overhangs its own ring beam.
            for(int i=0;i<h.V.Length;i++){
                var a=h.V[i];var b=h.V[(i+1)%h.V.Length];var o=a.DirectionTo(b).Orthogonal();
                float reach=i==0?Min(.42f,KAV2FrontClear(h,-h.Width/2,h.Width/2)*.2f):.12f;
                if(reach<.08f || (i>0 && KAV2WallMate(h,(a+b)*.5f+o*.2f)!=null))continue;
                Vector3 V(Vector2 p,float y)=>new(p.X,top+y,p.Y);var c=new Color("#807a6c");
                roof.Shape.FlatQuad(V(a,.02f),V(b,.02f),V(b+o*reach,.0f),V(a+o*reach,.0f),c);
                roof.Shape.FlatQuad(V(a+o*reach,-.12f),V(b+o*reach,-.12f),V(b+o*reach,0),V(a+o*reach,0),c.Darkened(.1f));
                roof.Shape.FlatQuad(V(b,-.12f),V(a,-.12f),V(a+o*reach,-.12f),V(b+o*reach,-.12f),c.Darkened(.25f));
            }
            return;
        }
        var w=s.Wing;var dye=new Color(tile);
        float Free(Vector2 p){
            float t=s.Normal.Dot(p-s.Centre),half=(s.Hi-s.Lo)*.5f;
            return top+w.Collar+.045f+s.Pitch*(s.Kind is 5 or 6?(s.Hi-t)*.5f:
                half*(1-Abs(t-s.Ridge)/Max(.0001f,t<s.Ridge?s.Ridge-s.Lo:s.Hi-s.Ridge)));
        }
        for(int i=0;i<h.V.Length;i++){
            var a=h.V[i];var b=h.V[(i+1)%h.V.Length];if(a.DistanceTo(b)<.4f)continue;
            var mid=(a+b)*.5f;var o=a.DirectionTo(b).Orthogonal();
            if(w.InShed(mid))continue;
            float reach=i==0?Min(.62f,KAV2FrontClear(h,-h.Width/2,h.Width/2)*.27f):.30f;
            if(reach<.10f || (i>0 && KAV2WallMate(h,mid+o*.34f)!=null))continue;
            void Run(Vector2 p,Vector2 q){
                if(p.DistanceTo(q)<.03f)return;
                var P=p+o*reach;var Q=q+o*reach;
                Vector3 T(Vector2 v,float y=0)=>new(v.X,Free(v)+y,v.Y);
                roof.Shape.FlatQuad(T(p),T(q),T(Q),T(P),dye);
                roof.Shape.FlatQuad(T(P,-.11f),T(Q,-.11f),T(Q),T(P),new("#4b3a2c"));
                roof.Shape.FlatQuad(T(q,-.07f),T(p,-.07f),T(P,-.07f),T(Q,-.07f),new("#5a4838"));
            }
            float oa=s.Offset(a),ob=s.Offset(b);
            if(s.Kind<5 && oa*ob<0){var c=a.Lerp(b,oa/(oa-ob));Run(a,c);Run(c,b);}else Run(a,b);
        }
    }

    private void KumuhMassa(Persil h,KAV2RoofSpine s,float baseY,float rise,float top,KuKit k){
        int seed=h.Key;var c=h.Centre;var u=h.V[0].DirectionTo(h.V[1]);var n=h.Out;float w=h.Width;
        if(h.Use>=14)return;
        if(h.Teras){if(k.Detail){KumuhSisi(h,k,baseY,rise,top);KumuhMuka(h,k,baseY,rise,top);}return;}
        float area=Luas(h.V);
        bool dak=s.Kind==0;
        float ridge=dak?.10f:0;
        // ---- half-finished upper room
        bool loteng=area>9 && (dak?Acak(seed,10)<.80f:h.Tingkat<4 && Acak(seed,10)<.27f);
        var inset=h.V.Select(p=>c+(p-c)*.965f).ToArray();
        var cut=Acak(seed,11)<.62f?n:Acak(seed,12)<.5f?u:-u;
        float lo=inset.Min(p=>p.Dot(cut)),hi=inset.Max(p=>p.Dot(cut));
        float limit=Mathf.Lerp(lo,hi,dak?.42f+.33f*Acak(seed,13):.40f+.18f*Acak(seed,13));
        if(loteng){
            var room=Potong(inset,cut,limit);
            if(room.Length>=3 && Luas(room)>3.5f){
                float floor=top+(dak?s.Wing.Collar+.05f:.02f);
                float head=floor+(dak?2.02f:0)+(.38f*Acak(seed,14));
                if(!dak)head=top+Max(s.Height(c),.4f)+1.25f+.5f*Acak(seed,14);
                for(int i=0;i<room.Length;i++)KumuhDinding(k,room[i],room[(i+1)%room.Length],floor,head,seed*31+i);
                KumuhAtapSeng(k,room,head+.16f,cut*(Acak(seed,15)<.5f?1:-1),.10f+.10f*Acak(seed,16),seed*17);
            }
        }
        if(dak){
            float deck=top+s.Wing.Collar+.05f;
            // Starter bars at the corners of the open part.
            for(int i=0;i<h.V.Length;i++){
                var p=c+(h.V[i]-c)*.93f;
                if(s.Wing.InShed(p) || loteng && p.Dot(cut)<limit)continue;
                KumuhBesiStek(k,new(p.X,deck,p.Y),seed+i*7);
            }
            if(k.Detail){
                var free=c+cut*Max(0,(limit-c.Dot(cut)))+cut*Min(.8f,(hi-limit)*.5f);
                var side=cut.Orthogonal()*Min(1.9f,w*.36f);
                var a=free-side;var b=free+side;
                k.Besi.Beam(new(a.X,deck,a.Y),new(a.X,deck+1.7f,a.Y),.025f,"#6d6358",4);
                k.Besi.Beam(new(b.X,deck,b.Y),new(b.X,deck+1.7f,b.Y),.025f,"#6d6358",4);
                KumuhJemuran(k,new(a.X,deck+1.65f,a.Y),new(b.X,deck+1.62f,b.Y),seed*5);
            }
        }else{
            // Patches where the old roof leaked: tarpaulin, new seng, banner.
            int patches=Acak(seed,20)<.62f?1+(int)(Acak(seed,21)*3):0;
            for(int i=0;i<patches;i++){
                var p=c+(h.V[(seed+i)%h.V.Length]-c)*(.28f+.34f*Acak(seed,22+i));
                if(s.Wing.InShed(p) || loteng && p.Dot(cut)<limit+.4f)continue;
                float hw=.5f+.6f*Acak(seed,25+i),hd=.45f+.7f*Acak(seed,28+i),turn=.25f*(Acak(seed,31+i)-.5f);
                var x=u.Rotated(turn)*hw;var z=n.Rotated(turn)*hd;
                Vector3 T(Vector2 q,float y)=>new(q.X,top+s.Height(q)+y,q.Y);
                Vector2[] corners=[p-x-z,p+x-z,p+x+z,p-x+z];
                if(corners.Any(q=>!Geometry2D.IsPointInPolygon(q,h.V) || s.Wing.InShed(q)))continue;
                if(s.Kind<5 && corners.Any(q=>s.Offset(q)*s.Offset(p)<=0))continue;
                bool terpal=Acak(seed,34+i)<.45f;var batch=terpal?k.Kain:k.Seng;
                var dye=new Color(terpal?Pilih(KuTerpal,seed,37+i):Pilih(KuSeng,seed,37+i));
                var m=T(p,.055f);
                for(int j=0;j<4;j++)batch.Shape.FlatTri(T(corners[j],.055f),T(corners[(j+1)%4],.055f),m,dye.Darkened(.05f*(j%2)));
                if(k.Detail)for(int j=0;j<4;j+=2)k.Tembok.Plank(T(corners[j],.10f).X,T(corners[j],.10f).Y,T(corners[j],.10f).Z,.19f,.09f,.10f,"#8a4c37");
            }
        }
        if(Acak(seed,40)<(dak?.62f:.22f)){
            var p=c-cut*Min(1.0f,(limit-lo)*.3f)*(dak&&!loteng?1:0)+(dak&&loteng?cut*(limit-c.Dot(cut)+.75f):Vector2.Zero);
            if(Geometry2D.IsPointInPolygon(p,h.V))
                KumuhTandon(k,new(p.X,top+s.Height(p)-.05f,p.Y),dak?.95f+.9f*Acak(seed,41):.62f,seed);
        }
        if(!k.Detail)return;
        // ---- roofline junk
        if(Acak(seed,43)<.15f){
            var p=c+(h.V[1]-c)*.55f;var q=new Vector3(p.X,top+s.Height(p),p.Y);
            k.Besi.Beam(q,q+Vector3.Up*.75f,.022f,"#6a6a66",5);
            var dish=q+Vector3.Up*.85f;var face=new Vector3(.5f,.62f,.6f).Normalized();var e=face.Cross(Vector3.Up).Normalized();var f=face.Cross(e);
            for(int i=0;i<12;i++){
                Vector3 D(int j)=>dish+face*.13f+(e*Cos(j*Tau/12)+f*Sin(j*Tau/12))*.46f;
                k.Cat.Shape.FlatTri(dish,D(i),D(i+1),new(i%2==0?"#a9a79d":"#97958b"));
            }
            k.Besi.Beam(dish,dish+face*.45f,.012f,"#40403e",3);
        }
        if(Acak(seed,44)<.42f){
            var p=c+(h.V[0]-c)*.6f;var q=new Vector3(p.X,top+s.Height(p),p.Y);float mast=1.9f+1.8f*Acak(seed,45);
            k.Besi.Beam(q,q+new Vector3(.06f,mast,.05f),.016f,"#77736a",4);
            for(int i=0;i<6;i++)k.Besi.Beam(q+new Vector3(-.36f+.03f*i,mast-.05f*i,-.5f+.2f*i),q+new Vector3(.42f-.03f*i,mast-.05f*i,-.5f+.2f*i),.006f,"#a9a59b",3);
            k.Besi.Beam(q+new Vector3(.04f,mast,-.5f),q+new Vector3(.04f,mast-.25f,.5f),.009f,"#a9a59b",3);
        }
        KumuhSisi(h,k,baseY,rise,top);
        KumuhMuka(h,k,baseY,rise,top);
    }

    // Reinforced frame standing proud of thin infill, plus services strapped
    // to whatever wall the lane exposes.
    private void KumuhSisi(Persil h,KuKit k,float baseY,float rise,float top){
        int seed=h.Key;
        for(int i=1;i<h.V.Length;i++){
            var a=h.V[i];var b=h.V[(i+1)%h.V.Length];float L=a.DistanceTo(b);if(L<1.1f)continue;
            var ax=a.DirectionTo(b);var o=ax.Orthogonal();
            if(KAV2WallMate(h,(a+b)*.5f+o*.09f) is {} mate && KAV2RoofWorld(mate,(a+b)*.5f+o*.09f,true)>top-.8f)continue;
            Vector3 P(float t,float y,float z){var p=a+ax*t+o*z;return new(p.X,y,p.Y);}
            void Strip(float t0,float t1,float y0,float y1,float z,Color col){
                k.Tembok.Shape.FlatQuad(P(t0,y0,z),P(t1,y0,z),P(t1,y1,z),P(t0,y1,z),col);
                k.Tembok.Shape.FlatQuad(P(t0,y1,0),P(t0,y1,z),P(t1,y1,z),P(t1,y1,0),col.Lightened(.05f));
                k.Tembok.Shape.FlatQuad(P(t0,y0,0),P(t0,y0,z),P(t0,y1,z),P(t0,y1,0),col.Darkened(.1f));
                k.Tembok.Shape.FlatQuad(P(t1,y0,z),P(t1,y0,0),P(t1,y1,0),P(t1,y1,z),col.Darkened(.1f));
            }
            var cement=new Color("#837d70").Darkened(.15f*Acak(seed,i+50));
            if(Acak(seed,51)<.66f){
                for(int f=1;f<=h.Tingkat;f++)Strip(0,L,baseY+rise*f-.24f,baseY+rise*f-.03f,.045f,cement);
                int cols=Math.Clamp((int)Round(L/3.1f),1,5);
                for(int j=0;j<=cols;j++){float t=Mathf.Clamp(L*j/cols,.09f,L-.09f);Strip(t-.085f,t+.085f,baseY-.05f,top-.03f,.038f,cement);}
            }
            // waste stack and gutter pipe
            float pipe=L*(.18f+.6f*Acak(seed,i+55));
            string pvc=Acak(seed,i+56)<.6f?"#8c8f8d":"#a8553a";
            k.Cat.Beam(P(pipe,baseY+.05f,.09f),P(pipe+.05f,top-.35f,.09f),.041f,pvc,7);
            for(int f=0;f<h.Tingkat;f++)k.Cat.Beam(P(pipe,baseY+rise*f+.5f,.09f),P(Min(L,pipe+.7f),baseY+rise*f+.62f,.09f),.024f,pvc,5);
            if(h.Tingkat>1 && Acak(seed,i+57)<.6f && TkDekat((a+b)*.5f+o*.3f,.4f)==0){
                float t=L*(.25f+.5f*Acak(seed,i+58)),y=baseY+rise*(h.Tingkat-1)+.5f;
                KumuhAC(k,(x,yy,z)=>P(t+x,y+yy,z));
            }
            if(Acak(seed,i+59)<.55f && L>2.2f){
                // Stop-gap cladding on the weather side.
                float t=L*Acak(seed,i+60)*.5f,e=Min(L-.1f,t+1.0f+1.3f*Acak(seed,i+61)),y=baseY+rise*(h.Tingkat-1)+.35f+Acak(seed,i+62);
                var p=a+ax*t+o*.055f;var q=a+ax*e+o*.055f;
                KumuhDinding(k,p,q,y,Min(top-.1f,y+1.15f+.6f*Acak(seed,i+63)),seed*13+i);
            }
        }
    }
    private static void KumuhAC(KuKit k,Func<float,float,float,Vector3> P){
        void Face(float x0,float y0,float x1,float y1,float z,string c)=>k.Cat.Shape.FlatQuad(P(x0,y0,z),P(x1,y0,z),P(x1,y1,z),P(x0,y1,z),new(c));
        Face(-.38f,0,.38f,.52f,.36f,"#b3aea0");
        k.Cat.Shape.FlatQuad(P(-.38f,.52f,.08f),P(-.38f,.52f,.36f),P(.38f,.52f,.36f),P(.38f,.52f,.08f),new("#a39d8e"));
        foreach(float x in new[]{-.38f,.38f})k.Cat.Shape.FlatQuad(P(x,0,.08f),P(x,0,.36f),P(x,.52f,.36f),P(x,.52f,.08f),new("#8f897b"));
        for(int i=0;i<10;i++){
            Vector3 R(int j)=>P(-.08f+.20f*Cos(j*Tau/10),.26f+.20f*Sin(j*Tau/10),.368f);
            k.Cat.Shape.FlatTri(P(-.08f,.26f,.368f),R(i),R(i+1),new("#2d2c2a"));
        }
        foreach(float x in new[]{-.3f,.3f})k.Besi.Beam(P(x,-.03f,.01f),P(x,-.03f,.40f),.016f,"#5d4030",4);
        k.Cat.Beam(P(.30f,.02f,.2f),P(.33f,-1.3f,.05f),.012f,"#cfc9b8",4);
    }

    private static readonly string[] KuSpanduk=["DIKONTRAKKAN","TERIMA KOST","JAHIT & PERMAK","SEDIA GAS & GALON","NASI UDUK","ES TEH JUMBO","KONVEKSI KAOS","PULSA • TOKEN","GORENGAN","SERVIS HP","CUCI KILOAN","AWAS ANJING"];
    private void KumuhMuka(Persil h,KuKit k,float baseY,float rise,float top){
        int seed=h.Key;var u=h.V[0].DirectionTo(h.V[1]);var n=h.Out;float w=h.Width;
        Vector3 F(float x,float y,float z){var p=h.Door+u*x+n*z;return new(p.X,baseY+y,p.Y);}
        // Dropped mains, telephone and neighbour-to-neighbour feeds.
        int lines=3+(int)(4*Acak(seed,70));
        for(int i=0;i<lines;i++){
            float y0=3.02f+.13f*i+.25f*Acak(seed,71+i),y1=3.02f+.13f*i+.25f*Acak(seed+1,71+i),sag=.05f+.32f*Acak(seed,80+i)*Min(1,w/5),z=.07f+.05f*(i%3);
            Vector3 At(float t)=>F(w*(t-.5f),Mathf.Lerp(y0,y1,t)-sag*4*t*(1-t),z);
            for(int j=0;j<5;j++)k.Besi.Beam(At(j/5f),At((j+1)/5f),i%3==0?.017f:.010f,i==1?"#3a3f55":"#191817",3);
        }
        float road=h.RoadWidth;
        if(road is >1.2f and <7.5f && Acak(seed,90)<.36f){
            float x=w*(Acak(seed,91)-.5f)*.8f,x2=x+1.6f*(Acak(seed,92)-.5f),y=3.7f+.8f*Acak(seed,93);
            for(int i=0;i<2;i++){
                Vector3 At(float t)=>F(Mathf.Lerp(x,x2+.3f*i,t),y+.12f*i-.42f*4*t*(1-t)*(.6f+.4f*i),t*(road+.25f));
                for(int j=0;j<6;j++)k.Besi.Beam(At(j/6f),At((j+1)/6f),.012f,"#191817",3);
            }
        }
        // Washing dries over the lane; there is no yard to hang it in.
        if(h.Use==0 && road is >1.1f and <4.4f && Acak(seed,94)<.42f && h.Tingkat>1 && h.Selasar==0){
            float x=w*(Acak(seed,95)-.5f)*.55f;
            KumuhJemuran(k,F(x,3.35f,.05f),F(x+.5f*(Acak(seed,96)-.5f),3.38f,road+.05f),seed*7,.9f);
        }
        // Bamboo poles angled from upper windows.
        if(h.Tingkat>1 && h.Selasar==0 && Acak(seed,97)<.5f){
            float y=rise+1.75f;float reach=Min(1.25f,road*.36f);
            for(int i=0;i<2;i++){
                float x=w*(-.32f+.5f*i);var a=F(x,y,.04f);var b=F(x+.15f,y+.16f,reach);
                k.Papan.Beam(a,b,.019f,"#a98d55",5);
                KumuhJemuran(k,a.Lerp(b,.12f),b,seed*3+i,.95f);
            }
        }
        // Printed plastic banner, sun-bleached and tied at four corners.
        if(w>2.4f && (h.Use>0?Acak(seed,98)<.62f:Acak(seed,98)<.13f)){
            float bw=Min(w*.62f,2.5f),y=h.Tingkat>1?rise+.42f:2.42f,x=w*(Acak(seed,99)-.5f)*.25f,z=.13f;
            var dye=new Color(Pilih(["#c4271f","#e2b21c","#1d6b3c","#1c4f97","#dcd6c4","#d3601c"],seed,100));
            for(int i=0;i<6;i++){
                float l=-.5f+i/6f,r=l+1/6f;float D(float t)=>.07f*(1-4*t*t);
                k.Kain.Shape.FlatQuad(F(x+l*bw,y-D(l),z),F(x+r*bw,y-D(r),z),F(x+r*bw,y+.52f-D(r),z),F(x+l*bw,y+.52f-D(l),z),dye);
            }
            var board=Group("Spanduk",F(x,y+.21f,z+.012f),h.Shell);board.Rotation=new(0,Atan2(n.X,n.Y),0);
            string text=h.Use>0&&h.Use<Toko.Length&&Acak(seed,101)<.5f?Toko[h.Use]:KuSpanduk[(int)(Acak(seed,102)*(KuSpanduk.Length-1))];
            Sign(board,text,Vector3.Zero,Min(.21f,bw/(text.Length*.62f)));
        }
        // Upper-floor condenser, meters, and an untidy riser.
        if(h.Tingkat>1 && h.Selasar==0 && w>2.6f && Acak(seed,103)<.45f){
            float x=w*(Acak(seed,104)<.5f?-.36f:.36f);KumuhAC(k,(dx,dy,dz)=>F(x+dx,rise+.2f+dy,dz));
        }
        k.Cat.Beam(F(-w*.5f+.07f,.02f,.06f),F(-w*.5f+.09f,top-baseY-.3f,.06f),.036f,Acak(seed,105)<.7f?"#8a8d8a":"#a65a3b",6);
        // Tarpaulin on bamboo over the frontage, never the same height twice.
        if(road>2.1f && w>2.3f && Acak(seed,106)<(h.Use>0?.60f:.20f)){
            float half=w*(.30f+.17f*Acak(seed,107)),reach=Min(road*.30f,1.7f),y=2.62f+.22f*Acak(seed,108);
            var dye=new Color(Pilih(KuTerpal,seed,109));
            Vector3 T(int i,float t){float x=Mathf.Lerp(-half,half,i/6f);return F(x,y-.38f*t-.13f*Sin(PI*t)*(1+.6f*Sin(i*2.1f+seed)),.03f+reach*t);}
            for(int i=0;i<6;i++)for(int j=0;j<3;j++)
                k.Kain.Shape.FlatQuad(T(i,j/3f),T(i+1,j/3f),T(i+1,(j+1)/3f),T(i,(j+1)/3f),dye.Darkened(.10f*Acak(seed,110+i)));
            k.Papan.Beam(T(0,1),T(6,1),.022f,"#9a7c49",5);
            foreach(int i in new[]{0,6})k.Papan.Beam(T(i,1),F(Mathf.Lerp(-half,half,i/6f),y+.42f,.03f),.012f,"#cbbf9d",4);
        }
        if(!barang)KumuhSampah(k,F,seed,w,road);
    }
    // Refuse gathers where feet and wheels do not: at the wall foot.
    private static void KumuhSampah(KuKit k,Func<float,float,float,Vector3> F,int seed,float w,float road){
        float reach=Min(.42f,road*.16f);
        int bits=6+(int)(14*Acak(seed,120));
        for(int i=0;i<bits;i++){
            float x=w*(Acak(seed,130+i)-.5f);if(Abs(x)<.55f)continue;
            float z=.06f+reach*Acak(seed,160+i)*Acak(seed,190+i)*1.6f,s=.035f+.055f*Acak(seed,220+i),a=6.28f*Acak(seed,250+i);
            var p=F(x,-.055f,z);var e=new Vector3(Cos(a),.12f,Sin(a))*s;var f=new Vector3(-Sin(a),.05f,Cos(a))*s*(.5f+Acak(seed,280+i));
            var dye=new Color(Pilih(["#d8d3c5","#b52f28","#2c67a8","#e0b52e","#54814b","#9b8d74","#3a3835","#d77f9b"],seed,310+i));
            p.Y+=.02f;k.Kain.Shape.FlatQuad(p-e-f,p+e-f,p+e+f,p-e+f+Vector3.Up*.02f,dye);
        }
        if(Acak(seed,121)<.27f && w>2.5f && road>1.7f){
            float x=w*(Acak(seed,122)<.5f?-.42f:.42f);
            int bags=2+(int)(3*Acak(seed,123));
            for(int i=0;i<bags;i++){
                var p=F(x+.21f*(i%3-1),-.06f+(i>2?.22f:0),.20f+.11f*(i%2));float r=.13f+.06f*Acak(seed,124+i);
                Spin(k.Cat,p,Pilih(["#191a1c","#1d1c20","#b9b4a6","#a83a30"],seed,128+i),(r*.7f,0),(r,r*.35f),(r*1.02f,r*.9f),(r*.55f,r*1.5f),(r*.16f,r*1.75f),(r*.28f,r*2.05f),(0,r*2f));
            }
        }else if(Acak(seed,125)<.30f && w>2.9f && road>1.8f){
            float x=w*(Acak(seed,126)<.5f?-.40f:.40f);
            for(int i=0;i<2;i++){ // reused drum and paint pail
                var p=F(x+.34f*i*(x>0?-1:1),-.06f,.24f);float r=i==0?.20f:.14f;
                Spin(k.Cat,p,Pilih(["#2a68a5","#c9b9a0","#4b4c4a","#b7562b"],seed,127+i),(r*.92f,0),(r,.02f),(r,r*2.4f),(r*1.07f,r*2.5f),(r*.92f,r*2.5f),(r*.90f,r*2.0f),(0,r*1.9f));
            }
        }
    }

    // ---- air -----------------------------------------------------------
    private float kuBegin=5,kuEnd=120,kuDensity=.62f;
    private void KumuhUdara(float day,float cover){
        var env=Atmosphere;
        bool full=RenderingServer.GetCurrentRenderingMethod()=="forward_plus" && !mobileBudget;
        // Contact shade carries the dirt between crowded volumes. Half-res on
        // Low costs far less than leaving every eave and stall floating.
        env.SsaoEnabled=full;
        env.SsaoRadius=1.55f;env.SsaoIntensity=3.1f;env.SsaoPower=1.65f;env.SsaoDetail=.65f;
        env.SsaoHorizon=.05f;env.SsaoSharpness=.94f;env.SsaoLightAffect=.42f;env.SsaoAOChannelAffect=.35f;
        RenderingServer.EnvironmentSetSsaoQuality(tier>=Tier.High?RenderingServer.EnvironmentSsaoQuality.High:
            tier==Tier.Medium?RenderingServer.EnvironmentSsaoQuality.Medium:RenderingServer.EnvironmentSsaoQuality.Low,
            tier<Tier.High,.5f,2,40,110);
        env.SsilEnabled=full && tier>=Tier.Medium;env.SsilIntensity=.85f;env.SsilRadius=3.6f;
        env.VolumetricFogEnabled=full && tier>=Tier.Medium;
        env.VolumetricFogDensity=Mathf.Lerp(.0055f,.0095f,cover);
        env.VolumetricFogAlbedo=new Color("#c9b797");env.VolumetricFogLength=72;env.VolumetricFogAnisotropy=.62f;
        env.FogEnabled=true;env.FogMode=Godot.Environment.FogModeEnum.Depth;
        env.FogLightColor=new Color("#4b4a55").Lerp(new Color("#c3b192").Lerp(new Color("#a9a79c"),cover),day);
        env.FogLightEnergy=Mathf.Lerp(.30f,.80f,day);env.FogSunScatter=.16f*day;
        env.FogDepthCurve=.92f;env.FogAerialPerspective=.12f;
        kuEnd=Mathf.Lerp(104,66,Max(cover,streetRain));kuDensity=Mathf.Lerp(.84f,.94f,Max(cover,streetRain));
        env.GlowEnabled=full && tier>=Tier.Medium;env.GlowIntensity=.32f;env.GlowBloom=.04f;env.GlowHdrThreshold=1.05f;
        env.AdjustmentEnabled=true;env.AdjustmentContrast=1.09f;env.AdjustmentSaturation=1.02f;env.AdjustmentBrightness=1f;
        KumuhKabut();
    }
    private void KumuhKabut(){
        // The isometric camera stands ~45 m off; measured from there the same
        // haze would veil the street evenly instead of with distance.
        var env=Atmosphere;
        env.FogDepthBegin=firstPerson?kuBegin:41;
        env.FogDepthEnd=firstPerson?kuEnd:112;
        env.FogDensity=firstPerson?kuDensity:kuDensity*.55f;
    }
    private void KumuhPartikel(){
        if(DisplayServer.GetName()=="headless")return;
        // Suspended dust follows the walker; it is seen only against shade.
        var paint=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,BillboardMode=BaseMaterial3D.BillboardModeEnum.Particles,
            AlbedoColor=new Color(.86f,.77f,.60f,.34f),VertexColorUseAsAlbedo=true};
        var flow=new ParticleProcessMaterial{EmissionShape=ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents=new(9,2.4f,9),Direction=new(1,.2f,.4f),Spread=60,InitialVelocityMin=.05f,InitialVelocityMax=.24f,
            Gravity=new(.02f,-.012f,0),TurbulenceEnabled=true,TurbulenceNoiseStrength=.18f,TurbulenceNoiseScale=2.4f};
        var dust=new GpuParticles3D{Name="Debu",Amount=tier==Tier.Low?110:320,Lifetime=9,Preprocess=8,LocalCoords=false,
            ProcessMaterial=flow,DrawPass1=new QuadMesh{Size=new(.014f,.014f),Material=paint},Position=new(0,1.9f,0),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        walker.AddChild(dust);
    }
    // Charcoal and frying smoke from a working stall.
    private void KumuhAsap(Node3D parent,Vector3 at,int seed){
        if(DisplayServer.GetName()=="headless")return;
        var ramp=new Gradient();ramp.SetColor(0,new(.80f,.77f,.72f,0));ramp.SetColor(1,new(.72f,.70f,.67f,0));
        ramp.AddPoint(.18f,new(.78f,.75f,.70f,.17f));ramp.AddPoint(.6f,new(.74f,.72f,.69f,.07f));
        var soft=new GradientTexture2D{Fill=GradientTexture2D.FillEnum.Radial,FillFrom=new(.5f,.5f),FillTo=new(1,.5f),Width=64,Height=64,
            Gradient=new Gradient{Colors=[Colors.White,new(1,1,1,0)],Offsets=[0,1]}};
        var paint=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.PerVertex,Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
            BillboardMode=BaseMaterial3D.BillboardModeEnum.Particles,AlbedoTexture=soft,VertexColorUseAsAlbedo=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        var grow=new Curve();grow.AddPoint(new(0,.25f));grow.AddPoint(new(1,1));
        var flow=new ParticleProcessMaterial{Direction=Vector3.Up,Spread=11,InitialVelocityMin=.35f,InitialVelocityMax=.62f,
            Gravity=new(.10f,.05f,.04f),ScaleMin=.7f,ScaleMax=1.25f,ScaleCurve=new CurveTexture{Curve=grow},
            ColorRamp=new GradientTexture1D{Gradient=ramp},TurbulenceEnabled=true,TurbulenceNoiseStrength=.5f};
        parent.AddChild(new GpuParticles3D{Name="Asap",Amount=tier==Tier.Low?9:20,Lifetime=4.6f,Preprocess=4,Position=at,Seed=(uint)seed,
            ProcessMaterial=flow,DrawPass1=new QuadMesh{Size=new(.95f,.95f),Material=paint},CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
}
