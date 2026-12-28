# Lalu lintas gang: kendaraan, warga, parkir dan insiden

Kode: `src/PainterlyBenchmark.Lalin*.cs`, `src/PainterlyBenchmark.KotaTrafik.cs`, `src/Population/Figure.Kendara.cs`.

## Satu perjalanan

```mermaid
stateDiagram-v2
    [*] --> Jalan
    Jalan --> Rapikan: tiba di tempat parkir
    Rapikan --> Turun
    Turun --> Urus: kaki di tanah
    Urus --> Naik: urusan selesai / dipanggil
    Naik --> Jalan: tujuan baru
    Jalan --> Celaka: orang tidak sempat menghindar
    Celaka --> Naik: insiden tuntas
```

| Kendaraan | Urusan |
|---|---|
| Motor bebek, matic | antar barang, belanja, bertamu |
| Ojek daring, becak | menurunkan dan menjemput penumpang |
| Sepeda | belanja, bertamu |
| Gerobak | mangkal, melayani pembeli |
| Pikap, minibus, angkot | antar barang, belanja, ngetem |

## Aturan

- **Kemudi.** Roda depan mengikuti jalur, roda belakang terseret (model sepeda). Sudut setang diturunkan dari kelengkungan yang benar-benar ditempuh. Lajur kiri.
- **Jarak.** Percepatan mengikuti *intelligent driver model* (Treiber dkk. 2000). Di gang sempit yang lebih kecil mengalah, mundur, atau berbalik.
- **Warga.** Menghindar berdasarkan waktu menuju tabrakan (Karamouzas dkk. 2014), dengan jeda reaksi. Pejalan yang menatap ponsel bisa terlambat (Simmons dkk. 2020).
- **Tertabrak.** Kurva risiko logistik terhadap kecepatan, *berbentuk seperti* Rosén & Sander (2009); konstanta disetel agar rasio 50/40/30 km/jam sesuai abstraknya, bukan disalin dari makalah. Pengemudi selalu turun. Akhirnya: ribut lalu dilerai, ditolong, digotong, atau (jarang) wafat dan ditutup kain. Tanpa darah; anak-anak tidak pernah menjadi korban.
- **Parkir.** Kantong bergaris dan papan "P" dibuat di ruas yang cukup lebar. Parkir di tengah jalan memicu omelan, lalu pemilik dipanggil atau motornya didorong ke tepi.

## Pemeriksaan

```
godot --headless --path . -- --kelurahan --still --cek-lalin              # semua, sekitar 70 detik
godot --headless --path . -- --kelurahan --still --cek-lalin --bagian=1   # ketertiban dan urusan
godot --headless --path . -- --kelurahan --still --cek-lalin --bagian=2   # empat akhir insiden, dua sengketa parkir
godot --path . -- --kelurahan --first-person --still --gambar-lalin [--bidik=0,8] [--klip=60]
```

Batas lulus: kendaraan bertumpuk ≤0,4 %, orang di dalam kendaraan ≤0,4 %, tangan <5 cm dari setang, telapak <6 cm dari pijakan, tidak ada yang diam lebih dari 26 detik di jalan.

## Rujukan

- Treiber, Hennecke, Helbing (2000). *Phys Rev E* 62:1805. https://doi.org/10.1103/physreve.62.1805
- Karamouzas, Skinner, Guy (2014). *Phys Rev Lett* 113:238701. https://doi.org/10.1103/PhysRevLett.113.238701
- Rosén, Sander (2009). *Accid Anal Prev* 41:536–542. https://doi.org/10.1016/j.aap.2009.02.002
- Simmons dkk. (2020). *Inj Prev* 26:170–176. https://doi.org/10.1136/injuryprev-2019-043426
- Philpot dkk. (2020). *Am Psychol* 75:66–75. https://doi.org/10.1037/amp0000469
