# Episode 1: prototipe 10 menit pertama

**Berisi bocoran cerita.** Tujuannya satu: menguji apakah gimnya seru. Tampilannya masih kasar.

```mermaid
flowchart TD
    SD[SD: Citra terpilih] --> Surat[Rumah: surat Bapak yang janggal]
    Surat --> Tiga{Disuruh Ma keliling, minimal 2 dari 3}
    Tiga --> Marta[Marta: karung LUNAS]
    Tiga --> Bagus[Bagus: tas Rizal]
    Tiga --> Kusnadi[Kusnadi: Papan Teladan]
    Marta & Bagus & Kusnadi --> Radio[Malam: radio rakitan Bapak]
    Radio --> Pilih{Keputusan Arka}
    Pilih -->|sembunyikan| Uji[Ujian: isyarat ke Citra]
    Pilih -->|biarkan pergi| Lepas[Akhir: Keluarga Teladan]
    Uji -->|kecurigaan di bawah 6| Biasa[Akhir: Anak Biasa, anak lain yang pergi]
    Uji -->|kecurigaan 6| Pintar[Akhir: Terlalu Pintar]
```

## Menjalankan

Tekan **F4** dari klinik, atau jalankan dengan `-- --episode1`.

| Tombol | Guna |
| --- | --- |
| WASD, Shift | jalan, lari |
| E | bicara, sapa tetangga di pintu, angkat barang, panggil / naik / turun angkot |
| Q | memotong omongan (kalau tombolnya muncul) |
| F8 | angka FPS |
| 1 sampai 4, atau klik | memilih jawaban |
| Spasi | lanjut |
| A / D | memutar radio |
| M | peta |

## Dialog

- Mata Arka menoleh ke siapa pun yang sedang bicara, dan pandangannya sedikit menyempit.
- Sebagian kalimat bisa dipotong dengan Q.
- Pilihan berbatas waktu; diam juga sebuah jawaban.
- Teks di layar tidak memuat lore atau kesimpulan. Arka hanya tahu yang ia alami.

## Warga dan barang

- Tetangga di pintu bisa disapa, dan sapaannya berubah mengikuti keadaan.
- Membantu Bu Sari (galon) dan Mang Udin (kursi) bersifat pilihan, dan diingat. Bantuan untuk Sari menaikkan batas kecurigaan menjadi 4.
- Mang Udin bersiul bila Cepu mendekat.

## Aturan main

Pemain tidak diberi tahu harga sebuah pilihan. Layar hanya berkata, misalnya, "Marta akan mengingat itu". Di balik layar:

- Pertanyaan terang-terangan menaikkan kecurigaan 1, atau 2 bila Cepu (tukang lapor) berada dalam 16 m. Pertanyaan halus memberi petunjuk yang sama tanpa risiko.
- Bila kecurigaan mencapai 3 sebelum ujian, orang terakhir yang ditanya terang-terangan "diundang ke kelurahan".
- Peta Bayu di jalan adalah pilihan lewat tindakan. Menyembunyikannya mengubah siapa yang pergi menggantikan Citra.
- Saat ujian, jawaban terlalu pintar dan terlalu bodoh sama-sama mencurigakan.
- Semua pilihan disimpan ke `user://episode1-pilihan.json` supaya bisa dipakai episode berikutnya.

## Yang masih usulan

Nama Rizal, Bu Endang, dan Cepu; penguji berupa komputer sekolah; isi siaran radio; Bayu atau Tari sebagai pengganti Citra; dan ketiga akhir. Kematian Kulsum di antrean beras belum dibuat. Prototipe ini hanya memperkenalkan antrean dan pemotongan jatahnya.

## Untuk pengembang

Versi rakitan selalu langsung membuka Episode 1, juga bila `ArkaAndCitra.exe` dibuka tanpa argumen (kualitas `low`). `--rilis` meniru perilaku itu dari editor. Layar klinik hanya ada saat pengembangan.

| Berkas di `src/Episode1/` | Isi |
| --- | --- |
| `episode1.json` | seluruh teks, pilihan, dan akibatnya |
| `EpCerita.cs` | aturan cerita, tanpa kode mesin gim |
| `EpLayar.cs` | dialog, surat, papan, radio |
| `PainterlyBenchmark.Episode1.cs` | sambungan ke dunia Kali Anyar |
| `PainterlyBenchmark.Sorot.cs` | kamera dialog, sapaan, bantuan warga |

`--cek-episode1` memeriksa semua cabang cerita, menempuh semua rute dengan tabrakan asli, dan memainkan ketiga akhir. `--gambar-episode1` menyimpan gambar tiap adegan. Belum ada simpan/muat.

## Memori

Kota dibangun dan dibongkar terus selagi pemain berjalan. Pembungkus C# sebuah mesh menahan mesh itu, juga di memori GPU, sampai pengumpul sampah menemukannya. Karena itu setiap mesh diserahkan ke node lalu pembungkusnya dilepas (`Titip`), dan mesh yang diisi ulang tiap langkah (kertas beterbangan) memakai satu mesh tetap.

`--cek-tahan=3` berjalan 3 menit dan gagal bila memori naik lebih dari 160 MB sesudah setengah menit pertama. Sebelum perbaikan: naik sekitar 130 MB per 30 detik. Sesudahnya: 944 MB pada detik ke-30 dan pada detik ke-360.

Windows memakai Vulkan. Direct3D 12 menaruh setiap buffer pada kelipatan 64 KB, sehingga 20 ribu buffer kecil berisi 462 MB memakan sekitar 1,5 GB. Belum diukur di PC pemain; `Main Episode 1 (cadangan).cmd` menjalankan Direct3D 12.
