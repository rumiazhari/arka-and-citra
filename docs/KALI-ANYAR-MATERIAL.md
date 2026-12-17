# Kali Anyar · tinta dan relief

Buka kelurahan dengan **F3** dari klinik. Tekan **V** untuk melihat permukaan dari dekat. Dari Pasar Sore, lewat di bawah gapura ke arah barat. Belok kanan di papan **Gang Buntu** untuk melihat pertemuan aspal, konblok dan dinding bata di Gang Pasar. Peta **M** menandai gang ini dengan nomor **12**.

## Kali Anyar saat kering dan saat hujan

Kamera, posisi warga dan arah matahari sama pada setiap pasangan. Klik gambar untuk melihat PNG 1200 × 720. Perhatikan pantulan di sela konblok, warna kayu gerobak dan lipatan terpal, lalu lihat garis aliran karat di bawah atap seng.

| Lokasi | Kering | Hujan (`--wet`) |
| --- | --- | --- |
| Aspal dekat pasar | [![Aspal dekat pasar, kering](qa/kali-anyar/ink/aspal.png)](qa/kali-anyar/ink/aspal.png) | [![Aspal dekat pasar, hujan](qa/kali-anyar/ink/aspal-wet.png)](qa/kali-anyar/ink/aspal-wet.png) |
| Konblok Gang Pasar | [![Konblok Gang Pasar, kering](qa/kali-anyar/ink/konblok.png)](qa/kali-anyar/ink/konblok.png) | [![Konblok Gang Pasar, hujan](qa/kali-anyar/ink/konblok-wet.png)](qa/kali-anyar/ink/konblok-wet.png) |
| Lapak Pasar Sore | [![Lapak Pasar Sore, kering](qa/kali-anyar/ink/pasar.png)](qa/kali-anyar/ink/pasar.png) | [![Lapak Pasar Sore, hujan](qa/kali-anyar/ink/pasar-wet.png)](qa/kali-anyar/ink/pasar-wet.png) |
| Bata retak | [![Bata retak, kering](qa/kali-anyar/ink/bata.png)](qa/kali-anyar/ink/bata.png) | [![Bata retak, hujan](qa/kali-anyar/ink/bata-wet.png)](qa/kali-anyar/ink/bata-wet.png) |
| Atap seng | [![Atap seng, kering](qa/kali-anyar/ink/seng.png)](qa/kali-anyar/ink/seng.png) | [![Atap seng, hujan](qa/kali-anyar/ink/seng-wet.png)](qa/kali-anyar/ink/seng-wet.png) |
| Genteng | [![Genteng, kering](qa/kali-anyar/ink/atap.png)](qa/kali-anyar/ink/atap.png) | [![Genteng, hujan](qa/kali-anyar/ink/atap-wet.png)](qa/kali-anyar/ink/atap-wet.png) |

## Dinding bata dari kamera yang sama

Perhatikan tepi bata yang dekat dengan kamera dan garis nat di sebelah kanan. Pada gambar pertama, sebagian dinding dalam nat tertutup oleh sisi bata di depannya. Gambar kedua tetap memakai normal map. Hanya POM bata yang dimatikan.

**POM dan normal map**

![Bata dengan POM](qa/kali-anyar/ink/bata.png)

**Normal map tanpa POM bata**

![Bata tanpa POM](qa/kali-anyar/ink/bata-normal.png)

## Cara kerja

Setiap bahan memakai dua tekstur WebP lossless dengan mipmap. [Generator](../scripts/kali_ink.py) membuat pigmentasi, pola arsiran, pecahan, retak dan relief dari bidang yang sama. [Daftar bahan](../assets/kali-ink/surfaces.json) menyimpan ukuran satu pengulangan dalam meter, kedalaman dalam milimeter, kekasaran dasar saat kering dan kadar logam.

| Tekstur | RGB | Alfa |
| --- | --- | --- |
| `*-paint.webp` | Albedo sRGB, termasuk guratan tinta | Tinggi linear, putih paling tinggi |
| `*-relief.webp` | R dan G untuk normal X dan Y, B untuk AO | Roughness linear |

[Shader permukaan](../assets/kali-ink.gdshader) membangun kembali normal Z dan mengarahkan normal ke bidang permukaan. Pencahayaan Godot memakai diffuse Burley dan specular GGX. Warna tiap bagian bangunan dan noda berskala besar dalam koordinat dunia memecah pengulangan. Pada seng dan besi, karat menurunkan kadar logam. Pada plester, dua skala tekstur dipadukan dengan mask dalam koordinat dunia, termasuk saat menelusuri tinggi. Goresan pendek dikelompokkan di tepi retakan dan cekungan AO. Lis keramik memakai jarak dalam meter di sepanjang sisi dan bevel. Sumbu V atap mengarah menuruni bidang, mengikuti alur seng dan tumpang tindih genteng.

Kali Anyar menggabungkan warna ambient biru-abu dengan cahaya langit dan sedikit pantulan warna dari belahan atas. Komponen ini tetap aktif ketika preset Low mematikan SSIL. Pada `--wet`, tutupan awan naik dari 0,42 ke 0,77 kecuali `--weather` ditentukan langsung. Arah matahari tetap sama.

Saat hujan, bahan berpori menyerap lebih banyak cahaya. Dinding memiliki jejak aliran vertikal. Pada aspal dan konblok, tinggi halus dan tinggi lokal dibandingkan dengan muka air yang bervariasi dalam koordinat dunia. Di genangan, normal mendekati normal bidang jalan dan roughness turun ke 0,052. Bagian yang lebih tinggi tetap menunjukkan relief. Preset Low memakai refleksi langit dan cahaya GGX. SSR hanya aktif pada Ultra.

Pada bata, plester, beton, aspal, konblok, seng dan genteng, POM menelusuri 10–24 lapisan sesuai sudut pandang. Efek penuh hingga 11 m, memudar hingga 23 m, lalu hanya normal map yang membentuk relief. Kamera ortografis memakai ukuran pandangan sebagai jarak ekuivalen. POM tidak mengubah siluet geometris atau tabrakan.

[Kontur](../assets/kali-contours.gdshader) memakai kedalaman linear dan normal layar pada Forward+. Untuk kamera perspektif, shader menghitung kelengkungan dari kebalikan kedalaman agar jalan datar di kejauhan tidak tertutup pita hitam. Perubahan normal harus disertai perubahan bidang kedalaman agar serat dan pori tidak berubah menjadi garis tebal. Pada renderer yang tidak menyediakan buffer normal, kontur memakai kedalaman saja. Penggantian bahan dibatasi pada lingkungan Kali Anyar. Karakter, teks, langit, klinik dan kampung lama mempertahankan bahan masing-masing.

## Reproduksi

Cuplikan PNG 1200 × 720 di atas diambil langsung dari Godot 4.8 .NET dengan Forward+, Vulkan, Mesa llvmpipe di Linux dan kualitas Low. Kamera dokumentasi tetap, warga diam dan antarmuka disembunyikan. Kamera atap berada di atas jalan.

1. Untuk membangun ulang sumber tekstur, gunakan Python dengan NumPy, SciPy dan Pillow, lalu jalankan `python scripts/kali_ink.py`. Berkas tekstur dan pengaturan impor sudah disertakan.
2. Jalankan `pwsh -File scripts/verify.ps1 -Godot <Godot-4.8-.NET> -KelurahanOnly` untuk mengimpor bahan dan memuat 12 titik di kelurahan.
3. Arahkan `ARKA_REVIEW_DIR` ke direktori keluaran yang sudah ada. Jalankan Godot dengan `--rendering-method forward_plus --rendering-driver vulkan --resolution 1200x720 -- --kelurahan --gambar-material --still --quality=low`.
4. Ulangi perintah yang sama dengan tambahan `--wet` sesudah pemisah `--`. Enam gambar hujan mendapat akhiran `-wet` agar kedua set bisa disimpan di direktori yang sama.
5. Jalankan `python -W error scripts/check_kali_ink.py <direktori-keluaran>` untuk memeriksa kanal, sebaran karat, relief genteng, kecocokan sudut kamera, perubahan permukaan basah serta perbedaan POM bata. CI menjalankan pemeriksaan ini pada PNG dan tekstur yang tersimpan di repositori.
