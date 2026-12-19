using Godot;
using System;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // A lightweight privacy edge (#13 Kalianyar), not an opaque timber wall
    // painted a different colour. All cloth is inside the solid partition's
    // 8 cm reserve; door-gap and closed/open collision logic stay unchanged.
    private static void V2GatheredPanel(KitRoom k,Vector2 a,Vector2 b,Vector2 inward,float y0,float y1,
        string dye,int pleats,float phase=0){
        int n=Math.Max(2,pleats*2);
        Vector3 At(int i,float t){
            float u=i/(float)n,fold=(i%2==0?.005f:.026f)*(.84f+.16f*t);
            Vector2 v=a.Lerp(b,u)+inward*fold;
            float hem=.018f*(.5f+.5f*Sin(u*15+phase))*(1-t);
            return new(v.X,Mathf.Lerp(y0,y1,t)+hem,v.Y);
        }
        var s=k.Part(KACloth).Shape;var tint=new Color(dye);
        for(int i=0;i<n;i++){
            var col=i%2==0?tint:tint.Darkened(.095f);
            for(int band=0;band<3;band++){
                float lo=band switch{0=>0,1=>.065f,_=>.091f};
                float hi=band switch{0=>.065f,1=>.091f,_=>1};
                var p=At(i,lo);var q=At(i+1,lo);var r=At(i+1,hi);var t=At(i,hi);
                var ink=band==1?col.Lightened(.27f):col;
                s.FlatQuad(p,q,r,t,ink);
                // Material may back-face cull. The return face has a real
                // two-millimetre separation and a slightly duller inside.
                var shift=new Vector3(inward.X,0,inward.Y)*.002f;
                s.FlatQuad(t-shift,r-shift,q-shift,p-shift,ink.Darkened(.045f));
            }
        }
    }

    private static void V2CurtainFrame(KitRoom k,Space b,Persil h,string dye,string wood){
        float w=b.W,l=b.L,half=w*.5f,back=l*.5f,front=-back;
        const float rod=2.13f;
        void Side(Vector2 a,Vector2 z,Vector2 inside,bool always=false){
            if(!always && b.Exterior(h,b.At(a.X,a.Y),b.At(z.X,z.Y)))return;
            var a1=a+inside*.04f;var b1=z+inside*.04f;
            k.Rod(new(a1.X,rod,a1.Y),new(b1.X,rod,b1.Y),.016f,"#9a9b83");
            V2GatheredPanel(k,a+inside*.024f,z+inside*.024f,inside,.135f,rod-.047f,dye,
                Math.Clamp((int)Round(a.DistanceTo(z)/.16f),2,18),h.Key%7);
        }
        foreach(int s in new[]{-1,1}){
            // Two upright posts on the front, two on the back: functional
            // boundaries for the rod, including when neighbouring wall is bare.
            foreach(float z in new[]{front+.041f,back-.041f}){
                k.Box(s*(half-.036f),rod*.5f,z,.057f,rod,.054f,wood);
                k.Box(s*(half-.036f),rod+.015f,z,.066f,.033f,.066f,wood);
            }
            Side(new(s*half,front+.055f),new(s*half,back-.055f),new(-s,0));
            float x0=s*(b.Gap*.5f+.013f),x1=s*(half-.059f);
            if(Abs(x1-x0)<.04f)continue;
            Side(new(x0,front+.004f),new(x1,front+.004f),new(0,1),true);
            // Fixed gathered return, still visible while the central panel
            // is pulled aside. Its bulk stays to the outside of the clear gap.
            float ew=Min(.095f,Abs(x1-x0)*.53f);
            V2GatheredPanel(k,new(x0,front+.039f),new(x0+s*ew,front+.039f),new(0,1),
                .17f,rod-.054f,dye,3);
            k.Box(x0+s*ew*.45f,1.03f,front+.066f,ew,.035f,.016f,KAPaper,KACloth);
        }
        Side(new(-half+.05f,back),new(half-.05f,back),new(0,-1));
        k.Rod(new(-half+.028f,rod,front+.045f),new(half-.028f,rod,front+.045f),.021f,"#858879");
    }

    private static void V2CurtainLeaf(KitRoom k,Space b,string dye){
        float gap=b.Gap,front=-b.L*.5f+.022f,top=2.075f;
        V2GatheredPanel(k,new(-gap*.499f,front),new(gap*.499f,front),new(0,1),.098f,top,dye,8);
        // Soft loops carry the cloth; no hard doorknob on a fabric curtain.
        for(int i=0;i<7;i++){
            float x=gap*((i+.5f)/7-.5f);
            k.Box(x,top+.027f,front+.024f,.023f,.061f,.015f,KAPaper,KACloth);
        }
    }
}
