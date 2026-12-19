using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Optional external module: no dry-weather flow is assumed when the social
    // court pack is absent. P = world centre, Out = actual open or closed outlet.
    partial void KAV2DescribeWashDischarge(List<(int Id,Vector2 P,Vector2 Out,bool Open)> source);

    private sealed record KaLateral(int Id,Vector2 From,Vector2 AtCurb,bool Flows,Vector2[] Licence);
    private void KaBuildLateralReceivers(KaStreetConstruction work,JsonElement map,
        List<(int Id,Vector2 P,Vector2 Out,bool Open)> taps)
    {
        var nearest=taps.Select(_=>(sq:float.MaxValue,road:-1,st:0f,side:1,target:Vector2.Zero)).ToArray();
        // Visit survey geometry once, not once per outlet. Each tap retains the
        // closest perpendicular foot on a real footway and its actual curb side.
        int ser=-1;
        foreach(var row in map.GetProperty("roads").EnumerateArray()){
            ser++;if(row[1].GetInt32()!=0)continue;
            var points=ReadPairs(row[2]);float chain=0,w=row[0].GetSingle();
            for(int j=1;j<points.Length;j++){
                var a=points[j-1];var b=points[j];float len=a.DistanceTo(b);if(len<.001f)continue;
                var axis=(b-a)/len;var n=axis.Orthogonal();
                for(int i=0;i<taps.Count;i++){
                    var basin=taps[i].P;float f=Mathf.Clamp((basin-a).Dot(axis),0,len);
                    var q=a+axis*f;var d=basin-q;float ds=d.LengthSquared();
                    if(ds<nearest[i].sq){int side=d.Dot(n)<0?-1:1;
                        nearest[i]=(ds,ser,chain+f,side,q+side*n*(w*.5f-.04f));}
                }
                chain+=len;
            }
        }
        var yards=map.GetProperty("yards");
        for(int i=0;i<taps.Count;i++){
            var tap=taps[i];var n=nearest[i];if(tap.Id<0||tap.Id>=yards.GetArrayLength()||n.road<0||n.sq>=72.25f)continue;
            // The parent yard is a hard clipping envelope: never cut across a
            // neighbour to fake a connection to a diagonal passing lane.
            var yard=ReadPairs(yards[tap.Id]);if(yard.Length<3)continue;
            work.Mark(n.road,n.st,n.side,tap.Id,tap.Open);
            work.Laterals.Add(new(tap.Id,tap.Out,n.target,tap.Open,yard));
        }
    }
    private void KaLayLateralCovers(KaStreetConstruction work)
    {
        int open=0,closed=0,concealed=0;
        foreach(var q in work.Laterals){
            var delta=q.AtCurb-q.From;float dist=delta.Length();
            if(dist<.13f || dist>5.9f){concealed++;continue;}
            var axis=delta/dist;var sideways=axis.Orthogonal();
            // The real outlet can be in the middle of a social slab. Where the
            // straight connection would cut across another property keep the buried
            // service concealed and show only the actual basin and curb opening.
            bool interior=true;
            for(int i=0;i<=Math.Ceiling(dist/.07);i++){
                float f=Mathf.Clamp(i*.07f/dist,0,1);var p=q.From+f*delta;
                foreach(float u in new[]{-.054f,0f,.054f}){
                    var test=p+u*sideways;
                    if(!Geometry2D.IsPointInPolygon(test,q.Licence) &&
                       !(test.DistanceTo(q.AtCurb)<.13f && RimDistance(q.Licence,test)<.12f)){
                        interior=false;break;
                    }
                }
                if(!interior)break;
            }
            if(!interior){concealed++;continue;}
            var surf=work.At((q.From+q.AtCurb)*.5f,FinishKind.Concrete);
            Vector3 Point(float t,float u,float lift)=>GroundAt(q.From+axis*t+sideways*u,.071f+lift);
            float breadth=.089f;int pieces=Math.Max(2,(int)Ceiling(dist/.46f));
            surf.Runoff=q.Flows?-.84f:.73f;
            KaUpQuad(surf,Point(0,-breadth*.56f,.003f),Point(dist,-breadth*.56f,.003f),
                Point(dist,breadth*.56f,.003f),Point(0,breadth*.56f,.003f),new("#647069"));
            for(int k=0;k<pieces;k++){
                float a=dist*k/pieces+.004f,b=dist*(k+1)/pieces-.006f;
                // Thin covers + exposed side seam: even an active sink does not
                // paint its entire waiting/working apron dark.
                surf.Runoff=q.Flows?-.36f:.32f;
                KaUpQuad(surf,Point(a,-breadth*.48f,.009f),Point(b,-breadth*.48f,.009f),
                    Point(b,breadth*.24f,.009f),Point(a,breadth*.24f,.009f),new("#999c8d"));
            }
            surf.Runoff=0;if(q.Flows)open++;else closed++;
        }
        GD.Print($"KAV2SALURAN source={work.Laterals.Count} visible_active={open} visible_passive={closed} concealed={concealed}");
    }
}
