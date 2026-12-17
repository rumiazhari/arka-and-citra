using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void House(Lot l)
    {
        float w=l.W,d=l.D;
        for(int level=0;level<l.Floors;level++){
            var origin=Group($"Storey{level}",Vector3.Up*(Rise*level),l.Root);
            var slab=Group("Floor",Vector3.Zero,origin);
            var far=Group("Rear",Vector3.Zero,origin);
            var near=Group("Foreground",Vector3.Zero,origin);
            var room=Group("Interior",Vector3.Zero,origin);
            l.Levels.Add((slab,far,near,room));
            bool facing=l.Root.Basis.Z.Dot(new Vector3(1,0,1))>0;
            var front=facing?near:far;
            var back=facing?far:near;
            bool stair=level+1<l.Floors||l.Terrace;
            Floor(l,slab,level);
            var distant=new Joinery(); var close=new Joinery();
            void Wall(Node3D group,float x,float y,float z,float width,float h,float depth){
                (group==far?distant:close).Plank(x,y,z,width,h,depth);
                Solid(group,new(x,y,z),new(width,h,depth));
            }
            Wall(back,w/2,1.5f,-d+.075f,w,3,.15f);
            Wall(facing?far:near,.07f,1.5f,-d/2,.14f,3,d-.3f);
            Wall(facing?near:far,w-.07f,1.5f,-d/2,.14f,3,d-.3f);
            bool shop=level==0 && l.Shop;
            float door=l.Entry(level);
            float half=shop?w*.37f:.63f;
            float a=door-half,b=door+half;
            float left=door>w*.5f?.42f:b+.28f, right=door>w*.5f?a-.28f:w-.42f;
            openings.Add((l,level,a,b,left,right));
            void Panel(float x,float end,float y=0,float top=2.27f){
                if(end-x>.01f)Wall(front,(x+end)/2,(top+y)/2,-.075f,end-x,top-y,.15f);
            }
            var vents=new Joinery();
            Roster(l,front==far?distant:close,vents,front,level);
            Place(vents,l.Style%2==0?"#ded4b6":"#bb906d",front,kind:FinishKind.Concrete);
            if(shop){Panel(0,a);Panel(b,w);}
            else{
                if(door>w*.5f){Panel(0,left);Panel(right,a);Panel(b,w);}
                else{Panel(0,a);Panel(b,left);Panel(right,w);}
                Panel(left,right,0,.84f);
            }
            float exposure=History(l).Exposure*(level==0?1:.74f);
            Place(distant,l.Paint,far,exposure,FinishKind.Limewash);
            Place(close,l.Paint,near,exposure,FinishKind.Limewash);
            if(level==0)Dado(l,front,a,b);
            Facade(l,front,door,half,left,right,shop,level);
            Leader(l,front,level);
            ServiceSide(l,back,facing?near:far,level);
            if(stair)Stairs(room);
            if(stair && level==0)StairCupboard(room);
            Furnish(l,room,level);
            if(level==0)MountBoard(l,front);
        }
        l.Cap=Group("Cover",Vector3.Up*(l.Floors*Rise),l.Root);
        if(!l.Terrace){
            var ceiling=new Joinery();
            for(int i=0;i<8;i++)ceiling.Plank(w*(i+.5f)/8,-.022f,-d/2,w/8-.003f,.04f,d-.04f);
            Place(ceiling,"#bfaf91",l.Cap,kind:FinishKind.Wood);
        }
        if(l.Terrace){
            Floor(l,l.Cap,l.Floors);
            var rim=new Joinery();
            void Edge(float x,float z,float sx,float sz){
                rim.Plank(x,.39f,z,sx,.78f,sz);
                Solid(l.Cap,new(x,.44f,z),new(sx,.88f,sz));
            }
            Edge(w/2,-.07f,w,.14f);Edge(w/2,-d+.07f,w,.14f);
            Edge(.07f,-d/2,.14f,d);Edge(w-.07f,-d/2,.14f,d);
            Place(rim,l.Paint,l.Cap,kind:FinishKind.Limewash);
            Dak(l);
            Tank(l.Cap,w-1,-d+1,.093f);
            RoofUtilities(l);
            WashTrough(l,l.Cap,new(w-.15f,0,-2.63f),true);
            Laundry(l.Cap,new(1.8f,0,-1),new(w-.5f,0,-1.6f));
        }else RoofProfile(l);
        foreach(var plan in homes)
            if(plan.Lot==l)InteriorCeiling(plan);
    }
    // Move only exterior render edges inside the 140/150 mm wall envelope.
    // Keep shared pad boundaries, stair voids, ground foundations and physics exact.
    private static (float x,float z,float width,float depth) RenderPad(
        float x,float z,float width,float depth,float w,float d)
    {
        const float inset=.035f;
        float left=Max(inset,x-width/2),right=Min(w-inset,x+width/2);
        float back=Max(-d+inset,z-depth/2),front=Min(-inset,z+depth/2);
        return ((left+right)/2,(back+front)/2,right-left,front-back);
    }

    private void Floor(Lot l,Node3D node,int level,bool forceTerminalGuard=false)
    {
        float w=l.W,d=l.D;
        var tile=new Joinery();
        void Pad(float x,float z,float width,float depth){
            var pad=level==0?(x,z,width,depth):RenderPad(x,z,width,depth,w,d);
            tile.Plank(pad.x,-.085f,pad.z,pad.width,.17f,pad.depth,"#9b9687");
            if(level>0)Solid(node,new(x,-.085f,z),new(width,.17f,depth));
        }
        if(level==0)Pad(w/2,-d/2,w,d);
        else{
            Pad((w+1.34f)/2,-d/2,w-1.34f,d);
            Pad(.67f,-Start/2,1.34f,Start);
            Pad(.67f,-(d+Start+Run)/2,1.34f,d-Start-Run);
            var rail=new Joinery();
            for(int j=0;j<=7;j++)rail.Plank(1.34f,.45f,-Start-j*.6f,.034f,.9f,.034f);
            rail.Plank(1.34f,.9f,-Start-Run/2,.05f,.06f,Run+.08f);
            // A continuing flight occupies the front of this opening. When
            // the dak is a non-walkable cap, guard the last habitable floor.
            bool last=level==l.Floors || level==l.Floors-1 && (!l.Terrace || forceTerminalGuard);
            if(last){
                rail.Plank(.74f,.9f,-Start,1.2f,.06f,.05f);
                for(int i=0;i<8;i++)rail.Plank(.19f+i*.145f,.45f,-Start,.033f,.9f,.033f);
                Solid(node,new(.74f,.46f,-Start),new(1.2f,.92f,.06f));
            }
            Place(rail,"#594834",node,kind:FinishKind.Wood);
            Solid(node,new(1.34f,.46f,-Start-Run/2),new(.06f,.92f,Run));
        }
        int nx=(int)(w/.46f),nz=(int)(d/.46f);
        for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
            if(level>0 && i*w/nx<1.34f && (j+1)*d/nz>Start && j*d/nz<Start+Run)continue;
            var p=new Vector3(i*w/nx,.008f,-j*d/nz);
            var u=Vector3.Right*(w/nx-.018f); var v=Vector3.Forward*(d/nz-.018f);
            bool band=(i==1||i==nx-2||j==1||j==nz-2)&&l.Style%3!=2;
            tile.Shape.Quad(p,p+u,p+u+v,p+v,Shade(band?"#527571":"#f2ead8",.08f));
        }
        Place(tile,level==l.Floors?"#938f85":l.Style%2==0?"#cfc6b0":"#b9bbab",node,.22f,kind:level==l.Floors?FinishKind.Concrete:FinishKind.Ceramic);
    }

    private void Stairs(Node3D room,float overlap=0)
    {
        var steps=new Joinery();
        for(int j=0;j<18;j++){
            float z=-Start-(j+.5f)*Run/18;
            steps.Plank(.73f,(j+1)*Rise/18-.09f,z,1.16f,.18f,Run/18+.012f,j%2==0?"#eee5ce":"#d4c6ae");
        }
        Place(steps,"#98765c",room,kind:FinishKind.Wood);
        float angle=Atan(Rise/Run);
        Solid(room,new(.73f,Rise/2-.05f,-Start-Run/2),new(1.16f,.08f,Sqrt(Run*Run+Rise*Rise)+overlap),angle);
        var rail=new Joinery();
        for(int i=0;i<=6;i++)rail.Plank(1.28f,.48f+i*.5f,-Start-i*.7f,.04f,.93f,.04f);
        rail.Beam(new(1.28f,.92f,-Start),new(1.28f,3.92f,-Start-Run),.045f);
        Solid(room,new(1.28f,1.92f,-Start-Run/2),new(.065f,.72f,5.16f),angle);
        Place(rail,"#55463b",room,kind:FinishKind.Wood);
    }

    private void Facade(Lot l,Node3D node,float door,float half,float left,float right,bool shop,int level)
    {
        float w=l.W;
        var iron=new Joinery();var trim=new Joinery();var lintel=new Joinery();
        foreach(float x in new[]{door-half,door+half})
        {
            trim.Plank(x,1.12f,-.058f,.084f,2.24f,.19f);
            trim.Plank(x,1.108f,.06f,.123f,2.216f,.054f);
            iron.Plank(x, .125f,.095f,.129f,.25f,.02f);
        }
        trim.Plank(door,2.27f,.025f,half*2+.1f,.11f,.15f);
        if(!shop){
            float leaf=door+(door>w*.5f?1:-1)*(half+.55f);
            trim.Plank(leaf,1.11f,-.208f,1.08f,2.22f,.068f);
            foreach(float y in new[]{.39f,1.21f,1.83f})trim.Plank(leaf,y,-.208f,.89f,.49f,.09f,"#c8b98e");
            iron.Plank(leaf+.4f,1.04f,-.268f,.12f,.05f,.17f);
            Solid(node,new(leaf,1.1f,-.208f),new(1.08f,2.2f,.07f));
            if(level==0)SecureOpening(l,node,left,right);
            float span=right-left,mid=(left+right)*.5f;
            // Mortised panels, runners and a rain sill with projecting drip edge.
            foreach(float edge in new[]{-.47f,.47f})
                trim.Plank(leaf+edge,1.12f,-.253f,.058f,2.18f,.04f);
            foreach(float y in new[]{.72f,1.54f,2.16f})
                trim.Beam(new(leaf-.45f,y,-.26f),new(leaf+.45f,y,-.26f),.028f);
            foreach(float edge in new[]{left,right}){
                trim.Plank(edge,1.55f,-.05f,.086f,1.42f,.216f);
                lintel.Plank(edge,1.55f,.082f,.104f,1.42f,.064f);
            }
            lintel.Plank(mid,2.288f,.078f,span+.18f,.082f,.21f);
            lintel.Plank(mid,.803f,.092f,span+.21f,.077f,.31f);
            trim.Beam(new(left-.08f,.805f,.25f),new(right+.08f,.805f,.25f),.024f);
            if((level+l.Style)%3==1){
                // Partially closed timber jalousies.
                float bay=span*.25f;
                var track=Group("Jalusi",Vector3.Zero,node);
                track.SetMeta("travel",bay);
                track.SetMeta("centre",new Vector3(left+bay/2,1.55f,0));
                shutters.Add(track);
                var blind=new Joinery();
                for(int row=0;row<13;row++){
                    float y=.94f+row*.097f;
                    blind.Shape.Quad(new(left,y,-.16f),new(left+bay,y,-.16f),
                        new(left+bay,y+.11f,-.206f),new(left,y+.11f,-.206f),
                        new Color(row%2==0?"#dbd3b6":"#fff2da"));
                }
                Place(blind,"#bda47f",track,kind:FinishKind.Wood);
            }
            foreach(float y in new[]{.87f,2.24f})trim.Plank(mid,y,0,span+.16f,.096f,.23f);
            for(int i=0;i<=4;i++)trim.Plank(left+span*i/4,1.55f,-.06f,.046f,1.39f,.08f);
            for(int i=0;i<=(int)(span/.15f);i++){
                float x=left+i*.15f;
                iron.Beam(new(x,.89f,.061f),new(x,2.21f,.061f),.012f);
                if(i%2==1 && i*.15f+.15f<=span && l.Style%3!=2){
                    iron.Beam(new(x-.15f,1.48f,.06f),new(x,1.78f,.06f),.014f);
                    iron.Beam(new(x,1.78f,.06f),new(x+.15f,1.48f,.06f),.014f);
                }
            }
            foreach(float y in new[]{1.12f,1.48f,1.97f})iron.Plank(mid,y,.063f,span,.032f,.035f);
            Solid(node,new(mid,1.54f,0),new(span,1.44f,.08f));
            if(l.Style%2==0){
                Pane(l,node,left,right,level);
            }
        }
        lintel.Plank(w/2,2.88f,.044f,w,.14f,.16f);
        foreach(float x in new[]{.116f,w-.116f}){
            lintel.Plank(x,1.42f,.044f,.19f,2.84f,.13f);
            trim.Plank(x,.33f,.086f,.21f,.66f,.14f);
        }
        if(level==0){
            Canopy(l,node,iron);
            if(l.Id=="Kost")LodgingNotice(node);
            if(elapsedDays>=90 && Upkeep(l.Id) is Care.Vacant or Care.Neglected)
                Spall(l,node,l.Style%2==0?.116f:w-.116f,1.24f);
        }else{
            float depth=l.Style%2==0?.88f:.58f;
            float start=Max(.04f,door-1.65f),end=Min(w-.04f,door+2.45f);
            float span=end-start,mid=(end+start)/2;
            Balcony(start,end,depth,iron,lintel);
            RecordProjection(l,"balcony",start,end,0,depth+.03f);
            lintel.Plank(mid,-.08f,depth/2,span,.16f,depth);
            Solid(node,new(mid,-.08f,depth/2),new(span,.16f,depth));
            for(float x=start;x<end;x+=.14f)iron.Plank(x,.46f,depth,.025f,.92f,.025f);
            iron.Plank(mid,.94f,depth,span,.052f,.052f);
            Solid(node,new(mid,.48f,depth),new(span,.96f,.05f));
            foreach(float x in new[]{start,end}){
                iron.Plank(x,.94f,depth/2,.046f,.052f,depth);
                Solid(node,new(x,.48f,depth/2),new(.05f,.96f,depth));
            }
            if(level==1 && l.Style%3!=0)Laundry(node,new(start+.08f,.06f,depth),new(end-.1f,.06f,depth));
        }
        Place(lintel,"#e2d8bc",node);
        Place(iron,"#303f3e",node,kind:FinishKind.Iron); Place(trim,History(l).Trim,node,kind:FinishKind.Wood);
    }
}
