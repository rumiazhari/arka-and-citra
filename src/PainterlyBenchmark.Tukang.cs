using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

// The carpenter: writes furniture straight into vertex arrays. Boxes have
// eased edges, cushions are superellipsoids, pots and bottles are turned.
public partial class PainterlyBenchmark
{
    private enum Bh{Cat=0,Kayu=1,Kain=2,Logam=3,Glasir=4,Ubin=5,Plastik=6,Tikar=7,Batik=8,Layar=9,Kaca=10,Tegel=11,Karpet=12,Kardus=13,Daun=15,Kemasan=16,Lampu=17}
    private sealed class Pengrajin{
        private readonly List<Vector3> v=new(4096),n=new(4096);private readonly List<Color> c=new(4096);
        private readonly List<Vector2> uv=new(4096),uv2=new(4096);private readonly List<int> ix=new(12288);
        public Transform3D T=Transform3D.Identity;public float Pola;
        public int Segitiga=>ix.Count/3;
        public Aabb Kotak{get{var a=new Aabb(v[0],Vector3.Zero);foreach(var p in v)a=a.Expand(p);return a;}}
        private static readonly Dictionary<string,Color> cat=new();
        public static Color W(string s){if(!cat.TryGetValue(s,out var q)){q=new Color(s).SrgbToLinear();cat[s]=q;}return q;}
        private int V(Vector3 p,Vector3 a,Vector2 u,Color w,Bh m){
            v.Add(T*p);n.Add((T.Basis*a).Normalized());uv.Add(u);uv2.Add(new((int)m,Pola));c.Add(w);return v.Count-1;}
        private void Tri(int a,int b,int d){
            var g=(v[d]-v[a]).Cross(v[b]-v[a]);if(g.LengthSquared()<1e-14f)return;
            if(g.Dot(n[a]+n[b]+n[d])<0)(b,d)=(d,b);ix.Add(a);ix.Add(b);ix.Add(d);}
        private void Q(int a,int b,int d,int e){Tri(a,b,d);Tri(a,d,e);}
        public void Bidang(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Vector3 nn,Color w,Bh m,Vector2 ua,Vector2 ub,Vector2 ud,Vector2 ue)
            =>Q(V(a,nn,ua,w,m),V(b,nn,ub,w,m),V(d,nn,ud,w,m),V(e,nn,ue,w,m));
        public void Segi(Vector3 a,Vector3 b,Vector3 d,Vector3 nn,Color w,Bh m,Vector2 ua,Vector2 ub,Vector2 ud)=>Tri(V(a,nn,ua,w,m),V(b,nn,ub,w,m),V(d,nn,ud,w,m));
        // Box standing on y, with eased edges.
        public void K(float x,float y,float z,float w,float h,float d,string warna,Bh m=Bh.Kayu,float b=.007f)=>K(x,y,z,w,h,d,W(warna),m,b);
        public void K(float x,float y,float z,float w,float h,float d,Color q,Bh m=Bh.Kayu,float b=.007f){
            var o=new Vector3(x,y+h/2,z);var s=new Vector3(w,h,d)*.5f;b=Min(b,Min(s.X,Min(s.Y,s.Z))*.6f);
            Span<int> id=stackalloc int[24];int gelap=0;
            for(int a=0;a<3;a++)for(int t=0;t<2;t++){
                int e=(a+1)%3,f=(a+2)%3;var nn=Vector3.Zero;nn[a]=t*2-1;
                // grain follows the longer side of the face
                bool panjang=s[e]>=s[f];
                for(int k=0;k<4;k++){
                    var p=Vector3.Zero;p[a]=(t*2-1)*s[a];p[e]=((k&1)*2-1)*(s[e]-b);p[f]=((k>>1)*2-1)*(s[f]-b);
                    var u=panjang?new Vector2(p[e]+o[e],p[f]+o[f]):new Vector2(p[f]+o[f],p[e]+o[e]);
                    if(m is Bh.Kardus or Bh.Kemasan or Bh.Layar)u=a==1?new(p.X,p.Z):new(a==0?p.Z:p.X,p.Y+s.Y);
                    id[a*8+t*4+k]=V(o+p,nn,u,q,m);
                }
                Q(id[a*8+t*4],id[a*8+t*4+1],id[a*8+t*4+3],id[a*8+t*4+2]);
            }
            if(b<=.0005f||gelap>0)return;
            int I(int a,int sa,int se,int sf)=>a*8+sa*4+se+sf*2;
            for(int a=0;a<3;a++){int e=(a+1)%3;
                for(int sa=0;sa<2;sa++)for(int se=0;se<2;se++){
                    // edge between face a and face e, running along f
                    int f0=id[I(a,sa,se,0)],f1=id[I(a,sa,se,1)],g0=id[I(e,se,0,sa)],g1=id[I(e,se,1,sa)];Q(f0,f1,g1,g0);}}
            for(int i=0;i<8;i++){int sx=i&1,sy=i>>1&1,sz=i>>2;Tri(id[I(0,sx,sy,sz)],id[I(1,sy,sz,sx)],id[I(2,sz,sx,sy)]);}
        }
        // Soft body: seat, pillow, sack, bundle.
        public void B(float x,float y,float z,float w,float h,float d,string warna,Bh m=Bh.Kain,float e=.45f)=>B(x,y,z,w,h,d,W(warna),m,e);
        public void B(float x,float y,float z,float w,float h,float d,Color q,Bh m=Bh.Kain,float e=.45f){
            const int A=14,R=8;var o=new Vector3(x,y+h/2,z);int dasar=v.Count;
            static float P(float a,float e)=>MathF.Sign(a)*Pow(Abs(a),e);
            for(int i=0;i<=R;i++)for(int j=0;j<=A;j++){
                float t=-PI/2+PI*i/R,g=2*PI*j/A,ct=Cos(t),st=Sin(t),cg=Cos(g),sg=Sin(g);
                var p=new Vector3(w/2*P(ct,e)*P(cg,e),h/2*P(st,.8f),d/2*P(ct,e)*P(sg,e));
                var nn=new Vector3(P(ct,2-e)*P(cg,2-e)/w,P(st,1.2f)/h,P(ct,2-e)*P(sg,2-e)/d);if(nn.LengthSquared()<1e-9f)nn=Vector3.Up*MathF.Sign(st);
                V(o+p,nn,Abs(st)>.6f?new(p.X,p.Z):new(p.X+p.Z,p.Y),q,m);}
            for(int i=0;i<R;i++)for(int j=0;j<A;j++){int a=dasar+i*(A+1)+j;Q(a,a+1,a+A+2,a+A+1);}
        }
        // Turned on a lathe about a vertical axis: (radius, height) pairs.
        public void P(float x,float y,float z,string warna,Bh m,params (float r,float h)[] t)=>P(x,y,z,W(warna),m,18,t);
        public void P(float x,float y,float z,Color q,Bh m,int S,params (float r,float h)[] t){
            for(int i=0;i+1<t.Length;i++){
                var (r0,h0)=t[i];var (r1,h1)=t[i+1];float dr=r1-r0,dh=h1-h0,L=Sqrt(dr*dr+dh*dh);if(L<1e-5f)continue;int s0=v.Count;
                for(int j=0;j<=S;j++){float g=2*PI*j/S,a=Cos(g),b=Sin(g);var nn=new Vector3(a*dh/L,-dr/L,b*dh/L);
                    V(new(x+a*r0,y+h0,z+b*r0),nn,new(g*Max(r0,r1),h0+r0),q,m);V(new(x+a*r1,y+h1,z+b*r1),nn,new(g*Max(r0,r1),h1+r1),q,m);}
                for(int j=0;j<S;j++){int a=s0+j*2;Q(a,a+2,a+3,a+1);}
            }
        }
        public void S(float x,float y,float z,float r,float h,string warna,Bh m=Bh.Plastik)=>P(x,y,z,warna,m,(0,0),(r,0),(r,h),(0,h));
        public void L(float r,string warna,Bh m,params Vector3[] p)=>L(r,W(warna),m,p);
        public void L(float r,Color q,Bh m,params Vector3[] p){
            const int S=7;var u=Vector3.Zero;int lalu=-1;float jalan=0;
            for(int i=0;i<p.Length;i++){
                var t=(p[Math.Min(i+1,p.Length-1)]-p[Math.Max(i-1,0)]).Normalized();
                u=i==0?t.Cross(Abs(t.Y)>.9f?Vector3.Right:Vector3.Up).Normalized():(u-t*u.Dot(t)).Normalized();var w=t.Cross(u);
                if(i>0)jalan+=p[i].DistanceTo(p[i-1]);int s=v.Count;
                for(int j=0;j<=S;j++){float g=2*PI*j/S;var nn=u*Cos(g)+w*Sin(g);V(p[i]+nn*r,nn,new(jalan,g*r),q,m);}
                if(lalu>=0)for(int j=0;j<S;j++)Q(lalu+j,lalu+j+1,s+j+1,s+j);
                if(i==0||i==p.Length-1){int o=V(p[i],i==0?-t:t,Vector2.Zero,q,m);int e=v.Count;for(int j=0;j<=S;j++){float g=2*PI*j/S;V(p[i]+(u*Cos(g)+w*Sin(g))*r,i==0?-t:t,Vector2.Zero,q,m);}for(int j=0;j<S;j++)Tri(o,e+j,e+j+1);}
                lalu=s;
            }
        }
        // Hanging cloth in the plane of x, gathered into folds; both faces.
        public void G(float x,float y,float z,float w,float h,string warna,Bh m=Bh.Kain,int lipat=4,float a=.022f)=>G(x,y,z,w,h,W(warna),m,lipat,a);
        public void G(float x,float y,float z,float w,float h,Color q,Bh m=Bh.Kain,int lipat=4,float a=.022f){
            int N=Math.Max(4,lipat*6);const int R=4;
            for(int s=0;s<2;s++){int d=v.Count;
                for(int i=0;i<=R;i++)for(int j=0;j<=N;j++){
                    float t=(float)i/R,u=(float)j/N,g=u*lipat*2*PI,amp=a*(.55f+.65f*t),lebar=w*(1+.05f*t*t);
                    float dz=amp*Cos(g)*lipat*2*PI/w;var nn=new Vector3(dz,0,-1)*(s==0?1:-1);
                    V(new(x+(u-.5f)*lebar,y-h*t+.006f*Cos(g*.5f)*t,z+amp*Sin(g)+(s==0?-.0015f:.0015f)),nn,new(u*w*1.5f,-h*t),q,m);}
                for(int i=0;i<R;i++)for(int j=0;j<N;j++){int k=d+i*(N+1)+j;Q(k,k+1,k+N+2,k+N+1);}}
        }
        public ArrayMesh Jadi(){
            using var a=new Godot.Collections.Array();a.Resize((int)Godot.Mesh.ArrayType.Max);
            a[(int)Godot.Mesh.ArrayType.Vertex]=v.ToArray();a[(int)Godot.Mesh.ArrayType.Normal]=n.ToArray();a[(int)Godot.Mesh.ArrayType.Color]=c.ToArray();
            a[(int)Godot.Mesh.ArrayType.TexUV]=uv.ToArray();a[(int)Godot.Mesh.ArrayType.TexUV2]=uv2.ToArray();a[(int)Godot.Mesh.ArrayType.Index]=ix.ToArray();
            var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles,a);return mesh;
        }
    }
    private ShaderMaterial? bahanRumah;
    private ShaderMaterial BahanRumah=>bahanRumah??=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/kali-rumah.gdshader")};
    // Every finish that receives the light of the open door and the windows.
    private IEnumerable<ShaderMaterial> BahanDalam{get{foreach(var m in dryFinishes.Values)yield return m;if(bahanRumah!=null)yield return bahanRumah;}}
    private MeshInstance3D? Pasang(Pengrajin g,Node3D parent,string nama){
        if(g.Segitiga==0)return null;var m=Titip(new MeshInstance3D{Name=nama,MaterialOverride=BahanRumah},g.Jadi());parent.AddChild(m);return m;
    }
}
