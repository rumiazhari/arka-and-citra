using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

// Up to three joints per vertex; the first takes the remaining weight.
public readonly record struct Ikat(int A,int B=0,float Wb=0,int C=0,float Wc=0);
public readonly record struct Titik(Vector3 P,Color C,Vector2 U,Ikat I,float Longgar=0);

// Cross-section of a limb or garment. Between rings every channel follows a
// monotone cubic, so few numbers give a smooth, overshoot-free silhouette.
public readonly record struct Cincin(float Y,float W,float D,float Z=0,float N=2);

public sealed class Profil
{
    private readonly Cincin[] c;private readonly float[][] m;
    public Profil(params Cincin[] rings)
    {
        c=(Cincin[])rings.Clone();if(c[0].Y>c[^1].Y)Array.Reverse(c);
        m=new float[4][];for(int k=0;k<4;k++)m[k]=Turunan(k);
    }
    private static float V(in Cincin r,int k)=>k==0?r.W:k==1?r.D:k==2?r.Z:r.N;
    private float[] Turunan(int k)
    {
        int n=c.Length;var d=new float[n];var o=new float[n];
        for(int i=0;i<n-1;i++)d[i]=(V(c[i+1],k)-V(c[i],k))/(c[i+1].Y-c[i].Y);
        o[0]=d[0];o[n-1]=d[n-2];
        for(int i=1;i<n-1;i++)o[i]=d[i-1]*d[i]<=0?0:2*d[i-1]*d[i]/(d[i-1]+d[i]); // Fritsch-Carlson style limiter
        return o;
    }
    public Cincin Di(float y)
    {
        if(y<=c[0].Y)return c[0] with{Y=y};if(y>=c[^1].Y)return c[^1] with{Y=y};
        int i=0;while(y>c[i+1].Y)i++;
        float h=c[i+1].Y-c[i].Y,t=(y-c[i].Y)/h,t2=t*t,t3=t2*t;Span<float> q=stackalloc float[4];
        for(int k=0;k<4;k++)q[k]=(2*t3-3*t2+1)*V(c[i],k)+(t3-2*t2+t)*h*m[k][i]+(3*t2-2*t3)*V(c[i+1],k)+(t3-t2)*h*m[k][i+1];
        return new(y,q[0],q[1],q[2],q[3]);
    }
}

// Collects grid patches into one surface with smooth normals, blend shapes
// and coarser index lists taken from the same grids.
public sealed class Jaring(float skala)
{
    public readonly List<Vector3> P=new(),N=new();
    private readonly List<Color> warna=new();private readonly List<Vector2> uv=new(),uv2=new();
    private readonly List<int> tulang=new(),i0=new(),i1=new(),i2=new();private readonly List<float> bobot=new();
    public int Jumlah=>P.Count;
    public float Bahan; // material code written to every following vertex

    // rows x cols quads. A wrapped grid closes on itself. "Pusat" lies inside.
    public void Kisi(int rows,int cols,bool wrap,Func<int,int,Titik> f,Vector3? pusat=null,Func<int,bool>? silang=null)
    {
        int s0=P.Count,w=cols+1,n=(rows+1)*w;var g=new Vector3[n];var c=Vector3.Zero;
        for(int r=0;r<=rows;r++)for(int k=0;k<=cols;k++)
        {
            var t=f(r,wrap&&k==cols?0:k);if(wrap&&k==cols)t=t with{U=f(r,k).U};
            g[r*w+k]=t.P;c+=t.P/n;P.Add(t.P*skala);warna.Add(t.C);uv.Add(t.U);uv2.Add(new(Bahan,t.Longgar));
            tulang.Add(t.I.A);tulang.Add(t.I.B);tulang.Add(t.I.C);tulang.Add(0);
            float a=1-t.I.Wb-t.I.Wc;bobot.Add(a);bobot.Add(t.I.Wb);bobot.Add(t.I.Wc);bobot.Add(0);
        }
        var nn=new Vector3[n];float arah=0;var m=pusat??c;
        for(int r=0;r<rows;r++)for(int k=0;k<cols;k++)
        {
            int a=r*w+k,b=a+1,d=a+w,e=d+1;
            var x=(g[b]-g[a]).Cross(g[d]-g[a]);var y=(g[d]-g[e]).Cross(g[b]-g[e]);
            nn[a]+=x;nn[b]+=x+y;nn[d]+=x+y;nn[e]+=y;arah+=(x+y).Dot(g[a]-m);
        }
        for(int r=0;r<=rows;r++)
        {
            if(wrap){var z=nn[r*w]+nn[r*w+cols];nn[r*w]=nn[r*w+cols]=z;}
            bool kutub=true;for(int k=1;k<=cols&&kutub;k++)kutub=g[r*w+k].DistanceSquaredTo(g[r*w])<1e-10f;
            if(kutub){var z=Vector3.Zero;for(int k=0;k<=cols;k++)z+=nn[r*w+k];for(int k=0;k<=cols;k++)nn[r*w+k]=z;}
        }
        float sg=arah<0?-1:1;foreach(var v in nn)N.Add(v.LengthSquared()<1e-20f?Vector3.Up:(v*sg).Normalized());
        Isi(i0,1);Isi(i1,rows%2==0&&cols%2==0&&rows*cols>16?2:1);Isi(i2,rows%4==0&&cols%4==0&&rows*cols>64?4:rows%2==0&&cols%2==0&&rows*cols>16?2:1);
        void Isi(List<int> o,int q)
        {
            for(int r=0;r<rows;r+=q)for(int k=0;k<cols;k+=q)
            {
                int a=s0+r*w+k,b=a+q,d=a+q*w,e=d+q;
                // Quads may be split the other way so that edges follow an oblique fold.
                if(silang!=null&&silang(k)){if(sg>0){o.Add(a);o.Add(e);o.Add(b);o.Add(a);o.Add(d);o.Add(e);}else{o.Add(a);o.Add(b);o.Add(e);o.Add(a);o.Add(e);o.Add(d);}}
                else if(sg>0){o.Add(a);o.Add(d);o.Add(b);o.Add(b);o.Add(d);o.Add(e);}else{o.Add(a);o.Add(b);o.Add(d);o.Add(b);o.Add(e);o.Add(d);}
            }
        }
    }
    // Rework finished vertices from..Jumlah in place (position, normal, joints).
    // A negative looseness marks a buried seam, which takes no ink contour.
    public void Ubah(int dari,Func<Vector3,Vector3,(Vector3 P,Vector3 N,Ikat I,bool Tinta)?> f)
    {
        for(int v=dari;v<P.Count;v++)
        {
            if(f(P[v]/skala,N[v]) is not {} q)continue;P[v]=q.P*skala;N[v]=q.N;if(!q.Tinta)uv2[v]=new(uv2[v].X,-uv2[v].Y-.001f);
            tulang[v*4]=q.I.A;tulang[v*4+1]=q.I.B;tulang[v*4+2]=q.I.C;bobot[v*4]=1-q.I.Wb-q.I.Wc;bobot[v*4+1]=q.I.Wb;bobot[v*4+2]=q.I.Wc;
        }
    }
    // Tube along a polyline of centres with elliptical sections.
    public void Pipa(Vector3[] p,float[] r,Color c,Ikat ikat,int cols=8,float pipih=1,int rows=0,Vector3? datar=null)
    {
        int n=p.Length;if(rows==0)rows=(n-1)*2;rows=(rows+1)/2*2;
        Vector3 Di(float t){int i=Min((int)t,n-2);float u=t-i;var a=p[Max(0,i-1)];var b=p[i];var d=p[i+1];var e=p[Min(n-1,i+2)];
            return .5f*(2*b+(d-a)*u+(2*a-5*b+4*d-e)*u*u+(3*b-a-3*d+e)*u*u*u);}
        var up=datar??Vector3.Right;
        Kisi(rows,cols,true,(q,k)=>{
            float t=(n-1)*q/(float)rows;var o=Di(t);var d=(Di(Min(n-1,t+.05f))-Di(Max(0,t-.05f))).Normalized();
            var x=(up-d*up.Dot(d));x=x.LengthSquared()<1e-6f?d.Cross(Vector3.Forward).Normalized():x.Normalized();var y=d.Cross(x);
            int i=Min((int)t,n-2);float u=t-i,rr=Lerp(r[i],r[i+1],u*u*(3-2*u)),a=Tau*k/cols;
            return new(o+x*(Cos(a)*rr)+y*(Sin(a)*rr*pipih),c,new(k/(float)cols*rr*6,t*.03f),ikat);
        },(Di(0)+Di(n-1))*.5f+(n>2?(Di((n-1)*.5f)-(Di(0)+Di(n-1))*.5f)*.7f:Vector3.Zero));
    }
    // Ellipsoid, optionally turned.
    public void Bola(Vector3 o,Vector3 r,Color c,Ikat ikat,int rows=6,int cols=10,Basis? putar=null)
    {
        var b=putar??Basis.Identity;
        Kisi(rows,cols,true,(q,k)=>{float e=Pi*q/rows-Pi/2,a=Tau*k/cols;return new(o+b*new Vector3(r.X*Cos(e)*Sin(a),r.Y*Sin(e),r.Z*Cos(e)*Cos(a)),c,new(a,e),ikat);},o);
    }

    public ArrayMesh Jadi(Func<int,Vector3,int,Vector3>? bentuk=null,string[]? nama=null)
    {
        var mesh=new ArrayMesh();using var a=new Godot.Collections.Array();a.Resize((int)Mesh.ArrayType.Max);
        var p=P.ToArray();var nn=N.ToArray();
        a[(int)Mesh.ArrayType.Vertex]=p;a[(int)Mesh.ArrayType.Normal]=nn;a[(int)Mesh.ArrayType.Color]=warna.ToArray();
        a[(int)Mesh.ArrayType.TexUV]=uv.ToArray();a[(int)Mesh.ArrayType.TexUV2]=uv2.ToArray();
        a[(int)Mesh.ArrayType.Bones]=tulang.ToArray();a[(int)Mesh.ArrayType.Weights]=bobot.ToArray();a[(int)Mesh.ArrayType.Index]=i0.ToArray();
        Godot.Collections.Array<Godot.Collections.Array>? sh=null;
        if(bentuk!=null&&nama!=null)
        {
            mesh.BlendShapeMode=Mesh.BlendShapeMode.Normalized;sh=new();
            var hasil=new (Vector3[] Q,Vector3[] N)[nama.Length];var idx=i0.ToArray();var asal=Muka(p,idx);
            System.Threading.Tasks.Parallel.For(0,nama.Length,s=>{
                var q=new Vector3[p.Length];for(int i=0;i<p.Length;i++)q[i]=bentuk(s,p[i],i);hasil[s]=(q,Normal(q,nn,asal,idx));});
            for(int s=0;s<nama.Length;s++)
            {
                mesh.AddBlendShape(nama[s]);
                var b=new Godot.Collections.Array();b.Resize((int)Mesh.ArrayType.Max);
                b[(int)Mesh.ArrayType.Vertex]=hasil[s].Q;b[(int)Mesh.ArrayType.Normal]=hasil[s].N;sh.Add(b);
            }
        }
        var lod=new Godot.Collections.Dictionary{{.0045f,i1.ToArray()},{.016f,i2.ToArray()}};
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,a,sh,lod);
        if(sh!=null){foreach(var b in sh)b.Dispose();((Godot.Collections.Array)sh).Dispose();}lod.Dispose();
        return mesh;
    }
    private static Vector3[] Muka(Vector3[] p,int[] idx)
    {
        var a=new Vector3[p.Length];
        for(int i=0;i<idx.Length;i+=3){int x=idx[i],y=idx[i+1],z=idx[i+2];var f=(p[z]-p[x]).Cross(p[y]-p[x]);a[x]+=f;a[y]+=f;a[z]+=f;}
        return a;
    }
    // Turn each rest normal by the change of its surrounding faces.
    private static Vector3[] Normal(Vector3[] q,Vector3[] n0,Vector3[] asal,int[] idx)
    {
        var a=Muka(q,idx);var o=new Vector3[q.Length];
        for(int i=0;i<o.Length;i++){if(a[i]==asal[i]){o[i]=n0[i];continue;}o[i]=(n0[i]+a[i].Normalized()-asal[i].Normalized()).Normalized();}
        return o;
    }
}
