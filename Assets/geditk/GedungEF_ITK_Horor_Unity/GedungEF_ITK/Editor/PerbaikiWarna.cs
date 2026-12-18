// Gedung E & F ITK - Perbaiki Warna & Tekstur.
// Kadang importer OBJ Unity memasang material ke bagian mesh yang salah, atau tekstur belum siap saat model diimpor
// (akibatnya: huruf E/F ikut tosca, pohon & aspal jadi putih). Alat ini membaca file .obj aslinya, mencocokkan setiap
// sub-mesh di scene dengan bagian aslinya (ukuran, posisi, jumlah segitiga), lalu memasang material yang benar
// (disimpan di folder GedungEF_ITK/Generated) lengkap dengan teksturnya.
// Menu: Gedung E & F ITK > Perbaiki Warna & Tekstur (huruf, pohon, aspal)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GedungE.EditorTools
{
    public static class PerbaikiWarna
    {
        // Warna yang diminta: huruf gedung hitam, aspal (parkiran & jalan) gelap/hitam.
        // Angka ini dikalikan dengan tekstur (1 = tekstur apa adanya).
        static readonly Dictionary<string, Color> WarnaKhusus = new Dictionary<string, Color>
        {
            { "Huruf_Gelap", new Color(0.03f, 0.03f, 0.035f) },
            { "Aspal",       new Color(0.50f, 0.50f, 0.52f) },
            { "Daun",        new Color(0.95f, 1.00f, 0.90f) },
        };

        class Bagian { public string grup, mat; public Vector3 min = Vector3.one * float.MaxValue, max = Vector3.one * float.MinValue; public int segitiga; }
        class DataObj { public readonly Dictionary<string, List<Bagian>> perGrup = new Dictionary<string, List<Bagian>>(); public readonly List<Bagian> semua = new List<Bagian>(); }

        [MenuItem("Gedung E & F ITK/Perbaiki Warna & Tekstur (huruf, pohon, aspal)", priority = 6)]
        static void Menu()
        {
            int jumlahMesh, diganti, dipindah;
            bool ok = Jalankan(true, out jumlahMesh, out diganti, out dipindah);
            if (!ok)
            {
                EditorUtility.DisplayDialog("Perbaiki Warna", "Tidak ada Gedung E & F di scene ini.\nPasang dulu lewat Gedung E & F ITK > Mode Horor (The Lab Nightmare)...", "OK");
                return;
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Perbaiki Warna",
                string.Format("Selesai.\n\n{0} bagian model diperiksa, {1} material dipasang ulang, {2} di antaranya sebelumnya salah tempat.\n\n" +
                              "Huruf E/F: hitam\nPohon: tekstur daun hijau\nAspal parkiran & jalan: gelap\n\nTekan Ctrl+S untuk menyimpan scene.", jumlahMesh, diganti, dipindah), "OK");
        }

        /// <summary>Dipanggil juga otomatis di akhir PASANG Mode Horor.</summary>
        public static bool Jalankan(bool pakaiUndo, out int jumlahMesh, out int diganti, out int dipindah)
        {
            jumlahMesh = 0; diganti = 0; dipindah = 0;
            var cacheObj = new Dictionary<string, DataObj>();
            var cacheMat = new Dictionary<string, Material>();
            var petaLamaKeBaru = new Dictionary<Material, Material>();
            bool adaGedung = false;

            var semuaRenderer = CariObjek.Semua<MeshRenderer>(true);
            try
            {
                for (int ri = 0; ri < semuaRenderer.Length; ri++)
                {
                    var r = semuaRenderer[ri];
                    if (r == null) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    var mesh = mf ? mf.sharedMesh : null;
                    if (mesh == null) continue;
                    string pathObj = AssetDatabase.GetAssetPath(mesh);
                    if (string.IsNullOrEmpty(pathObj) || !pathObj.Replace('\\', '/').Contains("GedungEF_ITK") ||
                        !pathObj.EndsWith(".obj", StringComparison.OrdinalIgnoreCase)) continue;
                    adaGedung = true;

                    if (ri % 25 == 0)
                        EditorUtility.DisplayProgressBar("Perbaiki Warna", "Memeriksa " + r.name, (float)ri / semuaRenderer.Length);

                    DataObj data;
                    if (!cacheObj.TryGetValue(pathObj, out data)) { data = BacaObj(pathObj); cacheObj[pathObj] = data; }
                    if (data == null) continue;
                    string folderModel = Path.GetDirectoryName(pathObj).Replace('\\', '/');
                    string folderRoot = Path.GetDirectoryName(folderModel).Replace('\\', '/');

                    List<Bagian> kandidat;
                    if (!data.perGrup.TryGetValue(r.gameObject.name, out kandidat) && !data.perGrup.TryGetValue(mesh.name, out kandidat))
                        kandidat = data.semua;

                    var mats = r.sharedMaterials;
                    bool ubah = false;
                    int n = mesh.subMeshCount;
                    // model diperbarui (bagian baru ditambah/dihapus): samakan jumlah slot material dengan jumlah sub-mesh
                    if (mats.Length != n) { Array.Resize(ref mats, n); ubah = true; }
                    for (int i = 0; i < n; i++)
                    {
                        var lama = mats[i];
                        if (lama != null && !BolehDiganti(lama)) continue;
                        jumlahMesh++;

                        string namaLama = lama != null ? lama.name.Replace(" (Instance)", "") : "";
                        string nama = namaLama;
                        var cocok = Cocokkan(mesh, i, kandidat);
                        if (cocok != null && cocok.mat != nama && GedungEMaterialFix.Tabel.ContainsKey(cocok.mat)) { nama = cocok.mat; dipindah++; }
                        if (string.IsNullOrEmpty(nama)) continue;

                        var baru = MaterialBenar(nama, folderModel, folderRoot, cacheMat);
                        if (baru == null) continue;
                        if (lama != null && (cocok == null || cocok.mat == namaLama)) petaLamaKeBaru[lama] = baru;
                        if (baru != lama) { mats[i] = baru; ubah = true; diganti++; }
                    }
                    if (ubah)
                    {
                        if (pakaiUndo) Undo.RecordObject(r, "Perbaiki Warna Gedung E & F");
                        r.sharedMaterials = mats;
                        EditorUtility.SetDirty(r);
                    }
                }

                // komponen (saklar lampu, pengatur lampu, dll.) yang menyimpan material lama ikut diarahkan ke material baru
                if (petaLamaKeBaru.Count > 0)
                    foreach (var mb in CariObjek.Semua<MonoBehaviour>(true))
                    {
                        if (mb == null) continue;
                        var so = new SerializedObject(mb);
                        var it = so.GetIterator();
                        bool ganti = false;
                        while (it.Next(true))
                        {
                            if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                            var m = it.objectReferenceValue as Material;
                            Material nm;
                            if (m != null && petaLamaKeBaru.TryGetValue(m, out nm) && nm != m) { it.objectReferenceValue = nm; ganti = true; }
                        }
                        if (ganti)
                        {
                            if (pakaiUndo) Undo.RecordObject(mb, "Perbaiki Warna Gedung E & F");
                            so.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(mb);
                        }
                    }
                AssetDatabase.SaveAssets();
            }
            finally { EditorUtility.ClearProgressBar(); }

            Debug.Log(string.Format("[Gedung EF] Perbaiki warna: {0} bagian diperiksa, {1} material dipasang ulang, {2} sebelumnya salah tempat.", jumlahMesh, diganti, dipindah));
            return adaGedung;
        }

        // Hanya material bawaan model (.obj) atau material dasar buatan alat ini yang diganti.
        // Varian khusus (Cat_Mobil_Merah, Lampu_Mati, Slide_E, Layar_CCTV_Nyala, dll.) dibiarkan.
        // Model .obj Gedung E & F diimpor ulang (mis. setelah diperbarui) -> warna di scene yang terbuka diperbaiki otomatis.
        class Otomatis : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] diimpor, string[] dihapus, string[] dipindah, string[] asal)
            {
                foreach (var p in diimpor)
                {
                    string q = p.Replace('\\', '/');
                    if (!q.Contains("GedungEF_ITK/Model/") || !q.EndsWith(".obj", StringComparison.OrdinalIgnoreCase)) continue;
                    EditorApplication.delayCall -= JalankanOtomatis;
                    EditorApplication.delayCall += JalankanOtomatis;
                    return;
                }
            }
        }

        static void JalankanOtomatis()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            int a, b, c;
            try
            {
                if (Jalankan(false, out a, out b, out c) && b > 0)
                    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            catch (Exception e) { Debug.LogWarning("[Gedung EF] Perbaiki warna otomatis dilewati: " + e.Message); }
        }

        static bool BolehDiganti(Material m)
        {
            string p = AssetDatabase.GetAssetPath(m).Replace('\\', '/');
            if (p.EndsWith(".obj", StringComparison.OrdinalIgnoreCase)) return true;
            string nama = m.name.Replace(" (Instance)", "");
            if (nama.StartsWith("Slide_") || nama == "Air") return false;
            return p.Contains("GedungEF_ITK/Generated/") && GedungEMaterialFix.Tabel.ContainsKey(nama);
        }

        static Material MaterialBenar(string nama, string folderModel, string folderRoot, Dictionary<string, Material> cache)
        {
            Material m;
            if (cache.TryGetValue(nama, out m)) return m;
            GedungEMaterialFix.Info info;
            if (!GedungEMaterialFix.Tabel.TryGetValue(nama, out info)) { cache[nama] = null; return null; }

            Color khusus;
            if (WarnaKhusus.TryGetValue(nama, out khusus))
            {
                info.warna = khusus;
                if (nama == "Huruf_Gelap") { info.smooth = 0.35f; info.metal = 0f; }
                if (nama == "Aspal") info.smooth = 0.15f;
            }

            string folderGen = folderRoot + "/Generated";
            if (!AssetDatabase.IsValidFolder(folderGen)) AssetDatabase.CreateFolder(folderRoot, "Generated");
            string p = folderGen + "/" + nama + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("HDRP/Lit");
                m = new Material(sh) { name = nama };
                AssetDatabase.CreateAsset(m, p);
            }
            Texture tex = string.IsNullOrEmpty(info.tekstur) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(folderModel + "/" + info.tekstur);
            Texture nrm = string.IsNullOrEmpty(info.normal) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(folderModel + "/" + info.normal);
            if (!string.IsNullOrEmpty(info.tekstur) && tex == null)
                Debug.LogWarning("[Gedung EF] Tekstur " + info.tekstur + " tidak ditemukan di " + folderModel);
            GedungEMaterialFix.Terapkan(m, info, tex, nrm);
            if (info.emisi && tex && m.HasProperty("_EmissionMap"))
            {
                m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", Color.white * 0.9f);
            }
            EditorUtility.SetDirty(m);
            cache[nama] = m;
            return m;
        }

        // Cari bagian .obj yang paling mirip dengan sub-mesh ke-i (ukuran kotak pembatas, posisi, jumlah segitiga).
        static Bagian Cocokkan(Mesh mesh, int i, List<Bagian> kandidat)
        {
            if (kandidat == null || kandidat.Count == 0) return null;
            Vector3 bMin, bMax; int segitiga;
            if (!InfoSubMesh(mesh, i, out bMin, out bMax, out segitiga)) return null;
            Vector3 pusat = (bMin + bMax) * 0.5f, ukuran = bMax - bMin;
            bool adaBounds = ukuran.sqrMagnitude > 1e-8f;

            Bagian terbaik = null; float skorTerbaik = float.MaxValue;
            foreach (var k in kandidat)
            {
                Vector3 kp = (k.min + k.max) * 0.5f, ku = k.max - k.min;
                float skor = 0f;
                if (adaBounds)
                {
                    // importer OBJ Unity membalik sumbu X; coba semua kemungkinan cermin X/Z
                    float a = Mathf.Min((pusat - new Vector3(-kp.x, kp.y, kp.z)).magnitude, (pusat - kp).magnitude);
                    float b = Mathf.Min((pusat - new Vector3(kp.x, kp.y, -kp.z)).magnitude, (pusat - new Vector3(-kp.x, kp.y, -kp.z)).magnitude);
                    skor += Mathf.Min(a, b) + (ukuran - ku).magnitude;
                }
                int maks = Mathf.Max(1, Mathf.Max(segitiga, k.segitiga));
                skor += 3f * Mathf.Abs(segitiga - k.segitiga) / maks;
                if (skor < skorTerbaik) { skorTerbaik = skor; terbaik = k; }
            }
            return skorTerbaik < 2.5f ? terbaik : null;
        }

        static bool InfoSubMesh(Mesh mesh, int i, out Vector3 min, out Vector3 max, out int segitiga)
        {
            var d = mesh.GetSubMesh(i);
            segitiga = d.indexCount / 3;
            min = d.bounds.min; max = d.bounds.max;
            if ((max - min).sqrMagnitude > 1e-8f) return true;
            try
            {
                var v = mesh.vertices; var idx = mesh.GetIndices(i);
                if (v == null || idx == null || idx.Length == 0) return segitiga > 0;
                min = Vector3.one * float.MaxValue; max = Vector3.one * float.MinValue;
                foreach (int t in idx) { min = Vector3.Min(min, v[t]); max = Vector3.Max(max, v[t]); }
            }
            catch (Exception) { }
            return segitiga > 0;
        }

        static DataObj BacaObj(string pathAset)
        {
            string full = Path.GetFullPath(pathAset);
            if (!File.Exists(full)) return null;
            var data = new DataObj();
            var v = new List<Vector3>(200000);
            var peta = new Dictionary<string, Bagian>();
            string grup = "default", mat = "";
            var ci = CultureInfo.InvariantCulture;
            char[] spasi = { ' ', '\t' };
            foreach (var baris in File.ReadLines(full))
            {
                if (baris.Length < 2) continue;
                if (baris[0] == 'v' && baris[1] == ' ')
                {
                    var t = baris.Split(spasi, StringSplitOptions.RemoveEmptyEntries);
                    v.Add(new Vector3(float.Parse(t[1], ci), float.Parse(t[2], ci), float.Parse(t[3], ci)));
                }
                else if (baris[0] == 'g' && baris[1] == ' ') grup = baris.Substring(2).Trim();
                else if (baris.StartsWith("usemtl ")) mat = baris.Substring(7).Trim();
                else if (baris[0] == 'f' && baris[1] == ' ')
                {
                    string kunci = grup + "\n" + mat;
                    Bagian b;
                    if (!peta.TryGetValue(kunci, out b))
                    {
                        b = new Bagian { grup = grup, mat = mat };
                        peta[kunci] = b; data.semua.Add(b);
                        List<Bagian> l;
                        if (!data.perGrup.TryGetValue(grup, out l)) { l = new List<Bagian>(); data.perGrup[grup] = l; }
                        l.Add(b);
                    }
                    var t = baris.Split(spasi, StringSplitOptions.RemoveEmptyEntries);
                    int sudut = 0;
                    for (int k = 1; k < t.Length; k++)
                    {
                        string s = t[k]; int garis = s.IndexOf('/');
                        int idx = int.Parse(garis < 0 ? s : s.Substring(0, garis), ci);
                        idx = idx < 0 ? v.Count + idx : idx - 1;
                        if (idx < 0 || idx >= v.Count) continue;
                        b.min = Vector3.Min(b.min, v[idx]); b.max = Vector3.Max(b.max, v[idx]);
                        sudut++;
                    }
                    if (sudut >= 3) b.segitiga += sudut - 2;
                }
            }
            return data;
        }
    }
}
