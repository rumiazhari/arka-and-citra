# Gang, pelataran, dan bahu pasar di Kali Anyar

Rujuk [dokumentasi asli gang RW 07](https://e-journal.trisakti.ac.id/index.php/kearifan/article/view/20981), [ruang komunal Kalianyar](https://e-journal.trisakti.ac.id/index.php/kearifan/article/view/20983), dan [papan referensi proyek](KALI-ANYAR-JAKARTA-REFERENSI.md). Kali Anyar di game fiktif. Bentuk ruang dipelajari, bukan menyalin rumah atau identitas warga.

| Rujukan | Keputusan yang bisa dialami pemain |
|---|---|
| RW07 #01, #03: gang beton melewati saluran tertutup; ada perbedaan tinggi bidang | Tengah gang tetap kering/terbuka. Tutup beton bersambung hanya pada satu sisi, memiliki sambungan, segmen cor baru dan mulut saluran. Titik air cuci bisa basah saat permukaan lain kering. |
| RW07 #05 dan #08: kantong kerja/berpapasan berubah lebar dan terang dari satu titik ke titik berikut | Pelataran membuka ke *halaman yang benar-benar ada* di survei, bukan memotong dinding. Pengukuran memakai tubuh pemain dari jalan masuk dan keluar lagi. |
| RW07 #06: bangku panjang berlapis ubin di satu dinding, bukan deret kursi lepas di jalur | Bangku di atas kaki pasangan, sisi depan tetap bisa dicapai; yang sempit memakai ambang semen atau dek papan servis yang rendah. Tinggi pijakan mengikuti mesh tempat pemain berdiri. |
| Muka rumah/usaha dan pengamatan pasar (termasuk pembanding Jakarta) | Jalur rumah–pasar tidak lagi menjadi lorong aspal dengan lebar visual konstan. Muka bangunan yang benar-benar menghadap jalan menghasilkan bahu bertahap, akses rendah di depan pintu, dan kipas bata untuk bongkar-muat. Ini interpretasi desain, bukan klaim trotoar identik di Tambora. |

**Kesalahan yang ditemukan melalui pengujian.** Sebuah halaman yang menyinggung jalan tetapi tidak muat cakram pemain dikeluarkan. Potongan awal juga menimpa beberapa lokasi aktivitas; sekarang semua halaman sosial terdaftar dikesampingkan sejak proses penempatan. RT ditentukan oleh persil terdekat yang sebenarnya (termasuk RW0 di seberang), bukan selalu rumah terdaftar yang mungkin berada di seberang sungai. Pada versi kandidat awal, lima platform dangkal membuat posisi kaki terlalu dekat dinding; bentuk/posisi direvisi dan uji kedalaman bagian dalam tetap dipertahankan. Profil bahu pasar juga disesuaikan agar tubuh dapat mencapai tengah bidang, bukan sekadar ujung aspalnya.

## Dari bak ke saluran, bukan genangan acak

Setelah semua halaman terukur lolos pemeriksaan persil/jalan, sumber air memberi titik buangan aktual dalam koordinat dunia. Sambungan tutup sempit memanjang dari buangan sampai bibir saluran pada sisi gang yang sama; segmen yang melewati persil tetangga sengaja tidak ditampilkan. Dalam perakitan ini semua 16 sambungan muat di lahan aslinya (sekitar 0,66–1,95 m). Delapan keran yang benar-benar aktif membasahi nat lokal bahkan pada cuaca kering; delapan sisanya hanya merespons hujan. Dua bukaan jembatan lama tidak diasumsikan mengalir.

Pada 233 halaman bertarget yang memiliki prop lama, 23 posisi awal sudah aman. 151 pot/tumpukan/drum dipindah **dalam persil yang sama** agar tidak menutupi pelataran kerja, bangku atau jalur tubuh. Di 59 tempat tidak ada posisi aman sehingga benda generik lama tidak digambar di sana. Ini tidak menghapus furnitur fungsional di rumah/warung maupun mengisi jalan demi mengejar jumlah benda.

## Jalankan ulang

Alat bake: Python 3, NumPy dan Shapely 2.1+; data keluaran JSON sudah disimpan sebagai *embedded resources* .NET. Tidak perlu Python atau koneksi internet saat bermain.

```sh
python scripts/build_ka_streetworks.py
python scripts/build_ka_thresholds.py
python scripts/build_ka_shoulders.py
python scripts/check_ka_streetworks.py
python scripts/check_ka_thresholds.py
```

Jalankan per perintah di build Godot .NET yang telah diimpor. Tes *sample* pelataran menguji sembilan RW dan landmark; opsi penuh menelusuri semuanya.

```sh
Godot --headless -- --kelurahan --cek-pelataran-v2 --semua-pelataran --first-person --wet --quality=low
Godot --headless -- --kelurahan --cek-ambang-v2 --first-person --wet --quality=low
Godot --headless -- --kelurahan --cek-bahu-v2 --semua-bahu --first-person --wet --quality=low
```

Setiap lokasi tes dimulai dari jalan, tetapi masuk–keluarnya menggunakan gerak karakter asli dan benturan bangunan sekitar. Ini berbeda dari uji rute kelurahan yang berjalan berkesinambungan. Bandingkan gambar *kelokan-gang*, *fasad-dari-gang*, dan *gang-ke-pasar* dari kamera yang sama; jumlah objek/lulus tes tidak menjamin kualitas visual.
