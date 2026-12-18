# Model 3D Gedung Laboratorium Terpadu 2 - Institut Teknologi Kalimantan (ITK)
Siap digunakan di **Unity Engine** (Built-in Render Pipeline, URP, maupun HDRP) dengan skala dunia nyata (**1 unit = 1 meter**).

## Isi Paket ZIP
1. `LabTerpadu2_ITK.obj` — Mesh 3D lengkap eksterior & interior 3 lantai berbentuk huruf **L** sesuai denah lantai 2 & lantai 3 serta foto referensi.
2. `LabTerpadu2_ITK.mtl` — Definisi material (Fasad ACP Kuning Emas `#F5B800`, Panel Ornamen Dayak, Beton Putih, Kaca Jendela Transparan, Kisi-kisi Louver Abu-abu, Baja Galvanis, Lantai Keramik, dll.).
3. `ITKLabBuildingImporter.cs` — Script otomatis **Unity Editor** untuk mengatur transparansi kaca, efek metalik ACP kuning, menambahkan `MeshCollider` pada lantai/tangga/dinding, dan membuat **Prefab**.
4. `Preview_3D_LabTerpadu2_ITK.png` — Gambar pratinjau sudut isometrik model 3D.

## Cara Menggunakan di Unity Engine
1. Ekstrak file ZIP ini.
2. Buat folder baru di dalam jendela **Project** Unity Anda, misalnya `Assets/ITK_LabTerpadu2/`.
3. Seret (*drag & drop*) file `LabTerpadu2_ITK.obj` dan `LabTerpadu2_ITK.mtl` ke dalam folder `Assets/ITK_LabTerpadu2/`.
4. Buat subfolder bernama `Editor` di dalamnya (`Assets/ITK_LabTerpadu2/Editor/`) lalu masukkan file `ITKLabBuildingImporter.cs` ke dalam folder `Editor` tersebut.
5. Di menu bar atas Unity, klik **Tools > ITK Lab Terpadu 2 > Setup Model & Create Prefab**.
6. Gedung akan otomatis muncul di Scene lengkap dengan **MeshCollider** (siap dipakai untuk jalan kaki *First-Person / Third-Person / VR Walkthrough* dari Jembatan Penghubung, masuk ke koridor, naik tangga antar lantai, hingga masuk ke ruang-ruang laboratorium).
