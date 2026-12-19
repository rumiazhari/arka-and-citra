using Godot;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Visually distinguish road-facing home, market, workshop and civic thresholds.
    // No new posts or collision geometry; retain the existing door and lane route.
    private void KAExteriorAmbang(Persil h,Node3D root,Joinery wood,Joinery tin,Joinery cloth,Joinery tile,string accent,float baseY)
    {
        float w=h.Width;
        if(w<=1.86f)return;
        var u=h.V[0].DirectionTo(h.V[1]);var n=h.Out;
        Vector3 P(float x,float y,float z){var v=h.Door+u*x+n*z;return new(v.X,baseY+y,v.Y);}
        void Face(Joinery j,float x0,float x1,float y0,float y1,float z,string c)=>j.Shape.FlatQuad(P(x0,y0,z),P(x1,y0,z),P(x1,y1,z),P(x0,y1,z),new(c));
        bool home=h.Use==0,civic=h.Use>=14,service=h.Use is 2 or 6 or 9 or 11;
        float half=home ? Min(w*.43f,1.12f+.10f*(h.Key%4)) : Min(w*.46f,3.45f);
        float room=w*.5f-half-.06f;
        float shift=home&&room>0 ? (h.Key%2==0 ? 1 : -1)*Min(.28f,room) : 0;
        float reach=Min(h.RoadWidth*.26f,home ? .48f : civic ? .95f : service ? .78f : 1.07f);
        float x0=shift-half,x1=shift+half;
        float high=civic ? 2.75f : 2.68f,low=civic ? 2.63f : service ? 2.55f : home ? 2.42f : 2.52f;
        var surface=home||service||civic ? tin : cloth;
        int panels=home ? 4 : service ? 7 : civic ? 2 : 6;
        for(int i=0;i<panels;i++){
            float a=Mathf.Lerp(x0,x1,(float)i/panels),b=Mathf.Lerp(x0,x1,(float)(i+1)/panels);
            string dye=home ? (i==0?"#89918b":"#9a9c90") : service ? (i%3==0?"#89998f":"#a7b2a6") : civic ? "#71928b" : (i%3==0?"#eed5a6":accent);
            surface.Shape.FlatQuad(P(a,high,0),P(b,high,0),P(b,low,reach),P(a,low,reach),new(dye));
            if(!home&&!civic&&!service){
                float m=(a+b)*.5f;
                // The sloping canopy is bolted down; only its sewn valance has play.
                float seamY=baseY+low;
                cloth.Shape.Flex=v=>.016f*Mathf.Clamp((seamY-v.Y)/.14f,0f,1f);
                cloth.Shape.FlatQuad(P(a,low,reach),P(m,low,reach),P(m,low-.14f,reach),P(a,low-.08f,reach),new(dye));
                cloth.Shape.FlatQuad(P(m,low,reach),P(b,low,reach),P(b,low-.08f,reach),P(m,low-.14f,reach),new(dye));
                cloth.Shape.Flex=null;
            }
        }
        if(home||service||civic)tin.Beam(P(x0,low,reach),P(x1,low,reach),civic ? .045f : .026f,"#546660",5);
        foreach(float x in new[]{x0+.045f,x1-.045f})wood.Beam(P(x,2.25f,.015f),P(x,low-.015f,reach-.015f),.021f,"#735d46",5);
        if(service||civic){
            float jamb=h.EntryWidth*.5f+.09f;
            foreach(int s in new[]{-1,1}){
                float inner=jamb,outer=Min(w*.5f-.055f,jamb+1.48f);
                if(outer-inner<.20f)continue;
                int count=System.Math.Clamp((int)Ceiling((outer-inner)/.31f),1,5);
                for(int i=0;i<count;i++){
                    float a=Mathf.Lerp(inner,outer,(float)i/count)+.006f,b=Mathf.Lerp(inner,outer,(float)(i+1)/count)-.006f;
                    Face(tile,Min(s*a,s*b),Max(s*a,s*b),.075f,service ? .54f : .43f,.017f,i%4==0?"#9cb2a2":"#bfccba");
                }
            }
        }
        if(home)return;
        float boardWidth=Min(half*1.83f,3.38f),z=reach+.034f;
        float y0=low-.012f,y1=low+.273f;
        Face(wood,shift-boardWidth/2,shift+boardWidth/2,y0,y1,z,civic?"#355d58":"#584a3d");
        var anchor=Group("Papan",P(shift,(y0+y1)*.5f,z+.016f),root);
        anchor.Rotation=new(0,Atan2(n.X,n.Y),0);
        Sign(anchor,Toko[h.Use],new(0,0,.01f),Min(.20f,boardWidth*1.05f/Toko[h.Use].Length));
    }
}
