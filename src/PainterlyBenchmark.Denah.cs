using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Room plans for every surveyed building. All construction happens in the
// frame of the front wall: x runs along the street, z runs into the house.
// Rooms are rectangles with real partition walls and real doorways; whatever
// is left is the front room. A plan counts only if a body can walk it.
public partial class PainterlyBenchmark
{
    private readonly record struct Petak(float X0,float Z0,float X1,float Z1){
        public float W=>X1-X0;public float L=>Z1-Z0;public float Luas=>W*L;
        public float Cx=>(X0+X1)*.5f;public float Cz=>(Z0+Z1)*.5f;
        public bool Kena(in Petak o,float e=.002f)=>X0<o.X1-e&&o.X0<X1-e&&Z0<o.Z1-e&&o.Z0<Z1-e;
        public bool Muat(in Petak o,float e=.002f)=>o.X0>=X0-e&&o.X1<=X1+e&&o.Z0>=Z0-e&&o.Z1<=Z1+e;
        public override string ToString()=>FormattableString.Invariant($"[{X0:F3},{Z0:F3} {X1:F3},{Z1:F3}]");
        public bool Isi(float x,float z)=>x>X0&&x<X1&&z>Z0&&z<Z1;
        public Petak Besar(float e)=>new(X0-e,Z0-e,X1+e,Z1+e);
        public float Jarak(float x,float z){float a=Max(0,Max(X0-x,x-X1)),b=Max(0,Max(Z0-z,z-Z1));return Sqrt(a*a+b*b);}
        public static Petak Di(float x,float z,float w,float l)=>new(x-w/2,z-l/2,x+w/2,z+l/2);
    }
    // One doorway. The wall line is z=Di when Datar, otherwise x=Di; Arah
    // tells on which side of that line the owning room lies.
    private sealed record Bukaan(bool Datar,float Di,float C,float G,int Arah,string Tutup,int Engsel){
        public (float x,float z) Sisi(float s)=>Datar?(C,Di+Arah*s):(Di+Arah*s,C);
        public Petak Lubang=>Datar?new(C-G/2,Di-.05f,C+G/2,Di+.05f):new(Di-.05f,C-G/2,Di+.05f,C+G/2);
        public Petak Jalan(float s,float r){var (x,z)=Sisi(s*r*.5f);return Datar?Petak.Di(x,z,G,r):Petak.Di(x,z,r,G);}
        // Where the leaf rests once it is swung open: flat beside the jamb.
        public Petak Rebah{get{
            float a=C+Engsel*(G/2+.02f),d0=Di+Arah*.04f,d1=Di+Arah*(.05f+G);float lo=Min(d0,d1),hi=Max(d0,d1);
            return Datar?new(a-.035f,lo,a+.035f,hi):new(lo,a-.035f,hi,a+.035f);}}
        public Space? Daun;
    }
    private sealed record Ruang(string Jenis,Petak R,Bukaan Pintu){
        public bool Bilik=>Jenis=="Bilik";
    }
    private const float TebalSekat=.08f,Longgar=.30f;

    private sealed class Lantai(int f){
        public readonly int F=f;
        public readonly List<Ruang> Ruang=new();
        public readonly List<Petak> Luar=new(); // outside the walls
        public Petak? Tangga;
        public readonly List<Petak> Bebas=new(); // entrance and stair ends: neither walls nor goods
        public float W,D,End,Kiri,Kanan;
        public readonly List<(Petak P,float Sill)> Jendela=new();
        public Petak Utama=>new(0,0,W,D);
        public Petak Sayap=>new(Kiri,D,Kanan,End);
        public bool Bersayap=>End-D>.1f;
        public bool DiDalam(in Petak p){
            if(p.X0<-.002f||p.Z0<-.002f||p.X1>W+.002f||p.Z1>End+.002f)return false;
            foreach(var o in Luar)if(o.Kena(p))return false;
            return true;
        }
        public int Di(float x,float z){for(int i=0;i<Ruang.Count;i++)if(Ruang[i].R.Isi(x,z))return i;return -1;}
        // Straight partition pieces with the doorways already taken out.
        public List<(bool Datar,float Di,float A,float B)> Sekat(){
            var garis=new Dictionary<(bool,int),List<(float a,float b)>>();
            foreach(var r in Ruang){
                void Tambah(bool datar,float at,float a,float b,int arah){
                    if(r.Bilik&&r.Pintu.Datar==datar&&Abs(r.Pintu.Di-at)<.006f)return;
                    // an edge on the outside wall needs no second wall; where the
                    // rear wing begins only part of an edge may be outside
                    foreach(float c in datar?new[]{Kiri,Kanan}:new[]{D})if(Bersayap&&c>a+.01f&&c<b-.01f){Tambah(datar,at,a,c,arah);Tambah(datar,at,c,b,arah);return;}
                    float m=(a+b)/2;var luar=datar?Petak.Di(m,at-arah*.03f,.02f,.02f):Petak.Di(at-arah*.03f,m,.02f,.02f);
                    if(!DiDalam(luar))return;
                    var k=(datar,(int)Round(at*1000));
                    if(!garis.TryGetValue(k,out var l))garis[k]=l=new();l.Add((a,b));
                }
                var p=r.R;Tambah(true,p.Z0,p.X0,p.X1,1);Tambah(true,p.Z1,p.X0,p.X1,-1);
                Tambah(false,p.X0,p.Z0,p.Z1,1);Tambah(false,p.X1,p.Z0,p.Z1,-1);
            }
            var hasil=new List<(bool,float,float,float)>();
            foreach(var ((datar,k),list) in garis.OrderBy(g=>g.Key)){
                float at=k*.001f;list.Sort();
                var satu=new List<(float a,float b)>();
                foreach(var (a,b) in list)
                    if(satu.Count>0&&a<=satu[^1].b+.004f)satu[^1]=(satu[^1].a,Max(satu[^1].b,b));else satu.Add((a,b));
                foreach(var r in Ruang){
                    var q=r.Pintu;if(r.Bilik||q.Datar!=datar||Abs(q.Di-at)>.006f)continue;
                    for(int i=satu.Count-1;i>=0;i--){
                        var (a,b)=satu[i];float u=q.C-q.G/2,v=q.C+q.G/2;if(v<=a||u>=b)continue;
                        satu.RemoveAt(i);if(b-v>.01f)satu.Insert(i,(v,b));if(u-a>.01f)satu.Insert(i,(a,u));
                    }
                }
                foreach(var (a,b) in satu)hasil.Add((datar,at,a,b));
            }
            return hasil;
        }
        public static Petak Tembok((bool Datar,float Di,float A,float B) s)=>s.Datar
            ?new(s.A,s.Di-TebalSekat/2,s.B,s.Di+TebalSekat/2):new(s.Di-TebalSekat/2,s.A,s.Di+TebalSekat/2,s.B);
    }

    // Walkable lattice, 10 cm. A node is open when a body of radius .30 fits;
    // two neighbours that are open leave .2958 m at worst, above the .29 body.
    private sealed class Kisi{
        private const float S=.1f;
        private readonly int nx,nz,masuk;private readonly float ox;
        private const float oz=.02f;
        private readonly short[] tutup;private readonly int[] tanda,antre;private int cap;
        private readonly List<Petak> padat=new();
        public readonly List<(float x,float z)> Wajib=new();
        public Kisi(Lantai l,(float x,float z) dari){
            ox=l.W*.5f-(int)MathF.Floor(l.W*.5f/S)*S;
            nx=(int)(l.W/S)+2;nz=(int)(l.End/S)+2;int n=nx*nz;
            tutup=new short[n];tanda=new int[n];antre=new int[n];
            foreach(var o in l.Luar)Padat(o);
            Padat(new(-1,-1,0,l.End+1));Padat(new(l.W,-1,l.W+1,l.End+1));Padat(new(-1,-1,l.W+1,0));Padat(new(-1,l.End,l.W+1,l.End+1));
            if(l.Tangga is {} t)Padat(t);
            masuk=Simpul(dari.x,dari.z);
        }
        private Kisi(Kisi k){
            nx=k.nx;nz=k.nz;ox=k.ox;masuk=k.masuk;tutup=(short[])k.tutup.Clone();tanda=new int[tutup.Length];antre=new int[tutup.Length];
            padat.AddRange(k.padat);Wajib.AddRange(k.Wajib);
        }
        public Kisi Salin()=>new(this);
        private void Cap(in Petak p,short d){
            int a=Math.Max(0,(int)((p.X0-Longgar-ox)/S)),b=Math.Min(nx-1,(int)((p.X1+Longgar-ox)/S)+1);
            int c=Math.Max(0,(int)((p.Z0-Longgar-oz)/S)),e=Math.Min(nz-1,(int)((p.Z1+Longgar-oz)/S)+1);
            for(int j=c;j<=e;j++)for(int i=a;i<=b;i++)if(p.Jarak(ox+i*S,oz+j*S)<Longgar-.0005f)tutup[j*nx+i]+=d;
        }
        public void Padat(in Petak p){padat.Add(p);Cap(p,1);}
        public void Buang(){Cap(padat[^1],-1);padat.RemoveAt(padat.Count-1);}
        public bool Lega(float x,float z){foreach(var p in padat)if(p.Jarak(x,z)<Longgar-.0005f)return false;return true;}
        private int Simpul(float x,float z){
            int i=(int)MathF.Floor((x-ox)/S+.001f),j=(int)MathF.Floor((z-oz)/S+.001f),best=-1;float d=9;
            for(int b=j;b<=j+1;b++)for(int a=i;a<=i+1;a++){
                if(a<0||b<0||a>=nx||b>=nz||tutup[b*nx+a]!=0)continue;
                float q=Abs(ox+a*S-x)+Abs(oz+b*S-z);if(q<d){d=q;best=b*nx+a;}
            }
            return best;
        }
        private void Alir(int[]? induk=null){
            cap++;if(masuk<0||tutup[masuk]!=0)return;int n=0;antre[n++]=masuk;tanda[masuk]=cap;
            for(int q=0;q<n;q++){
                int k=antre[q],x=k%nx;
                void Ke(int j){if(tutup[j]==0&&tanda[j]!=cap){tanda[j]=cap;antre[n++]=j;if(induk!=null)induk[j]=k;}}
                if(x>0)Ke(k-1);if(x<nx-1)Ke(k+1);if(k>=nx)Ke(k-nx);if(k+nx<tutup.Length)Ke(k+nx);
            }
        }
        public bool Sampai(float x,float z){int k=Simpul(x,z);return k>=0&&tanda[k]==cap;}
        public bool Lolos((float x,float z)? juga=null,(float x,float z)? kecuali=null){
            foreach(var p in Wajib)if(p!=kecuali&&!Lega(p.x,p.z))return false;
            if(juga is {} j&&!Lega(j.x,j.z))return false;
            Alir();
            foreach(var p in Wajib)if(p!=kecuali&&!Sampai(p.x,p.z))return false;
            return juga is not {} g||Sampai(g.x,g.z);
        }
        // A person who gets up no longer blocks the way.
        public void Angkat(in Petak p){int i=padat.LastIndexOf(p);if(i>=0){Cap(p,-1);padat.RemoveAt(i);}}
        // Nearest open node within reach of a point.
        private int Dekat(float x,float z,float r){
            int i=(int)MathF.Round((x-ox)/S),j=(int)MathF.Round((z-oz)/S),n=(int)(r/S)+1,best=-1;float d=r;
            for(int b=Math.Max(0,j-n);b<=Math.Min(nz-1,j+n);b++)for(int a=Math.Max(0,i-n);a<=Math.Min(nx-1,i+n);a++){
                if(tutup[b*nx+a]!=0)continue;float q=MathF.Sqrt((ox+a*S-x)*(ox+a*S-x)+(oz+b*S-z)*(oz+b*S-z));if(q<d){d=q;best=b*nx+a;}}
            return best;
        }
        // From anywhere to anywhere, with the corners of the lattice cut.
        public List<(float x,float z)>? Jalan((float x,float z) dari,(float x,float z) ke,float r=.95f){
            int a=Dekat(dari.x,dari.z,r),b=Dekat(ke.x,ke.z,r);if(a<0||b<0)return null;
            var induk=new int[tutup.Length];cap++;int n=0;antre[n++]=a;tanda[a]=cap;
            for(int q=0;q<n&&tanda[b]!=cap;q++){
                int k=antre[q],x=k%nx;
                void Ke(int j){if(tutup[j]==0&&tanda[j]!=cap){tanda[j]=cap;antre[n++]=j;induk[j]=k;}}
                if(x>0)Ke(k-1);if(x<nx-1)Ke(k+1);if(k>=nx)Ke(k-nx);if(k+nx<tutup.Length)Ke(k+nx);
            }
            if(tanda[b]!=cap)return null;
            var p=new List<(float x,float z)>();for(int k=b;;k=induk[k]){p.Add((ox+k%nx*S,oz+k/nx*S));if(k==a)break;}
            p.Reverse();
            bool Lurus((float x,float z) u,(float x,float z) v){float l=MathF.Sqrt((u.x-v.x)*(u.x-v.x)+(u.z-v.z)*(u.z-v.z));int m=(int)(l/.05f)+1;
                for(int i=1;i<m;i++){float t=i/(float)m,x=u.x+(v.x-u.x)*t,z=u.z+(v.z-u.z)*t;int c=(int)MathF.Round((x-ox)/S)+(int)MathF.Round((z-oz)/S)*nx;if(c<0||c>=tutup.Length||tutup[c]!=0)return false;}return true;}
            for(int i=0;i+2<p.Count;)if(Lurus(p[i],p[i+2]))p.RemoveAt(i+1);else i++;
            return p;
        }
        public List<(float x,float z)>? Rute((float x,float z) ke){
            var induk=new int[tutup.Length];Alir(induk);int k=Simpul(ke.x,ke.z);if(k<0||tanda[k]!=cap)return null;
            var p=new List<(float,float)>{ke};
            for(;;){p.Add((ox+k%nx*S,oz+k/nx*S));if(k==masuk)break;k=induk[k];}
            p.Reverse();return p;
        }
        // Largest free rectangle outside rooms, measured on the same lattice.
        public Petak Terluas(Func<float,float,bool> bebas){
            var h=new int[nx];Petak best=default;
            for(int j=0;j<nz;j++){
                for(int i=0;i<nx;i++)h[i]=bebas(ox+i*S,oz+j*S)?h[i]+1:0;
                for(int i=0;i<nx;i++){
                    int m=h[i];if(m==0)continue;
                    for(int k=i;k<nx&&h[k]>0;k++){
                        m=Math.Min(m,h[k]);float a=(k-i)*S,b=(m-1)*S;
                        if(a*b>best.Luas&&Min(a,b)>.5f)best=new(ox+i*S,oz+(j-m+1)*S,ox+k*S,oz+j*S);
                    }
                }
            }
            return best;
        }
    }

    private struct Dadu(uint s){
        private uint s=s==0?1u:s;
        public float U(){s^=s<<13;s^=s>>17;s^=s<<5;return (s&0xffffff)/16777216f;}
        public int N(int n)=>Math.Min(n-1,(int)(U()*n));
        public float R(float a,float b)=>a+(b-a)*U();
        public bool P(float p)=>U()<p;
        public T Satu<T>(params T[] a)=>a[N(a.Length)];
    }
    private static uint Benih(int key,int a=0,int b=0){
        unchecked{uint h=(uint)key*2654435761u^(uint)a*40503u*7919u^(uint)b*2246822519u;h^=h>>15;h*=2246822519u;h^=h>>13;h*=3266489917u;return h^(h>>16);}
    }

    // Wanted rooms with outside dimensions, widest first.
    private readonly record struct Minta(string Jenis,(float w,float l)[] Ukuran,bool Perlu=false);
    private static readonly (float,float)[] ukWC=[(1.55f,1.75f),(1.35f,1.75f),(1.20f,1.60f),(1.12f,1.42f)];
    private static readonly (float,float)[] ukDapur=[(2.0f,2.4f),(1.6f,2.3f),(1.45f,2.0f),(1.36f,1.7f),(1.30f,1.35f)];
    private static readonly (float,float)[] ukKamar=[(3.0f,3.0f),(2.6f,2.7f),(2.3f,2.3f),(2.08f,2.1f),(1.74f,2.1f)];
    private static readonly (float,float)[] ukBilik=[(1.32f,2.08f),(1.02f,2.08f)];
    private static readonly (float,float)[] ukGudang=[(1.8f,2.2f),(1.5f,1.8f),(1.3f,1.5f)];

    private HousePlan FitPersil(Persil h){
        var along=h.V[0].DirectionTo(h.V[1]);var back=-h.Out;
        float X(Vector2 p)=>(p-h.V[0]).Dot(along);
        float Z(Vector2 p)=>(p-h.V[0]).Dot(back);
        float w=h.Width,d=h.V.Skip(2).Min(Z),end=h.V.Max(Z);
        var rear=h.V.Where(a=>Z(a)>end-.002f).ToArray();
        float left=Max(0,rear.Min(X)),right=Min(w,rear.Max(X));
        bool wing=end-d>.1f,deep=d>=4.5f;if(!wing)end=d;
        var plan=new HousePlan(h){Base=h.V.Max(Grade)+.105f,Flood=h.Door.X-Kali(h.Door.Y)<90,Pojok=h.V[0],Sejajar=along,Masuk=back};
        Petak? tangga=null;
        if(h.Floors>1){
            float run=Min(3.48f,(deep?d:w)-(wing&&h.Families>1?2.65f:2.12f));
            plan.Flight=deep?new("Tangga",plan.Dunia(.51f,1.06f+run/2),back,1.02f,run)
                            :new("Tangga",plan.Dunia(1.06f+run/2,d-.51f),along,1.02f,run);
            tangga=deep?new(0,1.06f,1.02f,1.06f+run):new(1.06f,d-1.02f,1.06f+run,d);
        }
        for(int f=0;f<h.Floors;f++){
            var l=new Lantai(f){W=w,D=d,End=end,Kiri=left,Kanan=right,Tangga=tangga};
            if(wing){
                if(left>.02f)l.Luar.Add(new(-1,d,left,end+1));
                if(right<w-.02f)l.Luar.Add(new(right,d,w+1,end+1));
            }
            if(f==0)l.Bebas.Add(new(w/2-.56f,0,w/2+.56f,1.0f));
            if(tangga is {} tg)for(int ujung=0;ujung<2;ujung++){
                if(ujung==0?f==h.Floors-1:f==0)continue;const float r=.36f,u=.84f;
                l.Bebas.Add(deep?new(.51f-r,ujung==0?tg.Z0-u:tg.Z1,.51f+r,ujung==0?tg.Z0:tg.Z1+u)
                                :new(ujung==0?tg.X0-u:tg.X1,tg.Cz-r,ujung==0?tg.X0:tg.X1+u,tg.Cz+r));
            }
            DnJendela(h,plan,l);
            var dari=f==0?(x:w*.5f,z:.42f):plan.Lokal(plan.Flight!.Landing);
            var dasar=new Kisi(l,dari);dasar.Wajib.Add(dari);
            if(plan.Flight is {} s&&f<h.Floors-1)dasar.Wajib.Add(plan.Lokal(s.Pad));
            DnSusun(plan,l,dasar);
            plan.Denah[f]=l;
            DnIsi(plan,l,dasar,dari);
            if(traceRoutes){
                var peta=new Dictionary<Vector2,Vector2[]>();
                foreach(var p in plan.Kisi[f].Wajib)
                    peta[plan.Dunia(p.x,p.z)]=(plan.Kisi[f].Rute(p)??throw new InvalidOperationException($"Isolated point in {h.Key}")).Select(q=>plan.Dunia(q.x,q.z)).ToArray();
                plan.Routes.Add(peta);
            }
        }
        return plan;
    }
    private void DnJendela(Persil h,HousePlan plan,Lantai l){
        Span<V2SashCut> cuts=stackalloc V2SashCut[2];float shift=Grade(h.Door)+.078f-plan.Base;
        for(int e=0;e<h.V.Length;e++){
            var a=h.V[e];var u=a.DirectionTo(h.V[(e+1)%h.V.Length]);int n=V2Cuts(h,l.F,e,shift,cuts,true);
            for(int j=0;j<n;j++){
                var p=plan.Lokal(a+u*(cuts[j].X-cuts[j].Half));var q=plan.Lokal(a+u*(cuts[j].X+cuts[j].Half));
                l.Jendela.Add((new Petak(Min(p.x,q.x),Min(p.z,q.z),Max(p.x,q.x),Max(p.z,q.z)).Besar(.05f),cuts[j].Sill));
            }
        }
    }

    // What this floor needs. Sleeping rooms follow the registered people.
    private List<Minta> DnProgram(Persil h,Lantai l,ref Dadu r){
        var q=new List<Minta>();int f=l.F,top=h.Floors-1;
        float luas=l.W*l.D+(l.Bersayap?l.Sayap.Luas:0)-(l.Tangga?.Luas??0);
        Minta wc=new("WC",ukWC,true),dapur=new("Dapur",ukDapur,true),kamar=new("Kamar",[..ukKamar,..ukBilik]);
        if(h.Use>=14){
            switch(h.Use){
                case 14:if(f==0){q.Add(wc);q.Add(new("Gudang",ukGudang));}break;
                case 16:q.Add(new("Wudu",[(3.0f,2.0f),(2.6f,1.9f),(2.0f,1.7f)],true));q.Add(wc);q.Add(new("Gudang",ukGudang));break;
                case 19:q.Add(new("Periksa",[(3.4f,3.0f),(3.0f,2.8f),(2.6f,2.6f)],true));q.Add(new("Periksa",[(3.0f,2.8f),(2.6f,2.4f)]));q.Add(wc);q.Add(new("Gudang",ukGudang));break;
                case 15:q.Add(new("Kantor",[(3.4f,3.2f),(3f,2.8f),(2.6f,2.4f)],true));q.Add(wc);q.Add(dapur);q.Add(new("Gudang",ukGudang));break;
                default:q.Add(wc);if(luas>34)q.Add(new("Gudang",ukGudang));if(h.Use is 18 or 20&&luas>40)q.Add(dapur);break;
            }
            return q;
        }
        if(h.Use>0){
            if(f==0){
                if(luas>=15)q.Add(wc);
                if(h.Use is 1 or 3 or 8 or 12)q.Add(dapur with{Perlu=luas>=14});
                else if(luas>=26)q.Add(dapur with{Perlu=false});
                if(luas>=20)q.Add(new("Gudang",ukGudang));
            }else{q.Add(new("Gudang",[(2.6f,2.8f),(2.2f,2.4f),..ukGudang]));if(luas>24)q.Add(new("Istirahat",ukKamar));}
            return q;
        }
        int n=Math.Max(h.People,h.People==0?2:1);
        int kamarTotal=n<=2?1:n<=4?2:n<=6?3:4;if(h.Families>1)kamarTotal=Math.Max(kamarTotal,2);
        if(f==0){
            q.Add(wc);q.Add(dapur);
            int disini=top==0?kamarTotal:luas>27?1:0;
            disini=Math.Min(disini,luas<17?1:luas<25?2:luas<36?3:4);
            for(int i=0;i<disini;i++)q.Add(kamar);
            if(luas>38)q.Add(new("Gudang",ukGudang));
        }else{
            int sisa=Math.Max(kamarTotal-(f-1)*2,1);
            int disini=Math.Clamp(top==1?sisa:Math.Min(2,sisa),1,luas<15?1:luas<24?2:luas<36?3:4);
            for(int i=0;i<disini;i++)q.Add(kamar);
            if(luas>21&&(h.Families>1||r.P(.35f)))q.Add(wc with{Perlu=false});
        }
        return q;
    }

    private static readonly float[] arahCoba=[0,1,2,3];
    private void DnSusun(HousePlan plan,Lantai l,Kisi dasar){
        var h=plan.Home;var awal=new Dadu(Benih(h.Key,l.F,11));var program=DnProgram(h,l,ref awal);
        if(program.Count==0)return;
        List<Ruang> terbaik=new();float skor=float.NegativeInfinity;
        int coba=program.Count<=2?14:22;
        for(int c=0;c<coba;c++){
            var r=new Dadu(Benih(h.Key,l.F+31*c,77));l.Ruang.Clear();float nilai=0;
            var urut=program.ToList();
            if(r.P(.35f)&&urut.Count>2){int a=r.N(urut.Count),b=r.N(urut.Count);(urut[a],urut[b])=(urut[b],urut[a]);}
            foreach(var m in urut){
                int mulai=r.N(Math.Max(1,m.Ukuran.Length-1));if(c<4)mulai=Math.Min(mulai,1);
                bool jadi=false;
                for(int u=mulai;u<m.Ukuran.Length&&!jadi;u++)jadi=DnRuang(l,dasar,m,m.Ukuran[u],ref r);
                nilai+=jadi?m.Jenis switch{"WC"=>34,"Dapur"=>30,"Kamar"=>20,_=>16}:m.Perlu?-10:0;
            }
            // front room: one clear rectangle, few leftover corners
            float rumah=l.W*l.D+(l.Bersayap?l.Sayap.Luas:0)-(l.Tangga?.Luas??0),ruang=l.Ruang.Sum(x=>x.R.Luas);
            var luas=dasar.Terluas((x,z)=>{
                if(x<.05f||z<.05f||x>l.W-.05f||z>l.End-.05f||l.Tangga is {} t&&t.Isi(x,z))return false;
                foreach(var o in l.Luar)if(o.Isi(x,z))return false;
                foreach(var q in l.Ruang)if(q.R.Isi(x,z))return false;return true;});
            float sudut=Min(luas.W,luas.L);
            nilai+=4.2f*Min(luas.Luas,h.Use>0?rumah*.62f:rumah*.42f)-2.0f*Max(0,rumah-ruang-luas.Luas);
            if(sudut<1.45f)nilai-=l.F==0?22*(1.45f-sudut)+6:4;
            foreach(var q in l.Ruang){
                var p=q.Pintu.Sisi(-.3f);int ke=l.Di(p.x,p.z);string lewat=ke<0?"":l.Ruang[ke].Jenis;
                if(q.Jenis is "Kamar" or "Bilik"){nilai+=Min(q.R.Luas,8)*.7f;if(lewat!="")nilai-=9;if(q.Bilik)nilai-=6;}
                if(q.Jenis=="WC"&&lewat=="Dapur")nilai+=3;
                if(q.Jenis=="WC"&&lewat is "Kamar")nilai-=8;
                if(q.Jenis is "WC" or "Dapur")nilai+=4*q.R.Cz/l.End;
                if(q.R.Luas>9.5f)nilai-=(q.R.Luas-9.5f)*2.5f;
                if(q.Jenis=="WC"&&q.R.Luas>3.2f)nilai-=(q.R.Luas-3.2f)*6;
                float bentuk=Max(q.R.W,q.R.L)/Min(q.R.W,q.R.L);if(bentuk>2.1f)nilai-=(bentuk-2.1f)*5;
            }
            if(nilai>skor){skor=nilai;terbaik=l.Ruang.ToList();}
        }
        l.Ruang.Clear();l.Ruang.AddRange(terbaik);
    }

    private bool DnRuang(Lantai l,Kisi dasar,Minta m,(float w,float l) uk,ref Dadu r){
        bool bilik=m.Jenis=="Kamar"&&uk.w<1.5f;string jenis=bilik?"Bilik":m.Jenis;
        var halang=new List<Petak>(l.Ruang.Count+4);foreach(var q in l.Ruang)halang.Add(q.R);
        if(l.Tangga is {} t)halang.Add(t);
        Span<float> xs=stackalloc float[24],zs=stackalloc float[24];
        var calon=new List<(float s,Petak p)>();
        for(int putar=0;putar<2;putar++){
            float a=putar==0?uk.w:uk.l,b=putar==0?uk.l:uk.w;int nx=0,nz=0;
            xs[nx++]=0;xs[nx++]=l.W-a;zs[nz++]=0;zs[nz++]=l.D-b;
            if(l.Bersayap){xs[nx++]=l.Kiri;xs[nx++]=l.Kanan-a;zs[nz++]=l.D;zs[nz++]=l.End-b;}
            foreach(var o in halang){
                if(nx<22){xs[nx++]=o.X1;xs[nx++]=o.X0-a;}
                if(nz<22){zs[nz++]=o.Z1;zs[nz++]=o.Z0-b;}
            }
            foreach(var o in l.Bebas){if(nx<22){xs[nx++]=o.X1;xs[nx++]=o.X0-a;}if(nz<22){zs[nz++]=o.Z1;zs[nz++]=o.Z0-b;}}
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
                var p=new Petak(xs[i],zs[j],xs[i]+a,zs[j]+b);
                if(!Bisa(p))continue;
                if(!Rapat(ref p))continue;
                float s=r.U()*1.1f+Sudut(p);
                if(jenis is "WC" or "Dapur" or "Wudu")s+=1.5f*p.Cz/l.End;
                if(jenis=="Gudang")s+=.7f*p.Cz/l.End;
                if(l.Bersayap&&p.Cz>l.D)s+=.5f;
                foreach(var q in l.Ruang){
                    bool rapat=q.R.Besar(.01f).Kena(p,0);
                    if(rapat)s+=.25f;
                    if(rapat&&(q.Jenis,jenis) is ("WC","Dapur") or ("Dapur","WC") or ("WC","WC"))s+=.9f;
                }
                s-=.10f*Max(0,p.Luas-uk.w*uk.l);
                calon.Add((s,p));
            }
        }
        calon.Sort((x,y)=>y.s.CompareTo(x.s));
        int uji=0;
        foreach(var (_,p) in calon){
            if(uji++>=7)break;
            foreach(var pintu in Pintu(p,ref r)){
                l.Ruang.Add(new(jenis,p,pintu));
                if(DnJalan(l,dasar)!=null)return true;
                l.Ruang.RemoveAt(l.Ruang.Count-1);
            }
        }
        return false;

        bool Bisa(in Petak p){
            if(!l.DiDalam(p))return false;
            // no sliver of partition where the rear wing begins
            bool Serpih(float a,float b)=>Abs(a-b)>.005f&&Abs(a-b)<.14f;
            if(l.Bersayap&&(Serpih(p.Z0,l.D)&&p.Z0<l.D||Serpih(p.Z1,l.D)&&p.Z1>l.D||p.Z1<l.D+.01f&&(Serpih(p.X0,l.Kiri)||Serpih(p.X1,l.Kanan))))return false;
            foreach(var o in l.Bebas)if(o.Kena(p))return false;
            foreach(var o in halang)if(o.Kena(p))return false;
            foreach(var q in l.Ruang)if(!q.Bilik&&q.Pintu.Jalan(-1,.62f).Kena(p)&&!p.Besar(.002f).Muat(q.Pintu.Jalan(-1,.62f)))return false;
                else if(q.Bilik&&q.Pintu.Jalan(-1,.62f).Kena(p))return false;
            return true;
        }
        float Sudut(in Petak p)=>(p.X0<.01f||p.X1>l.W-.01f?.5f:0)+(p.Z0<.01f||p.Z1>l.D-.01f?.4f:0);
        // Close any strip beside the room that is too thin to walk through.
        bool Rapat(ref Petak hasil){
            for(int s=0;s<4;s++){
                float celah=float.MaxValue;var p=hasil;
                void Cek(in Petak o){
                    bool silang=s<2?o.Z0<p.Z1-.002f&&o.Z1>p.Z0+.002f:o.X0<p.X1-.002f&&o.X1>p.X0+.002f;if(!silang)return;
                    float g=s switch{0=>p.X0-o.X1,1=>o.X0-p.X1,2=>p.Z0-o.Z1,_=>o.Z0-p.Z1};if(g>-.002f)celah=Min(celah,Max(0,g));
                }
                foreach(var o in halang)Cek(o);foreach(var o in l.Luar)Cek(o);
                Cek(new(-1,-1,0,99));Cek(new(l.W,-1,l.W+1,99));Cek(new(-1,-1,99,0));Cek(new(-1,l.End,99,l.End+1));
                if(celah<=.0003f||celah>=.82f)continue;
                var n=s switch{0=>p with{X0=p.X0-celah},1=>p with{X1=p.X1+celah},2=>p with{Z0=p.Z0-celah},_=>p with{Z1=p.Z1+celah}};
                if(!Bisa(n))return false;
                hasil=n;
            }
            return !bilik||Min(hasil.W,hasil.L)<1.62f;
        }
        List<Bukaan> Pintu(in Petak p,ref Dadu r){
            var o=new List<(float s,Bukaan b)>();
            float g=jenis switch{"WC"=>.72f,"Dapur"=>Min(1.0f,.84f+.3f*r.U()),"Wudu"=>.86f,_=>.78f};
            for(int s=0;s<4;s++){
                bool datar=s<2;float at=s switch{0=>p.Z0,1=>p.Z1,2=>p.X0,_=>p.X1};int arah=s%2==0?1:-1;
                float a=datar?p.X0:p.Z0,b=datar?p.X1:p.Z1;
                var luar=datar?Petak.Di((a+b)/2,at-arah*.2f,.02f,.02f):Petak.Di(at-arah*.2f,(a+b)/2,.02f,.02f);
                if(bilik){
                    if(b-a<1.9f||!l.DiDalam(luar))continue;
                    o.Add((r.U(),new(datar,at,(a+b)/2,b-a-.16f,arah,"bilik",1)));continue;
                }
                if(b-a<g+.20f)continue;
                string tutup=jenis switch{"Dapur"=>r.P(.55f)?"kosong":"tirai","Kamar" or "Istirahat"=>r.P(.68f)?"kayu":"tirai","Wudu"=>"kosong","Periksa"=>"tirai",_=>"kayu"};
                foreach(int sisi in new[]{-1,1,0}){
                    if(sisi==0&&b-a<2.2f)continue;
                    float c=sisi<0?a+.10f+g/2:sisi>0?b-.10f-g/2:(a+b)/2;
                    var q=new Bukaan(datar,at,c,g,arah,tutup,sisi==0?1:sisi);
                    var k=q.Sisi(-.4f);if(!l.DiDalam(Petak.Di(k.x,k.z,.02f,.02f)))continue;
                    int ke=l.Di(k.x,k.z);string lewat=ke<0?"":l.Ruang[ke].Jenis;
                    if(ke>=0&&(l.Ruang[ke].Bilik||lewat is "WC" or "Gudang"||jenis!="WC"&&lewat is "Kamar" or "Dapur"&&jenis=="Kamar"&&l.W>3.6f))continue;
                    float n=r.U()+(sisi==0?-.5f:0)+(jenis=="WC"&&lewat=="Dapur"?1.2f:0)-(jenis=="WC"&&lewat=="Kamar"?1.5f:0)-(jenis=="Kamar"&&lewat=="Dapur"?.9f:0);
                    if(jenis=="WC"&&l.F==0&&datar&&arah>0&&Abs(c-l.W/2)<.6f&&ke<0)n-=.6f;
                    o.Add((n,q));
                }
            }
            return o.OrderByDescending(x=>x.s).Take(5).Select(x=>x.b).ToList();
        }
    }
    // Grid with every partition in place, or null when somewhere is cut off.
    private static Kisi? DnJalan(Lantai l,Kisi dasar){
        var k=dasar.Salin();
        foreach(var s in l.Sekat()){
            var t=Lantai.Tembok(s);k.Padat(t);
            // nobody else's wall may end inside a doorway
            foreach(var r in l.Ruang)if(!r.Bilik){var (x,z)=r.Pintu.Sisi(0);if(t.Kena(r.Pintu.Datar?Petak.Di(x,z,.62f,.72f):Petak.Di(x,z,.72f,.62f)))return null;}
        }
        foreach(var r in l.Ruang){
            if(r.Bilik){k.Padat(r.R);k.Wajib.Add(r.Pintu.Sisi(-.40f));continue;}
            k.Wajib.Add(r.Pintu.Sisi(-.40f));k.Wajib.Add(r.Pintu.Sisi(.40f));
        }
        return k.Lolos()?k:null;
    }
}
