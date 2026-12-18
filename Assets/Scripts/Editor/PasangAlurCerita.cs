using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using GedungE;

/// Menu: Tools > The Lab Nightmare > Pasang Alur Cerita (Keycard, Pintu Kaca, Motor)
/// - Keycard Khusus Pintu Kaca Gedung E   -> meja dosen E307
/// - Keycard Gedung F                     -> meja pos satpam
/// - Kunci Motor                          -> meja dosen F306
/// - Pintu kaca utama Gedung E & F dikunci (butuh keycard masing-masing)
/// - Motor terdekat dari pintu kaca Gedung E = motor pemain (kunci hilang -> bensin habis -> Lab Terpadu 2)
/// Model dipakai apa adanya (keycard: Assets/Models/Keycard, kunci motor: Assets/Models/KunciMotor).
/// Dipanggil juga otomatis oleh tombol PASANG Mode Horor.
public static class PasangAlurCerita
{
    const string NAMA_ROOT = "GedungEF_ITK_Horor";
    const string NAMA_GRUP = "Alur_Cerita";
    public const string FOLDER_KEYCARD = "Assets/Models/Keycard";
    public const string FOLDER_KUNCI_MOTOR = "Assets/Models/KunciMotor";

    class Teks { public string[] dialog; public string tugas; public string tugasBensinHabis; }
    static readonly Dictionary<string, Teks> TEKS = new Dictionary<string, Teks>
    {
        { "KartuKacaE", new Teks {
            dialog = new[] { "Ini dia, keycard pintu kaca!", "Tinggal keluar lewat pintu kaca depan, lalu pulang naik motor." },
            tugas = "Keluar lewat pintu kaca Gedung E, lalu naik motormu di parkiran." } },
        { "KartuGedungF", new Teks {
            dialog = new[] { "Keycard Gedung F... semoga satpamnya tidak melihatku.", "Sekarang cari kunci motorku di kelas-kelas Gedung F." },
            tugas = "Masuk Gedung F dan cari kunci motor. Buka kelas dengan kode dari catatan." } },
        { "KunciMotor", new Teks {
            dialog = new[] { "Kunci motorku! Ternyata jatuh di sini.", "Ayo cepat kembali ke motor..." },
            tugas = "Kembali ke motormu di parkiran." } },
        { "KartuLab", new Teks {
            dialog = new[] { "Keycard Lab Terpadu 2? Kenapa ada di meja dosen sini...", "Simpan dulu. Siapa tahu nanti aku harus masuk ke lab itu." },
            tugas = "",                                              // diambil lebih awal: tugas sekarang tidak diganti
            tugasBensinHabis = "Kembali ke Lab Terpadu 2 dan buka pintu kaca lobinya dengan keycard." } },
    };

    [MenuItem("Tools/The Lab Nightmare/Pasang Alur Cerita (Keycard, Pintu Kaca, Motor)")]
    static void Menu()
    {
        var root = GameObject.Find(NAMA_ROOT);
        if (!root)
        {
            EditorUtility.DisplayDialog("Alur Cerita", "Gedung E & F (Mode Horor) belum ada di scene.\nKlik PASANG di jendela Mode Horor dulu.", "OK");
            return;
        }
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Pasang Alur Cerita");
        string pesan;
        PasangSemua(root.transform, out pesan);
        EditorUtility.DisplayDialog("Alur Cerita", pesan + "\n\nTekan Ctrl+S untuk menyimpan scene.", "OK");
    }

    public static int PasangSemua(Transform root, out string pesan)
    {
        var tata = BacaTata();
        if (tata == null || tata.itemCerita == null) { pesan = "TataLetakHoror.json belum berisi itemCerita."; return 0; }

        var mKeycard = CariModel(FOLDER_KEYCARD);
        var mKunci = CariModel(FOLDER_KUNCI_MOTOR);
        var matKeycard = AssetDatabase.LoadAssetAtPath<Material>(FOLDER_KEYCARD + "/Keycard_Material.mat");

        var lama = root.Find(NAMA_GRUP);
        if (lama) Undo.DestroyObjectImmediate(lama.gameObject);
        var grup = new GameObject(NAMA_GRUP);
        Undo.RegisterCreatedObjectUndo(grup, "Alur Cerita");
        grup.transform.SetParent(root, false);
        Physics.SyncTransforms();

        // ---- motor pemain dicari dulu supaya warnanya bisa disebut di teks tugas
        var pintuE = CariObjek.Semua<PintuInteraktif>(true).FirstOrDefault(p => p && p.name.StartsWith("PintuGeser_E_Utama_A"));
        Vector3 acuan = pintuE ? pintuE.transform.position : root.position;
        var motor = CariMotorPemain(root, acuan);
        string warnaMotor = WarnaMotor(motor);
        _sebutMotor = string.IsNullOrEmpty(warnaMotor) ? "motormu" : "motormu (motor " + warnaMotor + ", paling depan)";

        // ---- item cerita
        int nItem = 0; var info = new List<string>();
        foreach (var it in tata.itemCerita)
        {
            GameObject model = it.model == "kuncimotor" ? (mKunci ? mKunci : mKeycard) : mKeycard;
            if (it.model == "kuncimotor" && !mKunci) info.Add("Kunci motor memakai model keycard sementara (taruh model kunci motor di " + FOLDER_KUNCI_MOTOR + ")");
            BuatItem(model, model == mKeycard ? matKeycard : null, grup.transform, it, root, model == mKunci && mKunci != null);
            nItem++;
        }

        // ---- pintu kaca utama Gedung E & F dikunci
        int nPintu = 0;
        foreach (var p in CariObjek.Semua<PintuInteraktif>(true))
        {
            if (!p || !p.gameObject.scene.IsValid()) continue;
            bool e = p.name.StartsWith("PintuGeser_E_Utama"), f = p.name.StartsWith("PintuGeser_F_Utama");
            if (!e && !f) continue;
            Undo.RecordObject(p, "Kunci pintu kaca"); p.terkunci = true; EditorUtility.SetDirty(p);
            nPintu++;
            if (!p.name.StartsWith(e ? "PintuGeser_E_Utama_A" : "PintuGeser_F_Utama_A")) continue;   // komponen cukup di daun A (B ikut sebagai pasangan)
            var k = p.GetComponent<PintuKacaKartu>();
            if (!k) k = Undo.AddComponent<PintuKacaKartu>(p.gameObject);
            k.pintu = p;
            k.idKartu = e ? "KartuKacaE" : "KartuGedungF";
            k.namaKartu = e ? "Keycard Khusus Pintu Kaca Gedung E" : "Keycard Gedung F";
            k.tugasSetelahBuka = e ? "Naik " + _sebutMotor + " di parkiran depan Gedung E." : "Cari kunci motor di kelas-kelas Gedung F.";
            EditorUtility.SetDirty(k);
        }

        // ---- motor pemain: motor terdekat dari pintu kaca Gedung E
        string infoMotor = "motor tidak ditemukan";
        if (motor)
        {
            var lamaMc = motor.transform.Find("Interaksi_Motor_Pemain");
            if (lamaMc) Undo.DestroyObjectImmediate(lamaMc.gameObject);
            var mcAkar = motor.GetComponent<MotorCerita>();
            if (mcAkar) Undo.DestroyObjectImmediate(mcAkar);
            MotorCerita.PasangPada(motor);                         // script di akar motor + kotak pemicu "Tekan E"
            var gBaru = motor.Find("Interaksi_Motor_Pemain");
            if (gBaru) Undo.RegisterCreatedObjectUndo(gBaru.gameObject, "Motor pemain");
            EditorUtility.SetDirty(motor.gameObject);
            infoMotor = motor.name + (string.IsNullOrEmpty(warnaMotor) ? "" : " warna " + warnaMotor) + " (paling dekat pintu kaca Gedung E)";
        }

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        pesan = string.Format("{0} item cerita (keycard pintu kaca E di E307, keycard Gedung F di pos satpam, kunci motor di F306, keycard Lab Terpadu 2 di F204)\n" +
                              "{1} daun pintu kaca utama dikunci (E & F)\nMotor pemain: {2}{3}",
            nItem, nPintu, infoMotor, info.Count > 0 ? "\n" + string.Join("\n", info.Distinct()) : "");
        Debug.Log("[Alur Cerita] " + pesan.Replace("\n", " | "));
        return nItem;
    }

    static string _sebutMotor = "motormu";

    /// Motor parkir terdekat dari pintu kaca Gedung E. Mode Horor mencabut komponen MotorKendaraan dari motor parkir,
    /// jadi kalau komponen itu tidak ada, motor dicari dari namanya (Motor_10, Motor_11, ... yang punya anak "Visual").
    static Transform CariMotorPemain(Transform root, Vector3 acuan)
    {
        var calon = CariObjek.Semua<MotorKendaraan>(true).Where(m => m && m.gameObject.scene.IsValid()).Select(m => m.transform).ToList();
        if (calon.Count == 0)
            calon = root.GetComponentsInChildren<Transform>(true)
                .Where(t => Regex.IsMatch(t.name, @"^Motor_\d+$") && t.Find("Visual") != null).ToList();
        return calon.OrderBy(t => (t.position - acuan).sqrMagnitude).FirstOrDefault();
    }

    /// Warna cat motor dari nama materialnya (Cat_Motor_Hitam -> "hitam").
    static string WarnaMotor(Transform motor)
    {
        if (!motor) return "";
        foreach (var r in motor.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m && m.name.StartsWith("Cat_Motor_"))
                {
                    string w = m.name.Substring("Cat_Motor_".Length).Replace(" (Instance)", "");
                    return w == "AbuGelap" ? "abu-abu gelap" : w.ToLowerInvariant();
                }
        return "";
    }

    static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

    static void BuatItem(GameObject model, Material mat, Transform induk, Item it, Transform root, bool kunciMotorAsli = false)
    {
        Vector3 pos = root.TransformPoint(it.pos);
        RaycastHit hit;
        if (Physics.Raycast(pos + Vector3.up * 0.4f, Vector3.down, out hit, 1.2f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;
        var g = new GameObject(it.nama);
        g.transform.SetParent(induk, false);
        g.transform.position = pos;

        Bounds b = new Bounds(Vector3.zero, new Vector3(0.1f, 0.01f, 0.06f));
        if (model)
        {
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(model);
            vis.transform.SetParent(g.transform, false);
            foreach (var c in vis.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            if (mat) foreach (var r in vis.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
            if (kunciMotorAsli)
            {
                // tekstur asli "Honda motorcycle keys": textures/Key_02_<nama material>_BaseColor.png, dst.
                MaterialAsli.TerapkanPerNama(vis, FOLDER_KUNCI_MOTOR + "/textures/Key_02_{0}", FOLDER_KUNCI_MOTOR + "/Materials");
                b = Batas(g.transform, vis);
                float terbesar = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                vis.transform.localScale *= 0.12f / Mathf.Max(0.0001f, terbesar);     // seukuran kunci + gantungan sungguhan
            }
            b = Batas(g.transform, vis);
            // benda tipis dibaringkan (sumbu tertipis jadi vertikal)
            if (b.size.x <= b.size.y && b.size.x <= b.size.z) vis.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            else if (b.size.z <= b.size.x && b.size.z <= b.size.y) vis.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            b = Batas(g.transform, vis);
            vis.transform.localPosition -= new Vector3(b.center.x, b.min.y - 0.001f, b.center.z);
            b = Batas(g.transform, vis);
        }
        g.transform.rotation = root.rotation * Quaternion.Euler(0f, it.yaw, 0f);

        var bc = g.AddComponent<BoxCollider>();
        bc.center = new Vector3(b.center.x, 0.03f, b.center.z);
        bc.size = new Vector3(b.size.x + 0.1f, 0.06f, b.size.z + 0.1f);

        var ic = g.AddComponent<ItemCerita>();
        ic.id = it.id; ic.namaItem = it.namaItem;
        Teks t;
        if (TEKS.TryGetValue(it.id, out t)) { ic.dialogDidapat = t.dialog; ic.tugasBerikutnya = t.tugas.Replace("motormu", _sebutMotor); ic.tugasJikaBensinHabis = t.tugasBensinHabis ?? ""; }
        GameObjectUtility.SetStaticEditorFlags(g, 0);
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

    [System.Serializable] class Item { public string id, nama, model, namaItem; public Vector3 pos; public float yaw; }
    [System.Serializable] class Tata { public Item[] itemCerita; }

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
