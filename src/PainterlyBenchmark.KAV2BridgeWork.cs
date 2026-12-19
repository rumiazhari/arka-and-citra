using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using ArkaAndCitra.Population;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Both businesses already exist in this fictional survey. The bridge at
    // 224 serves a dry-goods depot; 601 connects a household laundry to its
    // working forecourt. These are authored separately from the small RT kit.
    private sealed record KAV2BridgeUse(int Yard,int Home, int LevelZ, Vector2 P,Vector2 To,
               float HalfW,float Back,float Front,float WorkZ){
        public Vector2 F=>P.DirectionTo(To);
        public Vector2 S=>F.Orthogonal();
        public Vector2 At(float x,float z)=>P+x*S+z*F;
        public Node3D? Root;
    }
    private static KAV2BridgeUse? KAV2BridgeSeed(int id)=>id switch {
        861=>new(861,254811,224,new(-356.808f,216.976f),new(-355.179f,218.709f),.298f,-.332f,.168f,.550f),
        376=>new(376,547145,601,new(-378.661f,607.053f),new(-376.141f,606.206f),.575f,-.458f,.074f,.491f),
        _=>null
    };
    private readonly List<KAV2BridgeUse> kav2BridgeUses=new();
    private bool KAV2RegisterBridgeWork(int id,Vector2[] yard)
    {
        if(KAV2BridgeSeed(id) is not {} s)return false;
        var hull=new[]{s.At(-s.HalfW,s.Back),s.At(s.HalfW,s.Back),s.At(s.HalfW,s.Front),s.At(-s.HalfW,s.Front)};
        // Drop rather than stretch onto the road or into a home if the input
        // cadastral survey is replaced in the future.
        foreach(var p in hull)if(!Geometry2D.IsPointInPolygon(p,yard)|| RimDistance(yard,p)<.037f)return false;
        foreach(var r in paths){
            if(KADensityDistance(s.P,r.a,r.b)>s.HalfW+r.width*.5f+1.7f)continue;
            for(int n=0;n<4;n++)if(KADensitySegments(hull[n],hull[(n+1)&3],r.a,r.b)<r.width*.5f+.027f)return false;
        }
        var f=s.F;var side=s.S;
        KADensityFurnishings.Add(new(s.At(0,(s.Front+s.Back)/2),side,f,s.HalfW,(s.Front-s.Back)/2));
        kav2ActivitySlots.Add(KAV2FitBridgeWorker(s));
        kav2BridgeUses.Add(s);
        return true;
    }

    private void KAV2StreamBridgeWork(){
        foreach(var s in kav2BridgeUses){
            float d=s.P.DistanceSquaredTo(feet);
            if(s.Root!=null){ if(d>90*90){s.Root.QueueFree();s.Root=null;} }
            else if(d<63*63){
                s.Root=Group(s.Yard==861?"TambatanTroliBeras224":"BilasanJemur601",GroundAt(s.P,.063f));
                s.Root.Rotation=new(0,Atan2(s.F.X,s.F.Y),0);
                var wood=new Joinery();var steel=new Joinery();var ceramic=new Joinery();
                var rag=new Joinery();var hardware=new Joinery();var rubber=new Joinery();
                if(s.Yard==861)KAV2LoadCart(wood,steel,rag,rubber);
                else KAV2RinseRail(wood,steel,ceramic,rag,hardware);
                var display=s.Root;
                if(s.Yard==861){
                    // Turn the original truck around inside its exact same solid
                    // footprint. Handles, not the load, must face its handler.
                    display=Group("TroliMenghadapPekerja",new(0,0,s.Back+s.Front),s.Root);display.RotateY(PI);
                }
                Place(wood,"#d6b894",display,.52f,FinishKind.Wood);
                Place(steel,"#b5b6a9",display,.49f,FinishKind.Iron);
                Place(ceramic,"#ced3bd",display,.45f,FinishKind.Ceramic);
                Place(rag,"#f5e5c3",display,.41f,FinishKind.Fabric);
                Place(hardware,"#e3dfc8",display,.35f,FinishKind.Paint);
                Place(rubber,"#c6c3b4",display,.58f,FinishKind.Rubber);
            }
        }
    }

    // A stuffed rice sack has four broad bulged faces, collapsed shoulders,
    // two sewn welts and a narrow drawn mouth. Heights and widths in metres.
    private static void KAV2BerasSack(Joinery cloth,Vector3 at,float w,float d,float h,string color, int seed)
    {
        const int n=12;var profile=new[]{(.07f,.73f),(.20f,.92f),(.43f,1f),(.71f,.94f),(.87f,.77f),(1f,.15f)};
        var rr=new Vector3[profile.Length,n];Color basec=new(color);
        for(int i=0;i<profile.Length;i++)for(int j=0;j<n;j++){
            var (t,r)=profile[i];float a=j*Tau/n;
            float XX(float v)=>CopySign(Pow(Abs(v),.66f),v);
            float wig=1f+.025f*Sin(.9f*seed+j*4.41f+i*.65f);
            rr[i,j]=at+new Vector3(XX(Cos(a))*r*w*.50f*wig+t*.023f,
                                  h*t+.012f*Sin(2*a+seed)*Sin(t*PI),
                                  XX(Sin(a))*r*d*.50f*wig+.009f*Sin(t*PI));
        }
        for(int i=0;i<profile.Length-1;i++)for(int j=0;j<n;j++){
            int k=(j+1)%n;var pigment=basec.Darkened((j%4)*.017f);
            cloth.Shape.Quad(rr[i,j],rr[i,k],rr[i+1,k],rr[i+1,j],pigment);
        }
        for(int j=0;j<n;j++){
            int k=(j+1)%n;
            cloth.Shape.Tri(at,rr[0,k],rr[0,j],basec);
            cloth.Shape.Tri(at+new Vector3(.022f,h+.005f,0),rr[5,j],rr[5,k],basec);
        }
        foreach(int j in new[]{0,6})for(int i=0;i<4;i++)cloth.Beam(rr[i,j],rr[i+1,j],.0038f,"#a59471",4);
        var mid=at+new Vector3(.021f,h*.987f,0);
        cloth.Beam(mid+new Vector3(-w*.080f,0,0),mid+new Vector3(w*.08f,0,0),.008f,"#80674a",5);
        cloth.Beam(mid,mid+new Vector3(w*.128f,-.037f,d*.074f),.0038f,"#9c8263",4);
        // Four centimetre stitched two-tone stripe, not a brand texture.
        for(int j=1;j<5;j++){
            var p=rr[2,j];var q=rr[2,j+1];var a=p.Lerp(rr[3,j],.155f);var b=q.Lerp(rr[3,j+1],.155f);
            var scale=new Vector3(.004f,.001f,.004f);var mid2=(p+q)*.5f-at;
            var v=new Vector3(mid2.X,0,mid2.Z).Normalized()*scale;
            cloth.Shape.FlatQuad(p+v,q+v,b+v,a+v,new(seed%2==0?"#827a62":"#8d896e"));
        }
    }

    private static void KAV2LoadCart(Joinery wood,Joinery iron,Joinery rag,Joinery rubber){
        // A narrow two-wheel sack truck: tread wraps an actual axle, shoe rests
        // on the ground, and both handles grow out of the loaded back frame.
        const float z=-.154f,cy=.132f,rad=.119f;
        iron.Beam(new(-.27f,cy,z),new(.27f,cy,z),.025f,"#737e75",7);
        foreach(float x in new[]{-.223f,.223f}){
            for(int j=0;j<14;j++){
                float a=j*Tau/14,b=(j+1)*Tau/14;Vector3 Rim(float t,float r)=>new(x,cy+r*Sin(t),z+r*Cos(t));
                rubber.Beam(Rim(a,rad),Rim(b,rad),.020f,"#454b49",5);
                iron.Beam(Rim(a,rad*.65f),Rim(b,rad*.65f),.010f,"#91958c",4);
                if((j&1)==0)iron.Beam(new(x,cy,z),Rim(a,rad*.73f),.009f,"#839086",4);
            }
            var foot=new Vector3(x*.83f,.06f,z+.022f);var grip=new Vector3(x*.83f,1.03f,z-.128f);
            iron.Beam(foot,grip,.018f,"#68877c",6);
            rubber.Beam(grip,grip+new Vector3(0,.020f,-.035f),.023f,"#484e49",6);
        }
        iron.Plank(0,.050f,-.003f,.427f,.033f,.32f,"#868c79");
        for(int j=0;j<4;j++){
            float t=.15f+j*.17f;
            wood.Plank(0,t,z+.018f-.13f*t,.354f,.047f,.024f,"#998267");
        }
        KAV2BerasSack(rag,new(0,.066f,-.010f),.375f,.277f,.51f,"#c8bba0",7);
    }

    private static void KAV2RinseRail(Joinery wood,Joinery iron,Joinery tile,Joinery cloth,Joinery paint){
        // Purpose-built work direction: wet rinse at left, drained ribbed board
        // at right, dry garments above. The low screen shades the domestic back,
        // without a wall across the entrance or a toilet discharging to water.
        void P(Joinery j,float x,float y,float z,float w,float h,float d,string c)=>j.Plank(x,y,z,w,h,d,c);
        void Pipe(float x,float y,float z,float tx,float ty,float tz,float r,string c)=>
            iron.Beam(new(x,y,z),new(tx,ty,tz),r,c,8);
        P(tile,0,.33f,-.181f,1.10f,.66f,.47f,"#8c9991");
        P(tile,-.177f,.661f,-.175f,.668f,.031f,.414f,"#87a39b");
        tile.Shape.Runoff=.55f;
        P(tile,-.174f,.710f,.036f,.68f,.145f,.045f,"#abc7b8");
        P(tile,-.174f,.71f,-.384f,.68f,.145f,.041f,"#a0b7a9");
        foreach(float x in new[]{-.496f,.155f})P(tile,x,.71f,-.171f,.041f,.146f,.427f,"#9db9b0");
        // Raised, sloping washboard faces the tub. Water returns via a real
        // wall-hugging waste elbow rather than speculative discharge to river.
        for(int j=0;j<7;j++)P(tile,.19f+j*.049f,.693f+j*.008f,-.17f,.043f,.053f,.399f,
            (j%2==0?"#83a29e":"#a7beb2"));
        tile.Shape.Runoff=0;
        Pipe(-.36f,.65f,-.400f,-.36f,1.018f,-.400f,.019f,"#838f85");
        Pipe(-.36f,1.018f,-.400f,-.36f,1.018f,-.21f,.018f,"#849084");
        Pipe(-.36f,1.018f,-.21f,-.36f,.968f,-.21f,.015f,"#a6a993");
        Pipe(-.36f,.982f,-.39f,-.36f,1.066f,-.39f,.008f,"#909384");
        Pipe(-.399f,1.07f,-.39f,-.321f,1.07f,-.39f,.008f,"#799584");
        Pipe(.55f,.59f,-.303f,.55f,.19f,-.303f,.018f,"#999d91");
        Pipe(.55f,.19f,-.303f,.55f,.19f,-.389f,.018f,"#999d91");
        Pipe(.55f,.19f,-.389f,.55f,.041f,-.389f,.018f,"#999d91");
        foreach(float x in new[]{-.50f,.49f})Pipe(x,.767f,-.399f,x,1.81f,-.399f,.014f,"#64816c");
        Pipe(-.51f,1.81f,-.399f,.5f,1.81f,-.399f,.012f,"#738d77");
        foreach(var (x,w,h,c) in new[]{(-.29f,.285f,.55f,"#7b94a0"),(.134f,.30f,.40f,"#ce9672")}){
            for(int i=0;i<8;i++){
                float a=x-w*.5f+w*i/8,b=x-w*.5f+w*(i+1)/8;
                Vector3 T(float u,float y)=>new(u,y,-.389f+.016f*Cos((u-x)*74f)+.019f*(1.81f-y)/h);
                cloth.Shape.Flex=p=>Mathf.Clamp((1.81f-p.Y)/h,0,1)*.023f;
                cloth.Shape.FlatQuad(T(a,1.807f),T(b,1.807f),T(b,1.807f-h),T(a,1.807f-h),new(c));
                cloth.Shape.Flex=null;
            }
            foreach(float dx in new[]{-.33f,.33f})P(wood,x+w*dx,1.815f,-.395f,.021f,.054f,.019f,"#b99764");
        }
        P(paint,.40f,.796f,-.31f,.13f,.044f,.068f,"#a3baa8");
    }
}
