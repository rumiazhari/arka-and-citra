# Kali Anyar — rombakan kelurahan yang bisa dimainkan

Buka **F3** dari klinik atau jalankan Godot .NET dengan `-- --kelurahan --first-person`. **WASD** untuk jalan, **E** untuk pintu, **V** untuk kamera, **Tab** untuk titik tujuan, dan **M** untuk peta. Kontrol dan cerita yang ada tidak diganti.

- **Dari gang ke rumah.** Gang punya sisi saluran yang berlanjut di belokan dan pelat beton di atasnya. Ada ruang di tepi untuk masuk rumah atau mampir; jalur tengah tetap terbuka.
- **Dari muka rumah ke atap.** Gang teduh dibentuk oleh teritis, anjung papan/seng, loggia, serta sambungan ke tetangga. Bentuk fasad tetap sama saat berganti jarak render.
- **Dari pintu ke perabot.** Ambang masuk, perabot yang merespons cahaya jendela, area tidur yang bisa ditutup tirai, ruang keluarga, dapur dan tempat cuci punya tugas berbeda. Perabot memakai tepi ruang supaya lalu lintas lantai tetap terbaca.
- **Ruang warga.** Warung, perbaikan, tempat cuci, baca, dan duduk punya denah sendiri; sebagian warga berdiri, membawa barang, bekerja, atau berkegiatan dekat ruang tersebut.
- **Cuaca.** Material yang sebenarnya kering, lembap, atau kena aliran mengikuti ketinggian, saluran, dan keran. Visual ini bukan simulasi hidrologi.

[Prosedur QA dan kamera pembanding](KALI-ANYAR-REBUILD-QA.md) memakai rute pendek dari ambang rumah ke pasar dan pulang, serta lintasan terpisah melalui sembilan RW dan dua jembatan. Tes geometri memvalidasi rumah prosedural; bukan berarti setiap rumah dicek manual.

Rujukan setempat: [survei Prabowo dkk.](https://e-journal.trisakti.ac.id/index.php/kearifan/article/view/20981), [survei Hartanti dkk.](https://e-journal.trisakti.ac.id/index.php/kearifan/article/view/20983), dan [kunjungan Kementerian PKP](https://pkp.go.id/berita/detail/menteri-pkp-tinjau-usulan-bedah-rumah-di-tambora-pastikan-program-bsps-tepat-sasaran-bagi-masyarakat-berpenghasilan-rendah). Foto Jakarta lain dalam atlas adalah pembanding. Tidak ada foto atlas yang dijadikan tekstur, logo, atau salinan rumah tertentu.
