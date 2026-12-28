# Kali Anyar: desain ulang kampung padat

Arah visual ini disetujui pemilik proyek pada 28 Desember 2026. Ia mengganti
tampilan kapur pucat dan massa kotak polos di distrik Kali Anyar. Cerita,
karakterisasi, denah persil, data warga, dan rute tidak berubah.

| Bagian | Pemicu fisik | Berkas |
| --- | --- | --- |
| Massa rumah | Rumah tumbuh bertahap: dak, besi stek, kamar triplek/seng, teritis, tambalan atap, tandon | `src/PainterlyBenchmark.Kumuh.cs` |
| Dinding | Air hujan turun (jelaga), kapiler naik (lumut), plester lepas (bata) | `assets/kumuh.gdshaderinc` `ku_wall` |
| Jalan | Lelah aspal (retak buaya), lubang bergenang, tambalan, endapan tanah di tepi | `ku_ground` |
| Lalu lintas | Graf pejalan yang sama, dibatasi lebar ruas; lajur kiri; berhenti untuk pemain | `src/PainterlyBenchmark.KotaTrafik.cs` |
| Warga | Pakaian dan kegiatan di atas tubuh/wajah yang sudah ada | `src/Population/Figure.Kampung.cs` |
| Udara | SSAO di semua tingkat Forward+, SSIL dan kabut volumetrik mulai Medium | `KumuhUdara` |

Acuan ruang: `KALI-ANYAR-JAKARTA-REFERENSI.md`. Tidak ada foto, wajah, atau nama
toko nyata yang disalin.

## Memeriksa

- `--cek-kelurahan` kini juga menjalankan `KotaCekTrafik`: satu menit lalu lintas
  di lima titik; kendaraan harus tetap di badan jalan yang cukup lebar dan tidak
  menembus pemain.
- `--gambar-kumuh [--bidik=0,3]` memotret sembilan sudut ke `ARKA_REVIEW_DIR`.

## Batas

Render tinjauan dibuat dengan Vulkan perangkat lunak. Laju bingkai di GPU asli
dan ekspor Windows belum diukur untuk perubahan ini.
