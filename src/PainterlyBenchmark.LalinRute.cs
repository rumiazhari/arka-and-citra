using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Which way round. Nobody turns back in the middle of a street: a driver who
// has to go the other way takes the next street and comes round the block.
// The road is therefore read as directed stretches (from, to). A stretch that
// can only end in a turn on the spot is struck out beforehand, so that every
// stretch left leads on to another one for ever.
public partial class PainterlyBenchmark
{
    private sealed class Jaringan(int n){
        public readonly Dictionary<(int,int),int> Nomor=new();
        public readonly int[] A=new int[n],B=new int[n],Dari=new int[n],Cap=new int[n];public readonly float[] Panjang=new float[n],Biaya=new float[n],D=new float[n];
        public readonly bool[] Terus=new bool[n];public readonly int[][] Lanjut=new int[n][],Asal=new int[n][];public int Kini,Mulai;
        public bool Sampai(int i)=>Cap[i]==Kini;
    }
    private readonly Dictionary<float,Jaringan> llJaringan=new();
    // Is c a way on for somebody who comes from a and stands at b?
    private bool LlBelok(float need,int a,int b,int c){
        if(c==a||LebarRuas(b,c)<need)return false;if(need<3)return true;
        // Four wheels do not come round a hairpin in one sweep.
        var p=junctions[b].Point;return junctions[a].Point.DirectionTo(p).Dot(p.DirectionTo(junctions[c].Point))>(need>3.5f?-.45f:-.75f);
    }
    private Jaringan LlJaring(float need){
        if(llJaringan.TryGetValue(need,out var g))return g;
        var ruas=new List<(int A,int B)>();for(int a=0;a<junctions.Count;a++)foreach(int b in junctions[a].Next)if(LebarRuas(a,b)>=need)ruas.Add((a,b));
        llJaringan[need]=g=new(ruas.Count);
        for(int i=0;i<ruas.Count;i++){var (a,b)=ruas[i];g.Nomor[(a,b)]=i;g.A[i]=a;g.B[i]=b;g.Terus[i]=true;float l=g.Panjang[i]=junctions[a].Point.DistanceTo(junctions[b].Point);g.Biaya[i]=l*(1+.55f*Max(0,need+1.1f-LebarRuas(a,b)));} // narrow lanes cost more
        var masuk=new List<int>[ruas.Count];for(int i=0;i<ruas.Count;i++)masuk[i]=new();
        var sisa=new int[ruas.Count];var mati=new Queue<int>();
        for(int i=0;i<ruas.Count;i++){int a=g.A[i],b=g.B[i];g.Lanjut[i]=junctions[b].Next.Where(c=>LlBelok(need,a,b,c)).Select(c=>g.Nomor[(b,c)]).ToArray();sisa[i]=g.Lanjut[i].Length;foreach(int j in g.Lanjut[i])masuk[j].Add(i);if(sisa[i]==0)mati.Enqueue(i);}
        while(mati.TryDequeue(out int x)){g.Terus[x]=false;foreach(int i in masuk[x])if(--sisa[i]==0)mati.Enqueue(i);}
        for(int i=0;i<ruas.Count;i++){g.Asal[i]=masuk[i].ToArray();if(g.Terus[i])g.Lanjut[i]=g.Lanjut[i].Where(j=>g.Terus[j]).ToArray();}
        return g;
    }
    private bool LlRuasTerus(float need,int a,int b){var g=LlJaring(need);return g.Nomor.TryGetValue((a,b),out int i)&&g.Terus[i];}
    // Cheapest way over every stretch within reach, from the one now driven on.
    private Jaringan LlJelajah(Kendaraan v){
        var g=LlJaring(v.Need);g.Kini++;g.Mulai=-1;if(!g.Nomor.TryGetValue((v.From,v.To),out int awal))return g;
        int tutup=v.LamaHindar>0&&g.Nomor.TryGetValue(v.Hindari,out int h)?h:-1;
        llAntre.Clear();g.Mulai=awal;g.Cap[awal]=g.Kini;g.D[awal]=0;g.Dari[awal]=-1;llAntre.Enqueue(awal,0);
        while(llAntre.TryDequeue(out int i,out float d)){
            if(d>g.D[i]+.001f)continue;
            foreach(int j in g.Lanjut[i]){
                if(junctions[g.B[j]].Point.DistanceSquaredTo(feet)>72*72)continue;
                float c=d+g.Biaya[j]+(j==tutup?250:0);if(g.Cap[j]==g.Kini&&g.D[j]<=c)continue;
                g.Cap[j]=g.Kini;g.D[j]=c;g.Dari[j]=i;llAntre.Enqueue(j,c);
            }
        }
        return g;
    }
    // Cost up to the mouth of stretch a-b, and the stretch one comes from.
    private float LlSampai(Jaringan g,int a,int b,out int lewat){
        lewat=-1;float best=9999;if(!g.Nomor.TryGetValue((a,b),out int i)||!g.Terus[i])return best;
        foreach(int j in g.Asal[i])if(g.Sampai(j)&&g.D[j]<best){best=g.D[j];lewat=j;}return best;
    }
    private static void LlUrutkan(Jaringan g,int akhir,List<int> ke){int n=ke.Count;for(int i=akhir;i>=0&&i!=g.Mulai;i=g.Dari[i])ke.Insert(n,g.B[i]);}
    // Nothing planned: any way on, straight ahead by preference.
    private int LlTerusan(Kendaraan v){
        var g=LlJaring(v.Need);if(g.Nomor.TryGetValue((v.From,v.To),out int i)&&g.Lanjut[i] is {Length:>0} l){
            var bebas=v.LamaHindar>0?l.Where(j=>(g.A[j],g.B[j])!=v.Hindari).ToArray():l;if(bebas.Length==0)bebas=l;return g.B[bebas[rng.Next(bebas.Length)]];}
        return v.From;
    }

    // ---- the way ahead stays shut -------------------------------------------
    // Drive back to the last corner, take another street and leave this one be.
    private void LlCariLain(Kendaraan v,string sebab){
        LlCatat("lain-"+sebab);v.Diam=0;v.Lm=0;v.Speed=0;v.Cuts=0;v.Mundur=99;v.Hindari=(v.From,v.To);v.LamaHindar=45;llHitungLain++;
        v.Sisa.Clear();if(v.Tuju?.Slot is {} q&&q.Isi==v)q.Isi=null;v.Tuju=null;
    }
    // Rear axle past the corner: which street takes the tail, so that the nose
    // has another one to go into? Without a choice the reversing goes on.
    private void LlMundurSimpang(Kendaraan v){
        var g=LlJaring(v.Need);int simpang=v.From;var u=junctions[simpang].Point.DirectionTo(junctions[v.To].Point);int ke=-1;float nilai=-.35f;bool pilihan=false;
        foreach(int n in junctions[simpang].Next){
            if(n==v.To||!g.Nomor.TryGetValue((n,simpang),out int i))continue;float x=-u.Dot(junctions[simpang].Point.DirectionTo(junctions[n].Point));
            bool lain=g.Lanjut[i].Any(j=>g.Terus[j]&&g.B[j]!=v.To);if(lain)x+=1;if(x>nilai){nilai=x;ke=n;pilihan=lain;}
        }
        if(ke<0){v.Mundur=0;v.JedaMundur=3;LlRencana(v);return;}
        if(pilihan)v.Hindari=(simpang,v.To);
        (v.From,v.To)=(ke,simpang);v.Dari=-1;v.Sisa.Clear();LlUkurJalur(v,false);v.Mundur=pilihan?98:99;
    }
    private int llHitungLain;

    private void LlCekRute(){
        foreach(float need in trafik.Select(v=>v.Need).Distinct().Order()){
            var jam=System.Diagnostics.Stopwatch.StartNew();var g=LlJaring(need);double ms=jam.Elapsed.TotalMilliseconds;float semua=0,terus=0;int buntu=0;
            for(int i=0;i<g.A.Length;i++){semua+=g.Panjang[i];if(!g.Terus[i])continue;terus+=g.Panjang[i];if(g.Lanjut[i].Length==0||g.Lanjut[i].Any(j=>g.B[j]==g.A[i]))buntu++;}
            GD.Print($"LALIN_RUTE lebar={need:F2} ruas={g.A.Length} km={semua/2000:F1} tersambung_km={terus/2000:F1} buntu={buntu} {ms:F0}ms");
            if(buntu>0||terus<semua*.6f)throw new System.InvalidOperationException($"LALIN: jaringan jalan {need} buntu");
        }
    }
}
