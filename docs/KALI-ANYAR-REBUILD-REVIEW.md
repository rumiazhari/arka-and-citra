# Catatan uji visual Kali Anyar | dari kamera pemain

## Putaran 1: bangunan baru belum cukup terasa saat berjalan

**Build yang benar-benar dibandingkan:** [sebelum, bc36f6b](https://github.com/rumiazhari/arka-and-citra/tree/bc36f6b787e6f38d9d007c6f5307c577da57daed) dan [sesudah, 51e3674](https://github.com/rumiazhari/arka-and-citra/tree/51e3674bbc470aad9be71856fbea274e1118f195). [Run dengan PNG asli dan tujuh pasangan kamera identik](https://github.com/rumiazhari/arka-and-citra/actions/runs/50483470509). Gambar ini hasil render Godot, bukan ilustrasi atau foto Jakarta. Perbandingan menggunakan sudut pemain, cuaca dan lensa sama.

| Sudut | Yang tampak pada putaran 1 | Perbaikan yang bisa dinilai dari sudut lama, tanpa memindah kamera |
|---|---|---|
| Rumah dari ambang, persil 915266 | Pintu depan bisa dibuka, tetapi panel hampir memenuhi tengah layar. Yang terbaca dari kegiatan rumah baru ujung meja di kanan. | Bentuk jalur kedatangan yang menyisakan pandangan menyamping ke ruang masak atau kegiatan keluarga; uji juga dengan berjalan beberapa langkah masuk. |
| Kelokan gang dan fasad | Tepi jalan dan bahan permukaan berubah. Bidang putih dan bata panjang di depan pemain masih mendominasi siluet. Sudut ini memandang **belakang** 431565/901977 dan **sisi** 364393/41006, bukan fasad utama yang sebelumnya dikerjakan. | Beri sisi yang benar-benar menghadap gang fungsi dan profil fisik: ambang, peneduh yang ditopang, ventilasi atau bukaan di posisi yang bisa dipakai; pertahankan ruang lewat. |
| Lapak reparasi | Bengkel kini terbaca sebagai tempat kerja kecil. Lingkungan sekitarnya masih dinding lebar dan perabot tampak terpisah dari bangunan. | Hubungkan meja kerja, tempat penyimpanan dan naungan dengan tepi rumah, bukan menambah benda di tengah jalan. |
| Pasar Sore 604423, dari luar vs sesudah membuka pintu | Tampak luar berubah dari kios tertutup ke meja pelayanan. Dari ambang ke dalam, rak melintang menutupi tengah pandangan; beberapa wadah berulang dan ruang di belakang kosong. | Sisakan lorong pandang/gerak yang riil, bedakan tinggi dan kegunaan lapak; buktikan dengan pandangan lama dan dua langkah masuk. |
| Jembatan utara/selatan, 09 dan 11 | Keduanya tiba di antara kotak bangunan serupa. Gang sempit pada gambar 03 sudah lebih mudah dibedakan. | Beri tempat turun yang fungsinya berbeda, misalnya tepian bongkar barang vs ruang cuci. Jangan mengisi aliran sungai atau jalan untuk mengejar jumlah objek. |

Pada tujuh pasang gambar ini perubahan piksel rata-rata justru terbesar di
ambang pasar **dari luar** (40,465/255), dan terkecil sesudah menatap ke **dalam**
(3,591/255). Ini petunjuk untuk melihat gambarnya, bukan skor keindahan atau
ukuran berapa persen geometri berubah. Sebuah tes jalan yang hijau tidak
menyelesaikan masalah komposisi.

### Pemeriksaan saat revisi berikut masuk

- Pertahankan tujuh kamera lama agar kelemahan awal tidak tertutup perubahan sudut.
- Tambahkan, jangan gantikan, bukti berjalan 1,78 m ke dalam rumah dan 2,22 m ke dalam pasar.
- Bandingkan rute gang, kedua tepi sungai dan interior pada build yang sama.
- Bedakan perbaikan teramati di layar, jalur yang diuji di mesin game, dan angka dari pemeriksaan denah.
