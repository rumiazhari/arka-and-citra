using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Rigid-body life of the clutter. The kampung itself carries no colliders, so
// ground, houses, decks, stairs and rails become solid in a ring around the
// player, together with every loose thing that stands inside the ring.
public partial class PainterlyBenchmark
{
    private sealed class Benda(Brg jenis,int ragam,Transform3D t,int lantai){
        public readonly Brg Jenis=jenis;public readonly int Ragam=ragam,Lantai=lantai;
        public Transform3D T=t,Rumah=t;
        public BrgPetak? Petak;public MeshInstance3D? Rupa;public RigidBody3D? Badan;
        public Vector3? Paku;public PinJoint3D? Engsel; // hangs from a nail, free to swing
        public bool Hilang,Sementara;public float Muatan,Umur;public Vector3 Laju;
        public object? Pemakai; // who holds, sits on or works with it
        public Vector2 Di=>new(T.Origin.X,T.Origin.Z);
        public bool Tergeser=>T.Origin.DistanceSquaredTo(Rumah.Origin)>.09f || T.Basis.Y.Dot(Rumah.Basis.Y)<.93f;
    }
    private sealed class FsPadat(Rect2 box,Action<StaticBody3D> buat){public readonly Rect2 Box=box;public readonly Action<StaticBody3D> Buat=buat;public StaticBody3D? Badan;public int Lihat;}
    private readonly Dictionary<Vector2I,List<FsPadat>> fsSel=new();
    private readonly List<FsPadat> fsHidup=new();
    private readonly Dictionary<Vector2I,StaticBody3D> fsTanah=new();
    private readonly List<Benda> brgAktif=new();
    private readonly Dictionary<ulong,Benda> brgDariBadan=new();
    private readonly Dictionary<Brg,PhysicsMaterial> brgGesek=new();
    private readonly HashSet<(Vector2,Vector2)> aspalRuas=new();
    private int fsPutaran,brgBocor,brgPecahJumlah;private Vector2 fsPusat=new(-9999,0);
    private bool barang; // the district runs with loose goods
    private const float FsCincin=17,BrgDekat=13,TenagaDorong=320;

    // Walkable surface under the open sky, kerbs and thresholds included.
    private float BrgTanah(Vector2 p){
        float y=.030f;
        foreach(var (a,b,w) in KAV2StreetEdges(p))
            if(aspalRuas.Contains((a,b)) && Geometry2D.GetClosestPointToSegment(p,a,b).DistanceSquaredTo(p)<w*w*.25f){y=.050f;break;}
        return KaShoulderFloor(p,KaRaiseFeetToDeck(p,Grade(p)+y));
    }
    // The solid ground is this grid; whatever stands on it asks the same grid,
    // so nothing starts life inside a kerb the solver would push it out of.
    private const int FsKisi=32;
    private readonly Dictionary<Vector2I,float[,]> fsTinggi=new();
    private float[,] FsGrid(Vector2I k){
        if(fsTinggi.TryGetValue(k,out var h))return h;if(fsTinggi.Count>400)fsTinggi.Clear();
        const float s=8f/FsKisi;h=new float[FsKisi+1,FsKisi+1];for(int i=0;i<=FsKisi;i++)for(int j=0;j<=FsKisi;j++)h[i,j]=BrgTanah(new(k.X*8+i*s,k.Y*8+j*s));
        return fsTinggi[k]=h;
    }
    private float BrgPijak(Vector2 p){
        var k=BrgSel(p);var h=FsGrid(k);float x=(p.X-k.X*8)*FsKisi/8,y=(p.Y-k.Y*8)*FsKisi/8;int i=Math.Min((int)x,FsKisi-1),j=Math.Min((int)y,FsKisi-1);x-=i;y-=j;
        return x+y<=1?h[i,j]+(h[i+1,j]-h[i,j])*x+(h[i,j+1]-h[i,j])*y:h[i+1,j+1]+(h[i,j+1]-h[i+1,j+1])*(1-x)+(h[i+1,j]-h[i+1,j+1])*(1-y);
    }
    private float BrgAlas(Vector2 p,int level)=>level==0?BrgPijak(p):Grade(p)+tkTinggi[level]+.080f;
    private bool BrgDiKali(Vector2 p){float u=p.X-Kali(p.Y);return u<-.25f && u>-24.75f && Abs(p.Y-KAFirstBridge)>1.7f && Abs(p.Y-KASecondBridge)>1.7f;}

    private static void FsTambah(CollisionObject3D body,Shape3D shape,Transform3D t){uint o=body.CreateShapeOwner(body);body.ShapeOwnerSetTransform(o,t);body.ShapeOwnerAddShape(o,shape);}
    private static void FsKotak(StaticBody3D body,Vector2 c,Vector2 u,float w,float d,float y0,float y1){
        var n=new Vector3(-u.Y,0,u.X);
        FsTambah(body,new BoxShape3D{Size=new(w,y1-y0,d)},new(new Basis(new(u.X,0,u.Y),Vector3.Up,n),new(c.X,(y0+y1)/2,c.Y)));
    }
    private static void FsPrisma(StaticBody3D body,Vector2[] v,Func<Vector2,float> lo,Func<Vector2,float> hi){
        var parts=v.Length<4?[v]:Geometry2D.DecomposePolygonInConvex(v);
        if(parts.Count==0){var t=Geometry2D.TriangulatePolygon(v);for(int i=0;i+2<t.Length;i+=3)parts.Add([v[t[i]],v[t[i+1]],v[t[i+2]]]);}
        foreach(var q in parts)FsTambah(body,new ConvexPolygonShape3D{Points=q.Select(p=>new Vector3(p.X,lo(p),p.Y)).Concat(q.Select(p=>new Vector3(p.X,hi(p),p.Y))).ToArray()},Transform3D.Identity);
    }
    private void FsMulai(){
        barang=true;
        void Daftar(Rect2 box,Action<StaticBody3D> f)=>TkCatat(fsSel,box,.05f,new FsPadat(box,f));
        foreach(var h in parcels){var home=h;Daftar(TkKotak(h.V),b=>FsRumah(b,home));
            if(h.Use is >0 and <16)Daftar(new Rect2(h.Door,Vector2.Zero).Grow(1.4f),b=>{
                foreach(var f in new[]{kav2FrontByParcel.GetValueOrDefault(home.Key),kav2NicheByParcel.GetValueOrDefault(home.Key)})
                    if(f!=null){float g=Grade(f.P);FsKotak(b,f.P,f.S,f.W*.9f,f.D*.9f,g,g+.88f);}
            });}
        foreach(var s in tkIsi){var q=s;float g=Grade(s.Box.GetCenter());Daftar(s.Box,b=>FsPrisma(b,q.V,_=>g-.5f,_=>g+q.Tall));}
        foreach(var d in tkDek){var q=d;float H=tkTinggi[d.Level];Daftar(d.Box,b=>{FsPrisma(b,q.V,p=>Grade(p)+H-.10f,p=>Grade(p)+H+.080f);
            if(q.Kind==2)foreach(var o in TkPerabot(q))FsTambah(b,new CylinderShape3D{Radius=o.R*.86f,Height=1.1f},new(Basis.Identity,GroundAt(o.P,H+.62f)));});}
        for(int l=1;l<=2;l++)foreach(var blok in tkPetak.Values)foreach(var e in blok.Tepi[l]){
            if(e.Jenis==2||e.A.DistanceTo(e.B)<.1f)continue;var q=e;float H=tkTinggi[l];
            Daftar(TkKotak([e.A,e.B]).Grow(.05f),b=>{var c=(q.A+q.B)*.5f;var u=q.A.DirectionTo(q.B);float g=Grade(c)+H;
                FsKotak(b,c+u.Orthogonal()*(q.Jenis==1?.05f:.01f),u,q.A.DistanceTo(q.B),q.Jenis==1?.10f:.06f,g-.1f,g+(q.Jenis==1?2.3f:1.03f));});}
        foreach(var t in tkTangga){var q=t;Daftar(TkKotak([t.A,t.B]).Grow(.6f),b=>FsAnakTangga(b,q));}
        foreach(var r in tkKamar){var q=r;Daftar(TkKotak([r.P,r.Q]).Grow(r.Half),b=>{float y=Max(Grade(q.P),Grade(q.Q))+3.0f;FsKotak(b,(q.P+q.Q)*.5f,q.P.DirectionTo(q.Q),q.P.DistanceTo(q.Q),q.Half*2,y,y+2.5f*q.Tall);});}
        foreach(var o in KADensityFurnishings){var q=o;Daftar(new Rect2(o.P,Vector2.Zero).Grow(Max(o.W,o.L)),b=>{float g=Grade(q.P);FsKotak(b,q.P,q.S,q.W*2,q.L*2,g-.1f,g+.80f);});}
    }
    private void FsAnakTangga(StaticBody3D b,TkTangga t){
        float low=t.From==0?Grade(t.A)+.05f:Grade(t.A)+tkTinggi[t.From]+.07f,high=Grade(t.B)+tkTinggi[t.From+1]+.07f;
        int steps=(int)Round((high-low)/.215f);var u=t.U;var x=u.Orthogonal()*-1;
        for(int i=0;i<steps;i++){float y=Mathf.Lerp(low,high,(i+1f)/steps);FsKotak(b,t.World(0,(i+.5f)/steps*t.L),x,t.W,t.L/steps+.02f,y-.16f,y);}
        for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++){float f=(i+.5f)/4,y=Mathf.Lerp(low,high,f);FsKotak(b,t.World(s*(t.W*.5f+.02f),f*t.L),u,t.L/4+.02f,.05f,y-.2f,y+1.0f);}
    }
    private void FsRumah(StaticBody3D b,Persil h){
        float g=Grade(h.Centre);
        if(visitPlan is not {} plan || plan.Home!=h){FsPrisma(b,h.V,_=>g-.8f,_=>g+2.95f*h.Tingkat+.05f);return;}
        // An opened home is hollow: outside walls with a doorway, floors, rooms.
        for(int i=0;i<h.V.Length;i++){
            var p=h.V[i];var q=h.V[(i+1)%h.V.Length];var u=p.DirectionTo(q);float L=p.DistanceTo(q),top=plan.Base+plan.Rise*h.Floors;if(L<.03f)continue;var inward=-u.Orthogonal()*.05f;
            if(i==0 && h.Open){float half=(L-h.EntryWidth)/2;FsKotak(b,p+u*half/2+inward,u,half,.1f,g-.3f,top);FsKotak(b,q-u*half/2+inward,u,half,.1f,g-.3f,top);FsKotak(b,h.Door+inward,u,h.EntryWidth,.1f,plan.Base+2.05f,top);}
            else FsKotak(b,(p+q)/2+inward,u,L,.1f,g-.3f,top);
        }
        for(int f=0;f<h.Floors;f++){float y=plan.Base+plan.Rise*f;FsPrisma(b,h.V,_=>y-.22f,_=>y+.004f);
            foreach(var bay in plan.Levels[f]){
                if(bay.Kind is "Sajadah" or "Tangga")continue;var u=bay.U;
                if(!bay.Enclosed){FsKotak(b,bay.C,u,bay.W,bay.L,y,y+.80f);continue;}
                foreach(int s in new[]{-1,1})FsKotak(b,bay.At(s*(bay.W/2-.04f),0),bay.D,bay.L,.08f,y,y+2.3f);
                FsKotak(b,bay.At(0,bay.L/2-.04f),u,bay.W,.08f,y,y+2.3f);
                if(!bay.Open)FsKotak(b,bay.At(0,-bay.L/2+.04f),u,bay.W,.08f,y,y+2.3f);
                else{float side=(bay.W-bay.Gap)/2;foreach(int s in new[]{-1,1})FsKotak(b,bay.At(s*(bay.W-side)/2,-bay.L/2+.04f),u,side,.08f,y,y+2.3f);}
                float depth=ServiceDepth(bay);FsKotak(b,bay.At(0,bay.L/2-depth/2),u,bay.W-.1f,depth,y,y+.55f);
            }}
    }
    private StaticBody3D FsBadan()=>new(){CollisionLayer=FsDunia,CollisionMask=0,PhysicsMaterialOverride=new PhysicsMaterial{Friction=.8f,Bounce=.05f}};
    private void FsTanahBuat(Vector2I k){
        const int n=FsKisi;const float s=8f/n;var h=FsGrid(k);var faces=new List<Vector3>(n*n*6);
        for(int i=0;i<n;i++)for(int j=0;j<n;j++){
            if(BrgDiKali(new(k.X*8+(i+.5f)*s,k.Y*8+(j+.5f)*s)))continue;
            Vector3 P(int a,int b)=>new(k.X*8+a*s,h[a,b],k.Y*8+b*s);
            faces.AddRange([P(i,j),P(i+1,j),P(i,j+1),P(i+1,j),P(i+1,j+1),P(i,j+1)]);
        }
        var body=FsBadan();if(faces.Count>0){var shape=new ConcavePolygonShape3D{BackfaceCollision=true};shape.SetFaces(faces.ToArray());FsTambah(body,shape,Transform3D.Identity);}
        world.AddChild(body);fsTanah[k]=body;
    }
    private (Persil?,int) fsTamu;
    private void FsAlirkan(bool semua){
        var tamu=(visitPlan?.Home,visitPlan==null?0:visitPlan.Levels.SelectMany(l=>l).Aggregate(visitPlan.Home.Open?1:2,(s,b)=>s*3+(b.Open?1:0)));
        if(tamu!=fsTamu){ // a door moved: those two houses are cast again
            foreach(var f in fsHidup)if(f.Badan!=null && new[]{tamu.Item1,fsTamu.Item1}.Any(h=>h!=null && f.Box.Position.IsEqualApprox(TkKotak(h.V).Position))){f.Badan.QueueFree();f.Badan=null;}
            fsHidup.RemoveAll(f=>f.Badan==null);fsTamu=tamu;fsPusat=new(-9999,0);
        }
        int made=0;
        var c=new Vector2I(Mathf.FloorToInt(feet.X/8),Mathf.FloorToInt(feet.Y/8));
        for(int r=0;r<=2;r++)for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++)
            if(Math.Max(Math.Abs(i),Math.Abs(j))==r && !fsTanah.ContainsKey(c+new Vector2I(i,j)) && (semua||r==0||made++<1))FsTanahBuat(c+new Vector2I(i,j));
        if(semua||fsPusat.DistanceTo(feet)>1.2f){
            fsPusat=feet;fsPutaran++;var lo=TkSel(feet-Vector2.One*FsCincin);var hi=TkSel(feet+Vector2.One*FsCincin);
            for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++)if(fsSel.TryGetValue(new(x,y),out var bin))foreach(var f in bin){
                if(f.Lihat==fsPutaran||!f.Box.Grow(FsCincin).HasPoint(feet))continue;f.Lihat=fsPutaran;
                if(f.Badan!=null)continue;
                f.Badan=FsBadan();f.Buat(f.Badan);world.AddChild(f.Badan);fsHidup.Add(f);
            }
            fsHidup.RemoveAll(f=>{if(f.Lihat==fsPutaran||f.Box.Grow(FsCincin+5).HasPoint(feet))return false;f.Badan?.QueueFree();f.Badan=null;return true;});
            foreach(var k in fsTanah.Keys.Where(k=>Math.Max(Math.Abs(k.X-c.X),Math.Abs(k.Y-c.Y))>3).ToArray()){fsTanah[k].QueueFree();fsTanah.Remove(k);}
        }
    }

    // ---- one object: static picture far away, rigid body close by ----------
    private float BrgJangkau(Benda b){float r=brgData[b.Jenis].R;return (r<.045f?11:r<.08f?17:r<.16f?27:42)*(tier==Tier.Low?.75f:1);}
    private void BrgTampil(Benda b){
        if(b.Rupa!=null||b.Hilang)return;
        var d=brgData[b.Jenis];
        b.Rupa=b.Jenis==Brg.Motor?BrgMotor(b.Ragam):new MeshInstance3D{Mesh=BrgDapat(b.Jenis,b.Ragam).Jala,MaterialOverride=BrgMaterial(d.Bahan)};
        b.Rupa.VisibilityRangeEnd=BrgJangkau(b);
        if(d.R<.06f||d.Lapis==FsHelai)b.Rupa.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        b.Rupa.Transform=b.T;world.AddChild(b.Rupa);
    }
    private MeshInstance3D? brgMotorContoh;
    private MeshInstance3D BrgMotor(int v){
        if(brgMotorContoh==null){
            brgMotorContoh=new MeshInstance3D{Visible=false};world.AddChild(brgMotorContoh); // owned by the scene, so freed with it
            Bike(brgMotorContoh,Vector3.Zero,0);
            foreach(var solid in brgMotorContoh.FindChildren("*","CollisionObject3D",true,false))solid.Free(); // the loose body brings its own hull
            foreach(var m in brgMotorContoh.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
                if(m.MaterialOverride is ShaderMaterial s){var own=(ShaderMaterial)s.Duplicate();own.SetShaderParameter("carried",true);own.SetShaderParameter("parallax",false);m.MaterialOverride=own;m.VisibilityRangeEnd=42;}
        }
        var salin=(MeshInstance3D)brgMotorContoh.Duplicate();salin.Visible=true;return salin;
    }
    private void BrgHidupkan(Benda b,bool tidur=true){
        if(b.Badan!=null||b.Hilang)return;BrgTampil(b);
        var d=brgData[b.Jenis];
        if(!brgGesek.TryGetValue(b.Jenis,out var skin))brgGesek[b.Jenis]=skin=new PhysicsMaterial{Friction=d.Licin,Bounce=d.Pantul};
        var body=new RigidBody3D{Mass=d.Massa+b.Muatan,LinearDamp=d.Lapis==FsHelai?1.6f:.06f,AngularDamp=d.Lapis==FsHelai?2.2f:b.Jenis==Brg.Bola?.45f:.30f,
            ContinuousCd=d.R<.2f||d.Sandar,CollisionLayer=d.Lapis,CollisionMask=BrgKena(b),PhysicsMaterialOverride=skin,Transform=b.T,CanSleep=true};
        foreach(var (s,t) in BrgDapat(b.Jenis,b.Ragam).Bagian)FsTambah(body,s,t);
        body.Sleeping=tidur;b.Badan=body;b.Laju=Vector3.Zero;
        b.Rupa!.GetParent().RemoveChild(b.Rupa);b.Rupa.Transform=Transform3D.Identity;body.AddChild(b.Rupa);
        // The walker's own hull is kinematic, hence infinitely strong; contact
        // with it goes through BrgHalang, which has a person's strength.
        if(walker is PhysicsBody3D aku)body.AddCollisionExceptionWith(aku);
        world.AddChild(body);if(tidur)body.Sleeping=true;
        if(b.Paku is {} q){b.Engsel=new PinJoint3D{Position=q};world.AddChild(b.Engsel);b.Engsel.NodeA=body.GetPath();}
        brgAktif.Add(b);brgDariBadan[body.GetInstanceId()]=b;
    }
    private void BrgMatikan(Benda b){
        if(b.Badan==null)return;
        b.Engsel?.QueueFree();b.Engsel=null;b.T=b.Badan.GlobalTransform;brgDariBadan.Remove(b.Badan.GetInstanceId());brgAktif.Remove(b);
        if(b.Rupa!=null){b.Badan.RemoveChild(b.Rupa);if(b.Hilang){b.Rupa.QueueFree();b.Rupa=null;}else{b.Rupa.Transform=b.T;world.AddChild(b.Rupa);}}
        b.Badan.QueueFree();b.Badan=null;
    }
    private void BrgHapus(Benda b){b.Hilang=true;if(b.Badan!=null)BrgMatikan(b);b.Rupa?.QueueFree();b.Rupa=null;b.Petak?.Isi.Remove(b);}
    // Placed by a hand: exact transform, no solver until it is let go.
    private static uint BrgKena(Benda b)=>brgData[b.Jenis] is var d&&d.Lapis==FsHelai?FsDunia|FsBerat|FsRendah:
        d.Lapis==FsRingan?FsDunia|FsBerat|FsRingan|FsRendah|FsKendaraan|(d.Tinggi<.075f?0:FsOrang): // flat things are stepped over
        FsDunia|FsBerat|FsRingan|FsRendah|(b.Tergeser?FsKendaraan:0);
    // In somebody's hand it follows the hand: it can be seen and grabbed, but
    // must not shove the pan it stirs or the bin it empties into.
    private void BrgTaruh(Benda b,Transform3D t){
        b.T=t;if(b.Badan!=null){b.Badan.Freeze=true;b.Badan.CollisionLayer=FsTangan;b.Badan.CollisionMask=0;b.Badan.GlobalTransform=t;}else if(b.Rupa!=null)b.Rupa.Transform=t;
    }
    private void BrgLepas(Benda b,Vector3 v=default){
        b.Pemakai=null;if(b.Badan==null)return;BrgPadat(b);b.Badan.Sleeping=false;b.Badan.LinearVelocity=v;b.Laju=v;
    }
    private static void BrgPadat(Benda b){b.Badan!.Freeze=false;b.Badan.CollisionLayer=brgData[b.Jenis].Lapis;b.Badan.CollisionMask=BrgKena(b);}
    private void BrgMuatan(Benda b,float kg){b.Muatan=kg;if(b.Badan!=null)b.Badan.Mass=brgData[b.Jenis].Massa+kg;}

    // ---- people and vehicles as moving solids -------------------------------
    private readonly Dictionary<Node3D,AnimatableBody3D> fsOrang=new();
    private void FsTubuh(Node3D who,bool ada,Vector3 at,float yaw,Func<Shape3D> bentuk,float half,uint lapis){
        if(!fsOrang.TryGetValue(who,out var b)){
            if(!ada)return;
            b=new AnimatableBody3D{SyncToPhysics=false,CollisionLayer=lapis,CollisionMask=0,Position=at+Vector3.Up*half};
            FsTambah(b,bentuk(),Transform3D.Identity);world.AddChild(b);fsOrang[who]=b;
        }
        if(!ada){b.QueueFree();fsOrang.Remove(who);return;}
        b.GlobalTransform=new(new Basis(Vector3.Up,yaw),at+Vector3.Up*half);
    }
    private void FsRamai(){
        void Orang(Figure f){float h=f.Person.Height;bool dekat=f.Visible && f.GlobalPosition.DistanceSquaredTo(walker.Position)<12*12;
            FsTubuh(f,dekat,f.GlobalPosition,0,()=>new CylinderShape3D{Radius=.19f*h/1.65f,Height=h+.2f},h/2-.1f,FsOrang);}
        foreach(var n in neighbours)Orang(n.Actor);foreach(var n in tkWarga)Orang(n.Actor);foreach(var n in pemain)Orang(n.Tubuh);
        foreach(var v in trafik)foreach(var a in v.Awak)FsTubuh(a.F,v.Active&&a.Darat&&a.F.Visible&&a.K.At.DistanceSquaredTo(feet)<144,a.F.GlobalPosition,0,()=>new CylinderShape3D{Radius=.19f,Height=1.85f},.72f,FsOrang);
        FsTubuh(walker,true,walker.Position,0,()=>new CylinderShape3D{Radius=.21f,Height=1.82f},.71f,FsOrang);
        foreach(var v in trafik){bool besar=v.Need>3;float hi=besar?1.5f:1.0f;
            FsTubuh(v.Root,v.Active && v.Root.Visible && v.At.DistanceSquaredTo(feet)<18*18,v.Root.Position+Vector3.Up*.12f,v.Heading,()=>new BoxShape3D{Size=besar?new(1.5f,hi,3.7f):new(.46f,hi,1.75f)},hi/2,FsKendaraan);}
    }

    // ---- the player's own hands ---------------------------------------------
    private Benda? pegang,dudukDi;private float pegangLama,brgPesanWaktu;private string brgPesan="";
    private readonly PhysicsShapeQueryParameters3D brgRaba=new();
    // Coulomb limits decide what gives way: a person can sustain about 320 N.
    private Vector2 BrgHalang(Vector2 step,float dt){
        if(!barang||step==Vector2.Zero||dt<=0)return step;
        var space=GetWorld3D().DirectSpaceState;float y=walker.Position.Y;
        brgRaba.Shape??=new CylinderShape3D{Radius=.245f,Height=1.1f};brgRaba.CollisionMask=FsBerat|FsRendah;brgRaba.Margin=.01f;
        var skip=new Godot.Collections.Array<Rid>();if(pegang?.Badan is {} own)skip.Add(own.GetRid());
        for(int pass=0;pass<4 && step.LengthSquared()>1e-9f;pass++){
            brgRaba.Exclude=skip;brgRaba.Transform=new(Basis.Identity,new(feet.X+step.X,y+.32f+.55f,feet.Y+step.Y));
            var hit=space.GetRestInfo(brgRaba);if(hit.Count==0)break;
            skip.Add(hit["rid"].AsRid());
            if(!brgDariBadan.TryGetValue(hit["collider_id"].AsUInt64(),out var b)||b.Badan==null)continue;
            var pt=hit["point"].AsVector3();var into=new Vector2(pt.X-feet.X,pt.Z-feet.Y);
            into=into.LengthSquared()<1e-5f?step.Normalized():into.Normalized();
            float toward=step.Dot(into);if(toward<=0)continue;
            var body=b.Badan;body.Sleeping=false;var dir=new Vector3(into.X,0,into.Y);
            float want=toward/dt,have=body.LinearVelocity.Dot(dir),push=Min((body.Mass>40?90:TenagaDorong)*dt,Max(0,want-have)*body.Mass);
            // Nobody leans on a parked motorbike by accident: past 40 kg a
            // walking body only rests its weight; a deliberate shove is G.
            // Palms meet furniture near its middle, so tall things tip and low ones slide.
            var at=new Vector3(pt.X,Mathf.Clamp(pt.Y,y+.25f,y+(body.Mass>40?.45f:.95f)),pt.Z)-body.GlobalPosition;
            body.ApplyImpulse(dir*push,at);
            float gives=Mathf.Clamp(have/Max(.05f,want),0,1);
            step-=into*toward*(1-gives);
        }
        return step;
    }
    private Benda? BrgIncar(float reach=1.9f){
        if(!barang||Indoors&&visitPlan==null)return null;
        var from=walker.Position+Vector3.Up*1.15f;var dir=firstPerson?-camera.GlobalBasis.Z:walker.Basis.Z;
        if(firstPerson){
            var ray=PhysicsRayQueryParameters3D.Create(camera.GlobalPosition,camera.GlobalPosition+dir*(reach+.5f),FsDunia|FsBerat|FsRingan|FsRendah|FsHelai|FsTangan);
            var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
            if(hit.Count>0 && brgDariBadan.TryGetValue(hit["collider_id"].AsUInt64(),out var seen))return seen;
        }
        Benda? best=null;float score=float.MaxValue;
        foreach(var b in brgAktif){
            if(b==pegang||b.Hilang)continue;var to=b.T.Origin+b.T.Basis.Y*brgData[b.Jenis].Tinggi*.5f-from;float d=to.Length();if(d>reach+brgData[b.Jenis].R)continue;
            float off=firstPerson?to.Normalized().Dot(dir):new Vector2(to.X,to.Z).Normalized().Dot(new Vector2(dir.X,dir.Z));if(off<(firstPerson?.90f:.35f))continue;
            float s=d*(1.6f-off);if(s<score){score=s;best=b;}
        }
        return best;
    }
    private void BrgKatakan(string s){brgPesan=s;brgPesanWaktu=2.6f;}
    private void BrgAmbil(){
        if(pegang is {} now){BrgTurunkan(now);return;}
        if(BrgIncar() is not {} b||b.Badan==null)return;
        float kg=brgData[b.Jenis].Massa;
        if(b.Pemakai is Pemain p){p.Kaget(walker.Position);BrgKatakan($"{BrgNama(b.Jenis)} sedang dipakai");return;}
        if(kg>27){BrgKatakan($"{BrgNama(b.Jenis)} {kg:0} kg: terlalu berat diangkat, dorong saja");return;}
        BrgCabut(b);pegang=b;pegangLama=0;b.Pemakai=walker;b.Badan.Sleeping=false;b.Badan.CollisionMask&=~FsOrang;b.Badan.GravityScale=0;b.Badan.CanSleep=false;
    }
    // Off the nail: from now on its place is the ground below it.
    private void BrgCabut(Benda b){
        if(b.Paku==null)return;b.Paku=null;b.Engsel?.QueueFree();b.Engsel=null;
        b.Rumah=new(new Basis(Vector3.Up,b.T.Basis.GetEuler().Y),new(b.Di.X,BrgAlas(b.Di,b.Lantai)+.005f,b.Di.Y));
    }
    private void BrgTurunkan(Benda b,Vector3 v=default){
        pegang=null;b.Pemakai=null;if(b.Badan==null)return;
        b.Badan.GravityScale=1;b.Badan.CanSleep=true;b.Badan.LinearDamp=brgData[b.Jenis].Lapis==FsHelai?1.6f:.06f;b.Badan.AngularDamp=.3f;if(brgData[b.Jenis].Lapis==FsRingan&&brgData[b.Jenis].Tinggi>=.075f)b.Badan.CollisionMask|=FsOrang;
        if(v!=default){b.Badan.LinearVelocity=v;b.Badan.AngularVelocity=new(v.Z*.35f,.4f,-v.X*.35f);}
    }
    // Same muscular work for every object, so speed falls with root mass.
    private static float BrgLajuLempar(float kg)=>Min(11,Sqrt(2*58/Max(.2f,kg)));
    private Vector3 BrgArah()=>firstPerson?-camera.GlobalBasis.Z:(walker.Basis.Z+Vector3.Up*.28f).Normalized();
    private void BrgLempar(){
        if(pegang is {} b){BrgTurunkan(b,(BrgArah()+Vector3.Up*.12f).Normalized()*BrgLajuLempar(brgData[b.Jenis].Massa));return;}
        if(BrgIncar(1.5f) is not {} q||q.Badan==null)return;
        float kg=brgData[q.Jenis].Massa+q.Muatan;var dir=BrgArah();dir=new Vector3(dir.X,q.Jenis==Brg.Bola?.32f:.12f,dir.Z).Normalized();
        if(q.Pemakai is Pemain p)p.Kaget(walker.Position);
        q.Badan.Sleeping=false;var hit=firstPerson&&kg>3?Vector3.Up*Min(.6f,brgData[q.Jenis].Tinggi*.6f):Vector3.Up*brgData[q.Jenis].Tinggi*.35f;
        q.Badan.ApplyImpulse(dir*Min(42,kg*8.5f),q.Badan.GlobalBasis*hit);kick=.45f;
    }
    private float kick;
    private void BrgDuduk(){
        if(dudukDi!=null){BrgBangun();return;}
        if(BrgIncar() is not {} b||brgData[b.Jenis].Duduk<=0||b.Badan==null)return;
        if(b.Pemakai!=null){BrgKatakan("Tempat itu sudah diduduki");return;}
        if(b.T.Basis.Y.Y<.9f){b.Badan.Sleeping=false;b.Badan.LinearVelocity=Vector3.Up*1.2f;b.Badan.AngularVelocity=b.T.Basis.Y.Cross(Vector3.Up)*4.2f;return;} // set it upright first
        dudukDi=b;b.Pemakai=walker;BrgMuatan(b,58);
    }
    private void BrgBangun(){if(dudukDi is {} b){BrgMuatan(b,0);b.Pemakai=null;}dudukDi=null;}
    private bool BrgPoseDuduk(float dt,bool gerak){
        if(dudukDi is not {} b)return false;
        if(gerak||b.Badan==null||b.T.Basis.Y.Y<.85f||b.Di.DistanceTo(feet)>1.6f){BrgBangun();return false;}
        var f=(Figure)walker;var z=b.T.Basis.Z;float yaw=Atan2(z.X,z.Z);
        walker.Rotation=new(0,yaw,0);float seat=brgData[b.Jenis].Duduk;f.DudukPada(seat+.0f,.05f,idleTime);
        var o=b.T.Origin;walker.Position=new Vector3(o.X,o.Y,o.Z)+new Vector3(z.X,0,z.Z)*.02f;
        return true;
    }
    private void BrgTangan(float dt){
        kick=Max(0,kick-dt);
        if(pegang is not {} b)return;
        if(b.Badan==null){pegang=null;return;}
        pegangLama+=dt;var body=b.Badan;var d=brgData[b.Jenis];float kg=d.Massa;
        float reach=.34f+Min(.32f,d.R),yaw=firstPerson?lookYaw+PI:walker.Rotation.Y;var ahead=new Vector3(Sin(yaw),0,Cos(yaw));
        float lift=kg>12?.62f:.92f;if(firstPerson)lift+=Mathf.Clamp(lookPitch*.9f,-.55f,.5f);
        var centre=body.ToGlobal(body.CenterOfMass);var want=walker.Position+ahead*reach+Vector3.Up*lift;var err=want-centre;
        if(err.Length()>1.5f && pegangLama>.6f){BrgTurunkan(b);return;}
        // Critically damped grip, limited to what two arms can pull.
        float w=13;var acc=err*w*w-2*w*body.LinearVelocity;float cap=360/kg;if(acc.Length()>cap)acc=acc.Normalized()*cap;
        body.LinearVelocity+=acc*dt;
        var goal=new Basis(Vector3.Up,yaw);var rot=(goal*body.GlobalBasis.Orthonormalized().Inverse()).GetRotationQuaternion();
        float ang=2*Acos(Mathf.Clamp(Abs(rot.W),0,1));var axis=new Vector3(rot.X,rot.Y,rot.Z)*(rot.W<0?-1:1);if(axis.LengthSquared()>1e-6f)axis=axis.Normalized();
        body.AngularVelocity=body.AngularVelocity.Lerp(axis*ang*8,Min(1,dt*12));
        if(!firstPerson){var side=new Vector3(ahead.Z,0,-ahead.X);var f=(Figure)walker;float half=Mathf.Clamp(d.R*.8f,.05f,.24f);for(int i=0;i<2;i++)f.Raih(i,centre+side*(i*2-1)*half-ahead*.04f,Min(1,pegangLama*5));}
    }

    // ---- impacts --------------------------------------------------------------
    private readonly Dictionary<Bunyi,AudioStreamWav> brgSuara=new();private readonly List<AudioStreamPlayer3D> brgCorong=new();private int brgCorongKe;
    // Struck objects ring as a few damped modes; the ratios give the material.
    private AudioStreamWav BrgGema(Bunyi b){
        if(brgSuara.TryGetValue(b,out var known))return known;
        var (f,decay,noise,modes)=b switch{Bunyi.Logam=>(620f,7f,.10f,new[]{1f,2.76f,5.40f,8.93f}),Bunyi.Kaca=>(2150f,16f,.12f,new[]{1f,2.32f,4.25f}),Bunyi.Kayu=>(260f,34f,.25f,new[]{1f,2.6f,4.9f}),
            Bunyi.Plastik=>(340f,42f,.35f,new[]{1f,1.9f,3.1f}),Bunyi.Batu=>(480f,60f,.55f,new[]{1f,2.2f}),_=>(110f,48f,.8f,new[]{1f,1.7f})};
        const int rate=22050;int n=(int)(rate*Min(.7f,5.5f/decay));var data=new byte[n*2];uint seed=77;float low=0;
        for(int i=0;i<n;i++){float t=i/(float)rate,s=0;for(int m=0;m<modes.Length;m++)s+=Sin(Tau*f*modes[m]*t)*Exp(-decay*(1+m*.7f)*t)/(1+m);
            seed=seed*1664525+1013904223;low+=(((seed>>16)/32768f-1)-low)*.45f;s+=low*noise*3*Exp(-90*t);
            short q=(short)Mathf.Clamp(s*11000,-32000,32000);data[2*i]=(byte)q;data[2*i+1]=(byte)(q>>8);}
        return brgSuara[b]=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=rate,Data=data};
    }
    private void BrgBunyi(Benda b,Vector3 at,float dv){
        if(brgCorong.Count==0)for(int i=0;i<10;i++){var p=new AudioStreamPlayer3D{MaxDistance=26,UnitSize=3};world.AddChild(p);brgCorong.Add(p);}
        var s=brgCorong[brgCorongKe++%brgCorong.Count];s.Position=at;s.Stream=BrgGema(brgData[b.Jenis].Suara);
        s.PitchScale=Mathf.Clamp(1.35f-.22f*Log(Max(.05f,brgData[b.Jenis].Massa))/2.3f,.5f,2.0f);s.VolumeDb=Mathf.Clamp(-26+7*dv,-26,2);s.Play();
    }
    private void BrgPecahkan(Benda b){
        var at=b.T.Origin+b.T.Basis.Y*brgData[b.Jenis].Tinggi*.4f;var v=b.Laju;var mat=brgData[b.Jenis].Bahan;bool tanah=mat==FinishKind.Clay;brgPecahJumlah++;
        int n=tanah?6:5;var petak=b.Petak;int lantai=b.Lantai;BrgHapus(b);
        for(int i=0;i<n;i++){float a=i*Tau/n;var bit=new Benda(tanah?Brg.PecahanTanah:Brg.PecahanKaca,i,new(new Basis(new Vector3(Sin(a),.4f,Cos(a)).Normalized(),a),at+new Vector3(Cos(a),.2f,Sin(a))*.07f),lantai){Sementara=true,Petak=petak};
            petak?.Isi.Add(bit);BrgHidupkan(bit,false);bit.Badan!.LinearVelocity=v*.35f+new Vector3(Cos(a),.9f,Sin(a))*1.1f;bit.Laju=bit.Badan.LinearVelocity;bit.Badan.AngularVelocity=new Vector3(a,3-a,2)*2;}
    }
    private float brgAngin;
    private void BrgLangkah(float dt){
        if(!barang)return;
        BrgAlirkan(false);FsAlirkan(false);
        // Wake the ring, put everything outside it back to a still picture.
        foreach(var p in brgDekat)foreach(var b in p.Isi)if(b.Badan==null&&b.T.Origin.DistanceSquaredTo(walker.Position)<BrgDekat*BrgDekat)brgAntre.Add(b);
        int budget=brgAntre.Count>120?60:14;foreach(var b in brgAntre){if(budget--<=0)break;bool dipegang=b.Pemakai is Pemain q&&q.Bawa==b;BrgHidupkan(b);if(dipegang)b.Badan!.Freeze=true;}
        brgAntre.Clear();
        for(int i=brgAktif.Count-1;i>=0;i--){
            if(i>=brgAktif.Count)continue;var b=brgAktif[i];var body=b.Badan!;
            float d2=b.T.Origin.DistanceSquaredTo(walker.Position);bool still=body.Sleeping||body.Freeze;
            if(d2>(BrgDekat+3)*(BrgDekat+3) && (still||d2>30*30) && b!=pegang){BrgMatikan(b);continue;}
            if(still){if(body.Sleeping)b.Laju=Vector3.Zero;continue;}
            b.Umur=idleTime;b.T=body.GlobalTransform;if((body.CollisionMask&FsKendaraan)==0&&brgData[b.Jenis].Lapis!=FsHelai&&b.Tergeser)body.CollisionMask|=FsKendaraan;var v=body.LinearVelocity;float dv=(v-b.Laju-Vector3.Down*9.8f*dt*body.GravityScale).Length();
            var at=b.T.Origin;
            if(b!=pegang && dv>.9f){
                BrgBunyi(b,at,dv);
                if(dv>2.2f && brgData[b.Jenis].Suara is Bunyi.Kaca or Bunyi.Logam)foreach(var o in pemain)o.Dengar(at);
                if(brgData[b.Jenis].Pecah && dv>3.1f){b.Laju=v;BrgPecahkan(b);continue;}
            }
            b.Laju=v;
            var p=b.Di;
            if(BrgDiKali(p)){
                float depth=-7.32f-at.Y;
                if(depth>0){float m=body.Mass;if(brgData[b.Jenis].Apung)body.ApplyCentralForce(Vector3.Up*m*9.8f*Min(2.2f,depth*7));
                    body.ApplyCentralForce((new Vector3(0,0,.42f)-v)*m*2.4f);body.AngularVelocity*=1-Min(.9f,dt*2);}
                if(at.Y<-9.2f){if(b==pegang)pegang=null;BrgHapus(b);}
                continue;
            }
            bool padat=fsTanah.ContainsKey(BrgSel(p));float bawah=BrgPijak(p);
            if(!padat||at.Y<bawah-.05f&&b!=pegang&&b.Lantai==0&&KAV2WallMate(null!,p)==null){
                // Pinched between a sole or chair leg and the road: it squirts out
                // sideways, away from whatever pressed on it.
                var keluar=Vector2.Zero;
                if(padat){brgBocor++;foreach(var o in fsOrang.Values)Tolak(new(o.GlobalPosition.X,o.GlobalPosition.Z),.45f);foreach(var o in brgAktif)if(o!=b&&brgData[o.Jenis].Lapis!=FsRingan)Tolak(o.Di,brgData[o.Jenis].R+.15f);
                    void Tolak(Vector2 q,float r){var e=p-q;float l=e.Length();if(l<r)keluar+=(l<.01f?Vector2.FromAngle(b.Ragam):e/l)*(r-l);}}
                keluar=keluar.LimitLength(.22f);var q2=p+keluar;if(!HidupBebas(q2,0))q2=p;
                body.GlobalTransform=new(b.T.Basis,new(q2.X,Max(at.Y,BrgPijak(q2)+.012f),q2.Y));body.LinearVelocity=new(keluar.X*3,0,keluar.Y*3);b.Laju=body.LinearVelocity;
            }
        }
        // Gusts pick at wrappers and dry leaves.
        brgAngin-=dt;
        if(brgAngin<0 && brgAktif.Count>0 && !stillWeather){brgAngin=.35f+.5f*Acak((int)(idleTime*10),4);
            for(int k=0;k<12;k++){var b=brgAktif[(int)(Acak((int)(idleTime*60)+k,5)*brgAktif.Count)%brgAktif.Count];if(b.Jenis is not (Brg.Bungkus or Brg.Koran or Brg.DaunKering or Brg.GelasPlastik)||b.Pemakai!=null||b.Badan!.Freeze)continue;
                float a=idleTime*.13f;b.Badan.Sleeping=false;b.Badan.LinearVelocity+=new Vector3(Cos(a),.55f,Sin(a))*(.5f+.7f*Max(0,windBend));break;}}
        brgRintang.Clear();foreach(var b in brgAktif)if(b.Tergeser&&b!=pegang&&brgData[b.Jenis].R>.12f&&brgData[b.Jenis].Lapis!=FsHelai&&b.Lantai==0)brgRintang.Add(b);
        BrgTangan(dt);FsRamai();brgPesanWaktu-=dt;
    }
    private readonly List<Benda> brgAntre=new();
    // Heavy goods lying where people walk or drive, for those who must go round.
    private readonly List<Benda> brgRintang=new();
    private bool BrgAda(Vector2 p,float r){foreach(var b in brgRintang)if(b.Di.DistanceSquaredTo(p)<(brgData[b.Jenis].R+r)*(brgData[b.Jenis].R+r))return true;return false;}
    private string BrgPetunjuk(){
        if(!barang)return "";if(brgPesanWaktu>0)return $"   •   {brgPesan}";
        if(dudukDi!=null)return "   •   R  Berdiri";
        if(pegang is {} h)return $"   •   {BrgNama(h.Jenis)}:  F  Taruh    Klik/G  Lempar";
        if(BrgIncar() is not {} b)return "";var d=brgData[b.Jenis];
        return $"   •   {BrgNama(b.Jenis)}:  "+(d.Massa<=27?"F  Ambil    ":"")+"Klik/G  Dorong"+(d.Duduk>0&&b.Pemakai==null?(b.T.Basis.Y.Y<.9f?"    R  Tegakkan":"    R  Duduk"):"");
    }
    private bool BrgInput(InputEvent e){
        if(!barang)return false;
        if(e is InputEventMouseButton{Pressed:true,ButtonIndex:MouseButton.Left}){BrgLempar();return true;}
        if(e is not InputEventKey{Pressed:true,Echo:false} k)return false;
        if(k.Keycode==Key.F){BrgAmbil();return true;}
        if(k.Keycode==Key.G){BrgLempar();return true;}
        if(k.Keycode==Key.R){BrgDuduk();return true;}
        return false;
    }
}
