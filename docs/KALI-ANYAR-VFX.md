# Kali Anyar · udara dan pantulan

Jalankan Godot 4.8 .NET dengan `-- --kelurahan --quality=high --wet` atau `-- --episode1`. Efek aktif di kedua mode. `--vfx=off` mengembalikan partikel dan material awal untuk perbandingan. Cuaca kering masih menyisakan air dalam lubang yang cukup dalam sesuai `ku_hole`. `--damp` dan `--wet` menambah lapisan air. `--still` menghentikan gerak udara dan riak cuaca. Gerak karakter dan respons langkah tetap berjalan.

## Biaya gambar

Debu dan kabut tipis digambar dalam dua MultiMesh yang mengikuti pengamat dengan posisi partikel tetap di dunia. Kabut tipis berhenti di dalam rumah. Asap gerobak memakai ulang satu mesh, dengan batas jarak 24 m atau 13 m pada Low. Efek baru memakai jam shader sehingga tidak memerlukan prasimulasi saat bangunan dimuat.

Jejak memakai satu MultiMesh dengan 24 slot × 14 bidang, atau 8 × 7 pada Low. Pergantian tumpuan kiri dan kanan dibaca dari tulang kaki pemain dan pejalan dalam 8 m atau 4 m pada Low. Material langkah memeriksa kedalaman lubang yang sama dengan jalan. Lapisan air dangkal di luar lubang memakai perkiraan karena data tinggi tekstur jalan tidak tersedia pada kaki. Tidak ada perubahan posisi, tabrakan, jalur atau logika penduduk.

High dan Ultra di Forward+ memakai pencarian pantulan maksimum 20 langkah ditambah 5 pemurnian di layar, sebelum garis tinta. Pantulan layar bergantung pada objek buram yang tampak di kamera perspektif. Sinar yang keluar dari gambar kembali ke kilap material. Jalur ini menggantikan SSR bawaan Ultra. Material logam dan kaca tetap memakai pencahayaan lingkungan pada mode hemat.

Satu SubViewport 384 × 384 pada High atau 512 × 512 pada Ultra menampilkan kaca jendela depan terdekat atau cermin yang paling jelas dalam rumah. Kandidat mencakup pangkas, wastafel, meja rias, lemari besar dan cermin berdiri. Batas jarak jendela 2,3 m dan cermin 4 m. Kamera berhenti menggambar di luar jangkauan, saat berpaling dan saat memakai kamera isometrik. Layer 19 menampilkan tubuh pemain di pantulan. Layer 20 mencegah pantulan berulang. Medium, Low dan anggaran mobile menonaktifkan kamera tambahan serta pencarian di layar.

## Pemeriksaan

Setelah build dan impor, jalankan `pwsh -File scripts/verify-vfx.ps1 -Godot <Godot-console> -OutDir <folder-baru>` di Windows dengan GPU. Skrip memeriksa 22 gambar 1080p, galat shader, kontak kaki, kamera pantulan dan perubahan kecerahan di empat bagian gambar. Jalankan juga `scripts/verify.ps1` untuk regresi dunia dan cerita. Mode headless tidak membuat efek GPU.

Atur `ARKA_REVIEW_DIR` ke folder yang ada untuk rekaman lokal. Gunakan `--resolution 1920x1080 --disable-vsync --fixed-fps 30 -- --kelurahan --wet --vfx-shot=pasar,air,uap,logam,kaca,cermin,jalan,gang --vfx-frames=90` untuk JPG per frame dan PNG tengah tiap adegan. Sudut pemeriksaan kaki mengikuti pemain dari dekat. Kontrol permainan tetap sama.

Untuk waktu frame gunakan `--resolution 1920x1080 --disable-vsync --fixed-fps 60 -- --kelurahan --wet --quality=high --vfx-shot=pasar,cermin,kaca --vfx-bench --vfx-frames=240`. Ulangi dengan `--vfx=off`. Simulasi melangkah tetap, sedangkan Stopwatch mengukur interval nyata antar-frame, termasuk CPU dan penantian render. Ada 100 frame pemanasan per sudut dan tidak ada pembacaan gambar selama pengukuran. Hasil bukan waktu eksekusi GPU murni.
