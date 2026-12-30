using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// --cek-tahan[=minutes]: a long walk through the lanes with everything alive.
// The city streams thousands of meshes a minute; what is left behind must
// really be released, so native memory has to level off instead of climbing.
public partial class PainterlyBenchmark
{
    private async void TahanCek(float menit){
        try{
            for(int i=0;i<5;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            var acak=new Random(5);int dari=Enumerable.Range(0,junctions.Count).MinBy(i=>junctions[i].Point.DistanceSquaredTo(feet)),ke=junctions[dari].Next[0];float s=0,jarak=0;
            int total=(int)(menit*3600);var jam=System.Diagnostics.Stopwatch.StartNew();double lama=0,maks=0;int patah=0;var catat=new List<double>();
            for(int n=0;n<=total;n++){
                const float maju=3.6f/60;jarak+=maju;s+=maju;
                while(s>=junctions[dari].Point.DistanceTo(junctions[ke].Point)){
                    s-=junctions[dari].Point.DistanceTo(junctions[ke].Point);var next=junctions[ke].Next.Where(j=>j!=dari).ToArray();
                    int lalu=dari;dari=ke;ke=next.Length==0?lalu:next[acak.Next(next.Length)];}
                feet=junctions[dari].Point.MoveToward(junctions[ke].Point,s);StreamKota();walker.Position=WalkingPoint();
                var u=junctions[dari].Point.DirectionTo(junctions[ke].Point);lookYaw=Atan2(-u.X,-u.Y);
                await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                double kini=jam.Elapsed.TotalMilliseconds,ms=kini-lama;lama=kini;maks=Math.Max(maks,ms);if(ms>50)patah++;
                if(n%1800!=0)continue;
                double M(Performance.Monitor m)=>Performance.GetMonitor(m);
                catat.Add(M(Performance.Monitor.MemoryStatic)/1e6);
                GD.Print(FormattableString.Invariant($"TAHAN t={n/60}s jarak={jarak:F0}m memori={catat[^1]:F0}MB net={GC.GetTotalMemory(false)/1e6:F0}MB gpu={M(Performance.Monitor.RenderVideoMemUsed)/1e6:F0}MB benda={M(Performance.Monitor.ObjectCount)} simpul={M(Performance.Monitor.ObjectNodeCount)} jeda_gc={GC.GetTotalPauseDuration().TotalMilliseconds:F0}ms alokasi={GC.GetTotalAllocatedBytes()/1e6:F0}MB lebih50ms={patah} terlama={maks:F0}ms"));
                maks=0;patah=0;
            }
            // The first half minute fills the caches; from there on it is flat.
            double naik=catat.Skip(2).DefaultIfEmpty(catat[^1]).Max()-catat[Math.Min(1,catat.Count-1)];
            bool lulus=naik<160;GD.Print(FormattableString.Invariant($"TAHAN {(lulus?"PASS":"FAIL")} naik={naik:F0}MB jarak={jarak:F0}m"));GetTree().Quit(lulus?0:1);
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
