using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static readonly string[] Plaster=["#d0bd95","#a7b4a5","#8ba8a6","#c58e74","#e1c79e","#a6af83","#b5a796","#9fbab2","#b4a18b","#c7bbb1","#849d9c","#d2ac7c"];
    private static readonly string[] Awnings=["#475e5c","#9b5a3d","#98885b","#44737b","#9e4637","#706044"];
    private static readonly string[] RoofTiles=["#9f5e43","#854832","#9b5639","#796758","#8b9190","#bc7551","#a29985"];
    // Split each roof face at the ridge. A long row house gets parallel
    // slopes even when one side of the parcel follows a dogleg in the lane.
    private static float KotaRoof(Persil h,KAV2RoofSpine spine,Joinery roof,Joinery wingSheet,Joinery wall,float top,string tile,string lime){
        int kind=spine.Kind;var w=spine.Wing;
        float Offset(Vector2 p)=>spine.Offset(p);
        float Height(Vector2 p)=>spine.CoreY(p);
        Vector3 Eave(Vector2 p)=>new(p.X,top+Height(p),p.Y);
        Vector3 Base(Vector2 p)=>new(p.X,top,p.Y);
        Vector2 Cut(Vector2 a,Vector2 b)=>a.Lerp(b,Offset(a)/(Offset(a)-Offset(b)));
        var core=w.Active?w.CoreRing():h.V;
        bool gable=kind is >=1 and <=4;
        var color=new Color(tile);
        void Cover(Vector2[] part){
          var indices=Geometry2D.TriangulatePolygon(part);
          for(int j=0;j<indices.Length;j+=3){
            var tri=new[]{part[indices[j]],part[indices[j+1]],part[indices[j+2]]};
            if(!gable){
                roof.Shape.FlatTri(Eave(tri[0]),Eave(tri[1]),Eave(tri[2]),color);
                continue;
            }
            foreach(int sign in new[]{1,-1}){
                var face=new Vector2[4];int count=0;
                for(int i=0;i<3;i++){
                    var a=tri[i];var b=tri[(i+1)%3];
                    if(sign*Offset(a)>=0)face[count++]=a;
                    if(Offset(a)*Offset(b)<0)face[count++]=Cut(a,b);
                }
                for(int i=2;i<count;i++)
                    roof.Shape.FlatTri(Eave(face[0]),Eave(face[i-1]),Eave(face[i]),sign==1?color:color.Darkened(.09f));
                if(h.Detail && sign==1 && count>=3){
                    var ends=face.Take(count).Where(p=>Abs(Offset(p))<.001f).ToArray();
                    if(ends.Length==2 && ends[0].DistanceTo(ends[1])>.01f)
                        roof.Beam(Eave(ends[0]),Eave(ends[1]),.079f,tile,7);
                }
            }
        }
        }
        var monitor=KAV2LandingVent(h,spine);
        if(monitor.Present){
            foreach(var piece in monitor.Tiles())Cover(piece);
            KAV2BuildDryingMonitor(monitor,spine,top,h.Detail,wingSheet,wall);
        }else Cover(core);
        void Close(Vector2 a,Vector2 b){
            if(a.DistanceTo(b)<.002f)return;
            wall.Shape.FlatQuad(Base(a),Base(b),Eave(b),Eave(a),new(lime));
            if(h.Detail)roof.Beam(Eave(a),Eave(b),.055f,"#564839",5);
            if(kind==0){
                var up=Vector3.Up*.41f;
                wall.Shape.FlatQuad(Eave(a),Eave(b),Eave(b)+up,Eave(a)+up,new(lime));
                if(h.Detail)roof.Beam(Eave(a)+up,Eave(b)+up,.074f,"#9b9584",5);
            }
        }
        if(w.Active)KAV2WingRoof(spine,wingSheet,wall,top,h.Detail,KAFrontTin[(h.Key/19)%KAFrontTin.Length],lime);
        void Segment(Vector2 a,Vector2 b){
            if(w.InShed((a+b)*.5f)){
                var hiA=Base(a)+Vector3.Up*w.ShedY(a);var hiB=Base(b)+Vector3.Up*w.ShedY(b);
                wall.Shape.FlatQuad(Base(a),Base(b),hiB,hiA,new(lime));
                if(h.Detail)wingSheet.Beam(hiA,hiB,.038f,"#807e6c",4);
            }else if(gable && Offset(a)*Offset(b)<0){
                var c=Cut(a,b);Close(a,c);Close(c,b);
            }else Close(a,b);
        }
        for(int i=0;i<h.V.Length;i++){
            var a=h.V[i];var b=h.V[(i+1)%h.V.Length];
            float za=w.Depth(a)-w.Core,zb=w.Depth(b)-w.Core;
            if(w.Active && Min(za,zb)<-.00016f && Max(za,zb)>.00016f){
                var c=a.Lerp(b,za/(za-zb));Segment(a,c);Segment(c,b);
            }else Segment(a,b);
        }
        return spine.Height(h.Centre);
    }
    private void RaiseHouse(Persil h){
        var root=h.Shell=Group("Persil"+h.Key,Vector3.Zero);
        var outer=new Joinery();var roof=new Joinery();var wood=new Joinery();var tin=new Joinery();
        var v=h.V;int seed=h.Key;
        bool detail=h.Detail;
        var accent=Awnings[seed%Awnings.Length];var lime=Plaster[seed%Plaster.Length];
        if(h.Use>=14)lime="#e4d6b1";
        var cap=RoofTiles[(seed/11)%RoofTiles.Length];
        float rise=2.79f+(seed%8)*.067f,baseY=Grade(h.Door)+.078f,top=baseY+rise*h.Floors;
        Vector3 V(Vector2 p,float y)=>new(p.X,y,p.Y);
        outer.Shape.MasonryBaseY=baseY;
        var shape=KAV2FrontFor(h);
        var sideProfiles=detail?KAV2SideProfileFor(h):null;
        var laneBays=KAV2SideBaysFor(h);
        var u=v[0].DirectionTo(v[1]);var n=h.Out;float w=h.Width;
        Vector3 F(float dx,float dy,float dz)=>V(h.Door+u*dx+n*dz,baseY+dy);
        void Panel(Joinery batch,float x,float y,float span,float height,float depth,string color){
            batch.Shape.FlatQuad(F(x-span/2,y,depth),F(x+span/2,y,depth),F(x+span/2,y+height,depth),F(x-span/2,y+height,depth),new(color));
        }
        void Bar(float x,float y,float a,float b,float radius,string color,float depth=.044f)=>
            wood.Beam(F(x,y,depth),F(a,b,depth),radius,color,5);
        var spine=KAV2RoofOf(h);
        var crown=h.Centre;
        bool flat=h.Use==16 || seed%7==0;
        if(flat)cap="#b8ad99";
        var frontageZinc=detail && (shape.Kind!=KAFrontKind.Plain || spine.Wing.Active)?new Joinery():null;
        float roofHeight=KotaRoof(h,spine,roof,frontageZinc??roof,outer,top,cap,lime);
        float opening=h.EntryWidth;
        var serving=KAV2ServingOpening(h);
        var floor=new Joinery();
        var glass=new Joinery();var clothBatch=new Joinery();
        KAV2BuildFront(shape,F,detail,outer,detail?wood:outer,frontageZinc??outer,detail?tin:outer);
        KAV2HatchJoinery(serving,F,wood,floor);
        for(int i=0;i<v.Length;i++){
            Vector2 a=v[i],b=v[(i+1)%v.Length];
            float foot=Min(Grade(a),Grade(b))-.14f;
            var color=new Color(lime).Darkened(i==0?0:.09f);
            outer.Shape.MasonryBody=true;
            KAV2SetupSkyLip(h,shape,outer.Shape,i==0,baseY);
            if(i==0&&detail){
                KAV2PierBand(w,opening,serving,(l,r,y,t)=>Panel(outer,(l+r)*.5f,y,r-l,t-y,0,lime));
                Panel(outer,0,2.25f,w,top-baseY-2.25f,0,lime);
            }else if(i>0 && laneBays[i].Active){
                var q=laneBays[i];
                KAV2SetupSideSkyLip(q,outer.Shape,baseY);
                Vector3 At(float x,float y)=>V(q.At(x,0),baseY+y);
                KAV2BankSideBand(h,q,foot-baseY,top-baseY,(l,r,y,t)=>
                    outer.Shape.FlatQuad(At(l,y),At(r,y),At(r,t),At(l,t),color));
                // The surrounding wall is masonry; the projecting hatch
                // returns and sheet are NOT, even in the shared far mesh.
                outer.Shape.MasonryBody=false;
                outer.Shape.SkyLip=null;
                KAV2BuildLaneBay(h,q,baseY,detail,outer,detail?wood:outer,frontageZinc??(detail?tin:roof),detail?floor:outer);
                KAV2BuildRiceGallery(h,q,baseY,top,detail,detail?wood:outer,frontageZinc??(detail?tin:roof),detail?floor:outer);
                KAV2FitRoofDrain(h,q,baseY,detail,frontageZinc??(detail?tin:roof));
            }else outer.Shape.FlatQuad(V(a,foot),V(b,foot),V(b,top),V(a,top),color);
            outer.Shape.MasonryBody=false;
            outer.Shape.SkyLip=null;
            if(!detail)continue;
            var outward=a.DirectionTo(b).Orthogonal();
            if(i>0){
                var sideWall=sideProfiles![i];
                KAV2SideFlashing(sideWall,outward,frontageZinc??tin);
                if(a.DistanceTo(b)>2.3f){
                    var offset=a.DirectionTo(b).Orthogonal()*.02f;
                    var c=a.Lerp(b,.5f)+offset;
                    var axis=a.DirectionTo(b)*.47f;
                    for(int j=0;j<h.Floors;j++){
                        if((j==0 && laneBays[i].Active) || (j==1 && KAV2RiceGallery(h,laneBays[i])))continue;
                        float sill=baseY+rise*j+1.2f,head=sill+.66f,y=KAV2FreeSill(sill,sideWall.Cover);
                        float clear=head-y;
                        if(clear<.235f)continue;
                        glass.Shape.FlatQuad(V(c-axis,y),V(c+axis,y),V(c+axis,head),V(c-axis,head),new("#474b42"));
                        int bars=Math.Clamp((int)Ceiling(clear/.113f),2,6);
                        for(int k=0;k<bars;k++){
                            float rail=y+.025f+k*(clear-.05f)/(bars-1);
                            wood.Beam(V(c-axis+offset,rail),V(c+axis+offset,rail),.022f,accent,4);
                        }
                    }
                }
            }
            // A low plinth and the floor remain visible under the camera cutaway.
            if(i>0){
                var l=a+outward*.041f;var r=b+outward*.041f;
                floor.Shape.FlatQuad(GroundAt(l),GroundAt(r),GroundAt(r,.226f),GroundAt(l,.226f),new("#88785d"));
                floor.Shape.FlatQuad(GroundAt(l,.226f),GroundAt(r,.226f),GroundAt(b,.26f),GroundAt(a,.26f),new("#b79a78"));
            }
        }
        if(detail){
            var door=new Joinery();
            var leaf=h.Entry=Group("Pintu depan",Vector3.Zero,root);
            Panel(door,0,-.21f,opening,2.46f,.008f,"#453631");
            for(int i=0;i<7;i++)Panel(door,(i-3)*opening/7,0,opening/7-.008f,2.23f,.028f,i%3==0?"#806147":accent);
            door.Beam(F(opening*.32f,.89f,.067f),F(opening*.32f,1.08f,.067f),.026f,"#c2ae7c");
            Place(door,"#ab804d",leaf,.36f,FinishKind.Wood);
            leaf.Visible=!h.Open;
            foreach(int side in new[]{-1,1})
                Bar(side*(opening/2+.023f),0,side*(opening/2+.023f),2.28f,.023f,"#76533d");
            Bar(-opening/2-.04f,2.27f,opening/2+.04f,2.27f,.032f,"#77533a");
            for(int f=0;f<h.Floors;f++){
                float y=f*rise;
                if(f>0)Bar(-w*.5f,y+.17f,w*.5f,y+.17f,.073f,"#78725f",-.012f);
                if(f>0)Bar(-w*.5f,y,w*.5f,y,.09f,"#d9cba8");
                foreach(int side in new[]{-1,1}){
                    float a=w*.30f*side,span=Min(1.41f,w*.306f);
                    if(w<3.15f&&f==0 || w<1.63f || (f==0 && serving.Active && side==serving.Side))continue;
                    Panel(wood,a,y+.89f,span,1.22f,.025f,"#514639");
                    Panel(glass,a,y+.98f,span-.12f,1.04f,.046f,f%2==0?"#3b504f":"#687a75");
                    for(int j=-2;j<=2;j++)Bar(a+span*j*.15f,y+.95f,a+span*j*.15f,y+2.07f,.018f,"#a59378",.069f);
                    Bar(a-span*.55f,y+.91f,a+span*.55f,y+.91f,.046f,"#c9b598");
                }
                KADenseWallUse(h,F,y,f,wood,tin,floor);
                if(f!=1 || shape.Kind is not (KAFrontKind.ZincBay or KAFrontKind.TimberBay or KAFrontKind.ScreenLoggia))
                    KADenseBalcony(h,F,y,f,wood,tin,clothBatch,floor);
            }
            KAExteriorAmbang(h,root,wood,tin,clothBatch,floor,accent,baseY);
            if(seed%4==0&&h.Floors>1){
                var pt=KAV2TankSeat(h,spine,top,tin);
                Spin(tin,pt,"#b87136",(.52f,0),(.54f,.22f),(.54f,.96f),(.31f,1.19f),(0,1.19f));
                tin.Beam(pt,pt+new Vector3(.08f,2.91f,0),.019f,"#534335");
            }
            if(h.Use==16){
                var p=V(crown,top+roofHeight);
                Spin(tin,p,"#577962",(1.09f,0),(1.02f,.49f),(.77f,1.03f),(.23f,1.53f),(0,1.86f));
            }
            StreetTrade(h,root);
            Place(wood,"#d6c5a4",root,.45f,FinishKind.Wood);
            Place(tin,"#c8bcab",root,.32f,FinishKind.Iron);
            if(frontageZinc!=null)Place(frontageZinc,"#c4c6b9",root,.22f,FinishKind.Zinc);
            Place(clothBatch,"#d9c9aa",root,.36f,FinishKind.Fabric);
            Place(glass,"#526d75",root,.26f,FinishKind.Glass);
            Place(floor,"#d9cbb2",root,.39f,FinishKind.Ceramic);
        }
        var finish=h.Use<14 && seed%5==3?FinishKind.Brick:
            seed%4==0?FinishKind.Concrete:FinishKind.Limewash;
        // Age varies by repaired facade, not by building category or resident.
        float wallWear=.08f+((seed/17)%9)*.067f;
        Place(outer,lime,root,wallWear,finish);
        Place(roof,cap,root,.46f,flat?FinishKind.Concrete:seed%7>=5?FinishKind.Zinc:FinishKind.Clay);
    }
}
