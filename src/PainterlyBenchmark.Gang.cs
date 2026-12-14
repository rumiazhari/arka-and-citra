using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Service strips measured along the exposed gable from its street corner.
    // The old party line remains the back of each lock-up. No new room IDs.
    private record Strip(string Id,bool Right,float Start,float End,float Width,float Eave,string Skin);
    private static readonly Strip[] infill=[
        new("Warung",true,.69f,5.86f,.57f,2.52f,"#477574"),
        new("Teras",false,2.67f,4.77f,.83f,2.73f,"#936248"),
        new("Anggrek",true,1.28f,5.56f,.46f,2.44f,"#63776d"),
        new("Kost",true,.64f,2.39f,.31f,2.49f,"#8d604a"),
        new("Kebun",false,1.24f,2.86f,.28f,2.66f,"#4f736e")
    ];
    private void Infill(Lot lot,Node3D side,Strip s)
    {
        float sign=s.Right?1:-1, edge=s.Right?lot.W:0;
        float X(float offset)=>edge+sign*offset;
        float span=s.End-s.Start, z=-(s.Start+s.End)*.5f;
        var wood=new Joinery();var iron=new Joinery();var roof=new Joinery();
        var sill=new Joinery();
        float face=X(s.Width-.04f);
        bool kiosk=s.Id=="Warung";
        float top=s.Eave-.2f;
        // Raised masonry plinth, shutter tracks and framing sockets.
        sill.Plank(X(s.Width/2),.134f,z,s.Width,.268f,span,"#898270");
        int bays=(int)Ceiling(span/1.22f);
        for(int i=0;i<=bays;i++){
            float at=-s.Start-.053f-i*(span-.106f)/bays;
            wood.Plank(face,top/2+.11f,at,.078f,top-.22f,.096f,"#624436");
            wood.Beam(new(edge,s.Eave-.46f,at),new(X(s.Width+.14f),top+.056f,at),.037f,"#76533e");
            iron.Beam(new(edge,s.Eave,at),new(X(s.Width+.22f),top+.053f,at),.031f);
            if(i==bays)continue;
            float width=(span-.106f)/bays,mid=at-width/2;
            bool hatch=kiosk && (i==1||i==2);
            float head=hatch?1.02f:top;
            for(int j=0;j<7;j++){
                float t=mid+(.5f-(j+.5f)/7)*(width-.096f);
                wood.Plank(X(s.Width-.048f),(head+.263f)/2,t,.044f,head-.263f,(width-.096f)/7-.005f,
                    j==i && i%2==0?"#ac895a":s.Skin);
            }
            if(hatch){
                wood.Plank(X(.25f),1.052f,mid,.69f,.068f,width,"#8d6648");
                wood.Plank(X(.044f),1.66f,mid,.061f,1.24f,width,"#372c28");
                for(int k=0;k<5;k++){
                    var p=new Vector3(X(.29f),1.086f,mid-.33f+k*.161f);
                    Spin(iron,p,k%2==0?"#c7a25e":"#b44e31",(0,0),(.064f,0),(.064f,.16f),(.053f,.18f),(0,.18f));
                }
                for(int j=0;j<6;j++)iron.Beam(new(face,1.085f,mid-.39f+j*.156f),new(face,top,mid-.39f+j*.156f),.009f);
            }else{
                foreach(float y in new[]{.49f,top-.21f})wood.Plank(face,y,mid,.081f,.073f,width,"#655042");
                iron.Plank(X(s.Width+.008f),1.18f,mid,.024f,.18f,.034f);
            }
        }
        foreach(float at in new[]{s.Start,s.End})
            wood.Plank(X(s.Width/2),top/2+.119f,-at,s.Width-.014f,top-.24f,.046f,s.Skin);
        wood.Plank(face,top,z,.092f,.111f,span,"#5b4431");
        // Overlapping sheets with a fall toward a half-round collector.
        int flutes=(int)Ceiling((span+.16f)/.057f);
        Vector3 Lip(int j,bool outer)=>new(X(outer?s.Width+.25f:0),
            s.Eave+(outer?-.11f:.039f)+(j%2)*.016f,-s.Start+.08f-j*(span+.16f)/flutes);
        for(int j=0;j<flutes;j++)
            roof.Shape.Quad(Lip(j,false),Lip(j+1,false),Lip(j+1,true),Lip(j,true),
                new Color(j/15==2?"#ca926d":"#b8bbb0"));
        var end=Lip(flutes,true)-Vector3.Up*.049f;
        iron.Beam(Lip(0,true)-Vector3.Up*.031f,end,.052f,"#657572",10);
        iron.Beam(end,new(face,top,-s.End),.038f);
        iron.Beam(new(face,top,-s.End),new(face,.09f,-s.End),.038f);
        Place(sill,"#d0c0a5",side,kind:FinishKind.Concrete);
        Place(wood,"#e2d5b4",side,kind:FinishKind.Wood);
        Place(roof,"#b3b3a7",side,History(lot).Exposure,FinishKind.Zinc);
        Place(iron,"#b9b092",side,kind:FinishKind.Iron);
        Solid(side,new(X(s.Width/2),top/2,z),new(s.Width,top,span));
        RecordProjection(lot,"strip",Min(edge,X(s.Width+.31f)),Max(edge,X(s.Width+.31f)),-s.Start+.08f,-s.End-.08f);
        if(lot.Id=="Teras")LoadingSteps(lot,side);
        UpperService(lot,s);
    }

    // A short external stair serves the raised goods hatch above the lane.
    private void LoadingSteps(Lot lot,Node3D side)
    {
        var steps=new Joinery();
        for(int i=0;i<3;i++){
            float h=(i+1)*.16f;
            steps.Plank(-.42f,h/2,-1.12f-.28f*i,.826f,h,.277f,"#827f71");
            steps.Plank(-.42f,h+.004f,-1.02f-.28f*i,.82f,.008f,.05f,"#c9b584");
        }
        steps.Plank(-.42f,.241f,-2.24f,.83f,.482f,.84f,"#7a7970");
        Solid(side,new(-.42f,.19f,-1.4f),new(.83f,.084f,Sqrt(.84f*.84f+.48f*.48f)),Atan(.48f/.84f));
        Solid(side,new(-.42f,.24f,-2.24f),new(.83f,.48f,.84f));
        RecordProjection(lot,"steps",-.84f,0,-.98f,-2.66f);
        Place(steps,"#b2a58a",side,kind:FinishKind.Concrete);
        var hatch=new Joinery();
        hatch.Plank(-.415f,1.517f,-2.625f,.657f,1.04f,.042f,"#2e3f3d");
        for(int j=0;j<8;j++)hatch.Plank(-.415f,1.08f+j*.123f,-2.59f,.623f,.11f,.038f,"#749082");
        hatch.Plank(-.415f,1,-2.526f,.721f,.07f,.23f,"#9c663f");
        Place(hatch,"#e7d6b8",side,kind:FinishKind.Wood);
    }

    private void UpperService(Lot l,Strip s)
    {
        var mount=l.Levels[l.Floors-1].near;
        float side=s.Right?1:-1;
        float X(float d)=>(s.Right?l.W:0)+side*d;
        var metal=new Joinery();
        // Service bundle along blind spandrel with a drip loop and separate meter tails.
        float h=l.Floors>1?2.43f:2.84f;
        for(int j=0;j<(mobileBudget?2:4);j++){
            Vector3 P(float t)=>new(X(.091f+j*.018f),h+j*.03f-(.11f+j*.017f)*4*t*(1-t),-.16f-t*(l.D-.34f));
            for(int i=0;i<16;i++)metal.Beam(P(i/16f),P((i+1)/16f),.009f,"#302e29");
            foreach(float t in new[]{0,1})metal.Beam(P(t),P(t)-Vector3.Right*side*.15f,.018f);
        }
        metal.Beam(new(X(.09f),h,-.22f),new(X(.09f),1.66f,-.22f),.016f);
        metal.Plank(X(.084f),1.62f,-.22f,.16f,.36f,.264f,"#a49378");
        metal.Plank(X(.17f),1.67f,-.22f,.025f,.113f,.192f,"#35443f");
        if(l.Floors>1 && l.Id!="Kost"){
            // Post-built drying gallery under the upper service run.
            var gallery=new Joinery();
            float offset=-1.36f;
            gallery.Plank(X(.289f),.047f,offset,.58f,.094f,1.83f,"#917557");
            foreach(float dz in new[]{-.86f,.86f}){
                metal.Beam(new(X(.54f),0,offset+dz),new(X(0),-.34f,offset+dz),.036f);
                metal.Beam(new(X(.54f),0,offset+dz),new(X(.54f),1.12f,offset+dz),.026f);
                metal.Beam(new(X(.54f),1.12f,offset+dz),new(X(0),1.12f,offset+dz),.026f);
            }
            for(int j=0;j<13;j++){
                float at=offset-.84f+.14f*j;
                gallery.Plank(X(.548f),.598f,at,.039f,1.014f,.102f,j%5==2?"#a78358":s.Skin);
            }
            metal.Beam(new(X(.54f),1.12f,offset-.9f),new(X(.54f),1.12f,offset+.9f),.031f);
            Place(gallery,"#cfb997",mount,kind:FinishKind.Wood);
            RecordProjection(l,"gallery",Min(X(0),X(.59f)),Max(X(0),X(.59f)),offset-.92f,offset+.92f);
            float z=l.Id=="Anggrek"?-2.92f:-l.D*.48f;
            metal.Plank(X(.214f),1.93f,z,.396f,.55f,.82f,"#d3cfb3");
            foreach(float dz in new[]{-.34f,.34f}){
                metal.Beam(new(X(.41f),1.62f,z+dz),new(X(0),1.62f,z+dz),.04f);
                metal.Beam(new(X(.38f),1.62f,z+dz),new(X(0),1.26f,z+dz),.026f);
            }
            metal.Beam(new(X(.415f),1.93f,z),new(X(.44f),1.93f,z),.23f,"#313b39",18);
            for(int i=-5;i<=5;i++){
                float len=Sqrt(.0529f-i*i*.0016f);
                metal.Plank(X(.444f),1.93f+i*.04f,z,.014f,.011f,2*len,"#acac96");
            }
        }
        Place(metal,"#ded5c4",mount,kind:FinishKind.Iron);
    }

    private void CheckPassages()
    {
        var space=GetWorld3D().DirectSpaceState;
        using var query=new PhysicsShapeQueryParameters3D{Shape=new CapsuleShape3D{Radius=.4f,Height=1.8f},
            Exclude=[walker.GetRid()]};
        foreach(var (x,z,end) in new[]{(5.71f,-1.5f,-8f),(5.63f,2.35f,8.95f),(-12.58f,2.2f,6.8f)}){
            // The western spur serves Kost. The old taper behind both houses
            // is a dead end at the washing court, never a through-route.
            var from=new Vector3(x,.05f,z);
            var goal=new Vector3(x<0?-12.1f:x,.05f,end);
            var path=NavigationServer3D.MapGetPath(GetWorld3D().NavigationMap,from,goal,true);
            Expect(path.Length>=2 && path[0].DistanceTo(from)<.24f && path[^1].DistanceTo(goal)<.24f &&
                path.All(p=>Abs(p.X-x)<.94f),$"local gang route {x} to {end}");
            int hits=0;
            for(int i=0;i<=64;i++){
                float t=i/64f;
                float at=Mathf.Lerp(z,end,t);
                float centre=x<0?-12.58f+.55f*Mathf.SmoothStep(3.2f,7.5f,at):x+.06f*Sin(t*Mathf.Tau);
                query.Transform=new(Basis.Identity,new(centre,.995f,at));
                if(space.IntersectShape(query,1).Count!=0){hits++;GD.Print($"Contact {centre} {at}");}
            }
            Expect(hits==0,$"gang clearance at {x} contacts {hits}/65");
        }
        var steps=lots.Single(l=>l.Id=="Teras");
        var landing=steps.Point(-.42f,.5f,-2.11f);
        var climb=NavigationServer3D.MapGetPath(GetWorld3D().NavigationMap,steps.Point(-.42f,.03f,-.65f),landing,true);
        Expect(climb.Length>=2 && climb[0].Y<.18f && climb[^1].DistanceTo(landing)<.22f,"outside loading stair to raised hatch");
        Expect(infill.All(s=>s.Eave-.2f>2.2f && s.Start>.4f && s.End<lots.Single(l=>l.Id==s.Id).D &&
            (s.End-s.Start)/Ceiling((s.End-s.Start)/1.22f)<=1.22f),"strip headroom and support spacing");
        Expect(extensions.Count(e=>e.name=="strip")==infill.Length,"five surveyed side returns");
    }
}
