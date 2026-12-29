# Kali Anyar: ruang yang dipakai, bukan tumpukan benda

> **Riwayat.** Denah dan perabot di halaman ini sudah diganti. Lihat [Ruang dalam](KALI-ANYAR-RUANG-DALAM.md).

Semua perabot di sini geometri 3D asli Godot. Foto dipakai untuk **hubungan ruang dan kegiatan**, bukan diproyeksikan sebagai tekstur, dipakai sebagai latar, atau disalin beserta wajah dan alamat penghuni. Data persil, KK dan penduduk pada peta tidak menyebut pekerjaan orang tertentu. Susunan tiap rumah di game adalah rekaan.

| Rujukan dalam galeri 50 foto | Apa yang diterjemahkan ke geometri dan denah |
|---|---|
| Kalianyar/Tambora #09–10, keluarga, penyimpanan dan duduk di lantai | Objek tinggi di tepi aktivitas; meja belajar rendah dengan rak buku tegak lurus, atau perangkat makan lesehan dengan tudung saji dan penanak nasi. Tidak semua ruang diberi sofa dan meja yang sama. |
| Kalianyar/Tambora #13, balok terbuka dan penyekat ringan | Tirai bergelombang mengikuti rel dan batas kamar; daun tirai dapat dibuka/tutup pemain. Sebagian lantai teratas menampilkan balok kayu yang dipotong sesuai poligon lot, termasuk lekukan L/T. |
| Jembatan Besi #11 **(pembanding)** | Lemari tinggi punya bagian tertutup dan rel pakaian. Penataan lemari mengincar batas antara ruang sosial dan tidur jika masih ada jalur yang sah. |
| Kampung Bandan #14 **(pembanding)** | Dapur rendah atau berdiri, garis masak–cuci dengan kuali cekung, tabung, pipa, bak, rak tiris dan piring tegak. Galon/sampah tidak disebar ke jalur. |
| Gang Venus, Jembatan Besi #18 **(pembanding)** dan [studi rumah konveksi Kalianyar, Bab V](https://kc.umn.ac.id/id/eprint/14713/5/BAB_V.pdf) | Mesin jahit punya kolong terbuka, pedal, sabuk, roda tangan dan kain di bawah jarum. Bengkel jahit terpetakan berfungsi pada siang hari sekalipun angka penduduk bermalam nol. |
| Contoh Muara Baru #16 **(pembanding, bukan ukuran baku)** | Penyimpanan vertikal tetap di sisi kegiatan. Tangga dan bordes pemain **tidak** ditempati jemuran atau perabot hanya demi terlihat padat. |

**Cakupan.** Pada denah yang diaudit ada 13.510 persil. 9.990 hunian berpenghuni ditambah 201 persil bengkel jahit tanpa penghuni malam memenuhi syarat minimal satu modul ruang baru. Denah bisa menolak perabot yang tidak muat. Ini **bukan** klaim bahwa 13.510 rumah sudah difoto, dan bukan survei sosial-ekonomi bangunan sungguhan.

**Uji di Godot 4.8 .NET.** Setelah import dan build C#, perintahkan engine dengan argumen berikut:

```text
--headless --path . -- --kelurahan --audit-interiors
--headless --path . -- --kelurahan --cek-kelurahan --first-person --wet --quality=low
--headless --path . -- --kelurahan --cek-interior-v2 --wet --quality=low
--path . -- --kelurahan --gambar-interior-v2 --still --quality=low
```

- `KAV2_ROOM_PLAN`: hitungan perabot yang benar-benar dipilih **denah**. `KAV2_ROOM_MESH`: mesh hasil kunjungan yang diperiksa batas dalam bay, ketinggian dan jumlah batch materialnya.
- `KAV2_ROOM_VISITS samples=4 returned=4 wash=ok`: avatar melintasi pintu depan, berjalan ke depan perabot, kembali keluar dan menutup pintu. Rumah 456705 = dapur; 336526 = ruang kerja jahit; 33515 = lemari pemisah; 234 = ruang cuci. Bukan teleport ke perabot lalu menganggap rute lolos.
- Mode gambar memerlukan **renderer sungguhan** (bukan `--headless`). Tentukan direktori keluaran lewat `ARKA_REVIEW_DIR`. Ada delapan PNG: `v2-{dapur,jahit,lemari,cuci}-dekat-{fp,iso}.png`. Kamera menolak menyimpan sudut yang tidak berisi perabot terpilih. Foto set komparasi yang lama tidak diganti.

Benda kecil hanya dibangun saat ruang dikunjungi dan dibatch per bahan. Tidak ada physics body tambahan untuk setiap piring atau jarum. Pad pendekatan, ruang berdiri, pintu dan tangga tetap ditentukan mesin navigasi permainan.

## Koreksi dari kamera ambang yang tidak dipindah

Pada tangkapan lama, pemain yang baru memasuki rumah 915266 langsung melihat daun kamar tidur selebar pandangan. Bentuk persil aslinya 4,31 m di muka dan bersayap kiri di belakang. Sekat tidur sekarang masuk ke sayap kiri belakang; WC di pojok kanan belakang. Pemain memasuki ruang bersama terlebih dulu, bukan wajah pintu kamar. Dua ruang privat tetap punya daun yang dapat ditutup.

Di Pasar Sore (604423), kanopi seng dari lapak generik berada tepat setinggi mata meski seluruh pasar sudah beratap. Kanopi per lapak dihapus; sebuah jalur belanja menghubungkan muka dengan bagian belakang, diapit lapak sayur/ikan, beras, jamu, buah, kain dan tempat mengepak. Figur kegiatan dan susunan stok **rekaan**, bukan klaim daftar pedagang di lokasi nyata. Pembanding visual setempat: [album Pasar Kampung Duri, Tambora (Beritajakarta)](https://m.beritajakarta.id/potret-jakarta/album/3253/basuki-resmikan-pasar-kampung-duri) dan [keterangan Kelurahan Jembatan Lima tentang pasar sayur dan buah](https://barat.jakarta.go.id/kelurahan/jembatan-lima). Keberhasilan tata letaknya diuji dengan perjalanan masuk serta keluar pada tiga garis, bukan hanya lewat pinggir satu benda.

### Ruang basah rumah dan dua mulut jembatan

Di rumah 234, foto percobaan kedua memperlihatkan buku terbuka hampir menyentuh bak.
Penempatan bak kini mengutamakan jarak **antartepi** dari ruang keluarga/belajar;
pada rumah tersebut jaraknya 0,80 m, tetap dengan jalur masuk dan pulang. Pada petak
belajar yang begitu kecil sehingga tepi basah tak dapat dipisah, ruang bersama
di dekat bak dipakai untuk melipat kain alih-alih memajang buku dan lampu di cipratan.
Handuk dilipat melewati palang dan keranjang berlubang masuk rak di antara kaki bak;
cangkir dapur yang berongga ditiriskan pada rak terpisah di atas sisi cuci, bukan api.

Register game mencatat **194 toko beras dan 199 laundry tanpa KK/penghuni**.
Ini bukan angka survei jenis usaha asli Kelurahan Kalianyar. Aturan ini hanya
berlaku pada blok usaha yang memang kosong malam hari. Area tidur pada rumah
toko yang dihuni tidak diganti. Petugas menerima dan menimbang di muka. Di toko
beras 254811 ada stok kering di lantai atas yang dapat dicapai melalui tangga;
di laundry 547145, penerimaan pesanan dipisah dari mencuci/menjemur. Sirkulasi
pelanggan berakhir di sisi pelayanan; mesin, bangku melipat, dan karung berada
di tapak perabot yang dicadangkan, tidak menutup gang. Karung tampil sebagai
stok di palet (sebagian kantong polipropilena cerah dengan jahitan berwarna),
bukan benda kotor yang ditebar. Bentuk perabot dan pemakaian ruang di game adalah
rekaan; foto kampung jadi rujukan skala dan urutan aktivitas, bukan denah privat.

`--cek-toko-v2` menguji dua persil jembatan, termasuk menaiki tangga gudang,
mendekati pad kerja, kemudian kembali ke jalan. Untuk bukti tambahan, jalankan
`--gambar-toko-v2 --still --quality=low`: empat tempat x sudut pemain/isometrik
untuk melihat timbangan, gudang lantai atas, mesin dan tempat terima. Tidak satu
pun menggantikan tujuh kamera pembanding yang tetap.

**Kuliner pada siang hari.** Peta game memuat 193 warteg, 201 kedai kopi,
209 penjual mi, dan 173 usaha kue tanpa KK/penghuni. Itu tambahan 776 tapak
usaha pada aturan di atas. [Dokumentasi etalase dan sisi layanan warteg
Jakarta](https://food.detik.com/info-kuliner/d-4506170/warteg-mama-iyah-dekat-istana-yang-sering-disambangi-menteri)
menjadi rujukan penggunaan ruang, bukan templat semua rumah makan. Di game,
etalase lauk punya baki dan kaca tipis tembus pandang, kopi diseduh dari teko
bercerat, penjual mi menggunakan panci dan saringan, kue ditaruh di alas daun.
Di belakang meja, pad racik, cuci piring, duduk pelanggan atau gudang disusun
sesuai tapak. `--cek-kuliner-v2` memeriksa empat contoh alami dari register
dan membuktikan empat tangga serta 23 pad kerja dapat dicapai dan ditinggal.
`--gambar-kuliner-v2 --still --quality=low` tersedia untuk tambahan render
Godot 4 tempat × mata pemain/isometrik (tidak menggantikan perbandingan lama).
