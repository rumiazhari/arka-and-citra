using ArkaAndCitra.Episode1;
using ArkaAndCitra.Population;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

// Seats the Episode 1 prototype in Kali Anyar. The world calls in through
// EpMulai, EpInput, EpLangkah and EpTahan and is otherwise unaware of it.
public partial class PainterlyBenchmark
{
    private EpCerita? ep; private EpLayar epLayar = null!;
    private bool EpTahan => ep != null && (ep.Kini != "" || ep.Akhir != "");
    private readonly Dictionary<string, (Vector2 Berdiri, Vector2 Datang, float Arah)> epTempat = [];
    private readonly Dictionary<string, Figure> epOrang = [];
    private readonly List<(Vector3 P, float Yaw)> epJejak = [];
    private readonly List<(Node3D Milik, Label3D Papan)> epNama = [];
    private Node3D epMesin = null!, epPeta = null!; private MultiMeshInstance3D epTitik = null!; private Label3D epPanah = null!;
    private Queue<Baris> epAntre = new(); private Action? epSesudah;
    private bool epDariAtas, epMenawar, epIkut; private float epWaktu, epJam, epCariRute, epCeletuk, epDetik;
    private int epKeCeletuk; private List<Vector2> epRute = []; private string epDekat = "";
    private Vector2 epPt; private List<Vector2> epPtRute = []; private int epPtKe; private float epPtDiam = 6, epPtFase; private string epPtTuju = "", epHadap = "sd";
    private const float EpDengar = 16;

    // One home, the school, a row of three acquaintances: all inside one walk.
    private const int EpKunciRumah = 616371, EpKunciBagus = 506393, EpKunciMarta = 863743;

    private bool EpDiminta(string[] args) => GetTree().GetMeta("episode", args.Any(a => a == "--episode1" || a.EndsWith("-episode1"))).AsBool();
    private bool EpMulai(string[] args)
    {
        if (!EpDiminta(args)) return false;
        GetTree().SetMeta("episode", false);
        ep = new EpCerita(Naskah.Baca());
        EpDenah();
        guide.Visible = false; if (cameraHelp != null) cameraHelp.Visible = false;
        epLayar = new EpLayar { Name = "Episode1" }; AddChild(epLayar); epLayar.Siapkan(ep.Naskah);
        epLayar.Dipilih += EpPilih; epLayar.Diteruskan += EpTerus; epLayar.Disela += EpPotong; epLayar.RadioKetemu += () => { ep.Lanjut(); EpBuka(); };
        epTitik = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new CylinderMesh { TopRadius = .15f, BottomRadius = .15f, Height = .02f, RadialSegments = 10 }, InstanceCount = 22 },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new("#ffd23f") } };
        world.AddChild(epTitik);
        epPanah = EpLabel("▼", 130, "#ffd23f"); world.AddChild(epPanah);
        EpPemeran(); EpPeta(); EpBarangBuat();
        viewSize = 11; EpPindah("sd"); ep.Mulai();
        if (args.Contains("--cek-episode1")) { EpPeriksa(); return true; }
        if (args.Contains("--gambar-episode1")) { EpPotret(); return true; }
        EpBuka();
        return true;
    }

    // ---- places and cast ----------------------------------------------------
    private void EpDenah()
    {
        void Pasang(string nama, Persil h)
        {
            var jalan = EpRuas(h.Door).Di;
            var diri = h.Door.DistanceTo(jalan) > .75f ? h.Door.MoveToward(jalan, .55f) : h.Door + h.Out * .3f;
            epTempat[nama] = (diri, jalan, Atan2(jalan.X - diri.X, jalan.Y - diri.Y));
        }
        Pasang("sd", parcels.Single(h => h.Use == 17)); Pasang("kusnadi", parcels.Single(h => h.Use == 22));
        // Bayu's cardboard map stands on the way to the tyre shop, off the marked errands.
        Pasang("rumah", parcels.Single(h => h.Key == EpKunciRumah)); Pasang("bagus", parcels.Single(h => h.Key == EpKunciBagus)); Pasang("marta", parcels.Single(h => h.Key == EpKunciMarta));
        var lewat = EpCari(epTempat["rumah"].Datang, epTempat["bagus"].Datang); float sisa = EpPanjang(lewat) * .4f; int k = 1;
        while (k < lewat.Count - 1 && sisa > lewat[k - 1].DistanceTo(lewat[k])) sisa -= lewat[k - 1].DistanceTo(lewat[k++]);
        var titik = lewat[k - 1].MoveToward(lewat[k], sisa); Pasang("peta", parcels.Where(h => h.Use == 0).MinBy(h => h.Door.DistanceSquaredTo(titik))!);
        // Two neighbours who need a hand, and what each of them left down the lane.
        Vector2 Susuri(List<Vector2> r, float jauh) { int i = 1; while (i < r.Count - 1 && jauh > r[i - 1].DistanceTo(r[i])) jauh -= r[i - 1].DistanceTo(r[i++]); return r[i - 1].MoveToward(r[i], jauh); }
        var dipakai = new HashSet<int> { EpKunciRumah, EpKunciBagus, EpKunciMarta };
        Persil Dekat(Vector2 p) { var h = parcels.Where(h => h.Use == 0 && !dipakai.Contains(h.Key) && epTempat.Values.All(t => t.Berdiri.DistanceTo(h.Door) > 7)).MinBy(h => h.Door.DistanceSquaredTo(p))!; dipakai.Add(h.Key); return h; }
        foreach (var (siapa, barang, ke) in new[] { ("sari", "galon", "marta"), ("udin", "kursi", "kusnadi") })
        {
            var r = EpCari(epTempat["rumah"].Datang, epTempat[ke].Datang); Pasang(siapa, Dekat(Susuri(r, EpPanjang(r) * .55f)));
            var balik = EpCari(epTempat[siapa].Datang, epTempat["rumah"].Datang); Pasang(barang, Dekat(Susuri(balik, Math.Min(20, EpPanjang(balik) * .7f))));
        }
    }
    private static Label3D EpLabel(string isi, int ukuran, string warna) => new() { Text = isi, FontSize = ukuran, PixelSize = .004f, OutlineSize = 22, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, Modulate = new(warna), VisibilityRangeEnd = 70 };
    private Vector3 EpLantai(Vector2 p) { var q = GroundAt(p, .075f); q.Y = KaShoulderFloor(p, KaRaiseFeetToDeck(p, q.Y)); return q; }
    private void EpPemeran()
    {
        void Buat(string nama, Resident siapa, Busana busana = Busana.Biasa, string warna = "#fff3db")
        {
            var f = Figure.Create(siapa, Kit.Everyday, Condition.Well, busana); f.CollisionLayer = f.CollisionMask = 0; f.Visible = false; world.AddChild(f);
            var l = EpLabel(nama, 46, warna); l.Position = Vector3.Up * (siapa.Height + .28f); f.AddChild(l); epNama.Add((f, l)); epOrang[nama] = f;
        }
        foreach (var n in new[] { "Kulsum", "Citra", "Bagus", "Yuni", "Bayu", "Marta", "Kusnadi" }) Buat(n, Resident.All[ep!.Naskah.Orang[n]]);
        var aku = EpLabel("Arka", 46, "#ffd23f"); aku.Position = Vector3.Up * 2; walker.AddChild(aku); epNama.Add((walker, aku));
        Buat("Sari", Warga.Buat(71031, 58, true)); Buat("Udin", Warga.Buat(71044, 44, false));
        Buat("Bu Endang", Warga.Buat(71002, 46, true)); Buat("Cepu", Warga.Buat(71020, 38, false), Busana.Jaket, "#ff6a50");
        // Nobody from outside is ever seen: the examiner is a school computer that talks.
        epMesin = new Node3D { Name = "Penguji", Visible = false }; world.AddChild(epMesin);
        Box(new(0, .36f, 0), new(.9f, .72f, .5f), "#8a6a45", epMesin); Box(new(0, .94f, -.03f), new(.46f, .42f, .40f), "#d5cfba", epMesin); Box(new(0, .735f, .2f), new(.40f, .03f, .15f), "#c4bda6", epMesin);
        epMesin.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(.36f, .28f, .01f) }, Position = new(0, .97f, .176f), MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new("#6fd0c0") } });
        var pl = EpLabel("Penguji", 46, "#ff9b86"); pl.Position = Vector3.Up * 1.4f; epMesin.AddChild(pl); epNama.Add((epMesin, pl));
    }
    private void EpPeta()
    {
        epPeta = new Node3D { Name = "PetaBayu" }; world.AddChild(epPeta);
        Box(new(0, .92f, 0), new(.74f, .54f, .02f), "#b08a55", epPeta); Box(new(-.3f, .33f, -.02f), new(.04f, .66f, .04f), "#6b5236", epPeta); Box(new(.3f, .33f, -.02f), new(.04f, .66f, .04f), "#6b5236", epPeta);
        foreach (var (x, y, w, h) in new[] { (0f, .92f, .62f, .02f), (0f, 1.05f, .5f, .015f), (0f, .78f, .56f, .015f), (-.16f, .92f, .015f, .4f), (.12f, .92f, .015f, .4f), (.31f, .92f, .03f, .46f), (-.31f, .92f, .03f, .46f), (0f, 1.14f, .64f, .03f), (0f, .7f, .64f, .03f) }) Box(new(x, y, .014f), new(w, h, .006f), "#2b3f78", epPeta);
        var t = epTempat["peta"]; epPeta.Position = EpLantai(t.Berdiri); epPeta.Rotation = new(0, t.Arah, 0);
    }
    private void EpTaruh(string siapa, string tempat, float samping = 0, float maju = 0)
    {
        var t = epTempat[tempat]; var f = epOrang[siapa]; var muka = new Vector2(Sin(t.Arah), Cos(t.Arah));
        f.Position = EpLantai(t.Berdiri + muka * maju + new Vector2(muka.Y, -muka.X) * samping); f.Rotation = new(0, t.Arah, 0); f.Visible = true;
    }
    // Who stands where follows from the errand; nobody is placed by hand elsewhere.
    private void EpAtur()
    {
        foreach (var f in epOrang.Values) f.Visible = false;
        epIkut = ep!.Tugas is "antar" or "berangkat"; string b = ep.Korban;
        if (b != "marta") EpTaruh("Marta", "marta"); if (b != "bagus") EpTaruh("Bagus", "bagus"); if (b != "kusnadi") EpTaruh("Kusnadi", "kusnadi");
        bool pagi = ep.Tugas == "berangkat";
        EpTaruh("Bu Endang", "sd"); EpTaruh("Yuni", "sd", 1.05f, .1f); EpTaruh("Bayu", "sd", 1.7f, .3f);
        epMesin.Visible = pagi; if (pagi) { EpTaruh("Citra", "sd", -1.1f, .4f); epMesin.Position = epOrang["Citra"].Position; epMesin.Rotation = epOrang["Citra"].Rotation; epOrang["Citra"].Visible = false; }
        if (ep.Tugas is "antar" or "cari" or "simpul" or "berangkat") EpTaruh("Kulsum", "rumah");
        epOrang["Citra"].Visible = epIkut || ep.Tugas == ""; if (ep.Tugas == "") EpTaruh("Citra", "sd", -.75f, .55f);
        epOrang["Cepu"].Visible = ep.Tugas is "cari" or "simpul";
        if (ep.Tugas == "cari" && epPtRute.Count == 0) { epPt = epTempat["marta"].Datang; epPtTuju = "marta"; epPtDiam = 10; }
        if (ep.Tugas is "cari" or "simpul") { EpTaruh("Sari", "sari"); EpTaruh("Udin", "udin"); }
        EpBarangAtur(); epPeta.Visible = !ep.Tanda.Contains("peta-simpan"); epJejak.Clear();
    }
    private void EpPindah(string tempat)
    {
        var t = epTempat[tempat]; epHadap = tempat; LuPergi(t.Datang, t.Berdiri); EpAtur(); EpKamera();
    }
    private void EpGerbang()
    {
        var p = new Vector2(eastLimit - 6, TbPintuZ + 1.2f); LuPergi(p, new(eastLimit + TbSela, TbPintuZ)); EpKamera();
        void Di(string n, float x, float z, float yaw) { var f = epOrang[n]; f.Position = EpLantai(new(x, z)); f.Rotation = new(0, yaw, 0); f.Visible = true; }
        Di("Citra", eastLimit - 2.4f, TbPintuZ + .3f, -PI / 2); Di("Kulsum", eastLimit - 3.6f, TbPintuZ + 1.9f, PI * .75f); Di("Yuni", eastLimit - 5.2f, TbPintuZ - 1.4f, PI / 2); Di("Bayu", eastLimit - 4.6f, TbPintuZ - 2.1f, PI / 2); Di("Bu Endang", eastLimit - 5.4f, TbPintuZ + 2.8f, PI / 2);
    }

    // ---- conversation -------------------------------------------------------
    private void EpBuka()
    {
        var a = ep!.Adegan;
        if (a.AksiAwal == "gerbang") EpGerbang();
        if (ep.Kini == "pagi") EpTaruh("Citra", "sd", -1.75f, .45f);
        // Conversations are held at eye level: from above, the lanes' roofs hide the faces.
        if (!firstPerson) { SetFirstPerson(true); epDariAtas = true; EpTatap(); }
        if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Visible;
        epLayar.Gambar(a.Gambar, ep, EpRekap()); epMenawar = false; epBaris = -1;
        if (a.Catat != null) EpCatat(a.Catat);
        if (a.Aksi == "tamat") { ep.Lanjut(); EpSimpan(); epLayar.Ucap(new("", "akhir", "")); return; }
        epBaris = 0;
        EpUcap(ep.BarisKini(), a.Mini == "radio" ? epLayar.MulaiRadio : EpTawar);
    }
    // Every choice is kept for the episodes that follow.
    private void EpSimpan()
    {
        if (OS.GetCmdlineUserArgs().Any(x => x.EndsWith("-episode1") && x != "--episode1")) return;
        using var f = FileAccess.Open("user://episode1-pilihan.json", FileAccess.ModeFlags.Write); f?.StoreString(ep!.Simpanan(epDetik));
    }
    private string EpRekap()
    {
        return "\n" + string.Join("\n", ep!.Naskah.Ingatan.Where(p => ep.Tanda.Contains(p.Key) && !(p.Key == "lepas" && ep.Tanda.Contains("berubah"))).Select(p => p.Value).Take(5)) + "\n";
    }
    private void EpUcap(IEnumerable<Baris> baris, Action sesudah) { epAntre = new(baris); epSesudah = sesudah; EpBerikut(); }
    private void EpBerikut()
    {
        if (epAntre.TryDequeue(out var b))
        {
            epLayar.Ucap(b); EpSorotKe(b.Siapa);
            epPotongKini = epBaris >= 0 ? ep!.SelaKini(epBaris) : null; if (epBaris >= 0) epBaris++;
            if (epPotongKini != null) epLayar.Sela(epPotongKini.Teks);
            if (epOrang.TryGetValue(b.Siapa, out var f)) f.Rasa(EpLayar.Rasa(b.Rasa), 5);
            // Choices, and the radio, appear under the last line rather than after it.
            if (epAntre.Count == 0 && epSesudah == (Action)EpTawar && ep!.PilihanKini().Length > 0 || epAntre.Count == 0 && ep!.Kini != "" && ep.Adegan.Mini == "radio" && epSesudah == (Action)epLayar.MulaiRadio) { var s = epSesudah; epSesudah = null; s!(); }
            return;
        }
        epPotongKini = null;
        var lalu = epSesudah; epSesudah = null; lalu?.Invoke();
    }
    private void EpTawar()
    {
        epBaris = -1;
        var p = ep!.PilihanKini();
        if (p.Length == 0) { bool jalan = ep.Adegan.Aksi != null && ep.Adegan.Ke == null && ep.Adegan.Cabang.Length == 0; ep.Lanjut(); if (jalan) EpJalan(); else EpBuka(); return; }
        epMenawar = true; epWaktu = epJam = ep.Adegan.Waktu; epLayar.Tawarkan(p, epJam > 0);
    }
    private void EpPotong()
    {
        if (epPotongKini is not { } s || ep!.Kini == "") return;
        epPotongKini = null; epSesudah = null; epAntre.Clear(); epBaris = -1; EpJawab(s);
    }
    private bool EpDidengar => epOrang["Cepu"].Visible && ep!.Tugas is "cari" or "simpul" && epPt.DistanceTo(feet) < EpDengar;
    private void EpPilih(int i)
    {
        var p = ep!.PilihanKini(); if (!epMenawar || i < 0 || i >= p.Length) return;
        epMenawar = false; EpJawab(p[i]);
    }
    private void EpJawab(Pilihan dipilih)
    {
        int lama = ep!.Curiga; string di = ep.Kini; var ada = ep.Catatan.ToHashSet(); epPotongKini = null; epBaris = -1; var q = ep.Pilih(dipilih, EpDidengar);
        // Something was noticed; what it leads to is for the player to find out.
        if (ep.Curiga > lama) epLayar.Kabarkan(dipilih.Bahaya && ep.Curiga - lama > dipilih.Curiga ? "Cepu mendengar itu." : di.StartsWith("uji") ? "Penguji mencatat itu." : di.StartsWith("sd") ? "Bu Endang akan mengingat itu." : di.StartsWith("papan") ? "Pak Kusnadi akan mengingat itu." : di.StartsWith("bagus") ? "Bagus akan mengingat itu." : di.StartsWith("marta") ? "Marta akan mengingat itu." : "Itu akan diingat.");
        foreach (var c in ep.Catatan) if (!ada.Contains(c)) EpCatat(c);
        if (q.Balas.Length == 0) EpBuka(); else EpUcap(q.Balas.Select(EpCerita.Urai), EpBuka);
    }
    private void EpCatat(string c) => epLayar.Kabarkan("Diingat:  " + ep!.Naskah.Catatan[c]);
    private void EpTerus()
    {
        if (ep!.Akhir != "" || ep.Kini == "") return;
        if (epLayar.Mengetik) { epLayar.Tuntaskan(); return; }
        if (!epMenawar && epSesudah != null) EpBerikut();
    }
    private void EpJalan()
    {
        epLayar.Tutup(); epCariRute = 0; EpSorotSelesai();
        if (epDariAtas) { epDariAtas = false; SetFirstPerson(false); }
        if (ep!.Tugas == "berangkat") EpPindah("rumah"); else EpAtur();
        if (firstPerson && DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Captured;
        epCeletuk = 7; if (ep.Tugas == "cari" && ep.Selesai.Count == 0) epLayar.Kabarkan("Ikuti titik kuning.  M  peta   •   Shift  lari   •   V  kamera");
    }
    private bool EpInput(InputEvent e)
    {
        if (ep == null) return false;
        if (atlas.Visible) return false;
        var k = e as InputEventKey; bool tekan = k is { Pressed: true, Echo: false };
        if (ep.Akhir != "")
        {
            if (tekan && k!.Keycode is Key.Enter or Key.KpEnter) { GetTree().SetMeta("episode", true); GetTree().SetMeta("visit", true); GetTree().ReloadCurrentScene(); }
            return !(tekan && k!.Keycode == Key.F3);
        }
        if (ep.Kini != "")
        {
            if (tekan && k!.Keycode == Key.F3) return false;
            if (tekan && k!.Keycode == Key.Q) { EpPotong(); return true; }
            if (tekan && k!.Keycode is >= Key.Key1 and <= Key.Key9) { epLayar.Tuntaskan(); EpPilih((int)(k.Keycode - Key.Key1)); }
            else if (tekan && k!.Keycode is Key.Space or Key.Enter or Key.E || e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) EpTerus();
            return true;
        }
        if (tekan && k!.Keycode == Key.E)
        {
            if (epDekat != "") { var s = epDekat; epDekat = ""; bool bawa = epBawa == s; ep.Datangi(s, bawa); if (bawa && ep.Kini == s + "-beres") EpSerahkan(s); EpHadap(s); EpBuka(); return true; }
            if (EpAngkat() || EpSapa()) return true;
        }
        // Teleports would skip the errands.
        return tekan && k!.Keycode is Key.Tab or Key.T;
    }
    private void EpTatap()
    {
        if (ep!.Adegan.AksiAwal == "gerbang") return;
        // In a one-metre lane, step along it until there is a face to look at.
        var o = epTempat[epHadap].Berdiri;
        if (feet.DistanceTo(o) < 1.55f)
        {
            float arah = (feet - o).Angle();
            foreach (float putar in Enumerable.Range(0, 25).Select(i => (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * PI / 12))
            {
                var u = Vector2.FromAngle(arah + putar); if (!Enumerable.Range(0, 8).All(i => CanWalk(o + u * (.6f + i * .17f)))) continue;
                feet = o + u * 1.75f; StreamKota(); walker.Position = WalkingPoint(); break;
            }
        }
        foreach (var f in epOrang.Values)
        {
            var q = feet - new Vector2(f.Position.X, f.Position.Z); if (f.Visible && q.Length() < 4 && f != epOrang["Cepu"]) f.Rotation = new(0, Atan2(q.X, q.Y), 0);
        }
        var d = feet.DirectionTo(o); lookYaw = Atan2(-d.X, -d.Y); lookPitch = -.06f; KotaCamera();
    }
    private void EpHadap(string s)
    {
        LeaveHouse(); var d = feet.DirectionTo(epTempat[s].Berdiri); walker.Rotation = new(0, Atan2(d.X, d.Y), 0); epHadap = s; EpTatap();
    }

    // ---- walking ------------------------------------------------------------
    private (int A, int B, Vector2 Di) EpRuas(Vector2 p)
    {
        (int, int, Vector2) hasil = default; float dekat = float.MaxValue;
        for (int i = 0; i < junctions.Count; i++)
        {
            if (junctions[i].Point.DistanceSquaredTo(p) > 14400) continue;
            foreach (int k in junctions[i].Next)
            {
                if (k <= i) continue; var q = Geometry2D.GetClosestPointToSegment(p, junctions[i].Point, junctions[k].Point); float d = q.DistanceSquaredTo(p);
                if (d < dekat) { dekat = d; hasil = (i, k, q); }
            }
        }
        return hasil;
    }
    // Along the residents' own footpath graph, joining it at the nearest lane.
    private List<Vector2> EpCari(Vector2 dari, Vector2 ke)
    {
        var a = EpRuas(dari); var z = EpRuas(ke); if (a.A == z.A && a.B == z.B) return [dari, a.Di, z.Di, ke];
        var jauh = new Dictionary<int, float>(); var asal = new Dictionary<int, int>(); var q = new PriorityQueue<int, float>(); var beres = new HashSet<int>();
        foreach (int s in new[] { a.A, a.B }) { jauh[s] = a.Di.DistanceTo(junctions[s].Point); q.Enqueue(s, jauh[s] + junctions[s].Point.DistanceTo(z.Di)); }
        while (q.TryDequeue(out int v, out _))
        {
            if (!beres.Add(v)) continue; if (beres.Contains(z.A) && beres.Contains(z.B)) break;
            foreach (int n in junctions[v].Next) { float d = jauh[v] + junctions[v].Point.DistanceTo(junctions[n].Point); if (d < jauh.GetValueOrDefault(n, float.MaxValue)) { jauh[n] = d; asal[n] = v; q.Enqueue(n, d + junctions[n].Point.DistanceTo(z.Di)); } }
        }
        int k = new[] { z.A, z.B }.MinBy(n => jauh.GetValueOrDefault(n, 1e9f) + junctions[n].Point.DistanceTo(z.Di));
        var r = new List<Vector2> { ke, z.Di }; while (true) { r.Add(junctions[k].Point); if (!asal.TryGetValue(k, out k)) break; }
        r.Add(a.Di); r.Add(dari); r.Reverse(); return r;
    }
    private static float EpPanjang(List<Vector2> r) { float d = 0; for (int i = 1; i < r.Count; i++) d += r[i - 1].DistanceTo(r[i]); return d; }
    private void EpKamera() => camera.VOffset = 0;
    private void EpLangkah(float dt)
    {
        if (ep == null) return;
        guide.Visible = false; if (ep.Akhir == "") epDetik += dt;
        // The conversation panel covers the lower third, so lift the faces above it.
        camera.VOffset = firstPerson && EpTahan ? -.28f : 0;
        foreach (var (f, l) in epNama) l.Visible = !(firstPerson && (EpTahan || f == walker)) && new Vector2(f.Position.X - feet.X, f.Position.Z - feet.Y).Length() < 9;
        foreach (var f in epOrang.Values) if (f.Visible && f != epOrang["Cepu"] && !(epIkut && f == epOrang["Citra"])) f.Pose(Activity.Stand, idleTime + f.Person.Id % 7);
        if (EpTahan)
        {
            epTitik.Visible = epPanah.Visible = false; EpPatroli(dt, true);
            if (epMenawar && epJam > 0 && !epLayar.Mengetik) { epWaktu -= dt; epLayar.SisaWaktu(epWaktu / epJam); if (epWaktu <= 0) { epLayar.Kabarkan("Citra tidak menunggu."); EpPilih(Math.Min(ep.Adegan.Habis, ep.PilihanKini().Length - 1)); } }
            EpStatus(-1); return;
        }
        EpPatroli(dt, false); EpIkuti(dt);
        // The nearest open errand gets the dots; every open errand can be entered.
        var tujuan = ep.Tujuan().ToArray(); epDekat = tujuan.Where(t => epTempat[t.Tempat].Berdiri.DistanceTo(feet) < 2.7f && !Indoors).Select(t => t.Tempat).FirstOrDefault("");
        if ((epCariRute -= dt) <= 0 && tujuan.Length > 0)
        {
            epCariRute = .5f; if (ep.Tugas == "simpul") tujuan = tujuan.Where(t => t.Tempat == "rumah").ToArray(); tujuan = tujuan.Where(t => t.Tempat != "peta" && !EpCerita.Tolong(t.Tempat)).ToArray();
            if (epBawa != "") tujuan = [(epBawa, epBawa)];
            epRute = tujuan.Select(t => EpCari(feet, epTempat[t.Tempat].Datang)).MinBy(EpPanjang)!; EpGambarRute();
        }
        epTitik.Visible = true; epPanah.Visible = epDekat == ""; if (epRute.Count > 0) epPanah.Position = EpLantai(epRute[^1]) + Vector3.Up * (2.5f + .15f * Sin(idleTime * 4));
        epLayar.Ajak(epDekat != "" ? "E   " + (epDekat == "rumah" ? "Ngomong sama Ma" : epDekat == "sd" ? "Masuk tes" : epDekat == "peta" ? "Liat gambar di kardus" : epBawa == epDekat ? "Serahin" : "Ngomong sama " + (epDekat == "sari" ? "Bu Sari" : epDekat == "udin" ? "Mang Udin" : char.ToUpper(epDekat[0]) + epDekat[1..]))
            : EpBisaAngkat() is { } angkat ? "E   Angkat " + (angkat == "sari" ? "galon" : "kursi") : EpTetangga() != null ? "E   Sapa" : "");
        EpSiul(dt);
        if (ep.Tugas == "antar" && epKeCeletuk < ep.Naskah.Celetuk.Length && (epCeletuk -= dt) <= 0) { var b = EpCerita.Urai(ep.Naskah.Celetuk[epKeCeletuk++]); epLayar.Celetuk(b.Siapa, b.Teks); epCeletuk = 5; }
        EpStatus(EpPanjang(epRute));
    }
    private void EpStatus(float jarak) => epLayar.Status(ep!.Kini != "" || ep.Tugas == "" ? "" : ep.Naskah.Tugas[ep.Tugas].Teks + (ep.Tugas is "cari" ? $"  ({ep.Petunjuk}/2)" : ""), jarak, epOrang["Cepu"].Visible && ep.Tugas is "cari" or "simpul" ? epPt.DistanceTo(feet) : 999, ep.Catatan);
    private void EpGambarRute()
    {
        var m = epTitik.Multimesh; int n = 0; float sisa = 1.2f;
        for (int i = 1; i < epRute.Count && n < m.InstanceCount; i++)
        {
            float l = epRute[i - 1].DistanceTo(epRute[i]);
            for (; sisa < l && n < m.InstanceCount; sisa += 1.4f) m.SetInstanceTransform(n++, new(Basis.Identity, EpLantai(epRute[i - 1].MoveToward(epRute[i], sisa)) + Vector3.Up * .05f));
            sisa -= l;
        }
        m.VisibleInstanceCount = n;
    }
    // Citra walks in her brother's footsteps, so she can go wherever Arka can.
    private void EpIkuti(float dt)
    {
        if (!epIkut) return; var c = epOrang["Citra"]; var p = walker.Position;
        if (epJejak.Count == 0 || epJejak[^1].P.DistanceTo(p) > .12f) epJejak.Add((p, walker.Rotation.Y));
        float ekor = 0; int i = epJejak.Count - 1; while (i > 0 && ekor < 1.1f) { ekor += epJejak[i].P.DistanceTo(epJejak[i - 1].P); i--; }
        if (i > 0) epJejak.RemoveRange(0, i);
        if (epJejak.Count < 2 && c.Position.DistanceTo(p) > 4) c.Position = p;
        bool gerak = ekor >= 1.1f && c.Position.DistanceTo(epJejak[0].P) > .01f; if (ekor >= 1.1f) { c.Position = c.Position.MoveToward(epJejak[0].P, dt * 6); c.Rotation = new(0, epJejak[0].Yaw, 0); }
        c.Pose(gerak ? Activity.Walk : Activity.Stand, gerak ? walkPhase * 1.35f : idleTime);
    }
    // The informer, paid in rice coupons, drifts between the same doors the player needs.
    private void EpPatroli(float dt, bool bicara)
    {
        var f = epOrang["Cepu"]; if (!f.Visible || ep!.Tugas is not ("cari" or "simpul")) return;
        if (epPtDiam > 0 || epPtRute.Count == 0)
        {
            epPtDiam -= dt; f.Pose(Activity.Stand, idleTime);
            if (epPtDiam <= 0) { string[] keliling = ["marta", "bagus", "rumah", "kusnadi"]; epPtTuju = keliling[(Array.IndexOf(keliling, epPtTuju) + 1) % 4]; epPtRute = EpCari(epPt, epTempat[epPtTuju].Datang); epPtKe = 1; }
        }
        else
        {
            var ke = epPtRute[Math.Min(epPtKe, epPtRute.Count - 1)]; var d = epPt.DirectionTo(ke); epPt = epPt.MoveToward(ke, dt * 1.7f); epPtFase += dt;
            if (d != Vector2.Zero) f.Rotation = new(0, Atan2(d.X, d.Y), 0); f.Pose(Activity.Walk, epPtFase);
            if (epPt.DistanceTo(ke) < .01f && ++epPtKe >= epPtRute.Count) { epPtRute.Clear(); epPtDiam = 9; }
        }
        f.Position = EpLantai(epPt);
    }
}
