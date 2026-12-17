using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private sealed record Junction(Vector2 Point,int[] Next);
    private sealed class Passer(Figure model){
        public readonly Figure Actor=model;
        public int From,To;
        public float Distance;
        public bool Stationary;
    }
    private readonly List<Junction> junctions=new();
    private readonly List<Passer> neighbours=new();
    private readonly List<(int from,int to)> nearbyStreets=new();

    private void ReadWalkways(JsonElement map){
        foreach(var row in map.GetProperty("walk").EnumerateArray()){
            var point=new Vector2(row[0].GetSingle(),row[1].GetSingle());
            junctions.Add(new(point,row.EnumerateArray().Skip(2).Select(n=>n.GetInt32()).ToArray()));
        }
    }
    private void LocalStreets(Vector2I block){
        nearbyStreets.Clear();
        var centre=new Vector2(block.X*24+12,block.Y*24+12);
        for(int i=0;i<junctions.Count;i++){
            var a=junctions[i];
            foreach(int j in a.Next){
                if(j<=i)continue;
                var b=junctions[j].Point;
                if(a.Point.DistanceSquaredTo(b)<1)continue;
                if(Geometry2D.GetClosestPointToSegment(centre,a.Point,b).DistanceTo(centre)<59)
                    nearbyStreets.Add((i,j));
            }
        }
    }

    private void PlaceNeighbour(Passer person,int index){
        var actor=person.Actor;
        actor.Visible=false;
        bool inMarket=feet.DistanceTo(destinations[0])<35;
        // Keep a few residents at local shop counters or sweeping their stoops.
        if(index%4==0){
            var fronts=around.Where(h=>h.Detail && h.Shell!=null && h.Width>3 &&
                h.Door.DistanceTo(feet)<27 && (h.Use>0 || index%8==0)).ToArray();
            if(fronts.Length>0){
                int start=rng.Next(fronts.Length);
                for(int k=0;k<fronts.Length;k++){
                    var h=fronts[(start+k)%fronts.Length];
                    var pt=h.Door+h.Out*(h.RoadWidth>3?1.1f:.52f);
                    if(!RoomForPerson(pt))continue;
                    actor.Position=GroundAt(pt,.076f);
                    actor.Rotation=new(0,Atan2(-h.Out.X,-h.Out.Y),0);
                    actor.Visible=person.Stationary=true;
                    return;
                }
            }
        }
        person.Stationary=false;
        for(int attempt=0;attempt<80 && nearbyStreets.Count>0;attempt++){
            var (i,j)=nearbyStreets[rng.Next(nearbyStreets.Count)];
            if(rng.Next(2)==0)(i,j)=(j,i);
            var a=junctions[i].Point;var b=junctions[j].Point;
            var p=a.Lerp(b,R(.05f,.95f));
            float limit=attempt<45 && index<(inMarket?36:22)?17:39;
            if(p.DistanceTo(feet)>limit || !RoomForPerson(p))continue;
            person.From=i;person.To=j;person.Distance=a.DistanceTo(p);
            actor.Visible=true;
            return;
        }
    }
    private bool RoomForPerson(Vector2 pt){
        if(pt.DistanceTo(feet)<(firstPerson?3.6f:1.7f) || !CanWalk(pt))return false;
        var point=GroundAt(pt,.076f);
        return neighbours.All(p=>!p.Actor.Visible || p.Actor.Position.DistanceSquaredTo(point)>.68f);
    }
    private void StreetCrowd(float dt){
        for(int i=0;i<neighbours.Count;i++){
            var person=neighbours[i];var actor=person.Actor;
            if(!actor.Visible || actor.Position.DistanceTo(walker.Position)>46)
                PlaceNeighbour(person,i);
            if(!actor.Visible)continue;
            if(person.Stationary){
                actor.Pose(i%8==0?Activity.Sweep:Activity.Stand,idleTime+i);
                continue;
            }
            person.Distance+=dt*(.86f+.084f*(i%7));
            var a=junctions[person.From].Point;var b=junctions[person.To].Point;
            while(person.Distance>=a.DistanceTo(b)){
                person.Distance-=a.DistanceTo(b);
                var exits=junctions[person.To].Next;
                int pick=rng.Next(exits.Length);
                if(exits.Length>1 && exits[pick]==person.From)pick=(pick+1)%exits.Length;
                person.From=person.To;person.To=exits[pick];
                a=b;b=junctions[person.To].Point;
            }
            var axis=a.DirectionTo(b);
            var at=a+axis*person.Distance;
            // Ease back to the centre on tight corners. Opposing walkers
            // keep left along straight stretches, including the two bridges.
            float inset=Min(.16f,Min(person.Distance,at.DistanceTo(b))*.45f);
            actor.Position=GroundAt(at+axis.Orthogonal()*inset,.076f);
            actor.Rotation=new(0,Atan2(axis.X,axis.Y),0);
            actor.Pose(i%5==1?Activity.Carry:Activity.Walk,idleTime+i);
        }
    }
}
