# Kali Anyar: ruang belakang kampung dari tepi air

**Sebelumnya:** satu modul papan setiap lima meter, di kedua tepi sepanjang 850 m; urutan tujuh modul diulang, tidak peduli rumah, tikungan, atau tujuan jembatan. Sekarang setiap bagian berawal/berakhir pada perubahan persil terdekat yang tersurvei. Peta rumah, tinggi sungai, pengaman jalan inspeksi dan kedua jembatan tidak dipindah. Ini desain fiktif untuk game, bukan rekonstruksi rumah pribadi.

| Lihat dari sisi sungai | Apa yang secara fisik diganti |
| --- | --- |
| [#35 — Kampung Melayu](https://commons.wikimedia.org/wiki/File:Rumah_Di_Bantaran_Kali_Ciliwung_-_panoramio.jpg) dan [#37 — kanal dekat Kota](https://commons.wikimedia.org/wiki/File:Slum_area_along_a_canal_in_Jakarta_%286788717528%29.jpg) | Deret panjang/bidang terlindung di satu sisi tidak otomatis muncul di seberang. Panjang, ketinggian, dan kedalaman bidang mengikuti rumah tetangga yang sebenarnya, bukan lemparan acak pada grid lima meter. |
| [#39 — tepi miring dekat RSCM](https://commons.wikimedia.org/wiki/File:Ciliwung_100303-0435_jkt.jpg) dan [#40 — Cipinang Timur](https://commons.wikimedia.org/wiki/File:Jakarta_slumhome_2.jpg) | Talud berbatu miring, bibir basah dan sela tanaman memutus kelompok panggung. Pada bagian panggung, tiang dan pengaku benar-benar menyambung dengan balok penyangga; air dan bayangan terlihat di sela kaki. |
| [#42–44 — dokumentasi Bukit Duri oleh Henri Ismail](https://www.insideindonesia.org/archive/articles/down-by-the-riverside-kali-ciliwung) | Pekerjaan sehari-hari dibaca dari hubungan ruang dan benda. Di depan usaha laundry selatan, bak di atas penyangga menghadap jemuran berlipat dengan penjepit dan tangki tertutup. Tidak ada pembuangan yang digambar langsung ke kali. Di utara, rak beras bertudung seng menahan karung di atas permukaan kering. Foto-foto digunakan sebagai pembanding Jakarta, bukan foto RW07 Kalianyar itu sendiri. |

**Yang dapat dilihat:** 315 *bentang tepi* sepanjang total 1.451,5 m di dua sisi, bukan 315 rumah atau ruangan baru. 95 area kerja, 81 talud, 67 teras, 35 sela tanaman, 17 area cuci/jemur, 12 area simpan dan 8 dapur. Banyak yang merupakan bagian belakang ruang privat di seberang pagar. Keduanya paling jelas dibedakan dari jembatan pemain yang sebenarnya. Sebagian pola bangunan tetap bersifat prosedural; foto berlisensi dan piksel sumber tidak dimasukkan ke aset game.

**Dua alamat fiktif yang diperiksa:** bengkel bongkar di bentang hulu persil 578346 melayani toko beras 254811 di sebelahnya. Muka toko beras sendiri jatuh di koridor jembatan sehingga bukan di situ bangunan tambahan diletakkan. Di selatan, bentang cuci mengikuti persil laundry 547145. Pelataran kerja di sisi darat dibuat oleh sistem ruang publik dan tidak ditimpa.

**Bukti dan batasan:** GIS memeriksa pemilik terdekat di lima titik tiap bentang, tumpang-tindih, ruang air dan jarak bebas jembatan. Uji Godot menempuh 6 penyeberangan badan pemain (dua jembatan × tiga garis) dan mengecek batas air untuk semua bentang. Saat audit, 589.962 vertex permukaan akhir dibandingkan dengan tikungan sungai aktual dan lebar jembatan, bukan cuma posisi pusat objek. Pada iterasi awal, 36 vertex daun melewati batas sisi darat di sebuah meander walau titik tanamnya benar. Daunnya sekarang mengikuti garis air; kriteria kelulusan tidak dilonggarkan. Ini tes geometri dan lintasan, **bukan** simulasi banjir, mutu air, permainan di atas panggung privat, ataupun pengukuran FPS.

```sh
python scripts/build_ka_bankrooms.py
python scripts/check_ka_bankrooms.py
Godot --headless -- --kelurahan --cek-tepi-v2 --first-person --wet --quality=low
Godot --headless -- --kelurahan --cek-kamera-tepi-v2 --first-person --still --wet --quality=low
# Render PNG asli, hanya dengan display yang benar-benar merender:
Godot -- --kelurahan --gambar-tepi-v2 --first-person --still --wet --quality=low
```

Dua kamera: `utara-alur`, `selatan-jemur`. Keduanya diakses dengan berjalan dari sisi timur, FOV 68°, tinggi mata asli 1,562 m. Bandingkan dengan optik, mode cahaya/cuaca dan resolusi yang sama di build lama dan baru sebelum menyimpulkan kualitas rupa.
