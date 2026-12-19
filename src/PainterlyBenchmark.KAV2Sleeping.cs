using Godot;
using System;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Bed, cupboard and access band are designed as a section through the
    // rear of the real room. The entire 0.91m standing band stays empty.
    // These are fictional households: a Kalianyar photograph is not a
    // measurement, household address or a mandate to give every room a bunk.
    private enum V2SleepMode { Lantai, Laci, Susun }
    private static string V2BedLabel(V2SleepMode mode)=>mode switch{
        V2SleepMode.Lantai=>"kasur-lantai",V2SleepMode.Laci=>"dipan-laci",_=>"ranjang-susun"};
    private static V2SleepMode V2BedOf(Persil h,Space b,int f){
        if(h.People>4 && f>0 && ServiceDepth(b)>=.88f)return V2SleepMode.Susun;
        uint s=KABaySeed(h,b,f);
        return b.Kind=="Tirai" || s%4==0?V2SleepMode.Lantai:V2SleepMode.Laci;
    }

    // Rounded cloth sloping in from its edge to a slightly crowned face.
    // Top triangles are clockwise viewed from above, matching the renderer.
    private static void V2Pad(KitRoom k,float x,float y,float z,float w,float d,float ht,string paint){
        float q=Min(w,d)*.115f,hx=w*.5f,hz=d*.5f;
        Vector2[] ring=[new(-hx+q,-hz),new(hx-q,-hz),new(hx,-hz+q),new(hx,hz-q),
            new(hx-q,hz),new(-hx+q,hz),new(-hx,hz-q),new(-hx,-hz+q)];
        var surf=k.Part(KACloth).Shape;Color tint=new(paint);
        Vector3 P(int i,float h,float s)=>new(x+ring[i].X*s,y+h,z+ring[i].Y*s);
        for(int i=0;i<8;i++){
            int j=(i+1)%8;
            surf.FlatQuad(P(i,.003f,.944f),P(j,.003f,.944f),P(j,ht*.31f,1),P(i,ht*.31f,1),tint.Darkened(.085f));
            surf.FlatQuad(P(i,ht*.31f,1),P(j,ht*.31f,1),P(j,ht*.78f,1),P(i,ht*.78f,1),tint);
            surf.FlatQuad(P(i,ht*.78f,1),P(j,ht*.78f,1),P(j,ht*.99f,.95f),P(i,ht*.99f,.95f),tint.Lightened(.027f));
            surf.Tri(P(i,ht*.99f,.95f),P(j,ht*.99f,.95f),new Vector3(x,y+ht*1.09f,z),tint.Lightened(.036f));
        }
    }

    private static void V2MakeSleep(KitRoom k,Persil h,Space b,int f,Node3D bay,float inW,float deep,float back,string wood,string dye){
        var mode=V2BedOf(h,b,f);bool raised=mode!=V2SleepMode.Lantai,bunk=mode==V2SleepMode.Susun;
        float len=Min(1.94f,inW-.045f),dep=Min(bunk?.865f:.95f,deep-.041f);
        float x=(len-inW)*.50f+.018f,z=back-dep*.5f-.022f;
        string cotton="#e7d9b9",frame=h.Key%2==0?"#775339":"#795d47",trim="#caae75";
        uint seed=KABaySeed(h,b,f);
        string label=V2BedLabel(mode);
        bay.SetMeta("kav2_sleep",label);
        bay.SetMeta("ka_den_groups",mode switch{
            V2SleepMode.Lantai=>"tikar anyaman;kasur lantai;guling;selimut lipat;ambalan",
            V2SleepMode.Laci=>"dipan tarik;laci penyimpanan;kasur;guling;selimut;ambalan",
            _=>"dua dipan atas-bawah;tangga ranjang;palang pengaman;kasur;guling;ambalan"
        });
        float mattress=raised?.124f:.095f,low=raised?.318f:.039f,high=1.485f;
        float innerFront=z-dep*.5f;
        if(!raised){
            k.Box(x,.016f,z,len+.018f,.026f,dep+.018f,trim,KACloth);
            for(int i=0;i<3;i++)k.Box(x,.032f,z+dep*(.39f+i*.026f),len*.948f,.004f,.009f,"#866e51",KACloth);
        }else{
            foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}){
                float ht=bunk?1.915f:low+.015f;
                k.Box(x+side*(len*.5f-.036f),ht*.5f,z+end*(dep*.5f-.036f),.059f,ht,.059f,frame);
            }
            foreach(float y in bunk?new[]{low,high}:new[]{low}){
                k.Box(x,y-.046f,z,len,.069f,dep,wood);
                k.Box(x,y-.114f,z+dep*.46f,len,.091f,.041f,frame);
            }
            if(!bunk){
                // The two closed under-bed drawers do not borrow standing room.
                for(int i=0;i<2;i++){
                    float xx=x+len*(i==0?-.235f:.235f);
                    k.Box(xx,.145f,z,len*.453f,.212f,dep*.924f,i==0?wood:frame);
                    k.Box(xx,.15f,innerFront+.030f,len*.432f,.186f,.030f,wood);
                    k.Box(xx,.159f,innerFront+.011f,len*.108f,.016f,.015f,"#8b946e",KAMetal);
                }
            }else{
                // Real inset ladder occupies the foot end down to the floor.
                // Leave a 37cm gap in the upper guard at that end.
                float lx=x+len*.315f,lz=innerFront+.028f,lw=.276f;
                foreach(int side in new[]{-1,1})
                    k.Rod(new(lx+side*lw*.5f,.026f,lz),new(lx+side*lw*.5f,high+.05f,lz+.044f),.016f,frame);
                for(int i=0;i<5;i++){
                    float y=.24f+i*.255f;
                    k.Rod(new(lx-lw*.5f,y,lz+.044f*y/high),new(lx+lw*.5f,y,lz+.044f*y/high),.015f,wood);
                }
                float gx=(x-len*.47f+lx-lw*.65f)*.5f,gw=lx-lw*.65f-(x-len*.47f);
                foreach(float y in new[]{high+.187f,high+.336f})
                    k.Box(gx,y,innerFront+.029f,gw,.056f,.045f,frame);
                k.Box(gx+gw*.5f-.016f,high+.153f,innerFront+.029f,.043f,.404f,.045f,frame);
            }
        }
        int tiers=bunk?2:1;
        for(int i=0;i<tiers;i++){
            float bottom=i==0?low:high;string tone=KATint(seed,3+i);
            V2Pad(k,x,bottom,z,len*.985f,dep*.956f,mattress,i==0?cotton:"#afafa0");
            float y=bottom+mattress*1.08f;
            V2Pad(k,x-len*.332f,y,z+dep*.023f,len*.245f,dep*.66f,.098f,"#e8dfbe");
            // Cylindrical guling folds gently along the far longitudinal edge.
            float gx=x-len*.065f,gz=z+dep*.322f,gy=y+.063f,half=Min(.34f,len*.18f);
            var s=k.Part(KACloth).Shape;
            s.Tube([new(gx-half,gy,gz),new(gx-half+.033f,gy+.005f,gz),
                new(gx,gy+.015f,gz-.008f),new(gx+half-.03f,gy+.007f,gz),new(gx+half,gy,gz)],
                [.028f,.067f,.076f,.064f,.028f],new Color(i==0?"#bcb291":"#b9a5a0"),8);
            // Folded quilt crosses the foot, with a softly dropping front hem.
            float qx=x+len*.244f,qw=len*.41f;
            V2Pad(k,qx,y-.002f,z-dep*.069f,qw,dep*.759f,.041f,tone);
            for(int r=0;r<3;r++){
                float xx=qx+qw*(-.34f+r*.037f);
                k.Box(xx,y+.046f,z-dep*.06f,.011f,.004f,dep*.671f,r==1?cotton:trim,KACloth);
            }
        }
        // The wall carrier is above the mattress, over the service strip:
        // an extra place for a folded blanket, not an object in front of feet.
        float wy=bunk?2.15f:1.67f,sx=x+len*.193f,sz=back-.107f,sw=Min(.81f,len*.47f),sd=.174f;
        k.Box(sx,wy,sz,sw,.041f,sd,wood);
        foreach(int side in new[]{-1,1})k.Box(sx+side*sw*.369f,wy-.068f,sz+.025f,.031f,.097f,.108f,frame);
        for(int j=0;j<3;j++)V2Pad(k,sx+sw*.09f,wy+.023f+j*.036f,sz,sw*(.49f-j*.029f),sd*.84f,.035f,KATint(seed,j));
        k.Box(sx-sw*.304f,wy+.091f,sz,sw*.244f,.138f,sd*.86f,trim,KACloth);
        if(inW-len>.57f){
            float sx2=inW*.5f-.247f,sd2=Min(.44f,dep*.83f);
            k.Box(sx2,.565f,back-sd2*.5f,.452f,1.13f,sd2,frame);
            for(int j=0;j<3;j++){
                float y=.203f+j*.359f;
                k.Box(sx2,y,back-sd2-.006f,.406f,.313f,.026f,wood);
                k.Box(sx2,y+.041f,back-sd2-.025f,.108f,.018f,.018f,trim,KAMetal);
            }
        }
    }
}
