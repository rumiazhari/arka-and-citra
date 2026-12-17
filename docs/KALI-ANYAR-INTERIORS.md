# Kali Anyar · Dari gang ke dalam rumah

Jalankan `-- --kelurahan`. Dekati pintu sampai nama pintu muncul di layar. Tekan **E** untuk membuka, melangkah masuk dengan **WASD**, lalu tekan **E** lagi untuk menutup. Pintu depan, kamar, tirai, WC dan bilik periksa dapat dioperasikan dari kedua sisi. Mundur selangkah jika badan masih di ambang.

Naik dari kaki tangga dan turun dari ujung bordes yang terbuka. Tekan **V** di dalam rumah untuk berganti antara potongan isometrik dan pandangan orang pertama. Potongan menyingkirkan bangunan sekitar yang menutup pandangan, menyisakan sekat rendah dan memperlihatkan lantai tujuan saat menapaki tangga.

## Tujuh pasang tampilan

Cuplikan langsung Godot 4.8 .NET di Linux, Vulkan Forward+ (Mesa llvmpipe), kualitas Low, 1056 × 672, kondisi kering. Pintu dalam dibuka untuk memperlihatkan jalur. Kamera isometrik dibingkai ulang sesuai luas bangunan. Pilih gambar untuk melihat ukuran penuh.

| Lokasi dan kunci persil | Potongan isometrik | Orang pertama |
| --- | --- | --- |
| **Petak 910218** · 17,5 m² untuk dua orang. Tirai memisahkan kasur dari kompor dan bak cuci. | ![Petak pada persil menyudut](qa/kali-anyar/interiors/petak-iso.png) | ![Kasur di balik tirai](qa/kali-anyar/interiors/petak-fp.png) |
| **Bantaran 203634, bawah** · Ruang keluarga berlantai keramik, dapur, WC dan tangga tepi. | ![Letak tangga terhadap pintu depan](qa/kali-anyar/interiors/bantaran-1-iso.png) | ![Tangga dan bukaan pelat](qa/kali-anyar/interiors/bantaran-1-fp.png) |
| **Bantaran 203634, atas** · Lima penghuni, dua KK. Kedua kamar membuka ke ruang bersama. | ![Jalur dari bordes ke dua kamar](qa/kali-anyar/interiors/bantaran-2-iso.png) | ![Dipan susun di balik sekat](qa/kali-anyar/interiors/bantaran-2-fp.png) |
| **Warung 760782, bawah** · Rak dagangan menghadap jalur pelanggan. Area servis berada di belakang. | ![Rak, dapur dan tangga](qa/kali-anyar/interiors/warung-iso.png) | ![Rak dari ruang dagang](qa/kali-anyar/interiors/warung-fp.png) |
| **Warung 760782, atas** · Kamar dan meja keluarga terpisah dari pembeli. | ![Hunian di atas warung](qa/kali-anyar/interiors/warung-atas-iso.png) | ![Bordes menuju kamar](qa/kali-anyar/interiors/warung-atas-fp.png) |
| **Musala 181906** · Motif sajadah mengikuti kiblat sekitar 295° dari utara. Tempat wudu bersekat. | ![Sajadah dan tempat wudu](qa/kali-anyar/interiors/musala-iso.png) | ![Akses bilik wudu](qa/kali-anyar/interiors/musala-fp.png) |
| **Puskesmas 661965** · Meja pendaftaran, bangku tunggu dan bilik periksa. | ![Jalur pasien dan bangku tunggu](qa/kali-anyar/interiors/puskesmas-iso.png) | ![Meja periksa](qa/kali-anyar/interiors/puskesmas-fp.png) |

## Pembentukan dan masa hidup denah

- Data berasal dari pasangan `homes` dan `register` di `geography/kelurahan.json`. Jika segmen muka terlalu pendek, pintu digeser atau urutan titik dimulai dari tepi lain yang bisa didekati. Bentuk persil tetap. Lebar bersih pintu depan 0,82–1,08 m.
- `KotaPlan` dan `KotaZones` mencoba orientasi fasad dan sisi poligon pada kisi 20 cm. Jarak sel terhadap seluruh tepi membatasi penempatan. Setiap penambahan ruang menguji ulang keterhubungan dari pintu atau bordes ke semua titik pendekatan dengan jalur sekitar 80 cm. Tangga memakai lubang pelat yang sama di semua lantai. Di persil paling sempit, bentang mendatar tangga dapat memendek hingga 1,6 m sehingga lebih curam.
- Jumlah KK, jiwa, lantai, luas dan fungsi menentukan kamar, dipan susun, ruang kerja dan zona layanan. Kunci, RT dan RW menentukan variasi arah dan warna. Rumah dekat kali memakai keramik biru kehijauan di bawah dan menempatkan tempat tidur di atas jika bertingkat. Pada petak terkecil, tikar depan merangkap tempat duduk dan kasur disimpan terlipat. Jika WC pribadi menghalangi jalur, penghuni memakai bak cuci dan HUD menandai **MCK bersama** sesuai RT/RW. Penanda ini tidak menetapkan alamat MCK baru.
- `KotaAccess` menguji kapsul berjari-jari 29 cm dalam langkah maksimal 7,5 cm. `KotaRooms`, `KotaFixtures` dan `KotaBusiness` membentuk satu interior saat pemain membuka pintu. Menutup dari dalam mempertahankan interior. Menutup dari luar, berjalan lebih dari 4 m dari pintu setelah keluar atau berpindah lokasi melepaskan interior. Kunjungan berikutnya membangun ulang denah yang sama.
- Peta PBR memakai material bersama dengan `rainfall = 0` di dalam, termasuk saat `--wet`. Lampu ruang keluarga berwarna hangat, area kerja memakai cahaya putih. Kaca jendela dalam menggunakan panel berwarna dan kisi.

## Mengulangi pemeriksaan

Gunakan Godot 4.8 stable .NET dari akar repositori. Di PowerShell, arahkan `$Godot` ke executable konsol Godot.

```powershell
dotnet build
./scripts/verify.ps1 -Godot $Godot -KelurahanOnly
& $Godot --headless --quit-after 3 -- --kelurahan --cek-kelurahan --first-person --wet --quality=low
& $Godot --headless --quit-after 2 -- --kelurahan --audit-interiors
$env:ARKA_REVIEW_DIR = (Resolve-Path docs/qa/kali-anyar/interiors).Path
& $Godot --rendering-method forward_plus --resolution 1056x672 -- --kelurahan --gambar-interior --still --quality=low
```

`--cek-kelurahan` menjalankan masukan E dan V, kolisi, lintasan antarruang, tangga dua arah, kembali ke gang, kunjungan ulang dan pelepasan interior. Sampel mencakup delapan rumah, seluruh 13 jenis usaha dan sembilan fasilitas. Persil 327267 menguji sisi awal yang pendek, 169415 rumah satu lantai untuk tujuh jiwa, 507877 rumah tiga lantai dan 822535 kontrakan sempit.

`--audit-interiors` memeriksa denah semua persil tanpa membangun seluruh mesh sekaligus. Pemeriksaan mencakup akses dari 42 cm di luar pintu, simpul rute, benturan antarbidang yang dicadangkan, batas poligon, pintu sekat, tangga, dapur, fungsi usaha dan kamar terpisah untuk keluarga berbeda. Audit geometri menggunakan bidang penempatan bersama untuk setiap rak atau kelompok perabot. Pemeriksaan visual menggunakan tujuh pasangan di atas.

### Hasil pada data Kali Anyar

| Pemeriksaan | Hasil |
| --- | --- |
| Denah dan akses | 13.510 persil, 0 kegagalan, termasuk 7.327 bangunan bertingkat |
| Hunian multi-KK | 133 persil dengan minimal dua kamar di atas |
| Sanitasi rumah dan usaha | 12.079 WC pribadi dan 1.422 pengguna MCK bersama. Satu persil pengguna MCK berluas sedikitnya 18 m² namun bentuknya membatasi ruang servis. |
| Petak paling padat | 29 memakai tikar pintu masuk sebagai tempat duduk, 5 menyimpan kasur gulung di rak atas |
| Uji jalan kaki Low saat hujan | 30 bangunan, 26 lintasan tangga, 45 pintu dalam. Semua rute kembali ke gang. |
