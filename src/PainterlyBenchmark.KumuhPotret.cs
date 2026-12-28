using Godot;
using System;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

// --gambar-kumuh [--bidik=0,3]: review plates of the redesigned street life.
// Traffic is integrated ahead of the plate so vehicles stand mid-journey.
public partial class PainterlyBenchmark
{
    private bool potret;private int[]? potretPilih;
    private void KumuhPotret(){
        // stop, metres back along the street, eye height, turn, pitch, target family
        (int stop,float eye,float turn,float pitch,Roda? show,float ahead)[] plan=[
            (0,1.62f,0,-.05f,Roda.Ojol,5.2f),(2,1.62f,0,-.05f,Roda.Angkot,8.5f),(4,1.62f,0,-.07f,Roda.Bebek,4.4f),(1,1.62f,0,-.06f,Roda.Gerobak,5.5f),
            (5,1.62f,0,-.06f,Roda.Pikap,8.5f),(11,1.60f,0,-.04f,null,0),(7,5.6f,0,-.36f,Roda.Minibus,9f),(0,7.5f,0,-.42f,Roda.Becak,9f),(3,1.62f,0,-.30f,Roda.Sepeda,4.5f)];
        var picks=potretPilih??Enumerable.Range(0,plan.Length).ToArray();
        var s=plan[picks[worldShot]];
        if(frames++==0){
            SetFirstPerson(true);Arrive(s.stop);
            var axis=new Vector2(-Sin(lookYaw),-Cos(lookYaw));
            var road=nearbyStreets.Select(e=>(a:junctions[e.from].Point,b:junctions[e.to].Point,e))
                .Where(e=>s.show==null || LebarRuas(e.e.from,e.e.to)>=trafik.First(v=>v.Jenis==s.show).Need)
                .OrderBy(e=>Geometry2D.GetClosestPointToSegment(feet,e.a,e.b).DistanceTo(feet)-Min(12,e.a.DistanceTo(e.b))).First();
            if(road.a.DirectionTo(road.b).Dot(axis)<0)road=(road.b,road.a,(road.e.to,road.e.from));
            axis=road.a.DirectionTo(road.b);feet=road.a+axis*Min(1.2f,road.a.DistanceTo(road.b)*.2f);
            lastBlock=new(-500,-500);StreamKota();walker.Position=GroundAt(feet,.08f);lookYaw=Atan2(-axis.X,-axis.Y);
            foreach(var p in neighbours)p.Actor.Visible=false;
            StreetCrowd(0);KotaTrafikReset();
            for(int i=0;i<150;i++){idleTime+=1/30f;StreetCrowd(1/30f);KotaTrafik(1/30f);}
            if(s.show is {} kind){
                var v=trafik.First(q=>q.Jenis==kind);
                foreach(var o in trafik)if(o!=v && o.At.DistanceTo(feet+axis*s.ahead)<3.4f){o.Active=false;o.Root.Visible=false;}
                v.Active=v.Root.Visible=true;(v.From,v.To)=(road.e.to,road.e.from);v.Speed=0;
                v.Distance=Max(0,road.b.DistanceTo(feet)-s.ahead);v.At=road.b-axis*v.Distance;
                v.Heading=Atan2(-axis.X,-axis.Y);var spot=v.At-axis.Orthogonal()*Min(.8f,LebarRuas(v.From,v.To)*.16f);
                v.Root.Position=GroundAt(spot,.055f);v.Root.Rotation=new(0,v.Heading+.45f,0);
                foreach(var p in neighbours)if(new Vector2(p.Actor.Position.X,p.Actor.Position.Z).DistanceTo(spot)<1.5f)p.Actor.Visible=false;
            }
            foreach(var p in neighbours)if(new Vector2(p.Actor.Position.X,p.Actor.Position.Z).DistanceTo(feet)<2.1f)p.Actor.Visible=false;
            foreach(var o in trafik)if(o.Jenis!=s.show && o.At.DistanceTo(feet)<3.1f){o.Active=false;o.Root.Visible=false;}
            KotaCamera();guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;
            camera.Position=GroundAt(feet,s.eye);camera.Rotation=new(s.pitch,lookYaw+s.turn,0);
        }
        if(frames<3)return;
        using var img=GetViewport().GetTexture().GetImage();
        img.SaveJpg(ReviewFile($"kumuh-{picks[worldShot]:00}.jpg"),.94f);
        frames=0;if(++worldShot==picks.Length){potret=false;GetTree().Quit();}
    }
}
