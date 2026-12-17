# Kali Anyar · tinta dan relief

Buka kelurahan dengan **F3** dari klinik. Tekan **V** untuk melihat permukaan dari dekat. Dari Pasar Sore, lewat di bawah gapura ke arah barat. Belok kanan di papan **Gang Buntu** untuk melihat pertemuan aspal, konblok dan dinding bata di Gang Pasar. Peta **M** menandai gang ini dengan nomor **12**.

## Dinding bata dari kamera yang sama

Perhatikan tepi bata yang dekat dengan kamera dan garis nat di sebelah kanan. Pada gambar pertama, sebagian dinding dalam nat tertutup oleh sisi bata di depannya. Gambar kedua tetap memakai normal map. Hanya POM bata yang dimatikan.

**POM dan normal map**

![Bata dengan POM](qa/kali-anyar/ink/bata.png)

**Normal map tanpa POM bata**

![Bata tanpa POM](qa/kali-anyar/ink/bata-normal.png)

## Jalan dan pasar

![Permukaan aspal di dekat pasar](qa/kali-anyar/ink/aspal.png)

![Konblok dan dinding gang](qa/kali-anyar/ink/konblok.png)

![Lapak, atap kain dan gerobak Pasar Sore](qa/kali-anyar/ink/pasar.png)

## Atap

![Seng bergelombang](qa/kali-anyar/ink/seng.png)

![Genteng, dak dan seng dari atas](qa/kali-anyar/ink/atap.png)

## Cara kerja

Setiap bahan memakai dua tekstur WebP lossless dengan mipmap. [Generator](../scripts/kali_ink.py) membuat pigmentasi, pola arsiran, pecahan, retak dan relief dari bidang yang sama. [Daftar bahan](../assets/kali-ink/surfaces.json) menyimpan ukuran satu pengulangan dalam meter, kedalaman dalam milimeter, kekasaran dasar saat kering dan kadar logam.

| Tekstur | RGB | Alfa |
| --- | --- | --- |
| `*-paint.webp` | Albedo sRGB, termasuk guratan tinta | Tinggi linear, putih paling tinggi |
| `*-relief.webp` | R dan G untuk normal X dan Y, B untuk AO | Roughness linear |

[Shader permukaan](../assets/kali-ink.gdshader) membangun kembali normal Z dan mengarahkan normal ke bidang permukaan. Pencahayaan Godot memakai diffuse Burley dan specular GGX. Warna tiap bagian bangunan dan noda berskala besar dalam koordinat dunia memecah pengulangan. Pada seng dan besi, karat menurunkan kadar logam. Gunakan `--wet` untuk melihat perubahan pantulan saat hujan.

Pada bata, plester, beton, aspal, konblok, seng dan genteng, POM menelusuri 10–24 lapisan sesuai sudut pandang. Efek penuh hingga 11 m, memudar hingga 23 m, lalu hanya normal map yang membentuk relief. Kamera ortografis memakai ukuran pandangan sebagai jarak ekuivalen. POM tidak mengubah siluet geometris atau tabrakan.

[Kontur](../assets/kali-contours.gdshader) memakai kedalaman linear dan normal layar pada Forward+. Perubahan normal harus disertai perubahan bidang kedalaman agar serat dan pori tidak berubah menjadi garis tebal. Pada renderer yang tidak menyediakan buffer normal, kontur memakai kedalaman saja. Penggantian bahan dibatasi pada lingkungan Kali Anyar. Karakter, teks, langit, klinik dan kampung lama mempertahankan bahan masing-masing.

## Reproduksi

Cuplikan PNG 1200 × 720 di atas diambil langsung dari Godot 4.8 .NET dengan Forward+, Vulkan, Mesa llvmpipe di Linux dan kualitas Low. Kamera dokumentasi tetap, warga diam dan antarmuka disembunyikan. Kamera atap berada di atas jalan.

1. Untuk membangun ulang sumber tekstur, gunakan Python dengan NumPy, SciPy dan Pillow, lalu jalankan `python scripts/kali_ink.py`. Berkas tekstur dan pengaturan impor sudah disertakan.
2. Jalankan `pwsh -File scripts/verify.ps1 -Godot <Godot-4.8-.NET> -KelurahanOnly` untuk mengimpor bahan dan memuat 12 titik di kelurahan.
3. Arahkan `ARKA_REVIEW_DIR` ke direktori keluaran yang sudah ada. Jalankan Godot dengan `--rendering-method forward_plus --rendering-driver vulkan --resolution 1200x720 -- --kelurahan --gambar-material --still --quality=low`.
4. Jalankan `python scripts/check_kali_ink.py <direktori-keluaran>` untuk memeriksa kanal tekstur, korelasi antara tinggi dan normal, kelengkapan gambar serta perbedaan dua tampilan bata.
