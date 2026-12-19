using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // A hatch must belong to an actual fitted counter, not float inside the
    // shop sign or open onto the generic lane. Near shells only; in far LOD
    // the wall is deliberately solid (the counter isn't streamed there).
    private readonly record struct KAV2Hatch(float L,float R,float Sill,float Head,float Pocket,int Use){
        public bool Active=>R-L>.59f;
        public int Side=>L>0?1:-1;
    }
    private readonly Dictionary<int,KAV2Hatch> kav2RealHatches=new();
    private KAV2Hatch KAV2ServingOpening(Persil h)
    {
        if(!h.Detail || h.Width<=3.6f || h.RoadWidth<2.2f ||
            h.Use is not (1 or 3 or 5 or 6 or 7 or 8 or 10 or 11 or 12 or 13 or 14))return default;
        float span=Min(h.Width*.5f-.95f,2.29f),side=h.Key%2==0?1:-1;
        var fitted=KAV2FitFront(h,side*(.84f+span*.5f),span);
        if(fitted==null)return default;
        // +x on façade is opposite +x at the public working counter.
        float c=-fitted.X,w=Min(fitted.W-.10f,h.Use is 6 or 7 or 10?.98f:1.56f);
        float l=Max(-h.Width*.5f+.18f,c-w/2),r=Min(h.Width*.5f-.18f,c+w/2);
        if(c>0)l=Max(l,h.EntryWidth*.5f+.20f);else r=Min(r,-h.EntryWidth*.5f-.20f);
        if(r-l<=.595f)return default;
        float sill=h.Use switch{14=>.865f,6=>.91f,7=>.92f,11=>.96f,10=>.99f,_=>.945f};
        float head=h.Use is 6 or 7 or 10 ? 1.89f:2.045f;
        var hch=new KAV2Hatch(l,r,sill,head,h.Use is 6 or 7 or 10?.235f:.315f,h.Use);
        kav2RealHatches[h.Key]=hch;
        return hch;
    }

    // Lay out the ground wall around two separate openings: the door and,
    // where material dimensions allow, a hatch. These four piers are part of
    // the actual wall mesh (not window cards pasted over an unbroken wall).
    private static void KAV2PierBand(float width,float door,KAV2Hatch h,Action<float,float,float,float> solid)
    {
        void Rect(float l,float r,float low,float high){
            if(r-l>.00001f && high>low)solid(l,r,low,high);
        }
        foreach(int sign in new[]{-1,1}){
            float a=sign<0?-width/2:door/2,b=sign<0?-door/2:width/2;
            if(!h.Active || sign!=h.Side){Rect(a,b,-.24f,2.25f);continue;}
            Rect(a,h.L,-.24f,2.25f);Rect(h.R,b,-.24f,2.25f);
            Rect(h.L,h.R,-.24f,h.Sill);Rect(h.L,h.R,h.Head,2.25f);
        }
    }

    // Recessed, closed cabinet returns keep a view from the street truthful
    // when the full room has streamed out. The partly open shutter, track and
    // cill are fixed to the building; stock/tables outside belong to StreetTrade.
    private static void KAV2HatchJoinery(KAV2Hatch h,Func<float,float,float,Vector3> p,Joinery timber,Joinery fixtures)
    {
        if(!h.Active)return;
        float l=h.L,r=h.R,w=r-l,y=h.Sill,t=h.Head,d=-h.Pocket,m=(l+r)/2;
        void Q(Joinery j,Vector3 a,Vector3 b,Vector3 c,Vector3 e,string col)=>j.Shape.FlatQuad(a,b,c,e,new(col));
        void Front(Joinery j,float a,float b,float y0,float y1,float z,string col)=>
            Q(j,p(a,y0,z),p(b,y0,z),p(b,y1,z),p(a,y1,z),col);
        void Shelf(Joinery j,float a,float b,float level,float z0,float z1,string col)=>
            Q(j,p(a,level,z0),p(b,level,z0),p(b,level,z1),p(a,level,z1),col);
        void Jamb(Joinery j,float a,float low,float high,float z0,float z1,string col)=>
            Q(j,p(a,low,z0),p(a,low,z1),p(a,high,z1),p(a,high,z0),col);

        bool service=h.Use is 6 or 7 or 10 or 11;
        string dark=service?"#5b6862":"#665443",edge=service?"#99a398":"#af936b",lined=service?"#819087":"#b2a17e";
        // Four returns and the counter back. The wall behind this pocket is
        // intentionally opaque; it isn't a false view into a generated room.
        Front(timber,l,r,y,t,d,dark);
        Jamb(timber,l,y,t,d,0,lined);Jamb(timber,r,y,t,d,0,lined);
        Shelf(timber,l,r,t,d,.014f,dark);
        Shelf(fixtures,l-.036f,r+.036f,y+.016f,d,.068f,edge);
        Front(timber,l-.036f,r+.036f,y-.038f,y+.017f,.068f,dark);
        // A partially slid screen sits in one track, covering between a fifth
        // and a third of the aperture rather than the worker's whole view.
        float cut=w*(service?.29f:.225f),bl=h.Side>0?r-cut:l,br=h.Side>0?r:l+cut;
        Front(timber,bl,br,y+.044f,t-.042f,-.051f,service?"#728380":"#967750");
        int slats=Math.Max(2,(int)Ceiling((br-bl)/.092f));
        for(int k=1;k<slats;k++){
            float x=bl+(br-bl)*k/slats;
            Front(timber,x-.005f,x+.005f,y+.048f,t-.045f,-.045f,dark);
        }
        Front(fixtures,l-.018f,r+.018f,t-.032f,t+.016f,.019f,edge);
        timber.Beam(p(h.Side>0?bl+.022f:br-.022f,y+.38f,-.028f),
            p(h.Side>0?bl+.022f:br-.022f,y+.51f,-.028f),.009f,"#a99c82",5);
        // Service collection and food preparation occupy differently scaled
        // fittings behind the counter. Only a short run of shelving so no
        // frame blocks the human handoff at the other side.
        float workC=m-h.Side*.13f*w,half=w*.24f;
        float row=h.Use is 6 or 7 ? y+.25f:y+.47f;
        Shelf(timber,workC-half,workC+half,row,d+.006f,d+.113f,edge);
        Front(timber,workC-half,workC+half,row-.028f,row,d+.113f,edge);
        if(h.Use is 6 or 7){
            // Labeled collection pigeonholes, not packets at a food counter.
            float a=workC-half,sz=2*half/3;
            for(int k=0;k<4;k++)Jamb(timber,a+k*sz,row,row+.198f,d+.008f,d+.105f,lined);
            Shelf(timber,a,workC+half,row+.198f,d+.006f,d+.11f,edge);
        }else if(h.Use==10){
            // A gridded receipt pad fixed to the wall (not a floating text sign).
            Front(fixtures,workC-.085f,workC+.086f,row+.02f,row+.208f,d+.01f,"#c3c1a1");
            Front(fixtures,workC-.069f,workC+.071f,row+.158f,row+.176f,d+.015f,"#607368");
        }else{
            for(int k=0;k<2;k++){
                float x=workC+half*((k==0?-.52f:.42f)),a=Min(.054f,w*.052f),z=d+.060f;
                fixtures.Beam(p(x,row+.004f,z),p(x,row+(k==0?.132f:.096f),z),a,k==0?"#bdaf8a":"#85958b",8);
                fixtures.Beam(p(x,row+(k==0?.132f:.096f),z),p(x,row+(k==0?.145f:.109f),z),a*1.04f,dark,8);
            }
        }
    }

    private void KAV2CheckHatches()
    {
        int tested=0,typ=0;var uses=new HashSet<int>();var rws=new HashSet<int>();
        var checkedKinds=new HashSet<int>();
        foreach(var h in parcels){
            if(!kav2RealHatches.TryGetValue(h.Key,out var a))continue;
            if(!kav2FrontByParcel.TryGetValue(h.Key,out var bay) || bay==null || !a.Active ||
               Abs((a.L+a.R)*.5f+bay.X)>.21f || a.L<-.5f*h.Width+.17f || a.R>.5f*h.Width-.17f ||
               Min(Abs(a.L),Abs(a.R))<h.EntryWidth*.5f+.195f || a.Sill<.85f || a.Head>2.1f)
                throw new InvalidOperationException($"KAV2 lubang jual tidak sama dengan meja / pintu {h.Key}");
            tested++;uses.Add(h.Use);rws.Add(h.RW);
            if(!checkedKinds.Add(h.Use))continue;
            float area=0;bool throughDoor=false,throughHatch=false;
            KAV2PierBand(h.Width,h.EntryWidth,a,(l,r,y,t)=>{
                area+=(r-l)*(t-y);
                if(l<0 && r>0 && y<1.25f && t>1.25f)throughDoor=true;
                float x=(a.L+a.R)*.5f;
                if(l<x && r>x && y<1.37f && t>1.37f)throughHatch=true;
            });
            if(Abs(area-((h.Width-h.EntryWidth)*2.49f-(a.R-a.L)*(a.Head-a.Sill)))>.00016f || throughDoor || throughHatch)
                throw new InvalidOperationException($"KAV2 tembok menutup lubang jual {h.Key}");
            var j=new Joinery();
            KAV2HatchJoinery(a,(x,y,z)=>new Vector3(x,y,z),j,j);
            using var mesh=j.Shape.Finish();var box=mesh.GetAabb();
            if(box.Position.Z>-.22f || box.End.Z>.071f || box.Position.X < a.L-.04f || box.End.X>a.R+.04f ||
               box.Position.Y<a.Sill-.041f || box.End.Y>a.Head+.022f)
                throw new InvalidOperationException($"KAV2 rongga pelayanan tak muat {h.Key} {box}");
            typ++;
        }
        if(tested<5 || typ<3)throw new InvalidOperationException($"KAV2 tidak ada cukup meja berlubang: {tested}/{typ}");
        GD.Print($"KAV2_LOKET ruang={tested} jenis={uses.Count} contoh_geometri={typ} rw_terlihat={rws.Count}");
    }
}
