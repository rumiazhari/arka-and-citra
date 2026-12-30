# Kali Anyar: ruang dalam setiap bangunan

Ke-13.510 bangunan punya denah, perabot dan orang sendiri. Dekati pintu, tekan **E**, masuk. Pintu dan tirai dalam juga memakai **E**; **V** mengganti kamera.

```mermaid
flowchart LR
    Persil[Tapak, lantai, jumlah jiwa] --> Belakang[Dapur dan kamar mandi di belakang]
    Belakang --> Kamar[Kamar menurut keluarga dan sisa luas]
    Kamar --> Jalan[Jalur jalan dari pintu ke tiap ruang]
    Jalan --> Tidur[Tempat tidur untuk setiap jiwa]
    Tidur --> Isi[Perabot menurut ruang, luas dan usaha]
    Isi --> Warga[Penghuni memakai perabot itu]
```

| | Potongan | Orang pertama |
| --- | --- | --- |
| Rumah kecil | ![Rumah kecil, potongan](qa/kali-anyar/ruang-dalam/rumah-kecil-iso.jpg) | ![Rumah kecil, orang pertama](qa/kali-anyar/ruang-dalam/rumah-kecil-fp.jpg) |
| Rumah keluarga | ![Rumah keluarga, potongan](qa/kali-anyar/ruang-dalam/rumah-keluarga-iso.jpg) | ![Rumah keluarga, orang pertama](qa/kali-anyar/ruang-dalam/rumah-keluarga-fp.jpg) |
| Rumah bertingkat | ![Rumah bertingkat, potongan](qa/kali-anyar/ruang-dalam/rumah-besar-iso.jpg) | ![Rumah bertingkat, orang pertama](qa/kali-anyar/ruang-dalam/rumah-besar-fp.jpg) |
| Kamar atas | ![Kamar atas, potongan](qa/kali-anyar/ruang-dalam/kamar-iso.jpg) | ![Kamar atas, orang pertama](qa/kali-anyar/ruang-dalam/kamar-fp.jpg) |
| Dapur | ![Dapur, potongan](qa/kali-anyar/ruang-dalam/dapur-iso.jpg) | ![Dapur, orang pertama](qa/kali-anyar/ruang-dalam/dapur-fp.jpg) |
| Kamar mandi | ![Kamar mandi, potongan](qa/kali-anyar/ruang-dalam/kamar-mandi-iso.jpg) | ![Kamar mandi, orang pertama](qa/kali-anyar/ruang-dalam/kamar-mandi-fp.jpg) |
| Penjahit | ![Penjahit, potongan](qa/kali-anyar/ruang-dalam/penjahit-iso.jpg) | ![Penjahit, orang pertama](qa/kali-anyar/ruang-dalam/penjahit-fp.jpg) |
| Pasar | ![Pasar, potongan](qa/kali-anyar/ruang-dalam/pasar-iso.jpg) | ![Pasar, orang pertama](qa/kali-anyar/ruang-dalam/pasar-fp.jpg) |
| Sekolah | ![Sekolah, potongan](qa/kali-anyar/ruang-dalam/sekolah-iso.jpg) | ![Sekolah, orang pertama](qa/kali-anyar/ruang-dalam/sekolah-fp.jpg) |
| Apotek | ![Apotek, potongan](qa/kali-anyar/ruang-dalam/apotek-iso.jpg) | ![Apotek, orang pertama](qa/kali-anyar/ruang-dalam/apotek-fp.jpg) |
| Balai warga | ![Balai warga, potongan](qa/kali-anyar/ruang-dalam/balai-iso.jpg) | ![Balai warga, orang pertama](qa/kali-anyar/ruang-dalam/balai-fp.jpg) |

## Dari penelitian ke denah

| Temuan | Di dalam permainan |
| --- | --- |
| Rumah kampung kota tumbuh dari satu ruang, dua ruang, sampai banyak ruang. Dapur biasanya di dekat atau di sebelah kamar mandi, keduanya di belakang (Yatmo & Atmodiwirjo 2013, 40 rumah di Semper Barat). | Dapur dan kamar mandi diletakkan lebih dulu, berdampingan di belakang. Rumah sempit memakai ruang depan untuk duduk, makan dan tidur. |
| Rumah terukur di Gang Venus, Tambora, sekitar 3 × 7 m: dapur dan kamar mandi di belakang, deret lemari sebagai pembatas, tangga di sisi, kamar di atas (Fadil & Arsandrie 2026). | Tangga menempel di sisi, bilik bertirai dan lemari membagi ruang, kamar naik ke lantai atas. |
| Modul ruang sederhana: kamar 2,4 × 3 m, kamar anak 2 × 3 m, dapur sekitar 2,4–2,7 m² (Suryo 2017). | Menjadi sasaran ukuran; ruang menyusut bila tapaknya tidak cukup. |

Luas minimum per orang pada Suryo (2017) adalah

$$A_{\min} = 7{,}2\ \mathrm{m^2/orang}$$

Banyak rumah di sini berada di bawah angka itu. Itu disengaja: petanya padat, dan denah tidak memperbesar rumah.

## Penghuni

Tiap rumah berisi orang sebanyak catatan persilnya, dibagi menurut jumlah keluarga. Umur dan hubungan orang ditarik acak dari benih rumah. Syarat yang diperiksa pada setiap rumah:

$$\sum_{i} m_i \ge N, \qquad 1 \le N_\text{di rumah} \le N$$

dengan $m_i$ daya muat tempat tidur ke-$i$ dan $N$ jumlah jiwa terdaftar. Sisanya sedang keluar. Mereka memasak, tidur, melipat baju, belajar, menjahit atau duduk, selalu pada perabot yang benar-benar ada di ruang itu. Toko dan bangunan umum memakai penjaga dan tamu, karena catatan jiwanya nol.

## Pintu terbuka di jalan

Empat sampai delapan rumah di dekat pemain dibangun penuh dengan denah, perabot, dan keluarga yang sama seperti saat dimasuki. Pintunya berengsel. Penghuni berpindah kegiatan dengan berdiri, berjalan, membuka pintu, lalu duduk atau berbaring.

Orang di jalan adalah warga terdaftar yang sedang keluar, jadi ia tidak ada di rumahnya. Orang yang keluar atau pulang melewati pintu dengan tubuh yang sama. Paling banyak seperlima isi rumah berada di luar pada siang yang panas.

`--cek-huni=6` mengawasi semua orang selama 6 menit: tidak boleh ada yang muncul, hilang, melompat, atau menembus pintu di depan mata.

## Hasil pemeriksaan

| Seluruh kelurahan | Jumlah |
| --- | ---: |
| Bangunan diperiksa / galat | 13.510 / 0 |
| Kamar mandi | 14.124 |
| Dapur | 12.080 |
| Kamar dan bilik tidur | 15.280 |
| Rumah dengan dapur, kamar mandi dan ruang tidur terpisah | 9.653 dari 10.992 |
| Rumah tanpa ruang tidur terpisah | 1.339 |
| Jiwa terdaftar / tempat tidur | 31.317 / 34.354 |
| Perabot | 316.324 dari 127 jenis (termasuk tikar dan alas) |

Setiap denah diuji: ruang tidak bertumpuk, perabot tidak menembus dinding atau perabot lain, setiap ruang terjangkau dari pintu depan. Satu dari sembilan rumah dijalani badan pemain ke setiap tempat. Tiga puluh rumah dibangun penuh, dimasuki, dinaiki tangganya dan ditinggalkan lagi. Enam puluh denah disusun ulang di akhir dan harus persis sama.

```
godot --headless --path . -- --kelurahan --still --audit-interiors
godot --headless --path . -- --kelurahan --first-person --quality=low --cek-ruang
```

## Batas

- Waktu di kampung selalu siang, jadi kegiatan penghuni tidak berganti menurut jam.
- Peluang orang sedang keluar rumah, pembagian umur dan pilihan perabot adalah rekaan, bukan survei.
- Tidak ditemukan sumber denah konveksi rumahan khusus Kalianyar. Mesin jahit di rumah mengikuti rujukan pada halaman sebelumnya.
- Laju bingkai pada GPU belum diukur.
- Kode perabot lama masih ada di repositori tetapi tidak dipakai.

## Rujukan

1. Yatmo, Y.A. & Atmodiwirjo, P. (2013). International Journal of Technology 1: 24–33.
2. Fadil & Arsandrie (2026). Prosiding SIAR VII: 881–890.
3. Suryo (2017). Jurnal Permukiman 12(2): 116–123. <https://jurnalpermukiman.pu.go.id/index.php/JP/article/view/62>

| Berkas | Isi |
| --- | --- |
| `PainterlyBenchmark.Denah.cs` | ruang, pintu, jalur |
| `PainterlyBenchmark.DenahIsi.cs` | ukuran dan letak perabot |
| `PainterlyBenchmark.Perabot.cs`, `Tukang.cs` | bentuk perabot |
| `PainterlyBenchmark.RumahBangun.cs`, `kali-rumah.gdshader` | dinding, lantai, pintu, lampu |
| `PainterlyBenchmark.Penghuni.cs` | penghuni |
