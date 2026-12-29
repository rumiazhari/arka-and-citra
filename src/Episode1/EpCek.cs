using ArkaAndCitra.Episode1;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ArkaAndCitra;

// --cek-episode1 plays every branch of the script, then walks every errand.
public partial class PainterlyBenchmark
{
    private void EpPeriksa()
    {
        SetProcess(false); SetPhysicsProcess(false);
        static void Harus(bool ok, string apa) { if (!ok) throw new InvalidOperationException("EPISODE1: " + apa); }
        try
        {
            // 1. Every state the player can reach, with and without the informer in earshot.
            var awal = new EpCerita(ep!.Naskah); awal.Mulai();
            var lihat = new HashSet<string> { awal.Kunci() }; var antre = new Queue<EpCerita>(); antre.Enqueue(awal);
            var adegan = new HashSet<string>(); var pilihan = new HashSet<string>(); var akhir = new SortedDictionary<string, int>(); var korban = new SortedSet<string>();
            void Masuk(EpCerita c) { if (lihat.Add(c.Kunci())) antre.Enqueue(c); }
            while (antre.TryDequeue(out var c))
            {
                Harus(lihat.Count < 2_000_000, "cabang meledak"); Harus(c.Curiga <= c.Naskah.Batas, "kecurigaan lewat batas");
                if (c.Korban != "") korban.Add(c.Korban);
                if (c.Akhir != "") { akhir[c.Akhir] = akhir.GetValueOrDefault(c.Akhir) + 1; continue; }
                if (c.Kini == "")
                {
                    var t = c.Tujuan().ToArray(); Harus(t.Length > 0, "buntu di tugas " + c.Tugas);
                    foreach (var (tempat, _) in t) { Harus(epTempat.ContainsKey(tempat), "tempat " + tempat); foreach (bool bawa in c.Janji(tempat) ? new[] { false, true } : [false]) { var d = c.Salin(); d.Datangi(tempat, bawa); Masuk(d); } }
                    continue;
                }
                adegan.Add(c.Kini); Harus(c.BarisKini().Length > 0, "adegan bisu " + c.Kini);
                if (c.Adegan.Sela is { } potong) { pilihan.Add(c.Kini + "/" + potong.Teks); var d = c.Salin(); d.Pilih(potong, false); Masuk(d); }
                var p = c.PilihanKini(); Harus(p.Length > 0 || c.Adegan.Pilihan.Length == 0, "pilihan habis di " + c.Kini);
                if (c.Adegan.Waktu > 0) Harus(c.Adegan.Habis < c.Adegan.Pilihan.Length, "waktu habis tanpa jawaban");
                if (p.Length == 0) { var d = c.Salin(); d.Lanjut(); Masuk(d); continue; }
                foreach (var q in p) { pilihan.Add(c.Kini + "/" + q.Teks); foreach (bool dengar in q.Bahaya ? new[] { false, true } : [false]) { var d = c.Salin(); d.Pilih(q, dengar); Masuk(d); } }
            }
            foreach (var a in ep.Naskah.Adegan) { Harus(adegan.Contains(a.Key), "adegan tak terjangkau " + a.Key); foreach (var q in a.Value.Pilihan) Harus(pilihan.Contains(a.Key + "/" + q.Teks), $"pilihan tak terjangkau {a.Key}/{q.Teks}"); }
            Harus(akhir.Count == 3 && korban.Count == 3, "akhir atau korban hilang");
            GD.Print($"EPISODE1_CABANG keadaan={lihat.Count} adegan={adegan.Count} pilihan={pilihan.Count} akhir={string.Join(",", akhir.Keys)}");

            // 2. Each errand on foot, along the yellow dots, with the real collision.
            float total = 0;
            foreach (var (a, b) in new[] { ("sd", "rumah"), ("rumah", "bagus"), ("bagus", "marta"), ("marta", "kusnadi"), ("kusnadi", "rumah"), ("rumah", "marta"), ("rumah", "kusnadi"), ("bagus", "kusnadi"), ("bagus", "rumah"), ("marta", "rumah"), ("rumah", "sd"), ("rumah", "peta"), ("peta", "bagus"), ("rumah", "sari"), ("sari", "galon"), ("galon", "sari"), ("rumah", "udin"), ("udin", "kursi"), ("kursi", "udin") })
            {
                EpPindah(a); Harus(CanWalk(feet), "tidak bisa berdiri di " + a); var rute = EpCari(feet, epTempat[b].Datang); float d = EpPanjang(rute);
                foreach (var p in rute.Skip(1))
                {
                    int n = 0;
                    while (feet.DistanceTo(p) > .06f)
                    {
                        Harus(n++ < 6000, $"macet {a}-{b} di {feet} menuju {p}"); var s = feet.DirectionTo(p) * Math.Min(.045f, feet.DistanceTo(p));
                        if (!StrideKota(s) && !StrideKota(new(s.X, 0)) && !StrideKota(new(0, s.Y))) Harus(false, $"terhalang {a}-{b} di {feet} menuju {p}"); StreamKota();
                    }
                }
                Harus(feet.DistanceTo(epTempat[b].Berdiri) < 2.7f, $"{b} di luar jangkauan bicara ({feet.DistanceTo(epTempat[b].Berdiri):F1} m)"); total += d; GD.Print($"EPISODE1_JALAN {a}-{b} {d:F0} m");
            }

            // 3. Both favours through the real screens: promise, carry, hand over.
            ep = new EpCerita(ep!.Naskah); EpPindah("sd"); ep.Mulai(); EpBuka(); EpSampai("@cari");
            foreach (var t in new[] { "sari", "udin" })
            {
                void Datang(string di) { feet = epTempat[di].Datang; StreamKota(); walker.Position = WalkingPoint(); EpLangkah(1 / 60f); EpInput(new InputEventKey { Keycode = Key.E, Pressed = true }); }
                void Habiskan() { int n = 0; while (ep.Kini != "" && n++ < 200) { if (!epMenawar) { epLayar.Tuntaskan(); EpTerus(); } else EpPilih(0); } }
                EpAtur(); Datang(t); Habiskan(); Harus(ep.Janji(t), "janji " + t); Datang(EpBarang(t)); Harus(epBawa == t, "angkat " + t); Datang(t); Habiskan(); Harus(ep.Tanda.Contains("bantu-" + t) && epBawa == "", "antar " + t);
            }
            GD.Print("EPISODE1_BANTU PASS");

            // 4. The whole episode through the real screens, once per ending.
            foreach (var (nama, jawab) in new[] { ("ANAK BIASA", 0), ("TERLALU PINTAR", 1), ("KELUARGA TELADAN", 2) }) Harus(EpMainkan(jawab) == nama, "akhir layar bukan " + nama);
            GD.Print($"EPISODE1 PASS jalan={total:F0}m"); GetTree().Quit();
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
    }
    // Plays through input events: careful, clumsy, or letting her go.
    private string EpMainkan(int gaya)
    {
        ep = new EpCerita(ep!.Naskah); epPtRute.Clear(); epSesudah = null; epDetik = 0; EpPindah("sd"); ep.Mulai(); EpBuka(); int n = 0;
        void Tekan(Key k) => KotaInput(new InputEventKey { Keycode = k, Pressed = true });
        while (ep.Akhir == "" && n++ < 4000)
        {
            EpLangkah(1 / 60f);
            if (ep.Kini == "") { EpAtur(); var t = ep.Tujuan().FirstOrDefault(t => gaya == 1 && t.Tempat == "peta", ep.Tujuan().First()); feet = epTempat[t.Tempat].Datang; StreamKota(); walker.Position = WalkingPoint(); EpLangkah(1 / 60f); Tekan(Key.E); continue; }
            if (ep.Adegan.Mini == "radio" && !epMenawar && epSesudah == null) { epLayar.JarumRadio = 96.4f; for (int i = 0; i < 120 && ep.Adegan.Mini == "radio"; i++) epLayar.Dengar(1 / 60f); }
            if (!epMenawar) { Tekan(Key.Space); continue; }
            var p = ep.PilihanKini(); int pilih = gaya == 1 ? Array.IndexOf(p, p.MaxBy(q => q.Curiga)) : Array.IndexOf(p, p.Where(q => !q.Sekali).MinBy(q => q.Curiga));
            if (ep.Kini == "putuskan") pilih = gaya == 2 ? 1 : 0; if (ep.Kini == "tahan") pilih = 0;
            Tekan(Key.Key1 + pilih);
        }
        GD.Print($"EPISODE1_MAIN {ep.Akhir} kecurigaan={ep.Curiga} korban={ep.Korban} dicatat={ep.Riwayat.Count} langkah={n}"); Json.ParseString(ep.Simpanan(epDetik)).AsGodotDictionary(); return ep.Akhir;
    }
}
