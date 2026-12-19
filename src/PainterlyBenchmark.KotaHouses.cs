using Godot;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static readonly string[] Plaster=["#d0bd95","#a7b4a5","#8ba8a6","#c58e74","#e1c79e","#a6af83","#b5a796","#9fbab2","#b4a18b","#c7bbb1","#849d9c","#d2ac7c"];
    private static readonly string[] Awnings=["#475e5c","#9b5a3d","#98885b","#44737b","#9e4637","#706044"];
    private static readonly string[] RoofTiles=["#9f5e43","#854832","#9b5639","#796758","#8b9190","#bc7551","#a29985"];

    private enum RoofForm { Dak, Pelana, Limasan, Seng }

    private static RoofForm ParcelRoof(Persil h){
        if(h.Use==16 || h.Use>0 && h.Floors>1 && h.Key%3==0)return RoofForm.Dak;
        if(h.Use>=14)return RoofForm.Limasan;
        if(h.Key%11==0)return RoofForm.Dak;
        if(h.Key%10 < (h.Flood?6:3))return RoofForm.Seng;
        return h.Width>4.25f && h.Key%3!=1?RoofForm.Limasan:RoofForm.Pelana;
    }

    // Local +Z faces the lane. Each surveyed L or T has a rectangular
    // street block and a single narrower service wing behind it.
    private static void KotaRoof(Persil h,Joinery roof,Joinery walls,
        Joinery sheets,RoofForm form,string tile,string lime){
        var axis=h.Out.Orthogonal();
        float Depth(Vector2 p)=>(h.Door-p).Dot(h.Out);
        float depth=h.V.Skip(2).Min(Depth);
        float back=h.V.Max(Depth);
        float half=h.Width/2,top=h.Rise*h.Floors;
        var tint=new Color(tile);
        Vector3 P(float x,float z,float y=0)=>new(x,top+y,z);
        var a=P(-half,0);var b=P(half,0);
        var c=P(half,-depth);var d=P(-half,-depth);
        float ridgeHeight=0;
        var centre=P(0,-depth/2);
        void Cap(Vector3 left,Vector3 right){
            if(h.Detail)roof.Beam(left,right,.053f,"#704c3c",5);
        }
        if(form==RoofForm.Dak){
            roof.Shape.FlatQuad(a,b,c,d,tint);
            var lift=Vector3.Up*(h.Use==16?.64f:.37f);
            void Parapet(Vector3 l,Vector3 r){
                walls.Shape.FlatQuad(l,r,r+lift,l+lift,new(lime));
                Cap(l+lift,r+lift);
            }
            Parapet(a,b);Parapet(b,c);Parapet(c,d);Parapet(d,a);
        }else if(form==RoofForm.Seng){
            // Drain towards the street gutter, closing the high rear edge.
            float slope=Min(.96f,.125f*depth);
            var high=Vector3.Up*slope;
            roof.Shape.FlatQuad(a,b,c+high,d+high,tint);
            walls.Shape.FlatTri(b,c,c+high,new(lime));
            walls.Shape.FlatTri(a,d,d+high,new(lime));
            walls.Shape.FlatQuad(c,d,d+high,c+high,new(lime));
            Cap(c+high,d+high);
            ridgeHeight=slope/2;
        }else{
            bool hip=form==RoofForm.Limasan;
            bool along=depth>h.Width;
            float run=Min(half,depth/2);
            float inset=hip?run*.83f:0;
            ridgeHeight=Min(1.74f,run*(hip?.55f:.43f));
            var peak=centre+Vector3.Up*ridgeHeight;
            var shift=along?Vector3.Back*(depth/2-inset):Vector3.Right*(half-inset);
            var left=peak-shift;var right=peak+shift;
            if(along)(a,b,c,d)=(d,a,b,c);
            roof.Shape.FlatQuad(a,b,right,left,tint);
            roof.Shape.FlatQuad(c,d,left,right,tint.Darkened(.09f));
            var ends=hip?roof:walls;
            var endColor=hip?tint.Darkened(.16f):new Color(lime);
            ends.Shape.FlatTri(b,c,right,endColor);
            ends.Shape.FlatTri(d,a,left,endColor);
            Cap(left,right);
            if(hip){Cap(a,left);Cap(b,right);Cap(c,right);Cap(d,left);}
        }
        if(h.Detail && form!=RoofForm.Dak){
            // The exposed street eave follows the pitch, even on a gable end.
            float reach=Min(.28f,.27f*Max(1,h.RoadWidth));
            void Eave(Vector3 l,Vector3 r,float drop){
                var lip=new Vector3(0,-drop,reach);
                roof.Shape.FlatQuad(l,r,r+lip,l+lip,tint);
                sheets.Beam(l+lip,r+lip,.048f,"#67594e",5);
            }
            if(form==RoofForm.Pelana && depth>h.Width){
                var peak=P(0,0,ridgeHeight);
                Eave(P(-half,0),peak,0);Eave(peak,P(half,0),0);
            }else Eave(P(-half,0),P(half,0),reach*(form==RoofForm.Seng?.125f:.45f));
        }
        if(back-depth>.1f){
            var rear=h.V.Where(p=>Depth(p)>back-.002f).Select(p=>(p-h.Door).Dot(axis)).ToArray();
            float l=rear.Min(),r=rear.Max();
            var join=Vector3.Up*Min(.41f,(back-depth)*.19f);
            var l0=P(l,-depth);var r0=P(r,-depth);
            var l1=P(l,-back);var r1=P(r,-back);
            sheets.Shape.FlatQuad(l0+join,r0+join,r1,l1,new("#929392"));
            walls.Shape.FlatTri(l0,l0+join,l1,new(lime));
            walls.Shape.FlatTri(r0,r0+join,r1,new(lime));
            var flashing=Vector3.Forward*.008f;
            walls.Shape.FlatQuad(l0+flashing,r0+flashing,r0+join+flashing,l0+join+flashing,new(lime));
            if(h.Detail)sheets.Beam(l0+join,r0+join,.055f,"#776352",5);
        }

        if(h.Use==16){
            Spin(sheets,centre,"#447c68",(1.09f,0),(1.02f,.49f),(.77f,1.03f),(.23f,1.53f),(0,1.86f));
            sheets.Beam(centre+Vector3.Up*1.8f,centre+Vector3.Up*2.37f,.038f,"#dbba60");
        }else if(h.Detail && h.Floors>1 && h.Key%4==0){
            var stand=centre+Vector3.Up*(ridgeHeight+.32f);
            foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}){
                var leg=centre+new Vector3(.42f*side,0,.42f*end);
                sheets.Beam(leg,leg+Vector3.Up*(ridgeHeight+.32f),.039f,"#514d43",4);
            }
            sheets.Plank(stand.X,stand.Y,stand.Z,1.16f,.085f,1.16f,"#524935");
            Spin(sheets,stand,h.Key%8==0?"#c67638":"#48787e",(.51f,.04f),(.54f,.22f),
                (.54f,.92f),(.32f,1.09f),(.32f,1.16f),(0,1.16f));
        }
        if(h.Detail && h.Use<14 && h.Key%5==2){
            var mast=centre+Vector3.Up*(ridgeHeight+1.96f);
            sheets.Beam(centre,mast,.019f,"#585755",5);
            sheets.Beam(mast-Vector3.Right*.55f,mast+Vector3.Right*.55f,.014f,"#63594b",4);
            for(int j=-2;j<=2;j++){
                var p=mast+Vector3.Right*(j*.24f);
                var arm=Vector3.Back*(.31f+j*.046f);
                sheets.Beam(p-arm,p+arm,.012f,"#756e60",4);
            }
        }
    }

    // Clip neighbouring edges to the 31 cm strip occupied by hoods and
    // drying racks. A party wall has no free span even if its ends are clear.
    private float FreeWall(Persil h,Vector2 mid,Vector2 along,float span,float level){
        var block=BlockOf(mid);
        var normal=along.Orthogonal();
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
            if(!blocks.TryGetValue(block+new Vector2I(x,z),out var nearby))continue;
            foreach(var q in nearby){
                if(q==h || q.Centre.DistanceSquaredTo(mid)>225)continue;
                // High vents can clear the roof of a shorter neighbour.
                if(q.FloorY+q.Rise*q.Floors+1.86f<level)continue;
                var a=q.V[^1]-mid;
                foreach(var vertex in q.V){
                    var b=vertex-mid;
                    float lo=a.Dot(normal),hi=b.Dot(normal);
                    float l=a.Dot(along),r=b.Dot(along);
                    a=b;
                    if(lo>hi){(lo,hi)=(hi,lo);(l,r)=(r,l);}
                    if(hi<0 || lo>.31f)continue;
                    float x0=lo<0?Mathf.Lerp(l,r,-lo/(hi-lo)):l;
                    float x1=hi>.31f?Mathf.Lerp(l,r,(.31f-lo)/(hi-lo)):r;
                    if(x0*x1<=0)return 0;
                    span=Min(span,Min(Abs(x0),Abs(x1))-.025f);
                    if(span<.63f)return 0;
                }
            }
        }
        return span;
    }

    private void SideWall(Persil h,int i,Joinery trim,Joinery glass,Joinery sheets,
        Joinery cloth,Joinery tile,string accent){
        var a=h.V[i];var b=h.V[(i+1)%h.V.Length];
        if(a.DistanceTo(b)<2.3f)return;
        var along=a.DirectionTo(b);
        var outward=along.Orthogonal();
        var mid=a.Lerp(b,.5f);
        float span=Min(2.32f,a.DistanceTo(b)*.42f);
        float extent=FreeWall(h,mid,along,span,h.FloorY);
        var axis=h.Out.Orthogonal();
        Vector3 Point(float x,float y,float z){
            var p=mid+along*x+outward*z-h.Door;
            return new(p.Dot(axis),y,p.Dot(h.Out));
        }
        void Panel(Joinery batch,float left,float right,float bottom,float high,float z,string dye){
            batch.Shape.FlatQuad(Point(left,bottom,z),Point(right,bottom,z),
                Point(right,high,z),Point(left,high,z),new(dye));
        }
        if(extent==0){
            for(int f=1;f<h.Floors;f++){
                float sill=f*h.Rise+1.96f;
                float clear=FreeWall(h,mid,along,span,h.FloorY+sill);
                if(clear==0)continue;
                float r=Min(clear-.075f,1.25f);
                Panel(glass,-r,r,sill,sill+.48f,.023f,"#394947");
                for(float x=-r;x<=r;x+=.16f)
                    trim.Beam(Point(x,sill,.053f),Point(x,sill+.48f,.053f),.028f,accent,4);
                trim.Beam(Point(-r,sill+.48f,.047f),Point(r,sill+.48f,.047f),.046f,"#604b40",4);
            }
            return;
        }
        int variant=h.Key/7+i;
        float drain=-extent+.06f;
        trim.Beam(Point(drain,-.065f,.057f),Point(drain,h.Rise*h.Floors,.057f),.038f,"#756858",5);
        if(h.Flood)Panel(tile,-extent,extent,-.24f,.64f,.014f,accent);
        for(int f=0;f<h.Floors;f++){
            float y=h.Rise*f;
            if(f>0)trim.Beam(Point(-extent,y,.024f),Point(extent,y,.024f),.062f,"#75614e",4);
            int bays=extent>1.52f?2:1;
            for(int j=0;j<bays;j++){
                float x=bays==1?0:(j-.5f)*extent;
                float r=Min(.63f,extent/bays-.15f);
                bool vent=(variant+j+f)%3==0;
                float bottom=y+(vent?1.59f:1.03f);
                Panel(glass,x-r,x+r,bottom,y+2.16f,.024f,"#334b48");
                if(vent){
                    for(int k=0;k<5;k++){
                        float v=bottom+.12f*k;
                        trim.Beam(Point(x-r,v,.061f),Point(x+r,v,.061f),.034f,accent,4);
                    }
                }else{
                    for(int k=-2;k<=2;k++){
                        float at=x+k*r*.5f;
                        trim.Beam(Point(at,bottom,.05f),Point(at,y+2.16f,.05f),.022f,"#634837",4);
                    }
                    trim.Beam(Point(x-r,bottom,.055f),Point(x+r,bottom,.055f),.05f,accent,4);
                    sheets.Shape.FlatQuad(Point(x-r-.06f,y+2.38f,0),Point(x+r+.06f,y+2.38f,0),
                        Point(x+r+.06f,y+2.24f,.27f),Point(x-r-.06f,y+2.24f,.27f),new("#807c6b"));
                }
            }
            if(extent<1.16f || !h.Flood || (variant+f)%2==0)continue;
            // A cantilevered drying rack facing an open yard or the bank.
            foreach(int sign in new[]{-1,1})
                trim.Beam(Point(sign,y+1.18f,0),Point(sign,y+1.52f,.28f),.022f,"#655746");
            trim.Beam(Point(-1,y+1.52f,.28f),Point(1,y+1.52f,.28f),.014f,"#3a3630");
            for(int j=0;j<3;j++){
                float l=-.93f+j*.61f;
                Panel(cloth,l,l+.52f,y+.72f+j*.09f,y+1.53f,.275f,Pick(ScrapCloth,variant+j));
            }
        }
    }

    private void RaiseHouse(Persil h){
        var root=h.Shell=Group("Persil"+h.Key,Vector3.Zero);
        var front=Group("Fasad",new(h.Door.X,h.FloorY,h.Door.Y),root);
        front.RotateY(Atan2(h.Out.X,h.Out.Y));
        int seed=h.Key;
        var form=ParcelRoof(h);
        string lime=h.Use>=14?"#e4d6b1":Plaster[seed%Plaster.Length];
        string accent=h.Use switch{
            16 or 19 or 21=>"#317661",17=>"#a44030",18=>"#386375",
            _=>Awnings[(seed/17)%Awnings.Length]
        };
        string cap=form switch{
            RoofForm.Dak=>"#aca497",RoofForm.Seng=>seed%2==0?"#9b9381":"#7a8581",
            _=>RoofTiles[(seed/11)%RoofTiles.Length]
        };
        var finish=h.Use<14 && seed%5==3?FinishKind.Brick:
            seed%4==0?FinishKind.Concrete:FinishKind.Limewash;
        var roofFinish=form switch{
            RoofForm.Dak=>FinishKind.Concrete,RoofForm.Seng=>FinishKind.Zinc,_=>FinishKind.Clay
        };
        var walls=new Joinery();var roof=new Joinery();var sheets=new Joinery();
        var trim=new Joinery();var glass=new Joinery();var cloth=new Joinery();
        var tile=new Joinery();var upper=new Joinery();
        KotaRoof(h,roof,walls,sheets,form,cap,lime);

        var upperFinish=h.Use>=14?FinishKind.Paint:
            h.Flood && seed%3==0?FinishKind.Wood:seed%3==1?FinishKind.Brick:FinishKind.Limewash;
        string addition=upperFinish==FinishKind.Wood?"#a08261":Plaster[(seed/13)%Plaster.Length];
        float half=h.Width/2;
        var axis=h.Out.Orthogonal();
        Vector3 Local(Vector2 p,float y)=>new((p-h.Door).Dot(axis),y,(p-h.Door).Dot(h.Out));
        for(int i=0;i<h.V.Length;i++){
            var a=h.V[i];var b=h.V[(i+1)%h.V.Length];
            float foot=Min(Grade(a),Grade(b))-h.FloorY-.12f;
            if(i==0 && h.Detail){
                float jamb=h.EntryWidth/2;
                Face(walls,-half,-jamb,foot,h.Rise,0,lime);
                Face(walls,jamb,half,foot,h.Rise,0,lime);
                Face(walls,-jamb,jamb,2.25f,h.Rise,0,lime);
            }else walls.Shape.FlatQuad(Local(a,foot),Local(b,foot),Local(b,h.Rise),Local(a,h.Rise),new(lime));
            if(h.Floors>1){
                float top=h.Rise*h.Floors;
                upper.Shape.FlatQuad(Local(a,h.Rise),Local(b,h.Rise),Local(b,top),Local(a,top),new(addition));
            }
            if(h.Detail && i>0)SideWall(h,i,trim,glass,sheets,cloth,tile,accent);
        }
        if(h.Detail){
            KotaFront(h,front,trim,glass,sheets,cloth,tile,accent);
            StreetTrade(h,root);
        }else{
            Face(trim,-.49f,.49f,0,2.23f,.018f,"#554338");
            for(int f=0;f<h.Floors;f++){
                float y=h.Rise*f;
                Face(trim,-half+.19f,-.66f,y+.91f,y+2.06f,.025f,"#3c514d");
                Face(trim,.66f,half-.19f,y+.91f,y+2.06f,.025f,"#3c514d");
            }
        }
        Place(walls,lime,front,.24f,finish);
        Place(upper,addition,front,.32f,upperFinish);
        Place(roof,cap,front,.46f,roofFinish);
        Place(sheets,"#a99982",front,.36f,FinishKind.Zinc);
        Place(trim,"#b39f83",front,.39f,FinishKind.Paint);
        Place(glass,"#394b4c",front,.24f,FinishKind.Glass);
        Place(cloth,"#d9c9aa",front,.32f,FinishKind.Fabric);
        Place(tile,"#aab6a5",front,.25f,FinishKind.Ceramic);
    }
}
