using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static float RimDistance(Vector2[] poly,Vector2 p){
        float min=float.MaxValue;
        var a=poly[^1];
        foreach(var b in poly){
            var edge=b-a;
            var foot=a+edge*Mathf.Clamp((p-a).Dot(edge)/Max(.0000001f,edge.LengthSquared()),0,1);
            min=Min(min,foot.DistanceSquaredTo(p));a=b;
        }
        return Sqrt(min);
    }

    // Centres and unit vectors are in world XZ. D points from the public
    // side of the bay towards its back. The whole bay is reserved as a unit.
    private sealed record Space(string Kind,Vector2 C,Vector2 D,float W,float L){
        public Vector2 U=>D.Orthogonal();
        public Vector2 At(float x,float z)=>C+U*x+D*z;
        public Vector2 Local(Vector2 p)=>new((p-C).Dot(U),(p-C).Dot(D));
        public Vector2 Front=>At(0,-L/2);
        public Vector2 Pad=>Front-D*(Enclosed || Kind=="Tangga"?.49f:.4f);
        public Vector2 Landing=>At(0,L/2+.49f);
        public bool Enclosed=>Kind is "Kamar" or "WC" or "Periksa" or "Wudu" or "Tirai";
        // A face on an existing outside wall needs no second partition.
        public bool Exterior(Persil h,Vector2 a,Vector2 b){
            for(int i=0;i<h.V.Length;i++){
                var l=h.V[i];var r=h.V[(i+1)%h.V.Length];
                if(Geometry2D.GetClosestPointToSegment(a,l,r).DistanceTo(a)<.004f &&
                   Geometry2D.GetClosestPointToSegment(b,l,r).DistanceTo(b)<.004f)return true;
            }
            return false;
        }
        public bool Open=false;
        public Node3D? Leaf=null;
        public float Gap=>Min(.9f,W-.22f);
    }
    private sealed class HousePlan(Persil home){
        public readonly Persil Home=home;
        public readonly List<Space>[] Levels=Enumerable.Range(0,home.Floors).Select(_=>new List<Space>()).ToArray();
        public Space? Flight;
        public readonly List<Dictionary<Vector2,Vector2[]>> Routes=new();
        public bool Shared=>Home.Use<14 && !Levels[0].Any(b=>b.Kind=="WC");
        public float Rise=>2.79f+(Home.Key%8)*.067f;
        public float Base;
        public bool Flood;
    }

    // A free grid cell is certified by the distance of its centre to *every*
    // polygon edge. The circumscribed disc includes the four corners even
    // at a concave notch. A summed area table then tests whole rectangles.
    private sealed class FloorGrid {
        const float S=.2f;
        private readonly int nx,ny;
        private int entry;
        private readonly Vector2 u,v,origin;
        private readonly int[] empty,queue,tag;
        private readonly float[] depth;
        private readonly bool[] walk;
        private readonly List<int> must=new();
        private readonly List<(float x,float y,float w,float l)> taken=new();
        private readonly Persil h;
        private int stamp;
        private Vector2 World(int x,int y)=>origin+u*(S*x)+v*(S*y);
        private int Index(Vector2 p)=>(int)Round((p-origin).Dot(u)/S)+nx*(int)Round((p-origin).Dot(v)/S);
        public FloorGrid(Persil house,Vector2 axis,Vector2? landing){
            h=house;u=axis;v=-axis.Orthogonal();
            var start=h.Door-h.Out*.42f;
            float lo=h.V.Min(p=>(p-start).Dot(u)),bottom=h.V.Min(p=>(p-start).Dot(v));
            origin=start+u*(S*(MathF.Floor(lo/S)-2))+v*(S*(MathF.Floor(bottom/S)-2));
            nx=(int)Ceiling(h.V.Max(p=>(p-origin).Dot(u))/S)+4;
            ny=(int)Ceiling(h.V.Max(p=>(p-origin).Dot(v))/S)+4;
            entry=Index(start);
            int n=nx*ny;
            empty=new int[n];queue=new int[n];tag=new int[n];walk=new bool[n];depth=new float[n];
            var middle=(u+v)*(S*.5f);
            for(int y=1;y<ny;y++)for(int x=1;x<nx;x++){
                int k=y*nx+x;
                var p=World(x,y);var cell=p-middle;
                walk[k]=RimDistance(h.V,p)>.387f && Geometry2D.IsPointInPolygon(p,h.V);
                depth[k]=(h.Door-p).Dot(h.Out);
                bool inside=RimDistance(h.V,cell)>.15f && Geometry2D.IsPointInPolygon(cell,h.V);
                empty[k]=empty[k-1]+empty[k-nx]-empty[k-nx-1]+(inside?0:1);
            }
            if(landing.HasValue)entry=Index(landing.Value);
            must.Add(entry);
        }
        // Reserving *reachable* points in a straight aisle also forbids new
        // fixtures covering it. This is a public gallery, not extra collider.
        public void KeepAisle(Vector2 door,Vector2 inside,float length,float halfWidth){
            var lateral=inside.Orthogonal();
            foreach(float x in new[]{-halfWidth,0f,halfWidth})
            for(float depth=.46f;depth<=length+.002f;depth+=S){
                var p=door+inside*depth+lateral*x;
                int k=Index(p);
                if(k<0 || k>=walk.Length || !walk[k])
                    throw new InvalidOperationException($"Aisle outside floor {h.Key} at {p}");
                if(!must.Contains(k))must.Add(k);
            }
        }
        private bool Linked(int x,int y,int w,int l,int pad,int end){
            int s=++stamp;
            for(int j=y-1;j<=y+l+1;j++)
                for(int i=x-1;i<=x+w+1;i++)tag[i+j*nx]=s;
            if(!walk[entry] || tag[entry]==s)return false;
            int tail=0;
            void Visit(int k){
                if(walk[k] && tag[k]!=s){queue[tail++]=k;tag[k]=s;}
            }
            Visit(entry);
            for(int i=0;i<tail;i++){
                int k=queue[i];
                Visit(k-1);Visit(k+1);Visit(k-nx);Visit(k+nx);
            }
            bool Reached(int k)=>tag[k]==s && (k%nx<x-1 || k%nx>x+w+1 || k/nx<y-1 || k/nx>y+l+1);
            if(!Reached(pad) || (end>=0 && !Reached(end)))return false;
            foreach(int k in must)if(!Reached(k))return false;
            return true;
        }
        // Structural cuts have exact facade coordinates. The route lattice
        // samples their clearance, never their width or connection points.
        public bool Place(Space room,bool landingOnly=false){
            bool across=Abs(room.D.Dot(u))>.5f;
            float w=(across?room.L:room.W)/S,l=(across?room.W:room.L)/S;
            float x=(room.C-origin).Dot(u)/S-w/2,y=(room.C-origin).Dot(v)/S-l/2;
            foreach(var t in taken)
                if(x<t.x+t.w-.003f && y<t.y+t.l-.003f && x+w>t.x+.003f && y+l>t.y+.003f)return false;
            int left=(int)Ceiling(x-1.88f),right=(int)MathF.Floor(x+w+1.88f);
            int top=(int)Ceiling(y-1.88f),bottom=(int)MathF.Floor(y+l+1.88f);
            int pad=Index(landingOnly?room.Landing:room.Pad);
            int end=room.Kind=="Tangga" && !landingOnly?Index(room.Landing):-1;
            if(!Linked(left+1,top+1,right-left-2,bottom-top-2,pad,end))return false;
            taken.Add((x,y,w,l));must.Add(pad);
            if(end>=0)must.Add(end);
            for(int j=top;j<=bottom;j++)for(int i=left;i<=right;i++)walk[i+nx*j]=false;
            return true;
        }
        private void Reserve(int x,int y,int w,int l,int pad,int end){
            taken.Add((x,y,w,l));must.Add(pad);
            if(end>=0)must.Add(end);
            for(int j=y-1;j<=y+l+1;j++)for(int i=x-1;i<=x+w+1;i++)walk[i+nx*j]=false;
        }
        public Dictionary<Vector2,Vector2[]> Routes(IEnumerable<Vector2> goals){
            var parent=Enumerable.Repeat(-1,walk.Length).ToArray();
            int n=0;queue[n++]=entry;parent[entry]=entry;
            for(int i=0;i<n;i++){
                int k=queue[i];
                void Visit(int j){
                    if(parent[j]<0 && walk[j]){parent[j]=k;queue[n++]=j;}
                }
                Visit(k-1);Visit(k+1);Visit(k-nx);Visit(k+nx);
            }
            var paths=new Dictionary<Vector2,Vector2[]>();
            foreach(var goal in goals){
                int k=Index(goal);
                if(parent[k]<0)throw new InvalidOperationException($"Isolated bay in {h.Key}");
                var points=new List<Vector2>{goal,World(k%nx,k/nx)};
                while(k!=entry){k=parent[k];points.Add(World(k%nx,k/nx));}
                points.Reverse();paths[goal]=points.ToArray();
            }
            return paths;
        }
        private readonly List<(float score,int x,int y,int w,int l,int dir,int pad,int end)> options=new();
        public Space? Fixture(string kind,int width,int length,float rear,bool wall=false,Vector2? prefer=null,Space? dry=null){
            if((width|length)%2!=0)throw new ArgumentException("Centres must lie on the route lattice");

            options.Clear();
            for(int dir=0;dir<4;dir++){
                int w=dir%2==0?width:length,l=dir%2==0?length:width;
                int step=dir switch{0=>nx,1=>1,2=>-nx,_=>-1};
                var d=dir switch{0=>v,1=>u,2=>-v,_=>-u};
                for(int y=2;y<ny-l-1;y++)for(int x=2;x<nx-w-1;x++){
                    int k=y*nx+x,m=k+l*nx;
                    if(empty[m+w]-empty[m]!=empty[k+w]-empty[k])continue;
                    bool free=true;
                    foreach(var t in taken)if(x<t.x+t.w && y<t.y+t.l && x+w>t.x && y+l>t.y){free=false;break;}
                    if(!free)continue;
                    int c=k+w/2+nx*(l/2),pad=c-step*(length/2+2),end=-1;
                    if(pad<0 || pad>=walk.Length || !walk[pad])continue;
                    if(pad==entry && kind!="Tamu")continue;
                    var place=World(x+w/2,y+l/2);
                    if(wall && RimDistance(h.V,place+d*(length*S*.5f))>.31f)continue;
                    float score=rear*depth[c]+.55f*(place-h.Centre).Dot(d);
                    // Optional occupied furniture: use an actual window/sleeping edge
                    // as a soft preference, never a replacement for the route test.
                    if(prefer is {} target)score-=.53f*place.DistanceSquaredTo(target);
                    if(dry!=null){
                        // High priority for physically reachable separation;
                        // if no alternative fits, put a washable family bench
                        // at the edge rather than pretending paper is waterproof.
                        float gap=V2WetGap(place,d,width*S,length*S,dry);
                        score-=54f*Max(0,.48f-gap);
                    }
                    // Small deterministic left/right bias breaks equal scores.
                    score+=.09f*((h.Key+h.RT)%2==1?1:-1)*(place-h.Door).Dot(h.Out.Orthogonal());
                    options.Add((score,x,y,w,l,dir,pad,end));
                }
            }
            options.Sort((a,b)=>b.score.CompareTo(a.score));
            foreach(var t in options){
                if(!Linked(t.x,t.y,t.w,t.l,t.pad,t.end))continue;
                Reserve(t.x,t.y,t.w,t.l,t.pad,t.end);
                return new(kind,World(t.x+t.w/2,t.y+t.l/2),t.dir switch{0=>v,1=>u,2=>-v,_=>-u},width*S,length*S);
            }
            return null;
        }
    }
}
