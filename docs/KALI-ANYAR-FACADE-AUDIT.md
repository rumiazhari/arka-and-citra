# Audit gang dari tinggi mata

Cara menjawab “dinding rumah mana sebenarnya yang kelihatan di gambar ini?” tanpa mengira setiap fasad adalah bagian depan rumah.

1. Simpan log Godot asli yang memuat baris `KAV2_POSE` untuk gambar yang dilihat.
2. Dari akar repo jalankan `python3 scripts/kav2_sightlines.py render-route.log --view kelokan-gang --view fasad-dari-gang`. Jika peta berubah, beri `--map geography/kelurahan.json` dari revisi yang sama. Opsi `--aspect` harus cocok dengan keluaran (standar 16:9).
3. Baca `parcel`, `edge` (0 = sisi pintu), dan `rays`. Pada rute pembanding pertama, kelokan paling banyak mengenai dinding belakang 431565/2 dan 901977/2; muka gang paling banyak mengenai sisi 364393/7. Cari sisi itu tepat pada peta/edit, lalu cek lagi PNG asli dari posisi kamera yang sama.

Bukan segmentasi piksel: ray ini horizontal, pada garis poligon survei, dan mengabaikan kemiringan kamera, tinggi bangunan, penutup atap, manusia, furnitur, kendaraan dan pelapis dinding. Jumlah ray tidak menilai kecantikan pemandangan. Uji unit: `python3 -m unittest discover -s scripts/tests -p test_kav2_sightlines.py`.
