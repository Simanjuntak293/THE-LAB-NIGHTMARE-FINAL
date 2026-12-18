# Model 3D — Gedung Laboratorium Terpadu 2, Institut Teknologi Kalimantan (versi 3)

Versi ini disusun ulang dari **papan denah evakuasi lantai 2 dan 3** (hal. 8 & 34 PDF g50)
dan **seluruh 50 foto survei**, ditambah foto udara & foto entrance yang dikirim sebelumnya.
Setiap elemen penting di bawah ini bisa dicocokkan langsung dengan nomor halaman fotonya.

---

## 1. Apa yang berubah dari versi sebelumnya

| Bagian | Versi 3 | Dasar |
|---|---|---|
| Tata letak | Mengikuti denah: sayap timur ±56 m, sayap utara ±44 m, grid kolom ±6 m, koridor tulang punggung menerus ke jembatan | Denah hal. 8 & 34 |
| **Tanah di lantai 1** | Di sisi selatan tanah berumput naik ±1,8 m menutupi setengah lantai 1, dipisah parit kering bergrill dari dinding | Foto hal. 50 |
| Lereng barat | Halaman bawah (parkir motor) setinggi lantai 1, talud beton miring naik 4,2 m ke dataran atas, saluran drainase bergrill di puncak, deret bolder kuning-hitam | Hal. 47, 49 |
| Jembatan | Kelanjutan koridor utama, keluar dari sudut barat di **lantai 2**, ±21 m, beratap pelat beton, kolom bulat, dinding pagar masif + pegangan stainless | Denah + hal. 10, 46, 49 |
| Papan nama | Rangka kuning tua **miring keluar**, sirip vertikal abu, huruf timbul **LABORATORIUM / TERPADU 2** | Hal. 48, 49 |
| Blok entrance | Massa ACP kuning trapesium (melebar ke atas) di atas lantai 3, 4 kolom kuning, screen ornamen motif (pita diagonal + ubin motif) di galeri lt. 2–3 | Hal. 1, 45, 48 |
| Fasad panjang | Galeri servis dengan **sirip kayu coklat** dua lapis, balok kantilever putih, pilaster menerus, deretan **AC outdoor** | Hal. 44, 50 |
| Atap | Dek atap berpagar sirip coklat + **atap metal di atas tiang baja ramping** dengan lisplang | Hal. 49, 50 |
| Koridor halaman | Lt. 1 terbuka (kolom + kisi aluminium di atas), lt. 2–3 jendela nako (jalusi) | Hal. 3, 21, 31 |
| Lift | Di lobi pertemuan koridor, berhadapan dengan jembatan, lantai 1–2–3 | Hal. 14, 35 |
| Tangga | 3 tangga putar-balik dengan dinding pagar masif & pegangan | Hal. 20, 23 |
| Tekstur | 17 tekstur (keramik, epoksi, plafon, ACP, beton, talud, rumput, aspal, paving, kayu, atap metal, grill, karpet) | — |

---

## 2. Tentang lantai 1 yang "ada tanahnya"

Foto hal. 50 memperlihatkan fasad panjang dengan **tanah berumput dan deret bolder
berada sekitar setengah tinggi lantai 1**; jendela lantai 1 hanya terlihat bagian atasnya,
di balik parit sempit. Foto hal. 47 dan 49 memperlihatkan sisi lain: halaman parkir motor
berada **setinggi lantai 1**, sedangkan jalan & parkir mobil ada di dataran yang lebih tinggi
— setinggi lantai 2 — dan dihubungkan ke gedung lewat jembatan.

Jadi model ini memakai tapak berkontur:

| Area | Ketinggian |
|---|---|
| Lantai 1, halaman bawah barat, taman dalam | ±0,00 |
| Gundukan tanah sisi selatan (lantai 1 setengah tertanam) | +1,80 |
| Dataran atas barat (jalan, parkir mobil, ujung jembatan) | +4,20 = lantai 2 |
| Lantai 2 / lantai 3 / dek atap | +4,20 / +8,40 / +12,60 |

Denah lantai 1 tidak ada di PDF, jadi **pembagian ruang lantai 1 mengikuti grid dan core
lantai di atasnya**, dan fungsi ruangnya saya asumsikan (lihat bagian 7).

---

## 3. Isi paket

```
LabTerpadu2_ITK/
├─ model/
│  ├─ LabTerpadu2_ITK.obj / .mtl    gedung + tapak + perabot (±163 rb verteks, 92 objek)
│  ├─ tekstur/                      17 tekstur PNG
│  └─ pintu/
│     ├─ Pintu_Kayu.obj             pintu ruang lab, kaca intip vertikal (hal. 41)
│     ├─ Pintu_Ganda_Daun.obj       daun pintu ganda kayu (hal. 43)
│     ├─ Pintu_Kisi.obj             pintu kisi putih toilet/janitor/shaft (hal. 29)
│     ├─ Pintu_Kaca.obj             pintu kaca rangka aluminium (hal. 22)
│     ├─ Pintu_Kaca_Ganda_Daun.obj  daun pintu kaca entrance
│     ├─ Pintu_WC.obj               pintu bilik WC krem (hal. 26)
│     ├─ Pintu_Lift_Daun.obj        daun pintu lift stainless (hal. 35)
│     ├─ Kabin_Lift.obj             kabin lift bercermin
│     ├─ pintu.mtl + tekstur/
│     └─ penempatan_pintu.json      116 pintu + 6 daun lift + kabin + titik panggil
├─ unity/
│  ├─ DoorController.cs             animasi pintu ayun
│  ├─ LiftController.cs             kabin naik-turun + pintu geser
│  ├─ PemainSederhana.cs            karakter orang-pertama untuk uji jalan
│  └─ Editor/PenempatanPintu.cs     pasang semua pintu & lift sekali klik
├─ denah/denah_lantai_1..3.png      denah berlabel yang dirender dari model
├─ pratinjau/                       14 render (eksterior & interior, nama file = no. foto acuan)
└─ README.md
```

---

## 4. Import ke Unity

**a. Masukkan berkas** — salin folder `model/` utuh ke `Assets/LabTerpadu2/`
(jangan pisahkan `.obj`, `.mtl`, dan folder `tekstur/`). Salin `unity/*.cs` ke
`Assets/Scripts/`, dan `PenempatanPintu.cs` ke folder bernama **`Editor`**.

**b. Setting import model gedung**

| Opsi | Nilai |
|---|---|
| Scale Factor | `1` |
| Generate Colliders | ✅ |
| Normals | `Import` |
| Index Format | `Auto` (model > 65 rb verteks per objek di beberapa grup) |
| Material Creation Mode | `Standard` / `Import via MaterialDescription` |

Seret ke Scene di posisi `(0,0,0)`. Material kaca (`kaca`, `kaca_es`) set *Rendering Mode*
ke **Transparent** atau **Fade** supaya tembus pandang.

**c. Prefab pintu & lift** — import 8 model di `model/pintu/` (Scale Factor 1,
Generate Colliders ✅), seret masing-masing ke Scene sekali lalu kembali ke Project untuk
dijadikan Prefab. Jangan ubah posisi mesh — titik (0,0,0) tiap daun adalah engselnya.

**d. Pasang semua pintu & lift** — menu **ITK → Tempatkan Pintu dan Lift Lab Terpadu 2**:

1. *Gedung (di Scene)* → objek `LabTerpadu2_ITK` dari Hierarchy
2. *penempatan_pintu.json* → file JSON
3. Isi 8 slot prefab → **Tempatkan Semua**

Hasilnya 80 daun pintu (ruang, pintu ganda, kisi, kaca entrance) + 36 pintu bilik WC +
6 daun pintu lift + kabin, semua
sudah ber-script, menjadi anak dari model gedung.

> Model berisi objek kecil **`PENANDA_SUMBU_X_jangan_dihapus`** di bawah tanah. Editor tool
> memakainya untuk mendeteksi otomatis apakah Unity membalik sumbu X saat mengimpor OBJ,
> lalu menyesuaikan posisi, rotasi, dan arah buka semua pintu. Jangan dihapus.

**e. Uji jalan**

1. GameObject kosong `Pemain`, **tag `Player`**, tambah **Character Controller**
   (Height 1.8, Radius 0.3) + `PemainSederhana`.
2. Main Camera jadi anak `Pemain`, posisi lokal `(0, 1.6, 0)`.
3. Taruh `Pemain` di parkir motor depan blok kuning: sekitar `(-6, 1, -7)`.
4. **Play** — WASD jalan, mouse lihat, Shift lari.

---

## 5. Kontrol pintu & lift

- **Pintu** membuka sendiri saat didekati (mode `Otomatis`), mengayun **ke dalam ruang
  tujuan** sesuai data `arahBuka`. Mode lain: `TekanTombol` (tombol **E**) atau `Keduanya`.
- **Lift**: berdiri di depan pintu lift di lantai mana pun → kabin datang, pintu menggeser.
  Di dalam kabin tekan **PageUp / PageDown** untuk naik/turun satu lantai; pemain ikut
  terangkut. Dari script: `lift.PanggilKe(0|1|2)`.

---

## 6. Daftar barang yang dimodelkan (dari foto)

| Barang | Lokasi di model | Foto |
|---|---|---|
| Kursi tunggu besi 4 dudukan | lobi lift, koridor, lobi utama, ruang loker | hal. 14, 16, 31, 37 |
| APAR + rambu segitiga merah + poster | koridor dekat tangga, lift, tiap ±15 m; 3 unit di Lab K3 | hal. 33, 40 |
| Tong sampah hijau 240 L, tong merah tutup ayun, tong kuning-hitam | koridor, lobi lift, bordes tangga | hal. 20, 30, 33 |
| Papan pengumuman berlatar kuning, peta evakuasi, rambu exit, dilarang merokok | koridor, samping lift, atas tangga | hal. 8, 34, 35, 43 |
| Lampu TL batten, cable tray ganda | plafon koridor | hal. 13, 21, 31 |
| Lift stainless berbingkai abu + panel tombol | lobi lift tiap lantai | hal. 14, 35 |
| Meja lab island epoksi hitam + kabinet abu + rak reagen + bak cuci | 101, 102, 104, 201, 202, 203, 204, 206, 301 | hal. 22 |
| Meja dinding + mikroskop, neraca, oven, komputer | semua lab | hal. 39, 42 |
| Kursi lab bulat, kulkas putih, lemari kaca, lemari asam, kipas exhaust | lab | hal. 39, 42 |
| AC split + grill AC + lampu panel di plafon gantung | semua ruang | hal. 12, 18, 22, 39 |
| Meja komputer + monitor + CPU + kursi kantor jaring | 303, 304, 305 | hal. 9, 12 |
| Rak server berkabel LAN biru | 303, 304, ruang panel | hal. 24 |
| Bilik kantor dinding kaca | 308 Smart City, ruang kepala 205 | hal. 12, 15, 18 |
| Meja panjang + kursi | 207 seminar, 108 rapat | hal. 17 |
| Bilik uji sensori | 204 Lab Teknologi Pangan | hal. 41 (papan "Lab Divisi Sensory") |
| Loker kayu 4×4 di atas palet | ruang loker, studio | hal. 36 |
| Panel listrik dinding | ruang panel, lobi lift | hal. 19, 33 |
| Bilik WC krem + kloset duduk + jet shower + tisu | 12 ruang toilet (pria & wanita, 2 core × 3 lantai) | hal. 25, 26 |
| Urinoir berderet | 6 toilet pria | hal. 27 |
| Meja wastafel + cermin lebar + sabun + dispenser tisu hitam + pot tanaman | 12 ruang toilet | hal. 28 |
| Wastafel gantung | lobi tiap core toilet | hal. 32 |
| Pintu kisi putih | toilet, janitor 309, shaft | hal. 29 |
| Tangga monyet + lubang atap | janitor utara lt. 3 | hal. 11 |
| Unit AC outdoor | galeri servis | hal. 44, 50 |
| Bolder beton kuning-hitam | tepi dataran atas, gundukan selatan, depan entrance | hal. 47–50 |
| Sepeda motor (±45), kerucut lalu lintas, rambu P | halaman bawah, dataran atas | hal. 1, 47, 48, 50 |
| Tangga-ram berpegangan di talud, saluran drainase bergrill | lereng barat | hal. 47 |
| Mobil, jalan, tiang lampu, tiang listrik, pohon | dataran atas | hal. 10, 47 |
| Gedung tetangga kaca gelap + kotak kuning (massa sederhana) | dataran atas barat | hal. 10 |

---

## 7. Daftar ruang

**Lantai 3** (denah hal. 8): 301 Lab Fisika Lanjut · 302 Lab Elektronika dan Robotika ·
303 Lab Komputasi Tinggi · 304 Lab Telekomunikasi dan Jaringan Komputer ·
305 Lab Pengembangan Perangkat Lunak · 306 Studio Perencanaan Tata Ruang ·
307 Studio Arsitektur dan Desain · 308 Lab Pusat Penelitian Smart City · 309 Toilet/Janitor

**Lantai 2** (denah hal. 34): 201 Lab Pusat Penelitian Energi · 202 Lab Kimia Material ·
203 Lab Pusat Penelitian Pangan Pertanian · 204 Lab Teknologi Pangan · 205 Kantor Administrasi ·
206 Lab Rekayasa Keselamatan · 207 Ruang Seminar · 208 Mushola · 209 Toilet/Janitor

**Lantai 1** (asumsi, tidak ada denah): Lobi Utama · Ruang Loker dan Penitipan ·
Ruang Panel Listrik dan Server · R.101–R.105 Laboratorium · R.106 Kelas Serbaguna ·
R.107 Ruang Dosen · R.108 Ruang Rapat · Toilet

---

## 8. Asumsi yang perlu diketahui dosen

- **Dimensi** direkonstruksi dari proporsi denah (tidak ada gambar kerja berskala):
  grid kolom ±6 m, kedalaman ruang 11,4 m (sayap timur) / 10,8 m (sayap utara),
  koridor 2,4 m, galeri servis 1,8 m, tinggi antar lantai 4,2 m.
- **Lift**: denah tidak memberi label lift. Dua kotak bertanda X di samping toilet
  dimodelkan sebagai **shaft ME**, sedangkan lift ditempatkan di lobi pertemuan koridor
  yang sesuai dengan foto lobi lift luas berkursi tunggu (hal. 14).
- Papan denah lantai 2 menulis "207" dua kali; ruang sempit di sayap timur saya tafsirkan
  sebagai **208 Mushola** karena 208 ada di legenda tetapi tidak di gambar.
- Fungsi ruang lantai 1 diasumsikan (lihat atas).
- Perabot dan peralatan bersifat representatif (jenis dan susunannya mengikuti foto,
  jumlah per ruang disesuaikan ukuran ruang).

Kalau ada gambar DED, denah lantai 1, atau ukuran lapangan, kirimkan — model bisa
disesuaikan supaya dimensinya tepat.
