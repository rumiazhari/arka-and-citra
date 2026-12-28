# Kali Anyar: barang, tangan, dan keramaian

Diminta pemilik proyek pada 28 Desember 2026: kampung yang penuh barang dan
orang, semua benda bisa disentuh dengan fisika, warga memakainya secara logis,
dan sebagian besi pada jembatan serta tangga diganti kayu. Cerita, karakter,
dan survei tanah tidak diubah.

## Kendali

| Tombol | Guna |
| --- | --- |
| Berjalan | Mendorong kursi, ember, kardus; barang di atas 40 kg menahan badan |
| **F** | Ambil / taruh (sampai 27 kg) |
| **Klik** atau **G** | Lempar yang dipegang, atau dorong yang di depan |
| **R** | Duduk / berdiri; menegakkan kursi yang rebah |

## Mekanisme

| Lapisan | Aturan | Berkas |
| --- | --- | --- |
| Katalog | 92 jenis; massa, gesekan, bunyi, dan badan padat cembung per jenis | `Barang.cs` |
| Fisika | Jolt; tanah, dinding, dek, pagar, dan tangga padat dalam cincin 17 m; barang bangun dalam 13 m, selebihnya gambar diam | `BarangFisika.cs` |
| Penempatan | Sekitar 60 kelompok menurut kegunaan rumah di belakang dinding; lebar lewat gang tidak dipakai | `BarangTempat.cs` |
| Gantungan | Sendi engsel pada paku; berayun, lepas bila diambil | `BarangTempat.cs` |
| Kegiatan | 10 adegan milik benda nyata: catur, ngopi, santai, cuci, pilah, tukang, siram, masak, jahit, tumpukan; ditambah kuli, penyapu, dan anak main bola | `Hidup.cs` |
| Tangan | IK dua ruas; telapak dihitung ke titik pegang benda | `Figure.Raih.cs` |
| Pagar dan tangga | 20 % besi penuh, 20 % rangka besi berpapan, 60 % tanpa besi (papan, bambu, palet, seng bekas) | `TingkatBentuk.cs` |

Barang yang digeser diingat selama permainan berjalan. Warga yang kursinya
diganggu berdiri, menoleh, mengambil kursi itu, lalu duduk lagi. Barang yang
dibawa pergi jauh dianggap hilang dan pemiliknya bubar. Barang berat yang
menghalangi jalan membuat pejalan memutar dan kendaraan berhenti.

Permainan catur memakai partai nyata Morphy melawan Duke Karl dan Count
Isouard, Paris 1858; setiap langkah sah.

## Uji

`-- --kelurahan --still --cek-barang` (dengan `--fixed-fps 60`) menjalankan
fisika dan warga yang sebenarnya, lalu gagal bila: kaki badan padat tidak cocok
dengan gambar, barang berat berdiri di garis jalan, tumpukan bergeser saat
dibangunkan, barang terkubur, motor 96 kg terdorong pejalan, lemparan tidak
sesuai usaha tangan, vas jatuh tidak pecah, dua orang saling menembus, tangan meleset lebih dari 5 cm,
warga tidak duduk di kursinya, kursi yang jatuh tidak dikembalikan, atau anak
tidak menendang bola. `scripts/verify.ps1` memuat uji ini.

`-- --kelurahan --first-person --still --gambar-barang --bidik=0,12` membuat
gambar tinjauan.

## Batas

- Kecepatan gambar belum diukur pada kartu grafis sungguhan.
- Barang di dalam rumah masih perabot tetap dari denah; yang bebas ada di gang,
  teras, dan selasar.
- Mobil dan motor yang melintas tidak bisa didorong; hanya motor parkir.
- Kabel yang dipaku di dinding adalah gambar tetap; gulungan kabel adalah benda.
- Keadaan barang tidak disimpan setelah permainan ditutup.
