using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;
namespace ArkaAndCitra;

// The upper kampung: rooms filling leftover land, galleries hung off the
// second and third storeys, bridges between them and the stairs that join it
// all to the ground. Source: scripts/build_ka_tingkat.py.
public partial class PainterlyBenchmark
{
    private sealed record TkSisipan(int Seed,float Tall,int Kind,float Fall,Vector2[] V,Rect2 Box);
    private sealed record TkDek(int Level,int Kind,Vector2[] V,Rect2 Box,int Id);
    private readonly record struct TkTepi(Vector2 A,Vector2 B,int Jenis); // 0 rail, 1 wall, 2 stair mouth
    private sealed record TkTangga(int From,Vector2 A,Vector2 B,float W,bool Pocket,int Id){
        public float L=>A.DistanceTo(B);
        public Vector2 U=>A.DirectionTo(B);
        // x across, y along from the first step
        public Vector2 Local(Vector2 p)=>new((p-A).Dot(U.Orthogonal()),(p-A).Dot(U));
        public Vector2 World(float x,float y)=>A+U.Orthogonal()*x+U*y;
    }
    private sealed record TkKamar(Vector2 P,Vector2 Q,float Half,int Tall,int Seed);
    private sealed class TkPetak{
        public readonly List<TkSisipan> Isi=new();
        public readonly List<TkDek> Dek=new();
        public readonly List<TkTepi>[] Tepi=[new(),new(),new()];
        public readonly List<TkTangga> Tangga=new();
        public readonly List<TkKamar> Kamar=new();
        public Node3D? Shell;public bool Detail;
    }
    private readonly List<TkSisipan> tkIsi=new();
    private readonly List<TkDek> tkDek=new();
    private readonly List<TkTangga> tkTangga=new();
    private readonly List<TkKamar> tkKamar=new();
    private readonly List<(int Level,Vector2[] P)> tkJalur=new();
    private readonly Dictionary<Vector2I,TkPetak> tkPetak=new();
    private readonly Dictionary<Vector2I,List<TkSisipan>> tkIsiSel=new();
    private readonly Dictionary<Vector2I,List<TkDek>> tkDekSel=new();
    private readonly Dictionary<Vector2I,List<TkTangga>> tkTanggaSel=new();
    private readonly Dictionary<Vector2I,List<TkKamar>> tkKamarSel=new();
    private readonly Dictionary<Vector2I,List<(int Level,TkTepi E)>> tkTepiSel=new();
    private float[] tkTinggi=[0,3.2f,6.25f];
    private int lantai;       // 0 on the ground, 1/2 on a gallery
    private int naik=-1;      // occupied outdoor flight
    private bool DiAtas=>lantai>0 || naik>=0;
    private const float BadanAtas=.22f;

    private static Vector2I TkSel(Vector2 p)=>new(Mathf.FloorToInt(p.X/6),Mathf.FloorToInt(p.Y/6));
    private static Rect2 TkKotak(Vector2[] v){var r=new Rect2(v[0],Vector2.Zero);foreach(var p in v)r=r.Expand(p);return r;}
    private static void TkCatat<T>(Dictionary<Vector2I,List<T>> bins,Rect2 box,float grow,T item){
        box=box.Grow(grow);var lo=TkSel(box.Position);var hi=TkSel(box.End);
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++){
            var k=new Vector2I(x,y);if(!bins.TryGetValue(k,out var l))bins[k]=l=new();l.Add(item);
        }
    }
    private TkPetak TkBlok(Vector2 p){
        var k=new Vector2I(Mathf.FloorToInt(p.X/16),Mathf.FloorToInt(p.Y/16));if(!tkPetak.TryGetValue(k,out var q))tkPetak[k]=q=new();return q;
    }
    private void TkBaca(){
        using var stream=typeof(PainterlyBenchmark).Assembly.GetManifestResourceStream("KATingkat")!;
        using var data=JsonDocument.Parse(stream);var map=data.RootElement;
        var rng=map.GetProperty("tinggi");tkTinggi=[0,rng[0].GetSingle(),rng[1].GetSingle()];
        string up=map.GetProperty("tingkat").GetString()!;
        if(up.Length!=parcels.Count)throw new InvalidOperationException("Data tingkat bukan untuk peta ini");
        var teras=map.GetProperty("teras").EnumerateArray().Select(k=>k.GetInt32()).ToHashSet();
        for(int i=0;i<up.Length;i++){parcels[i].Tingkat=up[i]-'0';parcels[i].Teras=teras.Contains(parcels[i].Key);}
        static Vector2[] Pairs(JsonElement row,int skip){
            var n=(row.GetArrayLength()-skip)/2;var v=new Vector2[n];
            for(int i=0;i<n;i++)v[i]=new(row[skip+2*i].GetSingle(),row[skip+2*i+1].GetSingle());
            return v;
        }
        foreach(var r in map.GetProperty("sisipan").EnumerateArray()){
            var v=Pairs(r,4);var s=new TkSisipan(r[0].GetInt32(),r[1].GetSingle(),r[2].GetInt32(),r[3].GetSingle(),v,TkKotak(v));
            tkIsi.Add(s);TkCatat(tkIsiSel,s.Box,Body,s);TkBlok(s.Box.GetCenter()).Isi.Add(s);
        }
        foreach(var r in map.GetProperty("dek").EnumerateArray()){
            var v=Pairs(r,2);var s=new TkDek(r[0].GetInt32(),r[1].GetInt32(),v,TkKotak(v),tkDek.Count);
            tkDek.Add(s);TkCatat(tkDekSel,s.Box,.5f,s);TkBlok(s.Box.GetCenter()).Dek.Add(s);
        }
        foreach(int level in new[]{1,2})foreach(var r in map.GetProperty("tepi").GetProperty(level.ToString()).EnumerateArray()){
            var e=new TkTepi(new(r[0].GetSingle(),r[1].GetSingle()),new(r[2].GetSingle(),r[3].GetSingle()),r[4].GetInt32());
            TkCatat(tkTepiSel,TkKotak([e.A,e.B]),BadanAtas,(level,e));TkBlok((e.A+e.B)*.5f).Tepi[level].Add(e);
        }
        foreach(var r in map.GetProperty("tangga").EnumerateArray()){
            var v=Pairs(r,0);
            var s=new TkTangga(r[0].GetInt32(),new(r[1].GetSingle(),r[2].GetSingle()),new(r[3].GetSingle(),r[4].GetSingle()),r[5].GetSingle(),r[6].GetInt32()==1,tkTangga.Count);
            tkTangga.Add(s);TkCatat(tkTanggaSel,TkKotak([s.A,s.B]),1.1f,s);TkBlok((s.A+s.B)*.5f).Tangga.Add(s);
        }
        foreach(var r in map.GetProperty("jalur").EnumerateArray())tkJalur.Add((r[0].GetInt32(),Pairs(r,1)));
        foreach(var r in map.GetProperty("kamar").EnumerateArray()){
            var s=new TkKamar(new(r[0].GetSingle(),r[1].GetSingle()),new(r[2].GetSingle(),r[3].GetSingle()),r[4].GetSingle(),r[5].GetInt32(),r[6].GetInt32());
            tkKamar.Add(s);TkCatat(tkKamarSel,TkKotak([s.P,s.Q]),s.Half+.5f,s);TkBlok((s.P+s.Q)*.5f).Kamar.Add(s);
        }
        foreach(var h in parcels)for(int i=0;i<5;i++){
            var p=h.V[0].Lerp(h.V[1],.06f+.22f*i)+h.Out*.3f;
            h.Selasar=Math.Max(h.Selasar,TkDekat(p,.3f));
        }
    }
    // Highest upper-level construction within r of a point, 0 if open sky.
    private int TkDekat(Vector2 p,float r){
        int best=0;
        if(tkDekSel.TryGetValue(TkSel(p),out var deks))foreach(var d in deks)
            if(d.Level>best && d.Box.Grow(r).HasPoint(p) && (Geometry2D.IsPointInPolygon(p,d.V) || TkRapat(d.V,p,r)))best=d.Level;
        if(tkTanggaSel.TryGetValue(TkSel(p),out var fl))foreach(var t in fl){
            var q=t.Local(p);if(Abs(q.X)<t.W*.5f+r && q.Y>-r && q.Y<t.L+r)best=Math.Max(best,t.From+1);
        }
        if(tkKamarSel.TryGetValue(TkSel(p),out var rooms))foreach(var k in rooms){
            var u=k.P.DirectionTo(k.Q);var d=p-k.P;
            if(Abs(d.Dot(u.Orthogonal()))<k.Half+r && d.Dot(u)>-r && d.Dot(u)<k.P.DistanceTo(k.Q)+r)best=Math.Max(best,k.Tall);
        }
        return best;
    }
    private static bool TkRapat(Vector2[] v,Vector2 p,float r){
        for(int i=0;i<v.Length;i++)if(Geometry2D.GetClosestPointToSegment(p,v[i],v[(i+1)%v.Length]).DistanceSquaredTo(p)<r*r)return true;
        return false;
    }
    private TkSisipan? TkIsiDi(Vector2 p){
        if(tkIsiSel.TryGetValue(TkSel(p),out var bin))foreach(var s in bin)
            if(s.Box.HasPoint(p) && Geometry2D.IsPointInPolygon(p,s.V))return s;
        return null;
    }

    // ---- standing on the ground --------------------------------------------
    private bool TkTanahBebas(Vector2 p){
        if(tkIsiSel.TryGetValue(TkSel(p),out var bin))foreach(var s in bin)
            if(s.Box.Grow(Body).HasPoint(p) && (Geometry2D.IsPointInPolygon(p,s.V) || TkRapat(s.V,p,Body-.012f)))return false;
        if(tkTanggaSel.TryGetValue(TkSel(p),out var fl))foreach(var t in fl){
            if(t.From!=0)continue;
            var q=t.Local(p);float x=Max(0,Abs(q.X)-t.W*.5f),y=Max(0,Max(-q.Y,q.Y-t.L));
            if(x*x+y*y<Body*Body)return false;
        }
        return true;
    }
    // ---- standing on a gallery ---------------------------------------------
    private bool TkDekBebas(Vector2 p,int level){
        bool on=false;
        if(tkDekSel.TryGetValue(TkSel(p),out var bin))foreach(var d in bin)
            if(d.Level==level && d.Box.Grow(.04f).HasPoint(p) && (Geometry2D.IsPointInPolygon(p,d.V)||TkRapat(d.V,p,.04f))){
                on=true;
                if(d.Kind==2)foreach(var o in TkPerabot(d))if(o.P.DistanceSquaredTo(p)<(o.R+BadanAtas)*(o.R+BadanAtas))return false;
            }
        if(!on)return false;
        if(tkTepiSel.TryGetValue(TkSel(p),out var rims))foreach(var (l,e) in rims)
            if(l==level && e.Jenis!=2 && Geometry2D.GetClosestPointToSegment(p,e.A,e.B).DistanceSquaredTo(p)<BadanAtas*BadanAtas)return false;
        return true;
    }
    private float TkY(Vector2 p,int level)=>Grade(p)+tkTinggi[level]+.075f;
    private bool TkMasukTangga(Vector2 to,Vector2 step){
        if(!tkTanggaSel.TryGetValue(TkSel(to),out var fl))return false;
        foreach(var t in fl){
            var q=t.Local(to);if(Abs(q.X)>t.W*.5f-BadanAtas+.03f)continue;
            bool low=t.From==lantai && q.Y>(lantai==0?-Body-.01f:-.05f) && q.Y<.7f && step.Dot(t.U)>0;
            bool high=t.From+1==lantai && q.Y<t.L+.05f && q.Y>t.L-.7f && step.Dot(t.U)<0;
            if(!low && !high)continue;
            naik=t.Id;feet=to;return true;
        }
        return false;
    }
    private bool TkLangkah(Vector2 to,Vector2 step){
        if(naik>=0){
            var t=tkTangga[naik];var q=t.Local(to);
            // The hand rails keep a body centred on the treads.
            q.X=Mathf.Clamp(q.X,-(t.W*.5f-BadanAtas),t.W*.5f-BadanAtas);to=t.World(q.X,q.Y);
            float lowEnd=t.From==0?-Body-.012f:-.06f;
            if(q.Y>t.L+.06f){if(!TkDekBebas(to,t.From+1))return false;naik=-1;lantai=t.From+1;}
            else if(q.Y<lowEnd){
                if(t.From==0?!CanWalk(to):!TkDekBebas(to,t.From))return false;
                naik=-1;lantai=t.From;
            }
            feet=to;return true;
        }
        if(TkMasukTangga(to,step))return true;
        if(lantai==0)return false;
        if(!TkDekBebas(to,lantai)){
            // Slide along the rail instead of sticking to it.
            if(!tkTepiSel.TryGetValue(TkSel(feet),out var rims))return false;
            float near=.45f*.45f;var along=Vector2.Zero;
            foreach(var (l,e) in rims){
                if(l!=lantai || e.Jenis==2 || e.A.DistanceSquaredTo(e.B)<.01f)continue;
                float d=Geometry2D.GetClosestPointToSegment(to,e.A,e.B).DistanceSquaredTo(to);
                if(d<near){near=d;along=e.A.DirectionTo(e.B);}
            }
            float part=step.Normalized().Dot(along);if(Abs(part)<.25f)return false;
            to=feet+along*part*feet.DistanceTo(to);
            if(TkMasukTangga(to,along*part))return true;
            if(!TkDekBebas(to,lantai))return false;
        }
        feet=to;return true;
    }
    private Vector3 TkTitik(){
        if(naik<0)return new(feet.X,TkY(feet,lantai),feet.Y);
        var t=tkTangga[naik];float f=Mathf.Clamp(t.Local(feet).Y/t.L,0,1);
        float low=t.From==0?GroundAt(t.A,.075f).Y:TkY(t.A,t.From);
        return new(feet.X,Mathf.Lerp(low,TkY(t.B,t.From+1),f),feet.Y);
    }

    // ---- residents who live up there ---------------------------------------
    private sealed class TkWarga(Figure f){public readonly Figure Actor=f;public int Jalur=-1;public float At,Pace;public bool Diam;public Gerak Kerja;}
    private readonly List<TkWarga> tkWarga=new();
    private void TkPenghuni(){
        for(int i=0;i<8;i++){
            var (who,kit,busana)=KotaSosok(2000+i);var actor=Figure.Create(who,kit,Condition.Well,busana);
            actor.CollisionLayer=actor.CollisionMask=0;actor.Visible=false;world.AddChild(actor);tkWarga.Add(new(actor));
        }
    }
    private static Vector2 TkSepanjang(Vector2[] v,float t,out Vector2 dir){
        for(int i=1;i<v.Length;i++){
            float l=v[i-1].DistanceTo(v[i]);dir=v[i-1].DirectionTo(v[i]);
            if(t<=l || i==v.Length-1)return v[i-1]+dir*Min(t,l);
            t-=l;
        }
        dir=Vector2.Right;return v[0];
    }
    private static float TkPanjang(Vector2[] v){float s=0;for(int i=1;i<v.Length;i++)s+=v[i-1].DistanceTo(v[i]);return s;}
    private int[] tkDekatJalur=[];private Vector2I tkJalurBlok=new(-999,0);
    private void TkKerumunan(float dt){
        if(tkJalurBlok!=lastBlock){
            tkJalurBlok=lastBlock;
            tkDekatJalur=Enumerable.Range(0,tkJalur.Count).Where(i=>TkPanjang(tkJalur[i].P)>3.5f && tkJalur[i].P.Any(p=>p.DistanceSquaredTo(feet)<32*32)).ToArray();
        }
        for(int i=0;i<tkWarga.Count;i++){
            var w=tkWarga[i];
            if(Indoors){w.Actor.Visible=false;continue;}
            if(w.Jalur<0 || w.Actor.Position.DistanceTo(walker.Position)>44){
                w.Actor.Visible=false;w.Jalur=-1;
                if(tkDekatJalur.Length==0)continue;
                // Private hash: the street crowd's own random order is untouched.
                int pick=tkDekatJalur[(int)(Acak(i*31+tkJalurBlok.X*7+tkJalurBlok.Y,3)*tkDekatJalur.Length)%tkDekatJalur.Length];
                w.Jalur=pick;w.At=TkPanjang(tkJalur[pick].P)*(.15f+.7f*Acak(i,pick));w.Pace=(i%2==0?1:-1)*(.55f+.3f*Acak(i,9));
                if(dt>0&&Tampak(TkSepanjang(tkJalur[pick].P,w.At,out _))){w.Jalur=-1;continue;}w.Diam=i%3!=0;w.Kerja=new[]{Gerak.Ngobrol,Gerak.Merokok,Gerak.Pukul}[i%3];
            }
            var (level,line)=tkJalur[w.Jalur];float total=TkPanjang(line);
            if(!w.Diam){
                w.At+=w.Pace*dt;if(w.At>total-.5f || w.At<.5f){w.Pace=-w.Pace;w.At=Mathf.Clamp(w.At,.5f,Max(.5f,total-.5f));}
            }
            var p=TkSepanjang(line,w.At,out var dir);
            w.Actor.Position=new(p.X,TkY(p,level),p.Y);
            w.Actor.Visible=w.Actor.Position.DistanceSquaredTo(walker.Position)>.62f;
            if(w.Diam){w.Actor.Rotation=new(0,Atan2(dir.X,dir.Y)+(i%2==0?1.5f:-1.5f),0);w.Actor.Beraksi(w.Kerja,idleTime+i);}
            else{var d=dir*MathF.Sign(w.Pace);w.Actor.Rotation=new(0,Atan2(d.X,d.Y),0);w.Actor.Pose(i%2==0?Activity.Carry:Activity.Walk,idleTime+i);}
        }
    }
}
