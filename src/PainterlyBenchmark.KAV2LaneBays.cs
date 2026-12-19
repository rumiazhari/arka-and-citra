using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Some rear elevations actually face a second gang. Treat that as a lived
    // street frontage only when the SURVEY contains a sufficiently parallel
    // street near the wall and the available air slot is demonstrably free.
    // A bare party wall isn't a spare billboard.
    private enum KAV2LaneUse { None, Dapur, Keluarga, Cuci, Barber, Toko, Jahit }
    private readonly record struct KAV2LaneBay(int Edge,Vector2 Mid,Vector2 Along,Vector2 Normal,
        float Half,float L,float R,float Sill,float Head,float Recess,float Z,float EL,float ER,
        float Spring,float Eave,float Elbow,float FrontLip,float FrontInset,KAV2LaneUse Role,float Road){
        public bool Active=>Role!=KAV2LaneUse.None;
        public Vector2 At(float x,float z)=>Mid+Along*x+Normal*z;
        public Vector2 Corner=>At(Elbow*Half,0);
    }
    private readonly Dictionary<int,KAV2LaneBay[]> kav2LaneBays=new();
    private bool KAV2SkyClear(Persil h,Vector2[] hull)
    {
        // An overhang may shade walkable ground, but may not clip its neighbour.
        // A small pad around every edge also rejects collinear wall contacts.
        if(kaLotCells.Count==0)_=KAV2WallMate(h,h.Door);
        Rect2 box=new(hull[0],Vector2.Zero);foreach(var p in hull)box=box.Expand(p);
        box=box.Grow(.065f);var lo=KAV2FootCell(box.Position);var hi=KAV2FootCell(box.End);
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++){
            if(!kaLotCells.TryGetValue(new(x,y),out var lot))continue;
            foreach(var neighbour in lot){
                if(neighbour.H==h || !box.Intersects(neighbour.Bounds,true))continue;
                var v=neighbour.H.V;
                if(Geometry2D.IsPointInPolygon(hull[0],v) || Geometry2D.IsPointInPolygon(v[0],hull))return false;
                for(int i=0;i<hull.Length;i++)for(int k=0;k<v.Length;k++)
                    if(KADensitySegments(hull[i],hull[(i+1)%hull.Length],v[k],v[(k+1)%v.Length])<.052f)return false;
            }
        }
        return true;
    }
    private static Vector2[] KAV2SideEnvelope(KAV2LaneBay q)=>
        [q.At(q.EL,.015f),q.At(q.ER,.015f),q.At(q.ER,q.Z+.022f),q.At(q.EL,q.Z+.022f)];
    private static Vector2[] KAV2TurnEnvelope(Persil h,KAV2LaneBay q){
        var c=q.Corner;var f=h.Out;var inboard=(h.Door-c).Normalized()*q.FrontInset;
        return [c+inboard+f*.016f,c,c+q.Normal*q.Z,c+q.Normal*q.Z+f*q.FrontLip,c+inboard+f*q.FrontLip];
    }
    private KAV2LaneBay[] KAV2SideBaysFor(Persil h)
    {
        if(kav2LaneBays.TryGetValue(h.Key,out var known))return known;
        var v=h.V;var result=new KAV2LaneBay[v.Length];
        if(h.Use>=15)return kav2LaneBays[h.Key]=result;
        float frontWidth=-1;
        for(int i=1;i<v.Length;i++){
            var a=v[i];var b=v[(i+1)%v.Length];float half=a.DistanceTo(b)*.5f;
            if(half<1.32f)continue;
            var mid=(a+b)*.5f;var u=a.DirectionTo(b);var n=u.Orthogonal();
            float best=2.31f;float road=0;
            foreach(var (pa,pb,width) in KAV2StreetEdges(mid+n*.9f)){
                float ds=pa.DistanceSquaredTo(pb);if(ds<.05f)continue;
                if(Abs((pb-pa).Dot(u))<.64f*Sqrt(ds))continue;
                var delta=Geometry2D.GetClosestPointToSegment(mid,pa,pb)-mid;
                float outward=delta.Dot(n),d=delta.Length();
                if(outward<.08f || outward<d*.72f)continue;
                float gap=d-width*.5f;
                if(gap<best){best=gap;road=width;}
            }
            if(road<1 || best>2.05f)continue;
            for(int j=-1;j<=1;j++)if(KAV2WallMate(h,mid+u*j*Min(half*.65f,1.2f)+n*.09f)!=null){road=0;break;}
            if(road==0)continue;
            bool joins=i==1||i==v.Length-1;
            float elbow=joins && h.Use>0 ? (i==1?-1:1) :0;
            KAV2LaneUse role=h.Use switch{
                4=>KAV2LaneUse.Barber,2 or 6 or 11=>KAV2LaneUse.Cuci,7=>KAV2LaneUse.Jahit,
                1 or 3 or 5 or 8 or 12 or 13 or 14=>KAV2LaneUse.Toko,9 or 10=>KAV2LaneUse.Toko,
                _=>((h.Key/9)%3) switch {0=>KAV2LaneUse.Cuci,1=>KAV2LaneUse.Keluarga,_=>KAV2LaneUse.Dapur}
            };
            float w=Min(half*(h.Use>0?1.34f:1.22f),
                role==KAV2LaneUse.Barber?2.62f:role==KAV2LaneUse.Keluarga?1.92f:2.16f);
            float c=((h.Key+i)%2==0?-1:1)*Min(.24f,half-w*.5f-.16f);
            float l=c-w/2,r=c+w/2,sill=role switch{
                KAV2LaneUse.Keluarga=>.87f,KAV2LaneUse.Cuci=>1.12f,KAV2LaneUse.Barber=>.82f,_=>.955f};
            float t=role==KAV2LaneUse.Keluarga?2.06f:role==KAV2LaneUse.Barber?2.135f:1.985f;
            float z=Min(role==KAV2LaneUse.Keluarga?.72f:.92f,Max(.31f,.235f*road+.25f*Max(best,0)));
            float reach=h.Use>0?Min(half-.115f,2.11f):Min(half-.14f,w*.5f+.26f);
            float el=Max(-half+.14f,c-reach),er=Min(half-.14f,c+reach);
            if(elbow<0)el=-half;if(elbow>0)er=half;
            float spring=h.Use>0?2.68f:role==KAV2LaneUse.Cuci?2.59f:2.62f;
            bool isService=h.Use is 2 or 6 or 9 or 11;
            float eave=h.Use>0?(h.Use>=14?2.63f:isService?2.55f:2.52f):spring-.146f;
            float frontLip=0,frontInset=0;
            if(elbow!=0){
                if(frontWidth<0)frontWidth=KAV2RoadWidthAt(h.Door+h.Out*.35f);
                frontLip=Min(frontWidth*.26f,h.Use>=14?.95f:isService?.78f:1.07f);
                frontInset=h.Width/2-Min(h.Width*.46f,3.45f);
            }
            var trial=new KAV2LaneBay(i,mid,u,n,half,l,r,sill,t,.29f,z,el,er,spring,eave,
                elbow,frontLip,frontInset,role,road);
            if(elbow!=0 && !KAV2SkyClear(h,KAV2TurnEnvelope(h,trial)))
                trial=trial with {Elbow=0,EL=Max(el,-half+.155f),ER=Min(er,half-.155f)};
            if(!KAV2SkyClear(h,KAV2SideEnvelope(trial))){
                trial=trial with {Elbow=0,Z=Min(.38f,z),EL=Max(l-.09f,-half+.16f),ER=Min(r+.09f,half-.16f)};
                if(!KAV2SkyClear(h,KAV2SideEnvelope(trial)))continue;
            }
            result[i]=trial;
        }
        return kav2LaneBays[h.Key]=result;
    }

    private static void KAV2SideBand(KAV2LaneBay q,float foot,float top,Action<float,float,float,float> rect)
    {
        rect(-q.Half,q.L,foot,top);rect(q.R,q.Half,foot,top);
        rect(q.L,q.R,foot,q.Sill);rect(q.L,q.R,q.Head,top);
    }
    private static void KAV2BuildLaneBay(Persil home,KAV2LaneBay q,float baseY,bool detail,
        Joinery wall,Joinery wood,Joinery zinc,Joinery fittings)
    {
        if(!q.Active)return;
        Vector3 P(float x,float y,float z){var v=q.At(x,z);return new(v.X,y+baseY,v.Y);}
        Vector3 V(Vector2 a,float y)=>new(a.X,baseY+y,a.Y);
        void Quad(Joinery j,Vector3 a,Vector3 b,Vector3 c,Vector3 d,string color)=>
            j.Shape.FlatQuad(a,b,c,d,new(color));
        void Face(Joinery j,float a,float b,float y,float t,float d,string color)=>
            Quad(j,P(a,y,d),P(b,y,d),P(b,t,d),P(a,t,d),color);
        void Side(Joinery j,float x,float y,float t,float z0,float z1,string color)=>
            Quad(j,P(x,y,z0),P(x,y,z1),P(x,t,z1),P(x,t,z0),color);
        void Deck(Joinery j,float a,float b,float y,float near,float far,string color)=>
            Quad(j,P(a,y,near),P(b,y,near),P(b,y,far),P(a,y,far),color);
        float l=q.L,r=q.R,mid=(l+r)*.5f,s=q.Sill,t=q.Head,z=-q.Recess,w=r-l;
        string woodCol=q.Role is KAV2LaneUse.Cuci or KAV2LaneUse.Barber?"#546d63":"#775b42";
        string lip=q.Role==KAV2LaneUse.Keluarga?"#998566":"#909991";
        string sheet=q.Role==KAV2LaneUse.Keluarga?"#817865":KAFrontTin[(home.Key/19)%KAFrontTin.Length];
        string back=q.Role switch{KAV2LaneUse.Cuci=>"#8a9d90",KAV2LaneUse.Dapur=>"#a49a83",
            KAV2LaneUse.Barber=>"#95a49b",KAV2LaneUse.Keluarga=>"#564e42",_=>"#8b8e79"};
        Face(wood,l,r,s,t,z,back);Side(wood,l,s,t,z,0,woodCol);Side(wood,r,s,t,z,0,woodCol);
        Deck(wood,l,r,t,z,.018f,woodCol);Deck(fittings,l-.043f,r+.043f,s,z,.081f,lip);
        Face(wood,l-.043f,r+.043f,s-.041f,s+.004f,.082f,woodCol);
        // Shallow counter recess has a threshold and shadow of its own, but
        // cannot be entered through an unstreamed window. No walk state changes.
        bool shop=q.Role is KAV2LaneUse.Barber or KAV2LaneUse.Toko or KAV2LaneUse.Jahit;
        float panel=shop?.24f*w:.205f*w,bl=home.Key%2==0?l:r-panel,br=bl+panel;
        Face(wood,bl,br,s+.028f,t-.038f,-.033f,woodCol);
        if(detail){
            int boards=Math.Clamp((int)Round(panel/.095f),3,9);
            for(int i=0;i<boards;i++){
                float a=Mathf.Lerp(bl,br,(float)i/boards),b=Mathf.Lerp(bl,br,(float)(i+1)/boards);
                Face(wood,a+.006f,b-.006f,s+.044f,t-.051f,-.023f,i%2==0?"#819183":woodCol);
            }
            Face(fittings,l-.018f,r+.018f,t-.029f,t+.025f,.01f,lip);
            switch(q.Role){
                case KAV2LaneUse.Dapur:
                case KAV2LaneUse.Cuci:{
                    // Tiled backs and rack are wholly *behind* the wall plane;
                    // a kitchen has cookware; the wet niche has a basin and tap.
                    int cols=Math.Clamp((int)Ceiling(w/.28f),4,10);
                    for(int col=0;col<cols;col++)for(int row=0;row<2;row++){
                        float a=Mathf.Lerp(l,r,(float)col/cols),b=Mathf.Lerp(l,r,(float)(col+1)/cols);
                        Face(fittings,a+.006f,b-.006f,s+.015f+.22f*row,s+.227f+.22f*row,z+.007f,
                            (col+row)%4==0?"#a3aaa0":q.Role==KAV2LaneUse.Dapur?"#cec3a1":"#b4c4b4");
                    }
                    if(q.Role==KAV2LaneUse.Dapur){
                        float k=mid-.08f*w,hv=s+.32f;
                        Deck(wood,k-w*.22f,k+w*.25f,hv,z+.012f,-.055f,woodCol);
                        Face(wood,k-w*.22f,k+w*.25f,hv-.035f,hv,-.055f,woodCol);
                        for(int j=0;j<3;j++){
                            float x=k+(j-1)*.132f,rz=z+.09f,rr=j==0?.049f:.061f,ht=.12f+.027f*(j%2);
                            fittings.Beam(P(x,hv,rz),P(x,hv+ht,rz),rr,j==1?"#ab9277":"#bcc0a9",8);
                            zinc.Beam(P(x,hv+ht,rz),P(x,hv+ht+.017f,rz),rr*1.05f,"#6f776e",8);
                        }
                    }else{
                        // Three-dimensional rectangular basin with a lowered
                        // base and raised rim, not a painted circular sticker.
                        float a=mid-.30f*w,b=mid+.10f*w,n=z+.033f,far=-.045f;
                        Deck(fittings,a,b,s+.027f,n,far,"#748a7d");
                        foreach(float x in new[]{a,b})Side(fittings,x,s+.026f,s+.117f,n,far,"#d1d2bc");
                        Face(fittings,a,b,s+.026f,s+.117f,far,"#aeb8a8");
                        Face(fittings,a,b,s+.026f,s+.117f,n,"#c8c9ab");
                        zinc.Beam(P(a+.07f,s+.10f,n),P(a+.07f,s+.32f,n),.014f,"#7b867b",5);
                        zinc.Beam(P(a+.07f,s+.32f,n),P(a+.07f,s+.32f,n+.073f),.014f,"#828f85",5);
                    }
                    break;
                }
                case KAV2LaneUse.Keluarga:{
                    // Hinged timber jalousies project from an actual rail. Their
                    // openings remain visible from either direction down the lane.
                    float c=mid-.06f*w,a=c-w*.227f,b=c+w*.227f;
                    int n=7;
                    for(int j=0;j<n;j++){
                        float y=s+.14f+(t-s-.25f)*j/n;
                        Quad(wood,P(a,y,-.20f),P(b,y,-.20f),P(b,y+.067f,-.094f),P(a,y+.067f,-.094f),"#a58963");
                    }
                    foreach(float x in new[]{a,b})Side(wood,x,s+.08f,t-.07f,-.188f,-.077f,woodCol);
                    break;
                }
                case KAV2LaneUse.Barber:{
                    // Actual reflective-toned pane, backed and framed; do not
                    // duplicate the seat/station on the working public frontage.
                    float a=mid-.27f*w,b=mid+.2f*w;
                    Face(wood,a-.028f,b+.028f,s+.145f,t-.127f,z+.016f,"#68533e");
                    Face(fittings,a,b,s+.168f,t-.15f,z+.022f,"#9caba6");
                    Quad(fittings,P(a,s+.17f,z+.026f),P(a+.17f*w,s+.17f,z+.026f),
                        P(b,t-.155f,z+.026f),P(b-.17f*w,t-.155f,z+.026f),"#adb8ad");
                    Deck(wood,a-.07f,b+.07f,s+.13f,z+.014f,-.058f,woodCol);
                    Face(wood,a-.07f,b+.07f,s+.088f,s+.13f,-.058f,woodCol);
                    break;
                }
                default:{
                    float c=mid+.08f*w,half=.23f*w;
                    Deck(wood,c-half,c+half,s+.34f,z+.018f,-.078f,woodCol);
                    for(int j=0;j<3;j++){
                        float x=c+(j-1)*.106f;
                        fittings.Beam(P(x,s+.348f,z+.116f),P(x,s+.49f,z+.116f),.038f,
                            j==0?"#b19d74":"#969d87",7);
                    }
                    break;
                }
            }
        }
        // Distinct overhead mass and an actual deep soffit at both LODs.
        float el=q.EL,er=q.ER,e=q.Eave,h=q.Spring,d=q.Z;
        Quad(zinc,P(el,h,0),P(er,h,0),P(er,e,d),P(el,e,d),sheet);
        Quad(wood,P(er,h-.061f,0),P(el,h-.061f,0),P(el,e-.061f,d),P(er,e-.061f,d),"#736957");
        Face(zinc,el,er,e-.065f,e+.007f,d,lip);
        foreach(float x in new[]{el,er})Quad(zinc,P(x,h,0),P(x,e,d),P(x,e-.061f,d),P(x,h-.061f,0),lip);
        if(detail){
            int seams=Math.Clamp((int)Ceiling((er-el)/.50f),3,12);
            for(int k=1;k<seams;k++){
                float x=Mathf.Lerp(el,er,(float)k/seams);
                Quad(zinc,P(x,h+.009f,0),P(x+.026f,h+.009f,0),P(x+.026f,e+.008f,d),P(x,e+.008f,d),lip);
            }
            foreach(float x in new[]{el+.16f,er-.16f}){
                wood.Beam(P(x,h-.081f,.022f),P(x,e-.082f,d-.037f),.038f,"#6b5d4d",4);
                wood.Beam(P(x,Min(h-.145f,2.34f),.018f),P(x,e-.099f,d*.69f),.035f,"#6c5b47",4);
            }
        }
        if(q.Elbow==0)return;
        var c0=q.Corner;var f=home.Out;var v0=c0+(home.Door-c0).Normalized()*q.FrontInset;
        var v1=v0+f*q.FrontLip;var mit=c0+f*q.FrontLip+q.Normal*d;var end=c0+q.Normal*d;
        void FrontPiece(float dy,string color){
            Quad(zinc,V(v0,h+dy),V(c0,h+dy),V(mit,e+dy),V(v1,e+dy),color);
            zinc.Shape.FlatTri(V(c0,h+dy),V(end,e+dy),V(mit,e+dy),new Color(color));
        }
        FrontPiece(0,sheet);FrontPiece(-.06f,"#746854");
        Quad(zinc,V(v1,e),V(mit,e),V(mit,e-.06f),V(v1,e-.06f),lip);
        Quad(zinc,V(mit,e),V(end,e),V(end,e-.06f),V(mit,e-.06f),lip);
        if(detail)zinc.Beam(V(c0,h+.015f),V(mit,e+.015f),.021f,"#a2a598",5);
    }

    private void KAV2CheckLaneBays()
    {
        int made=0,elbows=0,checks=0;var roles=new HashSet<KAV2LaneUse>();var rw=new HashSet<int>();
        // Include all originally published eye-level street frames, independently
        // identified via rays from logged camera poses to real parcel polygons.
        // These are checks only, NOT hardcoded geometry placement decisions.
        var witnesses=new (int id,int edge)[]{(431565,2),(901977,2),(364393,7),(41006,3)};
        foreach(var (id,edge) in witnesses){
            var home=parcels.Find(h=>h.Key==id)!;var q=KAV2SideBaysFor(home)[edge];
            if(!q.Active)throw new InvalidOperationException($"KAV2 saksi gang {id}/{edge} masih dinding kosong");
        }
        foreach(var home in parcels){
            if(!kav2LaneBays.TryGetValue(home.Key,out var bays))continue;
            foreach(var q in bays){
                if(!q.Active)continue;
                if(q.EL < -q.Half-.001f || q.ER>q.Half+.001f || q.EL>q.L || q.ER<q.R ||
                   q.Z<.30f || q.Recess<.24f || q.EL>=q.ER || q.Road<1f ||
                   !KAV2SkyClear(home,KAV2SideEnvelope(q)))
                    throw new InvalidOperationException($"KAV2 serambi gang tidak muat {home.Key}/{q.Edge}");
                if(q.Elbow!=0){
                    if(!KAV2SkyClear(home,KAV2TurnEnvelope(home,q)))throw new InvalidOperationException($"KAV2 siku gang masuk tetangga {home.Key}");
                    elbows++;
                }
                made++;rw.Add(home.RW);
                if(!roles.Add(q.Role))continue;
                float area=0,foot=-.25f,height=4.1f;
                KAV2SideBand(q,foot,height,(l,r,y,t)=>{if(r<=l || t<=y)throw new InvalidOperationException("KAV2 tembok terbalik");area+=(r-l)*(t-y);});
                if(Abs(area-(q.Half*2*(height-foot)-(q.R-q.L)*(q.Head-q.Sill)))>.00014f)
                    throw new InvalidOperationException($"KAV2 kehilangan dinding {home.Key}");
                foreach(bool detail in new[]{true,false}){
                    var j=new Joinery();KAV2BuildLaneBay(home,q,0,detail,j,j,j,j);
                    using var mesh=j.Shape.Finish();using var arrays=mesh.SurfaceGetArrays(0);
                    var vertices=arrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                    float deepest=0,widest=0;
                    foreach(var v in vertices){
                        float z=(new Vector2(v.X,v.Z)-q.Mid).Dot(q.Normal);
                        if(z>.165f && v.Y<2.26f || v.Y<q.Sill-.06f || v.Y>q.Spring+.065f)
                            throw new InvalidOperationException($"KAV2 jarak langit/bahu {home.Key}/{q.Edge}, {v}");
                        deepest=Min(deepest,z);widest=Max(widest,z);
                    }
                    if(deepest>-.27f || widest<q.Z-.018f || vertices.Length>5200)
                        throw new InvalidOperationException($"KAV2 bayang/ceruk hilang {home.Key}");
                    checks++;
                }
            }
        }
        if(made<35 || elbows<2 || roles.Count<4 || checks!=roles.Count*2)
            throw new InvalidOperationException($"KAV2 sisi terlindungi kurang: {made}/{elbows}/{roles.Count}");
        GD.Print($"KAV2_SISIGANG selasar={made} siku={elbows} jenis={roles.Count} mesh={checks} rw_terlihat={rw.Count} saksi={witnesses.Length}");
    }
}
