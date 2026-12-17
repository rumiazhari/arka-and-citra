using Godot;
using System;
using System.Linq;
using static System.MathF;
using static ArkaAndCitra.RiverCatalogue;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Supply a rigid, Y-up transform at the front-left corner at approach grade.
    // Never creates terrain, paths or simulation cells. Parent must be in the tree.
    public Node3D InstallRiverPlot(Plot p,Node3D parent,Transform3D grade)
    {
        if(!kampung || !parent.IsInsideTree() || !grade.IsFinite() ||
            !grade.Basis.IsEqualApprox(grade.Basis.Orthonormalized()) ||
            !grade.Basis.Y.IsEqualApprox(Vector3.Up) || grade.Basis.Determinant()<0)
            throw new ArgumentException("Expected initialized host and rigid site yaw");
        var assembly=Group(p.Id,Vector3.Zero,parent);
        assembly.Transform=grade;
        var house=Group("Threshold",p.Threshold-Vector3.Right*p.Entry,assembly);
        var l=new Lot(p.Id,house,p.W,p.D,p.Storeys,p.Roof,p.Paint,40+p.Number);
        RiverFoot(l,p);
        if(p.Flight)RiverFlight(l,p);
        for(int i=0;i<p.Storeys;i++){
            var floor=Group($"Level{i}",Vector3.Up*(Rise*i),house);
            var slab=Group("Slab",Vector3.Zero,floor);
            var far=Group("Riverside",Vector3.Zero,floor);
            var near=Group("Lane",Vector3.Zero,floor);
            var room=Group("Room",Vector3.Zero,floor);
            l.Levels.Add((slab,far,near,room));
            if(p.Enterable)Floor(l,slab,i,forceTerminalGuard:p.SealedRoofStairEnd);
            else Box(new(p.W/2,-.087f,-p.D/2),new(p.W-.03f,.17f,p.D-.03f),"#71665a",slab);
            if(i==0)Solid(slab,new(p.W/2,-.085f,-p.D/2),new(p.W,.17f,p.D));
            if(!p.Enterable && i==0)Solid(slab,new(p.W/2,p.Storeys*1.5f,-p.D/2),new(p.W,p.Storeys*3,p.D));
            RiverFace(l,p,near,i);
            RiverBack(l,p,far,i);
            if(i==0 && (p.District==Zone.Bank || !p.Open))SalvageSkin(far,p.W,p.D,3,p.Number+i*31,false);
            if(i==0)SalvageTarp(near,p.W,2.68f,p.Number);
            if(p.PilotMck && i==0)RiverWashInterior(l,p,room);
            else if(p.Open || p.ResidentialInterior){
                if(i<p.Storeys-1)Stairs(room,.092f);
                RiverRoom(l,p,room,i);
            }
        }
        l.Cap=Group("Cap",Vector3.Up*p.Storeys*Rise,house);
        if(p.Roof=="dak"){
            var cast=new Joinery();
            cast.Plank(p.W/2,.018f,-p.D/2,p.W,.119f,p.D);
            foreach(float x in new[]{.074f,p.W-.074f})cast.Plank(x,.35f,-p.D/2,.14f,.66f,p.D);
            foreach(float z in new[]{-.07f,-p.D+.07f})cast.Plank(p.W/2,.35f,z,p.W-.29f,.14f+.52f,.14f);
            Place(cast,"#aba797",l.Cap,kind:FinishKind.Concrete);
            Tank(l.Cap,p.W-1,-p.D+1,.077f);
        }else{
            var sheets=new Joinery();var gable=new Joinery();
            SalvageRoof(sheets,gable,p.W,p.D,0,p.Number+19);
            Place(gable,"#b6a18b",l.Cap,.5f,FinishKind.Wood);
            Place(sheets,"#b9afa1",l.Cap,.6f,FinishKind.Zinc);
            Box(new(p.W/2,-.031f,-p.D/2),new(p.W-.025f,.052f,p.D-.03f),"#856f58",l.Cap);
        }
        foreach(var plan in homes.Where(plan=>plan.Lot==l))InteriorCeiling(plan);
        RiverLife(l,p);
        Shelter(l);
        // Authored salt residue and maintenance variation, independent of district time.
        foreach(var part in house.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()){
            if(part.MaterialOverride is not ShaderMaterial m || m.Shader!=shader)continue;
            bool bank=p.District==Zone.Bank;
            float intensity=p.Trade==Kit.Vacant?.87f:bank?.48f:p.Open?.17f:.32f;
            part.SetInstanceShaderParameter("decay",new Vector4(intensity,bank?.81f:.38f,bank?.28f:0,bank?.35f:.09f));
        }
        riverLots.Add(l);
        renovatedRiver++;
        return assembly;
    }

    private void RiverFoot(Lot l,Plot p)
    {
        var frame=new Joinery();var trim=new Joinery();
        float w=p.W,d=p.D,h=p.Lift,landing=p.Landing;
        var n=l.Root;
        bool stilt=p.District==Zone.Bank;
        if(!stilt)frame.Plank(w/2,-h/2,-d/2,w-.082f,h,d-.09f,"#828278");
        int spans=(int)Ceiling(d/2.5f);
        for(int j=0;j<=spans;j++){
            float z=-.16f-(d-.32f)*j/spans;
            frame.Plank(w/2,-.18f,z,w-.05f,.242f,.24f);
            foreach(float x in new[]{.156f,w/2,w-.156f}){
                frame.Plank(x,-h/2,z,.258f,h+.038f,.257f,"#777568");
                if(stilt)frame.Plank(x,-h+.13f,z,.307f,.26f,.311f,"#4c5549");
            }
        }
        frame.Plank(w/2,-.073f,landing/2,w-.058f,.146f,landing,"#a2947d");
        Solid(n,new(w/2,-h/2,landing/2),new(w-.058f,h,landing));
        for(int i=0;i<p.Risers;i++){
            float y=-.16f*i;
            frame.Plank(p.Entry,y-(h+y)/2,landing+(i+.5f)*.29f,1.48f,h+y,.289f,i==1?"#ada695":"#918d82");
            trim.Plank(p.Entry,y+.003f,landing+(i+1)*.29f-.047f,1.46f,.006f,.058f,i%2==0?"#dbc794":"#a38861");
        }
        Solid(n,new(p.Entry,-h/2-.046f,landing+p.Run/2),new(1.48f,.08f,Sqrt(h*h+p.Run*p.Run)+.092f),Atan(h/p.Run));
        foreach(float x in new[]{.17f,w-.17f}){
            frame.Plank(x,-h/2,landing-.176f,.24f,h,.24f);
            trim.Plank(x,1.171f,landing-.162f,.109f,2.342f,.109f,"#474d43");
            trim.Beam(new(x,1.93f,landing-.162f),new(x,2.342f,.18f),.039f);
        }
        if(p.Risers>2){
            foreach(int sign in new[]{-1,1}){
                float x=p.Entry+sign*.71f;
                Vector3 a=new(x,.871f,landing),b=new(x,.871f-h,landing+p.Run);
                trim.Beam(a,b,.032f);
                foreach(var pt in new[]{a,b})trim.Beam(pt,pt-Vector3.Up*.915f,.024f);
                Solid(n,(a+b)/2-Vector3.Up*.42f,new(.062f,.78f,Sqrt(p.Run*p.Run+h*h)),Atan(h/p.Run));
                float end=sign<0?.11f:w-.11f;
                trim.Beam(a,new(end,.871f,landing),.029f);
                for(float t=.1f;t<Abs(end-x);t+=.155f)
                    trim.Beam(new(x+sign*t,.02f,landing),new(x+sign*t,.87f,landing),.012f);
                Solid(n,new((end+x)/2,.43f,landing),new(Abs(end-x),.86f,.055f));
            }
        }
        Place(frame,"#baafa0",n,kind:FinishKind.Concrete);
        Place(trim,"#aa9475",n,kind:FinishKind.Iron);
    }

    private void RiverFace(Lot l,Plot p,Node3D n,int floor)
    {
        var wall=new Joinery();var trim=new Joinery();var detail=new Joinery();var steel=new Joinery();
        float w=p.W,door=p.Entry,half=floor==0?p.Opening/2:.54f;
        float left=door-half,right=door+half;
        bool passage=p.Open || p.Enterable && floor==0;
        bool reverse=door>w/2;
        float a=reverse?.36f:right+.238f,b=reverse?left-.238f:w-.36f;
        float span=b-a,mid=(a+b)/2;
        void Fill(float start,float end,float bottom=0,float top=2.27f){
            float width=end-start;
            wall.Plank((start+end)/2,(bottom+top)/2,-.075f,width,top-bottom,.15f);
            if(p.Enterable)Solid(n,new((start+end)/2,(bottom+top)/2,-.075f),new(width,top-bottom,.15f));
        }
        if(reverse){Fill(0,a);Fill(b,left);Fill(right,w);}
        else{Fill(0,left);Fill(right,a);Fill(b,w);}
        Fill(a,b,0,.88f);
        Roster(l,wall,detail,n,floor);
        foreach(float x in new[]{left,right,a,b})trim.Plank(x,1.14f,.006f,.084f,2.28f,.174f,"#5b4738");
        trim.Plank(door,2.237f,.02f,half*2+.13f,.092f,.18f);
        trim.Plank(mid,.883f,.061f,span+.16f,.081f,.31f);
        var glass=new Joinery();
        glass.Plank(mid,1.56f,-.112f,span,1.33f,.014f);
        if(p.Enterable)Solid(n,new(mid,1.56f,-.08f),new(span,1.36f,.045f));
        int count=(int)Ceiling(span/.52f);
        for(int j=0;j<count;j++){
            float u=a+(j+.5f)*span/count;
            trim.Plank(u-span/count/2,1.56f,0,.047f,1.31f,.11f);
            if((j+p.Number+floor)%3==0 || p.Trade==Kit.Vacant){
                for(int k=0;k<11;k++)
                    trim.Plank(u,.984f+.116f*k,.068f,span/count-.032f,.09f,.049f,
                        k==3 && p.Trade==Kit.Vacant?"#312e26":p.Number%2==0?"#a38660":"#5d8379");
            }else{
                for(int bar=-1;bar<=1;bar++)
                    steel.Beam(new(u+bar*.117f,.92f,.078f),new(u+bar*.117f,2.27f,.078f),.011f);
                trim.Plank(u,1.83f,.018f,span/count,.04f,.064f);
            }
        }
        if(!passage){
            // Keep old upper balcony shutters on the newly accessible dwelling.
            if(p.Enterable)Solid(n,new(door,1.135f,-.075f),new(half*2,2.27f,.15f));
            int leaves=(int)Ceiling(half*2/.138f);
            for(int k=0;k<leaves;k++)
                trim.Plank(left+(k+.5f)*2*half/leaves,1.1f,-.04f,2*half/leaves-.004f,2.2f,.071f,
                    k==1 && p.Number%3==0?"#9b7852":p.Number%2==0?"#4c655b":"#845238");
            foreach(float y in new[]{.19f,1.01f,1.93f})steel.Plank(door,y,.014f,2*half,.056f,.037f);
            if(p.Trade==Kit.Vacant)trim.Beam(new(left,.48f,.07f),new(right,1.71f,.07f),.065f);
        }
        if(floor==0){
            Dado(l,n,left,right);
            RiverHood(p,n,steel);
        }else{
            float depth=p.Number%2==0?.81f:.62f;
            float x0=Max(.08f,left-.41f),x1=Min(w-.08f,right+(p.Function==Use.Rental?1.93f:.59f));
            Balcony(x0,x1,depth,steel,detail);
            detail.Plank((x0+x1)/2,-.079f,depth/2,x1-x0,.158f,depth);
            Solid(n,new((x0+x1)/2,-.079f,depth/2),new(x1-x0,.158f,depth));
            Solid(n,new((x0+x1)/2,.48f,depth),new(x1-x0,.96f,.062f));
            foreach(float x in new[]{x0,x1})Solid(n,new(x,.48f,depth/2),new(.065f,.96f,depth));
            for(float x=x0+.09f;x<x1;x+=.135f)steel.Plank(x,.49f,depth,.026f,.934f,.024f);
            if((p.Number+floor)%2==0)Laundry(n,new(x0+.05f,.05f,depth),new(x1-.05f,.05f,depth));
        }
        Leader(l,n,floor);
        Place(wall,p.Paint,n,.31f+p.Number%5*.09f,FinishKind.Limewash);
        Place(trim,"#dac399",n,kind:FinishKind.Wood);
        Place(detail,"#c6bb9c",n,kind:FinishKind.Concrete);
        Place(steel,"#62695c",n,kind:FinishKind.Iron);
        Place(glass,p.Open?"#8fa8a2":"#354348",n,kind:p.Open?FinishKind.Pane:FinishKind.Glass);
    }
}
