# Kali Anyar · Audit kepadatan dan fungsi ruang

Audit ini membandingkan [32 render c67dcb0](https://github.com/rumiazhari/arka-and-citra/actions/runs/50467119526/artifacts/17301557084) dengan foto lapangan Kalianyar dan pembanding Jakarta. Bukan survei semua rumah, dan komposisi perabot di game tidak mengikuti properti nyata.

## Masalah yang terlihat

| Lokasi lama | Masalah | Target perbaikan |
| --- | --- | --- |
| Gang Pasar | Dinding dan daun pintu berulang. Lorong sudah sempit; memberi sampah di tengah hanya menutup jalur. | Aktivitas di ambang, ceruk, dinding dan lantai atas: jemuran, tanaman, penyimpanan, papan dan lapak. |
| Pasar Sore dan jalan utama | Aktivitas berhenti di konter. Pemandangan antarmuka berulang, tanpa ruang tunggu atau sortir yang jelas. | Perlihatkan stok, bagian pembayaran dan tangga/akses servis; isi hanya kantong yang ukurannya diverifikasi. |
| Petak/bantaran | Furnitur beberapa rumah contoh tidak cukup membedakan hunian; gambar memperlihatkan lantai luas kosong. | Ruang makan, belajar, teh atau reparasi. Tempat tidur pakai kolong, lemari terbuka dan rak vertikal. |
| Dapur/cuci | Satu massa meja, rak jarang, fungsi cuci–siap–masak tidak jelas. | Meja terbuka untuk tabung/keranjang, area atas khusus masak atau cuci, susun wadah/peralatan sesuai fungsi. |
| Warung, musala dan puskesmas | Benda kecil dan kamera jauh membuat tempat seolah belum digunakan. | Warung punya stok dan catatan; musala pisahkan alas kaki, simpan alat salat dan perlengkapan wudu; klinik bedakan antre, loket dan layanan. |
| Material | Noda jingga, kayu berurat dan retakan muncul di mana-mana; bagian bersih dan lembap susah dibedakan. | Turunkan keausan interior dan variasikan fasad per persil. Pertahankan batas bahan; jangan pakai kerusakan untuk mengisi ruang. |
| Bukti visual | Kamera lebar dari ujung ruang menghabiskan bingkai pada lantai kosong; beberapa potongan menampilkan banyak jalan. | Simpan sudut lama untuk pembanding, tambah fokus dekat perabot, periksa dari tinggi mata dan potongan. |

## Rujukan spesifik tambahan

- [Studi empat rumah konveksi Kalianyar (UMN), Tabel 5.1 dan foto bab V](https://kc.umn.ac.id/id/eprint/14713/5/BAB_V.pdf#page=5): ruang pelanggan dekat jalan; susun perabot produksi di dinding; ruang tidur dan kerja bisa berbagi lantai.
- [SMERU, pengamatan lapangan Kalianyar, hlm. 26](https://smeru.or.id/id/file/1131/download?token=K340pGks#page=26): penggunaan gang untuk kegiatan rumah tangga; pengamatan historis, bukan peta kondisi sekarang.
- [Pelayanan Puskesmas Tambora](https://puskesmastambora.jakarta.go.id/artikel-standar-pelayanan.html): kedatangan, pendaftaran, tunggu dan periksa. Perabot, poster dan data visual game dibuat sendiri.
- [Foto warteg Jakarta yang dipakai sehari-hari](https://food.detik.com/info-kuliner/d-4506170/warteg-mama-iyah-dekat-istana-yang-sering-disambangi-menteri): etalase memisahkan pembeli dari servis. Rak, baki, piring dan wadah menempel titik kerja, bukan tersebar sembarang.
- [Kurasi Jakarta gelombang pertama](KALI-ANYAR-JAKARTA-REFERENSI.md): foto primer dan pembanding anotatif. Tidak ada piksel, wajah, merek atau alamat nyata yang disalin.

## Batas kualitas

Kepadatan berarti perabot dan benda dengan fungsi di dalam jatah ruangnya, bukan memindahkan jalur, membuang ruang duduk, atau membuat tumpukan bagi semua lokasi. Audit denah untuk seluruh persil berbeda dengan uji berjalan pada sampel dan pemeriksaan render. Cabang pengembangan tidak mengubah `main` atau kampung lama.

### Perabot yang mengubah denah, bukan dekorasi permukaan

Setelah kebutuhan rumah yang awal ditempatkan, denah mencoba menyisipkan rak dinding, bangku panjang dan meja samping pada sisi yang masih punya ruang. Penempatan dibatalkan jika jalur dari pintu atau tangga tidak lagi tersambung ke semua titik pendekatan. Dengan demikian, rak yang terlihat juga ikut menempati lantai dan tidak bisa ditembus pemain; rumah sempit tidak dipaksa berisi set yang sama.
