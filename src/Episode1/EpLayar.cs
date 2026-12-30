using ArkaAndCitra.Population;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ArkaAndCitra.Episode1;

// Everything Episode 1 draws over the world: errand, suspicion, conversation,
// the things a player reads closely, and the hidden radio.
public sealed partial class EpLayar : CanvasLayer
{
    public event Action<int>? Dipilih;
    public event Action? Diteruskan;
    public event Action? RadioKetemu;
    public event Action? Disela;

    private static readonly Color Tinta = new("#122124f2"), Garis = new("#c58d61"), Terang = new("#fff3db"), Redup = new("#a8c9c1"), Merah = new("#e2553d"), Kertas = new("#e9dfc4");
    private readonly SystemFont serif = new() { FontNames = ["Georgia", "Liberation Serif", "DejaVu Serif"] };
    private readonly Control akar = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly ColorRect gelap = new() { Color = new("#0a1013"), Visible = false };
    private readonly CenterContainer tengah = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly PanelContainer kotak = new() { Visible = false };
    private readonly TextureRect wajah = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new(132, 132), SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
    private readonly PanelContainer lencana = new() { CustomMinimumSize = new(132, 132), SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
    private readonly Label inisial = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly ShaderMaterial lukis = new();
    private readonly Label nama = new(), ucapan = new(), lanjut = new(), tujuan = new(), petugas = new(), ajakan = new(), kabar = new(), celetuk = new();
    private readonly GridContainer pilihan = new() { Columns = 2 };
    private readonly Button sela = new() { Visible = false, FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
    private readonly ColorRect pitaAtas = new() { Color = Colors.Black, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }, pitaBawah = new() { Color = Colors.Black, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly ProgressBar jam = new() { ShowPercentage = false, CustomMinimumSize = new(0, 8), MaxValue = 1 };
    private readonly HBoxContainer buku = new();
    private readonly PanelContainer kepala = new();
    private Dictionary<string, int> orang = [];
    private float ketik; private double kabarHabis, celetukHabis;
    private string gambarKini = "";
    // radio
    private float jarum = 88.2f, dapat; private const float Siaran = 96.4f; private bool radio;
    private Control? skala; private Label? angka; private AudioStreamPlayer? suara; private double fase; private readonly Random acak = new(7);

    private Label Tulis(Control induk, Label l, string isi, int ukuran, Color warna, bool s = false, bool lipat = false)
    {
        l.Text = isi; l.MouseFilter = Control.MouseFilterEnum.Ignore;
        l.AddThemeFontSizeOverride("font_size", ukuran); l.AddThemeColorOverride("font_color", warna);
        if (s) l.AddThemeFontOverride("font", serif);
        if (lipat) l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        induk.AddChild(l); return l;
    }
    private static StyleBoxFlat Papan(Color warna, int x, int y, Color? tepi = null, int tebal = 0)
    {
        var s = new StyleBoxFlat { BgColor = warna, ContentMarginLeft = x, ContentMarginRight = x, ContentMarginTop = y, ContentMarginBottom = y, BorderColor = tepi ?? warna };
        s.SetBorderWidthAll(tebal); s.SetCornerRadiusAll(3); return s;
    }

    public void Siapkan(Naskah n)
    {
        Layer = 20; orang = n.Orang;
        AddChild(akar); akar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        akar.AddChild(pitaAtas); pitaAtas.SetAnchorsPreset(Control.LayoutPreset.TopWide); pitaAtas.OffsetBottom = 58;
        akar.AddChild(pitaBawah); pitaBawah.SetAnchorsPreset(Control.LayoutPreset.BottomWide); pitaBawah.OffsetTop = -58;
        akar.AddChild(gelap); gelap.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        akar.AddChild(tengah); tengah.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); tengah.OffsetBottom = -250; tengah.OffsetTop = 10;

        akar.AddChild(kepala); kepala.Position = new(18, 16); kepala.MouseFilter = Control.MouseFilterEnum.Ignore;
        kepala.AddThemeStyleboxOverride("panel", Papan(new("#122124d8"), 16, 11, Garis, 0));
        var kiri = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; kepala.AddChild(kiri);
        Tulis(kiri, tujuan, "", 18, Terang, true);
        Tulis(kiri, petugas, "", 14, Redup);
        kiri.AddChild(buku); buku.AddThemeConstantOverride("separation", 6);

        Tulis(akar, ajakan, "", 20, Terang, true); ajakan.AddThemeConstantOverride("outline_size", 7); ajakan.AddThemeColorOverride("font_outline_color", new("#101a1c"));
        ajakan.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom); ajakan.GrowHorizontal = Control.GrowDirection.Both; ajakan.OffsetTop = -92; ajakan.HorizontalAlignment = HorizontalAlignment.Center;
        Tulis(akar, celetuk, "", 21, Terang, true); celetuk.AddThemeConstantOverride("outline_size", 7); celetuk.AddThemeColorOverride("font_outline_color", new("#101a1c"));
        celetuk.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom); celetuk.GrowHorizontal = Control.GrowDirection.Both; celetuk.OffsetTop = -134; celetuk.HorizontalAlignment = HorizontalAlignment.Center;
        Tulis(akar, kabar, "", 17, new("#ffd98a")); kabar.AddThemeConstantOverride("outline_size", 6); kabar.AddThemeColorOverride("font_outline_color", new("#101a1c"));
        kabar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight); kabar.GrowHorizontal = Control.GrowDirection.Begin; kabar.OffsetRight = -22; kabar.OffsetTop = 20; kabar.HorizontalAlignment = HorizontalAlignment.Right; kabar.AddThemeStyleboxOverride("normal", Papan(new("#122124d8"), 12, 7)); kabar.Visible = false;

        akar.AddChild(kotak); kotak.SetAnchorsPreset(Control.LayoutPreset.BottomWide); kotak.GrowVertical = Control.GrowDirection.Begin;
        kotak.OffsetLeft = 60; kotak.OffsetRight = -60; kotak.OffsetBottom = -22; kotak.OffsetTop = -226;
        kotak.AddThemeStyleboxOverride("panel", Papan(Tinta, 22, 18, Garis, 2));
        var lajur = new HBoxContainer(); kotak.AddChild(lajur); lajur.AddThemeConstantOverride("separation", 20);
        lukis.Shader = GD.Load<Shader>("res://assets/population/portrait.gdshader"); wajah.Material = lukis; lajur.AddChild(wajah);
        lencana.AddThemeStyleboxOverride("panel", Papan(new("#41534c"), 4, 4)); lajur.AddChild(lencana); Tulis(lencana, inisial, "", 60, Kertas, true);
        var isi = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; lajur.AddChild(isi); isi.AddThemeConstantOverride("separation", 7);
        Tulis(isi, nama, "", 16, new("#e8b57b")); Tulis(isi, ucapan, "", 22, Terang, true, true);
        jam.AddThemeStyleboxOverride("fill", Papan(Merah, 0, 0)); jam.AddThemeStyleboxOverride("background", Papan(new("#31403f"), 0, 0)); isi.AddChild(jam);
        isi.AddChild(pilihan); pilihan.AddThemeConstantOverride("h_separation", 10); pilihan.AddThemeConstantOverride("v_separation", 8);
        isi.AddChild(sela); sela.Pressed += () => Disela?.Invoke(); sela.AddThemeFontSizeOverride("font_size", 17); sela.AddThemeColorOverride("font_color", new("#ffd98a")); sela.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        sela.AddThemeStyleboxOverride("normal", Papan(new("#4a2a22"), 14, 6, Merah, 2)); sela.AddThemeStyleboxOverride("hover", Papan(new("#6b3428"), 14, 6, Merah, 2));
        Tulis(isi, lanjut, "Spasi / klik   lanjut", 13, Redup); lanjut.HorizontalAlignment = HorizontalAlignment.Right;
        kotak.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Diteruskan?.Invoke(); };
        gelap.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Diteruskan?.Invoke(); };
        akar.Resized += Tata; Tata();
    }
    private void Tata() { float lebar = Mathf.Min(1060, akar.Size.X - 60), sisi = (akar.Size.X - lebar) / 2; kotak.OffsetLeft = sisi; kotak.OffsetRight = -sisi; }

    // ---- while walking ------------------------------------------------------
    public void Status(string teks, float jarak, float jarakPetugas, IEnumerable<string> catatan)
    {
        kepala.Visible = teks != "";
        tujuan.Text = jarak > 0 ? $"{teks}   •   {jarak:F0} m" : teks;
        petugas.Visible = jarakPetugas < 60;
        petugas.Text = jarakPetugas < 16 ? "Cepu ada di dekat sini." : $"Cepu   {jarakPetugas:F0} m";
        petugas.AddThemeColorOverride("font_color", jarakPetugas < 16 ? Merah : Redup);
        var ada = catatan.ToArray(); if (buku.GetChildCount() == ada.Length) return;
        foreach (var c in buku.GetChildren()) c.QueueFree();
        foreach (var c in ada) { var p = new PanelContainer(); p.AddThemeStyleboxOverride("panel", Papan(Kertas, 9, 3)); buku.AddChild(p); Tulis(p, new Label(), c.ToUpperInvariant(), 12, new("#33291c")); }
    }
    public void Ajak(string teks) => ajakan.Text = teks;
    public void Kabarkan(string teks) { kabar.Text = teks; kabar.Visible = true; kabarHabis = 5; }
    public void Celetuk(string siapa, string teks) { celetuk.Text = $"{siapa}:  {teks}"; celetukHabis = 4.5; }

    // ---- conversation -------------------------------------------------------
    public bool Mengetik => ucapan.VisibleRatio < 1;
    public void Tuntaskan() => ucapan.VisibleRatio = 1;
    public void Ucap(Baris b)
    {
        kotak.Visible = b.Rasa != "akhir"; ajakan.Text = celetuk.Text = "";
        foreach (var c in pilihan.GetChildren()) { pilihan.RemoveChild(c); c.QueueFree(); }
        lanjut.Visible = !radio; jam.Visible = false; sela.Visible = false; pitaAtas.Visible = pitaBawah.Visible = b.Rasa != "akhir";
        if (pitaAtas.Visible) { kepala.Visible = false; }
        nama.Text = b.Siapa.ToUpperInvariant(); nama.Visible = b.Siapa != "";
        ucapan.Text = b.Teks; ucapan.VisibleRatio = 0; ketik = 0;
        ucapan.AddThemeColorOverride("font_color", b.Siapa == "" ? new("#cfd8cc") : Terang);
        bool ada = orang.TryGetValue(b.Siapa, out int id);
        wajah.Visible = ada; lencana.Visible = !ada && b.Siapa != "";
        if (ada)
        {
            wajah.Texture = GD.Load<Texture2D>(Resident.All[id].Sheet);
            lukis.SetShaderParameter("tile", new Vector2(id % 4, (int)Rasa(b.Rasa)));
        }
        else inisial.Text = b.Siapa == "" ? "" : string.Concat(b.Siapa.Split(' ').Select(k => k[0]));
    }
    public static Mood Rasa(string r) => r switch { "senang" => Mood.Happy, "lelah" => Mood.Exhausted, "cemas" => Mood.Anxious, "marah" => Mood.Angry, "duka" => Mood.Grieving, "takut" => Mood.Frightened, _ => Mood.Neutral };
    public void Tawarkan(Pilihan[] daftar, bool berwaktu)
    {
        lanjut.Visible = false; jam.Visible = berwaktu; jam.Value = 1;
        for (int i = 0; i < daftar.Length; i++)
        {
            int k = i; // the cost of a choice is never shown
            bool diam = daftar[i].Teks.StartsWith('(');
            var b = new Button { Text = $"{i + 1}    {daftar[i].Teks}", Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new(0, 44), FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            b.AddThemeStyleboxOverride("normal", Papan(new("#213331"), 12, 6)); b.AddThemeStyleboxOverride("hover", Papan(new("#4a5f57"), 12, 6)); b.AddThemeStyleboxOverride("pressed", Papan(new("#774832"), 12, 6));
            b.AddThemeFontSizeOverride("font_size", 18); b.AddThemeColorOverride("font_color", new Color(diam ? "#a8c9c1" : "#ede1c9"));
            // Cards slide in one after another.
            b.Modulate = Colors.Transparent; var t = b.CreateTween(); t.TweenInterval(.07 * i); t.TweenProperty(b, "modulate", Colors.White, .18);
            b.Pressed += () => Dipilih?.Invoke(k); pilihan.AddChild(b);
        }
    }
    public void SisaWaktu(float bagian) => jam.Value = bagian;
    public void Tutup() { kotak.Visible = false; pitaAtas.Visible = pitaBawah.Visible = false; Gambar(null, null); }
    public void Sela(string teks) { sela.Text = $"Q    Potong:  “{teks}”"; sela.Visible = true; }

    // ---- things worth reading closely ---------------------------------------
    public void Gambar(string? apa, EpCerita? c, string rekap = "")
    {
        apa ??= ""; if (apa == gambarKini && apa != "akhir") return; gambarKini = apa;
        foreach (var x in tengah.GetChildren()) { tengah.RemoveChild(x); x.QueueFree(); }
        radio = false; skala = null; if (apa == "akhir") kabar.Visible = false; suara?.QueueFree(); suara = null;
        gelap.Visible = apa is "malam" or "radio" or "akhir" or "judul"; gelap.Color = new(new Color("#0a1013"), apa == "judul" ? .72f : .95f);
        if (apa is "" or "malam") return;
        if (apa == "radio") { Radio(); return; }
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; tengah.AddChild(p);
        var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddChild(v); v.AddThemeConstantOverride("separation", 8);
        var arang = new Color("#2c2419");
        Label T(string s, int u, Color w, bool tengahkan = true) { var l = Tulis(v, new Label(), s, u, w, true); if (tengahkan) l.HorizontalAlignment = HorizontalAlignment.Center; return l; }
        switch (apa)
        {
            case "judul":
                p.AddThemeStyleboxOverride("panel", Papan(Colors.Transparent, 0, 0));
                T("EPISODE 1", 18, new("#e8b57b")); T("Beasiswa Teladan", 56, Terang); T("Kamu adalah Arka, 16 tahun, kakak Citra.", 20, Redup); break;
            case "surat":
                p.RotationDegrees = -1.5f; p.AddThemeStyleboxOverride("panel", Papan(Kertas, 40, 26));
                T("Istriku tercinta,\n\nSaya sehat dan makan teratur. Pekerjaan di sini mulia dan\nteman-teman ramah. Kalau jam dindingnya mati lagi, panggil\ntukang saja. Jangan khawatir dan jangan banyak bertanya.\n\nSalam untuk anak-anak.\nSuamimu", 21, arang, false); break;
            case "karung":
                p.AddThemeStyleboxOverride("panel", Papan(new("#d9cfae"), 60, 26, new("#b8a878"), 5));
                T("BERAS SANTUNAN TELADAN", 26, new("#2f5a46")); T("25 KG", 18, new("#6b5f3e"));
                var cap = T("LUNAS", 64, new("#b3261e")); cap.AddThemeConstantOverride("outline_size", 2); cap.AddThemeColorOverride("font_outline_color", new("#b3261e")); break;
            case "tas":
                p.AddThemeStyleboxOverride("panel", Papan(new("#2c5f94"), 70, 34, new("#1b3f66"), 8));
                T("R I Z A L", 58, new("#b18be0")); T("-  -  -  -  -  -  -  -  -  -  -", 20, new("#b18be0")); break;
            case "papan":
                p.AddThemeStyleboxOverride("panel", Papan(new("#24493c"), 26, 18, new("#d0a63a"), 9));
                T("★  PAPAN TELADAN  ★", 26, new("#f4d98c"));
                var g = new GridContainer { Columns = 7, MouseFilter = Control.MouseFilterEnum.Ignore }; v.AddChild(g); g.AddThemeConstantOverride("h_separation", 26); g.AddThemeConstantOverride("v_separation", 7);
                foreach (var s in "FOTO,NAMA,TINGGI,BERAT,GOL. DARAH,GIGI,NILAI RAPOR,1,Rizal (9),131 cm,27 kg,O,lengkap,,2,Wati (8),124 cm,24 kg,A,lengkap,,3,Anton (10),138 cm,31 kg,O,1 tanggal,,4,Citra (7),115 cm,…,…,…,".Split(','))
                {
                    if (s is "1" or "2" or "3" or "4") { g.AddChild(new Potret { Benih = s[0] - '0', CustomMinimumSize = new(64, 48), MouseFilter = Control.MouseFilterEnum.Ignore }); continue; }
                    Tulis(g, new Label { VerticalAlignment = VerticalAlignment.Center }, s, s == s.ToUpperInvariant() && s.Length > 3 ? 13 : 18, s.StartsWith("Citra") ? new("#ffd98a") : new("#e9e6d2"), true);
                } break;
            case "akhir":
                p.AddThemeStyleboxOverride("panel", Papan(Colors.Transparent, 0, 0)); tengah.OffsetBottom = 0;
                var b = c!.Adegan.Baris[0].Split('|'); T("AKHIR", 16, new("#e8b57b")); T(b[0], 54, Terang); T(b[2], 24, new("#ffd98a")); T(rekap, 18, Redup); T("Enter   main lagi          F3   keluar", 16, Redup); break;
        }
    }
    // A departure photo: children waving, everybody's mouth uncovered.
    private sealed partial class Potret : Control
    {
        public int Benih;
        public override void _Draw()
        {
            DrawRect(new(Vector2.Zero, Size), new("#e9dfc4")); DrawRect(new(3, 3, Size.X - 6, Size.Y - 6), Benih == 4 ? new("#3b4a45") : new("#8fb0b5")); if (Benih == 4) return;
            for (int i = 0; i < 2; i++)
            {
                bool anak = i == 0; float x = Size.X * (anak ? .34f : .7f), y = Size.Y * (anak ? .56f : .38f), r = anak ? 7 : 7.5f;
                DrawRect(new(x - r, y + r * .8f, 2 * r, Size.Y - 3 - y - r * .8f), anak ? new("#b0392f") : new("#4b5a3c"));
                DrawCircle(new(x, y), r, new("#a37151")); DrawArc(new(x, y - 1), r, Mathf.Pi, Mathf.Tau, 10, new("#1b1a1c"), 4);
                DrawArc(new(x, y + 1), r * .5f, .3f, Mathf.Pi - .3f, 8, new("#fff3db"), 1.6f);
            }
        }
    }

    // ---- the hidden radio ---------------------------------------------------
    private void Radio()
    {
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; tengah.AddChild(p); p.AddThemeStyleboxOverride("panel", Papan(new("#5a3d28"), 30, 22, new("#8a6847"), 4));
        var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddChild(v); v.AddThemeConstantOverride("separation", 10);
        skala = new Control { CustomMinimumSize = new(620, 130), MouseFilter = Control.MouseFilterEnum.Ignore }; v.AddChild(skala); skala.Draw += GambarRadio;
        angka = Tulis(v, new Label { HorizontalAlignment = HorizontalAlignment.Center }, "", 20, new("#f4d98c"), true);
        suara = new AudioStreamPlayer { Stream = new AudioStreamGenerator { MixRate = 22050, BufferLength = .15f }, VolumeDb = -14 }; AddChild(suara); suara.Play();
    }
    public void MulaiRadio() { radio = true; dapat = 0; jarum = 88.2f; lanjut.Visible = false; }
    public float Jernih => Mathf.Clamp(1 - Mathf.Abs(jarum - Siaran) / 1.6f, 0, 1);
    public float JarumRadio { get => jarum; set => jarum = Mathf.Clamp(value, 87, 108); }
    private void GambarRadio()
    {
        var s = skala!.Size; float t = Time.GetTicksMsec() * .001f, j = radio ? Jernih : 1;
        skala.DrawRect(new(Vector2.Zero, s), new("#1b1410"));
        for (int f = 87; f <= 108; f++) { float x = (f - 87) / 21f * (s.X - 20) + 10; skala.DrawLine(new(x, s.Y - 8), new(x, s.Y - (f % 5 == 0 ? 30 : 18)), new("#d0a63a"), 2); }
        var titik = new Vector2[160];
        for (int i = 0; i < titik.Length; i++)
        {
            float u = i / 159f; float gelombang = Mathf.Sin(u * 34 + t * 5) * Mathf.Sin(u * 7 + t * 1.3f) * 24 * j, bising = ((float)acak.NextDouble() - .5f) * 56 * (1 - j);
            titik[i] = new(10 + u * (s.X - 20), 48 + gelombang + bising);
        }
        skala.DrawPolyline(titik, new Color("#7a8f86").Lerp(new("#ffd98a"), j), 2);
        float n = (jarum - 87) / 21f * (s.X - 20) + 10; skala.DrawLine(new(n, 6), new(n, s.Y - 4), Merah, 3);
    }
    private void Bunyikan()
    {
        if (suara?.GetStreamPlayback() is not AudioStreamGeneratorPlayback b) return;
        float j = radio ? Jernih : 1; int n = b.GetFramesAvailable(); float[] nada = [262, 330, 392, 440, 392, 330];
        for (int i = 0; i < n; i++)
        {
            fase += 1 / 22050.0; float f = nada[(int)(fase * 1.6) % nada.Length], u = (float)(fase * 1.6 % 1);
            float x = ((float)acak.NextDouble() - .5f) * .5f * (1 - .93f * j) + .28f * j * Mathf.Sin((float)(fase * f % 1) * Mathf.Tau) * Mathf.Exp(-2.2f * u);
            b.PushFrame(new(x, x));
        }
    }

    public override void _Process(double delta)
    {
        if (kotak.Visible && ucapan.VisibleRatio < 1) { ketik += (float)delta * 48; ucapan.VisibleRatio = Mathf.Min(1, ketik / Mathf.Max(1, ucapan.Text.Length)); }
        if (kabarHabis > 0 && (kabarHabis -= delta) <= 0) kabar.Visible = false;
        if (celetukHabis > 0 && (celetukHabis -= delta) <= 0) celetuk.Text = "";
        if (skala == null) return;
        Bunyikan(); skala.QueueRedraw(); if (!radio) { angka!.Text = ""; return; }
        float arah = (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right) ? 1 : 0) - (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left) ? 1 : 0);
        JarumRadio += arah * (float)delta * 2.6f; Dengar((float)delta);
        angka!.Text = $"{jarum:F1}      A  ◄   ►  D" + (dapat > 0 ? "      tahan…" : "");
    }
    public void Dengar(float dt)
    {
        if (!radio) return;
        dapat = Jernih > .72f ? dapat + dt : 0; if (dapat < 1.6f) return;
        radio = false; RadioKetemu?.Invoke();
    }
}
