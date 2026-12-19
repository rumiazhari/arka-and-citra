# Kalianyar · permukaan di antara rumah

Bidang yang menarik bukan sekadar “beton basah”. Di foto RW 07, pelat di atas saluran bersambung ke ambang rumah; titik cuci ada di dekat peralatan, sementara sebagian besar lantai bisa tetap relatif kusam. Seng lantai atas menjorok di atas dudukan kayu. Pencahayaan gang dibangun dari peralihan ruang, bukan filter cokelat seragam.

**Acuan lokal:** [Prabowo dkk., survei RW 07, Gbr. 2](https://e-journal.trisakti.ac.id/index.php/kearifan/article/view/20981), terutama foto atlas 01, 03, 04; [Hartanti dkk., RW 07, Gbr. 3](https://e-journal.trisakti.ac.id/index.php/kearifan/article/view/20983), terutama 05, 06, 08. Glodok (ember di tempat kerja) dan Bukit Duri (pelataran cuci) adalah pembanding, bukan lokasi atau bukti denah Kalianyar. Tidak ada foto sumber dijadikan tekstur.

## Di build

* Seng mengikuti arah muka bangunan termasuk yang miring terhadap grid. Jejak sambungan membedakan lembar lama dan lembar pengganti, sedangkan warna cat/bahan dari geometri tetap dipertahankan. Jahitan tipis hilang pada jarak jauh agar tidak berkerlip.
* Nat dan muka ubin merespons cahaya berbeda. Plester yang ditandai mempunyai batas lembap dari **elevasi dasar dinding itu sendiri**. Tidak ada lagi pengulangan noda setiap tiga meter sampai ke loteng.
* Lantai biasa menerima sedikit film air ketika hujan tanpa otomatis menjadi genangan. Pengumpul air mendapat film dan relief yang lebih halus hanya saat hujan. Tepat di sekitar aliran keran, penanda terpisah memperbolehkan basah juga di cuaca kering. Ini respons material terarah pada mesh, bukan simulasi fluida atau banjir.
* Di dalam, kayu perabot masih punya serat, tapi garis pecahnya tidak sedominan kayu bangunan luar. Cat pada lemari dan wadah mempertahankan pigmen aslinya, besi perkakas terawat memantul berbeda dari karet dan kain. Ini memisahkan barang yang dipakai dari selubung bangunan; bukan memutihkan atau menua-kan semua hunian.
* Pintu luar yang dibuka memasukkan sedikit cahaya langit ke ubin, kaki meja dan ambang. Lebar serta orientasinya berasal dari bukaan persil yang sedang dihuni. Tiga sampel kiri–tengah–kanan menghentikan respons di penghalang pertama (sekat, tangga, furnitur atau tepi persil), maksimum 2,28 m; tidak bocor ke seluruh lantai atas. **E** menutup pintu dan menghilangkan pantulan, sedangkan lampu kamar tetap menyala. Ini aproksimasi cahaya baur jarak dekat, bukan penelusuran sinar penuh.
* Jemuran balkon dan kelim tenda pasar merespons embusan sekitar pemain; simpul di tali/dudukan tetap diam. Panel atap, barang lipat dan kain dalam lemari tidak ikut bergerak. Jarak jauh dan opsi `--still` meniadakan gerakan. Pergeseran kelim kecil (tenda maksimum 1,6 cm, jemuran balkon 3,4 cm sebelum dikalikan intensitas angin), tanpa fisika atau collider tambahan.
* Langit terang terbaur pada kondisi berawan, sedangkan warna ambien dan kontribusi pantulan merespons preset langit. Tidak ada omni-light tambahan per rumah. Preset Low dan mobile memperpendek jejak pencarian relief di dekat kamera, tanpa menambah tekstur atau draw call.

## Kontrak antargeometri

`Sculpt.Runoff` (atau `joinery.Shape.Runoff`) disimpan di UV2.y, **bukan** UV2.x yang dipakai angin. Nilai 0 adalah default; positif sampai +1 hanya untuk saluran penampung hujan; negatif sampai −1 untuk bidang yang menerima air aktif. Tetapkan sebelum memancarkan verteks. Gunakan bobot kecil di tepian jejak; kembalikan ke 0 untuk bagian kering atau gunakan batch terpisah. Jangan menandai seluruh gang agar berkilap. Tanda negatif pada satu bidang bukan bukti bahwa lamanya aliran, curah hujan, atau laju debit dimodelkan.

Set `outer.Shape.MasonryBaseY` ke elevasi lantai/tanah dalam koordinat vertex builder sebelum membuat dinding luar. Hanya mesh yang ditandai ini memakai UV.x sebagai tanda + UV.y untuk jarak vertikal fisik. UV kilometer saluran dari mesh air asli tidak diubah. Pada mesh tanpa grade tepercaya, shader sengaja tidak membuat pita garam.

## Verifikasi

1. Impor di Godot 4.8 .NET; `dotnet build`. Uji `-- --kelurahan --cek-kelurahan --wet --first-person --quality=low` juga menguji tiga susunan mesh kecil dan membaca balik UV yang sesungguhnya. Indikator: `KAV2_MATERIAL mesh_channels=3 ground_height=ok wind_uv=ok`.
2. Dengan penggerak grafis aktif, jalankan `godot --path . --rendering-method gl_compatibility --audio-driver Dummy --script res://scripts/check_kav2_material.gd`. Enam aturan air/plester serta beda respons kain, kayu, karet, besi, cat dan cakupan bukaan pintu menguji piksel shader melalui viewport. Renderer dummy/headless **bukan** bukti tampilan. Pemeriksaan tidak menggantikan foto sudut pemain saat seluruh aset digabung.
3. Bandingkan satu kurva drain yang sama pada `--wet`, `--damp` dan tanpa keduanya, jaga posisi kamera/matahari. Pusat jalan harus lebih kusam daripada ceruk aliran. Bandingkan juga kamera dekat dan jauh pada atap, serta warna ubin di dalam dan di bawah teritis.

4. Setelah paket fasad, gang dan pelataran digabung: `-- --kelurahan --cek-kelurahan --cek-finish-kav2 --wet --first-person --quality=low`. Pembacaan kembali mesh aktif di Pasar dan titik cuci RW 07 memeriksa saluran pengumpul, mulut aliran aktif, tengah gang yang tidak ditandai, dasar bak/saluran dan pelataran di sekitarnya, serta tinggi plester empat fasad. Tidak ada pemeriksaan ini pada permainan biasa.

Interior ceramic courses use each real doorway as the datum and the surveyed front wall as the first row. The ceramic colour and normal share that frame; the local furniture bay aligns wood grain and cloth weave.

**Koreksi setelah membaca gambar game, bukan sebuah filter atas hasil render.**
Pada tangkapan pertama, retak semen selebar jalur menutupi sambungan pelataran. Di shader asli sekarang, lapisan plester utuh menyisakan warna cat dan grain halus; usia dan garis basah nyata dapat membuka bagian kecil plester. Semen, aspal dan blok mendapat respons kedalaman berlainan. Sambungan pasir pada blok 22,5 × 11,25 cm melembut saat mengecil di kamera; tidak diterapkan ke aspal/semen. Selisih kedalaman geometris membedakan siluet dari goresan pada kontur grafit; cahaya langsung dan bayangan matahari mereda mengikuti tutupan awan. Tidak ada grafik sensor atau citra rujukan yang ditempel ke render.

Local shelter is approximated only below the **actual** roof projection. In the RW 07 atlas, #03 has a largely quiet pale deck and distinct concrete construction joints. #04 shows the galvanized upper volume and water/storage containers concentrated under the overhang; #06 has a maintained painted edge and a long public bench; #08 contrasts a shaded edge with the bright opening, not cracks across the whole street. None are private-house floorplans. The material system reads the built facade's returned back edge, underside elevation, horizontal span and projection. Its short sky and rain falloff stops above the roof, at the side returns and below the sheltered zone. This is diffuse occlusion, not a second sun, no new texture, geometry, light or shadow map. The #06 mural and #08 shop are not copied.

Bare brick bodies have their own fired-earth/red range and a staggered sand-cement joint. Painted returns, sheltered window sills and wood strips in the same shell batch keep their own vertex pigments; the whole parcel must not turn orange. Ceramic floor tiles laid from the doorway keep square aligned joints and a cleaner glazed face; this does not recast walls, basins or roof tiles as floors.

Only a real lane-backed side serving, washing or household opening receives shade from its actual hood, positioned at its spring and mouth, not the datum of the front door. The same batch reserves its timber returns and folded sheet for their own pigments.
