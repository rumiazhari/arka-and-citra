using Godot;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void PlaceMiddleSettlementForm(){
        var pavers=new Joinery(); var plaster=new Joinery(); var eaves=new Joinery();
        var brackets=new Joinery();
        // West: linked, shallow shade from the sewing/shops. East: the upper
        // roof opens a deeper forecourt with a diagonal edge by the warung.
        (string id,float a,float b,float depth,int form)[] sections=[
            ("DI-14",.26f,6.97f,.96f,0),
            ("DI-16",.48f,6.1f,.83f,0),
            ("DI-17",.28f,7.3f,1.28f,1),
            ("DI-20",.26f,6.47f,1.67f,2),
            ("DI-21",.40f,6.32f,.74f,3),
            ("DI-22",.20f,2.59f,.72f,1)
        ];
        string[] fired=["#aa8d6e","#987453","#b69d7f","#8b7260","#9d866d"];
        string[] metal=["#72766a","#8a8276","#627b79","#8e9583","#a18c73"];
        foreach(var section in sections){
            var p=DenseSites.Single(v=>v.Id==section.id);
            float lo=section.a,hi=Min(section.b,p.W-.22f),d=section.depth;
            int style=section.form;
            float z=p.Z, y=p.Y, x=p.X;
            float Reach(float u){
                float f=(u-lo)/(hi-lo);
                return style switch {
                    0=>d*(.78f+.17f*Sin(f*PI)),
                    1=>d*(.63f+.37f*(1-Abs(2*f-1))),
                    2=>d*(.36f+.64f*f),
                    _=>d*(.87f+.13f*Cos(2*f*PI))
                };
            }
            float Top(float u)=>y+2.57f+(style==2?.32f*(u-lo)/(hi-lo):style==1?.16f*Sin(u*.9f):0);
            Vector3 Edge(float u)=>new(x+u,Top(u),z+Reach(u));
            Vector3 Wall(float u)=>new(x+u,Top(u)+.23f,z-.04f);
            int n=(int)Ceiling((hi-lo)/.42f);
            for(int i=0;i<n;i++){
                float a=Mathf.Lerp(lo,hi,i/(float)n),b=Mathf.Lerp(lo,hi,(i+1)/(float)n);
                if(style!=3){
                    var q=new Color(metal[(i/3+style*2)%metal.Length]);
                    Vector3 v=Vector3.Down*.016f;
                    eaves.Shape.FlatQuad(Wall(a),Wall(b),Edge(b),Edge(a),q);
                    eaves.Shape.FlatQuad(Edge(a)+v,Edge(b)+v,Wall(b)+v,Wall(a)+v,q.Darkened(.18f));
                    if(i%2==0)brackets.Beam(Wall(b),Edge(b),.018f,"#776e5a",4);
                }
                float zbound=style==2?1.70f*(.60f+.40f*(i+1f)/n):style==3?1.26f:Reach(a)+.22f;
                if(style==3&&i%5==4)continue;
                int rows=(int)System.MathF.Floor(zbound/.28f);
                float cx=x+(a+b)*.5f;
                for(int row=0;row<rows;row++){
                    float offset=(row%2==0?0:.036f);
                    float px=cx+offset,pz=z+.19f+row*.28f,py=y+.058f;
                    float h=((b-a)-.012f)*.5f;
                    pavers.Shape.FlatQuad(new(px-h,py,pz-.1335f),new(px+h,py,pz-.1335f),
                        new(px+h,py,pz+.1335f),new(px-h,py,pz+.1335f),
                        new Color(fired[(row*2+i+style)%fired.Length]));
                }
            }
            if(style==3){
                // Open-to-sky buffer of spaced end-fin lintels, fastened
                // inside the existing skin, not a new fenced obstacle.
                foreach(float u in new[]{lo+.27f,hi-.27f})
                    plaster.Plank(x+u,y+1.38f,z-.035f,.25f,2.76f,.15f,"#a4977e");
                plaster.Plank(x+(lo+hi)*.5f,y+2.71f,z+.11f,hi-lo,.16f,.30f,"#8b9581");
                continue;
            }
            foreach(float u in new[]{lo+.13f,(hi+lo)*.5f,hi-.14f}){
                Vector3 anchor=new(x+u,Top(u)-.29f,z-.04f);
                brackets.Beam(anchor,Edge(u)-Vector3.Back*.13f,.039f,"#665347",6);
            }
        }
        if(pavers.Shape.Triangles>0){
            var ground=Authored(pavers.Shape,Vector3.Zero,"#a59a86",districtRoot,.72f,FinishKind.Concrete);
            GroundSurface(ground,GroundKind.Concrete,"#a59a86",-.20f);
        }
        Place(plaster,"#a99b84",districtRoot,.72f,FinishKind.Limewash);
        Place(eaves,"#a5a492",districtRoot,.57f,FinishKind.Zinc);
        Place(brackets,"#a48d70",districtRoot,.64f,FinishKind.Wood);
        GD.Print("PLACE FORMS middle terraces: western linked shade, eastern wedge court, open kitchen frontage");
    }
}
