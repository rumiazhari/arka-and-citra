using ArkaAndCitra.Episode1;
using ArkaAndCitra.Population;
using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

// The staging of Episode 1: Arka's eyes go to whoever speaks, neighbours answer
// at their doors, and the two favours are things really carried down the lane.
public partial class PainterlyBenchmark
{
    private Pilihan? epPotongKini; private int epBaris = -1;
    private Figure? epSorot; private float epSorotLama; private CameraAttributesPractical? epKabur;

    private void EpSorotKe(string siapa)
    {
        // A narrator or the radio does not move the camera.
        var f = siapa == "Arka" ? (Figure)walker : epOrang.GetValueOrDefault(siapa);
        if (siapa == "Penguji") f = epOrang["Bu Endang"];
        if (f == null || f != walker && !f.Visible || f == epSorot) return;
        epSorot = f; epSorotLama = 0;
    }
    private void EpSorot(float dt)
    {
        if (ep == null || !EpTahan || epSorot == null || ep.Akhir != "" || ep.Adegan.AksiAwal == "gerbang") return;
        // The scene stays in Arka's eyes: they turn to the speaker, and the
        // attention narrows a little. While he talks himself they stay put.
        epSorotLama += dt; float ikut = 1 - Exp(-dt * 5);
        if (epSorot != walker)
        {
            var d = epSorot.Leher() + Vector3.Up * .07f - camera.Position; float jarak = d.Length(); if (jarak > 6 || jarak < .3f) return;
            lookYaw = Mathf.LerpAngle(lookYaw, Atan2(-d.X, -d.Z), ikut); lookPitch = Mathf.Lerp(lookPitch, Atan2(d.Y, new Vector2(d.X, d.Z).Length()), ikut);
            epKabur ??= new CameraAttributesPractical { DofBlurFarEnabled = true, DofBlurAmount = .07f, DofBlurFarTransition = 2.5f };
            epKabur.DofBlurFarDistance = jarak + 1.1f; camera.Attributes = epKabur;
        }
        camera.Fov = Mathf.Lerp(camera.Fov, 75 - 20 * Min(1, epSorotLama), ikut); FirstPersonFrame();
    }
    private void EpSorotSelesai()
    {
        epSorot = null; camera.Attributes = null; camera.Fov = 75;
    }

    // ---- neighbours at their doors -----------------------------------------
    private int epSapaKe;
    private Penghuni? EpTetangga() => HuniTetangga(2.6f);
    private bool EpSapa()
    {
        if (EpTetangga() is not { Tubuh: { } f } siapa) return false;
        var kunci = ep!.Korban != "" ? "korban" : ep.Tugas == "simpul" ? "cari" : ep.Tugas;
        if (!ep.Naskah.Sapa.TryGetValue(kunci, out var daftar)) return false;
        var b = EpCerita.Urai(daftar[(siapa.Benih + epSapaKe++) % daftar.Length]); epLayar.Celetuk(b.Siapa, b.Teks);
        siapa.Toleh = 4; f.Rasa(EpLayar.Rasa(b.Rasa), 4);
        return true;
    }

    // ---- favours -------------------------------------------------------------
    private string epBawa = ""; private float epSiul;
    private readonly Dictionary<string, Node3D> epBarang = [];
    private static string EpBarang(string siapa) => siapa == "sari" ? "galon" : "kursi";
    private void EpBarangBuat()
    {
        var galon = new Node3D { Name = "Galon" }; world.AddChild(galon);
        Cylinder(new(0, .21f, 0), .14f, .42f, "#3f7fc4", galon); Cylinder(new(0, .46f, 0), .05f, .09f, "#e8e4d4", galon);
        var kursi = new Node3D { Name = "Kursi" }; world.AddChild(kursi);
        for (int i = 0; i < 3; i++)
        {
            float y = .40f + i * .09f; Box(new(0, y, 0), new(.40f, .04f, .40f), "#b3312a", kursi); Box(new(0, y + .2f, -.18f), new(.38f, .34f, .03f), "#b3312a", kursi);
            foreach (float x in new[] { -.17f, .17f }) foreach (float z in new[] { -.17f, .17f }) Box(new(x, y - .2f, z), new(.035f, .40f, .035f), "#8f251f", kursi);
        }
        epBarang["sari"] = galon; epBarang["udin"] = kursi;
    }
    private void EpBarangAtur()
    {
        if (ep!.Tugas is not ("cari" or "simpul")) epBawa = "";
        foreach (var (siapa, n) in epBarang)
        {
            if (epBawa == siapa) continue;
            var t = epTempat[ep.Tanda.Contains("bantu-" + siapa) ? siapa : EpBarang(siapa)]; var muka = new Vector2(Sin(t.Arah), Cos(t.Arah));
            if (n.GetParent() != world) n.Reparent(world, false);
            var p = t.Berdiri + new Vector2(muka.Y, -muka.X) * (ep.Tanda.Contains("bantu-" + siapa) ? .75f : 0);
            n.Position = EpLantai(p); n.Rotation = new(0, t.Arah, 0); n.Visible = ep.Janji(siapa) || ep.Tanda.Contains("bantu-" + siapa);
        }
    }
    private string? EpBisaAngkat() => epBawa != "" ? null : epBarang.Keys.FirstOrDefault(s => ep!.Janji(s) && epBarang[s].Visible && epTempat[EpBarang(s)].Berdiri.DistanceTo(feet) < 2.7f);
    private bool EpAngkat()
    {
        if (EpBisaAngkat() is not { } s) return false;
        epBawa = s; var n = epBarang[s]; n.Reparent(walker, false); n.Position = new(0, .72f, .34f); n.Rotation = Vector3.Zero; epCariRute = 0;
        epLayar.Kabarkan("Berat. Nggak bisa sambil lari."); return true;
    }
    private void EpSerahkan(string s) { epBawa = ""; EpBarangAtur(); }
    // A favour returned: Mang Udin whistles when the informer is close.
    private void EpSiul(float dt)
    {
        epSiul -= dt;
        if (epSiul > 0 || !ep!.Tanda.Contains("bantu-udin") || !epOrang["Cepu"].Visible || epPt.DistanceTo(feet) > 30) return;
        epSiul = 25; epLayar.Kabarkan("♪ Mang Udin siul. Si Cepu deket.");
    }
}
