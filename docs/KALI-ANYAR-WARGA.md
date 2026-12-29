# Warga Kali Anyar: manusia dan busana prosedural

Setiap orang dibangun dari satu benih: tubuh, wajah, busana, warna. Tidak ada model jadi yang disalin.

![Cara berhijab](qa/kali-anyar/warga/jilbab-depan.jpg)
![Khimar dan niqab](qa/kali-anyar/warga/khimar-niqab.jpg)
![Dari belakang](qa/kali-anyar/warga/jilbab-belakang.jpg)
![Barisan warga](qa/kali-anyar/warga/barisan.jpg)

```mermaid
flowchart LR
    Benih --> Tubuh[Tinggi, IMT, bahu, pinggul] --> Pola[Pola baju mengikuti tubuh]
    Benih --> Wajah[6 bentuk wajah dicampur]
    Benih --> Busana[Iman, umur, selera] --> Pola
    Pola --> Kain[Kain jatuh dihitung per titik di GPU]
    Wajah --> Orang
    Kain --> Orang
```

## Mekanisme

| Bagian | Cara kerja | Berkas |
| --- | --- | --- |
| Bahu | Dada dan lengan adalah satu permukaan: gabungan halus dua volume. Pangkal lengan di bawah dan di dalam akromion, deltoid membulat di atasnya. Bobot tulang hanya bergantung pada tempat, sehingga sambungan bergerak bersama. | `Figure.Badan.cs` `PaduBahu` |
| Rok, gamis, sarung | Penampang = selubung cembung dua kaki, dijalani menurut panjang busur. Keliling kain tetap; kelebihannya menjadi lipatan. Langkah dibatasi keliling kain. | `Kain.cs`, `manusia-kain.gdshaderinc` |
| Hijab | Tiap kolom kain turun dari tepi wajah, melewati lereng bahu, lalu jatuh tegak. Lengan atas mendorong kain keluar, lengan bawah menyampirkannya. | `Figure.Kepala.cs`, `manusia-lengan.gdshaderinc` |
| Tidak tembus | Jari-jari lapis luar = lapis dalam + kelonggaran. Kulit yang tertutup tidak dibuat. | semua |

Panjang gelombang lipatan dan jumlahnya mengikuti kain yang digantung (Cerda dkk. 2004):

$$\ell_g=\left(\frac{B}{\rho g h}\right)^{1/3},\qquad \lambda\approx 6{,}3\,\ell_g^{3/4}L^{1/4},\qquad n=\frac{C}{\lambda}$$

dengan $B$ kekakuan lentur, $L$ panjang jatuh dan $C$ keliling kain. Angka 6,3 diturunkan dari contoh tirai pada makalah itu. Nilai $\ell_g$ tiap kain adalah pilihan kami, bukan hasil ukur.

Kelebihan keliling terhadap penampang $P$ menentukan dalamnya lipatan:

$$d=\frac{2P}{\pi n}\sqrt{\frac{C}{P}-1}$$

## Wajah

![Satu orang dari 7 sampai 74 tahun](qa/kali-anyar/warga/usia.jpg)

Enam bentuk wajah dicampur, lalu kelopak, garis mulut, dagu, hidung dan pipi diacak sendiri-sendiri. Masa kecil dan usia tua mengubah bentuk secara bertahap, bukan mengecilkan kepala dewasa. Ukuran dibaca dari permukaan jadi 30 orang per kelompok, dalam mm, pada lebar pipi yang disamakan:

| Butir | Wanita: model / studi | Pria: model / studi |
| --- | --- | --- |
| Indeks wajah | 82,5 / 83,4 | 90,4 / 91,8 |
| Jarak pupil | 65,9 / 63,0 | 64,9 / 65,3 |
| Sudut mata dalam | 29,9 / 32,3 | tanpa data |
| Sudut mata luar | 101,9 / 101,1 | tanpa data |
| Lebar hidung | 40,9 / 41,4 | tanpa data |
| Lebar mulut | 47,9 / 49,2 | 47,1 / 48,2 |

Dilebihkan dengan sengaja: kepala dewasa 8 sampai 12 % lebih besar, kepala anak 39 % lebih besar (menurut jarak pupil), dan mata anak lebih besar sehingga sudut dalamnya 23,7 mm (studi 29,8). Tidak ada warga di bawah 6 tahun, jadi bayi dan balita belum dibuat.

## Cara berhijab

| Bentuk | Ciri |
| --- | --- |
| Segi empat, dua ujung | Peniti di dagu, dua ujung di dada |
| Segi empat, satu titik | Segitiga di dada, runcing di punggung |
| Pashmina | Menyilang dari satu sisi ke bahu seberang |
| Bergo olahraga | Pendek sampai pangkal bahu |
| Khimar Prancis | Depan runcing, sebagian diikat di tengkuk |
| Khimar | Jatuh seperti tenda, sebagian bertingkat dua |
| Niqab | Pita dahi dan cadar terpisah, sebagian beda warna |

Sebaran: Muslim ±87 %; muslimah dewasa berniqab ±20 % sesuai arahan proyek (bukan angka sensus). Keluarga tokoh tetap memakai rambut dan warna yang sudah disetujui.

Bentuk dicocokkan dengan tiga berkas rujukan dari pemilik proyek (112 foto hijab dan niqab, 48 foto jatuhnya kain di bahu, panduan wajah Indonesia). Tidak ada foto, wajah atau nama toko yang disalin ke aset.

## Pemeriksaan

```powershell
& $Godot --headless --path . -- --character-atlas --cek-warga --orang=40
& $Godot --path . -- --character-atlas --warga-potret --mode=jilbab --baris=2 --putar=150
```

`--cek-warga` menggagalkan: aurat terbuka, kaki keluar kain ≥2 mm, lapis rok bersilang, lengan menembus hijab ≥12 mm, garis bahu naik atau berundak, permukaan dada dan lengan patah ≥55° di sambungan, ukuran wajah menyimpang >10 % dari studi (sudut mata dalam anak >25 %). Uji bahu dibuktikan gagal (87°) saat penyatuan bahu dimatikan. Panjang langkah oleh rok adalah batas geometri, bukan hasil studi gaya jalan.

## Sumber

- Cerda, Mahadevan, Pasini. *The elements of draping.* PNAS 2004;101:1806–10. [doi](https://doi.org/10.1073/pnas.0307160101)
- Meskers dkk. *In vivo estimation of the glenohumeral joint rotation center.* J Biomech 1998;31:93–6. [doi](https://doi.org/10.1016/s0021-9290(97)00101-2)
- Liwin dkk. BMC Public Health 2022 (tinggi dan IMT Indonesia). [doi](https://doi.org/10.1186/s12889-022-13379-3)
- Hartono. Int J Ind Ergon 2018;64:89–101. [doi](https://doi.org/10.1016/j.ergon.2018.01.004)
- Chuan, Hartono, Kumar. Int J Ind Ergon 2010;40:757–66 (lebar bahu dan pinggul; dibaca dari kutipan pencarian). [doi](https://doi.org/10.1016/j.ergon.2010.05.001)
- Alam dkk. PLoS One 2015 (bentuk wajah). [doi](https://doi.org/10.1371/journal.pone.0142914)
- Ukuran wajah, dikutip lewat panduan wajah pemilik proyek: Arsyad & Pintadi (Mutiara Medika 2007), Ifamela dkk. (Universitas Airlangga), Prasetyono & Moegni (Med J Indones 2009), Hasibuan dkk. (Bandung), data klinik Samarinda (J Kedokteran Mulawarman 2021), anak sekolah Semarang (Universitas Diponegoro)
- [Anatomi deltoid, StatPearls NBK537056](https://www.ncbi.nlm.nih.gov/books/NBK537056/)
