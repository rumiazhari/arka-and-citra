using Godot;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Component-level massing, not rotated whole apartment blocks.
    // Six building histories, three material traditions. Each record determines
    // how the parent and subsequent addition meet, its roof axis and wall frame.
    private record ShackPlan(string Name,int Mass,int Fabric,int Roof);
    private static readonly ShackPlan[] ShackPlans=[
        new("Board room and lean-to kitchen",0,0,0),new("Plywood room and lean-to store",0,1,1),new("Brick room and bamboo kitchen",0,2,2),
        new("Twin rental rooms",1,0,2),new("Sheet-metal subdivided petak",1,1,0),new("Unfinished brick rental pair",1,2,1),
        new("Reused door corner shelter",2,0,1),new("Bent tin workshop",2,1,2),new("Masonry repair workshop",2,2,0),
        new("Boarded shop with rear store",3,0,0),new("Shuttered market shed",3,1,2),new("Brick kiosk with tarp store",3,2,1),
        new("Timber sleeping loft",4,0,2),new("Sheet loft over old room",4,1,1),new("Brick base with timber loft",4,2,0),
        new("Split household wash shelter",5,0,1),new("Bamboo screened utility shelter",5,1,0),new("Shared masonry washing annex",5,2,2)
    ];
    private readonly HashSet<string> builtShackPlans=new();
    private void DenseDistrict(){
        var parent=Group("OrganicInfill",Vector3.Zero,districtRoot);
        for(int i=0;i<DenseSites.Length;i++){
            var p=DenseSites[i];var plan=ShackPlans[i%ShackPlans.Length];
            var n=Group(p.Id,new(p.X,p.Y,p.Z),parent);
            denseBuildings.Add((p,n)); builtShackPlans.Add(plan.Name);
            float w=p.W,d=p.D;
            float split=w*(.38f+.19f*Fr(i,3,7));
            bool infill=p.Signage.Length==0 && !IsDenseHomeInterior(p.Id);
            // Keep a separate service bay on broad plots. Narrow plots
            // need their full surveyed width for the slider and bedding.
            if(infill)split=w<4.9f?w:Min(w-1.26f,3.48f+1.21f*Fr(i,6,2));
            // Make the frontage center a real wall, while corner recesses are
            // useful for storage and washing. No oversized phantom collider.
            float leftFront=split>w*.5f?0:-(.07f+.23f*Fr(i,1,4));
            float rightFront=split<=w*.5f?0:-(.07f+.26f*Fr(i,3,4));
            float leftDepth=d-.12f-.50f*Fr(i,5,3);
            float rightDepth=d-.12f-.57f*Fr(i,7,6);
            float h=2.03f+.32f*Fr(i,4,5);
            if(infill){
                h=2.26f+.32f*Fr(i,4,5);
                leftDepth=Max(leftDepth,d-.13f);
                leftFront=-Min(.24f*Fr(i,3,6),d-2.82f);
            }
            float h2=plan.Mass==1?h+.03f:h-.20f+.25f*Fr(i,6,8);
            if(plan.Mass==3)h2=h-.30f;
            var boards=new Joinery();var tin=new Joinery();var frame=new Joinery();var brick=new Joinery();var roofs=new Joinery();
            void Room(float x,float z,float ww,float dd,float hh,int seed,int fabric,int roofKind,bool main){
                if(main && (infill || IsDenseHomeInterior(p.Id))){
                    var kitchen=p.Id=="DI-21"
                        ? new DenseKitchenSpec(split,rightFront,w-split,rightDepth+rightFront,h2,i*19+7,(plan.Roof+1)%3)
                        : null;
                    BuildDenseHomeInterior(p.Id,n,x,z,ww,dd,hh,seed,roofKind,kitchen);
                    return;
                }
                if(!main && p.Id=="DI-21")return;
                Solid(n,new(x+ww/2,hh/2,z-dd/2),new(ww,hh,dd));
                frame.Plank(x+ww/2,.06f,z-dd/2,ww,.12f,dd,"#6b5b48");
                foreach(float xx in new[]{x+.05f,x+ww-.05f})
                    foreach(float zz in new[]{z-.04f,z-dd+.04f})frame.Beam(new(xx,.07f,zz),new(xx+.022f,hh,zz),.043f,"#69553d",5);
                void Panel(Vector3 a,Vector3 b,float height,int s,bool front){
                    var delta=b-a;float len=delta.Length();var u=delta.Normalized();
                    Vector3 outwards=new(-u.Z,0,u.X);
                    float door=front?len*(main?.48f:.68f):-4f;
                    for(float at=.025f;at<len-.015f;){
                        float wid=Min(.17f+.31f*Fr(seed,s,(int)(at*50)),len-at);
                        var q=a+u*(at+wid/2);int k=seed+s+(int)(at*43);
                        bool opening=front&&Abs(at+wid/2-door)<(main?.40f:.26f);
                        float bot=.10f,top=height-.04f;
                        // Real masonry base, or a mismatched wooden panel or
                        // corrugated sheet over a light timber frame.
                        if(fabric==2){
                            brick.Shape.FlatQuad(a+u*at+Vector3.Up*.09f,b-(u*(len-at-wid))+Vector3.Up*.09f,
                                a+u*(at+wid)+Vector3.Up*.84f,a+u*at+Vector3.Up*.84f,new Color(k%3==0?"#986c54":"#817164"));
                            bot=.84f;
                        }
                        float lift=opening?.10f:bot;
                        var col=new Color(Pick(fabric==1?ScrapMetal:ScrapWood,k));
                        if(opening)col=new Color("#5c4c3b");
                        if(fabric==1&&!opening){
                            for(int r=0;r<5;r++){
                                Vector3 A=a+u*(at+wid*r/5)+outwards*.018f*(r%2);
                                Vector3 B=a+u*(at+wid*(r+1)/5)+outwards*.018f*((r+1)%2);
                                tin.Shape.FlatQuad(A+Vector3.Up*lift,B+Vector3.Up*lift,B+Vector3.Up*top,A+Vector3.Up*top,col);
                            }
                        }else boards.Shape.FlatQuad(a+u*at+Vector3.Up*lift,a+u*(at+wid-.012f)+Vector3.Up*lift,
                            a+u*(at+wid-.012f)+Vector3.Up*top,a+u*at+Vector3.Up*top,col);
                        at+=wid;
                    }
                    frame.Beam(a+Vector3.Up*.16f,b+Vector3.Up*.16f,.038f,"#6a5540",5);
                    frame.Beam(a+Vector3.Up*(height-.12f),b+Vector3.Up*(height-.12f),.039f,"#92754e",5);
                    if(front){
                        var q=a+u*door+outwards*.055f;
                        frame.Beam(q-u*.43f,q-u*.43f+Vector3.Up*1.91f,.036f,"#a08865",5);
                        frame.Beam(q+u*.43f,q+u*.43f+Vector3.Up*1.91f,.036f,"#73604a",5);
                        frame.Beam(q-u*.43f+Vector3.Up*1.91f,q+u*.43f+Vector3.Up*1.91f,.036f,"#877252",5);
                        var win=a+u*(len*.20f)+outwards*.055f;
                        boards.Plank(win.X,1.34f,win.Z,.48f,.63f,.04f,"#343c35");
                        for(int j=0;j<3;j++)frame.Plank(win.X-.15f+j*.15f,1.34f,win.Z+.025f,.022f,.63f,.03f,"#8b7859");
                    }
                }
                Panel(new(x,0,z),new(x+ww,0,z),hh,1,true);
                Panel(new(x+ww,0,z),new(x+ww,0,z-dd),hh,2,false);
                Panel(new(x+ww,0,z-dd),new(x,0,z-dd),hh,3,false);
                Panel(new(x,0,z-dd),new(x,0,z),hh,4,false);
                OrganicRoof(roofs,boards,x,z,ww,dd,hh,seed,roofKind);
                // The adjacent DI-23 petak unit is not ready yet. Make its
                // original entrance visibly shuttered, rather than a live-looking fake door.
                if(!main && p.Id=="DI-23"){
                    float dx=x+ww*.68f;
                    for(int j=0;j<12;j++)
                        tin.Plank(dx,.13f+j*.142f,z+.025f,.83f,.122f,.067f,j%4==0?"#7c786a":"#5f615a");
                    frame.Plank(dx,.56f,z+.067f,.89f,.091f,.052f,"#7e6851");
                    frame.Beam(new(dx-.44f,.41f,z+.073f),new(dx+.43f,1.57f,z+.073f),.079f,"#8e7254",5);
                }
            }
            Room(0,leftFront,split,leftDepth+leftFront,h,i*19,plan.Fabric,plan.Roof,true);
            if(split<w)Room(split,rightFront,w-split,rightDepth+rightFront,h2,i*19+7,(plan.Fabric+1)%3,(plan.Roof+1)%3,false);
            if(p.Floors>=2 && (plan.Mass==1||plan.Mass==4||i%5==0)){
                // Loft rests on the primary room. It has a smaller mass and
                // independent support beams, never a full-height metal tower.
                float ww=split*.80f,dd=leftDepth*.52f,xx=split*.1f,zz=leftFront-leftDepth*.25f;
                float top=h+1.47f+.39f*Fr(i,9,4);
                boards.Plank(xx+ww/2,(top+h)/2,zz-dd/2,ww,top-h,dd,"#877255");
                foreach(float x in new[]{xx+.05f,xx+ww-.05f})foreach(float z in new[]{zz-.05f,zz-dd+.05f})
                    frame.Beam(new(x,h-.20f,z),new(x,top,z),.047f,"#604b36");
                tin.Plank(xx+ww/2,h+.74f,zz+.035f,ww-.07f,1.23f,.045f,Pick(ScrapMetal,i+2));
                OrganicRoof(roofs,boards,xx,zz,ww,dd,top,i+300,1);
                Solid(n,new(xx+ww/2,(h+top)/2,zz-dd/2),new(ww,top-h,dd));
            }
            // Storage rack/repair bench close to the side, within reserved plot.
            if(p.Signage.Length>0){
                Sign(n,p.Signage,new(w*.48f,1.99f,.06f),Min(.15f,w/p.Signage.Length));
            }
            var tarp=new Joinery();float a=.11f,b=Min(w-.11f,split+.12f),reach=.32f+.20f*Fr(i,4,8);
            bool homePilot=infill || IsDenseHomeInterior(p.Id);
            Vector3 T(float x,float z)=>new(x,p.Id=="DI-21"
                ? h+.035f-.052f*z/reach-.022f*Sin((x-a)/(b-a)*PI)
                : homePilot
                    ? h-.048f-.105f*z/reach-.041f*Sin((x-a)/(b-a)*PI)
                    : h-.12f-.18f*z/reach-.08f*Sin((x-a)/(b-a)*PI),infill?z+leftFront:z);
            for(int k=0;k<8;k++){
                float u=Mathf.Lerp(a,b,k/8f),v=Mathf.Lerp(a,b,(k+1)/8f);
                tarp.Shape.FlatQuad(T(u,0),T(v,0),T(v,reach),T(u,reach),new Color(Pick(ScrapCloth,i)));
            }
            Place(boards,"#b9aa8f",n,.48f,FinishKind.Wood);
            Place(tin,"#b5b0a1",n,.50f,FinishKind.Zinc);
            Place(frame,"#b3a184",n,.47f,FinishKind.Wood);
            Place(brick,"#c1a48b",n,.61f,FinishKind.Concrete);
            Place(roofs,"#bcb2a0",n,.49f,FinishKind.Zinc);
            Place(tarp,"#dbd0b9",n,.29f,FinishKind.Paint);
            // Keep the known cutaway representation, now with rough flooring.
            var cut=Group("CutFootprint",Vector3.Zero,n);
            // Both halves of DI-21 now have real floors and standing collision.
            if(p.Id=="DI-21" || split==w){cut.Visible=false;renovatedDense++;continue;}
            var cm=new Joinery();
            // The real home already has floor and a partial-wall cue.
            // Keep the abstract outline for its existing sealed kitchen wing only.
            float cutLeft=homePilot?split:0f, cutW=w-cutLeft,cutMid=(cutLeft+w)/2;
            cm.Plank(cutMid,.022f,-d/2,cutW-.04f,.044f,d-.04f,"#79684f");
            foreach(float x in new[]{cutLeft+.085f,w-.085f})cm.Plank(x,.20f,-d/2,.17f,.40f,d,"#9d8769");
            foreach(float z in new[]{-.085f,-d+.085f})cm.Plank(cutMid,.20f,z,cutW-.34f,.40f,.17f,"#9d8769");
            if(!homePilot)cm.Plank(split,.15f,-d/2,.10f,.30f,d-.3f,"#725c43");
            for(float x=cutLeft+.18f;x<w;x+=.24f)cm.Plank(x,.051f,-d/2,.021f,.006f,d-.3f,"#584b38");
            Place(cm,"#a99a80",cut,.45f,FinishKind.Wood);cut.Visible=false;
            foreach(var m in cut.GetChildren().OfType<MeshInstance3D>())m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            renovatedDense++;
        }
        DenseGround();
    }
    private void OrganicRoof(Joinery roof,Joinery walls,float x,float z,float w,float d,float h,int seed,int kind){
        float ridge=.38f+.23f*Fr(seed,1,9);
        float H(float u,float v)=>h+.08f+(kind==0?.54f*(1-Abs((v+d*ridge)/(v>-d*ridge?d*ridge:d*(1-ridge)))):kind==1?.45f*(v+d)/d:.54f*(1-Abs(2*u/w-1)))+.055f*Sin(u*2.4f+seed);
        Vector3 P(float u,float v)=>new(x+u,H(Mathf.Clamp(u,0,w),Mathf.Clamp(v,-d,0)),z+v);
        int nx=System.Math.Max(4,(int)Ceiling(w/.095f));
        int nz=kind==0?2:1;
        for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
            float a=-.035f+(w+.07f)*i/nx,b=-.035f+(w+.07f)*(i+1)/nx;
            float c=j==0?-d-.08f:-d*ridge,e=nz==1||j==1?.07f:-d*ridge;
            // Sheet replacement happens in contiguous runs, with occasional
            // clean galvanised ridges and older red primer showing at the eave.
            int sheet=i/7;
            var col=new Color((seed%7) switch {
                0 or 4=>sheet%5==2?"#8c9998":"#a5afab",
                2=>sheet%4==1?"#795447":"#996452",
                5=>sheet%3==0?"#687878":"#728489",
                _=>Pick(ScrapMetal,seed+sheet+j*3)
            });
            var lift=Vector3.Up*(.012f*(i%2)+.013f*Fr(seed,i/7,j));
            roof.Shape.FlatQuad(P(a,c)+lift,P(b,c)+Vector3.Up*.008f,P(b,e)+Vector3.Up*.008f,P(a,e)+lift,col);
        }
        foreach(float v in new[]{0f,-d})for(int i=0;i<12;i++){
            float a=w*i/12,b=w*(i+1)/12;
            walls.Shape.FlatQuad(new(x+a,h,z+v),new(x+b,h,z+v),P(b,v),P(a,v),new Color(Pick(ScrapWood,seed+i/3)));
        }
        foreach(float u in new[]{0f,w})for(int i=0;i<12;i++){
            float a=-d*i/12,b=-d*(i+1)/12;
            walls.Shape.FlatQuad(new(x+u,h,z+a),new(x+u,h,z+b),P(u,b),P(u,a),new Color(Pick(ScrapWood,seed+i/3)));
        }
    }
}


