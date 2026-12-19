using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Fictional maintained finish families; not classifications of wealth.
    // A real near-wall wet bay, not the household's address, owns the splash zone.
    private readonly record struct V2Lining(string Wash,string Toe,string Rail,string Floor,float Height,bool Timber);
    private readonly record struct V2Splash(float Left,float Right,float Bottom,float Top,byte Code,string Tint,string Role);
    private static V2Lining V2LiningFor(HousePlan p,int f){
        var h=p.Home;
        if(h.Use>=14)return h.Use switch {
            16=>new("#e5e2d0","#b7bba6","#878973","#9daa90",.13f,false),
            17=>new("#e8ddc1","#a8bcac","#8b927e","#bbac87",.64f,false),
            19 or 21=>new("#e5e8db","#b5c9c4","#829995","#a9b9b4",.57f,false),
            _=>new("#e0d6c4","#a79a86","#8c8170","#ada596",.17f,false)
        };
        // Same home retains a colour family; upper floor may have a newer finish.
        int k=(h.RT+h.Key/19+(f>0 && h.Key%3==0?1:0))%5;
        return k switch{
            0=>new("#e1d5bf","#c7b89c","#9e8d74",f==0?"#b6ac96":"#b39e84",.105f,false),
            1=>new("#d8d4c2","#8a806d","#746350",f==0?"#b4b4a4":"#b1a58c",.127f,true),
            2=>new("#dfdfce","#a3b7a6","#829385",f==0?"#acb5a1":"#c0af98",.53f,false),
            3=>new("#dfd0b9","#bba78a","#93846a",f==0?"#bd9f7f":"#ab9e84",.085f,false),
            _=>new("#d9d7cc","#9aaba7","#71827d",f==0?"#a0b0a9":"#b5a998",.39f,false)
        };
    }

    // The back of a placed stove, sink, wash or WC bay must face this solid
    // exterior wall within 34 cm. An island, free-standing furniture in the
    // middle, a bed or an adjacent household will never receive a splash panel.
    private static List<V2Splash>? V2Splashes(HousePlan p,int f,int edge){
        var h=p.Home;var a=h.V[edge];var b=h.V[(edge+1)%h.V.Length];
        var axis=a.DirectionTo(b);var inward=-axis.Orthogonal();float length=a.DistanceTo(b);
        List<V2Splash>? found=null;
        foreach(var bay in p.Levels[f]){
            bool bath=bay.Kind is "WC" or "Wudu";
            if(!bath && bay.Kind is not ("Dapur" or "Cuci"))continue;
            if(bay.D.Dot(-inward)<.88f)continue;
            var back=bay.At(0,bay.L*.5f);
            float clearance=(back-a).Dot(inward);
            if(clearance<-.045f || clearance>.34f || (bay.Pad-back).Dot(inward)<.31f)continue;
            float mid=(back-a).Dot(axis),extent=Min(1.52f,bay.W*.46f);
            float l=Max(.025f,mid-extent),r=Min(length-.025f,mid+extent);
            if(r-l<.27f)continue;
            int key=(int)(KABaySeed(h,bay,f)%5);
            bool low=V2PieceOf(h,bay,f)=="dapur-rendah";
            bool glaze=bath || bay.Kind=="Cuci"?key!=3:key is 0 or 2;
            float bottom=bath?.055f:bay.Kind=="Cuci"?.20f:low?.29f:.62f;
            float top=bath?(bay.Kind=="Wudu"?1.16f:1.43f):
                bay.Kind=="Cuci"?1.13f:low?1.04f:1.42f;
            string tint=glaze?(key%3==0?"#b8c4b6":key%3==1?"#c4c6b4":"#b7c4c2"):
                key%2==0?"#a0a497":"#b4a997";
            (found??=new()).Add(new(l,r,bottom,top,glaze?(byte)223:(byte)219,tint,bay.Kind));
        }
        return found;
    }

    private static void V2DrawLining(KitRoom skin,KitRoom curb,V2Lining finish,List<V2Splash>? splashes,
        Vector2 wallOrigin,Vector2 along,float l,float r,float from,float to,
        Func<float,float,float,Vector3> point){
        if(r-l<.001f || to-from<.001f)return;
        var lime=skin.Part(FinishKind.Limewash);
        Vector3 V(float x,float y,float inset)=>point(x,y,inset);
        void Panel(Joinery j,float a,float b,float lo,float hi,float plane,string color){
            if(hi-lo<.001f || b-a<.001f)return;
            j.Shape.FlatQuad(V(a,lo,plane),V(b,lo,plane),V(b,hi,plane),V(a,hi,plane),new(color));
        }
        Panel(lime,l,r,from,to,.009f,finish.Wash);
        if(from<=.001f){
            float top=Min(to,finish.Height);
            Panel(skin.Part(finish.Timber?FinishKind.Wood:FinishKind.Paint),l,r,0,top,.013f,finish.Toe);
            if(finish.Timber && top+.009f<to)
                skin.Part(FinishKind.Wood).Beam(V(l,top,.016f),V(r,top,.016f),.009f,finish.Rail,4);
            // Cutaway represents a sectioned wall, not a new blue skirting in plan.
            Panel(curb.Part(FinishKind.Paint),l,r,0,Min(to,.32f),.009f,finish.Wash);
            Panel(curb.Part(FinishKind.Paint),l,r,0,Min(top,.32f),.013f,finish.Toe);
            if(to>.32f)curb.Part(FinishKind.Wood).Beam(V(l,.321f,.012f),V(r,.321f,.012f),.015f,finish.Rail,4);
        }
        if(splashes is null)return;
        foreach(var patch in splashes){
            float a=Max(l,patch.Left),b=Min(r,patch.Right),lo=Max(from,patch.Bottom),hi=Min(to,patch.Top);
            if(b-a<.008f || hi-lo<.008f)continue;
            var corner=wallOrigin+along*patch.Left;
            lime.Shape.WashPanel=(corner,along,patch.Bottom,patch.Code);
            Panel(lime,a,b,lo,hi,.019f,patch.Tint);
            lime.Shape.WashPanel=null;
        }
    }
    private int v2LiningHouses,v2SplashTriangles,v2TileTris,v2SkimTris;
    private readonly HashSet<int> v2RealSkirtings=new();
    private readonly HashSet<string> v2RealWetWalls=new();

    // Read the submitted inside-wall mesh, its actual chart AND each cut;
    // a wet-bay counter or an inventory of fixture strings cannot pass.
    private void V2CheckLiningMesh(HousePlan p){
        var h=p.Home;
        for(int f=0;f<storeys.Count;f++){
            bool realToe=false;var style=V2LiningFor(p,f);
            var patch=new List<(Vector2 A,Vector2 U,Vector2 N,int E,V2Splash Band)>();
            for(int e=0;e<h.V.Length;e++){
                var a=h.V[e];var u=a.DirectionTo(h.V[(e+1)%h.V.Length]);
                if(V2Splashes(p,f,e) is {} list)foreach(var s in list)patch.Add((a,u,-u.Orthogonal(),e,s));
            }
            foreach(var ch in storeys[f].Full.GetChildren()){
                if(ch is not MeshInstance3D mi || mi.Mesh is not ArrayMesh ||
                   mi.GetActiveMaterial(0) is not ShaderMaterial m || m.Shader!=shader)continue;
                var id=(FinishKind)m.GetShaderParameter("surface_id").AsInt32();
                if(id is not (FinishKind.Limewash or FinishKind.Paint or FinishKind.Wood))continue;
                using var a=mi.Mesh.SurfaceGetArrays(0);
                var verts=a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                if(a[(int)Godot.Mesh.ArrayType.Color].VariantType!=Variant.Type.PackedColorArray)continue;
                var col=a[(int)Godot.Mesh.ArrayType.Color].AsColorArray();
                if(col.Length!=verts.Length)continue;
                if(id== (style.Timber?FinishKind.Wood:FinishKind.Paint)){
                    var toe=new Color(style.Toe);
                    for(int k=0;k<verts.Length;k++)if(Abs(verts[k].Y-style.Height)<.009f &&
                        Abs(col[k].R-toe.R)<.022f && Abs(col[k].G-toe.G)<.022f && Abs(col[k].B-toe.B)<.022f){
                        realToe=true;break;
                    }
                }
                if(id!=FinishKind.Limewash || a[(int)Godot.Mesh.ArrayType.TexUV2].VariantType!=Variant.Type.PackedVector2Array)continue;
                var chart=a[(int)Godot.Mesh.ArrayType.TexUV2].AsVector2Array();
                var indices=a[(int)Godot.Mesh.ArrayType.Index];
                var idx=indices.VariantType==Variant.Type.PackedInt32Array?indices.AsInt32Array():[];
                int count=idx.Length==0?verts.Length:idx.Length;
                int VI(int j)=>idx.Length==0?j:idx[j];
                for(int tri=0;tri+2<count;tri+=3){
                    int i0=VI(tri);
                    int code=(int)Round(255*col[i0].A);
                    if(code is not (219 or 223))continue;
                    bool located=false;
                    foreach(var v in patch){
                        var s=v.Band;if(s.Code!=code)continue;
                        float l=float.PositiveInfinity,r=float.NegativeInfinity,bot=float.PositiveInfinity,top=float.NegativeInfinity;
                        bool inside=true;
                        for(int k=0;k<3;k++){
                            int i=VI(tri+k);var pos=verts[i];var xz=new Vector2(pos.X,pos.Z)-v.A;
                            float x=xz.Dot(v.U);
                            if(Abs(col[i].A-code/255f)>.003f || Abs(xz.Dot(v.N)-.019f)>.011f ||
                               x<s.Left-.016f || x>s.Right+.016f || pos.Y<s.Bottom-.013f || pos.Y>s.Top+.013f ||
                               chart[i].DistanceTo(new(x-s.Left,pos.Y-s.Bottom))>.035f){inside=false;break;}
                            l=Min(l,x);r=Max(r,x);bot=Min(bot,pos.Y);top=Max(top,pos.Y);
                        }
                        if(!inside)continue;
                        bool Overlaps(float wl,float wr,float wb,float wt)=>Min(wr,r)-Max(wl,l)>.015f && Min(wt,top)-Max(wb,bot)>.015f;
                        var cuts=new V2SashCut[2];int n=V2Cuts(h,f,v.E,Grade(h.Door)+.078f-p.Base,cuts,false);
                        for(int k=0;k<n;k++)if(Overlaps(cuts[k].X-cuts[k].Half,cuts[k].X+cuts[k].Half,cuts[k].Sill,cuts[k].Head))
                            throw new InvalidOperationException("KAV2 splash panel in actual sash opening "+h.Key);
                        if(f==0 && v.E==0 && Overlaps((h.Width-h.EntryWidth)/2,(h.Width+h.EntryWidth)/2,0,2.25f))
                            throw new InvalidOperationException("KAV2 splash panel across real door "+h.Key);
                        located=true;v2RealWetWalls.Add(s.Role);break;
                    }
                    if(!located)throw new InvalidOperationException($"KAV2 splash panel floats away from its service bay: home {h.Key}, floor {f}, UV {chart[i0]}");
                    v2SplashTriangles++;if(code==223)v2TileTris++;else v2SkimTris++;
                }
            }
            if(!realToe)throw new InvalidOperationException("KAV2 planned skirting absent in real house: "+h.Key);
            v2RealSkirtings.Add((int)Round(style.Height*1000));
        }
        v2LiningHouses++;
    }
    private void V2FinishLiningChecks(){
        if(v2LiningHouses<20 || v2RealSkirtings.Count<4 || v2RealWetWalls.Count<2 || v2TileTris==0 || v2SkimTris==0)
            throw new InvalidOperationException($"KAV2 too few real interior finishes: homes={v2LiningHouses}, skirts={v2RealSkirtings.Count}, wet-use={v2RealWetWalls.Count}, tile={v2TileTris}, cement={v2SkimTris}");
        GD.Print($"KAV2_MATERIAL interior_lining homes={v2LiningHouses} real_base_heights={v2RealSkirtings.Count} wet_roles={string.Join(",",v2RealWetWalls)} glaze_tri={v2TileTris} skim_tri={v2SkimTris} respects_sash_door=ok");
    }
}
