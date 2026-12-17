# AnC · Kelurahan Kali Anyar

Kali Anyar adalah kelurahan fiktif di Jakarta dalam Act I. Denah ini mengambil skala Kampung Melayu dan pola permukiman tepi Ciliwung di Kebon Pala dan Kampung Pulo. Nama jalan, letak rumah, bentuk meander, dua jembatan, dan pembagian wilayah dirancang untuk AnC.

![Peta Kali Anyar](../assets/kali-anyar.png)

## Menyusuri kampung

Mulai di Pasar Sore. Ikuti jalan beraspal ke timur menuju jalan raya atau belok ke gang sempit di barat untuk turun ke kali. Tekan **M** untuk melihat posisi. Warna jingga menandai usaha dan fasilitas, warna hitam menunjukkan aspal, dan garis krem menunjukkan gang. **Tab** berpindah ke penanda berikutnya sesuai urutan berikut, lalu ke kedua jembatan.

1. Pasar Sore
2. Kantor kelurahan
3. Musala
4. SD negeri
5. Pos RW
6. Puskesmas
7. Balai warga
8. Apotek
9. Rumah baca

Gunakan **WASD** untuk berjalan, **Shift** untuk berlari, **E** untuk membuka atau menutup pintu yang bisa diakses, **V** untuk berganti kamera, dan **F3** untuk kembali ke klinik. Di kamera orang pertama, **Esc** melepas penunjuk tetikus dan klik kiri menangkapnya kembali.

## Dasar rancangan

- [Pemkot Jakarta Timur, Geografi Kampung Melayu](https://timur.jakarta.go.id/kelurahan/kampung-melayu/geografi) memberikan acuan 47,83 ha, 9 RW, 106 RT, 10.408 KK dan 31.317 jiwa. Sungai menjadi batas barat. Dalam gim, kelurahan utama berada di timur kali. Permukiman tambahan di seberang sungai berada di luar luas dan hitungan penduduk tersebut.
- [Kajian lingkungan Kampung Pulo](https://journal.gioarchitect.co.id/index.php/localengineering/article/download/72/version/104/70/412) menjelaskan hubungan antara dataran rendah, sempadan kali dan koridor Jatinegara Barat. Di Kali Anyar, jalur besar di sisi timur melayani permukiman yang turun sekitar 5,6 m menuju air. Angka ketinggian ini merupakan keputusan desain.
- [Liputan Kebon Pala, Kompas](https://megapolitan.kompas.com/read/2026/03/05/17083521/tiga-dekade-diterjang-banjir-warga-kebon-pala-bertahan-dengan-rumah) memberi konteks adaptasi permukiman yang kerap terkena banjir.

## Isi dunia

Generator membentuk koridor aspal terlebih dahulu. Gang yang lebih kecil memotong blok mengikuti sumbu setempat, membelok, dan berakhir pada sisi jalan lain. Pembagian persil mengikuti muka jalan. Sisa sudut lahan diberi tanaman. Panjang garis tengah dalam keseluruhan peta sekitar 18,03 km aspal dan 37,34 km jalan setapak. Jembatan dimodelkan tersendiri.

Angka kependudukan merupakan alokasi rumah tangga fiktif pada persil. Warga yang terlihat memakai 54 karakter aktif di sekitar pemain dengan model yang digunakan ulang. Dunia memuat 13.768 bangunan di kedua sisi sungai. Gerai, tempat tinggal, dan fasilitas memakai komponen berulang. Ruang lantai dasar tersedia pada bangunan yang cukup lebar. Lantai atas, balkon, dan panggung di luar pagar kali merupakan bagian visual. Perdagangan, layanan publik dan jaringan banjir lama belum disimulasikan di seluruh kelurahan.

## Berkas pengembangan

Jalankan Godot 4.8 .NET dengan `-- --kelurahan` atau `-- --kampung`. Versi kampung sebelumnya tetap dapat dibuka dengan `-- --kampung --kampung-lama`. Gunakan `-- --kelurahan --cek-kelurahan` untuk memuat tempat kunjungan dan `-- --kelurahan --gambar-kelurahan` untuk menangkap lima pasang tampilan di direktori `ARKA_REVIEW_DIR`.

[Generator](../scripts/kelurahan.py) menghasilkan [data dunia](../geography/kelurahan.json) dan peta. Untuk membuat ulang, jalankan `python scripts/kelurahan.py` menggunakan Python 3.12, Shapely 2.2, SciPy 1.18, NumPy 2.5 dan Pillow 13. Berkas hasil sudah disertakan untuk pemain.
