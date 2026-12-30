using Godot;
using System;
using System.Linq;

namespace ArkaAndCitra;

// --gambar-episode1 [--bidik=0,3] plays to each named scene and saves what the player sees.
public partial class PainterlyBenchmark
{
    private async void EpPotret()
    {
        var args = OS.GetCmdlineUserArgs(); var bidik = args.FirstOrDefault(a => a.StartsWith("--bidik="))?[8..].Split(',').Select(int.Parse).ToArray();
        string[] adegan = ["buka", "sd", "@antar", "surat", "@cari", "marta-karung", "bagus-tas", "papan", "radio-3", "uji-2", "lolos", "gerbang", "akhir-lolos", "peta"];
        try
        {
            for (int k = 0; k < adegan.Length; k++)
            {
                if (bidik != null && !bidik.Contains(k)) continue;
                epBicara = false; SetFirstPerson(true); EpSampai(adegan[k]); for (int i = 0; i < 90; i++) EpSorot(1 / 60f); RagaLeher(1);
                KotaTrafikReset(); StreetCrowd(0); TkKerumunan(0); HidupLangkah(0); BrgAlirkan(true); FsAlirkan(true);
                for (int i = 0; i < 5; i++) { epLayar.Tuntaskan(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
                using var img = GetViewport().GetTexture().GetImage(); img.SaveJpg(ReviewFile($"episode1-{k:00}-{adegan[k].TrimStart('@')}.jpg"), .93f); GD.Print("EPISODE1_GAMBAR " + adegan[k]);
            }
            GetTree().Quit();
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
    }
    // Shortest sensible play to a scene, or to the walk of an errand (@name).
    private void EpSampai(string tuju)
    {
        ep = new(ep!.Naskah); epBawa = ""; epPtRute.Clear(); epSesudah = null; epMenawar = false; EpPindah("sd"); ep.Mulai(); EpBuka(); int n = 0;
        while (n++ < 3000 && ep.Akhir == "" && (tuju[0] == '@' ? ep.Tugas != tuju[1..] || ep.Kini != "" : ep.Kini != tuju))
        {
            if (ep.Kini == "") { var t = ep.Tujuan().FirstOrDefault(t => tuju == "papan" && t.Tempat == "kusnadi" || tuju == "peta" && t.Tempat == "peta", ep.Tujuan().First()); EpPindah(t.Tempat); epDekat = t.Tempat; EpInput(new InputEventKey { Keycode = Key.E, Pressed = true }); continue; }
            if (ep.Adegan.Mini == "radio" && !epMenawar && epSesudah == null) { epLayar.JarumRadio = 96.4f; epLayar.Dengar(2); continue; }
            if (!epMenawar) { epLayar.Tuntaskan(); EpTerus(); continue; }
            var p = ep.PilihanKini(); int i = Array.FindIndex(p, q => q.Ke != ep.Kini && q.Curiga == 0); if (i < 0) i = Array.FindIndex(p, q => q.Ke != ep.Kini);
            if (tuju == "gerbang") i = ep.Kini switch { "putuskan" => 1, "tahan" => 0, _ => i }; EpPilih(i);
        }
        if (tuju[0] == '@')
        {
            // A little way down the road, with Citra on her brother's heels.
            var r = EpCari(feet, epTempat[ep.Tujuan().First().Tempat].Datang); float sisa = 9; for (int i = 1; i < r.Count && sisa > 0; i++) { float l = Math.Min(sisa, r[i - 1].DistanceTo(r[i])); for (float s = 0; s < l; s += .1f) { feet = r[i - 1].MoveToward(r[i], s); walker.Position = WalkingPoint(); EpIkuti(1f); } var d = r[i - 1].DirectionTo(r[i]); walker.Rotation = new(0, Mathf.Atan2(d.X, d.Y), 0); sisa -= l; }
            StreamKota(); lookYaw = walker.Rotation.Y + Mathf.Pi;
        }
        else { while (epSesudah == (Action)EpBuka) { epLayar.Tuntaskan(); EpBerikut(); } while (epAntre.Count > 0 && !epMenawar) { epLayar.Tuntaskan(); EpBerikut(); } }
    }
}
