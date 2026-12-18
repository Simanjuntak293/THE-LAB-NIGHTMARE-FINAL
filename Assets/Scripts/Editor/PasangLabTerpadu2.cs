using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using GedungE;

/// Menu: Tools > The Lab Nightmare > Pasang Lab Terpadu 2 (+ jeriken bensin)
/// - Model Lab Terpadu 2 ITK (versi 3) dipasang di sebelah timur area Gedung E & F (lahannya menyambung).
/// - Model dibalik sumbu X lewat Transform (skala -1) supaya arah gedung sesuai aslinya (importer OBJ Unity membalik X).
/// - Warna material dibaca dari LabTerpadu2_ITK.mtl (kaca dibuat transparan). Semua bagian diberi MeshCollider.
/// - Jeriken bensin (fuelcan_LP.fbx, model unduhan, apa adanya) di lobi lantai 1: item cerita "Bensin".
/// Dipanggil juga otomatis oleh tombol PASANG Mode Horor.
public static class PasangLabTerpadu2
{
    const string NAMA_ROOT = "GedungEF_ITK_Horor";
    const string NAMA_LAB = "LabTerpadu2_ITK";
    const string NAMA_ISI = "LabTerpadu2_Isi";
    public const string FOLDER_LAB = "Assets/Models/LabTerpadu2";
    public const string FOLDER_BENSIN = "Assets/Models/Bensin";

    // posisi lab terhadap root Mode Horor: gedung lab ±15 m di timur parkiran Gedung E, lantai 1 lab sejajar tanah (y = 0),
    // pintu masuk lab (menghadap barat) sejajar parkiran.
    public static Vector3 posisiLab = new Vector3(62f, 0f, 28f);
    // bagian lahan bawaan model lab yang disembunyikan (lahan diratakan & diganti rumput hijau Gedung E & F)
    // (Tapak_Tangga_Ram tetap tampil: ram/tangga landai dari tanggul ke bawah, sesuai foto survei)
    static readonly string[] SEMBUNYIKAN = { "Tapak_Luar", "Tapak_Kontur", "Tapak_Jalan_Parkir", "Tapak_Vegetasi", "Tapak_Drainase",
                                             "Tapak_Bolder", "Konteks_Gedung_Tetangga", "PENANDA_" };
    // tanggul rumput (koordinat file OBJ lab): ujung barat jembatan penghubung berdiri di atas tanah tinggi +4.20 m
    // seperti aslinya (foto: jembatan dari jalan atas ke lantai 2, ram berpagar, bolder kuning-hitam di tepi).
    const float TANGGUL_Y = 4.18f;                       // 2 cm di bawah lantai jembatan supaya tidak berkedip
    static readonly Rect TANGGUL_ATAS = Rect.MinMaxRect(-27f, -50f, -19.5f, 18f);   // x, z puncak tanggul
    static readonly Rect TANGGUL_KAKI = Rect.MinMaxRect(-33f, -56f, -15.05f, 24f);  // x, z kaki tanggul (lereng timur berhenti sebelum tangga luar x -14.9, supaya tangga tidak tertimbun)
    // area bermain (koordinat root Mode Horor): Gedung E & F + parkiran + pos satpam + Lab Terpadu 2, dikelilingi pohon
    public static Rect areaBermain = Rect.MinMaxRect(-60f, -68f, 135f, 112f);
    public static float jarakPohon = 5f;
    // titik jeriken di model lab (koordinat file OBJ): lobi lantai 1
    static readonly Vector3 TITIK_BENSIN = new Vector3(6.5f, 0f, -11f);

    [MenuItem("Tools/The Lab Nightmare/Pasang Lab Terpadu 2 (+ jeriken bensin)")]
    static void Menu()
    {
        var root = GameObject.Find(NAMA_ROOT);
        if (!root)
        {
            EditorUtility.DisplayDialog("Lab Terpadu 2", "Gedung E & F (Mode Horor) belum ada di scene.\nKlik PASANG di jendela Mode Horor dulu.", "OK");
            return;
        }
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Pasang Lab Terpadu 2");
        string pesan;
        PasangSemua(root.transform, out pesan);
        EditorUtility.DisplayDialog("Lab Terpadu 2", pesan + "\n\nTekan Ctrl+S untuk menyimpan scene.", "OK");
    }

    public static int PasangSemua(Transform root, out string pesan)
    {
        // pastikan versi terbaru file OBJ ikut ter-import (kalau file diganti saat Unity tidak me-refresh)
        string pathObj = FOLDER_LAB + "/LabTerpadu2_ITK.obj";
        if (File.Exists(pathObj))
        {
            string cap = File.GetLastWriteTimeUtc(pathObj).Ticks + "_" + new FileInfo(pathObj).Length;
            if (EditorPrefs.GetString("LabTerpadu2_ObjTerimpor", "") != cap)
            {
                AssetDatabase.ImportAsset(pathObj, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(FILE_PINTU, ImportAssetOptions.ForceUpdate);
                EditorPrefs.SetString("LabTerpadu2_ObjTerimpor", cap);
            }
        }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FOLDER_LAB + "/LabTerpadu2_ITK.obj");
        if (!model) { pesan = "Model " + FOLDER_LAB + "/LabTerpadu2_ITK.obj belum ada."; return 0; }

        foreach (var n in new[] { NAMA_LAB, NAMA_ISI, "Tanah_Lab_Hijau", "Pembatas_Pohon", "Tanggul_Jembatan", NAMA_PINTU, NAMA_APAR, NAMA_MEJA, NAMA_TONG, NAMA_PK, NAMA_PINTU_KACA, NAMA_ERLEN })
        {
            var lama = root.Find(n);
            if (lama) Undo.DestroyObjectImmediate(lama.gameObject);
        }

        // ---- gedung
        var lab = (GameObject)PrefabUtility.InstantiatePrefab(model);
        Undo.RegisterCreatedObjectUndo(lab, "Lab Terpadu 2");
        lab.name = NAMA_LAB;
        lab.transform.SetParent(root, false);
        lab.transform.localPosition = posisiLab;
        // Diputar 180 derajat (BUKAN skala -1): importer OBJ sudah membalik X supaya model tidak tercermin.
        // Skala -1 dulu membuat gedung tercermin (tulisan LABORATORIUM TERPADU terbaca terbalik).
        // Hasilnya titik OBJ (x, y, z) berada di posisiLab + (x, y, -z) -> pintu masuk tetap menghadap barat.
        lab.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        lab.transform.localScale = Vector3.one;

        var warna = BacaMtl(FOLDER_LAB + "/LabTerpadu2_ITK.mtl");
        var cache = new Dictionary<string, Material>();
        int nCol = 0;
        int nSembunyi = 0;
        foreach (var t in lab.GetComponentsInChildren<Transform>(true))
            if (t != lab.transform && SEMBUNYIKAN.Any(s => t.name.StartsWith(s))) { t.gameObject.SetActive(false); nSembunyi++; }
        foreach (var r in lab.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] ? mats[i].name : "";
                Material m;
                if (!cache.TryGetValue(n, out m))
                {
                    Info w;
                    m = warna.TryGetValue(n, out w) ? MaterialAsli.Polos(FOLDER_LAB + "/Materials/" + n + ".mat", w.warna, w.emisi) : mats[i];
                    cache[n] = m;
                }
                if (m) mats[i] = m;
            }
            r.sharedMaterials = mats;
            var mf = r.GetComponent<MeshFilter>();
            if (mf && mf.sharedMesh && !r.GetComponent<Collider>())
            {
                var mc = r.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                nCol++;
            }
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
        }

        // ---- lab lain yang dipasang manual di scene (mis. diseret dari Project) dinonaktifkan supaya tidak dobel
        int nDobel = 0;
        foreach (var go in root.gameObject.scene.GetRootGameObjects())
            if (go.name.StartsWith("LabTerpadu2") && go.activeSelf && PrefabUtility.GetCorrespondingObjectFromSource(go) == model)
            { Undo.RecordObject(go, "Nonaktifkan lab dobel"); go.SetActive(false); nDobel++; }

        // ---- tanah rumput hijau rata di bawah & sekitar lab (menyambung tanah Gedung E & F yang berakhir di x = 80)
        var tanahEF = root.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "Tanah" || r.name.StartsWith("Tanah__"));
        var matRumput = tanahEF ? tanahEF.sharedMaterial : MaterialAsli.Polos(FOLDER_LAB + "/Materials/Rumput_Lab.mat", new Color(0.3f, 0.5f, 0.2f), false);
        var tanah = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(tanah, "Tanah lab");
        tanah.name = "Tanah_Lab_Hijau";
        tanah.transform.SetParent(root, false);
        float tx0 = 80f, tx1 = areaBermain.xMax + 12f, tz0 = areaBermain.yMin - 12f, tz1 = areaBermain.yMax + 12f;
        tanah.transform.localPosition = new Vector3((tx0 + tx1) / 2f, -0.175f, (tz0 + tz1) / 2f);
        tanah.transform.localScale = new Vector3(tx1 - tx0, 0.25f, tz1 - tz0);
        tanah.GetComponent<Renderer>().sharedMaterial = matRumput;

        // ---- tanggul rumput di ujung barat jembatan penghubung (+ jalur paving & bolder kuning-hitam)
        System.Func<string, Material> matMtl = n =>
        {
            Material m; Info w;
            if (cache.TryGetValue(n, out m) && m) return m;
            m = warna.TryGetValue(n, out w) ? MaterialAsli.Polos(FOLDER_LAB + "/Materials/" + n + ".mat", w.warna, w.emisi) : null;
            cache[n] = m;
            return m;
        };
        int nBolder = BuatTanggul(root, matRumput, matMtl("paving") ?? matRumput, matMtl("bolder_kuning"), matMtl("bolder_hitam"));

        // ---- daun pintu ruangan (bukaan pintu dari PintuLab.json) + pintu lift stainless
        string infoPintu = BuatPintu(root, matMtl);

        // ---- erlenmeyer berisi cairan pemadam (pengisi APAR), muncul acak di meja-meja lab
        string infoErlen = BuatErlenmeyer(root, matMtl);

        // ---- pintu kaca geser lobi lantai 1 (akses jeriken): terkunci, butuh Keycard Lab Terpadu 2 dari Gedung F
        string infoKaca = BuatPintuKacaLab(root, matMtl);

        // ---- APAR yang bisa diambil & disemprotkan ke satpam (di tempat APAR koridor)
        string infoApar = BuatApar(root);

        // ---- meja lab kimia (Table_02) di R203 lantai 2, di depan deretan bangku
        string infoMeja = BuatMejaLab(root);

        // ---- tong sampah hijau (green-trash-bin-low-poly) di koridor & lobi toilet, ditata rapi
        string infoTong = BuatTong(root);

        // ---- monitor, keyboard & bangku lab (model asli kiriman) di semua ruang Lab Terpadu 2
        string infoPK = BuatPerabotKomputer(root);

        // ---- pembatas: pohon mengelilingi area bermain + dinding tak terlihat
        int nPohon = BuatPembatas(root, root.GetComponentsInChildren<Renderer>(true));

        // ---- isi: jeriken bensin
        var isi = new GameObject(NAMA_ISI);
        Undo.RegisterCreatedObjectUndo(isi, "Isi Lab Terpadu 2");
        isi.transform.SetParent(root, false);
        Physics.SyncTransforms();

        string infoBensin = "model belum ada di " + FOLDER_BENSIN;
        var mBensin = CariModel(FOLDER_BENSIN);
        if (mBensin)
        {
            Vector3 p = lab.transform.TransformPoint(new Vector3(-TITIK_BENSIN.x, TITIK_BENSIN.y, TITIK_BENSIN.z));
            BuatBensin(mBensin, isi.transform, p, root.rotation * Quaternion.Euler(0f, 35f, 0f));
            infoBensin = "di lobi lantai 1 Lab Terpadu 2";
        }

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        pesan = string.Format("Lab Terpadu 2 dipasang ±15 m di timur parkiran Gedung E ({0} collider).\nLahan diratakan: {3} bagian lahan/bukit/gedung tetangga disembunyikan, tanah rumput hijau.\n" +
                              "Tanggul rumput +4.2 m di ujung jembatan penghubung (jalur paving, ram berpagar, " + nBolder + " bolder kuning-hitam).\n" +
                              "Pintu: " + infoPintu + "\n" + "Pintu kaca lobi: " + infoKaca + "\n" + "Erlenmeyer: " + infoErlen + "\n" + "APAR: " + infoApar + "\n" + "Meja lab: " + infoMeja + "\n" + "Tong sampah: " + infoTong + "\n" + "Komputer & bangku: " + infoPK + "\n" +
                              "Pembatas: {4} pohon + dinding tak terlihat mengelilingi area bermain.\nMaterial: {1} warna dari LabTerpadu2_ITK.mtl\nJeriken bensin: {2}{5}",
            nCol, warna.Count, infoBensin, nSembunyi, nPohon, nDobel > 0 ? "\n" + nDobel + " Lab Terpadu 2 lama di scene dinonaktifkan (boleh dihapus)." : "");
        Debug.Log("[Lab Terpadu 2] " + pesan.Replace("\n", " | "));
        return 1;
    }

    /// Titik/arah di file OBJ lab -> relatif posisiLab di ruang root (lab diputar 180 derajat, importer membalik X).
    static Vector3 Obj(Vector3 p) { return new Vector3(p.x, p.y, -p.z); }

    // ------------------------------------------------------------------ pintu
    const string NAMA_PINTU = "Pintu_Lab_Terpadu2";

    // ------------------------------------------------------------------ meja lab kimia (chemistry-lab-table / Table_02.glb)
    const string NAMA_MEJA = "Meja_Lab_Kimia";
    const string FOLDER_MEJA = "Assets/Models/MejaLabKimia";
    const string FBX_MEJA = FOLDER_MEJA + "/MejaLab_Kimia.fbx";      // salinan FBX dari Table_02.glb (GLB asli di Asli~)
    const float SKALA_MEJA = 0.82f;                                   // daun meja setinggi ±0.98 m (asli 1.2 m)
    // jejak meja di ruang root-lab (x, z = -z OBJ): pulau x 22..27, z 10.77..12.9; lengan x 22..22.86, z 8.56..10.77
    static readonly Vector2 SUDUT_MEJA = new Vector2(22.0f, 8.56f);
    const float LANTAI2 = 4.2f;

    static Material MatMeja(string nama, Color warna, float metalik, float halus, string tekstur = null, Vector2? ulang = null, string peta = null)
    {
        string path = FOLDER_MEJA + "/Materials/" + nama + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool baru = m == null;
        if (baru) m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        m.SetColor("_BaseColor", warna); m.SetColor("_Color", warna);
        m.SetFloat("_Metallic", metalik); m.SetFloat("_Smoothness", halus);
        if (tekstur != null)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(FOLDER_MEJA + "/" + tekstur);
            if (t) { m.SetTexture("_BaseMap", t); m.SetTexture("_MainTex", t); m.SetTextureScale("_BaseMap", ulang ?? Vector2.one); }
        }
        if (peta != null)
        {
            var ti = AssetImporter.GetAtPath(FOLDER_MEJA + "/" + peta) as TextureImporter;
            if (ti && ti.sRGBTexture) { ti.sRGBTexture = false; ti.SaveAndReimport(); }
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(FOLDER_MEJA + "/" + peta);
            if (t) { m.SetTexture("_MetallicGlossMap", t); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetTextureScale("_BaseMap", ulang ?? Vector2.one); }
        }
        if (baru) { Directory.CreateDirectory(FOLDER_MEJA + "/Materials"); AssetDatabase.CreateAsset(m, path); }
        else EditorUtility.SetDirty(m);
        return m;
    }

    static string BuatMejaLab(Transform root)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_MEJA);
        if (!model) return "model " + FBX_MEJA + " belum ada";
        var marmer = MatMeja("Meja_Granit_BlackGalaxy", Color.white, 0f, 0.62f, "Granit_BlackGalaxy.png", new Vector2(5f, 5f));
        var plastik = MatMeja("Meja_Plastik_PutihAbu", new Color(0.873f, 0.84f, 0.775f), 0f, 0.15f);
        var nikel = MatMeja("Meja_Nikel", new Color(0.678f, 0.645f, 0.606f), 1f, 0.6f, null, new Vector2(2f, 2f), "Nikel_MetallicSmoothness.png");
        var hitam = MatMeja("Meja_Alas_Hitam", new Color(0.039f, 0.039f, 0.039f), 0f, 0.5f);
        System.Func<string, Material> peta = nm =>
        {
            nm = (nm ?? "").ToLowerInvariant();
            if (nm.Contains("marble") || nm.Contains("granite")) return marmer;
            if (nm.Contains("plastic")) return plastik;
            if (nm.Contains("nickel") || nm.Contains("metal")) return nikel;
            return hitam;
        };
        var grup = new GameObject(NAMA_MEJA);
        Undo.RegisterCreatedObjectUndo(grup, "Meja lab kimia");
        grup.transform.SetParent(root, false);
        grup.transform.localPosition = posisiLab;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(model, grup.transform);
        g.name = "MejaLab_Kimia_R203";
        g.transform.localScale = Vector3.one * SKALA_MEJA;
        // pilih putaran (0 / 180 derajat) yang membuat lengan meja berada di sudut x kecil - z kecil (bebas dari pintu & bangku)
        Quaternion terbaik = Quaternion.identity; int skorTerbaik = int.MaxValue;
        foreach (float yaw in new[] { 0f, 180f })
        {
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); g.transform.localPosition = Vector3.zero;
            float ry; var b = BatasVerteks(g.transform, grup.transform, out ry);
            Vector3 geser = new Vector3(SUDUT_MEJA.x - b.min.x, LANTAI2 - b.min.y, SUDUT_MEJA.y - b.min.z);
            int skor = 0;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var q = grup.transform.InverseTransformPoint(mf.transform.TransformPoint(v)) + geser;
                    if (q.x > SUDUT_MEJA.x + 1.0f && q.z < SUDUT_MEJA.y + 2.1f) skor++;     // daerah yang harus kosong
                }
            if (skor < skorTerbaik) { skorTerbaik = skor; terbaik = g.transform.localRotation; }
        }
        g.transform.localRotation = terbaik; g.transform.localPosition = Vector3.zero;
        float r2; var bb = BatasVerteks(g.transform, grup.transform, out r2);
        g.transform.localPosition = new Vector3(SUDUT_MEJA.x - bb.min.x, LANTAI2 - bb.min.y, SUDUT_MEJA.y - bb.min.z);
        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
        {
            var ms = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < ms.Length; i++) ms[i] = peta(r.sharedMaterials[i] ? r.sharedMaterials[i].name : "");
            r.sharedMaterials = ms;
        }
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            if (!mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        return "meja lab kimia (granit hitam, kabinet putih, kran nikel) di R203 lantai 2";
    }

    // ------------------------------------------------------------------ tong sampah (green-trash-bin-low-poly-mobile-ready, dipakai apa adanya)
    const string NAMA_TONG = "Tong_Sampah_Lab_Terpadu2";
    const string FOLDER_TONG = "Assets/Models/TongSampah";
    const string FBX_TONG = FOLDER_TONG + "/source/low_fbx.fbx";
    const string FILE_TONG = FOLDER_LAB + "/TongSampah.json";
    const float TINGGI_TONG = 1.05f;
    [System.Serializable] class DataTong { public int lantai; public float x, z, belakang_x, belakang_z; }
    [System.Serializable] class DaftarTong { public DataTong[] tong; }

    static Material MatTong()
    {
        string path = FOLDER_TONG + "/Materials/TongSampah_Hijau.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool baru = m == null;
        if (baru) m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        string T = FOLDER_TONG + "/textures/";
        var ni = AssetImporter.GetAtPath(T + "lambert2_normal.png") as TextureImporter;
        if (ni && ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
        var mi = AssetImporter.GetAtPath(T + "lambert2_MetallicSmoothness.png") as TextureImporter;
        if (mi && mi.sRGBTexture) { mi.sRGBTexture = false; mi.SaveAndReimport(); }
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "lambert2_albedo.jpg");
        if (albedo) { m.SetTexture("_BaseMap", albedo); m.SetTexture("_MainTex", albedo); }
        m.SetColor("_BaseColor", Color.white);
        var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "lambert2_normal.png");
        if (nrm) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
        var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "lambert2_AO.jpg");
        if (ao) { m.SetTexture("_OcclusionMap", ao); m.EnableKeyword("_OCCLUSIONMAP"); }
        var ms = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "lambert2_MetallicSmoothness.png");
        if (ms) { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
        m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 1f);
        if (baru) { Directory.CreateDirectory(FOLDER_TONG + "/Materials"); AssetDatabase.CreateAsset(m, path); }
        else EditorUtility.SetDirty(m);
        return m;
    }

    static string BuatTong(Transform root)
    {
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(FILE_TONG);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_TONG);
        if (!ta || !model) return "model/data tong sampah belum ada";
        var data = JsonUtility.FromJson<DaftarTong>("{\"tong\":" + ta.text + "}");
        var mat = MatTong();
        var grup = new GameObject(NAMA_TONG);
        Undo.RegisterCreatedObjectUndo(grup, "Tong sampah");
        grup.transform.SetParent(root, false);
        grup.transform.localPosition = posisiLab;

        // putaran tegak (sumbu terpanjang vertikal, bagian berat di bawah) dihitung sekali
        var uji = (GameObject)Object.Instantiate(model);
        uji.transform.position = Vector3.zero; uji.transform.localScale = Vector3.one;
        Quaternion tegak = Quaternion.identity; float terbaik = -1f;
        foreach (var e in new[] { new Vector3(0, 0, 0), new Vector3(-90, 0, 0), new Vector3(90, 0, 0), new Vector3(0, 0, 90), new Vector3(0, 0, -90), new Vector3(180, 0, 0) })
        {
            uji.transform.rotation = Quaternion.Euler(e);
            float ry; var b = BatasVerteksDunia(uji.transform, out ry);
            if (b.size.y > terbaik + 1e-4f) { terbaik = b.size.y; tegak = uji.transform.rotation; }
        }
        uji.transform.rotation = tegak;
        // roda ('tire') = sisi belakang tong
        float rataY; var bt = BatasVerteksDunia(uji.transform, out rataY);
        var roda = uji.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.ToLowerInvariant().Contains("tire"));
        if (roda) { float rY; var br = BatasVerteksDunia(roda, out rY); if (br.center.y > bt.center.y) { tegak = Quaternion.Euler(180f, 0f, 0f) * tegak; uji.transform.rotation = tegak; bt = BatasVerteksDunia(uji.transform, out rataY); } }
        Vector3 arahRoda = Vector3.back;
        if (roda) { float rY; var br = BatasVerteksDunia(roda, out rY); arahRoda = br.center - bt.center; arahRoda.y = 0f; if (arahRoda.sqrMagnitude < 1e-8f) arahRoda = Vector3.back; arahRoda.Normalize(); }
        float skala = bt.size.y > 1e-5f ? TINGGI_TONG / bt.size.y : 1f;
        Object.DestroyImmediate(uji);

        int n = 0;
        foreach (var d in data.tong)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(model, grup.transform);
            g.name = string.Format("Tong_Sampah_L{0}_{1}", d.lantai, ++n);
            Vector3 belakang = Obj(new Vector3(d.belakang_x, 0f, d.belakang_z)).normalized;
            g.transform.localRotation = Quaternion.Euler(0f, Vector3.SignedAngle(arahRoda, belakang, Vector3.up), 0f) * tegak;   // roda menghadap dinding
            g.transform.localScale = Vector3.one * skala;
            g.transform.localPosition = Vector3.zero;
            float ry; var b = BatasVerteks(g.transform, grup.transform, out ry);
            Vector3 tujuan = Obj(new Vector3(d.x, (d.lantai - 1) * 4.2f, d.z));
            g.transform.localPosition = new Vector3(tujuan.x - b.center.x, tujuan.y - b.min.y, tujuan.z - b.center.z);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
            }
            var bl = BatasVerteks(g.transform, g.transform, out ry);
            var bc = g.AddComponent<BoxCollider>(); bc.center = bl.center; bc.size = bl.size;
        }
        return n + " tong sampah hijau (tekstur asli: albedo, normal, AO, roughness)";
    }

    // ------------------------------------------------------------------ monitor (PCScreen.fbx), keyboard (keyboard.glb), bangku lab (lab_chair.glb)
    const string NAMA_PK = "Perabot_Komputer_Lab_Terpadu2";
    const string FOLDER_PK = "Assets/Models/PerabotKomputer";
    const string FILE_PK = FOLDER_LAB + "/PerabotKomputer.json";
    [System.Serializable] class DataPK { public string jenis, ruang; public float x, y, z, hadap_x, hadap_z, panjang; }
    [System.Serializable] class DaftarPK { public DataPK[] item; }

    static Material MatPK(string nama, string folder, string awalan, Color warna, float halus)
    {
        string path = FOLDER_PK + "/Materials/" + nama + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool baru = m == null;
        if (baru) m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        m.SetColor("_BaseColor", warna); m.SetColor("_Color", warna);
        m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", halus);
        if (awalan != null)
        {
            string T = FOLDER_PK + "/" + folder + "/" + awalan;
            var ni = AssetImporter.GetAtPath(T + "_Normal.png") as TextureImporter;
            if (ni && ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
            var mi = AssetImporter.GetAtPath(T + "_MetallicSmoothness.png") as TextureImporter;
            if (mi && mi.sRGBTexture) { mi.sRGBTexture = false; mi.SaveAndReimport(); }
            var bc = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "_BaseColor.png");
            if (bc) { m.SetTexture("_BaseMap", bc); m.SetTexture("_MainTex", bc); m.SetColor("_BaseColor", Color.white); }
            var nm = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "_Normal.png");
            if (nm) { m.SetTexture("_BumpMap", nm); m.EnableKeyword("_NORMALMAP"); }
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "_MetallicSmoothness.png");
            if (ms) { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 1f); }
        }
        if (baru) { Directory.CreateDirectory(FOLDER_PK + "/Materials"); AssetDatabase.CreateAsset(m, path); }
        else EditorUtility.SetDirty(m);
        return m;
    }

    static IEnumerable<Vector3> VerteksDi(Transform obj, Transform ruang)
    {
        foreach (var mf in obj.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh) foreach (var v in mf.sharedMesh.vertices) yield return ruang.InverseTransformPoint(mf.transform.TransformPoint(v));
    }

    /// Putar monitor supaya berdiri tegak (layar landscape, tulisan/bezel bawah di bawah) dan layar menghadap 'hadap'.
    /// Tidak bergantung pada sumbu bawaan FBX: arah dibaca dari geometri layar dan tulisan merek di bawah layar.
    static void TegakkanMonitor(GameObject g, Transform ruang, Vector3 hadap)
    {
        // Arah dibaca dari geometri persegi layar (bukan dari normal/rata-rata verteks, supaya tidak miring sedikit pun)
        Vector3 nNor = Vector3.zero, nGeo = Vector3.zero;
        var layar = new List<Vector3>();
        bool adaTeks = false; Bounds bTeks = new Bounds();
        foreach (var mr in g.GetComponentsInChildren<MeshRenderer>())
        {
            var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
            var mesh = mf.sharedMesh; var ver = mesh.vertices; var nor = mesh.normals; var mats = mr.sharedMaterials;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                string nm = s < mats.Length && mats[s] ? mats[s].name.ToLowerInvariant() : "";
                var idx = mesh.GetTriangles(s);
                if (nm.Contains("screen"))
                {
                    for (int t = 0; t + 2 < idx.Length; t += 3)
                    {
                        var p0 = ruang.InverseTransformPoint(mf.transform.TransformPoint(ver[idx[t]]));
                        var p1 = ruang.InverseTransformPoint(mf.transform.TransformPoint(ver[idx[t + 1]]));
                        var p2 = ruang.InverseTransformPoint(mf.transform.TransformPoint(ver[idx[t + 2]]));
                        nGeo += Vector3.Cross(p1 - p0, p2 - p0);
                        layar.Add(p0); layar.Add(p1); layar.Add(p2);
                        for (int k = 0; k < 3; k++)
                            if (idx[t + k] < nor.Length) nNor += ruang.InverseTransformDirection(mf.transform.TransformDirection(nor[idx[t + k]]));
                    }
                }
                else if (nm.Contains("text"))
                    foreach (int i in idx)
                    {
                        var q = ruang.InverseTransformPoint(mf.transform.TransformPoint(ver[i]));
                        if (!adaTeks) { bTeks = new Bounds(q, Vector3.zero); adaTeks = true; } else bTeks.Encapsulate(q);
                    }
            }
        }
        if (layar.Count < 3 || nGeo.sqrMagnitude < 1e-12f)
        {   // cadangan: cara lama (hanya yaw)
            var f0 = ArahLayar(g, ruang);
            g.transform.localRotation = Quaternion.Euler(0f, Vector3.SignedAngle(f0, hadap, Vector3.up), 0f) * g.transform.localRotation;
            return;
        }
        Vector3 n = nGeo.normalized;
        if (nNor.sqrMagnitude > 1e-8f && Vector3.Dot(n, nNor) < 0f) n = -n;   // arah muka layar mengikuti normal mesh
        // titik unik layar -> sisi persegi: dua tetangga terdekat dari satu sudut
        var unik = new List<Vector3>();
        foreach (var q in layar) if (!unik.Any(u => (u - q).sqrMagnitude < 1e-8f)) unik.Add(q);
        Vector3 cs = Vector3.zero; foreach (var q in unik) cs += q; cs /= unik.Count;
        var sudut = unik.OrderByDescending(q => (q - cs).sqrMagnitude).First();
        var sisi = unik.Where(q => q != sudut).Select(q => q - sudut).OrderBy(v => v.sqrMagnitude).Take(2).ToList();
        Vector3 datar, atas;
        if (sisi.Count == 2)
        {
            datar = (sisi[0].sqrMagnitude > sisi[1].sqrMagnitude ? sisi[0] : sisi[1]);      // sisi panjang = horizontal
            datar -= Vector3.Dot(datar, n) * n; datar.Normalize();
            atas = Vector3.Cross(datar, n).normalized;                                          // tegak lurus layar & sisi panjang
        }
        else { atas = Vector3.Cross(Vector3.Cross(n, Vector3.up), n).normalized; }
        // tulisan merek ada di bezel bawah -> 'atas' menjauhi tulisan
        if (adaTeks) { if (Vector3.Dot(atas, cs - bTeks.center) < 0f) atas = -atas; }
        else if (Vector3.Dot(atas, Vector3.up) < 0f) atas = -atas;
        var hd = new Vector3(hadap.x, 0f, hadap.z);
        if (hd.sqrMagnitude < 1e-6f) hd = new Vector3(n.x, 0f, n.z);
        if (hd.sqrMagnitude < 1e-6f) hd = Vector3.forward;
        var dari = Quaternion.LookRotation(n, atas);
        var ke = Quaternion.LookRotation(hd.normalized, Vector3.up);
        g.transform.localRotation = ke * Quaternion.Inverse(dari) * g.transform.localRotation;
    }

    /// Arah muka layar monitor (rata-rata normal submesh bermaterial "Screen") dalam ruang 'ruang'.
    static Vector3 ArahLayar(GameObject g, Transform ruang)
    {
        Vector3 jum = Vector3.zero;
        foreach (var mr in g.GetComponentsInChildren<MeshRenderer>())
        {
            var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
            var mesh = mf.sharedMesh; var nor = mesh.normals; var mats = mr.sharedMaterials;
            for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            {
                if (!mats[s] || !mats[s].name.ToLowerInvariant().Contains("screen")) continue;
                foreach (int i in mesh.GetIndices(s)) if (i < nor.Length) jum += ruang.InverseTransformDirection(mf.transform.TransformDirection(nor[i]));
            }
        }
        jum.y = 0f;
        return jum.sqrMagnitude > 1e-8f ? jum.normalized : Vector3.forward;
    }

    static string BuatPerabotKomputer(Transform root)
    {
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(FILE_PK);
        var mKursi = AssetDatabase.LoadAssetAtPath<GameObject>(FOLDER_PK + "/KursiLab/KursiLab.fbx");
        var mKb = AssetDatabase.LoadAssetAtPath<GameObject>(FOLDER_PK + "/Keyboard/Keyboard.fbx");
        var mMon = AssetDatabase.LoadAssetAtPath<GameObject>(FOLDER_PK + "/Monitor/source/PCScreen.fbx");
        if (!ta) return "PerabotKomputer.json belum ada";
        var data = JsonUtility.FromJson<DaftarPK>("{\"item\":" + ta.text + "}");
        var matKursi = MatPK("KursiLab", "KursiLab", "KursiLab", Color.white, 0.5f);
        var matKb = MatPK("Keyboard", "Keyboard", "Keyboard", Color.white, 0.5f);
        var mPlastik = MatPK("Monitor_Plastik", null, null, new Color(0.02f, 0.02f, 0.02f), 0.35f);
        var mPlastik2 = MatPK("Monitor_Plastik2", null, null, new Color(0.27f, 0.27f, 0.27f), 0.35f);
        var mLayar = MatPK("Monitor_Layar", null, null, new Color(0.012f, 0.014f, 0.018f), 0.88f);
        var mTeks = MatPK("Monitor_Teks", null, null, new Color(0.8f, 0.8f, 0.8f), 0.4f);
        var grup = new GameObject(NAMA_PK);
        Undo.RegisterCreatedObjectUndo(grup, "Perabot komputer");
        grup.transform.SetParent(root, false);
        grup.transform.localPosition = posisiLab;
        var acak = new System.Random(77);
        int nK = 0, nKb = 0, nM = 0;
        foreach (var d in data.item)
        {
            GameObject model = d.jenis == "kursi" ? mKursi : d.jenis == "keyboard" ? mKb : mMon;
            if (!model) continue;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(model, grup.transform);
            g.name = d.jenis + "_" + d.ruang;
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            Vector3 hadap = Obj(new Vector3(d.hadap_x, 0f, d.hadap_z));
            float ry; var b0 = BatasVerteks(g.transform, grup.transform, out ry);
            if (d.jenis == "kursi")
            {
                g.transform.localScale = Vector3.one * (0.64f / Mathf.Max(1e-4f, b0.size.y));
                g.transform.localRotation = Quaternion.Euler(0f, (float)acak.NextDouble() * 360f, 0f);
                nK++;
            }
            else if (d.jenis == "keyboard")
            {
                float panjang = Mathf.Max(b0.size.x, b0.size.z);
                g.transform.localScale = Vector3.one * Mathf.Min(1.25f, (d.panjang > 0.1f ? d.panjang : 0.42f) / Mathf.Max(1e-4f, panjang));
                // sumbu panjang tegak lurus arah hadap, sisi depan (lebih rendah) menghadap pemakai
                float terbaik = float.MaxValue; Quaternion q = Quaternion.identity;
                foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
                {
                    g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    var b = BatasVerteks(g.transform, g.transform.parent, out ry);
                    float sejajar = Mathf.Abs(Vector3.Dot(new Vector3(b.size.x, 0, b.size.z), hadap));     // kecil = panjang tegak lurus hadap
                    double depan = 0, belakang = 0; int nd = 0, nb = 0;
                    foreach (var v in VerteksDi(g.transform, g.transform.parent))
                    { if (Vector3.Dot(v - b.center, hadap) > 0) { depan += v.y; nd++; } else { belakang += v.y; nb++; } }
                    float skor = sejajar * 10f + (float)((nd > 0 ? depan / nd : 0) - (nb > 0 ? belakang / nb : 0));
                    if (skor < terbaik) { terbaik = skor; q = g.transform.localRotation; }
                }
                g.transform.localRotation = q;
                nKb++;
            }
            else
            {
                // monitor: tegak (tulisan di bawah layar), layar menghadap pemakai, lebar total 0.55 m
                TegakkanMonitor(g, grup.transform, hadap);
                var bm = BatasVerteks(g.transform, grup.transform, out ry);
                float lebar = Mathf.Abs(hadap.x) > Mathf.Abs(hadap.z) ? bm.size.z : bm.size.x;
                g.transform.localScale = Vector3.one * (0.55f / Mathf.Max(1e-4f, lebar));
                nM++;
            }
            var bb = BatasVerteks(g.transform, grup.transform, out ry);
            Vector3 tujuan = Obj(new Vector3(d.x, d.y, d.z));
            // posisi monitor di JSON sudah final: dudukan utuh di atas meja, minimal 8 cm dari tepi belakang
            g.transform.localPosition += new Vector3(tujuan.x - bb.center.x, tujuan.y - bb.min.y, tujuan.z - bb.center.z);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++)
                {
                    string nm = r.sharedMaterials[i] ? r.sharedMaterials[i].name.ToLowerInvariant() : "";
                    ms[i] = d.jenis == "kursi" ? matKursi : d.jenis == "keyboard" ? matKb
                          : nm.Contains("screen") ? mLayar : nm.Contains("text") ? mTeks : nm.Contains("plastic2") ? mPlastik2 : mPlastik;
                }
                r.sharedMaterials = ms;
            }
            if (d.jenis == "kursi")
            {
                var cc = g.AddComponent<CapsuleCollider>();
                var bl = BatasVerteks(g.transform, g.transform, out ry);
                cc.center = bl.center; cc.height = bl.size.y; cc.radius = Mathf.Min(bl.size.x, bl.size.z) * 0.4f;
            }
        }
        return nM + " monitor, " + nKb + " keyboard, " + nK + " bangku lab";
    }

    // ------------------------------------------------------------------ APAR (senjata melawan satpam)
    const string NAMA_APAR = "APAR_Lab_Terpadu2";
    const string FOLDER_APAR = "Assets/Models/APAR";
    const string FBX_APAR = FOLDER_APAR + "/fireextinguisher.fbx";
    const string FILE_APAR = FOLDER_LAB + "/AparLab.json";
    const float TINGGI_APAR = 0.62f;
    [System.Serializable] class DataApar { public int lantai; public float x, y, z, hadap_x, hadap_z; }
    [System.Serializable] class DaftarApar { public DataApar[] apar; }

    static Material MatApar(string nama, Color warna, float metalik, float halus)
    {
        string path = FOLDER_APAR + "/Materials/" + nama + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warna);
        if (m.HasProperty("_Color")) m.SetColor("_Color", warna);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metalik);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", halus);
        Directory.CreateDirectory(FOLDER_APAR + "/Materials");
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material MatSemprotApar()
    {
        string path = FOLDER_APAR + "/Materials/APAR_Semprot.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
        m = new Material(sh);
        var putih = new Color(1f, 1f, 1f, 0.5f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", putih);
        if (m.HasProperty("_Color")) m.SetColor("_Color", putih);
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        Directory.CreateDirectory(FOLDER_APAR + "/Materials");
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// Layer yang dibaca Interactor (raycast "Tekan E"), supaya APAR bisa diambil.
    static int LayerInteraksi()
    {
        var it = Object.FindAnyObjectByType<Interactor>();
        if (!it) return 0;
        var so = new SerializedObject(it);
        var pr = so.FindProperty("interactLayer");
        if (pr == null) return 0;
        int mask = pr.intValue;
        if ((mask & 1) != 0 || mask == 0) return 0;
        for (int i = 0; i < 32; i++) if ((mask & (1 << i)) != 0) return i;
        return 0;
    }

    /// Batas (bounds) semua mesh objek dalam ruang 'ruang', dihitung dari verteks (lebih tepat dari bounding box mesh).
    static Bounds BatasVerteks(Transform obj, Transform ruang, out float rataY)
    {
        bool ada = false; Bounds b = new Bounds(); double jum = 0; int n = 0;
        foreach (var mf in obj.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            foreach (var v in mf.sharedMesh.vertices)
            {
                var q = ruang.InverseTransformPoint(mf.transform.TransformPoint(v));
                if (!ada) { b = new Bounds(q, Vector3.zero); ada = true; } else b.Encapsulate(q);
                jum += q.y; n++;
            }
        }
        rataY = n > 0 ? (float)(jum / n) : b.center.y;
        return b;
    }

    static string BuatApar(Transform root)
    {
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(FILE_APAR);
        if (!ta) return "AparLab.json belum ada";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_APAR);
        if (!model) return "model " + FBX_APAR + " belum ada";
        var data = JsonUtility.FromJson<DaftarApar>("{\"apar\":" + ta.text + "}");
        if (data == null || data.apar == null) return "AparLab.json tidak terbaca";

        // material per nama material FBX (model tetap asli; hanya material pada objek di scene yang diganti)
        var merah = MatApar("APAR_Merah", new Color(0.72f, 0.05f, 0.04f), 0.1f, 0.6f);
        var hitam = MatApar("APAR_Hitam", new Color(0.03f, 0.03f, 0.035f), 0.0f, 0.35f);
        var abu = MatApar("APAR_Abu", new Color(0.42f, 0.42f, 0.44f), 0.7f, 0.55f);
        var gelap = MatApar("APAR_Gelap", new Color(0.08f, 0.08f, 0.09f), 0.4f, 0.4f);
        var semprot = MatSemprotApar();
        var suara = AssetDatabase.LoadAssetAtPath<AudioClip>(FOLDER_APAR + "/SuaraSemprotAPAR.wav");
        System.Func<string, Material> petaMat = nm =>
        {
            nm = (nm ?? "").ToLowerInvariant();
            if (nm.Contains("cabler")) return hitam;
            if (nm.Contains("addond")) return gelap;
            if (nm.Contains("addon")) return abu;
            return merah;
        };

        // rotasi yang membuat model tegak: sumbu terpanjang vertikal, KRAN/TUAS (material "addon") di atas
        var uji = (GameObject)Object.Instantiate(model);
        uji.transform.position = Vector3.zero; uji.transform.localScale = Vector3.one;
        Quaternion tegak = Quaternion.identity; float tinggiTerbaik = -1f;
        foreach (var e in new[] { new Vector3(0, 0, 0), new Vector3(-90, 0, 0), new Vector3(90, 0, 0), new Vector3(0, 0, 90), new Vector3(0, 0, -90), new Vector3(180, 0, 0) })
        {
            uji.transform.rotation = Quaternion.Euler(e);
            float ry; var b = BatasVerteksDunia(uji.transform, out ry);
            if (b.size.y > tinggiTerbaik + 1e-4f) { tinggiTerbaik = b.size.y; tegak = uji.transform.rotation; }
        }
        uji.transform.rotation = tegak;
        float rataY; var bt = BatasVerteksDunia(uji.transform, out rataY);
        float yKran;
        bool adaKran = PusatYMaterial(uji.transform, "addon", out yKran);
        bool terbalik = adaKran ? yKran < bt.center.y : rataY > bt.center.y;
        if (terbalik) { tegak = Quaternion.Euler(180f, 0f, 0f) * tegak; uji.transform.rotation = tegak; bt = BatasVerteksDunia(uji.transform, out rataY); }
        float skala = bt.size.y > 1e-4f ? TINGGI_APAR / bt.size.y : 1f;
        Object.DestroyImmediate(uji);

        var grup = new GameObject(NAMA_APAR);
        Undo.RegisterCreatedObjectUndo(grup, "APAR Lab Terpadu 2");
        grup.transform.SetParent(root, false);
        grup.transform.localPosition = posisiLab;
        int layer = LayerInteraksi();
        int n = 0;
        foreach (var d in data.apar)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(model, grup.transform);
            g.name = string.Format("APAR_L{0}_{1:00}", d.lantai, n + 1);
            Vector3 hadap = Obj(new Vector3(d.hadap_x, 0f, d.hadap_z)).normalized;
            if (hadap.sqrMagnitude < 0.5f) hadap = Vector3.forward;
            g.transform.localRotation = Quaternion.LookRotation(hadap, Vector3.up) * tegak;
            g.transform.localScale = Vector3.one * skala;
            g.transform.localPosition = Vector3.zero;
            // alas di ketinggian APAR asli, punggung menempel ke tempat punggung APAR asli (tidak menembus dinding)
            float ry; var b = BatasVerteks(g.transform, grup.transform, out ry);
            Vector3 pusatAsli = Obj(new Vector3(d.x, d.y, d.z));
            float tebalKeBelakang = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(hadap.x), 0f, Mathf.Abs(hadap.z))));
            Vector3 tujuanPusat = pusatAsli - hadap * 0.085f + hadap * tebalKeBelakang;   // punggung = punggung APAR asli
            Vector3 geser = new Vector3(tujuanPusat.x - b.center.x, d.y - b.min.y, tujuanPusat.z - b.center.z);
            g.transform.localPosition = geser;

            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var m = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < m.Length; i++) m[i] = petaMat(r.sharedMaterials[i] ? r.sharedMaterials[i].name : "");
                r.sharedMaterials = m;
            }
            var bl = BatasVerteks(g.transform, g.transform, out ry);
            var bc = g.AddComponent<BoxCollider>(); bc.center = bl.center; bc.size = bl.size;
            var item = g.AddComponent<AparItem>();
            item.modelPegang = model; item.materialSemprot = semprot; item.suaraSemprot = suara;
            item.materialModel = new[] { merah, hitam, abu, gelap };
            var mf0 = g.GetComponentInChildren<Renderer>(true);
            if (mf0)   // urutan material model di tangan = urutan slot renderer
            {
                var ms = new Material[mf0.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mf0.sharedMaterials[i];
                item.materialModel = ms;
            }
            item.rotasiTegak = tegak.eulerAngles; item.skalaTegak = skala;
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = layer; GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); }
            n++;
        }
        return n + " APAR bisa diambil (tekan E) & disemprotkan ke satpam (tahan Klik Kiri)";
    }

    /// Rata-rata tinggi (dunia) verteks pada submesh yang nama materialnya mengandung 'kata'.
    static bool PusatYMaterial(Transform obj, string kata, out float y)
    {
        double jum = 0; int n = 0;
        foreach (var mr in obj.GetComponentsInChildren<MeshRenderer>())
        {
            var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
            var mesh = mf.sharedMesh; var ver = mesh.vertices; var mats = mr.sharedMaterials;
            for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            {
                if (!mats[s] || !mats[s].name.ToLowerInvariant().Contains(kata)) continue;
                foreach (int i in mesh.GetIndices(s)) { jum += mf.transform.TransformPoint(ver[i]).y; n++; }
            }
        }
        y = n > 0 ? (float)(jum / n) : 0f;
        return n > 0;
    }

    static Bounds BatasVerteksDunia(Transform obj, out float rataY)
    {
        bool ada = false; Bounds b = new Bounds(); double jum = 0; int n = 0;
        foreach (var mf in obj.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            foreach (var v in mf.sharedMesh.vertices)
            {
                var q = mf.transform.TransformPoint(v);
                if (!ada) { b = new Bounds(q, Vector3.zero); ada = true; } else b.Encapsulate(q);
                jum += q.y; n++;
            }
        }
        rataY = n > 0 ? (float)(jum / n) : b.center.y;
        return b;
    }
    const string FILE_PINTU = FOLDER_LAB + "/PintuLab.json";
    // tekstur daun pintu dari foto pintu lab asli (sisi depan dengan papan nama; sisi belakang polos)
    const string TEKSTUR_DEPAN = FOLDER_LAB + "/PintuTekstur/PintuLab_Depan.png";
    const string TEKSTUR_BELAKANG = FOLDER_LAB + "/PintuTekstur/PintuLab_Belakang.png";
    // letak kaca intip & gagang pada foto (u dari kiri tampak depan, v dari bawah)
    const float KACA_U0 = 0.1435f, KACA_U1 = 0.3333f, KACA_V0 = 0.4521f, KACA_V1 = 0.9837f, GAGANG_U = 0.114f, GAGANG_V = 0.378f;
    // suara dari "Free Wood Door Pack" (Unity Asset Store) yang sudah ada di proyek
    const string SUARA_BUKA = "Assets/Free Wood Door Pack/Audio/Door_Open.wav";
    const string SUARA_TUTUP = "Assets/Free Wood Door Pack/Audio/Door_Close.wav";

    // pintu putih berpanel (model Blender: PintuPutih/Blender~/PintuPutih.blend, diekspor ke FBX) untuk toilet & ruang servis
    const string FOLDER_PUTIH = FOLDER_LAB + "/PintuPutih";
    const string MAT_PUTIH = FOLDER_PUTIH + "/PintuPutih.mat";
    // pintu baja ruang server (model Blender: PintuServer/Blender~/PintuServer.blend) - membuka ke luar (ruang sempit, rak server di balik pintu)
    const string FOLDER_SERVER = FOLDER_LAB + "/PintuServer";
    const string MAT_SERVER = FOLDER_SERVER + "/PintuServer.mat";
    // pintu lab bertekstur foto (model Blender: PintuFoto/Blender~/PintuLab.blend, satu FBX per ukuran daun, mis. PintuLab_91x208.fbx)
    const string FOLDER_FOTO = FOLDER_LAB + "/PintuFoto";

    [System.Serializable] class DataPintu { public int lantai; public float x, z, y, lebar, tebal, tinggi, ambang, koridor_x, koridor_z; public string sumbu, jenis, ruang, model; public bool daun, buka_ke_koridor; }
    [System.Serializable] class DaftarPintu { public DataPintu[] pintu; }

    /// Daun pintu kayu (dengan kaca intip sempit & gagang, seperti foto) di setiap bukaan pintu ruangan.
    /// Pintu ganda = dua daun berpasangan. Bukaan lift diberi dua daun stainless tertutup (lift tidak berfungsi).
    static string BuatPintu(Transform root, System.Func<string, Material> matMtl)
    {
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(FILE_PINTU);
        if (!ta) return "PintuLab.json belum ada di " + FOLDER_LAB;
        var data = JsonUtility.FromJson<DaftarPintu>("{\"pintu\":" + ta.text + "}");
        if (data == null || data.pintu == null) return "PintuLab.json tidak terbaca";

        Material dinding = matMtl("dinding_dalam");
        Material kayu = matMtl("kayu_pintu"), kaca = matMtl("kaca"), krom = matMtl("logam_krom") ?? matMtl("logam_putih"),
                 stainless = matMtl("stainless") ?? krom;
        var matDepan = MatPintuFoto(TEKSTUR_DEPAN, FOLDER_LAB + "/Materials/PintuLab_Depan.mat");
        var matBelakang = MatPintuFoto(TEKSTUR_BELAKANG, FOLDER_LAB + "/Materials/PintuLab_Belakang.mat");
        var suaraBuka = AssetDatabase.LoadAssetAtPath<AudioClip>(SUARA_BUKA);
        var suaraTutup = AssetDatabase.LoadAssetAtPath<AudioClip>(SUARA_TUTUP);
        var grup = new GameObject(NAMA_PINTU);
        Undo.RegisterCreatedObjectUndo(grup, "Pintu Lab Terpadu 2");
        grup.transform.SetParent(root, false);
        grup.transform.localPosition = posisiLab;

        var matPutih = MatCat(MAT_PUTIH, FOLDER_PUTIH, new Color(0.93f, 0.93f, 0.91f), 0f, 0.4f);
        var matServer = MatCat(MAT_SERVER, FOLDER_SERVER, new Color(0.70f, 0.72f, 0.74f), 0.35f, 0.5f);
        Material gelap = matMtl("rangka_gelap") ?? matMtl("plastik_hitam");
        int nDaun = 0, nLift = 0, nKosong = 0, nPutih = 0, nFoto = 0;
        foreach (var d in data.pintu)
        {
            if (!d.daun) { nKosong++; continue; }
            Vector3 sumbu = Obj(d.sumbu == "x" ? Vector3.right : Vector3.forward);         // arah lebar bukaan (ruang root)
            Vector3 tengah = Obj(new Vector3(d.x, d.y, d.z));
            float tinggi = Mathf.Max(1.9f, d.tinggi) - 0.02f;
            string nama = string.Format("Pintu_L{0}_{1:0.0}_{2:0.0}", d.lantai, d.x, d.z);
            // bukaan lebih tinggi dari daun pintu: sisa lubang di atas pintu ditutup dinding (tidak ada lubang di dinding)
            float sisaAtas = d.ambang - d.tinggi;
            if (sisaAtas > 0.03f && dinding)
                Kotak(nama + "_Penutup_Atas", grup.transform, dinding, tengah + Vector3.up * (d.tinggi + sisaAtas / 2f), sumbu,
                      new Vector3(d.lebar + 0.02f, sisaAtas + 0.01f, Mathf.Max(0.12f, d.tebal)), true);
            if (d.jenis == "lift")
            {
                // dua daun geser stainless, tertutup rapat
                for (int i = 0; i < 2; i++)
                {
                    float w = d.lebar / 2f;
                    var leaf = Kotak(nama + "_Lift_" + (i == 0 ? "A" : "B"), grup.transform, stainless,
                        tengah + sumbu * ((i == 0 ? -1f : 1f) * w / 2f) + Vector3.up * (tinggi / 2f), sumbu, new Vector3(w - 0.01f, tinggi, 0.05f), true);
                }
                nLift++;
                continue;
            }
            bool ganda = d.jenis == "ganda";
            int nLeaf = ganda ? 2 : 1;
            PintuInteraktif pertama = null;
            // sisi depan daun (foto dengan papan nama) menghadap koridor
            Vector3 koridor = Obj(new Vector3(d.koridor_x, 0f, d.koridor_z));
            Vector3 arahA = Vector3.Dot(Vector3.Cross(sumbu, Vector3.up), koridor) < 0f ? -sumbu : sumbu;
            for (int i = 0; i < nLeaf; i++)
            {
                float w = (d.lebar - 0.04f) / nLeaf - (ganda ? 0.01f : 0f);
                Vector3 arah = i == 0 ? arahA : -arahA;                                   // dari engsel ke ujung daun
                Vector3 engsel = tengah - arah * (d.lebar / 2f - 0.02f);
                var piv = new GameObject(nama + (ganda ? (i == 0 ? "_A" : "_B") : "") + "_Pivot");
                piv.transform.SetParent(grup.transform, false);
                piv.transform.localPosition = engsel;
                piv.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(arah, Vector3.up), Vector3.up);   // +X lokal = arah daun
                GameObject modelPutih = d.model == "putih" ? ModelPintu(FOLDER_PUTIH + (w < 0.86f ? "/PintuPutih_85.fbx" : "/PintuPutih_95.fbx"))
                                      : d.model == "server" ? ModelPintu(FOLDER_SERVER + "/PintuServer_95.fbx") : null;
                if (modelPutih)
                {
                    var slot = d.model == "server" ? new[] { matServer, krom ? krom : matServer, gelap ? gelap : matServer } : new[] { matPutih, krom ? krom : matPutih };
                    DaunModel(piv.transform, modelPutih, w, tinggi, slot); nPutih++;
                }
                else if (matDepan && matBelakang && ModelPintu(PathFoto(w, tinggi)))
                {
                    DaunModel(piv.transform, ModelPintu(PathFoto(w, tinggi)), w, tinggi,
                              new[] { matDepan, matBelakang, kayu ?? matDepan, kaca ?? matDepan, krom ?? matDepan });
                    nFoto++;
                }
                else if (matDepan && matBelakang) DaunFoto(piv.transform, w, tinggi, matDepan, matBelakang, kayu ?? matDepan, kaca, krom);
                else
                {
                    // cadangan bila paket pintu tidak ada: daun kotak kayu + kaca intip + gagang krom
                    var daun = Kotak("Daun", piv.transform, kayu, new Vector3(w / 2f, tinggi / 2f, 0f), Vector3.right, new Vector3(w, tinggi, 0.04f), true, true);
                    Kotak("Kaca", daun.transform, kaca, new Vector3(0.22f, 0.12f, 0f), Vector3.right, new Vector3(0.12f / w, 0.45f / tinggi, 1.1f), false, true);
                    Kotak("Gagang_Depan", daun.transform, krom, new Vector3(0.40f, -0.04f, 0.9f), Vector3.right, new Vector3(0.14f / w, 0.025f / tinggi, 0.7f), false, true);
                    Kotak("Gagang_Belakang", daun.transform, krom, new Vector3(0.40f, -0.04f, -0.9f), Vector3.right, new Vector3(0.14f / w, 0.025f / tinggi, 0.7f), false, true);
                }
                var pi = piv.AddComponent<PintuInteraktif>();
                pi.jenis = PintuInteraktif.Jenis.Engsel;
                pi.kecepatan = 2.4f;                       // ayunan pelan & terlihat (animasi buka/tutup)
                pi.sudutBuka = 100f;
                pi.suaraBuka = suaraBuka; pi.suaraTutup = suaraTutup;
                pi.bukaSaatDidekati = false;               // hanya terbuka saat pemain menekan E (tidak membuka sendiri)
                pi.tembusPemain = false;                   // daun tertutup menghalangi pemain (tidak bisa ditembus tanpa dibuka)
                if (d.buka_ke_koridor) { pi.sisiBuka = koridor; pi.sudutBuka = 88f; }   // selalu mengayun ke lorong (rak server di balik pintu), tidak menabrak dinding lorong
                if (pertama) { pertama.pasangan = pi; pi.pasangan = pertama; } else pertama = pi;
                nDaun++;
            }
        }
        return nDaun + " daun pintu (" + (nPutih + nFoto) + " model Blender: " + nFoto + " pintu lab bertekstur foto, " + nPutih + " pintu toilet putih & ruang server)" + (matDepan ? " (tekstur foto pintu lab + suara buka/tutup)" : "") + ", " + nLift + " pintu lift stainless" + (nKosong > 0 ? ", " + nKosong + " bukaan dibiarkan terbuka (terhalang meja panjang)" : "");
    }

    // ------------------------------------------------------------------ erlenmeyer (pengisi APAR)
    const string NAMA_ERLEN = "Erlenmeyer_Lab_Terpadu2";
    const string OBJ_ERLEN = "Assets/Models/Erlenmeyer/tall potion.obj";
    const string FILE_ERLEN = "Assets/Models/LabTerpadu2/ErlenmeyerLab.json";
    const float TINGGI_ERLEN = 0.24f;
    [System.Serializable] class DataErlen { public int lantai; public string ruang; public float x, y, z; public bool lobi; }
    [System.Serializable] class DaftarErlen { public DataErlen[] erlen; }

    /// Erlenmeyer di meja-meja Lab Terpadu 2 (titik di ErlenmeyerLab.json, koordinat OBJ lab). Titik lobi selalu muncul,
    /// sisanya diacak tiap main (ErlenmeyerAcak). Model 'tall potion.obj' berisi 3 botol: hanya botol di tengah yang
    /// ditampilkan (sisanya disembunyikan), file model tidak diubah.
    static string BuatErlenmeyer(Transform root, System.Func<string, Material> matMtl)
    {
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(FILE_ERLEN);
        if (!ta) return "ErlenmeyerLab.json belum ada";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(OBJ_ERLEN);
        if (!model) return "model " + OBJ_ERLEN + " belum ada";
        var data = JsonUtility.FromJson<DaftarErlen>("{\"erlen\":" + ta.text + "}");
        if (data == null || data.erlen == null) return "ErlenmeyerLab.json tidak terbaca";

        Material kaca = matMtl("kaca");
        var cair = MatApar("Erlenmeyer_Cairan", new Color(0.12f, 0.72f, 1f), 0f, 0.92f);
        cair.EnableKeyword("_EMISSION");
        if (cair.HasProperty("_EmissionColor")) cair.SetColor("_EmissionColor", new Color(0.05f, 0.35f, 0.55f));
        cair.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(cair);
        var gabus = MatApar("Erlenmeyer_Gabus", new Color(0.46f, 0.31f, 0.18f), 0f, 0.25f);
        if (!kaca) kaca = MatApar("Erlenmeyer_Kaca", new Color(0.85f, 0.95f, 1f), 0f, 0.95f);

        var grup = new GameObject(NAMA_ERLEN);
        Undo.RegisterCreatedObjectUndo(grup, "Erlenmeyer Lab Terpadu 2");
        grup.transform.SetParent(root, false);
        grup.transform.localPosition = posisiLab;
        var acak = grup.AddComponent<ErlenmeyerAcak>();
        acak.jumlahAcak = 10;
        int layer = LayerInteraksi();
        var rnd = new System.Random(123);
        int n = 0, nLobi = 0;
        Vector2? pusatBotol = null;
        _cacheTunggal.Clear();
        foreach (var d in data.erlen)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(model, grup.transform);
            g.name = string.Format("Erlenmeyer_L{0}_{1}_{2:00}", d.lantai, d.lobi ? "Lobi" : d.ruang, n + 1);
            // Model berisi 3 botol (bisa tergabung dalam satu mesh per material). Hanya SATU botol (yang tengah)
            // yang dipakai: segitiga botol lain dibuang dari salinan mesh (file OBJ asli tidak diubah).
            var semuaR = g.GetComponentsInChildren<MeshRenderer>(true).Where(r => { var f = r.GetComponent<MeshFilter>(); return f && f.sharedMesh; }).ToList();
            if (semuaR.Count == 0) { Object.DestroyImmediate(g); continue; }
            if (pusatBotol == null) pusatBotol = CariPusatBotolTengah(g.transform, semuaR);
            var bekas = new List<Bounds>(); int nTampil = 0;
            foreach (var r in semuaR)
            {
                var mf = r.GetComponent<MeshFilter>();
                var namaMat = r.sharedMaterials.Select(x => x ? x.name.ToLowerInvariant() : "").ToArray();
                var tunggal = MeshBotolTunggal(mf.sharedMesh, mf.transform, g.transform, pusatBotol);
                if (tunggal == null) { r.gameObject.SetActive(false); continue; }
                var bb = tunggal.bounds;
                bool kembar = bekas.Any(x => (x.center - bb.center).sqrMagnitude < 1e-8f + 1e-4f * bb.size.sqrMagnitude && (x.size - bb.size).sqrMagnitude < 1e-8f + 1e-4f * bb.size.sqrMagnitude);
                if (kembar) { r.gameObject.SetActive(false); continue; }
                bekas.Add(bb);
                mf.sharedMesh = tunggal;
                // material per slot dari nama material asli: bottle -> kaca, liquid -> cairan, lainnya (gabus) -> gabus
                var ms = new Material[namaMat.Length];
                for (int i = 0; i < ms.Length; i++)
                    ms[i] = namaMat[i].Contains("bottle") ? kaca : namaMat[i].Contains("liquid") ? cair : gabus;
                r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                nTampil++;
            }
            if (nTampil == 0) { Object.DestroyImmediate(g); continue; }
            // ukuran ±24 cm, berdiri di atas meja
            g.transform.localRotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
            g.transform.localScale = Vector3.one; g.transform.localPosition = Vector3.zero;
            float ry; var b = BatasVerteks(g.transform, grup.transform, out ry);
            float skala = b.size.y > 1e-4f ? TINGGI_ERLEN / b.size.y : 0.09f;
            g.transform.localScale = Vector3.one * skala;
            b = BatasVerteks(g.transform, grup.transform, out ry);
            Vector3 tujuan = Obj(new Vector3(d.x, d.y, d.z));
            g.transform.localPosition = new Vector3(tujuan.x - b.center.x, tujuan.y - b.min.y + 0.002f, tujuan.z - b.center.z);
            // collider sedikit lebih besar supaya gampang dibidik
            var bl = BatasVerteks(g.transform, g.transform, out ry);
            var bc = g.AddComponent<BoxCollider>(); bc.center = bl.center; bc.size = Vector3.Scale(bl.size, new Vector3(1.5f, 1.15f, 1.5f));
            g.AddComponent<ErlenmeyerItem>();
            // cahaya biru kecil supaya mudah ditemukan dalam gelap
            var lg = new GameObject("Cahaya");
            lg.transform.SetParent(g.transform, false);
            lg.transform.position = g.transform.TransformPoint(bl.center);
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point; li.color = new Color(0.35f, 0.8f, 1f); li.range = 1.8f; li.intensity = 1.2f; li.shadows = LightShadows.None;
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = layer; GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); }
            n++; if (d.lobi) nLobi++;
        }
        return n + " titik erlenmeyer (" + nLobi + " selalu ada di lobi, " + acak.jumlahAcak + " lainnya acak tiap main) - pengisi APAR";
    }

    // ---- erlenmeyer: pisahkan satu botol dari model 3 botol
    static readonly Dictionary<Mesh, Mesh> _cacheTunggal = new Dictionary<Mesh, Mesh>();
    const string FOLDER_ERLEN_TUNGGAL = "Assets/Models/Erlenmeyer/BotolTunggal";

    /// Titik tengah (xz, ruang model) botol tengah: segitiga seluruh model dikelompokkan jadi 3 (k-means),
    /// botol tengah = kelompok yang paling dekat ke rata-rata ketiga pusat.
    static Vector2 CariPusatBotolTengah(Transform akar, List<MeshRenderer> rs)
    {
        var titik = new List<Vector2>();
        foreach (var r in rs)
        {
            var mf = r.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var v = m.vertices;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var ix = m.GetTriangles(s);
                for (int i = 0; i + 2 < ix.Length; i += 3)
                {
                    var c = akar.InverseTransformPoint(mf.transform.TransformPoint((v[ix[i]] + v[ix[i + 1]] + v[ix[i + 2]]) / 3f));
                    titik.Add(new Vector2(c.x, c.z));
                }
            }
        }
        if (titik.Count < 3) return Vector2.zero;
        var pusat = new Vector2[3]; pusat[0] = titik[0];
        for (int k = 1; k < 3; k++)
            pusat[k] = titik.OrderByDescending(p => Enumerable.Range(0, k).Min(j => (p - pusat[j]).sqrMagnitude)).First();
        for (int it = 0; it < 25; it++)
        {
            var jum = new Vector2[3]; var n = new int[3];
            foreach (var p in titik) { int k = Terdekat(pusat, p); jum[k] += p; n[k]++; }
            for (int k = 0; k < 3; k++) if (n[k] > 0) pusat[k] = jum[k] / n[k];
        }
        var rata = (pusat[0] + pusat[1] + pusat[2]) / 3f;
        var hasil = pusat.OrderBy(p => (p - rata).sqrMagnitude).First();
        _pusatSemua = pusat;
        return hasil;
    }
    static Vector2[] _pusatSemua;
    static int Terdekat(Vector2[] pusat, Vector2 p)
    {
        int b = 0; for (int k = 1; k < pusat.Length; k++) if ((p - pusat[k]).sqrMagnitude < (p - pusat[b]).sqrMagnitude) b = k; return b;
    }

    /// Salinan mesh yang hanya berisi segitiga milik botol tengah (null kalau tidak ada). Disimpan sebagai aset turunan.
    static Mesh MeshBotolTunggal(Mesh asal, Transform tf, Transform akar, Vector2? pusatTengah)
    {
        Mesh hasil;
        if (_cacheTunggal.TryGetValue(asal, out hasil)) return hasil;
        var v = asal.vertices; var pusat = _pusatSemua;
        int kTengah = pusat == null ? 0 : Terdekat(pusat, pusatTengah ?? Vector2.zero);
        // segitiga botol tengah per submesh, lalu verteks dipadatkan (verteks botol lain ikut dibuang)
        var sub = new List<List<int>>(); var peta = new Dictionary<int, int>(); var pakai = new List<int>();
        for (int s = 0; s < asal.subMeshCount; s++)
        {
            var ix = asal.GetTriangles(s); var simpan = new List<int>();
            for (int i = 0; i + 2 < ix.Length; i += 3)
            {
                var c = akar.InverseTransformPoint(tf.TransformPoint((v[ix[i]] + v[ix[i + 1]] + v[ix[i + 2]]) / 3f));
                if (pusat != null && Terdekat(pusat, new Vector2(c.x, c.z)) != kTengah) continue;
                for (int j = 0; j < 3; j++)
                {
                    int lama = ix[i + j], baru;
                    if (!peta.TryGetValue(lama, out baru)) { baru = pakai.Count; peta[lama] = baru; pakai.Add(lama); }
                    simpan.Add(baru);
                }
            }
            sub.Add(simpan);
        }
        if (pakai.Count == 0) { _cacheTunggal[asal] = null; return null; }
        var nrm = asal.normals; var uv = asal.uv; var tg = asal.tangents; var col = asal.colors;
        var m = new Mesh { name = asal.name + "_Tunggal" };
        m.SetVertices(pakai.Select(i => v[i]).ToList());
        if (nrm != null && nrm.Length == v.Length) m.SetNormals(pakai.Select(i => nrm[i]).ToList());
        if (uv != null && uv.Length == v.Length) m.SetUVs(0, pakai.Select(i => uv[i]).ToList());
        if (tg != null && tg.Length == v.Length) m.SetTangents(pakai.Select(i => tg[i]).ToList());
        if (col != null && col.Length == v.Length) m.SetColors(pakai.Select(i => col[i]).ToList());
        m.subMeshCount = sub.Count;
        for (int s = 0; s < sub.Count; s++) m.SetTriangles(sub[s], s);
        if (nrm == null || nrm.Length != v.Length) m.RecalculateNormals();
        m.RecalculateBounds();
        Directory.CreateDirectory(FOLDER_ERLEN_TUNGGAL);
        string path = FOLDER_ERLEN_TUNGGAL + "/" + asal.name.Replace("/", "_") + "_Tunggal.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        _cacheTunggal[asal] = m;
        return m;
    }

    // ------------------------------------------------------------------ pintu kaca lobi (akses jeriken)
    const string NAMA_PINTU_KACA = "Pintu_Kaca_Lobi_Lab_Terpadu2";

    /// Pintu kaca geser ganda di pintu masuk barat lobi lantai 1 (koordinat OBJ: x 1.8, z -8.8..-4.6).
    /// Kaca mati di kiri-kanan & dinding kaca ke koridor ada di model OBJ (v38). Pintu terkunci sampai pemain
    /// membawa Keycard Lab Terpadu 2 (item cerita "KartuLab", meja dosen F204). Satpam/monster tetap bisa membuka.
    static string BuatPintuKacaLab(Transform root, System.Func<string, Material> matMtl)
    {
        Material kaca = matMtl("kaca"), kusen = matMtl("kusen_putih") ?? matMtl("logam_putih"), krom = matMtl("logam_krom") ?? kusen;
        var grup = new GameObject(NAMA_PINTU_KACA);
        Undo.RegisterCreatedObjectUndo(grup, "Pintu kaca lobi Lab Terpadu 2");
        grup.transform.SetParent(root, false);
        grup.transform.localPosition = posisiLab;
        Vector3 sumbu = Obj(Vector3.forward);                       // arah lebar bukaan (sepanjang z OBJ)
        const float X_DAUN = 2.0f, Y0 = 0.01f, Y1 = 2.38f;          // daun sedikit di dalam lobi, di depan kaca mati
        float h = Y1 - Y0;
        var bukaan = new[] { new Vector2(-7.75f, -6.69f), new Vector2(-6.71f, -5.65f) };
        PintuInteraktif pA = null;
        for (int i = 0; i < 2; i++)
        {
            float za = bukaan[i].x, zb = bukaan[i].y, w = zb - za, zc = (za + zb) / 2f;
            var daun = new GameObject(i == 0 ? "PintuKaca_Lobi_A" : "PintuKaca_Lobi_B");
            daun.transform.SetParent(grup.transform, false);
            daun.transform.localPosition = Obj(new Vector3(X_DAUN, Y0, zc));
            Kotak("Kaca", daun.transform, kaca, Vector3.up * (h / 2f), sumbu, new Vector3(w - 0.08f, h - 0.14f, 0.012f), false);
            Kotak("Rangka_Kiri", daun.transform, kusen, Obj(new Vector3(0f, h / 2f, -w / 2f + 0.025f)), sumbu, new Vector3(0.05f, h, 0.045f), false);
            Kotak("Rangka_Kanan", daun.transform, kusen, Obj(new Vector3(0f, h / 2f, w / 2f - 0.025f)), sumbu, new Vector3(0.05f, h, 0.045f), false);
            Kotak("Rangka_Atas", daun.transform, kusen, Vector3.up * (h - 0.035f), sumbu, new Vector3(w, 0.07f, 0.045f), false);
            Kotak("Rangka_Bawah", daun.transform, kusen, Vector3.up * 0.05f, sumbu, new Vector3(w, 0.1f, 0.045f), false);
            // gagang tarik vertikal di sisi tengah (kedua muka kaca)
            float zg = (i == 0 ? 1f : -1f) * (w / 2f - 0.12f);
            foreach (float sx in new[] { -0.045f, 0.045f })
                Kotak("Gagang", daun.transform, krom, Obj(new Vector3(sx, 1.05f, zg)), sumbu, new Vector3(0.025f, 0.6f, 0.025f), false);
            var bc = daun.AddComponent<BoxCollider>();
            bc.center = Vector3.up * (h / 2f);
            bc.size = new Vector3(0.08f, h, w);                       // lokal daun = ruang root: lebar daun sepanjang z
            var pi = daun.AddComponent<PintuInteraktif>();
            pi.jenis = PintuInteraktif.Jenis.Geser;
            pi.offsetGeser = Obj(new Vector3(0f, 0f, (i == 0 ? -1f : 1f) * (w - 0.04f)));   // menggeser ke balik kaca mati
            pi.kecepatan = 3f;
            pi.sensorOtomatis = true;
            pi.jarakSensor = 2.6f;
            pi.terkunci = true;
            if (pA) { pA.pasangan = pi; pi.pasangan = pA; } else pA = pi;
        }
        // ambang atas rel pintu geser
        Kotak("Rel_Atas", grup.transform, kusen, Obj(new Vector3(X_DAUN, Y1 + 0.035f, -6.7f)), sumbu, new Vector3(4.2f, 0.07f, 0.1f), false);

        var kartu = pA.gameObject.AddComponent<PintuKacaKartu>();
        kartu.pintu = pA;
        kartu.idKartu = "KartuLab";
        kartu.namaKartu = "Keycard Lab Terpadu 2";
        kartu.jarak = 2.4f;
        kartu.tugasSetelahBuka = "Cari jeriken bensin di lobi Lab Terpadu 2.";
        kartu.dialogTerkunci = new[]
        {
            "Pintu kacanya terkunci... jerikennya kelihatan di dalam lobi!",
            "Butuh keycard. Dosen lab biasanya mengajar di Gedung F... mungkin ketinggalan di salah satu kelas di sana.",
        };
        kartu.tugasTerkunci = "Cari Keycard Lab Terpadu 2 di kelas-kelas Gedung F.";

        // satpam/monster tidak menabrak kaca baru walau NavMesh belum di-bake ulang
        var penghalang = new[]
        {
            new[] { new Vector3(5.2f, 1.3f, -13.2f), new Vector3(5.6f, 2.6f, 0.12f) },   // dinding kaca lobi -> koridor
            new[] { new Vector3(1.8f, 1.2f, -8.275f), new Vector3(0.12f, 2.4f, 1.05f) }, // kaca mati utara
            new[] { new Vector3(1.8f, 1.2f, -5.125f), new Vector3(0.12f, 2.4f, 1.05f) }, // kaca mati selatan
        };
        for (int i = 0; i < penghalang.Length; i++)
        {
            var g = new GameObject("Penghalang_NavMesh_Kaca_" + (i + 1));
            g.transform.SetParent(grup.transform, false);
            g.transform.localPosition = Obj(penghalang[i][0]);
            var ob = g.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            ob.size = penghalang[i][1];
            ob.carving = true;
        }
        foreach (var t in grup.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        return "pintu kaca geser ganda terkunci (butuh Keycard Lab Terpadu 2 dari F204), dinding kaca ke koridor";
    }

    /// Material cat pintu (URP Lit).
    static Material MatCat(string pathMat, string folder, Color warna, float metalik, float halus)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(pathMat);
        if (m) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warna);
        if (m.HasProperty("_Color")) m.SetColor("_Color", warna);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metalik);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", halus);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", halus);
        Directory.CreateDirectory(folder);
        AssetDatabase.CreateAsset(m, pathMat);
        return m;
    }

    static string PathFoto(float w, float h)
    {
        return FOLDER_FOTO + "/PintuLab_" + Mathf.RoundToInt(w * 100) + "x" + Mathf.RoundToInt(h * 100) + ".fbx";
    }

    /// FBX daun pintu (diekspor dari Blender).
    static GameObject ModelPintu(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return null;
        if (imp.materialImportMode != ModelImporterMaterialImportMode.None || imp.importAnimation || imp.animationType != ModelImporterAnimationType.None)
        {
            // material diganti di script (URP), animasi buka/tutup dijalankan PintuInteraktif seperti pintu Gedung E & F
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    /// Pasang model pintu putih di bawah engsel: diputar otomatis supaya daun memanjang ke +X lokal (0..w), alas y = 0,
    /// apa pun konversi sumbu Blender -> Unity. Material: cat putih + gagang/engsel krom.
    static void DaunModel(Transform engsel, GameObject model, float w, float h, Material[] slot)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(model, engsel);
        g.name = "Daun";
        g.transform.localPosition = Vector3.zero; g.transform.localScale = Vector3.one;
        Quaternion terbaik = Quaternion.identity; float galat = float.MaxValue;
        foreach (var e in new[] { new Vector3(0, 0, 0), new Vector3(0, 180, 0), new Vector3(-90, 0, 0), new Vector3(90, 0, 0),
                                  new Vector3(-90, 180, 0), new Vector3(90, 180, 0), new Vector3(180, 0, 0), new Vector3(180, 180, 0) })
        {
            g.transform.localRotation = Quaternion.Euler(e);
            var b = BatasLokal(g.transform, engsel);
            float s = b.size.y > 0.01f ? h / b.size.y : 1f;
            float err = Mathf.Abs(b.min.x * s) + Mathf.Abs(b.max.x * s - w) + Mathf.Abs(b.min.y * s) + Mathf.Abs(b.max.y * s - h);
            if (err < galat) { galat = err; terbaik = g.transform.localRotation; }
        }
        g.transform.localRotation = terbaik;
        var bb = BatasLokal(g.transform, engsel);
        if (bb.size.y > 0.01f && Mathf.Abs(bb.size.y - h) > 0.05f) g.transform.localScale = Vector3.one * (h / bb.size.y);  // jaga-jaga skala unit FBX
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = slot[Mathf.Min(i, slot.Length - 1)];   // slot 0 = cat, 1 = krom, 2 = gelap
            r.sharedMaterials = mats;
        }
        var bc = g.AddComponent<BoxCollider>();
        var bl = BatasLokal(g.transform, g.transform);
        bc.center = bl.center; bc.size = new Vector3(bl.size.x, bl.size.y, bl.size.z);
        GameObjectUtility.SetStaticEditorFlags(g, 0);
        foreach (Transform c in g.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
    }

    static Bounds BatasLokal(Transform obj, Transform ruang)
    {
        bool ada = false; Bounds hasil = new Bounds();
        foreach (var mf in obj.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            var b = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var q = ruang.InverseTransformPoint(mf.transform.TransformPoint(p));
                if (!ada) { hasil = new Bounds(q, Vector3.zero); ada = true; } else hasil.Encapsulate(q);
            }
        }
        return hasil;
    }

    /// Material daun pintu dari foto (URP Lit, alpha clip -> lubang kaca intip tembus pandang).
    static Material MatPintuFoto(string pathTekstur, string pathMat)
    {
        var imp = AssetImporter.GetAtPath(pathTekstur) as TextureImporter;
        if (imp == null) return null;
        if (!imp.alphaIsTransparency || imp.wrapMode != TextureWrapMode.Clamp)
        { imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport(); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(pathTekstur);
        if (!tex) return null;
        var m = AssetDatabase.LoadAssetAtPath<Material>(pathMat);
        bool baru = m == null;
        if (baru) m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); }
        if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white); }
        if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);
        if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.5f);
        m.EnableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "TransparentCutout");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.35f);
        if (baru) { Directory.CreateDirectory(Path.GetDirectoryName(pathMat)); AssetDatabase.CreateAsset(m, pathMat); }
        else EditorUtility.SetDirty(m);
        return m;
    }

    /// Daun pintu bertekstur foto: memanjang ke +X lokal engsel (0..lebar), alas y = 0, tebal 4 cm di tengah z = 0.
    /// Sisi depan (+Z) = foto dengan papan nama, sisi belakang (-Z) = foto tanpa papan; kaca intip & gagang sejajar di kedua sisi.
    static void DaunFoto(Transform engsel, float w, float h, Material depan, Material belakang, Material tepi, Material kaca, Material krom)
    {
        const float t = 0.04f;
        var g = new GameObject("Daun");
        g.transform.SetParent(engsel, false);
        var v = new List<Vector3>(); var uv = new List<Vector2>();
        var sDepan = new List<int>(); var sBelakang = new List<int>(); var sTepi = new List<int>();
        System.Action<List<int>, Vector3[], Vector2[], Vector3> quad = (tri, p, q, n) =>
        {
            int b = v.Count; v.AddRange(p); uv.AddRange(q);
            bool balik = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), n) < 0f;
            if (balik) tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 }); else tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        };
        float z = t / 2f;
        // depan: dilihat dari +Z, kiri penonton = ujung bebas (x = w) -> u = (w - x) / w
        quad(sDepan, new[] { new Vector3(0, 0, z), new Vector3(w, 0, z), new Vector3(w, h, z), new Vector3(0, h, z) },
             new[] { new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) }, Vector3.forward);
        // belakang: dilihat dari -Z, kiri penonton = engsel (x = 0) -> u = x / w (foto belakang sudah dicerminkan)
        quad(sBelakang, new[] { new Vector3(0, 0, -z), new Vector3(w, 0, -z), new Vector3(w, h, -z), new Vector3(0, h, -z) },
             new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, Vector3.back);
        Vector2 u0 = new Vector2(0.97f, 0.02f), u1 = new Vector2(0.99f, 0.02f), u2 = new Vector2(0.99f, 0.3f), u3 = new Vector2(0.97f, 0.3f);
        var uvTepi = new[] { u0, u1, u2, u3 };
        quad(sTepi, new[] { new Vector3(0, 0, -z), new Vector3(0, 0, z), new Vector3(0, h, z), new Vector3(0, h, -z) }, uvTepi, Vector3.left);
        quad(sTepi, new[] { new Vector3(w, 0, -z), new Vector3(w, 0, z), new Vector3(w, h, z), new Vector3(w, h, -z) }, uvTepi, Vector3.right);
        quad(sTepi, new[] { new Vector3(0, h, -z), new Vector3(w, h, -z), new Vector3(w, h, z), new Vector3(0, h, z) }, uvTepi, Vector3.up);
        quad(sTepi, new[] { new Vector3(0, 0, -z), new Vector3(w, 0, -z), new Vector3(w, 0, z), new Vector3(0, 0, z) }, uvTepi, Vector3.down);
        // dinding dalam lubang kaca (supaya tebal daun terlihat dari celah kaca)
        float kx0 = w * (1f - KACA_U1), kx1 = w * (1f - KACA_U0), ky0 = h * KACA_V0, ky1 = h * KACA_V1;
        quad(sTepi, new[] { new Vector3(kx0, ky0, -z), new Vector3(kx0, ky0, z), new Vector3(kx0, ky1, z), new Vector3(kx0, ky1, -z) }, uvTepi, Vector3.right);
        quad(sTepi, new[] { new Vector3(kx1, ky0, -z), new Vector3(kx1, ky0, z), new Vector3(kx1, ky1, z), new Vector3(kx1, ky1, -z) }, uvTepi, Vector3.left);
        quad(sTepi, new[] { new Vector3(kx0, ky0, -z), new Vector3(kx1, ky0, -z), new Vector3(kx1, ky0, z), new Vector3(kx0, ky0, z) }, uvTepi, Vector3.up);
        quad(sTepi, new[] { new Vector3(kx0, ky1, -z), new Vector3(kx1, ky1, -z), new Vector3(kx1, ky1, z), new Vector3(kx0, ky1, z) }, uvTepi, Vector3.down);
        var mesh = new Mesh { name = "DaunPintuLab" };
        mesh.SetVertices(v); mesh.SetUVs(0, uv);
        mesh.subMeshCount = 3;
        mesh.SetTriangles(sDepan, 0); mesh.SetTriangles(sBelakang, 1); mesh.SetTriangles(sTepi, 2);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string path = FOLDER_LAB + "/Materials/Mesh_Pintu/DaunPintuLab_" + Mathf.RoundToInt(w * 100) + "x" + Mathf.RoundToInt(h * 100) + ".asset";
        var lama = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (lama) mesh = lama;
        else { Directory.CreateDirectory(Path.GetDirectoryName(path)); AssetDatabase.CreateAsset(mesh, path); }
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterials = new[] { depan, belakang, tepi };
        var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(w / 2f, h / 2f, 0f); bc.size = new Vector3(w, h, t);

        // kaca bening di tengah lubang
        if (kaca) Kotak("Kaca", g.transform, kaca, new Vector3((kx0 + kx1) / 2f, (ky0 + ky1) / 2f, 0f), Vector3.right, new Vector3(kx1 - kx0, ky1 - ky0, 0.006f), false, true);
        // gagang tuas stainless di kedua sisi (posisi sama dengan gagang di foto)
        if (krom)
        {
            float gx = w * (1f - GAGANG_U), gy = h * GAGANG_V;
            foreach (float sisi in new[] { 1f, -1f })
            {
                Kotak("Plat_Gagang", g.transform, krom, new Vector3(gx, gy - 0.03f, sisi * (z + 0.004f)), Vector3.right, new Vector3(0.045f, 0.16f, 0.008f), false, true);
                Kotak("Tuas_Gagang", g.transform, krom, new Vector3(gx - 0.055f, gy, sisi * (z + 0.035f)), Vector3.right, new Vector3(0.13f, 0.02f, 0.02f), false, true);
                Kotak("Leher_Gagang", g.transform, krom, new Vector3(gx, gy, sisi * (z + 0.02f)), Vector3.right, new Vector3(0.02f, 0.02f, 0.03f), false, true);
            }
        }
        GameObjectUtility.SetStaticEditorFlags(g, 0);
    }

    /// Kotak sederhana (cube) dengan material. 'lokal' = posisi & skala relatif induk (dipakai untuk bagian daun pintu).
    static GameObject Kotak(string nama, Transform induk, Material mat, Vector3 pos, Vector3 sumbuX, Vector3 ukuran, bool collider, bool lokal = false)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = nama;
        g.transform.SetParent(induk, false);
        g.transform.localPosition = pos;
        if (!lokal) g.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(sumbuX, Vector3.up), Vector3.up);
        g.transform.localScale = ukuran;
        if (mat) g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        GameObjectUtility.SetStaticEditorFlags(g, 0);
        return g;
    }

    // ------------------------------------------------------------------ tanggul jembatan
    /// Tanah tinggi berumput di ujung barat jembatan penghubung (seperti aslinya: jembatan menghubungkan jalan atas ke lantai 2).
    /// Bentuk limas terpancung: puncak rata +4.18 m, lereng timur = talud asli model lab, lereng lain landai ke tanah.
    /// Di puncaknya jalur paving + jalur paving turun di lereng barat (menghadap Gedung E), dan bolder kuning-hitam di tepi talud.
    static int BuatTanggul(Transform root, Material rumput, Material paving, Material kuning, Material hitam)
    {
        var g = new GameObject("Tanggul_Jembatan");
        Undo.RegisterCreatedObjectUndo(g, "Tanggul jembatan");
        g.transform.SetParent(root, false);
        g.transform.localPosition = posisiLab;             // titik di bawah ini memakai koordinat file OBJ lab
        g.transform.localRotation = Quaternion.identity;

        var v = new List<Vector3>(); var uv = new List<Vector2>();
        var tRumput = new List<int>(); var tPaving = new List<int>();
        System.Action<List<int>, Vector3[], Vector3> poli = (tri, pObj, arahObj) =>
        {
            var p = pObj.Select(Obj).ToArray(); var arah = Obj(arahObj);   // koordinat OBJ lab -> ruang root
            int b = v.Count;
            foreach (var q in p) { v.Add(q); uv.Add(new Vector2(q.x, q.z) * 0.25f); }
            for (int i = 1; i + 1 < p.Length; i++)
            {
                bool balik = Vector3.Dot(Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]), arah) < 0f;
                if (balik) tri.AddRange(new[] { b, b + i + 1, b + i }); else tri.AddRange(new[] { b, b + i, b + i + 1 });
            }
        };
        Rect A = TANGGUL_ATAS, K = TANGGUL_KAKI; float y = TANGGUL_Y, y0 = -0.02f;
        Vector3 a00 = new Vector3(A.xMin, y, A.yMin), a10 = new Vector3(A.xMax, y, A.yMin), a11 = new Vector3(A.xMax, y, A.yMax), a01 = new Vector3(A.xMin, y, A.yMax);
        Vector3 k00 = new Vector3(K.xMin, y0, K.yMin), k10 = new Vector3(K.xMax, y0, K.yMin), k11 = new Vector3(K.xMax, y0, K.yMax), k01 = new Vector3(K.xMin, y0, K.yMax);
        poli(tRumput, new[] { a00, a10, a11, a01 }, Vector3.up);                         // puncak
        poli(tRumput, new[] { a10, k10, k11, a11 }, new Vector3(1f, 1f, 0f));            // lereng timur (talud, ke arah gedung lab)
        poli(tRumput, new[] { a00, a01, k01, k00 }, new Vector3(-1f, 1f, 0f));           // lereng barat (ke arah Gedung E)
        poli(tRumput, new[] { a00, k00, k10, a10 }, new Vector3(0f, 1f, -1f));           // lereng utara
        poli(tRumput, new[] { a01, a11, k11, k01 }, new Vector3(0f, 1f, 1f));            // lereng selatan

        // jalur paving di puncak (sepanjang tanggul) + jalur turun di lereng barat segaris jembatan
        float yp = y + 0.012f;
        poli(tPaving, new[] { new Vector3(-25f, yp, A.yMin + 0.5f), new Vector3(-22f, yp, A.yMin + 0.5f), new Vector3(-22f, yp, A.yMax - 0.5f), new Vector3(-25f, yp, A.yMax - 0.5f) }, Vector3.up);
        float zj0 = -16.2f, zj1 = -12.6f;                     // selebar jembatan penghubung
        poli(tPaving, new[] { new Vector3(A.xMin, yp, zj0), new Vector3(-22f, yp, zj0), new Vector3(-22f, yp, zj1), new Vector3(A.xMin, yp, zj1) }, Vector3.up);
        float dx = (A.xMin - K.xMin);
        System.Func<float, float, Vector3> lerengBarat = (x, z) => new Vector3(x, y0 + (y - y0) * (x - K.xMin) / dx + 0.012f, z);
        poli(tPaving, new[] { lerengBarat(A.xMin, zj0), lerengBarat(A.xMin, zj1), lerengBarat(K.xMin, zj1), lerengBarat(K.xMin, zj0) }, new Vector3(-1f, 1f, 0f));

        var mesh = new Mesh { name = "Tanggul_Jembatan" };
        mesh.SetVertices(v); mesh.SetUVs(0, uv);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(tRumput, 0); mesh.SetTriangles(tPaving, 1);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string path = FOLDER_LAB + "/Materials/Tanggul_Jembatan_Mesh.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        AssetDatabase.CreateAsset(mesh, path);
        var tanah = new GameObject("Tanggul_Rumput");
        tanah.transform.SetParent(g.transform, false);
        tanah.AddComponent<MeshFilter>().sharedMesh = mesh;
        tanah.AddComponent<MeshRenderer>().sharedMaterials = new[] { rumput, paving };
        tanah.AddComponent<MeshCollider>().sharedMesh = mesh;
        GameObjectUtility.SetStaticEditorFlags(tanah, StaticEditorFlags.BatchingStatic);

        // bolder beton kuning-hitam di tepi talud (foto: deretan bolder sepanjang tepi jalan atas)
        if (!kuning || !hitam) return 0;
        var mb = MeshBolder();
        var grup = new GameObject("Bolder_Tepi_Tanggul");
        grup.transform.SetParent(g.transform, false);
        int n = 0;
        for (float z = A.yMin + 1f; z <= A.yMax - 1f; z += 2.5f)
        {
            if (z > -19f && z < -11.4f) continue;              // celah jembatan & ujung ram
            var b = new GameObject("Bolder_" + (++n));
            b.transform.SetParent(grup.transform, false);
            b.transform.localPosition = Obj(new Vector3(A.xMax - 0.45f, y, z));
            b.AddComponent<MeshFilter>().sharedMesh = mb;
            b.AddComponent<MeshRenderer>().sharedMaterials = new[] { kuning, hitam };
            var bc = b.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.45f, 0f); bc.size = new Vector3(0.3f, 0.9f, 0.3f);
            GameObjectUtility.SetStaticEditorFlags(b, StaticEditorFlags.BatchingStatic);
        }
        return n;
    }

    /// Bolder beton 0.3 x 0.9 m, belang kuning-hitam (4 belang, puncak kuning).
    static Mesh MeshBolder()
    {
        string path = FOLDER_LAB + "/Materials/Bolder_Tanggul_Mesh.asset";
        var lama = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (lama) return lama;
        var v = new List<Vector3>(); var tk = new List<int>(); var th = new List<int>();
        float r = 0.15f;
        float[] batas = { 0f, 0.22f, 0.45f, 0.67f, 0.9f };
        for (int i = 0; i < 4; i++)
        {
            var tri = (i % 2 == 0) ? th : tk;                  // bawah hitam, atas kuning
            float y0 = batas[i], y1 = batas[i + 1];
            var sudut = new[] { new Vector3(-r, 0, -r), new Vector3(r, 0, -r), new Vector3(r, 0, r), new Vector3(-r, 0, r) };
            for (int s = 0; s < 4; s++)
            {
                Vector3 p0 = sudut[s], p1 = sudut[(s + 1) % 4];
                int b = v.Count;
                v.Add(p0 + Vector3.up * y0); v.Add(p1 + Vector3.up * y0); v.Add(p1 + Vector3.up * y1); v.Add(p0 + Vector3.up * y1);
                tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
        }
        int c = v.Count;                                       // tutup atas (kuning)
        v.Add(new Vector3(-r, 0.9f, -r)); v.Add(new Vector3(r, 0.9f, -r)); v.Add(new Vector3(r, 0.9f, r)); v.Add(new Vector3(-r, 0.9f, r));
        tk.AddRange(new[] { c, c + 2, c + 1, c, c + 3, c + 2 });
        var mesh = new Mesh { name = "Bolder_Tanggul" };
        mesh.SetVertices(v);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(tk, 0); mesh.SetTriangles(th, 1);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // ------------------------------------------------------------------ pembatas pohon
    static int BuatPembatas(Transform root, Renderer[] semua)
    {
        var grup = new GameObject("Pembatas_Pohon");
        Undo.RegisterCreatedObjectUndo(grup, "Pembatas pohon");
        grup.transform.SetParent(root, false);

        // material pohon yang sama dengan pohon Gedung E & F (Batang & Daun)
        Material batang = null, daun = null;
        foreach (var r in semua)
            foreach (var m in r.sharedMaterials)
            {
                if (!m) continue;
                if (!batang && m.name == "Batang") batang = m;
                if (!daun && m.name == "Daun") daun = m;
            }
        if (!batang) batang = MaterialAsli.Polos(FOLDER_LAB + "/Materials/Batang_Pohon.mat", new Color(0.36f, 0.25f, 0.16f), false);
        if (!daun) daun = MaterialAsli.Polos(FOLDER_LAB + "/Materials/Daun_Pohon.mat", new Color(0.18f, 0.42f, 0.14f), false);
        var mesh = MeshPohon();

        var acak = new System.Random(214);
        int n = 0;
        Rect a = areaBermain;
        var sisi = new[] {
            new[] { new Vector2(a.xMin, a.yMin), new Vector2(a.xMax, a.yMin) },
            new[] { new Vector2(a.xMax, a.yMin), new Vector2(a.xMax, a.yMax) },
            new[] { new Vector2(a.xMax, a.yMax), new Vector2(a.xMin, a.yMax) },
            new[] { new Vector2(a.xMin, a.yMax), new Vector2(a.xMin, a.yMin) } };
        foreach (var s in sisi)
        {
            float panjang = Vector2.Distance(s[0], s[1]);
            int jumlah = Mathf.Max(1, Mathf.RoundToInt(panjang / jarakPohon));
            for (int i = 0; i < jumlah; i++)
            {
                Vector2 p = Vector2.Lerp(s[0], s[1], (i + 0.5f) / jumlah);
                var g = new GameObject("Pohon_" + (++n));
                g.transform.SetParent(grup.transform, false);
                g.transform.localPosition = new Vector3(p.x + (float)(acak.NextDouble() - 0.5) * 1.2f, -0.05f, p.y + (float)(acak.NextDouble() - 0.5) * 1.2f);
                g.transform.localRotation = Quaternion.Euler(0f, (float)acak.NextDouble() * 360f, 0f);
                float sk = 0.85f + (float)acak.NextDouble() * 0.35f;
                g.transform.localScale = Vector3.one * sk;
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                g.AddComponent<MeshRenderer>().sharedMaterials = new[] { batang, daun };
                GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
            }
            // dinding tak terlihat sepanjang sisi (setinggi 12 m) - pemain tidak bisa keluar area
            var w = new GameObject("Dinding_Pembatas");
            w.transform.SetParent(grup.transform, false);
            Vector2 c = (s[0] + s[1]) / 2f;
            w.transform.localPosition = new Vector3(c.x, 6f, c.y);
            bool sepanjangX = Mathf.Abs(s[0].y - s[1].y) < 0.01f;
            var bc = w.AddComponent<BoxCollider>();
            bc.size = sepanjangX ? new Vector3(panjang + 2f, 12f, 1.5f) : new Vector3(1.5f, 12f, panjang + 2f);
        }
        return n;
    }

    /// Pohon cemara sederhana: batang silinder + 3 kerucut daun (gaya sama dengan pohon Gedung E & F), tinggi ±6.8 m.
    static Mesh MeshPohon()
    {
        string path = FOLDER_LAB + "/Materials/Pohon_Pembatas_Mesh.asset";
        var lama = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (lama) return lama;
        var v = new List<Vector3>(); var tBatang = new List<int>(); var tDaun = new List<int>();
        // batang
        int sisi = 6; float rb = 0.15f, hb = 1.6f;
        for (int i = 0; i < sisi; i++)
        {
            float a0 = i * Mathf.PI * 2f / sisi, a1 = (i + 1) * Mathf.PI * 2f / sisi;
            int b = v.Count;
            v.Add(new Vector3(Mathf.Cos(a0) * rb, 0f, Mathf.Sin(a0) * rb)); v.Add(new Vector3(Mathf.Cos(a1) * rb, 0f, Mathf.Sin(a1) * rb));
            v.Add(new Vector3(Mathf.Cos(a1) * rb, hb, Mathf.Sin(a1) * rb)); v.Add(new Vector3(Mathf.Cos(a0) * rb, hb, Mathf.Sin(a0) * rb));
            tBatang.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }
        // daun: 3 kerucut bertumpuk
        foreach (var k in new[] { new Vector3(1.8f, 1.2f, 3.9f), new Vector3(1.4f, 2.9f, 5.4f), new Vector3(0.9f, 4.4f, 6.8f) })
        {
            int n = 9; float r = k.x, y0 = k.y, y1 = k.z;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                int b = v.Count;
                v.Add(new Vector3(Mathf.Cos(a0) * r, y0, Mathf.Sin(a0) * r)); v.Add(new Vector3(Mathf.Cos(a1) * r, y0, Mathf.Sin(a1) * r)); v.Add(new Vector3(0f, y1, 0f));
                tDaun.AddRange(new[] { b, b + 2, b + 1 });
                int c = v.Count;                                       // alas kerucut
                v.Add(new Vector3(0f, y0, 0f)); v.Add(new Vector3(Mathf.Cos(a0) * r, y0, Mathf.Sin(a0) * r)); v.Add(new Vector3(Mathf.Cos(a1) * r, y0, Mathf.Sin(a1) * r));
                tDaun.AddRange(new[] { c, c + 2, c + 1 });
            }
        }
        var mesh = new Mesh { name = "Pohon_Pembatas" };
        mesh.SetVertices(v);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(tBatang, 0);
        mesh.SetTriangles(tDaun, 1);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static void BuatBensin(GameObject model, Transform induk, Vector3 pos, Quaternion rot)
    {
        RaycastHit hit;
        if (Physics.Raycast(pos + Vector3.up * 1.0f, Vector3.down, out hit, 2f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;
        var g = new GameObject("Jeriken_Bensin");
        g.transform.SetParent(induk, false);
        g.transform.position = pos;
        g.transform.rotation = rot;
        var vis = (GameObject)PrefabUtility.InstantiatePrefab(model);
        vis.transform.SetParent(g.transform, false);
        foreach (var c in vis.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

        // material dari tekstur asli (textures/DefaultMaterial_*.png)
        string folderTex = FOLDER_BENSIN + "/textures";
        MaterialAsli.TerapkanPerNama(vis, folderTex + "/{0}", FOLDER_BENSIN + "/Materials");
        var cadangan = MaterialAsli.Buat(folderTex + "/DefaultMaterial", FOLDER_BENSIN + "/Materials/DefaultMaterial_Asli.mat");
        if (cadangan)
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name.EndsWith("_Asli") ? m : cadangan).ToArray();

        // ukuran asli model (43 x 20 x 58 cm) dipakai; jaga-jaga kalau satuan file berbeda
        Bounds b = Batas(g.transform, vis);
        if (b.size.y > 1.5f || b.size.y < 0.15f) { vis.transform.localScale *= 0.58f / Mathf.Max(0.0001f, b.size.y); b = Batas(g.transform, vis); }
        vis.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        b = Batas(g.transform, vis);

        var bc = g.AddComponent<BoxCollider>();
        bc.center = b.center; bc.size = b.size + Vector3.one * 0.05f;
        var ic = g.AddComponent<ItemCerita>();
        ic.id = "Bensin"; ic.namaItem = "Jeriken Bensin";
        ic.dialogDidapat = new[] { "Jeriken bensin! Masih ada isinya...", "Cepat kembali ke motor sebelum satpam datang." };
        ic.tugasBerikutnya = "Kembali ke motormu di parkiran dan isi bensinnya.";
        GameObjectUtility.SetStaticEditorFlags(g, 0);
    }

    struct Info { public Color warna; public bool emisi; }

    // baca warna Kd + transparansi d (+ Ke = bercahaya) dari file .mtl
    static Dictionary<string, Info> BacaMtl(string path)
    {
        var hasil = new Dictionary<string, Info>();
        if (!File.Exists(path)) return hasil;
        string nama = null; Info info = new Info { warna = Color.white };
        var ci = CultureInfo.InvariantCulture;
        foreach (var baris in File.ReadAllLines(path))
        {
            var b = baris.Trim().Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (b.Length == 0) continue;
            if (b[0] == "newmtl" && b.Length > 1)
            {
                if (nama != null) hasil[nama] = info;
                nama = b[1]; info = new Info { warna = Color.white };
            }
            else if (b[0] == "Kd" && b.Length > 3)
                info.warna = new Color(float.Parse(b[1], ci), float.Parse(b[2], ci), float.Parse(b[3], ci), info.warna.a);
            else if (b[0] == "d" && b.Length > 1)
                info.warna.a = float.Parse(b[1], ci);
            else if (b[0] == "Tr" && b.Length > 1)
                info.warna.a = 1f - float.Parse(b[1], ci);
            else if (b[0] == "Ke" && b.Length > 3)
                info.emisi = float.Parse(b[1], ci) + float.Parse(b[2], ci) + float.Parse(b[3], ci) > 0.05f;
        }
        if (nama != null) hasil[nama] = info;
        return hasil;
    }

    static Bounds Batas(Transform ruang, GameObject g)
    {
        Bounds hasil = new Bounds(); bool ada = false;
        foreach (var r in g.GetComponentsInChildren<Renderer>(false))
        {
            var mf = r.GetComponent<MeshFilter>();
            Bounds mb; Matrix4x4 m;
            if (mf && mf.sharedMesh) { mb = mf.sharedMesh.bounds; m = ruang.worldToLocalMatrix * r.transform.localToWorldMatrix; }
            else { mb = r.bounds; m = ruang.worldToLocalMatrix; }
            for (int i = 0; i < 8; i++)
            {
                var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = m.MultiplyPoint3x4(c);
                if (!ada) { hasil = new Bounds(p, Vector3.zero); ada = true; } else hasil.Encapsulate(p);
            }
        }
        return hasil;
    }

    static GameObject CariModel(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return null;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (go) return go;
        }
        return null;
    }
}
