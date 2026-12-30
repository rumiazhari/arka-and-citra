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

## Ukuran

| Model | Acuan | Panjang × lebar × tinggi (mm) | Jarak sumbu (mm) |
|---|---|---|---|
| Angkot, pikap | [Suzuki Carry 1.5 Real Van](https://oto.com/en/mobil-baru/suzuki/carry-1-5-real-van/futura-chasis) | 3720 × 1580 × 1825 | 1970 |
| Minibus | [Toyota Avanza generasi 1](https://www.carmudi.co.id/journal/biar-pas-di-garasi-berapa-dimensi-toyota-avanza/) | 4120 × 1630 × 1695 | 2655 (perkiraan, belum bersumber) |

Gerak roda belakang dengan jarak sumbu $L$ dan sudut setir $\delta$:

$$\Delta\theta = \frac{\sin\delta}{L}\,\Delta s$$

## Aturan

- **Kemudi.** Hanya roda depan yang menentukan arah; roda belakang terseret tanpa bergeser ke samping (model sepeda kinematik). Sudut dan kecepatan putar setir dibatasi per jenis kendaraan. Lajur kiri.
- **Gas dan rem.** Tiap jenis punya percepatan, rem, dan massa sendiri. Pedal diinjak bertahap; bodi mengangguk saat mengerem. Lampu rem, mundur, dan sein menyala.
- **Putar balik.** Maju-mundur beberapa kali sampai arahnya benar. Di gang yang lebih sempit dari 4,7 m mobil mundur keluar. Motor, becak, dan gerobak diangkat atau diputar tangan bila buntu.
- **Benda.** Benda lepas terdorong menurut massanya dan memperlambat kendaraan. Yang rapuh pecah pada kecepatan cukup tinggi. Benda berat menghentikan kendaraan ringan.
- **Pemain.** Pengemudi mengerem dan membunyikan klakson. Bila Arka tiba-tiba muncul di depan, ia terdorong, jatuh, lalu bangun lagi. Tidak ada cedera tetap.
- **Angkot.** Penumpang naik dan turun dengan tubuh yang sama seperti di jalan. Arka menekan **E** untuk memanggil, naik di samping sopir, dan turun.
- **Jarak.** Percepatan mengikuti *intelligent driver model* (Treiber dkk. 2000). Di gang sempit yang lebih kecil mengalah, mundur, atau berbalik.
- **Warga.** Menghindar berdasarkan waktu menuju tabrakan (Karamouzas dkk. 2014), dengan jeda reaksi. Pejalan yang menatap ponsel bisa terlambat (Simmons dkk. 2020).
- **Tertabrak.** Kurva risiko logistik terhadap kecepatan, *berbentuk seperti* Rosén & Sander (2009); konstanta disetel agar rasio 50/40/30 km/jam sesuai abstraknya, bukan disalin dari makalah. Pengemudi selalu turun. Akhirnya: ribut lalu dilerai, ditolong, digotong, atau (jarang) wafat dan ditutup kain. Tanpa darah; anak-anak tidak pernah menjadi korban.
- **Parkir.** Kantong bergaris dan papan "P" dibuat di ruas yang cukup lebar. Parkir di tengah jalan memicu omelan, lalu pemilik dipanggil atau motornya didorong ke tepi.

## Pemeriksaan

```
godot --headless --path . -- --kelurahan --still --cek-lalin              # semua, sekitar 70 detik
godot --headless --path . -- --kelurahan --still --cek-lalin --bagian=1   # ketertiban dan urusan
godot --headless --path . -- --kelurahan --still --cek-lalin --bagian=2   # empat akhir insiden, dua sengketa parkir
godot --headless --path . --fixed-fps 60 -- --kelurahan --still --cek-lalin --bagian=3   # setir, rem, benda, pemain, angkot
godot --path . -- --kelurahan --first-person --still --gambar-lalin [--bidik=0,8] [--klip=60]
```

Batas lulus: kendaraan bertumpuk ≤0,4 %, orang di dalam kendaraan ≤0,4 %, tangan <5 cm dari setang, telapak <6 cm dari pijakan, tidak ada yang diam lebih dari 26 detik di jalan.

## Rujukan

- Treiber, Hennecke, Helbing (2000). *Phys Rev E* 62:1805. https://doi.org/10.1103/physreve.62.1805
- Karamouzas, Skinner, Guy (2014). *Phys Rev Lett* 113:238701. https://doi.org/10.1103/PhysRevLett.113.238701
- Rosén, Sander (2009). *Accid Anal Prev* 41:536–542. https://doi.org/10.1016/j.aap.2009.02.002
- Simmons dkk. (2020). *Inj Prev* 26:170–176. https://doi.org/10.1136/injuryprev-2019-043426
- Philpot dkk. (2020). *Am Psychol* 75:66–75. https://doi.org/10.1037/amp0000469
