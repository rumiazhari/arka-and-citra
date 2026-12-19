using Godot;
using System;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static void KADenseWallUse(Persil h,Func<float,float,float,Vector3> p,float y,int floor,Joinery wood,Joinery tin,Joinery tile){
        float w=h.Width;
        if(w<2.55f || h.Use>=14)return;
        int phase=(h.Key/17)%4,side=phase%2==0?1:-1;
        float edge=side*(w*.5f-.092f);
        if(floor==0 || phase!=3){
            tin.Beam(p(edge,y+.29f,.071f),p(edge,y+2.67f,.071f),.039f,phase<2?"#829a91":"#8a8b7a",6);
            for(int i=0;i<3;i++){float a=y+.60f+.70f*i;tin.Beam(p(edge,a-.026f,.071f),p(edge,a+.026f,.071f),.047f,"#59685b",6);}
        }
        if(floor!=0 || h.Use!=0 || w<3.45f)return;
        float c=side*w*.29f,b=Min(.45f,.15f*w);
        tile.Shape.FlatQuad(p(c-b,y+.72f,.015f),p(c+b,y+.72f,.015f),p(c+b,y+.72f,.19f),p(c-b,y+.72f,.19f),new("#c8c6ad"));
        for(int i=0;i<4;i++){
            float l=c-b+b*.5f*i+.009f,r=l+b*.5f-.014f;
            tile.Shape.FlatQuad(p(l,y+.59f,.179f),p(r,y+.59f,.179f),p(r,y+.72f,.179f),p(l,y+.72f,.179f),new(i%2==0?"#a0aaa1":"#bac3ae"));
        }
        float x=c+side*.14f;
        tin.Beam(p(x,y+.726f,.105f),p(x,y+.849f,.105f),.072f,"#a76d4e",7);
        for(int i=0;i<3;i++)wood.Shape.Leaf(p(x,y+.849f,.105f),p(x+(i-1)*.123f,y+.97f+.033f*(i%2),.13f),.058f,new(i%2==0?"#678749":"#496c49"));
    }

    private static void KADenseBalcony(Persil h,Func<float,float,float,Vector3> p,float y,int floor,Joinery wood,Joinery tin,Joinery cloth,Joinery tile){
        if(floor<=0 || h.Width<=2.62f || h.Use>=14)return;
        int type=(h.Key/31+floor*3)%4,side=(h.Key/7+floor)%2==0?1:-1;
        float half=Min(h.Width*(type==0?.37f:.44f),2.38f),off=type==0?side*Min(.16f,h.Width*.08f):0;
        float l=off-half,r=off+half,reach=Min(.55f,Max(.30f,h.RoadWidth*.25f));
        string frame=type==0?"#3e6661":type==1?"#885647":type==2?"#4e5c58":"#7d745b";
        tile.Shape.FlatQuad(p(l,y+.007f,0),p(r,y+.007f,0),p(r,y+.007f,reach),p(l,y+.007f,reach),new("#ac9a7e"));
        tile.Shape.FlatQuad(p(l,y-.11f,reach),p(r,y-.11f,reach),p(r,y+.007f,reach),p(l,y+.007f,reach),new("#a29177"));
        tin.Beam(p(l,y+.88f,reach),p(r,y+.88f,reach),.035f,frame,6);
        tin.Beam(p(l,y+.14f,reach),p(r,y+.14f,reach),.027f,frame,5);
        foreach(float x in new[]{l,r}){
            tin.Beam(p(x,y,reach),p(x,y+.88f,reach),.032f,frame,6);
            tin.Beam(p(x,y+.88f,.024f),p(x,y+.88f,reach),.025f,frame,5);
        }
        int posts=Math.Clamp((int)Ceiling((r-l)/.31f),5,14);
        for(int i=1;i<posts;i++){
            float x=Mathf.Lerp(l,r,(float)i/posts);
            if(type==1 || (type==3&&i%2==0))wood.Beam(p(x,y+.13f,reach-.015f),p(x,y+.73f,reach-.015f),.044f,frame,4);
            else tin.Beam(p(x,y+.14f,reach),p(x,y+.87f,reach),.019f,frame,4);
        }
        if(type==0 || type==3){
            float c=off+side*half*.62f,b=Min(.52f,half*.42f);
            wood.Beam(p(c-b,y+.63f,reach-.065f),p(c+b,y+.63f,reach-.065f),.077f,"#986d4c",4);
            for(int t=0;t<6;t++){
                float d=c+b*(2*t/5f-1);
                wood.Shape.Leaf(p(d,y+.69f,reach-.065f),p(d+.073f*Sin(t*2),y+.90f+.045f*(t%3),reach-.015f),.069f,new(t%2==0?"#589055":"#7b9654"));
            }
        }
        if(type>=1){
            int pieces=type==2?4:2;
            for(int i=0;i<pieces;i++){
                float c=Mathf.Lerp(l,r,(i+.78f)/(pieces+.58f)),b=Min(.38f,half*.33f)*(i%2==0?1:.73f);
                float high=y+(type==2?1.17f:.88f),low=high-(i%2==0?.69f:.37f);
                if(type==2)tin.Beam(p(c-b,high,.07f),p(c-b,high,reach),.015f,frame,4);
                var dye=new Color(Pick(ScrapCloth,h.Key+i+3*floor));
                float pinY=p(c,high,reach-.015f).Y;
                // Weight follows local garment drop even on sloping parcels.
                cloth.Shape.Flex=v=>.034f*Mathf.Clamp((pinY-v.Y)/Mathf.Max(.05f,high-low),0f,1f);
                for(int j=0;j<3;j++){
                    float a=c-b+2*b*j/3,q=a+2*b/3,z=reach-(j%2)*.035f;
                    cloth.Shape.FlatQuad(p(a,low+.039f*(j%2),z),p(q,low+.04f*((j+1)%2),z),p(q,high,reach-.015f),p(a,high,reach-.015f),j==1?dye.Darkened(.12f):dye);
                }
                cloth.Shape.Flex=null;
            }
            if(type==2)tin.Beam(p(l,y+1.17f,reach),p(r,y+1.17f,reach),.017f,frame,5);
        }
        if(type==1){
            float c=off+side*half*.67f;
            wood.Beam(p(c,y+.11f,.12f),p(c,y+.46f,.12f),.109f,"#617694",7);
            tin.Beam(p(c-.1f,y+.47f,.12f),p(c+.1f,y+.47f,.12f),.016f,frame,5);
        }
    }

    private static void KADenseShopStock(Persil h,float x,float span,Joinery wood,Joinery cloth,Joinery tin,Joinery paint){
        if(h.Use<=0 || h.Use>=15)return;
        float w=span*.87f;
        if(w<.72f)return;
        bool food=h.Use is 1 or 3 or 5 or 8 or 12 or 13 or 14,soft=h.Use is 6 or 7;
        string frame=food?"#9a7655":soft?"#55766f":"#626d63",back=food?"#dac6a4":soft?"#b9bba1":"#a9b0a0";
        wood.Plank(x,1.423f,.117f,w,1.023f,.040f,frame);
        paint.Plank(x,1.422f,.148f,w-.047f,.958f,.018f,back);
        foreach(float y in new[]{1.033f,1.38f,1.74f})wood.Plank(x,y,.235f,w,.044f,.186f,frame);
        for(int i=0;i<4;i++){
            float a=x+w*((i+.5f)/4-.5f),d=w*.21f;
            if(food){
                float at=1.06f,bt=1.40f,rad=Min(.065f,d*.32f),height=.135f+.018f*((h.Key/5+i)%5);
                paint.Beam(new(a,at,.226f),new(a,at+height,.226f),rad,i%2==0?"#c09462":"#deb984",7);
                tin.Beam(new(a,at+height,.226f),new(a,at+height+.021f,.226f),rad+.007f,i%2==0?"#8e4c3e":"#637e5a",7);
                paint.Plank(a,bt+.091f,.213f,d,.182f,.103f,i%2==0?"#c4854b":"#708555");
                paint.Plank(a,bt+.098f,.272f,d*.66f,.044f,.013f,"#e6d1a8");
                if(i<3){
                    float z=.458f+.016f*(i%2);
                    tin.Beam(new(a,1.91f,.221f),new(a,1.91f,z),.012f,"#65563f",4);
                    for(int k=0;k<3;k++){
                        float y=1.88f-k*.098f;
                        cloth.Plank(a,y,z,d*.68f,.087f,.018f,i%2==0?"#bd7555":"#788f5d");
                        paint.Plank(a,y-.007f,z+.013f,d*.43f,.026f,.008f,"#efdbb0");
                    }
                }
            }else if(soft){
                for(int j=0;j<3;j++){
                    cloth.Plank(a,1.071f+j*.049f,.222f,d*(1-j*.045f),.036f,.145f,Pick(ScrapCloth,h.Key+i+2*j));
                    if(i%2==0)cloth.Plank(a,1.426f+j*.054f,.228f,d,.042f,.133f,Pick(ScrapCloth,h.Key+5+i+j));
                }
                if(h.Use==7)tin.Beam(new(a,1.765f,.228f),new(a,1.90f,.228f),Min(.033f,d*.26f),Pick(Awnings,h.Key+i),7);
            }else{
                paint.Plank(a,1.116f,.219f,d,.116f,.108f,i%2==0?"#516c6c":"#7e6c51");
                paint.Plank(a,1.148f,.271f,d*.65f,.035f,.018f,"#c8b48a");
                if(i%2==0){
                    tin.Beam(new(a,1.461f,.225f),new(a,1.649f,.225f),.012f,"#6e5649",5);
                    tin.Beam(new(a-.042f,1.627f,.225f),new(a+.042f,1.627f,.225f),.021f,"#a6a498",5);
                }else{
                    paint.Plank(a,1.487f,.225f,d*.72f,.173f,.091f,"#84947f");
                    tin.Beam(new(a,1.568f,.225f),new(a,1.592f,.225f),.023f,"#aca98e",6);
                }
            }
        }
        wood.Plank(x,1.994f,.205f,w+.027f,.031f,.158f,frame);
        foreach(int s in new[]{-1,1}){
            float a=x+s*w*.44f;
            tin.Beam(new(a,1.884f,.119f),new(a,1.978f,.272f),.012f,frame,5);
        }
    }
}
