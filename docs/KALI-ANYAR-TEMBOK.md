# Kali Anyar: tembok raksasa

Satu cincin beton tertutup sepanjang 3,27 km. Kedua sisi kali ada di dalam. Tekan **T** untuk berkeliling tembok, **M** untuk melihatnya di peta. `--tanpa-tembok` membuka dunia lama.

| | |
| --- | --- |
| ![Gerbang Kerja](qa/kali-anyar/tembok/gerbang-kerja.jpg) | ![Jeruji pintu air](qa/kali-anyar/tembok/jeruji.jpg) |
| ![Pintu Barang](qa/kali-anyar/tembok/pintu-barang.jpg) | ![Jalan buntu](qa/kali-anyar/tembok/jalan-buntu.jpg) |
| ![Tembok barat](qa/kali-anyar/tembok/iso-barat.jpg) | ![Peta](qa/kali-anyar/tembok/peta.jpg) |

## Mengapa logis

```mermaid
flowchart LR
    Banjir[Trauma banjir] --> Resmi[Alasan resmi: tanggul keliling]
    Resmi --> Cincin[Cincin tertutup]
    Cincin --> Kali[Kali lewat jeruji, orang tidak]
    Cincin --> Gerbang[Satu gerbang kerja]
    Gerbang --> Izin[Izin + penjamin keluarga]
    Izin --> Upah[Posisi tawar turun, upah murah]
    Kali --> Sampah[Sampah menyumbat jeruji]
    Sampah --> Naik[Muka air naik]
    Naik --> Banjir
```

| Celah | Jawaban di gim |
| --- | --- |
| Berenang lewat kali | Jeruji dari tepi ke tepi, celah bersih 11,0 cm, sampai 2,1 m di bawah muka air |
| Melompat dari atap | Atap terdekat 9,10 m dari tembok; rekor lompat jauh dunia 8,95 m |
| Memanjat | Muka dalam rata, penopang di sisi luar, kawat condong ke dalam |
| Lebih tinggi dari atap | Puncak datar +20 m; 25,6 m dari tepi kali. Atap tertinggi 16,4 m |
| Tenaga kerja | Gerbang Kerja di ujung jalan pasar |
| Barang | Pintu Barang di ujung utara jalan raya |
| Jalan lama | Aspal tetap menabrak tembok: kota ini dulu menyambung |

**Alasan resmi kini berbeda.** Sejak 30 Desember 2026 ceritanya: di luar tembok masih beracun akibat perang. Slogan di tembok sudah diganti. Paragraf berikut mencatat alasan lama.

**Alasan resmi (usulan cerita).** Saat siaga, pintu hulu ditutup, debit kali dialihkan ke luar, dan hujan di dalam dipompa. **Petunjuk bohongnya** terlihat pemain: kawat condong ke dalam, dan kalinya sendiri ada di dalam tanggul.

## Peralihan kampung ke tembok

Jalur 7,5 m di kaki tembok terisi 248 petak (`PainterlyBenchmark.TembokTepi.cs`), 92% keliling. Sisanya mulut jalan, gerbang, dan pintu air.

```mermaid
flowchart LR
    Gang[Gang dan rumah] --> Petak[Petak warga: kebun, jemuran, kandang, kolam, makam, lapangan, taman, rongsok] --> Kawat[Pagar kawat 2,1 m] --> Semak[Semak dan selokan] --> Tembok
```

Petak usaha dan rumah tangga terkunci. Jemuran, lapangan, dan taman bisa dimasuki. Tulisan di tembok hanya "SEKTOR 6221" dan peringatan bahwa di luar masih beracun.

## Hitungan

`python scripts/hitung_tembok.py`. Ini perkiraan orde besaran, bukan rancangan teknik.

Hujan yang memenuhi kali bila pintu ditutup dan pompa mati (C = 0,9 asumsi):

$$P=\frac{V_{\text{kali}}}{C\,A}=\frac{25\times865\times1{,}8}{0{,}9\times56{,}4\times10^{4}}\approx77\ \text{mm}$$

Kenaikan muka air di hulu jeruji dengan bagian tersumbat B (v = 0,8 m/s asumsi, bukaan bersih φ = 0,70):

$$\Delta h=\frac{v^2}{2g}\left(\frac{1}{\varphi(1-B)}-1\right)^2$$

| B | 0% | 40% | 60% | 80% | 83% |
| --- | ---: | ---: | ---: | ---: | ---: |
| Δh (m) | 0,01 | 0,06 | 0,22 | 1,23 | 1,8 (meluap) |

## Uji

`--cek-tembok` mencoba berdiri di 1,67 juta titik pada dan di balik tembok, mengukur jarak dan tinggi semua 13.510 bangunan, dan memeriksa jeruji. `--gambar-tembok [--bidik=0,1]` mengambil gambar.

## Batas

- Gerbang belum dapat dilewati. Jadwal, pemeriksaan kartu, pompa, dan penutupan pintu air belum disimulasikan.
- Sampah di jeruji hanya gambar. Lampu sorot belum menyala pada malam hari.
- Laju bingkai pada GPU belum diukur. Gambar dibuat dengan perender perangkat lunak, kualitas Low.
- Fondasi, gempa, dan daya dukung tanah tidak dihitung.
- Nama, jadwal, slogan, dan aturan penjamin adalah usulan cerita.

## Rujukan

1. Colven, E. (2017). Understanding the allure of big infrastructure: Jakarta's Great Garuda Sea Wall Project. *Water Alternatives* 10(2). <https://doaj.org/article/12e1a4c980a344e1b0a6a610dd398a08>. Tanggul besar dijual sebagai pelindung banjir dan didorong kepentingan politik-ekonomi (abstrak).
2. Di Baldassarre, G. dkk. (2013). Socio-hydrology: conceptualising human-flood interactions. *HESS* 17: 3295. <https://doi.org/10.5194/hess-17-3295-2013>. Tanggul mengurangi banjir kecil, tetapi memicu banjir langka yang lebih parah (abstrak).
3. Calì, M. & Miaari, S. (2018). The labor market impact of mobility restrictions. *Labour Economics* 51: 136. <https://doi.org/10.1016/j.labeco.2017.12.005>. Pos pemeriksaan menurunkan pekerjaan dan upah (abstrak). Rantai izin ke posisi tawar di atas adalah penerapan untuk gim.
4. Zayed, M. dkk. (2018). Head loss through a triangular V-shaped screen. *J. Advanced Research* 10: 69. <https://doi.org/10.1016/j.jare.2017.12.005>. Kehilangan tinggi naik tajam saat 40% tersumbat (abstrak). Rumus Δh di atas penyederhanaan sendiri.
5. Padawangi, R. & Douglass, M. (2015). Water, water everywhere. *Pacific Affairs* 88(3): 517. <https://doi.org/10.5509/2015883517>. Penanganan banjir Jakarta tanpa partisipasi dan penggusuran warga (abstrak).
6. Environment Agency (2009). Trash and Security Screen Guide (sudah ditarik). Celah jeruji pengaman dianjurkan 140 mm; di gim 110 mm.
