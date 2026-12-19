using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Stable district-wide regression, independent of the player-eye route.
    // First 9 IDs: nearest junction of degree >= 2 to the median centres of
    // occupied houses in each RW. Next 4: measured east/west ends of the two
    // river crossings. Leg weights are metres; no interior/exterior teleport.
    private static readonly int[] V2DistrictStops=[6188,6205,5429,5731,5935,4892,5409,6184,6031,374,228,329,478,6188];
    private IEnumerator<int>? v2DistrictWalk;
    private IEnumerable<int> V2StreetPath(int origin,int dest)
    {
        var q=new PriorityQueue<int,(double cost,int node)>();
        var best=new double[junctions.Count];Array.Fill(best,double.PositiveInfinity);
        var prev=new int[junctions.Count];Array.Fill(prev,-1);
        best[origin]=0;q.Enqueue(origin,(0,origin));
        while(q.TryDequeue(out int v,out var pri)){
            if(pri.cost>best[v])continue;
            if(v==dest)break;
            foreach(int w in junctions[v].Next.Order()){
                var end=junctions[w].Point;
                // The survey graph touches the map frame; the avatar may not
                // walk along the artificial boundary, so do not route there.
                if(end.Y<1f || end.Y>849f)continue;
                double candidate=best[v]+junctions[v].Point.DistanceTo(end);
                if(candidate>=best[w])continue;
                best[w]=candidate;prev[w]=v;q.Enqueue(w,(candidate,w));
            }
        }
        if(prev[dest]<0)throw new InvalidOperationException($"No playable graph connection {origin}->{dest}");
        var reversed=new List<int>();
        for(int at=dest;at!=origin;at=prev[at])reversed.Add(at);
        reversed.Reverse();return reversed;
    }
    private IEnumerable<int> V2WalkDistrict()
    {
        int[] stops=V2DistrictStops;
        var residents=parcels.Where(h=>h.Families>0).ToLookup(h=>h.RW);
        for(int i=0;i<9;i++){
            var target=junctions[stops[i]].Point;
            var home=residents[i+1].MinBy(h=>h.Centre.DistanceSquaredTo(target));
            if(home==null || target.DistanceTo(home.Centre)>20)
                throw new InvalidOperationException($"Missing RW{i+1} street anchor");
        }
        LeaveHouse();feet=junctions[stops[0]].Point;lastBlock=new(-500,-500);
        StreamKota();if(!CanWalk(feet))throw new InvalidOperationException("District spawn is blocked");
        var seen=new HashSet<int>{stops[0]};float distance=0;int edges=0,steps=0,bridges=0;
        int last=stops[0];
        for(int k=1;k<stops.Length;k++){
            foreach(int j in V2StreetPath(stops[k-1],stops[k])){
                var end=junctions[j].Point;var start=feet;float len=start.DistanceTo(end);
                int n=Math.Max(1,Mathf.CeilToInt(len/.35f));
                for(int i=1;i<=n;i++){
                    var target=start.Lerp(end,(float)i/n);
                    if(!StrideKota(target-feet)||feet.DistanceTo(target)>.003f)
                        throw new InvalidOperationException($"Blocked RW circuit leg {k} edge {last}->{j}: body at {feet}, expected {target}");
                    if(BlockOf(feet)!=lastBlock)StreamKota();steps++;
                }
                // Unload and stream at bounded intervals as normal play does.
                // Yield at edge boundaries so queued nodes are freed by Godot.
                StreamKota();distance+=len;seen.Add(j);edges++;
                if((last==374 && j==228)||(last==329 && j==478))bridges++;
                last=j;
                if(edges%3==0)yield return edges;
            }
            GD.Print($"KAV2_WARD_STOP leg={k} junction={last} edges={edges}");
        }
        if(edges<500 || seen.Count<480 || distance<2600 || steps<7600 || bridges!=2 ||
            feet.DistanceTo(junctions[stops[0]].Point)>.003f)
            throw new InvalidOperationException($"Incomplete district loop: {edges}/{seen.Count} {distance}m {bridges} bridges");
        GD.Print("KAV2_DISTRICT "+JsonSerializer.Serialize(new{spawns=1,rw=9,edges,unique_nodes=seen.Count,steps,distance,bridges,returned=true}));
    }
    private void V2DistrictTick()
    {
        try{
            if(v2DistrictWalk!.MoveNext())return;
            v2DistrictWalk.Dispose();v2DistrictWalk=null;GetTree().Quit();
        }catch(Exception e){
            v2DistrictWalk?.Dispose();v2DistrictWalk=null;GD.PushError(e.ToString());GetTree().Quit(1);
        }
    }
}
