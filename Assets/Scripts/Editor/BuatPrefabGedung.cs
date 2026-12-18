using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Membuat Prefab TERPISAH untuk tiap gedung dari scene game:
///   Assets/Prefabs/Gedung/Gedung_E.prefab
///   Assets/Prefabs/Gedung/Gedung_F.prefab
///   Assets/Prefabs/Gedung/Lab_Terpadu_2.prefab
///   Assets/Prefabs/Gedung/Lingkungan_Kampus.prefab   (parkiran, kendaraan, pohon, tanah, pos satpam - di luar ketiga gedung)
///
/// Cara memilah isi GedungEF_ITK_Horor (ditelusuri sampai objek terkecil; prefab instance & karakter dihitung utuh):
///  1. nama lingkungan (Tanah, Taman, Parkir, Pohon, Kendaraan, Tanggul, Pos_Satpam) -> Lingkungan_Kampus;
///  2. posisinya di dalam batas Gedung E, Gedung F, atau Lab Terpadu 2 -> masuk gedung itu;
///  3. kalau di luar semua gedung, dilihat dari namanya (E_..., _F_..., E101, F306, Lab_Terpadu ...);
///  4. sisanya -> Lingkungan_Kampus.
/// Struktur di Hierarchy (Perabot_Asli, Lampu_Interior, Kunci_Kelas, GedungEF_ITK, ...) tetap sama di tiap prefab.
///
/// Aman: scene TIDAK diubah. Prefab dibuat dari salinan sementara yang dihapus lagi setelah selesai.
public static class BuatPrefabGedung
{
    const string FOLDER = "Assets/Prefabs/Gedung";
    const string AKAR = "GedungEF_ITK_Horor";
    public const string MENU = "Tools/The Lab Nightmare/Buat Prefab Gedung (E, F, Lab Terpadu 2 terpisah)";

    enum Bagian { E, F, Lab, Luar }
    static readonly (Bagian b, string file, string ket)[] HASIL =
    {
        (Bagian.E,   "Gedung_E.prefab",          "Gedung E"),
        (Bagian.F,   "Gedung_F.prefab",          "Gedung F"),
        (Bagian.Lab, "Lab_Terpadu_2.prefab",     "Lab Terpadu 2"),
        (Bagian.Luar,"Lingkungan_Kampus.prefab", "Lingkungan Kampus (di luar gedung)"),
    };
    static readonly string[] PREFAB_LAMA = { FOLDER + "/GedungEF_ITK_Horor.prefab", FOLDER + "/LabTerpadu2_ITK.prefab" };

    [MenuItem(MENU, false, 4)]
    static void Jalankan()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Pesan("Keluar dari Play Mode dulu."); return; }

        var akar = Cari(AKAR);
        if (akar == null)
        {
            const string GAME = "Assets/Scenes/game.unity";
            if (!File.Exists(GAME) || !EditorUtility.DisplayDialog("Buat Prefab Gedung", "Gedung tidak ada di scene yang terbuka.\nBuka scene game dulu?", "Buka scene game", "Batal")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(GAME);
            akar = Cari(AKAR);
            if (akar == null) { Pesan(AKAR + " tidak ditemukan di scene game."); return; }
        }

        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Application.dataPath)));
            if (drive.AvailableFreeSpace < 400L * 1024 * 1024 &&
                !EditorUtility.DisplayDialog("Buat Prefab Gedung", "Ruang kosong di drive " + drive.Name + " tinggal " + (drive.AvailableFreeSpace / 1048576) +
                    " MB. Prefab gedung bisa berukuran puluhan MB. Tetap lanjut?", "Lanjut", "Batal")) return;
        }
        catch { }

        var lama = PREFAB_LAMA.Where(File.Exists).ToList();
        string teks = "Prefab TERPISAH yang akan dibuat di " + FOLDER + ":\n\n" + string.Join("\n", HASIL.Select(h => "• " + h.file + "  (" + h.ket + ")")) +
                      (lama.Count > 0 ? "\n\nPrefab gabungan lama dipindah ke Recycle Bin:\n" + string.Join("\n", lama.Select(x => "• " + Path.GetFileName(x))) : "") +
                      "\n\nScene tidak diubah.";
        if (!EditorUtility.DisplayDialog("Buat Prefab Gedung", teks, "Buat Prefab", "Batal")) return;

        BuatFolder(FOLDER);
        string sementara = FOLDER + "/_sementara_gabungan.prefab";
        var laporan = new System.Text.StringBuilder();
        var dibuat = new List<UnityEngine.Object>();
        try
        {
            // 1) salinan sementara seluruh GedungEF_ITK_Horor (prefab bersarang tetap tersambung)
            EditorUtility.DisplayProgressBar("Buat Prefab Gedung", "Menyalin isi gedung...", 0.05f);
            GameObject sumber = akar, salinan = null;
            int hilang = akar.GetComponentsInChildren<Transform>(true).Sum(x => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(x.gameObject));
            if (hilang > 0)
            {
                salinan = UnityEngine.Object.Instantiate(akar);
                salinan.name = akar.name;
                foreach (var x in salinan.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(x.gameObject);
                sumber = salinan;
                laporan.AppendLine("(" + hilang + " komponen script hilang/Missing tidak ikut ke prefab)");
            }
            bool ok;
            try { PrefabUtility.SaveAsPrefabAsset(sumber, sementara, out ok); }
            finally { if (salinan != null) UnityEngine.Object.DestroyImmediate(salinan); }
            if (!ok) { Pesan("Gagal membuat salinan sementara. Lihat Console."); return; }

            // 2) tiap gedung: buka salinan, buang yang bukan milik gedung itu, simpan
            for (int i = 0; i < HASIL.Length; i++)
            {
                var h = HASIL[i];
                EditorUtility.DisplayProgressBar("Buat Prefab Gedung", "Memilah " + h.ket + "...", 0.15f + 0.8f * i / HASIL.Length);
                var isi = PrefabUtility.LoadPrefabContents(sementara);
                try
                {
                    int sisa = Pangkas(isi, h.b);
                    if (sisa == 0) { laporan.AppendLine("– " + h.ket + ": tidak ada objek, dilewati."); continue; }
                    isi.name = Path.GetFileNameWithoutExtension(h.file);
                    string path = FOLDER + "/" + h.file;
                    var p = PrefabUtility.SaveAsPrefabAsset(isi, path, out ok);
                    if (!ok || p == null) { laporan.AppendLine("✗ " + h.ket + ": gagal disimpan (lihat Console)."); continue; }
                    dibuat.Add(p);
                    long ukuran = File.Exists(path) ? new FileInfo(path).Length : 0;
                    laporan.AppendLine("✓ " + h.file + "  —  " + sisa + " bagian, " + (ukuran / 1048576f).ToString("0.0") + " MB");
                }
                finally { PrefabUtility.UnloadPrefabContents(isi); }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (File.Exists(sementara)) AssetDatabase.DeleteAsset(sementara);
        }

        if (dibuat.Count > 0)
            foreach (var x in lama) AssetDatabase.MoveAssetToTrash(x);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        laporan.AppendLine("\nRujukan ke objek di luar prefab (mis. Player, Canvas, waypoint gedung lain) kosong di prefab — normal; di scene game tetap berjalan.");
        Debug.Log("[Buat Prefab Gedung]\n" + laporan);
        if (dibuat.Count > 0) { Selection.objects = dibuat.ToArray(); EditorGUIUtility.PingObject(dibuat[0]); }
        Pesan(laporan.ToString());
    }

    // ------------------------------------------------------------------ pemilahan
    class Batas { public Bounds? e, f, lab; }

    /// Menghapus semua bagian yang bukan milik 'target'. Mengembalikan jumlah bagian yang tersisa.
    static int Pangkas(GameObject akar, Bagian target)
    {
        var batas = HitungBatas(akar);
        var satuan = new List<GameObject>();
        var wadah = new List<Transform>();
        Kumpulkan(akar.transform, satuan, wadah, true);

        // tentukan dulu milik siapa (sebelum ada yang dihapus), baru hapus
        var buang = satuan.Where(s => Milik(s, batas) != target).ToList();
        foreach (var s in buang) if (s != null) UnityEngine.Object.DestroyImmediate(s);

        // hapus wadah yang kosong (dari dalam ke luar)
        for (int i = wadah.Count - 1; i >= 0; i--)
        {
            var w = wadah[i];
            if (w != null && w.childCount == 0) UnityEngine.Object.DestroyImmediate(w.gameObject);
        }
        return satuan.Count - buang.Count;
    }

    /// Satuan = objek tanpa anak, prefab instance (utuh), atau karakter ber-Animator (utuh).
    static void Kumpulkan(Transform t, List<GameObject> satuan, List<Transform> wadah, bool akar)
    {
        if (!akar)
        {
            var go = t.gameObject;
            bool instance = PrefabUtility.IsAnyPrefabInstanceRoot(go);
            if (instance && t.childCount >= 40 && go.name.StartsWith("GedungEF_ITK"))
            {
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                instance = false;
            }
            if (t.childCount == 0 || instance || go.GetComponent<Animator>() != null) { satuan.Add(go); return; }
            wadah.Add(t);
        }
        foreach (Transform anak in t.Cast<Transform>().ToList()) Kumpulkan(anak, satuan, wadah, false);
    }

    static readonly Regex RX_LUAR = new Regex(@"^(Tanah|Taman|Parkir|Pohon|Pembatas|Dinding_Pembatas|Kendaraan|Motor_|Mobil_|Tanggul|Bolder|Pos_Satpam)", RegexOptions.IgnoreCase);
    static readonly Regex RX_E = new Regex(@"(^|[_\s])E(_|\d{3}|$)");
    static readonly Regex RX_F = new Regex(@"(^|[_\s])F(_|\d{3}|$)");
    static readonly Regex RX_LAB = new Regex(@"Lab_?Terpadu|MejaLab|Lab_Kimia", RegexOptions.IgnoreCase);

    static Bagian Milik(GameObject go, Batas b)
    {
        for (var x = go.transform; x != null && x.parent != null; x = x.parent)
            if (RX_LUAR.IsMatch(x.name)) return Bagian.Luar;

        Vector3 p = Pusat(go);
        bool dE = b.e.HasValue && b.e.Value.Contains(p), dF = b.f.HasValue && b.f.Value.Contains(p), dL = b.lab.HasValue && b.lab.Value.Contains(p);
        int n = (dE ? 1 : 0) + (dF ? 1 : 0) + (dL ? 1 : 0);
        if (n == 1) return dE ? Bagian.E : dF ? Bagian.F : Bagian.Lab;
        var dariNama = DariNama(go.transform);
        if (dariNama.HasValue) return dariNama.Value;
        if (n > 1)   // tumpang tindih: pilih pusat gedung terdekat
        {
            var c = new List<KeyValuePair<Bagian, float>>();
            if (dE) c.Add(new KeyValuePair<Bagian, float>(Bagian.E, (b.e.Value.center - p).sqrMagnitude));
            if (dF) c.Add(new KeyValuePair<Bagian, float>(Bagian.F, (b.f.Value.center - p).sqrMagnitude));
            if (dL) c.Add(new KeyValuePair<Bagian, float>(Bagian.Lab, (b.lab.Value.center - p).sqrMagnitude));
            return c.OrderBy(x => x.Value).First().Key;
        }
        return Bagian.Luar;
    }

    /// Melihat nama objek dan induk-induknya (yang terdekat dulu).
    static Bagian? DariNama(Transform t)
    {
        for (var x = t; x != null && x.parent != null; x = x.parent)
        {
            string n = x.name;
            if (n.StartsWith("GedungEF_ITK")) break;
            if (RX_LAB.IsMatch(n)) return Bagian.Lab;
            bool e = RX_E.IsMatch(n), f = RX_F.IsMatch(n);
            if (e && !f) return Bagian.E;
            if (f && !e) return Bagian.F;
        }
        return null;
    }

    static Vector3 Pusat(GameObject go)
    {
        var r = go.GetComponentsInChildren<Renderer>(true);
        if (r.Length == 0) return go.transform.position;
        var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds);
        return b.center;
    }

    /// Batas tiap gedung: dinding/lantai/atap E_* dan F_* di dalam GedungEF_ITK, dan model LabTerpadu2_ITK.
    static Batas HitungBatas(GameObject akar)
    {
        var hasil = new Batas();
        foreach (var t in akar.GetComponentsInChildren<Transform>(true))
        {
            if (t.parent == null || t.parent == akar.transform || !t.parent.name.StartsWith("GedungEF_ITK")) continue;
            string n = t.name;
            if (n.Contains("Lingkungan") || n.Contains("Taman") || n.Contains("Parkir")) continue;
            if (n.StartsWith("E_")) hasil.e = Gabung(hasil.e, t.gameObject);
            else if (n.StartsWith("F_")) hasil.f = Gabung(hasil.f, t.gameObject);
        }
        var lab = akar.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name.StartsWith("LabTerpadu2_ITK"));
        if (lab != null) hasil.lab = Gabung(null, lab.gameObject);
        if (hasil.e.HasValue) { var b = hasil.e.Value; b.Expand(1f); hasil.e = b; }
        if (hasil.f.HasValue) { var b = hasil.f.Value; b.Expand(1f); hasil.f = b; }
        if (hasil.lab.HasValue) { var b = hasil.lab.Value; b.Expand(1f); hasil.lab = b; }
        return hasil;
    }

    static Bounds? Gabung(Bounds? awal, GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (awal == null) awal = r.bounds;
            else { var b = awal.Value; b.Encapsulate(r.bounds); awal = b; }
        }
        return awal;
    }

    // ------------------------------------------------------------------ bantuan
    static void Pesan(string t) { EditorUtility.DisplayDialog("Buat Prefab Gedung", t, "OK"); }

    static GameObject Cari(string nama)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded) continue;
            foreach (var a in s.GetRootGameObjects())
                foreach (var tr in a.GetComponentsInChildren<Transform>(true))
                    if (tr.name == nama) return tr.gameObject;
        }
        return null;
    }

    static void BuatFolder(string path)
    {
        string[] bagian = path.Split('/');
        string kini = bagian[0];
        for (int i = 1; i < bagian.Length; i++)
        {
            string berikut = kini + "/" + bagian[i];
            if (!AssetDatabase.IsValidFolder(berikut)) AssetDatabase.CreateFolder(kini, bagian[i]);
            kini = berikut;
        }
    }
}
