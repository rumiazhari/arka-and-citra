using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Private working/rear spaces beyond the existing public safety rail. Not
    // claimable extra houses, and not a new path through the protected channel.
    private sealed record KaBankRoom(int Key,int Side,float Z0,float Z1,string Use,float Depth,float Floor,float Roof,int Partner){
        public float L=>Z1-Z0;
    }
    private sealed class KaBankMaterials{
        public readonly Joinery Timber=new(), Zinc=new(), Cloth=new(), Iron=new(), Clay=new(), Leaf=new(), Bed=new();
    }
    private readonly List<KaBankRoom> kaBankRooms=new();
    private int kaBankTris,kaBankVertices,kaBankSpills;
    private void KAV2BuildBankRooms()
    {
        // The original shared RNG also feeds unchanged roads/actors. Advance
        // exactly the 6,993 samples reserved by the old 850m waterfront pack;
        // new household forms use local keying only, never reroll the whole town.
        for(int n=0;n<6993;n++)rng.NextDouble();
        using var res=GetType().Assembly.GetManifestResourceStream("KABankRooms")
            ??throw new InvalidOperationException("Missing Kali Anyar bank rooms");
        using var doc=JsonDocument.Parse(res);var packs=new Dictionary<(int,int),KaBankMaterials>();
        var seen=new HashSet<int>();var homes=parcels.ToDictionary(h=>h.Key);KaBankRoom? last=null;
        foreach(var t in doc.RootElement.GetProperty("private").EnumerateArray()){
            KaBankRoom a=new(t[0].GetInt32(),t[1].GetInt32(),t[2].GetSingle(),t[3].GetSingle(),
                t[4].GetString()!,t[5].GetSingle(),t[6].GetSingle(),t[7].GetSingle(),t[8].GetInt32());
            if(!seen.Add(a.Key)|| !homes.TryGetValue(a.Key,out var h) || a.Side is not (-1 or 1)
               || a.L<1.3f||a.Z0<0||a.Z1>850 || a.Depth is <=.4f or >3.11f
               || (a.Z0<226.96f&&a.Z1>221.04f)||(a.Z0<603.96f&&a.Z1>598.04f)
               ||(last?.Side==a.Side&&last.Z1>a.Z0-.012f))
                throw new InvalidOperationException($"Invalid private bank room {a.Key}");
            float z=(a.Z0+a.Z1)/2;var bank=new Vector2(Kali(z)+(a.Side==1?-25f:0),z);
            if(RimDistance(h.V,bank)>7.5f || (a.Partner!=0 && (!homes.TryGetValue(a.Partner,out var source) || RimDistance(source.V,bank)>6.4f)))
                throw new InvalidOperationException($"Unconnected waterfront owner {a.Key}/{a.Partner}");
            var k=(a.Side,(int)(z/52));if(!packs.TryGetValue(k,out var kit))packs[k]=kit=new();
            last=a;
            // A yard over the water gives way to the footbridge built through it.
            if(KAJembatan.Any(b=>a.Z0<b+2.96f&&a.Z1>b-2.96f))continue;
            KaDrawBankRoom(a,h,kit);kaBankRooms.Add(a);
        }
        var root=Group("TepianDariPersil",Vector3.Zero);
        foreach(var (k,v) in packs){
            int i=0;foreach(var (j,finish) in new[]{
                 (v.Timber,FinishKind.Wood),(v.Zinc,FinishKind.Zinc),(v.Cloth,FinishKind.Fabric),
                 (v.Iron,FinishKind.Iron),(v.Clay,FinishKind.Ceramic),(v.Leaf,FinishKind.Leaf),(v.Bed,FinishKind.Paver)}){
                if(j.Shape.Triangles==0)continue;kaBankTris+=j.Shape.Triangles;
                var mesh=Authored(j.Shape,Vector3.Zero,"#e2d6c0",root,.39f,finish);
                mesh.Name=$"Tepi_{k.Item1}_{k.Item2}_{i++}";
                if(OS.GetCmdlineUserArgs().Contains("--cek-tepi-v2")){
                    var arr=mesh.Mesh.SurfaceGetArrays(0);
                    foreach(var vtx in arr[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array()){
                        kaBankVertices++;float depth=k.Item1*(vtx.X-Kali(vtx.Z)-(k.Item1==1?-25:0));
                        if(depth<-.42f||depth>3.55f || vtx.Z<-1 || vtx.Z>851 ||
                           KAJarakJembatan(vtx.Z)<1.9f){
                            if(kaBankSpills<12)GD.PrintErr($"KAV2TEPI_VERTEX side={k.Item1} pack={k.Item2} d={depth:F3} y={vtx.Y:F3} z={vtx.Z:F3} finish={finish}");
                            kaBankSpills++;
                        }
                    }
                }
            }
        }
        GD.Print($"KAV2TEPI premises={kaBankRooms.Count} material_sectors={packs.Count} occupied_m={kaBankRooms.Sum(r=>r.L):F1} north_rice={kaBankRooms.Count(r=>r.Partner==254811)} south_laundry={kaBankRooms.Count(r=>r.Key==547145&&r.Use=="jemur")} tris={kaBankTris}");
        if(OS.GetCmdlineUserArgs().Contains("--cek-tepi-v2"))Callable.From(KaProveRiverBanks).CallDeferred();
    }

    private void KaDrawBankRoom(KaBankRoom a,Persil h,KaBankMaterials s)
    {
        int key=a.Key;float len=a.L;
        float D(float u)=>a.Depth*(.89f+.08f*(key%3-1)*(2*u-1)+.075f*Sin(u*PI));
        Vector3 P(float u,float d,float y){float z=Mathf.Lerp(a.Z0,a.Z1,u);return new(Kali(z)+(a.Side==1?-25:0)+d*a.Side,-5.6f+y,z);}
        void Rod(Joinery m,float x,float d,float y,float xx,float dd,float yy,float r,string co,int n=6)
          =>m.Beam(P(x,d,y),P(xx,dd,yy),r,co,n);
        void Solid(Joinery m,float u,float v,float left,float right,float y,float t,string col){
            var c=new Color(col);var a0=P(u,left,y);var b=P(v,left,y);var cc=P(v,right,y);var d=P(u,right,y);
            var up=Vector3.Up*t;
            KaUpQuad(m.Shape,a0+up,b+up,cc+up,d+up,c);
            var q=new[]{a0,b,cc,d};if((b-a0).Cross(cc-a0).Y>0)Array.Reverse(q);
            for(int i=0;i<4;i++){var aa=q[i];var bb=q[(i+1)%4];m.Shape.FlatQuad(aa,bb,bb+up,aa+up,c.Darkened(i%2==0?.13f:.07f));}
        }
        string timber=(key%4) switch {0=>"#976d43",1=>"#887155",2=>"#a58159",_=>"#72604a"};
        float fy=a.Floor;
        if(a.Use is "talud" or "kebun"){
            // Revetment on an actually open frontage. Irregular steps, damp toe
            // and dry retaining coping are one continuous section to the land.
            int bays=Math.Max(2,(int)Ceiling(len/.9f));s.Bed.Shape.Runoff=.63f;
            for(int i=0;i<bays;i++){float u=(float)i/bays,v=(i+1f)/bays;
                for(int j=0;j<3;j++){
                    float t=(float)j/3,T=(j+1f)/3;
                    var a0=P(u,.065f+D(u)*t,-.34f-t*1.36f);var b0=P(v,.065f+D(v)*t,-.34f-t*1.36f);
                    var c0=P(v,.065f+D(v)*T,-.34f-T*1.36f);var d0=P(u,.065f+D(u)*T,-.34f-T*1.36f);
                    var color=new Color(j==2?"#645844":((key+i+j)%5==0?"#8f836a":"#786f5e"));
                    KaUpQuad(s.Bed.Shape,a0,b0,c0,d0,color);
                    // A few true raised stone lips break the slope, not a regular grid.
                    if((i+2*j+key)%5==0)Rod(s.Bed,u,.08f+D(u)*T,-.31f-T*1.36f,v,.08f+D(v)*T,-.31f-T*1.36f,.039f,"#927e62",5);
                }
            }
            s.Bed.Shape.Runoff=0;
            if(a.Use=="kebun" || h.Floors<2 && key%3==1){
                int stems=Math.Min(6,2+(int)(len*.38f));for(int k=0;k<stems;k++){
                    float u=.1f+.77f*(k+.4f)/stems,depth=.33f+.10f*(k%3),ht=.48f+.23f*((key+k)%7);
                    var root=P(u,depth,-.52f);s.Leaf.Beam(root,root+Vector3.Up*ht,.042f,"#788050",5);
                    for(int leaf=0;leaf<6;leaf++){float w=leaf*2.40f+key,upl=.17f*(leaf%3);
                        var top=root+Vector3.Up*(ht-.08f*leaf);
                        // Follow the surveyed bend for the leaf tip as well as
                        // its stalk: a world-Z offset crossed the path on a
                        // sharp meander even while the whole planter was legal.
                        float tu=Mathf.Clamp(u+.76f*Sin(w)/len,.021f,.979f);
                        var tip=P(tu,depth+.21f+.63f*Abs(Cos(w)),-.52f+ht-.08f*leaf+upl-.19f);
                        s.Leaf.Shape.Leaf(top,tip,.16f,new(leaf%2==0?"#708352":"#94a16c"));}
                }
            }
            return;
        }
        float far=.90f*a.Depth;
        bool solid=a.Use is "gudang" or "dapur",wash=a.Use=="jemur";
        // An inside bearer on the embankment and staggered outer piles carry
        // every elevated deck. Open water stays visible between the supports.
        int posts=Math.Max(2,(int)Ceiling(len/2.05f)+1);
        for(int j=0;j<posts;j++){
            float u=.035f+.93f*j/(posts-1f),dd=D(u)*.86f;
            if(solid){
                float zhalf=Min(.03f,.105f/len);
                s.Bed.Shape.Runoff=.67f;Solid(s.Bed,u-zhalf,u+zhalf,dd-.105f,dd+.105f,-2.02f,fy+1.97f,"#898270");s.Bed.Shape.Runoff=0;
            }else{
                Rod(s.Timber,u,dd,-2.08f,u,dd,fy-.05f,.069f,"#6e583f",7);
                Rod(s.Timber,u+.012f,.09f,-.76f,u,dd,fy-.10f,.052f,"#8d7656");
            }
            Rod(s.Timber,u,.035f,fy-.115f,u,D(u),fy-.115f,.066f,timber);
        }
        for(int j=0;j<2;j++)Rod(s.Timber,.021f,j==0?.10f:D(.021f)*.91f,fy-.09f,.979f,j==0?.1f:D(.979f)*.91f,fy-.09f,.067f,"#685846");
        int pieces=Math.Max(7,(int)Ceiling(len/(wash?.30f:solid?.64f:.18f)));
        for(int i=0;i<pieces;i++){
            float u=(i+.027f)/pieces,v=(i+.974f)/pieces;
            var tone=new Color(wash?((i+key)%5==0?"#a6ac9b":"#98a493"):solid?((i+key)%7==0?"#b1a996":"#a69b83"):timber);
            if(!solid&&!wash)tone=tone.Lightened(((i+key)%6)*.023f);
            var surf=wash?s.Clay.Shape:solid?s.Bed.Shape:s.Timber.Shape;
            KaUpQuad(surf,P(u,.028f,fy),P(v,.028f,fy),P(v,D(v),fy),P(u,D(u),fy),tone);
            if(wash){
                float strip=.44f*D((u+v)/2);
                KaUpQuad(surf,P(u,strip,fy+.003f),P(v,strip,fy+.003f),P(v,strip+.009f,fy+.003f),P(u,strip+.009f,fy+.003f),new("#74816d"));
            }
        }
        // Outer guard remains below the view onto hanging laundry and the bank;
        // publicly walkable outer rail and bridge deck stay independent.
        for(int j=0;j<Math.Min(6,posts);j++){
            float u=.036f+.928f*j/(Math.Min(6,posts)-1f),y=a.Use=="teras"?.76f:.65f;
            Rod(s.Iron,u,D(u)-.045f,fy-.01f,u,D(u)-.045f,fy+y,.03f,"#5c5b50",6);
        }
        Rod(s.Iron,.035f,D(.035f)-.045f,fy+.66f,.965f,D(.965f)-.045f,fy+.66f,.027f,"#7a7562");
        if(a.Roof>0){
            float dip=.18f+.08f*(key%4), lead=.08f+.009f*(key%7);
            foreach(float u in new[]{.045f,.955f}){
                Rod(s.Timber,u,.11f,fy,u,.11f,fy+a.Roof,.045f,timber);
                Rod(s.Timber,u,D(u)-.11f,fy,u,D(u)-.11f,fy+a.Roof-dip,.039f,timber);
                Rod(s.Timber,u,.062f,fy+a.Roof-.018f,u,D(u)+lead,fy+a.Roof-dip,.055f,"#745c43",6);
            }
            int strips=Math.Max(3,(int)Ceiling(len/.64f));for(int k=0;k<strips;k++){
                float u=(float)k/strips,v=(k+1f)/strips;string tin=((key+k/3)%5) switch {0=>"#a4a59b",1=>"#917a62",2=>"#938b7d",3=>"#a69d84",_=>"#7b8983"};
                KaUpQuad(s.Zinc.Shape,P(u,.026f,fy+a.Roof+.045f),P(v,.026f,fy+a.Roof+.045f),P(v,D(v)+lead,fy+a.Roof-dip),P(u,D(u)+lead,fy+a.Roof-dip),new(tin));
                if(k>0)Rod(s.Zinc,u,.03f,fy+a.Roof+.05f,u,D(u)+lead,fy+a.Roof-dip+.007f,.014f,"#777b72",4);
            }
            // Under-eave fillet and fascia on the weather side, not a flat quad
            // floating in mid-air in the low-angle bridge view.
            Rod(s.Timber,0,D(0)+lead,fy+a.Roof-dip-.019f,1,D(1)+lead,fy+a.Roof-dip-.019f,.037f,timber,5);
        }
        KaFurnishBankWork(a,h,s,P,D,fy,timber);
    }
}
