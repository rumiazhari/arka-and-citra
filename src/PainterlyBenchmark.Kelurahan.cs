using Godot;
using ArkaAndCitra.Population;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private bool kota;
    private float eastLimit;
    private float[] bend=null!;
    private Vector2 feet;
    private readonly List<Persil> parcels=new();
    private readonly List<(Vector2 a,Vector2 b,float width)> paths=new();
    private readonly Dictionary<Vector2I,List<Persil>> blocks=new();
    private readonly List<Persil> around=new();
    private Vector2I lastBlock=new(-500,-500);
    private Label guide=null!;
    private readonly List<Vector2> destinations=new();
    private TextureRect atlas=null!;
    private Label kotaLegend=null!;
    private ColorRect pin=null!;
    private int stopIndex;
    private Vector2[] marketCourt=null!;
    private readonly int[] community=new int[10];
    private sealed class Persil(int key,int floors,int use,Vector2[] v){
        public readonly int Key=key,Floors=floors,Use=use;
        public readonly Vector2[] V=v;
        public Vector2 Door=>(V[0]+V[1])*.5f;
        public readonly Vector2 Centre=v.Aggregate(Vector2.Zero,(s,p)=>s+p)/v.Length;
        public Vector2 Out=>(V[1]-V[0]).Normalized().Orthogonal();
        // Storeys the outside shows; interiors and the register keep Floors.
        public int Tingkat=floors,Selasar;
        public bool Teras;
        public Node3D? Shell,Inside,Entry;
        public bool Open,Detail;
        public readonly List<Daun> Daun=new();public float Buka,BukaKe; // the hinged front door, 0 shut to 1 open
        public float RoadWidth;
        public Vector2? Fixture;
        public int RW,RT,People,Families;
        public float Width=>V[0].DistanceTo(V[1]);
        public float EntryWidth=>Mathf.Clamp(Width-.16f,.82f,1.08f);
    }
    private static readonly string[] Toko=["","WARTEG","CUCI MOTOR","KOPI • ES","PANGKAS","TOKO BERAS","LAUNDRY","JAHIT","MIE AYAM","BENGKEL","PULSA","AIR ISI ULANG","KUE BASAH","WARUNG",
        "PASAR SORE","KANTOR KELURAHAN","MUSALA","SD NEGERI","POS RW","PUSKESMAS","BALAI WARGA","APOTEK","RUMAH BACA"];
    private static Vector2I BlockOf(Vector2 p)=>new(Mathf.FloorToInt(p.X/24),Mathf.FloorToInt(p.Y/24));
    private float Kali(float z){
        float s=Mathf.Clamp(z/5,0,169.9999f);
        return Mathf.Lerp(bend[(int)s],bend[(int)s+1],s-(int)s);
    }
    private float Grade(Vector2 p)=>-5.6f+Mathf.Clamp((p.X-Kali(p.Y)-9)*.023f,0,5.6f);
    private Vector3 GroundAt(Vector2 p,float y=0)=>new(p.X,Grade(p)+y,p.Y);
    private static Vector2[] ReadPairs(JsonElement array){
        var values=array.EnumerateArray().Select(v=>v.GetSingle()).ToArray();
        return Enumerable.Range(0,values.Length/2).Select(i=>new Vector2(values[2*i],values[2*i+1])).ToArray();
    }
    private void StartKelurahan(string[] args){
        kampung=kota=true;tembok=!args.Contains("--tanpa-tembok");
        GetTree().SetMeta("visit",false);
        PrepareKotaMaterials(args);CetakMulai();
        Daylight();Quality(args);Monsoon(args);
        KAV2Daylight(args);
        using var stream=typeof(PainterlyBenchmark).Assembly.GetManifestResourceStream("Kelurahan")!;
        using var data=JsonDocument.Parse(stream);
        var map=data.RootElement;
        bend=map.GetProperty("bank").EnumerateArray().Select(v=>v.GetSingle()).ToArray();
        eastLimit=map.GetProperty("east").GetSingle();
        if(tembok)TbDenah(); // CanWalk needs the line before anything is checked
        var register=map.GetProperty("register").EnumerateArray();
        foreach(var r in map.GetProperty("homes").EnumerateArray()){
            var h=new Persil(r[0].GetInt32(),r[1].GetInt32(),r[2].GetInt32(),ReadPairs(r[3]));
            register.MoveNext();
            var row=register.Current;
            h.RW=row[0].GetInt32();h.RT=row[1].GetInt32();
            h.Families=row[2].GetInt32();h.People=row[3].GetInt32();
            community[h.RW]+=h.People;
            parcels.Add(h);
            var key=BlockOf(h.Centre);
            if(!blocks.TryGetValue(key,out var bucket))blocks[key]=bucket=new();
            bucket.Add(h);
        }
        TkBaca();
        if(args.Contains("--audit-interiors")){
            SetProcess(false);SetPhysicsProcess(false);
            try{AuditPlans();GetTree().Quit();}
            catch(Exception e){GD.PushError(e.Message);GetTree().Quit(1);}
            return;
        }
        ReadWalkways(map);
        BuildStreets(map);
        BangunTembok(map);
        if(args.Contains("--cek-kav2-talang")){
            SetProcess(false);SetPhysicsProcess(false);
            try{KAV2CheckRoofDrains();GetTree().Quit();}
            catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
            return;
        }
        if(args.Contains("--cek-kav2-lebar-jalan") || args.Contains("--cek-kav2-atap-gang")){
            SetProcess(false);SetPhysicsProcess(false);
            try{if(args.Contains("--cek-kav2-atap-gang"))KAV2CanopyCensus();else KAV2CheckRoadWidths();GetTree().Quit();}
            catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
            return;
        }
        GD.Print($"KADENSITY ruang={KADensityBuilt} bidang={KADensityFurnishings.Count}");
        foreach(int id in new[]{14,15,16,17,18,19,20,21,22}){
            var h=parcels.Single(p=>p.Use==id);
            var path=paths.MinBy(p=>Geometry2D.GetClosestPointToSegment(h.Door,p.a,p.b).DistanceSquaredTo(h.Door));
            var arrival=Geometry2D.GetClosestPointToSegment(h.Door,path.a,path.b);
            // Approach the market from up the street, with the gate in view.
            if(id==14)arrival-=h.V[0].DirectionTo(h.V[1])*4.1f;
            destinations.Add(arrival);
        }
        destinations.Add(new(Kali(224)-12,224));destinations.Add(new(Kali(601)-12,601));
        marketCourt=ReadPairs(map.GetProperty("roads")[map.GetProperty("marketCourt").GetInt32()][2]);
        destinations.Add(marketCourt[0]+marketCourt[0].DirectionTo(marketCourt[1])*.91f);
        feet=destinations[0];
        walker=Figure.Create(Resident.All[EpDiminta(args)?1:0]);world.AddChild(walker);
        walker.Position=GroundAt(feet,.08f);
        for(int i=0;i<KotaWarga;i++){
            var (who,kit,busana)=KotaSosok(i);
            var actor=Figure.Create(who,kit,Condition.Well,busana);
            actor.CollisionLayer=actor.CollisionMask=0;
            actor.Visible=false;world.AddChild(actor);neighbours.Add(new(actor));
        }
        var hudLayer=new CanvasLayer();AddChild(hudLayer);
        guide=new Label{Position=new(16,14),MouseFilter=Control.MouseFilterEnum.Ignore};
        guide.AddThemeConstantOverride("outline_size",5);hudLayer.AddChild(guide);
        atlas=new TextureRect{Texture=GD.Load<Texture2D>("res://assets/kali-anyar.png"),Visible=false,
            ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,MouseFilter=Control.MouseFilterEnum.Ignore};
        hudLayer.AddChild(atlas);
        pin=new ColorRect{Size=new(10,10),Color=new Color("#ff351c")};atlas.AddChild(pin);
        kotaLegend=new Label{Text="KALI ANYAR  /  M tutup peta\n\n1   Pasar Sore\n2   Kantor Kelurahan\n3   Musala\n4   SD Negeri\n5   Pos RW\n6   Puskesmas\n7   Balai Warga\n8   Apotek\n9   Rumah Baca\n10 Jembatan Utara\n11 Jembatan Selatan\n12 Gang Pasar\n\nMerah    Posisi Anda\nHitam     Jalan aspal\nKrem      Gang\nJingga    Usaha & fasilitas\nOranye   Selasar & jembatan atas"};
        kotaLegend.AddThemeConstantOverride("outline_size",6);atlas.AddChild(kotaLegend);
        KALinksInstall();
        KotaLaluLintas();
        TkPenghuni();
        KumuhPartikel();
        cetakBahan!.SetShaderParameter("hidup",stillWeather?0f:1f);
        camera.Far=125; viewSize=15;
        BrgMulai();LlMulai();HidupMulai();
        StreamKota();
        SetupView(args);
        if(cameraHelp!=null)cameraHelp.Visible=false;
        Arrive(0);
        GD.Print($"KELURAHAN bangunan={parcels.Count} ruas={paths.Count} warga_aktif={neighbours.Count}");
        if(EpMulai(args))return;
        if(args.Contains("--cek-kav2-warga") || args.Contains("--gambar-kav2-warga")){V2LiveStart(args.Contains("--gambar-kav2-warga"));return;}
        if(args.Contains("--cek-kav2-rw07") || args.Contains("--gambar-kav2-rw07")){V2RW07Start(args.Contains("--gambar-kav2-rw07"));return;}
        if(args.Contains("--cek-kav2-aisles") || args.Contains("--gambar-kav2-aisles")){V2AisleStart(args.Contains("--gambar-kav2-aisles"));return;}
        if(args.Contains("--cek-kav2-sensus") || args.Contains("--cek-kav2-service")){v2DistrictWalk=V2SampleHomeWalks(args).GetEnumerator();return;}
        if(args.Contains("--cek-kav2-homes")){v2DistrictWalk=V2SampleHomeWalks().GetEnumerator();return;}
        if(args.Contains("--cek-kav2-district")){v2DistrictWalk=V2WalkDistrict().GetEnumerator();return;}
        if(args.Contains("--cek-kav2-pocket") || args.Contains("--gambar-kav2-pocket")){V2ProofStart(args.Contains("--gambar-kav2-pocket"),true);return;}
        if(args.Contains("--cek-kav2-route") || args.Contains("--gambar-kav2-route")){V2ProofStart(args.Contains("--gambar-kav2-route"));return;}
        if(args.Contains("--cek-ruang")){
            SetProcess(false);SetPhysicsProcess(false);
            try{CheckKotaInteriors();GetTree().Quit();}
            catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
            return;
        }
        if(args.Contains("--gambar-interior")){traceRoutes=true;roomProof=true;worldShot=0;guide.Visible=false;}
        if(args.Contains("--gambar-tepi-v2")||args.Contains("--cek-kamera-tepi-v2")){KAV2BankPhotoStart(args.Contains("--gambar-tepi-v2"));return;}
        if(args.Contains("--gambar-material")){materialProof=true;worldShot=0;}
        if(args.Contains("--gambar-relief-kav2") || args.Contains("--cek-relief-kav2")){
            budgetCheck=args.Contains("--cek-relief-kav2");budgetProof=true;materialProof=true;worldShot=0;
        }
        if(args.Contains("--gambar-kumuh")){potret=true;guide.Visible=false;worldShot=0;int at=Array.FindIndex(args,a=>a.StartsWith("--bidik="));potretPilih=at<0?null:args[at][8..].Split(',').Select(int.Parse).ToArray();}
        if(args.Contains("--gambar-tingkat")){tkPotret=true;guide.Visible=false;worldShot=0;int at=Array.FindIndex(args,a=>a.StartsWith("--bidik="));potretPilih=at<0?null:args[at][8..].Split(',').Select(int.Parse).ToArray();}
        if(args.Contains("--gambar-barang")){brgPotret=true;guide.Visible=false;worldShot=0;int at=Array.FindIndex(args,a=>a.StartsWith("--bidik="));potretPilih=at<0?null:args[at][8..].Split(',').Select(int.Parse).ToArray();}
        if(args.FirstOrDefault(a=>a.StartsWith("--cek-tahan")) is {} tahan){TahanCek(tahan.Contains('=')?float.Parse(tahan.Split('=')[1],System.Globalization.CultureInfo.InvariantCulture):6);return;}
        if(args.FirstOrDefault(a=>a.StartsWith("--cek-huni")) is {} huni){HuniCek(huni.Contains('=')?float.Parse(huni.Split('=')[1],System.Globalization.CultureInfo.InvariantCulture):4);return;}
        if(args.Contains("--cek-tembok")){TbPeriksa();return;}
        if(args.Contains("--gambar-tembok")){tbPotret=true;guide.Visible=false;worldShot=0;int at=Array.FindIndex(args,a=>a.StartsWith("--bidik="));potretPilih=at<0?null:args[at][8..].Split(',').Select(int.Parse).ToArray();}
        if(args.Contains("--cek-luar")){LuPeriksa();return;}
        if(args.Contains("--cek-raga")){RagaPeriksa();return;}
        if(args.Contains("--gambar-luar")){luPotret=true;guide.Visible=false;worldShot=0;int at=Array.FindIndex(args,a=>a.StartsWith("--bidik="));potretPilih=at<0?null:args[at][8..].Split(',').Select(int.Parse).ToArray();}
        if(args.Contains("--cek-barang")){BrgPeriksa(false);return;}
        if(args.Contains("--cek-lalin")){LlPeriksa();return;}
        if(args.Contains("--gambar-lalin")){LlPotret();return;}
        if(args.Contains("--cek-tingkat")){
            SetProcess(false);SetPhysicsProcess(false);
            try{TkPeriksa();GetTree().Quit();}
            catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
            return;
        }
        if(args.Contains("--gambar-kelurahan")){captureTown=true;guide.Visible=false;worldShot=0;}
        if(args.Contains("--cek-finish-kav2")){
            try{KAV2CheckLiveFinish();}
            catch(Exception e){GD.PushError(e.Message);GetTree().Quit(1);return;}
            if(!args.Contains("--cek-kelurahan")){GetTree().Quit(0);return;}
        }
        if(KAV2QueuePublicWalk(args))return;
        if(args.Contains("--cek-kelurahan")){
            KAV2CheckLiveLinen();
            if(junctions.Any(j=>j.Next.Length==0 || j.Next.Any(n=>junctions[n].Point==j.Point)))
                throw new InvalidOperationException("Jalur warga kosong");
            if(community.Sum()!=31317 || parcels.Sum(p=>p.Families)!=10408 ||
                parcels.Where(p=>p.People>0).Select(p=>(p.RW,p.RT)).Distinct().Count()!=106)
                throw new InvalidOperationException("Data penduduk tidak lengkap");
            int occupiedStations=0;
            foreach(int k in Enumerable.Range(0,destinations.Count)){
                Arrive(k);
                if(!CanWalk(feet) || !neighbours.Any(p=>p.Actor.Visible))throw new InvalidOperationException($"Akses tertutup di titik {k}");
                occupiedStations+=CheckKAV2CrowdStop();
            }
            // The last stop is the alley. Walk its centreline around the bend.
            for(int i=1;i<marketCourt.Length;i++){
                var a=marketCourt[i-1];var b=marketCourt[i];
                int steps=(int)Ceiling(a.DistanceTo(b)/.15f);
                for(int j=0;j<=steps;j++)
                    if(!CanWalk(a.Lerp(b,j/(float)steps)))throw new InvalidOperationException("Gang Pasar terhalang");
            }
            KALinksCheck();
            KotaCekTrafik();
            TkPeriksa();
            CheckKotaInteriors();
            CheckKAV2Crowd(occupiedStations);
            GD.Print($"KELURAHAN lokasi={destinations.Count} gang_pasar=terbuka");GetTree().Quit();
        }
    }
    private bool captureTown;
    private void KotaCapture(){
        if(v2LiveIndex>=0){V2LiveReviewTick();return;}
        if(v2DistrictWalk!=null){V2DistrictTick();return;}
        if(v2Route!=null){V2ProofTick();return;}
        if(roomProof){CaptureRooms();return;}
        if(materialProof){CaptureMaterials();return;}
        if(potret){KumuhPotret();return;}
        if(tkPotret){TkPotret();return;}
        if(brgPotret){BrgPotretLangkah();return;}
        if(tbPotret){TbPotretLangkah();return;}
        if(luPotret){LuPotretLangkah();return;}
        if(!captureTown)return;
        int[] samples=[0,11,2,4,9,10];
        (Vector2 eye,Vector2 target)[] pockets=[
            (new(-59.265f,478.383f),new(-58.766f,475.837f)),
            (new(-108.719f,532.808f),new(-112.425f,533.301f)),
            (new(-106.470f,504.343f),new(-109.714f,503.517f)),
            (new(-195.139f,216.144f),new(-197.664f,215.895f))];
        if(frames++==0){
            if(worldShot<samples.Length*2){
                SetFirstPerson(worldShot%2!=0);
                Arrive(samples[worldShot/2]);
            }else{
                var shot=pockets[worldShot-samples.Length*2];
                LeaveHouse();feet=shot.eye;lastBlock=new(-500,-500);
                StreamKota();SetFirstPerson(true);
                walker.Position=WalkingPoint();KotaCamera();
                camera.Fov=63;
                camera.LookAt(GroundAt(shot.target,.66f));
            }
            guide.Visible=false;
            if(cameraHelp!=null)cameraHelp.Visible=false;
        }
        if(frames<3)return;
        using var img=GetViewport().GetTexture().GetImage();
        img.SaveJpg(ReviewFile($"kelurahan-{worldShot:00}.jpg"),.94f);
        frames=0;
        if(++worldShot==samples.Length*2+pockets.Length){captureTown=false;GetTree().Quit();}
    }
    private void Arrive(int index){
        NaikLepas();pemainDorong=Vector2.Zero;pemainJatuh=0;LeaveHouse();HuniReset();
        stopIndex=index;feet=destinations[index];lastBlock=new(-500,-500);
        StreamKota();
        walker.Position=GroundAt(feet,.08f);
        if(index<9){
            var h=parcels.Single(h=>h.Use==14+index);
            var look=(h.V[1]-h.V[0]).Normalized()-.23f*h.Out;
            lookYaw=Atan2(-look.X,-look.Y);
        }else if(index==11){
            var look=marketCourt[0].DirectionTo(marketCourt[1]);
            lookYaw=Atan2(-look.X,-look.Y);
        }else lookYaw=PI*.5f;
        foreach(var p in neighbours)p.Actor.Visible=false;
        KotaTrafikReset();
        BrgAlirkan(true);FsAlirkan(true);HidupReset();
        StreetCrowd(0);TkKerumunan(0);HidupLangkah(0);
        lookPitch=index==0?-.025f:-.09f;KotaCamera();
    }
    private bool kotaTiba=true;private readonly List<(Persil H,bool Detail,float Urut)> kotaAntre=new();
    private void StreamKota(){
        if(visitPlan is {} active && !Indoors && active.Home.Door.DistanceTo(feet)>4)LeaveHouse();
        if(tembok)TpAlirkan(lastBlock.X==-500);
        var key=BlockOf(feet);if(lastBlock.X==-500)kotaTiba=true;
        if(key!=lastBlock){
            foreach(var h in around)if(h.Centre.DistanceTo(feet)>94)DropHouse(h);
            around.Clear();
            for(int i=-5;i<=5;i++)for(int j=-5;j<=5;j++)
                if(blocks.TryGetValue(key+new Vector2I(i,j),out var group))around.AddRange(group);
            LocalStreets(key);lastBlock=key;
            KAV2StreamSocial();
        }
        // On arrival everything is raised at once. While walking only what is
        // needed near the player is; the rest waits its turn, nearest first,
        // so that no single step carries a whole street.
        bool tiba=kotaTiba;kotaTiba=false;kotaAntre.Clear();
        foreach(var h in around){
            float distance=feet.DistanceTo(h.Centre);
            if(distance>94){DropHouse(h);continue;}
            bool detail=distance<(h.Detail?35:30);
            if(detail && h.RoadWidth==0){
                var probe=h.Door+h.Out*.35f;
                h.RoadWidth=KAV2RoadWidthAt(probe);
            }
            if(h.Shell!=null && h.Detail==detail)continue;
            if(tiba || h.Shell==null && distance<46 || detail && distance<20)Bangun(h,detail);
            else kotaAntre.Add((h,detail,h.Shell==null?distance-40:distance));
        }
        if(kotaAntre.Count>0){
            kotaAntre.Sort((a,b)=>a.Urut.CompareTo(b.Urut));long mulai=System.Diagnostics.Stopwatch.GetTimestamp();
            foreach(var (h,detail,_) in kotaAntre){Bangun(h,detail);if(System.Diagnostics.Stopwatch.GetElapsedTime(mulai).TotalMilliseconds>2.5)break;}
        }
        void Bangun(Persil h,bool detail){DropHouse(h);h.Detail=detail;RaiseHouse(h);}
        TkAlirkan();
    }
    private static void DropHouse(Persil h){
        h.Shell?.QueueFree();h.Entry=h.Shell=null;h.Daun.RemoveAll(d=>d.Luar);
    }
    private bool CanWalk(Vector2 pos){
        float u=pos.X-Kali(pos.Y);
        if(tembok?!TbBoleh(pos):pos.Y<.4f||pos.Y>849.6f||u< -74.7f||pos.X>eastLimit-.3f)return false;
        if(u<.22f&&u> -25.22f&&KAJarakJembatan(pos.Y)>1.34f)return false;
        if(level==0 && !KADensityClear(pos))return false;
        if(level==0 && !KaAlleyEdgeAllows(pos))return false;
        if(level==0 && !TkTanahBebas(pos))return false;
        foreach(var h in around){
            if(pos.DistanceSquaredTo(h.Centre)>625)continue;
            if(level>0 && visitPlan?.Home!=h)continue;
            if(level==0 && KAV2HitsFront(h,pos))return false;
            if(h.Fixture is {} fixture){
                var local=pos-fixture;
                if(Abs(local.Dot(h.Out))<.55f && Abs(local.Dot(h.Out.Orthogonal()))<1.04f)return false;
            }
            for(int i=0;i<h.V.Length;i++){
                var a=h.V[i];var b=h.V[(i+1)%h.V.Length];
                if(i==0 && h.Open && level==0 && Abs((pos-h.Door).Dot((b-a).Normalized()))<h.EntryWidth*.5f-Body)continue;
                if(Geometry2D.GetClosestPointToSegment(pos,a,b).DistanceSquaredTo(pos)<Body*Body)return false;
            }
        }
        return InsideClear(pos,out _,out _);
    }
    private float ragaLaju;
    private void KotaStep(float dt){
        if(v2DistrictWalk!=null)return;
        if(potret || tkPotret || v2Route!=null || materialProof || roomProof || (captureTown && worldShot>=12))return;
        if(atlas.Visible)return;
        float f=(Input.IsKeyPressed(Key.W)||Input.IsKeyPressed(Key.Up)?1:0)-(Input.IsKeyPressed(Key.S)||Input.IsKeyPressed(Key.Down)?1:0);
        float r=(Input.IsKeyPressed(Key.D)||Input.IsKeyPressed(Key.Right)?1:0)-(Input.IsKeyPressed(Key.A)||Input.IsKeyPressed(Key.Left)?1:0);
        Vector3 dir=firstPerson?FirstPersonDirection(f,r):new Vector3(camera.Basis.X.X,0,camera.Basis.X.Z)*r-new Vector3(camera.Basis.Z.X,0,camera.Basis.Z.Z).Normalized()*f;
        bool run=Input.IsKeyPressed(Key.Shift)&&epBawa=="";
        if(EpTahan||PemainTerganggu||naikDi!=null)dir=Vector3.Zero;
        if(cekArah is {} uji)dir=new(uji.X,0,uji.Y);
        // No faster than anybody else in the lane, and up to speed within a stride.
        float mau=dir==Vector3.Zero?0:run?LariArka:JalanArka;ragaLaju=mau==0?0:Mathf.MoveToward(ragaLaju,mau,dt*6);
        var awal=feet;var arahJalan=new Vector2(dir.X,dir.Z).Normalized();var step=arahJalan*Min(dt,.033f)*ragaLaju;
        bool melangkah=step!=Vector2.Zero;step=RagaHalang(BrgHalang(step,dt),Min(dt,.033f));
        if(step!=Vector2.Zero){
            if(!StrideKota(step) && !StrideKota(new(step.X,0)))StrideKota(new(0,step.Y));
            StreamKota();
        }
        LlPemainLangkah(dt);if(naikDi==null)walker.Position=WalkingPoint();
        idleTime+=dt;
        if(naikDi==null&&!BrgPoseDuduk(dt,melangkah))RagaPose(dt,arahJalan,run,awal);else ragaV=Vector2.Zero;
        if(kick>0)((Figure)walker).Menendang(1-kick/.45f,idleTime);
        long jam0=System.Diagnostics.Stopwatch.GetTimestamp();
        if(!cekSepi){StreetCrowd(dt);TkKerumunan(dt);KotaTrafik(dt);HidupLangkah(dt);}NaikLangkah(dt);
        long jam1=System.Diagnostics.Stopwatch.GetTimestamp();BrgLangkah(dt);LuLangkah(dt);
        if(cekMs!=null)cekMs.Add((System.Diagnostics.Stopwatch.GetElapsedTime(jam0,jam1).TotalMilliseconds,System.Diagnostics.Stopwatch.GetElapsedTime(jam1).TotalMilliseconds));
        RbSelesaikan(false);HuniLangkah(dt);PintuLangkah(dt);EpLangkah(dt);
        RagaLeher(dt);KotaCamera();EpSorot(dt);
    }
    private void KotaCamera(){
        KumuhKabut();TbKamera();
        if(firstPerson)FirstPersonFrame();
        else{
            camera.Size=Indoors?Min(9,viewSize):viewSize;camera.Position=walker.Position+new Vector3(18,35,21);
            camera.LookAt(walker.Position);
        }
        var target=feet+new Vector2(18,21);
        if(!Indoors)ragaDalam=null;
        foreach(var h in around){
            if(h.Shell==null||h.Centre.DistanceSquaredTo(feet)>1024)continue;
            bool show=firstPerson;
            if(!show){
                var closest=Geometry2D.GetClosestPointToSegment(h.Centre,feet,target);
                show=closest.DistanceTo(h.Centre)>10 || closest.DistanceTo(feet)>h.Tingkat*2.6f+7;
                if(!show){
                    var ray=feet.DirectionTo(target)*(h.Tingkat*2.6f+.65f);
                    show=!Geometry2D.IsPointInPolygon(feet,h.V);
                    for(int i=0;show&&i<h.V.Length;i++)show=Geometry2D.SegmentIntersectsSegment(feet,feet+ray,h.V[i],h.V[(i+1)%h.V.Length]).VariantType==Variant.Type.Nil;
                }
            }
            if(Indoors && visitPlan!.Home==h)show=firstPerson && RagaMuka(h);
            if(!firstPerson && Indoors && h.Centre.DistanceTo(visitPlan!.Home.Centre)<16)show=false;
            h.Shell.Visible=show;
        }
        HuniTampil();ShowStorey();
        var near=Indoors?visitPlan!.Home:around.MinBy(p=>p.Door.DistanceSquaredTo(feet))!;
        string zone=near.RW==0?"SEBERANG KALI":$"RT {near.RT:00} / RW {near.RW:00}";
        string title=marketCourt.Any(p=>p.DistanceTo(feet)<3)?"GANG PASAR":
            near.Door.DistanceTo(feet)<5 && near.Use>0?Toko[near.Use]:
            feet.X<Kali(feet.Y)+12?"BANTARAN":feet.X>eastLimit-40?"JALAN RAYA":"GANG KAMPUNG";
        if(Indoors)title=(near.Use>0?Toko[near.Use]:"RUMAH")+$"   /   LT {level+1}"+
            PgKabar();
        if(!Indoors&&TbNama() is {} kaki)title=kaki;
        if(DiAtas)title=naik>=0?"TANGGA KAMPUNG":$"SELASAR ATAS   /   LT {lantai+1}";
        var (front,room)=NearestLeaf();
        string info=room!=null?$"   •   E  {(room.Open?"Tutup":"Buka")} {(room.Tutup=="tirai"?"tirai":"pintu")} {room.Nama.ToLowerInvariant()}":
            front==null?"":front.Open||front.BukaKe>0?"   •   E  Tutup pintu depan":"   •   E  Buka pintu depan";
        string luar=LuPetunjuk();string angkot=NaikPetunjuk();info=angkot!=""&&(naikDi!=null||info=="")?angkot:info+(luar!=""?luar:BrgPetunjuk());
        guide.Text=$"KALI ANYAR    /    {zone}    /    {title}{info}\nWASD  Jalan    Shift  Lari    E  Pintu    M  Peta    Tab  Lokasi berikut    T  Tembok    F  Ambil/taruh    Klik/G  Lempar/dorong    R  Duduk{(Rilis?"":"    F3  Klinik")}";
    }
    private void KotaInput(InputEvent e){
        if(EpInput(e))return;
        if(!atlas.Visible && ViewInput(e)){if(cameraHelp!=null)cameraHelp.Visible=false;return;}
        if(!atlas.Visible && BrgInput(e))return;
        if(e is InputEventMouseButton {Pressed:true} m){
        }
        if(e is not InputEventKey{Pressed:true,Echo:false} k)return;
        if(k.Keycode==Key.M){
            atlas.Visible=!atlas.Visible;
            var size=GetViewport().GetVisibleRect().Size;
            float scale=Min((size.X-264)/860f,(size.Y-64)/900f);
            atlas.Size=new Vector2(860,900)*scale;atlas.Position=(size-atlas.Size-new Vector2(212,0))*.5f;
            TbPeta(scale);
            pin.Position=(feet+new Vector2(480,25))*scale-new Vector2(5,5);
            kotaLegend.Position=new(atlas.Size.X+16,10);
            guide.Visible=!atlas.Visible;
        }
        if(atlas.Visible)return;
        if(k.Keycode==Key.Tab)Arrive((stopIndex+1)%destinations.Count);
        if(k.Keycode==Key.F8)FpsTampil();
        if(k.Keycode==Key.T&&tembok)TbKunjung(tbTuju=(tbTuju+1)%TbTempat().Length);
        if(k.Keycode==Key.F3&&Rilis){if(ep?.Akhir is {Length:>0})GetTree().Quit();return;}
        if(k.Keycode==Key.F3){GetTree().SetMeta("visit",false);GetTree().ReloadCurrentScene();}
        if(k.Keycode==Key.E){var (pintuDepan,pintuDalam)=NearestLeaf();if(naikDi!=null||pintuDepan==null&&pintuDalam==null){if(NaikTombol())return;}UseLeaf();}
    }
}
