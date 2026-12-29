using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace ArkaAndCitra.Population;

// --character-atlas --cek-warga: draws random people, dresses and poses them,
// then measures on the posed vertices whether any layer enters another.
public partial class CharacterAtlas
{
    private void CekWarga()
    {
        int gagal=0;void Wajib(bool ok,string apa){if(ok)return;gagal++;if(gagal<20)GD.Print("WARGA GAGAL "+apa);}
        // Who lives here, over a large draw.
        const int banyak=60000;int islam=0,dewasa=0,cadar=0,kristen=0;var baju=new HashSet<string>();
        for(int i=0;i<banyak;i++)
        {
            var r=Rupa.Buat(i);if(r.Iman==Iman.Islam)islam++;if(r.Iman==Iman.Kristen)kristen++;
            baju.Add($"{r.Wanita}{r.Kerudung}{r.Topi}{r.Atasan}{r.Bawahan}{r.Alas}{r.MAtas}{r.MBawah}{r.MKerudung}{r.Panjang}{r.Hias}{r.Gaya}{r.CAtas.ToRgba32()}{r.CBawah.ToRgba32()}{r.CKerudung.ToRgba32()}{r.CAlas.ToRgba32()}");
            if(r.Wanita&&r.Iman==Iman.Islam&&r.Umur>=11)
            {
                if(r.Umur>=17){dewasa++;if(r.Kerudung==Kerudung.Niqab)cadar++;}
                Wajib(r.Kerudung!=Kerudung.Tanpa&&r.Panjang&&r.Kaus&&r.RokPanjang,$"aurat benih {i}");
                var m=r.Mengendara();Wajib(m.Kerudung!=Kerudung.Tanpa&&m.Panjang&&m.Bawahan==Bawahan.Kulot,$"aurat berkendara {i}");
            }
        }
        float pi=islam/(float)banyak,pc=cadar/(float)dewasa;Wajib(pi is >.84f and <.90f,"proporsi muslim");Wajib(pc is >.18f and <.22f,"proporsi niqab");
        GD.Print($"WARGA_ACAK orang={banyak} susunan_baju_berbeda={baju.Count} muslim={pi:P1} kristen={kristen/(float)banyak:P1} niqab_dari_muslimah_dewasa={pc:P1}");

        // Faces against published Indonesian measurements (millimetres). Heads are
        // drawn larger than life on purpose: that factor is reported and limited,
        // and the features are compared at equal cheek span. Children keep larger eyes,
        // so their inner corners get a wider margin.
        void Muka(string nama,bool? wanita,int umur0,int umur1,int skala,float acuanSkala,float besarMaks,float? indeks,params (int Butir,string Apa,float Sasaran)[] acuan)
        {
            const int m=30;var isi=new float[8];
            for(int i=0;i<m;i++){var p=Warga.Buat(52000+i*7,umur0+i%(umur1-umur0+1),wanita??i%2==0);var f=Figure.Create(p);var u=f.UkurMuka();for(int k=0;k<7;k++)isi[k]+=u[k]/m;isi[7]+=100*u[1]/u[0]/m;f.Free();}
            float besar=isi[skala]/acuanSkala;
            GD.Print($"WARGA_MUKA {nama} pembesaran={besar:0.00} indeks={isi[7]:0.0} "+string.Join(" ",acuan.Select(a=>$"{a.Apa}={isi[a.Butir]/besar:0.0}/{a.Sasaran:0.0}")));
            Wajib(besar>.98f&&besar<besarMaks,$"muka {nama} pembesaran {besar:0.00}");if(indeks!=null)Wajib(Mathf.Abs(isi[7]-indeks.Value)<4,$"muka {nama} indeks {isi[7]:0.0} acuan {indeks:0.0}");
            foreach(var a in acuan)Wajib(Mathf.Abs(isi[a.Butir]/besar/a.Sasaran-1)<=(nama=="anak"?.25f:.10f),$"muka {nama} {a.Apa} {isi[a.Butir]/besar:0.0} acuan {a.Sasaran:0.0}");
        }
        Muka("wanita",true,18,30,0,125.9f,1.14f,83.4f,(2,"pupil",63.0f),(3,"sudut_dalam",32.3f),(4,"sudut_luar",101.1f),(5,"hidung",41.4f),(6,"mulut",49.2f));
        Muka("pria",false,18,30,0,124.4f,1.14f,91.8f,(2,"pupil",65.3f),(6,"mulut",48.2f));
        Muka("anak",null,7,12,2,52.6f,1.42f,null,(3,"sudut_dalam",29.8f));

        var arg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--orang="));int n=arg==null?40:int.Parse(arg[8..]);
        var jam=new System.Diagnostics.Stopwatch();long pasangan=0;float bahuPatah=0,bahuNaik=0,bahuTurun=0,kakiMaks=-1,lapisMin=9,lenganMaks=0;long titikKaki=0;int pose=0,simpul=0;string diKaki="",diLengan="";
        var gerak=new List<(string,Action<Figure>)>{
            ("diam",f=>f.Pose(Activity.Stand,.4f)),("jalan1",f=>f.Pose(Activity.Walk,.26f)),("jalan2",f=>f.Pose(Activity.Walk,.52f)),("jalan3",f=>f.Pose(Activity.Walk,.80f)),("lari1",f=>f.Pose(Activity.Run,.16f)),("lari2",f=>f.Pose(Activity.Run,.47f)),
            ("duduk",f=>f.Pose(Activity.Sit,0)),("kursi",f=>f.DudukPada(.38f,.1f,0)),("jongkok",f=>f.Pose(Activity.Crouch,0)),("setengah",f=>f.Berdiri(.5f,.3f,0)),("bawa",f=>f.Pose(Activity.Carry,0)),("lipat",f=>f.Pose(Activity.Fold,.5f)),("sapu",f=>f.Pose(Activity.Sweep,.5f)),("bicara",f=>f.Beraksi(Gerak.Ngobrol,2.2f)),("pincang",f=>f.Pincang(.3f))};
        for(int i=0;i<n;i++)
        {
            var p=Warga.Buat(7000+i*13,i%6==0?8+i%7:-1,i%3!=0);jam.Start();var f=Figure.Create(p);jam.Stop();AddChild(f);simpul+=f.Vertices;
            var kaki=new Kulitan(f,"LegsAndShoes");var atas=new Kulitan(f,"Shirt");var kepala=new Kulitan(f,"Likeness");
            // From the neck to the arm the outline of a shoulder only descends, and never steps.
            if(p.Rupa!.Atasan!=Atasan.Singlet&&!p.Rupa.Kerah&&p.Rupa.Atasan is not(Atasan.Hoodie or Atasan.Jaket))
            {
                f.Pose(Activity.Stand,0);atas.Hitung();float lalu=float.MaxValue;
                for(int q=0;q<=20;q++)
                {
                    float x=Mathf.Lerp(.060f,f.SendiLengan+.018f,q/20f)*p.Height,y=atas.Puncak(x);
                    if(lalu<float.MaxValue){bahuNaik=Math.Max(bahuNaik,y-lalu);bahuTurun=Math.Max(bahuTurun,lalu-y);}lalu=y;
                }
                bahuPatah=Math.Max(bahuPatah,atas.Patahan(p.Height,f.SendiBahu,ref pasangan));
            }
            foreach(var (nama,lakukan) in gerak)
            {
                lakukan(f);pose++;var k=f.KerangkaKini();float h=p.Height;
                // A leg vertex must stay within the convex section of every layer.
                kaki.Hitung();
                for(int q=0;q<f.Lapisan.Count;q++)
                {
                    var l=f.Lapisan[q];float hip=p.Age is >0 and <13?.475f:.509f;var iris=Enumerable.Range(0,37).Select(a=>new Irisan(k,l,l.Ujung*a/36f)).ToArray();
                    for(int v=0;v<kaki.P.Length;v+=2)
                    {
                        float s=(hip-kaki.Rest[v].Y/h)/(hip-.045f);if(kaki.Utama[v]==f.TulangPanggul&&nama is not("diam" or "jalan1" or "jalan2" or "jalan3" or "bicara"))continue; // the seat itself lies under the thighs, outside the open hem
                        if(s<.04f||s>l.Ujung-.02f)continue;
                        // Several planes can hold the point near a bent knee; it is covered if any of them encloses it.
                        float d=float.MaxValue;for(int a=0;a<37;a++)if(Math.Abs(a/36f*l.Ujung-s)<.17f&&Math.Abs(iris[a].Sisi(kaki.P[v]))<.024f*h)d=Math.Min(d,iris[a].Keluar(kaki.P[v]));if(d==float.MaxValue)continue;titikKaki++;if(d>kakiMaks){kakiMaks=d;var lp=k.H0.Lerp(k.H1,.5f)-kaki.P[v];diKaki=$"{p.Id-1000} {nama} s={s:F2} lapis={q} ujung={l.Ujung:F2} {p.Rupa!.Atasan}/{p.Rupa.Bawahan} titik={-lp/h}";}
                    }
                }
                if(f.Lapisan.Count==2)
                {
                    var a=f.Lapisan[0];var b=f.Lapisan[1];float batas=Math.Min(a.Ujung,b.Ujung);
                    for(int s=1;s<=8;s++)for(int t=0;t<24;t++){float ss=batas*s/8,aa=t*Mathf.Tau/24;var x=Kain.Titik(k,a,aa,ss);var y=Kain.Titik(k,b,aa,ss);lapisMin=Math.Min(lapisMin,-new Irisan(k,b,ss).Keluar(x));_=y;}
                }
                if(p.Rupa!.Kerudung!=Kerudung.Tanpa)
                {
                    // Sleeves and shoulders against the draped hijab.
                    atas.Hitung();kepala.Hitung();var lg=f.LenganKini();for(int c=f.TudungAwal;c<f.TudungAkhir;c++)kepala.P[c]=Figure.Sampir(lg,kepala.P[c],kepala.N[c]);
                    for(int v=0;v<atas.P.Length;v+=2)
                    {
                        var x=atas.P[v];float best=.0016f;int di=-1;if(atas.Rest[v].Y<h*.49f||atas.Utama[v]==f.TulangPanggul)continue;
                        for(int c=f.TudungAwal;c<f.TudungAkhir-2*(Figure.KOL+1);c++){float dd=kepala.P[c].DistanceSquaredTo(x);if(dd<best){best=dd;di=c;}}
                        if(di<0||kepala.Tepi(di))continue;float o=Tembus(kepala.P,f.TudungAwal,f.TudungAkhir,di,x,kepala.N[di]);
                        // A forearm may be held before the cloth; only one that starts behind it can cut through.
                        if(o>0&&atas.Rest[v].Y<h*.625f){int sisi=atas.Rest[v].X<0?0:1;var e0=lg[sisi*2+4];var e1=lg[sisi*2+5];var ea=new Vector3(e0.X,e0.Y,e0.Z);var eb=new Vector3(e1.X,e1.Y,e1.Z);var ab=eb-ea;var sumbu=ea+ab*Math.Clamp((x-ea).Dot(ab)/ab.LengthSquared(),0,1);if(o+(sumbu-x).Dot(kepala.N[di])>0)continue;}
                        if(o>lenganMaks){lenganMaks=o;diLengan=$"{p.Id-1000} {nama} y={atas.Rest[v].Y/h:F2} {p.Rupa.Kerudung}/{p.Rupa.Atasan} diam={atas.Rest[v]/h} kini={x/h} kain={kepala.P[di]/h} asal={kepala.Rest[di]/h} n={kepala.N[di]}";}
                    }
                }
            }
            f.Free();
        }
        Wajib(kakiMaks<.002f,$"kaki menembus kain {kakiMaks*1000:F1} mm di {diKaki}");Wajib(lapisMin>-.0015f,$"lapisan rok/tunik {lapisMin*1000:F1} mm");Wajib(lenganMaks<.012f,$"lengan menembus kerudung {lenganMaks*1000:F1} mm di {diLengan}");
        Wajib(bahuNaik<.003f&&bahuTurun<.014f&&bahuPatah<55&&pasangan>n*20,$"garis bahu naik {bahuNaik*1000:F1} mm, undakan {bahuTurun*1000:F1} mm, patah {bahuPatah:F0} derajat");GD.Print($"WARGA_BAHU naik_maks={bahuNaik*1000:F2}mm undakan_maks={bahuTurun*1000:F2}mm patahan_maks={bahuPatah:F1}derajat pasangan={pasangan}");
        GD.Print($"WARGA_TEMBUS orang={n} pose={pose} titik_kaki={titikKaki} kaki_keluar_maks={kakiMaks*1000:F2}mm ({diKaki}) jarak_lapis_min={lapisMin*1000:F2}mm lengan_kerudung_maks={lenganMaks*1000:F2}mm ({diLengan})");
        GD.Print($"WARGA_BANGUN ms_per_orang={jam.Elapsed.TotalMilliseconds/n:F1} simpul={simpul/n} {Figure.Waktu}");
        GC.Collect();GC.WaitForPendingFinalizers(); // resource wrappers go before the renderer does
        GD.Print(gagal==0?"WARGA PASS":$"WARGA FAIL {gagal}");GetTree().Quit(gagal==0?0:1);
    }
    // One cloth section: signed distance of a point from its convex outline
    // (positive = outside), measured in the plane of the section.
    private sealed class Irisan
    {
        private const int N=48;private readonly Vector3 m,n;private readonly Vector3[] u=new Vector3[N];private readonly float[] su=new float[N];
        public Irisan(in Kerangka k,in Lapis l,float s)
        {
            var r=new Vector3[N];for(int i=0;i<N;i++){r[i]=Kain.Titik(k,l,i*Mathf.Tau/N,s);m+=r[i]/N;}
            n=(r[N/4]-m).Cross(r[0]-m).Normalized();var x=(r[N/4]-r[3*N/4]).Normalized();var y=n.Cross(x);
            for(int i=0;i<N;i++){float a=i*Mathf.Tau/N;u[i]=x*Mathf.Cos(a)+y*Mathf.Sin(a);su[i]=float.MinValue;foreach(var p in r)su[i]=Math.Max(su[i],(p-m).Dot(u[i]));}
        }
        public float Sisi(Vector3 p)=>(p-m).Dot(n);
        public float Keluar(Vector3 p){var q=p-m;float d=float.MinValue;for(int i=0;i<N;i++)d=Math.Max(d,q.Dot(u[i])-su[i]);return d;}
    }
    // How far x lies outside the cloth, from the closest point of the triangles
    // round its nearest vertex; past the open edge it is simply uncovered.
    private static float Tembus(Vector3[] p,int awal,int akhir,int di,Vector3 x,Vector3 n)
    {
        const int W=Figure.KOL+1;int r=(di-awal)/W,k=(di-awal)%W,R=(akhir-awal)/W-1;float best=float.MaxValue,o=0;
        for(int dr=-1;dr<=0;dr++)for(int dk=-1;dk<=0;dk++)for(int t=0;t<2;t++)
        {
            int r0=r+dr,k0=(k+dk+Figure.KOL)%Figure.KOL;if(r0<0||r0>=R)continue;int A=awal+r0*W+k0,B=A+1,C=A+W,D=C+1;
            var a=p[t==0?A:B];var b=p[t==0?B:D];var c=p[C];var ab=b-a;var ac=c-a;var ax=x-a;float d00=ab.Dot(ab),d01=ab.Dot(ac),d11=ac.Dot(ac),d20=ax.Dot(ab),d21=ax.Dot(ac),den=d00*d11-d01*d01;if(den<1e-14f)continue;
            float v=(d11*d20-d01*d21)/den,w=(d00*d21-d01*d20)/den;if(v<0||w<0||v+w>1)continue;
            var q=a+ab*v+ac*w;float jarak=q.DistanceSquaredTo(x);if(jarak<best){best=jarak;o=(x-q).Dot(n);}
        }
        return o;
    }
    private sealed class Kulitan
    {
        private readonly MeshInstance3D mi;private readonly Figure f;private readonly int[] b;private readonly float[] w;private readonly Vector3[] n0;public readonly Vector3[] Rest,P,N;public readonly float[] Bahan;public readonly int[] Utama;private readonly Vector2[] uv2;private readonly HashSet<int> tepi=new();
        public Kulitan(Figure f,string nama)
        {
            this.f=f;mi=f.Rig.GetNode<MeshInstance3D>(nama);using var a=mi.Mesh.SurfaceGetArrays(0);Rest=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();uv=a[(int)Mesh.ArrayType.TexUV].AsVector2Array();n0=a[(int)Mesh.ArrayType.Normal].AsVector3Array();b=a[(int)Mesh.ArrayType.Bones].AsInt32Array();w=a[(int)Mesh.ArrayType.Weights].AsFloat32Array();uv2=a[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            Bahan=uv2.Select(u=>u.X).ToArray();Utama=Enumerable.Range(0,Rest.Length).Select(i=>{int o=0;for(int k=1;k<4;k++)if(w[i*4+k]>w[i*4+o])o=k;return mi.Skin.GetBindBone(b[i*4+o]);}).ToArray();P=new Vector3[Rest.Length];N=new Vector3[Rest.Length];
            var idx=a[(int)Mesh.ArrayType.Index].AsInt32Array();var hit=new Dictionary<(int,int),int>();for(int i=0;i<idx.Length;i+=3)for(int e=0;e<3;e++){int x=idx[i+e],y=idx[i+(e+1)%3];var key=x<y?(x,y):(y,x);hit[key]=hit.GetValueOrDefault(key)+1;}
            rusuk=hit.Keys.ToArray();foreach(var (e,c) in hit)if(c==1){tepi.Add(e.Item1);tepi.Add(e.Item2);}
        }
        // Highest point of the posed mesh over a vertical plane x = const.
        public float Puncak(float x)
        {
            float y=float.MinValue;foreach(var (a,b) in rusuk){var p=P[a];var q=P[b];if((p.X-x)*(q.X-x)<=0&&p.X!=q.X)y=Math.Max(y,Mathf.Lerp(p.Y,q.Y,(x-p.X)/(q.X-p.X)));}return y;
        }
        // Chest and sleeve are separate shells. Where they meet, over
        // the top and front of the shoulder, their surfaces must face the same way.
        public float Patahan(float h,float bahu,ref long pasangan)
        {
            float o=0;var lengan=new List<int>();var badan=new List<int>();
            for(int i=0;i<P.Length;i++){float y=Rest[i].Y/h;if(Bahan[i]>=11||y<bahu-.05f||y>bahu+.02f)continue;if(uv[i].X>.8f*h)lengan.Add(i);else if(Math.Abs(uv[i].X)<.4f*h)badan.Add(i);}
            foreach(int i in lengan)foreach(int k in badan)if(Rest[i].DistanceSquaredTo(Rest[k])<.006f*.006f*h*h){pasangan++;o=Math.Max(o,Mathf.RadToDeg(n0[i].AngleTo(n0[k])));}
            return o;
        }
        private readonly Vector2[] uv;
        private readonly (int,int)[] rusuk;
        public bool Tepi(int i)=>tepi.Contains(i); // open border: no inside to speak of
        public void Hitung()
        {
            var x=new Transform3D[mi.Skin.GetBindCount()];for(int i=0;i<x.Length;i++)x[i]=f.Rig.GetBoneGlobalPose(mi.Skin.GetBindBone(i))*mi.Skin.GetBindPose(i);
            for(int v=0;v<P.Length;v++){var p=Vector3.Zero;var n=Vector3.Zero;for(int j=0;j<3;j++){float q=w[v*4+j];if(q<=0)continue;var t=x[b[v*4+j]];p+=(t*Rest[v])*q;n+=(t.Basis*n0[v])*q;}P[v]=p;N[v]=n.Normalized();}
        }
    }
}
