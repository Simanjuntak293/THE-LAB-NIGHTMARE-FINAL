using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Menu: Tools > The Lab Nightmare > Pasang Toilet, Urinal & Laptop (asli)
/// - toilet.fbx  -> di setiap bilik WC Gedung E & F (60 kloset)
/// - UrinalFinal.fbx -> di setiap WC pria Gedung E & F (36 urinal)
/// - LaptopSET.fbx -> SATU laptop (yang terbuka) di meja dosen kelas E101, bisa diambil (item didapat +1)
/// - Intro "tertidur pulas" dipasang di titik spawn kelas E101.
/// File model dipakai APA ADANYA; hanya diatur di scene lewat Transform (posisi/rotasi/skala) dan
/// bagian tambahan dari file Blender (lampu, kamera, lantai latar, laptop kedua) disembunyikan di scene.
/// Dipanggil juga otomatis oleh tombol PASANG Mode Horor.
public static class PasangPerabotAsli
{
    const string NAMA_ROOT = "GedungEF_ITK_Horor";
    const string NAMA_GRUP = "Perabot_Asli";
    public const string FOLDER_TOILET = "Assets/Models/Toilet";
    public const string FOLDER_URINAL = "Assets/Models/Urinal";
    public const string FOLDER_LAPTOP = "Assets/Models/Laptop";

    const float TINGGI_URINAL = 0.62f;     // tinggi badan urinal sungguhan (m)
    const float URINAL_DARI_LANTAI = 0.35f; // urinal gantung: jarak bawah urinal dari lantai (m)
    const float LEBAR_LAPTOP = 0.34f;      // lebar laptop 14 inci (m)

    [MenuItem("Tools/The Lab Nightmare/Pasang Toilet, Urinal & Laptop (asli)")]
    static void Menu()
    {
        var root = GameObject.Find(NAMA_ROOT);
        if (!root)
        {
            EditorUtility.DisplayDialog("Perabot Asli", "Gedung E & F (Mode Horor) belum ada di scene.\nKlik PASANG di jendela Mode Horor dulu.", "OK");
            return;
        }
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Pasang Perabot Asli");
        string pesan;
        PasangSemua(root.transform, out pesan);
        EditorUtility.DisplayDialog("Perabot Asli", pesan + "\n\nTekan Ctrl+S untuk menyimpan scene.", "OK");
    }

    public static int PasangSemua(Transform root, out string pesan)
    {
        var tata = BacaTata();
        if (tata == null) { pesan = "TataLetakHoror.json tidak ditemukan."; return 0; }

        var mToilet = CariModel(FOLDER_TOILET);
        var mUrinal = CariModel(FOLDER_URINAL);
        var mLaptop = CariModel(FOLDER_LAPTOP);

        var lama = root.Find(NAMA_GRUP);
        if (lama) Undo.DestroyObjectImmediate(lama.gameObject);
        var grup = new GameObject(NAMA_GRUP);
        Undo.RegisterCreatedObjectUndo(grup, "Perabot Asli");
        grup.transform.SetParent(root, false);
        Physics.SyncTransforms();

        int nKloset = 0, nUrinal = 0;
        if (tata.perabotWC != null)
            foreach (var p in tata.perabotWC)
            {
                bool urinal = p.jenis == "urinal";
                var model = urinal ? mUrinal : mToilet;
                if (!model) continue;
                BuatPerabot(model, grup.transform, p.nama, root.TransformPoint(p.pos), root.rotation * Quaternion.Euler(0f, p.yaw, 0f), urinal);
                if (urinal) nUrinal++; else nKloset++;
            }

        string infoLaptop = "model belum ada di " + FOLDER_LAPTOP;
        if (mLaptop && tata.laptop != null)
        {
            BuatLaptop(mLaptop, grup.transform, tata.laptop.nama, root.TransformPoint(tata.laptop.pos), root.rotation * Quaternion.Euler(0f, tata.laptop.yaw, 0f));
            infoLaptop = "di meja dosen E101 (bisa diambil, item didapat +1)";
        }

        // intro "tertidur pulas" di titik spawn kelas
        string infoIntro = "titik spawn kelas belum ada (jalankan Pasang Kunci Kelas)";
        var spawn = CariAnak(root, tata.spawnKelas != null ? tata.spawnKelas.nama : "Spawn_Kelas_E101");
        var tipeIntro = CariTipe("IntroTertidur");
        if (spawn && tipeIntro != null)
        {
            if (!spawn.GetComponent(tipeIntro)) Undo.AddComponent(spawn.gameObject, tipeIntro);
            infoIntro = "dipasang di " + spawn.name;
        }

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        pesan = string.Format("Kloset (toilet.fbx): {0}{1}\nUrinal (UrinalFinal.fbx): {2}{3}\nLaptop (LaptopSET.fbx): {4}\nIntro tertidur: {5}",
            nKloset, mToilet ? "" : " - model belum ada di " + FOLDER_TOILET,
            nUrinal, mUrinal ? "" : " - model belum ada di " + FOLDER_URINAL, infoLaptop, infoIntro);
        Debug.Log("[Perabot Asli] " + pesan.Replace("\n", " | "));
        return nKloset + nUrinal;
    }

    // ------------------------------------------------------------------ kloset & urinal
    /// titikDinding = titik di permukaan dinding belakang (setinggi lantai); rot: +Z = arah hadap (ke dalam ruangan)
    static void BuatPerabot(GameObject model, Transform induk, string nama, Vector3 titikDinding, Quaternion rot, bool urinal)
    {
        var g = new GameObject(nama);
        g.transform.SetParent(induk, false);
        g.transform.position = titikDinding;
        g.transform.rotation = rot;

        var vis = (GameObject)PrefabUtility.InstantiatePrefab(model);
        vis.transform.SetParent(g.transform, false);
        SembunyikanTambahan(vis);
        foreach (var c in vis.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

        // arah belakang model: tangki (kloset) / pipa (urinal) ada di belakang badan utamanya
        Vector3 belakang = PusatBagian(g.transform, vis, urinal ? "pipe" : "tank") - PusatBagian(g.transform, vis, "base");
        belakang.y = 0f;
        if (belakang.sqrMagnitude > 1e-8f)
        {
            float yawBelakang = Mathf.Atan2(belakang.x, belakang.z) * Mathf.Rad2Deg;
            vis.transform.localRotation = Quaternion.Euler(0f, 180f - yawBelakang, 0f) * vis.transform.localRotation;  // belakang -> -Z (dinding)
        }

        Bounds b = BatasLokal(g.transform, vis);
        if (urinal)
        {
            float sk = TINGGI_URINAL / Mathf.Max(0.0001f, BatasLokal(g.transform, vis, "base").size.y);
            vis.transform.localScale *= sk;
        }
        else if (b.size.y > 1.6f || b.size.y < 0.3f)
            vis.transform.localScale *= 0.78f / Mathf.Max(0.0001f, b.size.y);           // jaga-jaga kalau satuan file berbeda

        // lantai di depan dinding
        float yLantai = titikDinding.y;
        RaycastHit hit;
        Vector3 cek = titikDinding + g.transform.forward * 0.35f + Vector3.up * 0.6f;
        if (Physics.Raycast(cek, Vector3.down, out hit, 1.5f, ~0, QueryTriggerInteraction.Ignore)) yLantai = hit.point.y;
        g.transform.position = new Vector3(titikDinding.x, yLantai, titikDinding.z);

        b = BatasLokal(g.transform, vis);
        float bawah = urinal ? URINAL_DARI_LANTAI : 0f;
        vis.transform.localPosition -= new Vector3(b.center.x, b.min.y - bawah, b.min.z - 0.006f);  // menempel dinding, di tengah, di lantai
        b = BatasLokal(g.transform, vis);

        var bc = g.AddComponent<BoxCollider>();
        bc.center = b.center; bc.size = b.size;
        GameObjectUtility.SetStaticEditorFlags(g, 0);
    }

    // ------------------------------------------------------------------ laptop
    static void BuatLaptop(GameObject model, Transform induk, string nama, Vector3 pos, Quaternion rot)
    {
        RaycastHit hit;
        if (Physics.Raycast(pos + Vector3.up * 0.4f, Vector3.down, out hit, 1.2f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;

        var g = new GameObject(nama);
        g.transform.SetParent(induk, false);
        g.transform.position = pos;
        g.transform.rotation = rot;

        var vis = (GameObject)PrefabUtility.InstantiatePrefab(model);
        vis.transform.SetParent(g.transform, false);
        SembunyikanTambahan(vis);
        foreach (var c in vis.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

        // LaptopSET berisi 2 laptop: pakai yang TERBUKA (paling tinggi), sembunyikan yang tertutup
        var bagian = vis.GetComponentsInChildren<Renderer>(true).Select(r => r.transform).Distinct().ToList();
        Transform terbuka = null; float tinggi = -1f;
        foreach (var t in bagian)
        {
            float h = t.GetComponent<Renderer>().bounds.size.y;
            if (h > tinggi) { tinggi = h; terbuka = t; }
        }
        if (terbuka != null)
            foreach (var t in bagian) if (t != terbuka && !terbuka.IsChildOf(t) && !t.IsChildOf(terbuka)) t.gameObject.SetActive(false);

        PasangMaterialLaptop(vis);

        // arah: layar (bagian paling atas) di belakang, keyboard menghadap +Z (ke kursi mahasiswa)
        Vector3 pusat, atas;
        TitikLayar(g.transform, vis, out pusat, out atas);
        Vector3 belakang = atas - pusat; belakang.y = 0f;
        if (belakang.sqrMagnitude > 1e-8f)
        {
            float yawBelakang = Mathf.Atan2(belakang.x, belakang.z) * Mathf.Rad2Deg;
            vis.transform.localRotation = Quaternion.Euler(0f, 180f - yawBelakang, 0f) * vis.transform.localRotation;
        }

        Bounds b = BatasLokal(g.transform, vis);
        vis.transform.localScale *= LEBAR_LAPTOP / Mathf.Max(0.0001f, b.size.x);
        b = BatasLokal(g.transform, vis);
        vis.transform.localPosition -= new Vector3(b.center.x, b.min.y - 0.001f, b.center.z);
        b = BatasLokal(g.transform, vis);

        var bc = g.AddComponent<BoxCollider>();
        bc.center = b.center; bc.size = b.size + new Vector3(0.06f, 0.04f, 0.06f);

        // item cerita: diambil dengan E -> "item didapat" +1, dialog pemain, lalu tugas berikutnya
        var tipe = CariTipe("ItemCerita");
        if (tipe != null)
        {
            var so = new SerializedObject(g.AddComponent(tipe));
            so.FindProperty("id").stringValue = "Laptop";
            so.FindProperty("namaItem").stringValue = "Laptop";
            so.FindProperty("tugasBerikutnya").stringValue = "Cari Keycard Khusus Pintu Kaca Gedung E. Buka pintu kelas dengan kode dari catatan.";
            var d = so.FindProperty("dialogDidapat");
            string[] dialog = {
                "Laptopku masih ada... syukurlah, semua tugasku aman.",
                "Sekarang aku harus keluar dari gedung ini.",
                "Pintu kaca depan pasti dikunci. Keycard khususnya biasanya disimpan di salah satu kelas lantai 3..." };
            d.arraySize = dialog.Length;
            for (int i = 0; i < dialog.Length; i++) d.GetArrayElementAtIndex(i).stringValue = dialog[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            var tipeLama = CariTipe("PickupItem");             // cadangan: PickupItem milik game
            if (tipeLama != null)
            {
                var so = new SerializedObject(g.AddComponent(tipeLama));
                var p = so.FindProperty("itemName");
                if (p != null) { p.stringValue = "Laptop"; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
        }
        GameObjectUtility.SetStaticEditorFlags(g, 0);
    }

    static void TitikLayar(Transform ruang, GameObject vis, out Vector3 pusat, out Vector3 atas)
    {
        var semua = new List<Vector3>();
        foreach (var mf in vis.GetComponentsInChildren<MeshFilter>(false))
        {
            if (!mf.sharedMesh) continue;
            var m = ruang.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) semua.Add(m.MultiplyPoint3x4(v));
        }
        pusat = atas = Vector3.zero;
        if (semua.Count == 0) return;
        float yMin = semua.Min(v => v.y), yMax = semua.Max(v => v.y);
        float batas = yMin + (yMax - yMin) * 0.75f;
        var bb = new Bounds(semua[0], Vector3.zero); foreach (var v in semua) bb.Encapsulate(v);
        pusat = bb.center;
        var at = semua.Where(v => v.y >= batas).ToList();
        atas = at.Count > 0 ? at.Aggregate(Vector3.zero, (a, v) => a + v) / at.Count : pusat;
    }

    /// Material laptop dari tekstur asli pembuat (folder Laptop/textures), dipasang menurut nama material asli ("Laptop", "Keys").
    static void PasangMaterialLaptop(GameObject vis)
    {
        string folderTex = FOLDER_LAPTOP + "/textures";
        var matLaptop = BuatMaterialPBR(folderTex, "Laptop");
        var matKeys = BuatMaterialPBR(folderTex, "Keys");
        foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] ? mats[i].name : "";
                if (n.StartsWith("Keys") && matKeys) mats[i] = matKeys;
                else if (matLaptop) mats[i] = matLaptop;
            }
            r.sharedMaterials = mats;
        }
    }

    static Material BuatMaterialPBR(string folderTex, string nama)
    {
        string pBase = folderTex + "/" + nama + "_Base_Color.png";
        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(pBase);
        if (!baseTex) { Debug.LogWarning("[Perabot Asli] Tekstur tidak ditemukan: " + pBase); return null; }
        string pNormal = folderTex + "/" + nama + "_Normal_DirectX.png";
        string pMetal = folderTex + "/" + nama + "_Metallic.png";
        string pAO = folderTex + "/" + nama + "_Mixed_AO.png";
        string pRough = folderTex + "/" + nama + "_Roughness.png";
        AturImpor(pNormal, true); AturImpor(pMetal, false); AturImpor(pAO, false); AturImpor(pRough, false);

        string pathMat = FOLDER_LAPTOP + "/" + nama + "_Material.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(pathMat);
        bool baru = m == null;
        if (baru) m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(pNormal);
        var metal = AssetDatabase.LoadAssetAtPath<Texture2D>(pMetal);
        var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(pAO);
        if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", baseTex); m.SetColor("_BaseColor", Color.white); }
        if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", baseTex); if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white); }
        if (normal && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        if (metal && m.HasProperty("_MetallicGlossMap")) { m.SetTexture("_MetallicGlossMap", metal); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_METALLICGLOSSMAP"); }
        else if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (ao && m.HasProperty("_OcclusionMap")) { m.SetTexture("_OcclusionMap", ao); m.EnableKeyword("_OCCLUSIONMAP"); }
        float halus = NilaiHalus(pRough);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", halus);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", halus);
        if (baru) AssetDatabase.CreateAsset(m, pathMat); else EditorUtility.SetDirty(m);
        return m;
    }

    // pengaturan impor tekstur (file gambarnya tidak diubah): normal map DirectX -> balik kanal hijau untuk Unity
    static void AturImpor(string path, bool normalMap)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        bool ubah = false;
        if (normalMap)
        {
            if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; ubah = true; }
            if (!imp.flipGreenChannel) { imp.flipGreenChannel = true; ubah = true; }
        }
        else if (imp.sRGBTexture) { imp.sRGBTexture = false; ubah = true; }
        if (ubah) imp.SaveAndReimport();
    }

    static float NilaiHalus(string path)
    {
        try
        {
            var t = new Texture2D(2, 2);
            if (!t.LoadImage(System.IO.File.ReadAllBytes(path))) return 0.4f;
            var px = t.GetPixels32();
            double jumlah = 0; int langkah = Mathf.Max(1, px.Length / 50000), n = 0;
            for (int i = 0; i < px.Length; i += langkah) { jumlah += px[i].r; n++; }
            Object.DestroyImmediate(t);
            return Mathf.Clamp01(1f - (float)(jumlah / n / 255.0));
        }
        catch { return 0.4f; }
    }

    // ------------------------------------------------------------------ bantuan
    // bagian tambahan dari file Blender yang bukan perabot: lampu, kamera, empty, lantai latar ("Plane")
    static void SembunyikanTambahan(GameObject vis)
    {
        foreach (var t in vis.GetComponentsInChildren<Transform>(true))
        {
            if (t == vis.transform) continue;
            string n = t.name.ToLowerInvariant();
            if (n.StartsWith("plane") || n.StartsWith("light") || n.StartsWith("camera") || n.StartsWith("empty")
                || t.GetComponent<Light>() || t.GetComponent<Camera>())
                t.gameObject.SetActive(false);
        }
    }

    static Vector3 PusatBagian(Transform ruang, GameObject vis, string kunci)
    {
        var t = vis.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name.ToLowerInvariant().Contains(kunci) && x.GetComponent<Renderer>());
        if (!t) return BatasLokal(ruang, vis).center;
        return BatasLokal(ruang, t.gameObject, null, false).center;
    }

    static Bounds BatasLokal(Transform ruang, GameObject g, string hanyaNama = null, bool anak = true)
    {
        IEnumerable<Renderer> rs = anak ? g.GetComponentsInChildren<Renderer>(false) : new[] { g.GetComponent<Renderer>() };
        if (hanyaNama != null) rs = rs.Where(r => r && r.name.ToLowerInvariant().Contains(hanyaNama));
        Bounds hasil = new Bounds(); bool ada = false;
        foreach (var r in rs)
        {
            if (!r) continue;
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

    static Transform CariAnak(Transform root, string nama)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == nama) return t;
        var go = GameObject.Find(nama);
        return go ? go.transform : null;
    }

    static System.Type CariTipe(string nama)
    {
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = asm.GetType(nama);
            if (t != null && typeof(Component).IsAssignableFrom(t)) return t;
        }
        return null;
    }

    [System.Serializable] class Perabot { public string jenis, nama; public Vector3 pos; public float yaw; }
    [System.Serializable] class Titik { public string nama; public Vector3 pos; public float yaw; }
    [System.Serializable] class Tata { public Perabot[] perabotWC; public Titik laptop, spawnKelas; }

    static Tata BacaTata()
    {
        foreach (var guid in AssetDatabase.FindAssets("TataLetakHoror t:TextAsset"))
        {
            var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (ta) return JsonUtility.FromJson<Tata>(ta.text);
        }
        return null;
    }
}
