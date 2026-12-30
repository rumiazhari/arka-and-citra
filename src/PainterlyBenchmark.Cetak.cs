using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;

namespace ArkaAndCitra;

// Printed and painted sheets. tools/cetak draws every design into one atlas;
// this file cuts sheets out of it and places them in the street.
public partial class PainterlyBenchmark
{
    private enum Bh2 { Kertas,Vinil,Enamel,Neon,CatDinding,Kain,Kawat,Nyala,Polos }
    private readonly record struct Cetak(Rect2 Uv,float W,float H);
    private static readonly Dictionary<string,Cetak> cetakPeta=new();
    private ShaderMaterial? cetakBahan;
    private static readonly string[] CetakWajib=["posterN","notaN","catN","spandukN","reklameN"];
    private static readonly Dictionary<string,int> cetakBanyak=new();
    private void CetakMulai(){
        if(cetakPeta.Count==0){
            using var s=typeof(PainterlyBenchmark).Assembly.GetManifestResourceStream("KaliCetak")!;
            using var doc=JsonDocument.Parse(s);var size=doc.RootElement.GetProperty("ukuran");float sw=size[0].GetInt32(),sh=size[1].GetInt32();
            foreach(var e in doc.RootElement.GetProperty("isi").EnumerateObject()){
                var v=e.Value.EnumerateArray().Select(q=>q.GetInt32()).ToArray();
                cetakPeta[e.Name]=new(new Rect2((v[0]+.75f)/sw,(v[1]+.75f)/sh,(v[2]-1.5f)/sw,(v[3]-1.5f)/sh),v[2],v[3]);
            }
            foreach(var g in CetakWajib){string dasar=g[..^1];int n=0;while(cetakPeta.ContainsKey(dasar+n))n++;if(n==0)throw new InvalidOperationException($"Atlas cetak tanpa {dasar}");cetakBanyak[dasar]=n;}
        }
        cetakBahan=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/kali-cetak.gdshader")};
        cetakBahan.SetShaderParameter("cetak",GD.Load<Texture2D>("res://assets/kali-cetak.webp"));
        movingMaterials.Add(cetakBahan);
    }
    private static string CetakPilih(string dasar,int key,int salt){int n=cetakBanyak[dasar];return dasar+(int)(Acak(key,salt)*n)%n;}

    // Corners are given the way a reader sees them: bottom-left first.
    private sealed class Cetakan{
        public readonly List<Vector3> V=new(),N=new();public readonly List<Vector2> U=new(),U2=new();public readonly List<Color> C=new();public readonly List<int> I=new();
        public Func<Vector3,Vector3>? Lean;
        public static Color Kode(Bh2 b,float usia,float seed,float goyang)=>Color.Color8((byte)((int)b*16),(byte)(Mathf.Clamp(usia,0,1)*255),(byte)(Mathf.PosMod(seed,1)*255),(byte)(Mathf.Clamp(goyang,0,1)*255));
        private void Titik(Vector3 p,Vector3 n,Vector2 uv,Vector2 uv2,Color c){V.Add(Lean==null?p:Lean(p));N.Add(n);U.Add(uv);U2.Add(uv2);C.Add(c);}
        public void Lembar(string id,Vector3 bl,Vector3 br,Vector3 tr,Vector3 tl,Bh2 bahan,float usia,float seed,int nx=1,int ny=1,Func<float,float,float>? timbul=null,Func<float,float,float>? goyang=null,Vector2? meter=null)
            =>Lembar(cetakPeta.TryGetValue(id,out var c)?c.Uv:default,bl,br,tr,tl,bahan,usia,seed,nx,ny,timbul,goyang,meter);
        public void Lembar(Rect2 uv,Vector3 bl,Vector3 br,Vector3 tr,Vector3 tl,Bh2 bahan,float usia,float seed,int nx=1,int ny=1,Func<float,float,float>? timbul=null,Func<float,float,float>? goyang=null,Vector2? meter=null){
            var n=(br-bl).Cross(tl-bl).Normalized();int o=V.Count;
            Vector3 P(float x,float y)=>bl.Lerp(br,x).Lerp(tl.Lerp(tr,x),y)+n*(timbul?.Invoke(x,y)??0);
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
                float x=i/(float)nx,y=j/(float)ny;var m=n;
                if(timbul!=null){const float e=.02f;m=(P(x+e,y)-P(x-e,y)).Cross(P(x,y+e)-P(x,y-e)).Normalized();}
                Titik(P(x,y),m,uv.Position+new Vector2(x,1-y)*uv.Size,meter is {} k?new(x*k.X,y*k.Y):new(x,y),Kode(bahan,usia,seed,goyang?.Invoke(x,y)??0));
            }
            for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){int a=o+j*(nx+1)+i,b=a+1,c=b+nx+1,d=a+nx+1;I.AddRange([a,d,c,a,c,b]);}
        }
        // Plain plastic or a glowing face: colour travels in the chart channels.
        public void Segi(Vector3 a,Vector3 b,Vector3 c,Color warna,float sinar=0,float seed=0,float ga=0,float gb=0,float gc=0){
            var n=(b-a).Cross(c-a).Normalized();int o=V.Count;var bahan=sinar>0?Bh2.Nyala:Bh2.Polos;var w=warna.SrgbToLinear();
            Titik(a,n,new(w.R,w.G),new(w.B,sinar),Kode(bahan,0,seed,ga));Titik(b,n,new(w.R,w.G),new(w.B,sinar),Kode(bahan,0,seed,gb));Titik(c,n,new(w.R,w.G),new(w.B,sinar),Kode(bahan,0,seed,gc));
            I.AddRange([o,o+2,o+1]);
        }
        public void Putar(Vector3 at,Color warna,float sinar,float seed,int sisi,params (float r,float y)[] p){
            var w=warna.SrgbToLinear();int o=V.Count;var kode=Kode(sinar>0?Bh2.Nyala:Bh2.Polos,0,seed,0);
            for(int i=0;i<p.Length;i++)for(int j=0;j<=sisi;j++){
                float a=j*Tau/sisi;var q=p[Math.Max(0,i-1)];var r=p[Math.Min(p.Length-1,i+1)];var t=new Vector2(r.r-q.r,r.y-q.y);
                var n=new Vector3(Cos(a)*t.Y,-t.X,Sin(a)*t.Y).Normalized();Titik(at+new Vector3(p[i].r*Cos(a),p[i].y,p[i].r*Sin(a)),n,new(w.R,w.G),new(w.B,sinar),kode);
            }
            for(int i=0;i+1<p.Length;i++)for(int j=0;j<sisi;j++){int a=o+i*(sisi+1)+j,b=a+1,c=b+sisi+1,d=a+sisi+1;I.AddRange([a,c,d,a,b,c]);}
        }
        public ArrayMesh Jadi(){
            var m=new ArrayMesh();Isi(m);return m;
        }
        public void Kosongkan(){V.Clear();N.Clear();U.Clear();U2.Clear();C.Clear();I.Clear();}
        // Filled again and again: keep the arrays, padded with empty triangles.
        private Vector3[]? v0,n0;private Vector2[]? u0,w0;private Color[]? c0;private int[]? i0;
        public void Ulang(ArrayMesh m){
            m.ClearSurfaces();if(I.Count==0)return;
            if(v0==null||v0.Length<V.Count){int k=(V.Count/1024+1)*1024;v0=new Vector3[k];n0=new Vector3[k];u0=new Vector2[k];w0=new Vector2[k];c0=new Color[k];}
            if(i0==null||i0.Length<I.Count)i0=new int[(I.Count/3072+1)*3072];
            V.CopyTo(v0);N.CopyTo(n0!);U.CopyTo(u0!);U2.CopyTo(w0!);C.CopyTo(c0!);I.CopyTo(i0);Array.Fill(v0,V[0],V.Count,v0.Length-V.Count);Array.Fill(i0,0,I.Count,i0.Length-I.Count);
            Susun(m,v0,n0!,u0!,w0!,c0!,i0);
        }
        public void Isi(ArrayMesh m){m.ClearSurfaces();if(I.Count>0)Susun(m,V.ToArray(),N.ToArray(),U.ToArray(),U2.ToArray(),C.ToArray(),I.ToArray());}
        private static void Susun(ArrayMesh m,Vector3[] v,Vector3[] n,Vector2[] u,Vector2[] w,Color[] c,int[] i){
            using var a=new Godot.Collections.Array();a.Resize((int)Godot.Mesh.ArrayType.Max);
            a[(int)Godot.Mesh.ArrayType.Vertex]=v;a[(int)Godot.Mesh.ArrayType.Normal]=n;a[(int)Godot.Mesh.ArrayType.TexUV]=u;a[(int)Godot.Mesh.ArrayType.TexUV2]=w;
            a[(int)Godot.Mesh.ArrayType.Color]=c;a[(int)Godot.Mesh.ArrayType.Index]=i;m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles,a);
        }
    }
    private MeshInstance3D? CetakPasang(Cetakan c,Node3D parent,string nama,bool bayang=true){
        if(c.I.Count==0)return null;
        var m=Titip(new MeshInstance3D{Name=nama,MaterialOverride=cetakBahan,CastShadow=bayang?GeometryInstance3D.ShadowCastingSetting.DoubleSided:GeometryInstance3D.ShadowCastingSetting.Off},c.Jadi());
        parent.AddChild(m);return m;
    }
}
