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
    private static float KotaRoof(Persil h,Joinery roof,Joinery wall,float top,string tile,string lime){
        int kind=h.Use==16?0:h.Key%7;
        var normal=kind is 1 or 2?h.Out.Orthogonal():h.Out;
        float lo=h.V.Min(v=>normal.Dot(v-h.Centre));
        float hi=h.V.Max(v=>normal.Dot(v-h.Centre));
        float ridge=(lo+hi)*.5f;
        float pitch=kind==0?0:Min(.38f,2.9f/Max(.1f,hi-lo));
        float Offset(Vector2 p)=>normal.Dot(p-h.Centre)-ridge;
        float Height(Vector2 p)=>.045f+pitch*(kind is 5 or 6
            ?(hi-normal.Dot(p-h.Centre))*.5f:(hi-lo)*.5f-Abs(Offset(p)));
        Vector3 Eave(Vector2 p)=>new(p.X,top+Height(p),p.Y);
        Vector3 Base(Vector2 p)=>new(p.X,top,p.Y);
        Vector2 Cut(Vector2 a,Vector2 b)=>a.Lerp(b,Offset(a)/(Offset(a)-Offset(b)));
        var indices=Geometry2D.TriangulatePolygon(h.V);
        bool gable=kind is >=1 and <=4;
        var color=new Color(tile);
        for(int j=0;j<indices.Length;j+=3){
            var tri=new[]{h.V[indices[j]],h.V[indices[j+1]],h.V[indices[j+2]]};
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
        void Close(Vector2 a,Vector2 b){
            if(a.DistanceTo(b)<.002f)return;
            wall.Shape.FlatQuad(Base(a),Base(b),Eave(b),Eave(a),new(lime));
            if(!h.Detail)return;
            roof.Beam(Eave(a),Eave(b),.055f,"#564839",5);
            if(kind==0){
                var up=Vector3.Up*.41f;
                wall.Shape.FlatQuad(Eave(a),Eave(b),Eave(b)+up,Eave(a)+up,new(lime));
                roof.Beam(Eave(a)+up,Eave(b)+up,.074f,"#9b9584",5);
            }
        }
        for(int i=0;i<h.V.Length;i++){
            var a=h.V[i];var b=h.V[(i+1)%h.V.Length];
            if(gable && Offset(a)*Offset(b)<0){
                var c=Cut(a,b);Close(a,c);Close(c,b);
            }else Close(a,b);
        }
        return Height(h.Centre);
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
        var u=v[0].DirectionTo(v[1]);var n=h.Out;float w=h.Width;
        Vector3 F(float dx,float dy,float dz)=>V(h.Door+u*dx+n*dz,baseY+dy);
        void Panel(Joinery batch,float x,float y,float span,float height,float depth,string color){
            batch.Shape.FlatQuad(F(x-span/2,y,depth),F(x+span/2,y,depth),F(x+span/2,y+height,depth),F(x-span/2,y+height,depth),new(color));
        }
        void Bar(float x,float y,float a,float b,float radius,string color,float depth=.044f)=>
            wood.Beam(F(x,y,depth),F(a,b,depth),radius,color,5);
        var crown=h.Centre;
        bool flat=h.Use==16 || seed%7==0;
        if(flat)cap="#b8ad99";
        float roofHeight=KotaRoof(h,roof,outer,top,cap,lime);
        var inside=h.Inside=Group("Ambang",Vector3.Zero);
        var room=new Joinery();var floor=new Joinery();
        var glass=new Joinery();var clothBatch=new Joinery();
        for(int i=0;i<v.Length;i++){
            Vector2 a=v[i],b=v[(i+1)%v.Length];
            float foot=Min(Grade(a),Grade(b))-.14f;
            var color=new Color(lime).Darkened(i==0?0:.09f);
            if(i==0&&h.Open){
                Panel(outer,-(w+1.24f)/4,-.24f,(w-1.24f)/2,2.49f,0,lime);
                Panel(outer,(w+1.24f)/4,-.24f,(w-1.24f)/2,2.49f,0,lime);
                Panel(outer,0,2.25f,w,top-baseY-2.25f,0,lime);
            }else outer.Shape.FlatQuad(V(a,foot),V(b,foot),V(b,top),V(a,top),color);
            if(!detail)continue;
            var outward=a.DirectionTo(b).Orthogonal();
            if(i>0){
                if(a.DistanceTo(b)>2.3f){
                    var offset=a.DirectionTo(b).Orthogonal()*.02f;
                    var c=a.Lerp(b,.5f)+offset;
                    var axis=a.DirectionTo(b)*.47f;
                    for(int j=0;j<h.Floors;j++){
                        float y=baseY+rise*j+1.2f;
                        glass.Shape.FlatQuad(V(c-axis,y),V(c+axis,y),V(c+axis,y+.66f),V(c-axis,y+.66f),new("#474b42"));
                        for(int k=0;k<6;k++)wood.Beam(V(c-axis+offset,y+.112f*k),V(c+axis+offset,y+.112f*k),.027f,accent,4);
                    }
                }
            }
            // A low plinth and the floor remain visible under the camera cutaway.
            if(i>0 || !h.Open){
                var l=a+outward*.015f;var r=b+outward*.015f;
                floor.Shape.FlatQuad(GroundAt(l),GroundAt(r),GroundAt(r,.26f),GroundAt(l,.26f),new("#88785d"));
                floor.Shape.FlatQuad(GroundAt(l,.26f),GroundAt(r,.26f),GroundAt(b,.26f),GroundAt(a,.26f),new("#b79a78"));
            }
            if(i>0)room.Beam(GroundAt(a,.125f),GroundAt(b,.125f),.061f,"#765b44",4);
        }
        if(detail){
            var triangles=Geometry2D.TriangulatePolygon(v);
            for(int i=0;i<triangles.Length;i+=3){
                Vector3 FloorAt(int j)=>GroundAt(v[triangles[i+j]],.062f);
                floor.Shape.FlatTri(FloorAt(0),FloorAt(1),FloorAt(2),new(seed%2==0?"#c9b895":"#979886"));
            }
            if(!h.Open){
                Panel(wood,0,0,Min(1.26f,w*.8f),2.23f,.022f,"#4e4034");
                for(int i=0;i<7;i++){
                    float unit=Min(1.14f,w*.73f)/7;
                    Panel(wood,(i-3)*unit,.04f,unit-.007f,2.1f,.034f,i%3==0?"#806147":accent);
                }
                Bar(.32f,.89f,.32f,1.08f,.026f,"#c2ae7c",.075f);
            }
            if(w>1.65f){
                foreach(int side in new[]{-1,1})Bar(side*.64f,0,side*.64f,2.28f,.052f,"#76533d");
                Bar(-.71f,2.25f,.71f,2.25f,.059f,"#77533a");
            }
            for(int f=0;f<h.Floors;f++){
                float y=f*rise;
                Bar(-w*.5f,y+.17f,w*.5f,y+.17f,.073f,"#78725f",-.012f);
                if(f>0)Bar(-w*.5f,y,w*.5f,y,.09f,"#d9cba8");
                foreach(int side in new[]{-1,1}){
                    float a=w*.30f*side,span=Min(1.41f,w*.306f);
                    if(w<3.15f&&f==0 || w<1.63f)continue;
                    Panel(wood,a,y+.89f,span,1.22f,.025f,"#514639");
                    Panel(glass,a,y+.98f,span-.12f,1.04f,.046f,f%2==0?"#3b504f":"#687a75");
                    for(int j=-2;j<=2;j++)Bar(a+span*j*.15f,y+.95f,a+span*j*.15f,y+2.07f,.018f,"#a59378",.069f);
                    Bar(a-span*.55f,y+.91f,a+span*.55f,y+.91f,.046f,"#c9b598");
                }
                if(f>0&&seed%3!=0&&w>2.6f){
                    float b=Min(w*.45f,2.4f);
                    wood.Shape.FlatQuad(F(-b,y,0),F(b,y,0),F(b,y,.55f),F(-b,y,.55f),new("#78604b"));
                    Bar(-b,y+.89f,b,y+.89f,.036f,"#615349",.55f);
                    for(float x=-b;x<=b;x+=.24f)Bar(x,y,x,y+.89f,.021f,"#745946",.54f);
                    for(int j=0;j<3;j++)Panel(clothBatch,-b+.43f+j*.67f,y+.24f,.54f,.68f,.57f,Pick(ScrapCloth,seed+j));
                }
            }
            if(w>1.86f){
                float b=Min(w*.46f,3.45f),reach=h.Use>0?1.07f:.48f;
                for(int k=0;k<12;k++){
                    float a=-b+k*b/6,r=a+b/6;
                    var cloth=new Color(k%3==0&&h.Use>0?"#e3c999":accent);
                    clothBatch.Shape.FlatQuad(F(a,2.75f,0),F(r,2.75f,0),F(r,2.42f,reach),F(a,2.42f,reach),cloth);
                    Panel(clothBatch,(a+r)/2,2.31f,b/6,.12f,reach,cloth.ToHtml(false));
                }
                foreach(int side in new[]{-1,1})wood.Beam(F(side*b,2.11f,0),F(side*b,2.43f,reach),.023f,"#75634a");
                if(h.Use>0){
                    var anchor=Group("Papan",F(0,2.66f,reach+.03f),root);
                    anchor.Rotation=new(0,Atan2(n.X,n.Y),0);
                    Panel(wood,0,2.43f,2*b,.48f,reach+.018f,"#493a32");
                    Sign(anchor,Toko[h.Use],new(0,0,.02f),Min(.285f,b*2.6f/Toko[h.Use].Length));
                }
            }
            if(seed%4==0&&h.Floors>1){
                var pt=V(crown,top+roofHeight);
                Spin(tin,pt,"#b87136",(.52f,0),(.54f,.22f),(.54f,.96f),(.31f,1.19f),(0,1.19f));
                tin.Beam(pt,pt+new Vector3(.08f,2.91f,0),.019f,"#534335");
            }
            if(h.Use==16){
                var p=V(crown,top+roofHeight);
                Spin(tin,p,"#577962",(1.09f,0),(1.02f,.49f),(.77f,1.03f),(.23f,1.53f),(0,1.86f));
            }
            StreetTrade(h,root);
            FitPersil(h,room);
            Place(room,"#d7c6a2",inside,.44f,FinishKind.Wood);
            Place(wood,"#d6c5a4",root,.45f,FinishKind.Wood);
            Place(tin,"#c8bcab",root,.32f,FinishKind.Iron);
            Place(clothBatch,"#d9c9aa",root,.36f,FinishKind.Fabric);
            Place(glass,"#526d75",root,.26f,FinishKind.Glass);
            Place(floor,"#d9cbb2",inside,.39f,FinishKind.Ceramic);
        }
        var finish=h.Use<14 && seed%5==3?FinishKind.Brick:
            seed%4==0?FinishKind.Concrete:FinishKind.Limewash;
        Place(outer,lime,root,.24f,finish);
        Place(roof,cap,root,.46f,flat?FinishKind.Concrete:seed%7>=5?FinishKind.Zinc:FinishKind.Clay);
    }
    private void FitPersil(Persil h,Joinery j){
        Vector2 u=h.V[0].DirectionTo(h.V[1]),n=h.Out;
        float depth=-(h.Centre-h.Door).Dot(n);
        if(depth<.92f)return;
        void Table(Vector2 centre,float w,float d,float y,string color){
            Vector3 P(float x,float z,float dy)=>GroundAt(centre+u*x+n*z,dy);
            j.Shape.FlatQuad(P(-w,-d,y),P(w,-d,y),P(w,d,y),P(-w,d,y),new(color));
            foreach(int side in new[]{-1,1}){
                j.Shape.FlatQuad(P(-w,side*d,y),P(w,side*d,y),P(w,side*d,.08f),P(-w,side*d,.08f),new("#7b5d45"));
                j.Shape.FlatQuad(P(side*w,-d,y),P(side*w,d,y),P(side*w,d,.08f),P(side*w,-d,.08f),new("#8c6c4c"));
            }
        }
        bool Fits(Vector2 c,float w,float d)=>new[]{c-u*w-n*d,c+u*w-n*d,c+u*w+n*d,c-u*w+n*d}.All(p=>Geometry2D.IsPointInPolygon(p,h.V));
        float offset=Min(1.42f,h.Width*.28f);
        var bed=h.Centre-u*offset;
        if(Fits(bed,.52f,.99f)){
            Table(bed,.5f,.97f,h.Use==0?.46f:.96f,h.Use==0?"#d6b987":"#af865e");
            if(h.Use==0){
                var p=GroundAt(bed-n*.66f,.52f);
                var axis=new Vector3(u.X,0,u.Y);j.Beam(p-axis*.31f,p+axis*.31f,.12f,"#e1d3af");
            }else for(int k=-2;k<=2;k++)
                Spin(j,GroundAt(bed+n*(k*.32f),.96f),Awnings[(h.Key+k+6)%6],(.115f,0),(.13f,.2f),(.07f,.26f),(0,.26f));
        }
        var desk=h.Centre+u*offset;
        if(Fits(desk,.42f,.61f)){
            Table(desk,.39f,.58f,.81f,"#a07d57");
            Spin(j,GroundAt(desk,.81f),"#507976",(.12f,0),(.14f,.2f),(.07f,.24f),(0,.24f));
        }
    }
}
