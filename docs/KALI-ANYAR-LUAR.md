# Kali Anyar: muka gang yang hidup

Papan toko, reklame, poster, serpihan kertas, lampu rakitan, terali, kawat, atap dan lantai tambal, serta jemuran. Semuanya melekat pada bangunan yang sudah ada; denah, jalan dan ceritanya tidak berubah.

| Sebelum | Sekarang |
| --- | --- |
| ![Gang usaha sebelum](qa/kali-anyar/luar/gang-usaha-lama.jpg) | ![Gang usaha sekarang](qa/kali-anyar/luar/gang-usaha.jpg) |
| ![Persimpangan sebelum](qa/kali-anyar/luar/simpang-lama.jpg) | ![Persimpangan sekarang](qa/kali-anyar/luar/simpang.jpg) |

| | |
| --- | --- |
| ![Jemuran](qa/kali-anyar/luar/jemuran.jpg) | ![Lampu dan poster](qa/kali-anyar/luar/lampu.jpg) |
| ![Papan toko](qa/kali-anyar/luar/papan.jpg) | ![Reklame atap](qa/kali-anyar/luar/reklame.jpg) |

## Yang bisa disentuh

| Benda | F | Klik / G | Juga bereaksi terhadap |
| --- | --- | --- | --- |
| Lampu gantung | nyala / mati | ayun | angin, badan, lemparan (bohlam pecah) |
| Papan gantung, papan menu | ayun | ayun | angin, badan, lemparan |
| Lembar seng atau triplek lepas | gebrak | gebrak | angin; warga menoleh ke bunyinya |
| Baju dan kain | lepas satu jepitan, turunkan, jemur lagi | kibaskan | angin, orang lewat, barang |
| Poster dan pengumuman | sobek sedikit demi sedikit | sobek | sobekan menjadi serpihan |
| Serpihan kertas | | | langkah, kendaraan, hembusan |

Lampu, jemuran dan poster mengingat keadaannya selama permainan berjalan, juga setelah pemain pergi dan kembali. Keadaan itu belum masuk berkas simpanan.

## Mekanisme

```mermaid
flowchart LR
    Angin[Medan angin bersama] --> Kain
    Angin --> Bandul[Papan, lampu, lembar lepas]
    Angin --> Kertas[Serpihan]
    Badan[Pemain, warga, barang terlempar] --> Kain
    Badan --> Bandul
    Badan --> Kertas
    Sobek[Poster disobek] --> Kertas
```

**Kain.** Angin menekan bidang kain menurut arahnya sendiri. Bidang yang menggembung mengubah tekanan, lalu berkibar (Argentina & Mahadevan 2005):

$$\mathbf a=\mathbf g+\frac{\rho C_n}{2\sigma}\,v_n\lvert v_n\rvert\,\hat{\mathbf n}$$

Panjang benang dijaga sebagai kendala posisi (Müller dkk. 2007) dan jaraknya ke jepitan dibatasi (Kim dkk. 2012), sehingga kain tidak melar.

**Kertas.** Hambatan jauh lebih besar tegak lurus lembar daripada sejajar lembar. Lembar miring meluncur ke samping, terangkat, lalu berbalik (gejalanya: Tanabe & Kaneko 1994). Rumus di permainan adalah penyederhanaan sendiri, bukan persamaan mereka:

$$\frac{\mathbf F}{m}=\mathbf g-k_\perp\mathbf v_\perp-k_\parallel\mathbf v_\parallel,\qquad k_\perp\gg k_\parallel$$

**Papan dan lampu.** Bandul teredam:

$$\ddot\theta=-\frac{g}{L}\sin\theta-c\,\dot\theta+f_{\text{angin}},\qquad T_0=2\pi\sqrt{L/g}$$

**Dinding berbagi.** Satu dinding dipenuhi barang gantung, atau lembar lepas dan baju, tidak keduanya. Kedua pembangun menanyakan aturan yang sama, jadi hasilnya tidak bergantung pada urutan muat.

## Pengukuran

| Uji `--cek-luar` | Hasil |
| --- | ---: |
| Periode bandul 0,40 m, permainan / teori | 1,271 / 1,269 s |
| Regangan kain terbesar, 24 jenis | 3,2% |
| Gerak kain tanpa angin / berangin | 4,4 / 36,6 cm/s |
| Titik kain menembus badan | 0 |
| Laju turun serpihan / jatuh bebas dari 1,15 m | 2,51 / 4,74 m/s |
| Biaya di jalan ramai (CPU, 8 kain aktif) | 1,5 ms per langkah |
| Rumah dibangun ulang dan tetap sama | 25 dari 25 |

```
godot --headless --path . --fixed-fps 60 -- --kelurahan --still --cek-luar
godot --path . -- --kelurahan --first-person --still --gambar-luar --bidik=0,1
```

## Batas

- Laju bingkai pada GPU belum diukur.
- Belum ditemukan penelitian papan nama khusus kampung padat. Studi lanskap bahasa Jakarta yang ditemukan membahas Glodok, Kemang dan Blok M. Jumlah, letak dan isi poster di sini rekaan.
- Semua nama usaha, acara, calon dan orang adalah rekaan. Tidak ada merek atau foto yang disalin.
- Kain tidak bertumbukan dengan dirinya sendiri atau dengan kain lain. Hanya jemuran terdekat yang disimulasikan; yang jauh diam.

## Rujukan

1. Argentina, M. & Mahadevan, L. (2005). Fluid-flow-induced flutter of a flag. PNAS. <https://pmc.ncbi.nlm.nih.gov/articles/PMC548550>
2. Müller, M. dkk. (2007). Position based dynamics. J. Vis. Commun. Image R. <https://doi.org/10.1016/j.jvcir.2007.01.005>
3. Kim, T.-Y., Chentanez, N. & Müller-Fischer, M. (2012). Long range attachments. SCA: 305–310. <https://matthias-research.github.io/pages/publications/sca2012cloth.pdf>
4. Tanabe, Y. & Kaneko, K. (1994). Behavior of a falling paper. Phys. Rev. Lett. 73: 1372. <https://link.aps.org/doi/10.1103/PhysRevLett.73.1372> (hanya abstrak yang terbaca)
5. Bahan rumah kampung (triplek, papan, asbes), Petogogan. Gunadarma, 2019. <https://ejournal.gunadarma.ac.id/index.php/dekons/article/download/1955/1771>
6. Rumah triplek yang panas, UMJ. <https://jurnal.umj.ac.id/index.php/semnaslit/article/download/7806/4636>

| Berkas | Isi |
| --- | --- |
| `PainterlyBenchmark.Luar.cs` | papan, plat, terali, kawat, kanopi, pijakan, reklame, tempelan |
| `PainterlyBenchmark.LuarGerak.cs` | angin, bandul, kain, kertas, interaksi |
| `PainterlyBenchmark.Cetak.cs`, `kali-cetak.gdshader` | cetakan dan penuaannya |
| `PainterlyBenchmark.LuarCek.cs` | uji dan gambar periksa |
| `tools/cetak/` | pembuat atlas `assets/kali-cetak.webp` |
