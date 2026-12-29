# Kali Anyar · Dari gang ke dalam rumah

> **Riwayat.** Denah dan perabot di halaman ini sudah diganti. Lihat [Ruang dalam](KALI-ANYAR-RUANG-DALAM.md).

Lihat [ruang huni v2, sumber visual, dan empat rute bukti](KALI-ANYAR-RUANG-HUNI-V2.md).

Jalankan `-- --kelurahan`. Dekati pintu sampai nama pintu muncul di layar. Tekan **E** untuk membuka, melangkah masuk dengan **WASD**, lalu tekan **E** lagi untuk menutup. Pintu depan, kamar, tirai, WC dan bilik periksa dapat dioperasikan dari kedua sisi. Mundur selangkah jika badan masih di ambang.

Naik dari kaki tangga dan turun dari ujung bordes yang terbuka. Tekan **V** di dalam rumah untuk berganti antara potongan isometrik dan pandangan orang pertama. Potongan menyingkirkan bangunan sekitar yang menutup pandangan, menyisakan sekat rendah dan memperlihatkan lantai tujuan saat menapaki tangga.

## Tujuh pasang tampilan

Cuplikan langsung Godot 4.8 .NET di Linux, Vulkan Forward+ (Mesa llvmpipe), kualitas Low, 1056 × 672, kondisi kering. Pintu dalam dibuka untuk memperlihatkan jalur. Kamera isometrik dibingkai ulang sesuai luas bangunan. Pilih gambar untuk melihat ukuran penuh.

| Lokasi dan kunci persil | Potongan isometrik | Orang pertama |
| --- | --- | --- |
| **Petak 511549** · Persegi panjang, 17,5 m² untuk dua orang. Tirai di pintu kamar, dapur terbuka dan WC di sudut lain. | ![Kamar dan WC menempel dinding luar](qa/kali-anyar/interiors/petak-iso.png) | ![Tirai dan pintu WC](qa/kali-anyar/interiors/petak-fp.png) |
| **Bantaran 456705, bawah** · Bentuk L, 54,1 m². Tangga menempel dinding samping. Dapur dan WC menempati ujung belakang. | ![Tangga dan sayap servis](qa/kali-anyar/interiors/bantaran-1-iso.png) | ![Tangga, bukaan pelat dan plafon pucat](qa/kali-anyar/interiors/bantaran-1-fp.png) |
| **Bantaran 456705, atas** · Dua KK, tujuh penghuni. Kedua kamar berpintu sendiri ke ruang bersama. | ![Bordes dan dua kamar](qa/kali-anyar/interiors/bantaran-2-iso.png) | ![Dipan susun di balik sekat kayu](qa/kali-anyar/interiors/bantaran-2-fp.png) |
| **Warung 94588, bawah** · Bentuk L, 44,0 m². Etalase dan meja pelanggan terpisah dari tangga. WC di ujung sayap. | ![Letak meja, tangga dan ruang servis](qa/kali-anyar/interiors/warung-iso.png) | ![Kasir, kaleng dan rentengan saset](qa/kali-anyar/interiors/warung-fp.png) |
| **Warung 94588, atas** · Kamar di sayap belakang. Dari bordes, penghuni melewati ruang keluarga menuju kamar. | ![Hunian di atas toko](qa/kali-anyar/interiors/warung-atas-iso.png) | ![Pertemuan sekat dengan plafon](qa/kali-anyar/interiors/warung-atas-fp.png) |
| **Musala 640844** · Bentuk T, 74,4 m². Tempat wudu di sayap belakang. Motif sajadah mengikuti kiblat sekitar 295° dari utara. | ![Tangga tepi dan tempat wudu](qa/kali-anyar/interiors/musala-iso.png) | ![Sekat tempat wudu setinggi plafon](qa/kali-anyar/interiors/musala-fp.png) |
| **Puskesmas 531444** · Bentuk T, 72,2 m². Tanda medis dan rel tirai ikut hilang saat dinding dipotong. | ![Pendaftaran, bangku tunggu dan ruang periksa](qa/kali-anyar/interiors/puskesmas-iso.png) | ![Meja dokter, tirai dan meja periksa berangka logam](qa/kali-anyar/interiors/puskesmas-fp.png) |

## Dari tepi gang ke kamar

[Generator deret](../scripts/kali_rows.py) mengikuti arah tepi jalan pada setiap blok. Dua titik pertama tapak menentukan fasad dan titik tengah pintu. Baris rumah rapat memakai sambungan sekitar 12 mm. Bila ada lahan di belakang, satu sayap dapat meneruskan sisi kiri, kanan, atau tengah. Bidang miring di tikungan masuk ke `yards`. Luas pada tabel adalah luas tapak.

`KotaZones` membagi badan bangunan dan sayap pada sumbu fasad. Pada petak memanjang, kamar dan WC dapat berbagi lorong samping. Rumah lebar dapat membuka beberapa kamar ke ruang tengah. Sayap dapat menjadi kamar, WC, tempat wudu atau ruang periksa. Dapur terbuka memakai meja kerja dan bak cuci. Setiap ruang tertutup memakai dinding luar yang sudah ada, dengan sekat dan ambang atas setinggi plafon. Bidang di sisi tempat tidur menyisakan sedikitnya 90 cm untuk berdiri.

`KotaPlan` memakai kisi 20 cm untuk perabot dan pemeriksaan rute. Batas ruang mengikuti ukuran tapak. Seluruh bentang tangga selebar 1,02 m dicadangkan sebelum perabot ditempatkan. Di rumah dangkal tangga mengikuti dinding belakang. Lantai dan plafon di bawahnya dipotong pada lubang tangga yang sama. Saat berdiri dalam tampilan potongan, tinggi visual tangga diperkecil dan hanya lantai aktif yang terlihat. Saat naik atau turun, kedua lantai dan tinggi tangga asli ditampilkan.

`KotaRooms` memisahkan keramik lantai dan plester halus di sisi bawah pelat. Permukaan dalam menggunakan `rainfall = 0` sepanjang waktu, termasuk saat `--wet`. Dinding, tanda medis, rel tirai dan lampu plafon ada pada kelompok tampilan utuh. `KotaBusiness` membedakan perlengkapan tiap jenis usaha, misalnya karung terbuka di toko beras dan etalase berkaca di warung.

`KotaAccess` menguji kapsul berjari-jari 29 cm dengan langkah maksimal 7,5 cm. Membuka pintu memuat satu interior. Menutup dari dalam mempertahankannya. Menutup dari luar, menjauh lebih dari 4 m setelah keluar atau berpindah lokasi melepaskannya. Kunjungan berikutnya membentuk denah yang sama.

## Hasil verifikasi

| Pemeriksaan | Hasil |
| --- | --- |
| Tapak | 10.324 persegi panjang, 2.685 L dan 501 T. Tidak ada tapak bertumpuk. |
| Jalan dan lahan | 10.721 simpul terhubung, 100 gang buntu, dua jembatan, 18.796 bidang pekarangan. Sisa sambungan terbesar 0,0384 m². |
| Audit denah dan akses | 13.510 persil, **0 kegagalan**, termasuk 4.439 bangunan bertingkat dan sembilan fasilitas publik |
| Hunian multi-KK | 418 persil dengan sedikitnya dua kamar di atas |
| Sanitasi rumah dan usaha | 11.506 WC pribadi dan 1.995 persil dengan penanda MCK bersama, termasuk 582 dengan luas tapak minimal 18 m² |
| Ruang tidur | 9.746 kamar berpintu dan 3.919 kamar bertirai. Sebanyak 1.157 persil memakai kasur lipat di lantai terakhir, termasuk 74 bangunan bertingkat. |
| Ruang duduk | 66 persil memakai tikar pintu masuk sebagai tempat duduk |
| Uji jalan kaki Low saat hujan | 30 bangunan, 26 lintasan tangga, 41 pintu dalam, seluruh rute kembali ke gang. Semua 12 titik kunjungan lulus. |

Jika WC akan menghalangi akses, HUD menandai **MCK bersama** menurut RT/RW. Penanda ini tidak menetapkan alamat MCK baru. Pada ruang sempit yang tidak muat kamar utuh, kasur lipat menempati ruang bersama.

## Mengulangi pemeriksaan

Gunakan Godot 4.8 stable .NET dari akar repositori. Di PowerShell, arahkan `$Godot` ke executable konsol Godot.

```powershell
python scripts/kelurahan.py
python scripts/check_kelurahan.py
dotnet build
./scripts/verify.ps1 -Godot $Godot -KelurahanOnly
& $Godot --headless --quit-after 3 -- --kelurahan --cek-kelurahan --first-person --wet --quality=low
& $Godot --headless --quit-after 2 -- --kelurahan --audit-interiors
$env:ARKA_REVIEW_DIR = (Resolve-Path docs/qa/kali-anyar/interiors).Path
& $Godot --rendering-method forward_plus --resolution 1056x672 -- --kelurahan --gambar-interior --still --quality=low
```

`--audit-interiors` membentuk denah semua persil dan memeriksa orientasi pintu, ambang dari kedua sisi, jalur ke semua titik pendekatan, sambungan ke dinding luar, ruang berdiri, benturan antarzona, tangga, dapur, usaha dan kamar kontrakan. Pemeriksaan menggunakan bidang penempatan setiap kelompok perabot. Mesh lengkap dimuat per kunjungan.

`--cek-kelurahan` menguji tombol E dan V, rute jalan kaki, plafon, penanda medis, potongan tangga, bahan kering saat hujan, kembali ke gang dan pemuatan ulang. Sampel mencakup delapan rumah, 13 jenis usaha dan sembilan fasilitas, termasuk rumah tiga lantai 654709 dan kontrakan berbentuk T 232206.
