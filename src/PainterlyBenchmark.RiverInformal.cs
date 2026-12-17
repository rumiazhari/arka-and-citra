using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private readonly List<(Node3D root,float w,float d)> bankShacks=new();
    private readonly List<Vector2> floatingRefuse=new();
    private int shoreScraps,alleyScraps,renovatedDense,renovatedRiver;
    private bool ClearBridge(float x,float margin)=>District.Bridges.All(b=>Abs(b.X-x)>b.Width/2+margin);
    // Each run ends at a bridge reserve. Right is the surveyed X boundary,
    // Depth the requested projection, Lift relative to the towpath. Wash decks
    // alternate with deep, built-up bays; the opposite bank is a different block.
    private readonly record struct ShoreBay(float Right,float Depth,int Yaw,float Lift,float Loft=0,bool Pier=false);
    private readonly record struct ShoreRun(int Side,float Left,ShoreBay[] Bays);
    private static readonly ShoreRun[] ShoreRuns=[
        new(1,-54f, [
            new(-50.1f, 3.9f, -6, 0.34f, 1.65f),
            new(-46.9f, 2.1f, 10, 0.16f, Pier:true),
            new(-42.3f, 3.64f, 4, 0.61f, 1.15f),
            new(-39.4f, 2.2f, -5, -0.15f),
            new(-36.6f, 2.5f, -11, 0.18f, 1.38f),
            new(-33.9f, 2.2f, 8, 0.57f),
        ]),
        new(1,-28.1f, [
            new(-24.9f, 1.94f, 10, -0.04f),
            new(-20.7f, 2.9f, 4, 0.6f, 1.82f),
            new(-17.2f, 1.78f, -9, 0.34f, Pier:true),
            new(-14.3f, 2.45f, -4, 0.45f, 1.18f),
            new(-10f, 3.9f, -2, 0.02f),
            new(-7.4f, 2.6f, -6, 0.31f),
            new(-3.8f, 2.4f, -12, 0.65f, 1.74f),
            new(-1.2f, 2f, -8, 0.45f),
            new(3.8f, 4.7f, -4, 0.22f, 1.83f),
            new(6.8f, 3.85f, 7, 0.54f, 1.27f),
            new(9.6f, 1.81f, 4, -0.08f, Pier:true),
        ]),
        new(1,16.4f, [
            new(20.2f, 2.8f, -7, 0.26f, 1.68f),
            new(23.1f, 1.52f, 6, -0.21f, Pier:true),
            new(27.8f, 3.25f, 1, 0.35f, 1.2f),
            new(30.6f, 2.4f, 6, 0.58f),
            new(34.2f, 1.84f, 13, 0.3f, Pier:true),
            new(38.6f, 3.7f, 7, 0.02f, 1.88f),
            new(41.2f, 2.88f, 3, 0.59f),
            new(46.1f, 4.65f, -6, 0.42f, 1.52f),
            new(50.2f, 2.35f, -10, -0.12f, Pier:true),
            new(54f, 3.1f, -8, 0.26f),
        ]),
        new(2,-54f, [
            new(-51.1f, 2.05f, -12, 0.46f),
            new(-46.6f, 4.5f, 4, 0.18f, 1.39f),
            new(-43.2f, 3.7f, 11, 0.65f),
            new(-40.1f, 1.92f, -6, -0.08f, Pier:true),
            new(-36.5f, 3.9f, -5, 0.2f, 1.75f),
            new(-33.9f, 1.76f, 2, 0.49f),
        ]),
        new(2,-28.1f, [
            new(-24.3f, 2.24f, 8, 0.41f, 1.48f),
            new(-21.6f, 1.76f, 5, 0.06f),
            new(-17.9f, 2.86f, -7, 0.54f),
            new(-14.5f, 2.5f, -6, -0.05f, Pier:true),
            new(-9.5f, 3.5f, -3, 0.34f, 1.81f),
            new(-6.5f, 2.08f, -12, 0.58f, 1.33f),
            new(-3.1f, 3.28f, -8, 0.18f),
            new(0.5f, 2.27f, -7, 0.51f, Pier:true),
            new(3.7f, 3.25f, 7, 0.02f),
            new(7.1f, 4.46f, 3, 0.56f, 1.89f),
            new(9.6f, 1.55f, 1, 0.23f),
        ]),
        new(2,16.4f, [
            new(19.1f, 1.84f, -5, 0.02f, Pier:true),
            new(23.7f, 3.44f, -3, 0.56f, 1.7f),
            new(27.5f, 2.77f, 7, 0.32f, 1.12f),
            new(30.7f, 2.47f, 5, -0.09f),
            new(34.8f, 3.22f, -4, 0.47f, 1.85f),
            new(38f, 1.91f, -11, 0.24f, Pier:true),
            new(42.2f, 4.12f, -6, 0.55f),
            new(46f, 4.6f, 4, 0.12f, 1.55f),
            new(49.5f, 3.87f, 8, 0.46f, 1.13f),
            new(54f, 2.56f, -9, 0.04f, Pier:true),
        ]),
    ];

    private readonly record struct ShorePlacement(float W,float D,float Lift,Vector3 Origin,Basis Basis);
    private ShorePlacement PlaceShoreBay(int side,int seed,float left,ShoreBay bay)
    {
        float sign=side==1?1f:-1f;
        float mid=(left+bay.Right)*.5f,span=bay.Right-left;
        float angle=Mathf.DegToRad(bay.Yaw),c=Cos(angle),s=Sin(angle);
        float bank=float.MinValue,limit=float.MaxValue;
        // In this sheared coordinate the rotated front and rear are
        // parallel constants. Sample every bend in the linear survey.
        for(int i=(int)System.MathF.Floor(left);i<=(int)Ceiling(bay.Right);i++){
            float skew=sign*(i-mid)*s/c;
            bank=Max(bank,sign*District.Bank(i,side)+skew+.04f);
            limit=Min(limit,sign*(District.Bank(i)+District.Bank(i,2))*.5f+skew-1.32f);
        }
        float reach=bay.Pier?1.14f:.66f;
        float length=Min(bay.Depth+reach+.22f,(limit-bank)*c);
        float d=length-reach-.22f,w=(span-length*Abs(s))/c-.30f;
        float slack=Max(0,limit-bank-length/c);
        float zMid=sign*(bank+.5f*length/c+Min(slack,.48f)*Fr(seed,7,4));
        float floor=Low+bay.Lift;
        var basis=new Basis(Vector3.Up,angle+(side==1?0f:Mathf.Pi));
        var center=new Vector3(mid,floor,zMid);
        return new(w,d,bay.Lift,center-basis*new Vector3(w/2,0,reach-length/2),basis);
    }

    private ShoreGate[] ShoreHomeGates()
    {
        var gates=new List<ShoreGate>(AuthoredShoreInteriors.Length);
        int serial=0;
        foreach(var run in ShoreRuns){
            float left=run.Left;
            foreach(var bay in run.Bays){
                int seed=run.Side*101+serial++;
                if(ShoreSpec(run.Side,serial) is {} spec){
                    var realized=RealizeShoreBay(bay,spec);
                    gates.Add(new(spec,PlaceShoreBay(run.Side,seed,left,realized)));
                }
                left=bay.Right;
            }
        }
        if(gates.Count!=AuthoredShoreInteriors.Length)
            throw new System.InvalidOperationException("Missing authored playable shore slot");
        return gates.ToArray();
    }

    private void InformalBank()
    {
        var parent=Group("InformalBank",Vector3.Zero,districtRoot);
        int serial=0;
        foreach(var run in ShoreRuns){
            int side=run.Side;
            float left=run.Left;
            foreach(var bay in run.Bays){
                int seed=side*101+serial++;
                var spec=ShoreSpec(side,serial);
                bool pilot=spec!=null;
                var site=PlaceShoreBay(side,seed,left,RealizeShoreBay(bay,spec));
                float w=site.W,d=site.D,floor=site.Origin.Y;
                var n=Group(spec?.Id??$"Kali-{side}-{serial:00}",site.Origin,parent);
                n.Basis=site.Basis;
                left=bay.Right;
                bankShacks.Add((n,w,d));
                var frame=new Joinery();var walls=new Joinery();var tin=new Joinery();var roof=new Joinery();var cloth=new Joinery();
                float h=1.94f+.53f*Fr(seed,1,8);
                if(pilot)h=Max(h,2.24f);
                var cap=pilot?Group("ShoreRoof",Vector3.Zero,n):n;
                var capBoards=pilot?new Joinery():walls;
                var capTin=pilot?new Joinery():tin;
                var capFrame=pilot?new Joinery():frame;
                float drop=floor-District.WaterY+.85f;
                for(int j=0;j<3;j++)for(int k=0;k<2;k++){
                    float xx=.15f+(w-.30f)*j/2,zz=-.18f-k*(d-.36f);
                    float slant=.17f*(Fr(seed,j,k)-.5f);
                    frame.Beam(new(xx, .04f,zz),new(xx+slant,-drop,zz+.12f*(k*2-1)),.052f+.027f*Fr(seed,k,j),Pick(ScrapWood,seed+j+k));
                    frame.Beam(new(xx,-.25f,zz),new(xx+(j==2?-1:1)*w*.32f,-drop*.81f,zz),.045f,Pick(ScrapWood,seed+j+1));
                }
                for(int j=0;j<3;j++)frame.Beam(new(.03f,-.19f,-d*j/2),new(w-.03f,-.19f,-d*j/2),.10f,Pick(ScrapWood,seed+j));
                for(float xx=.085f;xx<w;xx+=.17f)
                    frame.Plank(xx,-.055f,-d/2,.162f,.11f,d+(pilot?0f:.36f),Pick(ScrapWood,seed+(int)(xx*13)));
                float aperture=w*.49f, aw=Min(.87f,w*.31f);
                for(float xx=.04f;xx<w-.03f;){
                    int id=seed+(int)(xx*29);
                    float width=Min(.17f+.23f*Fr(seed,id,1),w-xx);
                    if(Abs(xx+width/2-aperture)>aw/2+.02f){
                        if(id%3==0){
                            for(int j=0;j<4;j++)tin.Plank(xx+(j+.5f)*width/4,h*.5f,.037f+.012f*(j%2),width/4+.003f,h-.10f,.028f,Pick(ScrapMetal,id));
                        }else walls.Plank(xx+width/2,h*.5f,.02f,width-.013f,h-.11f,.061f,Pick(ScrapWood,id));
                    }else{
                        walls.Plank(xx+width/2,.35f,.018f,width-.01f,.67f,.06f,Pick(ScrapWood,id));
                        tin.Plank(xx+width/2,h-.25f,.02f,width-.01f,.47f,.05f,Pick(ScrapMetal,id));
                    }
                    xx+=width;
                }
                // Dark recessed room behind a salvaged timber window.
                walls.Plank(aperture,1.19f,-.20f,aw,1.03f,.06f,"#2b302a");
                foreach(float xx in new[]{aperture-aw/2,aperture+aw/2,.045f,w-.045f})
                    frame.Beam(new(xx,0,.045f),new(xx,h,.045f),.043f,Pick(ScrapWood,seed+1));
                frame.Plank(aperture,.69f,.09f,aw+.10f,.085f,.19f,Pick(ScrapWood,seed+2));
                for(int j=0;j<3;j++)frame.Plank(aperture-aw/2+(j+1)*aw/4,1.20f,.07f,.035f,.95f,.04f,"#7a6950");
                if(!pilot){
                    walls.Plank(w/2,h/2,-d+.04f,w,h,.07f,Pick(ScrapWood,seed));
                    SalvageSkin(n,w,d,h,seed,false);
                }
                // Most roofs are lower than the adjacent permanent houses.
                OrganicRoof(roof,capBoards,0,0,w,d,h,seed,seed%3);
                float ledge=.24f+.34f*Fr(seed,3,11);
                // River-facing runoff from patched roofs. Build into existing
                // batches, clear of the landward stairs and every door sweep.
                if(seed%3!=0){
                    float edge=seed%2==0?.095f:w-.095f;
                    float lip=h-.54f;
                    float Fall(float u)=>lip+.047f*Abs(u-edge)/w;
                    tin.Beam(new(.04f,Fall(.04f),ledge),new(w-.04f,Fall(w-.04f),ledge),.049f,"#626f6b",8);
                    tin.Beam(new(edge,lip,ledge),new(edge,lip-.18f,.12f),.044f,"#768080",8);
                    tin.Beam(new(edge,lip-.18f,.12f),new(edge,-.31f,.12f),.043f,"#75817e",8);
                    tin.Beam(new(edge,-.31f,.12f),new(edge,-.42f,.39f),.043f,"#535f5b",8);
                    for(int band=0;band<3;band++)
                        frame.Plank(edge,.21f+band*.47f,.08f,.105f,.031f,.17f,"#775d47");
                }
                if(seed%3!=0)SalvageTarp(n,w,h-.08f,seed);
                // Secondary mismatched roof panels over the river-facing ledge,
                // like a lean-to added after the original shack was built.
                float start=.03f+.12f*Fr(seed,5,11),stop=w-.05f;
                for(int j=0;j<(int)((stop-start)/.12f);j++){
                    float xx=start+j*.12f;
                    float yy=h-.30f+.10f*Sin(xx*.8f+seed);
                    tin.Shape.FlatQuad(new(xx,yy,.015f),new(xx+.121f,yy+.025f,.015f),
                        new(xx+.121f,yy-.19f,ledge),new(xx,yy-.22f,ledge),
                        new Color(Pick(ScrapMetal,seed+j/8)));
                }
                frame.Beam(new(.06f,h-.53f,.01f),new(.06f,h-.49f,ledge),.033f);
                frame.Beam(new(w-.06f,h-.53f,.01f),new(w-.06f,h-.49f,ledge),.033f);
                for(int j=0;j<4;j++){
                    float xx=.15f+j*(w-.3f)/3;
                    frame.Beam(new(xx,.04f,.32f),new(xx,.81f,.32f),.022f,Pick(ScrapWood,seed+j));
                    frame.Beam(new(xx,.79f,.32f),new(Min(w-.06f,xx+(w-.3f)/3),.75f,.32f),.025f);
                    if(seed%2==0){
                        float hh=.36f+.31f*Fr(seed,j,4);
                        cloth.Shape.FlatQuad(new(xx,.79f,.36f),new(Min(w-.06f,xx+.32f),.77f,.36f),
                          new(Min(w-.06f,xx+.29f),.77f-hh,.39f),new(xx+.02f,.79f-hh,.38f),new Color(Pick(ScrapCloth,seed+j)));
                    }
                }
                // The towpath sees the backs. Salvaged shutters and a projecting
                // lintel break up the otherwise blank boards behind the guard.
                if(!pilot){
                    float sillX=w*(bay.Yaw>0?.36f:.64f),sillW=Min(w*.49f,1.36f);
                    walls.Plank(sillX,1.25f,-d-.032f,sillW,.81f,.055f,"#272c29");
                    foreach(float y in new[]{.83f,1.68f})
                        frame.Plank(sillX,y,-d-.087f,sillW+.14f,.074f,.17f,Pick(ScrapWood,seed+3));
                    for(int k=0;k<=4;k++)
                        frame.Plank(sillX+sillW*(k*.25f-.5f),1.25f,-d-.084f,.044f,.84f,.055f,Pick(ScrapWood,seed+k));
                    if(seed%3!=1)for(int k=0;k<6;k++)
                        tin.Plank(sillX+sillW*.24f,1f+.105f*k,-d-.11f,sillW*.47f,.093f,.047f,Pick(ScrapMetal,seed));
                }

                // Narrow wash platforms turn a shallow bay into an L-shaped
                // frontage. All piles, braces and linen stay inside its envelope.
                if(bay.Pier){
                    float pierWidth=w*.69f,px=bay.Yaw>0?.07f:w-.07f-pierWidth;
                    for(int j=0;j<8;j++)
                        frame.Plank(px+pierWidth/2,-.09f,.23f+.112f*j,pierWidth,.106f,.105f,Pick(ScrapWood,seed+j));
                    foreach(float post in new[]{px+.05f,px+pierWidth-.05f}){
                        frame.Beam(new(post,-drop,1f),new(post,1.44f,1f),.052f,Pick(ScrapWood,seed+1));
                        frame.Beam(new(post,-.73f,.04f),new(post,-.13f,.98f),.05f,Pick(ScrapWood,seed+3));
                    }
                    Vector3 Line(float t)=>new(px+.05f+(pierWidth-.1f)*t,1.39f-.16f*Sin(Mathf.Pi*t),1f);
                    for(int j=0;j<6;j++){
                        var p=Line(j/6f);var q=Line((j+1)/6f);
                        frame.Beam(p,q,.012f,"#443c31");
                        if(j==seed%6)continue;
                        var hem=new Vector3(.018f,-.38f-.42f*Fr(seed,j,6),.09f);
                        cloth.Shape.FlatQuad(p,q,p.Lerp(q,.94f)+hem,p+hem,new Color(Pick(ScrapCloth,seed+j)));
                    }
                }
                // Set the later room off-centre; its sheathing sinks into the
                // original roof instead of floating above a changing pitch.
                if(bay.Loft>0){
                    float ww=w*(.57f+.26f*Fr(seed,4,8)),dd=d*(.63f+.24f*Fr(seed,1,7));
                    float xx=bay.Yaw>0?.06f:w-ww-.06f,zz=seed%2==0?-.07f:-d+dd+.07f;
                    float top=h+.30f+bay.Loft;
                    float bottom=h-.03f,hh=top-bottom;
                    int sheets=(int)Ceiling(ww/.24f);
                    for(int j=0;j<sheets;j++){
                        float u=xx+(j+.5f)*ww/sheets;
                        capBoards.Plank(u,bottom+hh/2,zz,ww/sheets,hh,.052f,Pick(ScrapWood,seed+j));
                        capTin.Plank(u,bottom+hh/2,zz-dd,ww/sheets,hh,.055f,Pick(ScrapMetal,seed+j/2));
                    }
                    foreach(float u in new[]{xx,xx+ww})
                        capBoards.Plank(u,bottom+hh/2,zz-dd/2,.064f,hh,dd,Pick(ScrapWood,seed));
                    foreach(float face in new[]{zz+.056f,zz-dd-.056f}){
                        capBoards.Plank(xx+ww/2,top-.43f,face,ww*.56f,.48f,.065f,"#302e29");
                        capFrame.Plank(xx+ww/2,top-.7f,face,ww*.64f,.067f,.16f,Pick(ScrapWood,seed+1));
                    }
                    OrganicRoof(roof,capBoards,xx,zz,ww,dd,top,seed+41,bay.Yaw<0?2:1);
                }
                if(seed%4!=1){
                    float a=w*.08f,b=w*(.43f+.18f*Fr(seed,3,7));
                    float y=h-.20f;
                    var dye=new Color(seed%3==0?"#285e9d":seed%3==1?"#447eac":"#315276");
                    cloth.Shape.FlatQuad(new(a,y,.065f),new(b,y-.04f,.065f),
                        new(b-.13f,y-.64f,.19f),new(a+.07f,y-.78f,.22f),dye);
                    frame.Beam(new(a,y,.07f),new(b,y-.04f,.07f),.021f);
                }
                Place(frame,"#b1a088",n,.63f,FinishKind.Wood);
                Place(walls,"#c9bba5",n,.48f,FinishKind.Wood);
                Place(tin,"#bbb7a9",n,.60f,FinishKind.Zinc);
                Place(roof,"#c8bcab",cap,.53f,FinishKind.Zinc);
                if(pilot){
                    Place(capBoards,"#c9bba5",cap,.48f,FinishKind.Wood);
                    Place(capTin,"#bbb7a9",cap,.60f,FinishKind.Zinc);
                    Place(capFrame,"#b1a088",cap,.63f,FinishKind.Wood);
                }
                Place(cloth,"#e5dfcf",n,.34f,FinishKind.Paint);
                // Collision is confined behind the existing bank guards.
                if(spec is not null)BuildShoreInterior(n,cap,site,spec,h,seed);
                else Solid(n,new(w/2,h/2,-d/2),new(w,h,d));
                var deck=new Joinery();
                deck.Plank(w/2,-.065f,-d/2,w,.13f,d,"#71634d");
                for(int j=0;j<3;j++)for(int k=0;k<2;k++){
                    float u=.15f+(w-.30f)*j/2,z=-.18f-k*(d-.36f);
                    deck.Beam(new(u,-.06f,z),new(u,-drop,z),.060f,Pick(ScrapWood,seed+j+k));
                }
                var deckMesh=Authored(deck.Shape,Vector3.Zero,"#a7997d",n,.54f,FinishKind.Wood);
                deckMesh.Name="AnnexDeck";deckMesh.Visible=false;
            }
        }
        RiverLitter();
        AlleyLitter();
    }

    private void PlaceStaticScrap(Joinery scraps,Joinery hard,Vector3 p,int seed,float scale)
    {
        float a=Fr(seed,2,4)*Mathf.Tau;
        var u=new Vector3(Cos(a),0,Sin(a))*scale;
        var v=new Vector3(-Sin(a),0,Cos(a))*scale;
        string[] bags=["#d2c7b4","#a9b6bb","#ad5145","#405f86","#a39a5e","#767873","#bbb9ae","#514f43"];
        var col=new Color(Pick(bags,seed));
        switch(seed%7){
            case 0: case 1:
                FilledBag(scraps,p,scale*.93f,scale*.43f,seed);
                break;
            case 2:
                // Crumpled film / sack, not a flat confetti square.
                var q=p+Vector3.Up*(.12f*scale);
                scraps.Shape.FlatTri(p-u*.58f-v*.38f,p+u*.56f-v*.32f,q,col);
                scraps.Shape.FlatTri(p+u*.56f-v*.32f,p+u*.34f+v*.56f,q,col.Darkened(.15f));
                scraps.Shape.FlatTri(p+u*.34f+v*.56f,p-u*.43f+v*.42f,q,col);
                scraps.Shape.FlatTri(p-u*.43f+v*.42f,p-u*.58f-v*.38f,q,col.Darkened(.10f));
                break;
            case 3: // styrofoam and broken packaging
                hard.Plank(p.X,p.Y+scale*.045f,p.Z,scale*.80f,scale*.09f,scale*.48f,"#d7d4c5");break;
            case 4: // driftwood
                hard.Beam(p-u*.85f,p+u*.85f+Vector3.Up*.035f,scale*.11f,Pick(ScrapWood,seed),5);break;
            case 5: // empty bottle and cap
                hard.Beam(p-u*.45f,p+u*.22f,scale*.16f,seed%2==0?"#728b86":"#6f8563",7);
                hard.Beam(p+u*.22f,p+u*.43f,scale*.078f,"#c4c3a9",6);break;
            default: // cardboard / bent metal
                scraps.Shape.FlatQuad(p-u*.55f-v*.33f,p+u*.53f-v*.29f,p+u*.43f+v*.34f+Vector3.Up*.07f,p-u*.5f+v*.38f,col.Darkened(.16f));break;
        }
    }
    private void RiverLitter()
    {
        var parent=Group("StaticRiverRefuse",Vector3.Zero,districtRoot);
        // Batch by reach; dense debris rafts at piers and water margins, sparse
        // isolated pieces in the central current. No spawned physics objects.
        for(int chunk=-7;chunk<7;chunk++){
            var soft=new Joinery();var hard=new Joinery();var muck=new Joinery();
            for(int j=0;j<160;j++){
                int seed=(chunk+7)*1000+j+1;
                float x=chunk*8+Fr(seed,1,7)*8;
                float a=District.Bank(x),b=District.Bank(x,2);
                if(!ClearBridge(x,.95f))continue;
                float t=j%5==0?.2f+.60f*Fr(seed,2,7):j%2==0?.045f+.23f*Fr(seed,2,5):.74f+.22f*Fr(seed,2,5);
                float z=Mathf.Lerp(a,b,t);
                float sc=.14f+.38f*Fr(seed,5,8);
                if(j%17==0)sc+=.23f;
                var p=new Vector3(x,District.WaterY+.035f,z);
                floatingRefuse.Add(new(x,z));PlaceStaticScrap(soft,hard,p,seed,sc);
                if(j%4==0){
                    int side=(j/4)%2+1;
                    float zz=District.Bank(x,side)+(side==1?1:-1)*(.30f+.50f*Fr(seed,3,8));
                    var q=new Vector3(x,District.WaterY+.12f+Fr(seed,8,3)*.25f,zz);
                    PlaceStaticScrap(soft,hard,q,seed+9,.3f+.25f*Fr(seed,4,9));shoreScraps++;
                    muck.Plank(q.X,q.Y-.11f,q.Z,.55f,.11f,.40f,"#534b36");
                    if(j%12==0)hard.Beam(q-Vector3.Right*.46f,q+Vector3.Right*.48f+Vector3.Up*.13f,.045f,"#7e6548",5);
                }
            }
            // Muddy banks catch heaps of film, broken boards and foam. These
            // clusters are hand-directed by bank position, never on crossings.
            for(int i=0;i<4;i++)for(int side=1;side<=2;side++){
                float center=chunk*8+1+i*2;
                if(!ClearBridge(center,2.1f))continue;
                for(int j=0;j<24;j++){
                    int seed=(chunk+7)*10000+i*1000+side*100+j+12;
                    float x=center+(Fr(seed,1,4)-.5f)*1.65f;
                    if(!ClearBridge(x,1.5f))continue;
                    float edge=District.Bank(x,side), off=.17f+Fr(seed,2,5)*.93f;
                    float z=edge+(side==1?1:-1)*off;
                    float y=Mathf.Lerp(Low,District.WaterY,Min(1,off/.78f))+.05f;
                    float hump=.17f*Fr(seed,3,5);
                    PlaceStaticScrap(soft,hard,new(x,y+hump,z),seed,.21f+.28f*Fr(seed,4,6));shoreScraps++;
                    if(j%7==0)muck.Plank(x,y-.07f,z,.30f,.10f,.28f,"#554837");
                }
                if(i%2==0){
                    float z=District.Bank(center,side)+(side==1?1:-1)*.66f;
                    float y=District.WaterY+.16f;
                    // Discarded tyres with a genuine hollow centre.
                    var p=new Vector3(center,y,z);
                    for(int j=0;j<18;j++){
                        float a=Mathf.Tau*j/18,b=Mathf.Tau*(j+1)/18;
                        hard.Beam(p+new Vector3(.27f*Cos(a),.03f,.27f*Sin(a)),p+new Vector3(.27f*Cos(b),.03f,.27f*Sin(b)),.075f,"#333631",7);
                    }
                }
            }
            // Floating rafts just beyond the overhangs, visible from bridges.
            for(int c=0;c<3;c++){
                float center=chunk*8+1.5f+c*2.5f;
                if(!ClearBridge(center,1.65f))continue;
                float t=c%2==0?.30f:.69f;
                for(int j=0;j<20;j++){
                    int seed=(chunk+7)*11000+c*300+j+100;
                    float x=center+(Fr(seed,4,3)-.5f)*1.6f;
                    if(!ClearBridge(x,1.0f))continue;
                    float a=District.Bank(x),b=District.Bank(x,2);
                    float z=Mathf.Lerp(a,b,t+(Fr(seed,2,9)-.5f)*.105f);
                    floatingRefuse.Add(new(x,z));
                    PlaceStaticScrap(soft,hard,new(x,District.WaterY+.038f,z),seed,.20f+.30f*Fr(seed,5,6));
                }
            }
            Place(soft,"#a59e87",parent,.43f,FinishKind.Paint);
            Place(hard,"#a79378",parent,.54f,FinishKind.Wood);
            Place(muck,"#98846b",parent,.68f,FinishKind.Concrete);
        }
    }
    private void AlleyLitter()
    {
        var parent=Group("StaticAlleyRefuse",Vector3.Zero,districtRoot);
        var soft=new Joinery();var hard=new Joinery();
        // Thin, scattered material along wall edges. Large piles stay outside
        // the route envelopes; these low litter meshes are non-solid dressing.
        foreach(var p in DenseSites){
            for(int j=0;j<10;j++){
                int seed=int.Parse(p.Id[3..])*100+j+1;
                float x=p.X+.16f+(p.W-.32f)*Fr(seed,3,2);
                float z=p.Z+.05f+.13f*Fr(seed,7,3);
                if(District.Stairs.Any(f=>Abs(f.Bottom[0]-x)<f.Width/2+.5f&&Abs(f.Bottom[2]-z)<1.4f))continue;
                PlaceStaticScrap(soft,hard,new(x,p.Y+.016f,z),seed,.10f+.13f*Fr(seed,1,9));alleyScraps++;
            }
        }
        // Additional drain-edge scraps in narrow central lanes and irregular
        // improvised cables across them, kept above the walking headroom.
        var lines=new Joinery();
        foreach(var (y,z) in new[]{(Mid,47.65f),(Low,64.63f)}){
            for(int i=0;i<48;i++){
                float x=-54+i*1.95f;
                if(District.Stairs.Any(f=>Abs(f.Bottom[0]-x)<f.Width/2+.55f&&Abs(f.Bottom[2]-z)<2.0f))continue;
                int seed=i+(y==Low?172:86);
                for(int j=0;j<4;j++){
                    float zz=z+.48f*(j%2==0?-1:1);
                    PlaceStaticScrap(soft,hard,new(x+.14f*j,y+.028f,zz),seed*10+j,.14f+.09f*Fr(seed,j,6));alleyScraps++;
                }
                if(i%5==0){
                    Vector3 P(float t)=>new(x+.11f*t,y+3.05f-.22f*Sin(t*Mathf.Pi),z-1.10f+2.20f*t);
                    for(int k=0;k<8;k++)lines.Beam(P(k/8f),P((k+1)/8f),.008f,"#3e3d36");
                }
            }
        }
        Place(lines,"#777267",parent,.58f,FinishKind.Iron);
        Place(soft,"#cfc5b1",parent,.36f,FinishKind.Paint);
        Place(hard,"#b7a78e",parent,.42f,FinishKind.Wood);
    }
    private void InformalCutaway(Vector3 p,bool overview)
    {
        foreach(var (n,w,d) in bankShacks){
            var bounds=new Aabb(new(-.15f,-.05f,-d-.21f),new(w+.30f,5.58f,d+1.32f));
            bool visible=overview||!bounds.IntersectsSegment(n.ToLocal(p+Vector3.Up*.84f),n.ToLocal(p+viewAxis*15));
            if(shoreInteriors.TryGetValue(n.Name.ToString(),out var room)){
                var local=room.Plan.ToLocal(p);
                bool inside=local.X>.07f&&local.X<w-.07f&&local.Z<.07f&&local.Z> -d-.07f&&
                    local.Y>=-.14f&&local.Y<room.WallHeight;
                visible=overview||(!inside&&visible);
                room.Cap.Visible=visible;
                room.RearWall.Visible=visible;
            }
            foreach(var m in n.GetChildren().OfType<MeshInstance3D>())m.Visible=m.Name=="AnnexDeck"?!visible:visible;
        }
    }
    private void CheckInformalBank()
    {
        Expect(renovatedDense==DenseSites.Length&&renovatedRiver==28,"salvage cladding across all 61 expansion buildings");
        Expect(bankShacks.Count>=30&&bankShacks.All(s=>ClearBridge(s.root.GlobalPosition.X+(s.root.Basis.X.X*s.w/2),s.w/2+1.8f)),"waterfront annexes preserve bridge mouths");
        Expect(floatingRefuse.Count>=1400&&floatingRefuse.All(p=>p.Y>District.Bank(p.X)&&p.Y<District.Bank(p.X,2)),"static debris lies within channel");
        Expect(shoreScraps>=300&&alleyScraps>=250,"bank and alley litter coverage");
        GD.Print($"INFORMAL renovated={renovatedDense+renovatedRiver} shacks={bankShacks.Count} floating={floatingRefuse.Count} shore={shoreScraps} alley={alleyScraps}");
    }
}
