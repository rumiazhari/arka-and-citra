using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Shortest way over the decks of one level, on a 16 cm grid, from a point
    // to every cell a body can stand on. Decks are followed as the player does.
    private Dictionary<Vector2I,Vector2I> TkSebar(Vector2 start,int level){
        const float cell=.12f;Vector2 At(Vector2I c)=>new(c.X*cell,c.Y*cell);
        var from=new Dictionary<Vector2I,Vector2I>();var queue=new Queue<Vector2I>();
        var s=new Vector2I((int)Round(start.X/cell),(int)Round(start.Y/cell));
        var seed=s;float best=9;
        for(int i=-4;i<=4;i++)for(int j=-4;j<=4;j++){
            var c=s+new Vector2I(i,j);float d=At(c).DistanceTo(start);
            if(d<best && TkDekBebas(At(c),level)){best=d;seed=c;}
        }
        if(best>8)return from;
        from[seed]=seed;queue.Enqueue(seed);
        while(queue.Count>0 && from.Count<120000){
            var c=queue.Dequeue();
            foreach(var d in new[]{Vector2I.Up,Vector2I.Down,Vector2I.Left,Vector2I.Right}){
                var n=c+d;if(from.ContainsKey(n) || !TkDekBebas(At(n),level) || !TkDekBebas((At(n)+At(c))*.5f,level))continue;
                from[n]=c;queue.Enqueue(n);
            }
        }
        return from;
    }
    private static readonly float tkSel=.12f;
    private void TkBerdiri(Vector2 p){LeaveHouse();feet=p;lastBlock=new(-500,-500);StreamKota();walker.Position=WalkingPoint();}
    private bool TkJalanKe(Vector2 goal,int limit=600){
        for(int i=0;i<limit && feet.DistanceTo(goal)>.05f;i++){
            var before=feet;StrideKota((goal-feet).LimitLength(.08f));
            if(feet==before)return false;
        }
        return feet.DistanceTo(goal)<.12f;
    }
    // Part of --cek-kelurahan; alone with --cek-tingkat.
    private void TkPeriksa(){
        void Harus(bool ok,string what){if(!ok)throw new InvalidOperationException("Tingkat: "+what);}
        Harus(tkIsi.Count>10000 && tkDek.Count>2000 && tkTangga.Count>80 && tkKamar.Count>300,"data kosong");
        Harus(parcels.All(h=>h.Tingkat>=h.Floors) && parcels.Average(h=>(float)h.Tingkat)>2,"tingkat bangunan");
        // 1. infill and stairs leave every walkway of the crowd open
        int probes=0,shut=0;
        for(int i=0;i<junctions.Count;i++)foreach(int j in junctions[i].Next){
            if(j<=i)continue;var a=junctions[i].Point;var b=junctions[j].Point;
            int n=Math.Max(1,(int)(a.DistanceTo(b)/1.5f));
            for(int k=0;k<=n;k++){probes++;var p=a.Lerp(b,k/(float)n);
                Harus(TkIsiDi(p)==null,$"bangunan sisipan di atas jalan {p}");if(!TkTanahBebas(p))shut++;}
        }
        Harus(shut<probes*.004f,$"jalan warga terhalang {shut}/{probes}");
        // 2. each flight lands on a deck; every deck of a level is reached
        var reached=new HashSet<Vector2I>[]{new(),new(),new()};var nets=new List<(TkTangga T,Dictionary<Vector2I,Vector2I> Net)>();
        foreach(var t in tkTangga.OrderBy(t=>t.From)){
            int level=t.From+1;var top=t.World(0,t.L+.45f);
            var known=new Vector2I((int)Round(top.X/tkSel),(int)Round(top.Y/tkSel));
            if(reached[level].Contains(known))continue;
            var net=TkSebar(top,level);Harus(net.Count>8,$"tangga {t.Id} tidak bermuara di selasar");
            foreach(var c in net.Keys)reached[level].Add(c);
            if(level==1)nets.Add((t,net));
        }
        int lost=0,walk=0;
        foreach(var d in tkDek){
            if(d.Kind==2 || d.V.Length!=4)continue;var c=d.V.Aggregate(Vector2.Zero,(s,p)=>s+p)/4;
            if(!TkDekBebas(c,d.Level))continue;walk++;
            var g=new Vector2I((int)Round(c.X/tkSel),(int)Round(c.Y/tkSel));bool ok=false;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)ok|=reached[d.Level].Contains(g+new Vector2I(i,j));
            if(!ok)lost++;
        }
        Harus(walk>1500 && lost<walk*.02f,$"selasar terputus {lost}/{walk}");
        // 3. climb, cross and come down again with the player's own movement
        int climbed=0,crossed=0,down=0,upper=0;
        foreach(var (t,net) in nets.OrderByDescending(n=>n.Net.Count).Take(5)){
            TkBerdiri(t.World(0,-.55f));
            Harus(CanWalk(feet),$"kaki tangga {t.Id} tertutup");float ground=walker.Position.Y;
            Harus(TkJalanKe(t.World(0,t.L+.4f)) && lantai==1 && naik<0,$"tidak bisa naik tangga {t.Id}");
            Harus(TkTitik().Y-ground>2.6f,"tinggi selasar");climbed++;
            // farthest bridge of this network, then on to another stair if it has one
            Vector2I Sel(Vector2 p)=>new((int)Round(p.X/tkSel),(int)Round(p.Y/tkSel));
            var other=tkTangga.Where(o=>o!=t && o.From==0 && net.ContainsKey(Sel(o.World(0,o.L+.4f)))).OrderByDescending(o=>o.B.DistanceTo(t.B)).FirstOrDefault();
            var goal=other!=null?Sel(other.World(0,other.L+.4f)):net.Keys.MaxBy(c=>(new Vector2(c.X,c.Y)*tkSel).DistanceSquaredTo(feet));
            var way=new List<Vector2>();for(var c=goal;net[c]!=c;c=net[c])way.Add(new Vector2(c.X,c.Y)*tkSel);way.Reverse();
            bool bridge=false;
            foreach(var p in way){
                Harus(TkJalanKe(p,40) && lantai==1,$"selasar buntu di {p}");
                bridge|=tkDekSel.TryGetValue(TkSel(p),out var bin) && bin.Any(d=>d.Kind==1 && Geometry2D.IsPointInPolygon(p,d.V));
            }
            if(bridge)crossed++;
            if(other!=null){
                Harus(TkJalanKe(other.World(0,-.6f)) && lantai==0 && naik<0 && CanWalk(feet),$"tidak bisa turun di tangga {other.Id}");down++;
            }
        }
        Harus(climbed==5 && crossed>0 && down>0,$"rute atas {climbed}/{crossed}/{down}");
        foreach(var t in tkTangga.Where(t=>t.From==1).Take(3)){
            LeaveHouse();feet=t.World(0,-.4f);lantai=1;StreamKota();
            Harus(TkJalanKe(t.World(0,t.L+.4f)) && lantai==2,$"tidak bisa naik ke tingkat tiga {t.Id}");
            Harus(TkJalanKe(t.World(0,-.4f)) && lantai==1,$"tidak bisa turun dari tingkat tiga {t.Id} y={t.Local(feet)} lantai={lantai} naik={naik}");upper++;
        }
        Harus(upper>0,"tingkat tiga kosong");
        // 4. a rail holds: nobody walks off the edge
        var rim=tkDek.First(d=>d.Kind==0 && d.Level==1 && TkDekBebas(d.V.Aggregate(Vector2.Zero,(s,p)=>s+p)/d.V.Length,1));
        for(int k=0;k<16;k++){
            LeaveHouse();feet=rim.V.Aggregate(Vector2.Zero,(s,p)=>s+p)/rim.V.Length;lantai=1;
            for(int i=0;i<60;i++){StrideKota(Vector2.FromAngle(k*Tau/16)*.08f);Harus(naik>=0 || lantai==0 || TkDekBebas(feet,lantai),"pagar tembus");}
        }
        LeaveHouse();
        GD.Print($"KA_TINGKAT sisipan={tkIsi.Count} dek={tkDek.Count} tangga={tkTangga.Count} jaringan={nets.Count} naik={climbed} jembatan={crossed} turun={down} lt3={upper} kamar_lompat={tkKamar.Count} jalan_terhalang={shut}/{probes} selasar_putus={lost}/{walk} rerata_tingkat={parcels.Average(h=>(float)h.Tingkat):F2} blok_dibangun={tkBlokDibangun} blok_terlama_ms={tkMsTerlama:F1}");
    }

    // --gambar-tingkat [--bidik=0,3]: review plates of the upper kampung.
    private bool tkPotret;
    private void TkPotret(){
        var picks=potretPilih??Enumerable.Range(0,8).ToArray();
        if(frames++==0){
            SetFirstPerson(true);
            int shot=picks[worldShot];
            var tall=tkJalur.Where(j=>j.Level==2).OrderByDescending(j=>TkPanjang(j.P)).ToArray();
            var zig=tkDek.Where(d=>d.Kind==1).OrderByDescending(d=>tkDek.Count(o=>o.Level==1 && o.Box.GetCenter().DistanceTo(d.Box.GetCenter())<11)).ToArray();
            var teras=tkDek.Where(d=>d.Kind==2).OrderByDescending(d=>TkPerabot(d).Length*4+d.Box.Area*.1f).ToArray();
            // A plate needs open air between the lens and its subject.
            bool Lapang(Vector2 a,Vector2 b,float margin=.55f){
                var side=a.DirectionTo(b).Orthogonal()*margin;int n=(int)(a.DistanceTo(b)/.4f)+1;
                for(int i=0;i<=n;i++)foreach(float s in new[]{-1f,0,1}){var p=a.Lerp(b,i/(float)n)+side*s;if(KAV2WallMate(null!,p)!=null || TkIsiDi(p)!=null)return false;}
                return !tkTangga.Any(t=>t.From==0 && Abs(t.Local(a).X)<.9f && t.Local(a).Y>-.8f && t.Local(a).Y<t.L+.8f);
            }
            Vector2 eye;Vector3 look,at;int level=0;
            Vector3 Up(Vector2 p,int l,float y)=>GroundAt(p,(l==0?.06f:tkTinggi[l]+.08f)+y);
            if(shot is 0 or 6){ // from the lane, a bridge overhead
                var found=(m:Vector2.Zero,e:Vector2.Zero);int skip=shot==0?0:3;
                foreach(var d in zig){
                    var c=d.Box.GetCenter();var q=KAV2StreetEdges(c).OrderBy(q=>Geometry2D.GetClosestPointToSegment(c,q.Item1,q.Item2).DistanceTo(c)).First();
                    var u=q.Item1.DirectionTo(q.Item2);var m=Geometry2D.GetClosestPointToSegment(c,q.Item1,q.Item2);
                    var e=new[]{m-u*7.5f,m+u*7.5f}.FirstOrDefault(e=>Lapang(e,m,.4f));
                    if(e==default || skip-->0)continue;
                    found=(m,e);break;
                }
                eye=found.e;at=Up(eye,0,1.6f);look=Up(found.m,0,2.5f);
            }else if(shot==1 || shot==4){ // walking the gallery
                var j=shot==1?tkJalur.Where(q=>q.Level==1).OrderByDescending(q=>TkPanjang(q.P)).First():tall[0];level=j.Level;
                eye=TkSepanjang(j.P,1.2f,out _);var t=TkSepanjang(j.P,8,out _);at=Up(eye,level,1.58f);look=Up(t,level,1.05f);
            }else if(shot==2 || shot==5){ // foot of a stair
                var t=tkTangga.Where(q=>q.From==0).OrderByDescending(q=>tkDek.Count(o=>o.Box.GetCenter().DistanceTo(q.B)<14)).Where(q=>Lapang(q.World(.75f,-3.2f),q.World(0,-.3f),.3f)).Skip(shot==2?1:4).First();
                eye=t.World(.75f,-3.2f);at=Up(eye,0,1.62f);look=Up(t.World(0,2),0,2.1f);
            }else if(shot==3){ // terrace
                var d=teras[0];level=1;var c=d.V.Aggregate(Vector2.Zero,(s,p)=>s+p)/d.V.Length;var far=d.V.MaxBy(p=>p.DistanceTo(c));eye=c.Lerp(far,.72f);at=Up(eye,1,1.68f);look=Up(c.Lerp(far,-.5f),1,.85f);
            }else{ // over the roofs
                var d=zig[0];eye=d.Box.GetCenter()+new Vector2(-15,17);at=Up(eye,0,19);look=Up(d.Box.GetCenter(),0,3);
            }
            TkBerdiri(eye);if(level>0)lantai=level;walker.Position=WalkingPoint();
            foreach(var p in neighbours)p.Actor.Visible=false;foreach(var w in tkWarga)w.Jalur=-1;
            StreetCrowd(0);KotaTrafikReset();for(int i=0;i<40;i++){idleTime+=1/30f;StreetCrowd(1/30f);TkKerumunan(1/30f);KotaTrafik(1/30f);}
            foreach(var p in neighbours)if(p.Actor.Position.DistanceTo(at)<2.6f)p.Actor.Visible=false;
            foreach(var p in tkWarga)if(p.Actor.Position.DistanceTo(at)<2.4f)p.Actor.Visible=false;
            foreach(var o in trafik)if(o.At.DistanceTo(eye)<3.2f){o.Active=false;o.Root.Visible=false;}
            KotaCamera();guide.Visible=false;if(cameraHelp!=null)cameraHelp.Visible=false;
            camera.Position=at;camera.LookAt(look);if(shot==7){camera.Fov=62;foreach(var h in around)if(h.Shell!=null)h.Shell.Visible=true;}
        }
        if(frames<3)return;
        using var img=GetViewport().GetTexture().GetImage();
        img.SaveJpg(ReviewFile($"tingkat-{picks[worldShot]:00}.jpg"),.94f);
        frames=0;if(++worldShot==picks.Length){tkPotret=false;GetTree().Quit();}
    }
}
