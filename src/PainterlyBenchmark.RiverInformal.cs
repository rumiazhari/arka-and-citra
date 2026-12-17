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
    private void InformalBank()
    {
        // All these closed structures sit on the water side of the existing
        // guard. The public towpath, crossings and survey remain untouched.
        var parent=Group("InformalBank",Vector3.Zero,districtRoot);
        for(int side=1;side<=2;side++){
            int serial=0;
            for(float x=-54;x<53;){
                int seed=side*101+serial++;
                float w=2.25f+2.35f*Fr(seed,2,3),d=1.48f+1.68f*Fr(seed,6,4);
                float end=x+w;
                if(end>54)break;
                if(!ClearBridge(x+w/2,w/2+2.0f)){x+=.7f;continue;}
                float edge=side==1?float.MinValue:float.MaxValue;
                for(float u=x;u<end+.2f;u+=.2f)edge=side==1?Max(edge,District.Bank(u,side)):Min(edge,District.Bank(u,side));
                float sideSign=side==1?1f:-1f;
                float front=edge+sideSign*(d+.10f+.36f*Fr(seed,9,5));
                float floor=Low-.10f+.81f*Fr(seed,4,5);
                bool Fits(float z,float start,float width){
                    foreach(float u in new[]{start,start+width*.5f,start+width})
                        if(z>District.Bank(u,2)-(side==1?3.0f:1.35f)||z<District.Bank(u)+(side==2?3.0f:1.35f))return false;
                    return true;
                }
                if(!Fits(front,x,w)){x=end+.3f;continue;}
                float startX=x;
                // Keep the original slot and seed; alter only the fringe of the principal bridge.
                float bridgeDistance=Abs(x+w*.5f-13f);
                if(bridgeDistance>5.5f && bridgeDistance<17.5f){
                    float trim=seed%3==0?Min(.85f,w*.23f):0f;
                    float candidateX=seed%2==0?x+trim:x;
                    float candidateW=w-trim;
                    float candidateFront=front+sideSign*(seed%3==0?.50f:seed%3==1?.16f:0f);
                    if(Fits(candidateFront,candidateX,candidateW)){
                        startX=candidateX;w=candidateW;front=candidateFront;
                        floor+=.38f*(Fr(seed,10,9)-.5f);
                    }
                }
                var n=Group($"Kali-{side}-{serial:00}",new(side==1?startX:startX+w,floor,front),parent);
                if(side==2)n.RotateY(Mathf.Pi);
                bankShacks.Add((n,w,d));
                var frame=new Joinery();var walls=new Joinery();var tin=new Joinery();var roof=new Joinery();var cloth=new Joinery();
                float h=1.94f+.53f*Fr(seed,1,8);
                float drop=floor-District.WaterY+.85f;
                for(int j=0;j<3;j++)for(int k=0;k<2;k++){
                    float xx=.15f+(w-.30f)*j/2,zz=-.18f-k*(d-.36f);
                    float slant=.17f*(Fr(seed,j,k)-.5f);
                    frame.Beam(new(xx, .04f,zz),new(xx+slant,-drop,zz+.12f*(k*2-1)),.052f+.027f*Fr(seed,k,j),Pick(ScrapWood,seed+j+k));
                    frame.Beam(new(xx,-.25f,zz),new(xx+(j==2?-1:1)*w*.32f,-drop*.81f,zz),.045f,Pick(ScrapWood,seed+j+1));
                }
                for(int j=0;j<3;j++)frame.Beam(new(.03f,-.19f,-d*j/2),new(w-.03f,-.19f,-d*j/2),.10f,Pick(ScrapWood,seed+j));
                for(float xx=.085f;xx<w;xx+=.17f)
                    frame.Plank(xx,-.055f,-d/2,.162f,.11f,d+.36f,Pick(ScrapWood,seed+(int)(xx*13)));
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
                walls.Plank(w/2,h/2,-d+.04f,w,h,.07f,Pick(ScrapWood,seed));
                SalvageSkin(n,w,d,h,seed,false);
                // Most roofs are lower than the adjacent permanent houses.
                OrganicRoof(roof,walls,0,0,w,d,h,seed,seed%3);
                if(seed%3!=0)SalvageTarp(n,w,h-.08f,seed);
                // Secondary mismatched roof panels over the river-facing ledge,
                // like a lean-to added after the original shack was built.
                float ledge=.24f+.34f*Fr(seed,3,11);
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
                // A few later additions sit above the first roof. Keep the
                // silhouette visibly staggered, not a repeating gable row.
                if(seed%3==0){
                    float ww=w*(.43f+.22f*Fr(seed,4,8)),dd=d*.64f;
                    float xx=w*.47f,zz=-d*.52f,baseY=h+.37f;
                    float hh=.72f+.68f*Fr(seed,1,7);
                    for(float u=-ww/2+.11f;u<ww/2;u+=.22f){
                        walls.Plank(xx+u,baseY+hh/2,zz+dd/2,.208f,hh,.055f,Pick(ScrapWood,seed+(int)((u+ww)*18)));
                        tin.Plank(xx+u,baseY+hh/2,zz-dd/2,.225f,hh,.055f,Pick(ScrapMetal,seed+(int)((u+ww)*11)));
                    }
                    foreach(float u in new[]{xx-ww/2,xx+ww/2})walls.Plank(u,baseY+hh/2,zz,.065f,hh,dd,Pick(ScrapWood,seed));
                    for(float u=-ww/2-.12f;u<ww/2+.12f;u+=.11f){
                        float y=baseY+hh+.08f+.027f*((int)((u+ww)*10)%2);
                        roof.Shape.FlatQuad(new(xx+u,y+.24f,zz-dd/2-.16f),new(xx+u+.113f,y+.24f,zz-dd/2-.16f),
                            new(xx+u+.113f,y,zz+dd/2+.18f),new(xx+u,y,zz+dd/2+.18f),new Color(Pick(ScrapMetal,seed+(int)((u+ww)*2))));
                    }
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
                Place(roof,"#c8bcab",n,.53f,FinishKind.Zinc);
                Place(cloth,"#e5dfcf",n,.34f,FinishKind.Paint);
                // Collision is confined behind the existing bank guards.
                Solid(n,new(w/2,h/2,-d/2),new(w,h,d));
                var deck=new Joinery();
                deck.Plank(w/2,-.065f,-d/2,w,.13f,d,"#71634d");
                for(int j=0;j<3;j++)for(int k=0;k<2;k++){
                    float u=.15f+(w-.30f)*j/2,z=-.18f-k*(d-.36f);
                    deck.Beam(new(u,-.06f,z),new(u,-drop,z),.060f,Pick(ScrapWood,seed+j+k));
                }
                var deckMesh=Authored(deck.Shape,Vector3.Zero,"#a7997d",n,.54f,FinishKind.Wood);
                deckMesh.Name="AnnexDeck";deckMesh.Visible=false;
                x=end+.055f+.095f*Fr(seed,7,8);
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
            Place(soft,"#e2dfd0",parent,.24f,FinishKind.Paint);
            Place(hard,"#c7c0ab",parent,.39f,FinishKind.Wood);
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
            var bounds=new Aabb(new(-.15f,-.05f,-d-.15f),new(w+.30f,4.6f,d+.70f));
            bool visible=overview||!bounds.IntersectsSegment(n.ToLocal(p+Vector3.Up*.84f),n.ToLocal(p+viewAxis*15));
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
