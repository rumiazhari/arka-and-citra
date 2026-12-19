# AnC · Kelurahan Kali Anyar

Kali Anyar adalah kelurahan fiktif di Jakarta dalam Act I. Denah ini mengambil skala Kampung Melayu dan pola permukiman tepi Ciliwung di Kebon Pala dan Kampung Pulo. Nama jalan, letak rumah, bentuk meander, dua jembatan, dan pembagian wilayah dirancang untuk AnC.

![Peta Kali Anyar](../assets/kali-anyar.png)

## Menyusuri kampung

Mulai di Pasar Sore. Ikuti jalan beraspal ke timur menuju jalan raya atau belok ke gang sempit di barat untuk turun ke kali. Tekan **M** untuk melihat posisi. Warna jingga menandai usaha dan fasilitas, warna hitam menunjukkan aspal, dan garis krem menunjukkan gang. **Tab** berpindah ke penanda berikutnya mengikuti nomor pada peta.

1. Pasar Sore
2. Kantor kelurahan
3. Musala
4. SD negeri
5. Pos RW
6. Puskesmas
7. Balai warga
8. Apotek
9. Rumah baca
10. Jembatan Utara
11. Jembatan Selatan
12. Gang Pasar

Pilih **12** pada peta untuk menuju Gang Pasar. Papan **GANG BUNTU** menandai gang selebar 1,47 m yang berbelok di antara rumah. Putar balik untuk kembali ke mulut gang.

Gunakan **WASD** untuk berjalan, **Shift** untuk berlari, **E** untuk membuka atau menutup pintu depan dan sekat dari kedua sisi, **V** untuk berganti kamera, dan **F3** untuk kembali ke klinik. Di kamera orang pertama, **Esc** melepas penunjuk tetikus dan klik kiri menangkapnya kembali.

Semua 13.510 persil dapat dimasuki. Lihat [panduan tangga, denah dan galeri interior](KALI-ANYAR-INTERIORS.md).

## Tampilan dalam gim

Keempat pasang gambar berikut memakai titik kamera, cuaca kering, dan jam yang sama. Kolom kiri merekam versi `b8386b9`. Lihat perubahan bukaan warung, jarak antara ambang dan jalur pejalan kaki, sambungan atap, serta dinding samping yang menghadap kali.

| Sebelum | Sesudah |
| --- | --- |
| ![Pasar Sore sebelum perubahan](qa/kali-anyar/fasad/pasar-lama.jpg) | ![Etalase, pintu lipat dan lapak Pasar Sore](qa/kali-anyar/fasad/pasar.jpg) |
| ![Gang Pasar sebelum perubahan](qa/kali-anyar/fasad/gang-lama.jpg) | ![Ambang keramik dan teralis di Gang Pasar](qa/kali-anyar/fasad/gang.jpg) |
| ![Atap Pasar Sore sebelum perubahan](qa/kali-anyar/fasad/pasar-atas-lama.jpg) | ![Atap genteng, seng dan dak di sekitar pasar](qa/kali-anyar/fasad/pasar-atas.jpg) |
| ![Jembatan Utara sebelum perubahan](qa/kali-anyar/fasad/utara-lama.jpg) | ![Bukaan samping dan jemuran di ujung Jembatan Utara](qa/kali-anyar/fasad/utara.jpg) |

| Mulut Gang Pasar | Jembatan Selatan |
| --- | --- |
| ![Atap di tikungan gang](qa/kali-anyar/fasad/gang-atas.jpg) | ![Rumah di seberang Jembatan Selatan](qa/kali-anyar/fasad/selatan.jpg) |
| **Musala** | **Pos RW** |
| ![Jendela musala](qa/kali-anyar/fasad/musala.jpg) | ![Papan pengumuman Pos RW](qa/kali-anyar/fasad/pos-rw.jpg) |

[Lihat bahan dan cuplikan Kali Anyar](KALI-ANYAR-MATERIAL.md).

Gambar diambil dari Godot 4.8 .NET di Linux dengan mode Compatibility dan kualitas Low. Pencahayaan dan bayangan dapat berbeda pada Forward+ di Windows.

## Dasar rancangan

Untuk membandingkan bangunan dan jalan Kali Anyar dengan Jakarta, buka [set foto acuan](ACT1-CILIWUNG-VISUAL-REFERENCES.md).

- [Pemkot Jakarta Timur, Geografi Kampung Melayu](https://timur.jakarta.go.id/kelurahan/kampung-melayu/geografi) memberikan acuan 47,83 ha, 9 RW, 106 RT, 10.408 KK dan 31.317 jiwa. Sungai menjadi batas barat. Dalam gim, kelurahan utama berada di timur kali. Permukiman tambahan di seberang sungai berada di luar luas dan hitungan penduduk tersebut.
- [Kajian lingkungan Kampung Pulo](https://journal.gioarchitect.co.id/index.php/localengineering/article/download/72/version/104/70/412) menjelaskan hubungan antara dataran rendah, sempadan kali dan koridor Jatinegara Barat. Di Kali Anyar, jalur besar di sisi timur melayani permukiman yang turun sekitar 5,6 m menuju air. Angka ketinggian ini merupakan keputusan desain.
- [Liputan Kebon Pala, Kompas](https://megapolitan.kompas.com/read/2026/03/05/17083521/tiga-dekade-diterjang-banjir-warga-kebon-pala-bertahan-dengan-rumah) memberi konteks adaptasi permukiman yang kerap terkena banjir.
- [Liputan BBC di Kampung Pulo](https://www.bbc.com/indonesia/berita_indonesia/2016/02/160225_indonesia_banjir_jakarta) menggambarkan akses melalui gang sempit saat banjir. [Kajian permukiman Kampung Pulo](https://journal.lppmunindra.ac.id/index.php/Faktor_Exacta/article/download/220/209) memberi acuan pertumbuhan rumah ke lantai dua. Di AnC, tambahan lantai lebih sering muncul di dekat kali. Ukuran gang dan jumlah bangunan mengikuti rancangan gim.

## Isi dunia

Denah 47,83 ha di timur kali memuat 12.392 bangunan. Ada 1.118 bangunan tambahan di seberang. Deret fasad di luar batas jalan hanya menjadi latar. Di kedua sisi kali terdapat 13,21 km jalan aspal dan 48,72 km jalan setapak, diukur sepanjang garis tengah tanpa jembatan. Arah gang berubah mengikuti blok setempat. Seratus gang buntu bercabang dari jalan yang lebih tua. Sebanyak 18.796 bidang sisa menjadi pekarangan dan sambungan deret. Tanaman, peti dan tandon ditempatkan sesuai lebar lahan.

Data 31.317 jiwa dan 10.408 KK dialokasikan pada persil di 106 RT dan 9 RW. Gim memakai ulang 54 model warga aktif di sekitar pemain. Sebagian menyapu atau berdiri di serambi. Pejalan kaki memilih jalan lanjutan di simpang dan bisa melintasi kedua jembatan. Pergerakannya belum mencakup antrean atau saling menghindar.

Rumah memakai atap pelana, limasan, seng miring atau dak dengan tembok keliling. Pada 3.186 persil berbentuk L atau T, sayap belakang beratap seng sendiri. Lebar gang membatasi juluran kanopi dan balkon. Di dataran rendah, kaki dinding berlapis keramik dan beberapa lantai atas memakai kayu atau seng. Jendela samping dan rak jemuran mengikuti ruang yang tersisa di antara bangunan. Pasar ditandai gapura hijau, terpal, lapak hasil bumi dan gerobak. Seluruh lantai bangunan dalam daftar persil dapat dikunjungi. Balkon dan panggung di luar pagar kali merupakan bagian visual. Perdagangan, layanan publik dan jaringan banjir lama belum disimulasikan di seluruh kelurahan.

## Berkas pengembangan

Jalankan Godot 4.8 .NET dengan `-- --kelurahan` atau `-- --kampung`. Versi kampung sebelumnya tetap dapat dibuka dengan `-- --kampung --kampung-lama`. Gunakan `-- --kelurahan --cek-kelurahan` untuk memuat tempat kunjungan dan `-- --kelurahan --gambar-kelurahan` untuk menangkap enam pasang tampilan di direktori `ARKA_REVIEW_DIR`.

[Generator](../scripts/kelurahan.py) menghasilkan [data dunia](../geography/kelurahan.json) dan peta. Untuk membuat ulang, jalankan `python scripts/kelurahan.py` menggunakan Python 3.12, Shapely 2.2, SciPy 1.18, NumPy 2.5 dan Pillow 13. Berkas hasil sudah disertakan untuk pemain.

Jalankan `python scripts/check_kelurahan.py` untuk memeriksa luas, bidang bangunan dan pekarangan, celah antarpersil dan konektivitas jalur warga. Koordinat tapak dan pekarangan memakai lima angka desimal dalam meter. Permukaan dasar menerus di bawah sambungan dan tepi jalan diperlebar 18 mm.

Jalankan `pwsh -File scripts/verify.ps1 -Godot <Godot-4.8-.NET> -KelurahanOnly` untuk memeriksa titik kedatangan, jumlah penduduk, keberadaan warga dan lintasan tengah Gang Pasar di Godot.
