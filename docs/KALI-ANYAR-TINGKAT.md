# Kali Anyar: kampung bertingkat dan saling terhubung

Diminta pemilik proyek pada 28 Desember 2026: tidak ada ruang kosong yang
terjepit, bangunan beberapa tingkat, dan rumah yang tersambung oleh jembatan.
Survei tanah (`geography/kelurahan.json`), cerita, karakter, data warga, dan
denah dalam rumah tidak diubah. Lapisan ini diturunkan dari survei itu.

## Hasil audit

| Ukuran | Sebelum | Sesudah |
| --- | ---: | ---: |
| Kantong yang muat badan tetapi tidak punya jalan keluar | 4.409 | 0 |
| Sisa lahan terbuka di luar jalan (m²) | 71.199 | 28.341 |
| Rumah satu lantai | 9.071 | 3.297 |
| Rerata tingkat | 1,40 | 2,13 |
| Selasar dan teras yang bisa dilalui (m²) | 0 | 14.797 |
| Jembatan antarbangunan | 0 | 459 |
| Tangga luar | 0 | 272 |
| Kamar yang melompati gang | 0 | 541 |

Jaringan jalan sendiri masuk akal: tersambung dan bertingkat lebarnya. Yang tidak
masuk akal adalah lahan sisa di antara petak serta kampung yang hampir rata.
Lahan yang masih terbuka adalah bahu gang, depan pintu, ruang sosial, dan kaki
tangga; semuanya tersambung ke jalan.

## Mekanisme

| Lapisan | Aturan |
| --- | --- |
| Sisipan | Lahan sisa yang tidak dipakai pintu, ruang sosial, bahu jalan, atau tangga menjadi kamar 1–3 tingkat |
| Selasar | Menempel pada satu sisi gang setinggi lantai dua; berpindah sisi lewat jembatan |
| Tingkat tiga | Naik dari selasar pertama, hanya di gang yang cukup lebar |
| Kamar lompat | Kamar di atas gang dari dinding ke dinding; di bawahnya tetap bisa dilewati |
| Teras | Dak rumah satu lantai yang menyatu dengan selasar |
| Syarat akses | Selasar yang tidak bisa dicapai dengan badan utuh dari tangga dihapus |

Rumah yang tingkatnya ditambah hanya berubah di luar. Lantai tambahan itu belum
punya interior; `Persil.Floors` tetap menjadi acuan denah, `Persil.Tingkat`
hanya untuk tampilan luar.

## Membangun ulang dan memeriksa

```
python scripts/build_ka_tingkat.py
python scripts/check_ka_tingkat.py
```

- `--cek-kelurahan` (atau `--cek-tingkat` saja) menjalankan `TkPeriksa`: pemain
  menaiki lima tangga, menyeberangi jembatan, turun di tangga lain, naik ke
  tingkat tiga, dan mencoba menembus pagar.
- `--gambar-tingkat [--bidik=0,3]` memotret delapan sudut ke `ARKA_REVIEW_DIR`.

## Dasar

- Brelsford dkk. 2018, *Science Advances*, doi:10.1126/sciadv.aar4644: akses ke
  tiap petak adalah sifat topologi, bukan bentuk. Uji kantong memakai gagasan ini.
- *Habitat International* 2020, doi:10.1016/j.habitatint.2020.102133: permukiman
  informal terbentuk dari penambahan bertahap, termasuk ke atas.
- Müller dkk. 2006, *ACM TOG*, doi:10.1145/1141911.1141931: massa bangunan dari aturan.

## Batas

Belum ada foto lapangan Kali Anyar yang dibandingkan langsung. Laju bingkai di
GPU asli dan ekspor Windows belum diukur.
