using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArkaAndCitra.Episode1;

// The rules of Episode 1, with no engine code: what is said, what may be
// chosen, and what it costs. All story text lives in episode1.json.
public sealed class Pilihan
{
    [JsonPropertyName("t")] public string Teks { get; set; } = "";
    public string Ke { get; set; } = "";
    public string[] Balas { get; set; } = [];
    public int Curiga { get; set; }
    public bool Bahaya { get; set; }        // costs one more when the informer is in earshot
    public bool Sekali { get; set; }        // disappears once picked
    public string? Syarat { get; set; }
    public string? Catat { get; set; }
    public string? Tanda { get; set; }
    public string? Hitung { get; set; }
    public int Di { get; set; }             // for an interruption: during which line it is offered
}
public sealed class Adegan
{
    public string[] Baris { get; set; } = [];
    public Pilihan[] Pilihan { get; set; } = [];
    public Pilihan? Sela { get; set; }       // cutting in while somebody is still talking
    public string? Tanda { get; set; }
    public string? Ke { get; set; }
    public string? Gambar { get; set; }
    public string? Mini { get; set; }
    public string? Catat { get; set; }
    public string[][] Cabang { get; set; } = [];
    public string? Aksi { get; set; }
    [JsonPropertyName("aksi_awal")] public string? AksiAwal { get; set; }
    public int Tambah { get; set; }
    public float Waktu { get; set; }        // seconds to answer; 0 = no limit
    public int Habis { get; set; }          // the choice taken when time runs out
}
public sealed class Tugas
{
    public string Teks { get; set; } = "";
    public Dictionary<string, string> Ke { get; set; } = [];
}
public sealed class Naskah
{
    public string Mulai { get; set; } = "";
    public int Batas { get; set; } = 6;
    public Dictionary<string, int> Orang { get; set; } = [];
    public Dictionary<string, Tugas> Tugas { get; set; } = [];
    public string[] Celetuk { get; set; } = [];
    public Dictionary<string, string[]> Sapa { get; set; } = []; // what neighbours say at their doors
    public Dictionary<string, string> Catatan { get; set; } = [];
    public Dictionary<string, string> Ingatan { get; set; } = []; // what the end card says people will remember
    public Dictionary<string, Adegan> Adegan { get; set; } = [];

    public static Naskah Baca()
    {
        using Stream s = typeof(Naskah).Assembly.GetManifestResourceStream("Episode1")!;
        return JsonSerializer.Deserialize<Naskah>(s, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }
}
public readonly record struct Baris(string Siapa, string Rasa, string Teks);

public sealed class EpCerita
{
    public readonly Naskah Naskah;
    public int Curiga { get; private set; }
    public readonly SortedSet<string> Catatan = [], Tanda = [], Selesai = [], Terpakai = [];
    public readonly SortedDictionary<string, int> Hitung = [];
    // Every choice in order, for later episodes. Not part of the rules, so not in Kunci().
    public readonly List<(string Adegan, string Pilihan)> Riwayat = [];
    public string Kini { get; private set; } = "";   // scene on screen, or ""
    public string Tugas { get; private set; } = "";  // errand while walking
    public string Akhir { get; private set; } = "";
    public string Korban { get; private set; } = ""; // the neighbour who paid

    public EpCerita(Naskah naskah) => Naskah = naskah;
    public EpCerita Salin()
    {
        var b = new EpCerita(Naskah) { Curiga = Curiga, Kini = Kini, Tugas = Tugas, Akhir = Akhir, Korban = Korban };
        b.Catatan.UnionWith(Catatan); b.Tanda.UnionWith(Tanda); b.Selesai.UnionWith(Selesai); b.Terpakai.UnionWith(Terpakai);
        foreach (var p in Hitung) b.Hitung[p.Key] = p.Value;
        return b;
    }
    public string Kunci() => string.Join('|', Kini, Tugas, Akhir, Korban, Curiga, string.Join(',', Catatan),
        string.Join(',', Tanda), string.Join(',', Selesai), string.Join(',', Terpakai.Where(t => t.StartsWith(Kini + "/"))), string.Join(',', Hitung.Select(p => p.Key + p.Value)));

    public Adegan Adegan => Naskah.Adegan[Kini];
    public void Mulai() => Masuk(Naskah.Mulai);

    public bool Benar(string? syarat)
    {
        if (string.IsNullOrEmpty(syarat)) return true;
        if (syarat[0] == '!') return !Benar(syarat[1..]);
        if (syarat == "korban") return Korban != "";
        int Nilai(string n) => n == "curiga" ? Curiga : Hitung.GetValueOrDefault(n);
        int i;
        if ((i = syarat.IndexOf(">=")) > 0) return Nilai(syarat[..i]) >= int.Parse(syarat[(i + 2)..]);
        if ((i = syarat.IndexOf('<')) > 0) return Nilai(syarat[..i]) < int.Parse(syarat[(i + 1)..]);
        if ((i = syarat.IndexOf('=')) > 0) return Korban == syarat[(i + 1)..];
        return Catatan.Contains(syarat) || Tanda.Contains(syarat);
    }
    public static Baris Urai(string s) { var p = s.Split('|'); return new(p[0], p[1], p[2]); }
    public Baris[] BarisKini() => Adegan.Baris.Where(b => { var p = b.Split('|'); return p.Length < 4 || Benar(p[3]); }).Select(Urai).ToArray();
    public Pilihan[] PilihanKini() => Adegan.Pilihan.Where(p => Benar(p.Syarat) && !Terpakai.Contains(Kini + "/" + p.Teks)).ToArray();

    private void Tambah(int n) => Curiga = Math.Min(Naskah.Batas, Curiga + n);
    private void Masuk(string id)
    {
        if (!Naskah.Adegan.TryGetValue(id, out var a)) throw new InvalidOperationException("Adegan tidak ada: " + id);
        Kini = id;
        Tambah(a.Tambah);
        if (a.Catat != null) Catatan.Add(a.Catat);
        if (a.Tanda != null) Tanda.Add(a.Tanda);
        // A neighbour who was helped keeps quiet for you once.
        if (id == "pagi-pindah" && Curiga >= (Tanda.Contains("bantu-sari") ? 4 : 3))
            Korban = new[] { "kusnadi", "bagus", "marta" }.FirstOrDefault(n => Tanda.Contains("keras-" + n), "");
    }
    public Pilihan Pilih(Pilihan p, bool didengar)
    {
        Riwayat.Add((Kini, p.Teks));
        if (p.Sekali) Terpakai.Add(Kini + "/" + p.Teks);
        Tambah(p.Curiga + (p.Bahaya && didengar ? 1 : 0));
        if (p.Catat != null) Catatan.Add(p.Catat);
        if (p.Tanda != null) Tanda.Add(p.Tanda);
        if (p.Hitung != null) Hitung[p.Hitung] = Hitung.GetValueOrDefault(p.Hitung) + 1;
        Masuk(p.Ke);
        return p;
    }
    // The scene has no choices left to make: branch, continue, or hand back the walk.
    public void Lanjut()
    {
        var a = Adegan;
        foreach (var c in a.Cabang) if (Benar(c[0])) { Masuk(c[1]); return; }
        if (a.Ke != null) { Masuk(a.Ke); return; }
        Kini = "";
        switch (a.Aksi)
        {
            case "tamat": Akhir = a.Baris[0].Split('|')[0]; Tugas = ""; break;
            case "lanjut": break;       // a favour: the errand does not change
            case "kembali": Tugas = Petunjuk >= 2 ? "simpul" : "cari"; break;
            default: Tugas = a.Aksi!; break;
        }
    }
    // Places worth walking to now, and the scene each one opens.
    public IEnumerable<(string Tempat, string Adegan)> Tujuan() => Tugas == "" || Kini != "" ? [] :
        Naskah.Tugas[Tugas].Ke.Where(p => !Selesai.Contains(p.Key) || Tetap(p.Key)).Select(p => (p.Key, p.Value));
    // Bayu's map is found, not assigned: it never counts as a lead.
    public int Petunjuk => Selesai.Count(s => s != "peta");
    public Pilihan? SelaKini(int baris) => Adegan.Sela is { } s && s.Di == baris ? s : null;
    public string Simpanan(float detik) => JsonSerializer.Serialize(new { episode = 1, akhir = Akhir, korban = Korban, curiga = Curiga, detik = (int)detik, tanda = Tanda, catatan = Catatan, pilihan = Riwayat.Select(r => new { adegan = r.Adegan, pilihan = r.Pilihan }) }, new JsonSerializerOptions { WriteIndented = true });
    private static bool Tetap(string tempat) => tempat is "rumah" or "sd" or "sari" or "udin";
    public static bool Tolong(string tempat) => tempat is "sari" or "udin";
    public bool Janji(string tempat) => Tanda.Contains("janji-" + tempat) && !Tanda.Contains("bantu-" + tempat);
    // bawa: arriving with the thing that was asked for.
    public void Datangi(string tempat, bool bawa = false)
    {
        var t = Tujuan().First(t => t.Tempat == tempat);
        if (!Tetap(tempat)) Selesai.Add(tempat);
        Masuk(!Tolong(tempat) ? t.Adegan : Tanda.Contains("bantu-" + tempat) ? tempat + "-lagi" : Janji(tempat) ? tempat + (bawa ? "-beres" : "-tunggu") : t.Adegan);
    }
}
