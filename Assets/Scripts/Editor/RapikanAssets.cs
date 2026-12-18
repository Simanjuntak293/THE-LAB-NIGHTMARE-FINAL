using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Merapikan folder Assets:
///  1. DUPLIKAT  : file yang isinya persis sama (MD5) -> salinan yang TIDAK dipakai dibuang ke Recycle Bin
///                 (salinan yang dipakai game tetap disimpan, jadi tidak ada yang hilang).
///  2. PINDAH    : file lepas di akar Assets & Assets/Models dimasukkan ke folder kategori;
///                 Material -> Materials/Umum, sound -> Audio, paket Asset Store -> Paket_AssetStore/.
///                 Dipindah dengan AssetDatabase.MoveAsset, jadi semua rujukan di scene/prefab TETAP tersambung.
///  3. ARSIP     : folder di akar Assets yang sama sekali tidak dipakai game dipindah KELUAR dari Assets ke
///                 <project>/_Arsip_Assets_Tidak_Dipakai (tidak dihapus; bisa dikembalikan).
/// Pengaman: path yang ditulis di script (mis. "Assets/Models/LabTerpadu2/...") tidak pernah dipindah,
/// folder Resources/Scenes/Settings/TextMesh Pro tidak disentuh, dan semua pemindahan dicatat di
/// <project>/Logs/RapikanAssets_*.json supaya bisa dibatalkan lewat menu "Kembalikan Rapikan Assets Terakhir".
public static class RapikanAssets
{
    const string MENU = "Tools/The Lab Nightmare/Rapikan Assets/";
    const string ARSIP = "_Arsip_Assets_Tidak_Dipakai";
    const string FONTS = "Assets/Fonts";
    const string TMP_CONTOH = "Assets/TextMesh Pro/Examples & Extras";
    static readonly HashSet<string> EKS_FONT = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { ".ttf", ".otf", ".ttc", ".fon", ".fnt", ".fontsettings" };

    static readonly string[] PAKET = { "Apartment_Door", "BodyGuards", "Free Wood Door Pack", "Keypad", "Locker_HQ", "OccaSoftware", "MarioParadiso" };
    static readonly string[] JANGAN_DIARSIP =
    {
        "Scenes", "Scripts", "Prefabs", "Resources", "Settings", "TextMesh Pro", "Models", "Materials", "Material", "Audio", "sound",
        "Videos", "Media", "UI", "Fonts", "Paket_AssetStore", "Animasi", "geditk", "Editor", "Plugins", "StreamingAssets", "TutorialInfo",
    };
    static readonly HashSet<string> EKS_MODEL = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { ".fbx", ".obj", ".c4d", ".blend", ".max", ".dae", ".3ds", ".gltf", ".glb", ".ma", ".mb", ".skp" };
    // file alat ini sendiri hanya menyebut path sebagai teks panduan, jadi tidak dianggap "path terkunci"
    static readonly string[] SCRIPT_PANDUAN = { "NavigatorProyek.cs", "RapikanHierarchy.cs", "RapikanAssets.cs", "KumpulkanAsetDipakai.cs" };

    [Serializable] class Langkah { public string jenis, dari, ke; }
    [Serializable] class Catatan { public List<Langkah> langkah = new List<Langkah>(); }

    // ------------------------------------------------------------------ menu
    [MenuItem(MENU + "Analisis & Rapikan", false, 5)]
    static void Jalankan()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Pesan("Keluar dari Play Mode dulu."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayProgressBar("Rapikan Assets", "Menganalisis...", 0.1f);
        List<Langkah> rencana; string ringkas;
        try { rencana = BuatRencana(out ringkas); }
        finally { EditorUtility.ClearProgressBar(); }

        string proyek = Path.GetDirectoryName(Application.dataPath);
        string fileRencana = Path.Combine(proyek, "Logs", "RapikanAssets_Rencana.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(fileRencana));
        File.WriteAllText(fileRencana, ringkas + "\n\nRINCIAN:\n" + string.Join("\n", rencana.Select(l => "[" + l.jenis + "] " + l.dari + (l.ke != null ? "  ->  " + l.ke : ""))), Encoding.UTF8);

        if (rencana.Count == 0) { TulisDaftarFont(); Pesan("Assets sudah rapi. Tidak ada duplikat atau file yang perlu dipindah."); return; }
        int pilih;
        do
        {
            pilih = EditorUtility.DisplayDialogComplex("Rapikan Assets", ringkas + "\n\nRincian lengkap: Logs/RapikanAssets_Rencana.txt", "Jalankan", "Batal", "Lihat rincian");
            if (pilih == 2) EditorUtility.OpenWithDefaultApp(fileRencana);
        } while (pilih == 2);
        if (pilih != 0) return;

        Laksanakan(rencana);
    }

    [MenuItem(MENU + "Kembalikan Rapikan Assets Terakhir", false, 6)]
    static void Kembalikan()
    {
        string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs");
        var log = Directory.Exists(folder) ? Directory.GetFiles(folder, "RapikanAssets_2*.json").OrderBy(x => x).LastOrDefault() : null;
        if (log == null) { Pesan("Belum ada catatan Rapikan Assets."); return; }
        var cat = JsonUtility.FromJson<Catatan>(File.ReadAllText(log));
        if (!EditorUtility.DisplayDialog("Kembalikan", "Membatalkan " + cat.langkah.Count(l => l.jenis != "DUPLIKAT") + " pemindahan dari\n" + Path.GetFileName(log) +
            "?\n\nDuplikat yang sudah dibuang ada di Recycle Bin (pulihkan manual bila perlu).", "Kembalikan", "Batal")) return;
        string proyek = Path.GetDirectoryName(Application.dataPath);
        int n = 0;
        try
        {
            foreach (var l in Enumerable.Reverse(cat.langkah))
            {
                if (l.jenis == "PINDAH") { BuatFolder(Path.GetDirectoryName(l.dari).Replace('\\', '/')); if (string.IsNullOrEmpty(AssetDatabase.MoveAsset(l.ke, l.dari))) n++; }
                else if (l.jenis == "ARSIP")
                {
                    string dari = Path.Combine(proyek, l.ke), ke = Path.Combine(proyek, l.dari);
                    if (Directory.Exists(dari) && !Directory.Exists(ke)) { Directory.Move(dari, ke); if (File.Exists(dari + ".meta")) File.Move(dari + ".meta", ke + ".meta"); n++; }
                }
            }
        }
        finally { AssetDatabase.Refresh(); }
        File.Move(log, log + ".dikembalikan");
        Pesan(n + " pemindahan dikembalikan.");
    }

    // ------------------------------------------------------------------ rencana
    static List<Langkah> BuatRencana(out string ringkas)
    {
        var semua = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p) && File.Exists(p)).ToList();
        var terkunci = PathDariScript();
        var dipakai = AsetDipakai();
        var rencana = new List<Langkah>();

        Func<string, bool> Terkunci = p => terkunci.Any(t => t.StartsWith(p, StringComparison.OrdinalIgnoreCase) || p.StartsWith(t, StringComparison.OrdinalIgnoreCase));
        Func<string, bool> Khusus = p => Regex.IsMatch(p, @"/(Resources|Editor|Plugins|StreamingAssets|Gizmos)(/|$)") || p.StartsWith("Assets/Scenes/") || p.StartsWith("Assets/Settings/") || p.StartsWith("Assets/TextMesh Pro/");

        // 1. DUPLIKAT
        var dibuang = new HashSet<string>();
        int grupDup = 0, dupDipakai = 0;
        var kandidat = semua.Where(p => !p.EndsWith(".cs") && !p.EndsWith(".unity") && !p.EndsWith(".asmdef") && !p.EndsWith(".dll"))
                            .GroupBy(p => new FileInfo(p).Length).Where(g => g.Key > 0 && g.Count() > 1);
        foreach (var g in kandidat)
            foreach (var sama in g.GroupBy(Md5).Where(x => x.Count() > 1))
            {
                grupDup++;
                var anggota = sama.ToList();
                var simpan = anggota.Where(dipakai.Contains).ToList();
                if (simpan.Count == 0) simpan.Add(anggota.OrderBy(p => p.Length).First());   // tak ada yang dipakai: simpan satu
                if (simpan.Count > 1) dupDipakai++;
                foreach (var p in anggota.Except(simpan))
                    if (!Terkunci(p) && !Khusus(p)) { rencana.Add(new Langkah { jenis = "DUPLIKAT", dari = p, ke = null }); dibuang.Add(p); }
            }

        var tujuanDipakai = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 2. FONT: semua file font + TMP Font Asset di luar Resources/TextMesh Pro -> Assets/Fonts/<Nama>/
        int nFont = 0;
        foreach (var p in semua)
        {
            if (p.StartsWith(FONTS + "/") || dibuang.Contains(p) || Terkunci(p) || Khusus(p)) continue;
            string ext = Path.GetExtension(p);
            bool fontAsset = ext.Equals(".asset", StringComparison.OrdinalIgnoreCase) && TipeAset(p) == "TMP_FontAsset";
            if (!EKS_FONT.Contains(ext) && !fontAsset) continue;
            string kel = NamaKeluargaFont(Path.GetFileNameWithoutExtension(p));
            string ke = FONTS + "/" + kel + "/" + Path.GetFileName(p);
            if (File.Exists(ke) || !tujuanDipakai.Add(ke)) continue;
            rencana.Add(new Langkah { jenis = "PINDAH", dari = p, ke = ke }); nFont++;
            // file lisensi font ikut dipindah (mis. "Anton OFL.txt")
            string dir = Path.GetDirectoryName(p).Replace('\\', '/');
            foreach (var lis in semua.Where(x => Path.GetDirectoryName(x).Replace('\\', '/') == dir && x.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
                                                && Path.GetFileName(x).StartsWith(kel, StringComparison.OrdinalIgnoreCase)))
            {
                string keLis = FONTS + "/" + kel + "/" + Path.GetFileName(lis);
                if (!Terkunci(lis) && !File.Exists(keLis) && tujuanDipakai.Add(keLis)) rencana.Add(new Langkah { jenis = "PINDAH", dari = lis, ke = keLis });
            }
        }
        // contoh TextMesh Pro (6 font demo + scene demo) -> arsip, hanya jika game tidak memakainya sama sekali
        bool arsipContohTmp = AssetDatabase.IsValidFolder(TMP_CONTOH) && !Terkunci(TMP_CONTOH) && ContohTmpTidakDipakai(semua, dipakai);
        if (arsipContohTmp) rencana.Add(new Langkah { jenis = "ARSIP", dari = TMP_CONTOH, ke = ARSIP + "/TextMesh Pro/Examples & Extras" });

        // 3. PINDAH
        Action<string, string> Pindah = (dari, ke) =>
        {
            if (dibuang.Contains(dari) || Terkunci(dari) || Khusus(dari)) return;
            if (File.Exists(ke) || Directory.Exists(ke) || !tujuanDipakai.Add(ke)) return;
            rencana.Add(new Langkah { jenis = "PINDAH", dari = dari, ke = ke });
        };
        foreach (var p in semua.Where(p => p.Count(c => c == '/') == 1))           // file lepas di akar Assets
        {
            string nama = Path.GetFileName(p), ext = Path.GetExtension(p).ToLowerInvariant();
            if (ext == ".cs") Pindah(p, "Assets/Scripts/" + nama);
            else if (ext == ".controller" || ext == ".anim" || ext == ".overridecontroller") Pindah(p, "Assets/Animasi/" + nama);
            else if (ext == ".physicmaterial" || ext == ".physicsmaterial") Pindah(p, "Assets/Materials/Fisika/" + nama);
            else if (ext == ".mat") Pindah(p, "Assets/Materials/" + nama);
            else if (EKS_MODEL.Contains(ext)) Pindah(p, "Assets/Models/" + Path.GetFileNameWithoutExtension(p) + "/" + nama);
        }
        foreach (var p in semua.Where(p => p.StartsWith("Assets/Models/") && p.Count(c => c == '/') == 2 && EKS_MODEL.Contains(Path.GetExtension(p))))
        {
            string dasar = Regex.Replace(Path.GetFileNameWithoutExtension(p), @"[^\w\- ]+", "_").Trim('_', ' ');
            Pindah(p, "Assets/Models/" + dasar + "/" + Path.GetFileName(p));
        }
        Action<string, string> PindahFolder = (dari, ke) =>
        {
            if (!AssetDatabase.IsValidFolder(dari) || Terkunci(dari) || AssetDatabase.IsValidFolder(ke) || !tujuanDipakai.Add(ke)) return;
            rencana.Add(new Langkah { jenis = "PINDAH", dari = dari, ke = ke });
        };
        PindahFolder("Assets/Material", "Assets/Materials/Umum");
        PindahFolder("Assets/sound", "Assets/Audio");
        foreach (var pk in PAKET) PindahFolder("Assets/" + pk, "Assets/Paket_AssetStore/" + pk);

        // 4. ARSIP (folder akar yang tidak dipakai sama sekali)
        foreach (var dir in AssetDatabase.GetSubFolders("Assets"))
        {
            string nama = dir.Substring("Assets/".Length);
            if (JANGAN_DIARSIP.Contains(nama) || PAKET.Contains(nama) || Terkunci(dir)) continue;
            var isi = semua.Where(p => p.StartsWith(dir + "/")).ToList();
            if (isi.Any(dipakai.Contains) || isi.Any(p => p.EndsWith(".cs"))) continue;   // ada yang dipakai / ada script -> biarkan
            rencana.Add(new Langkah { jenis = "ARSIP", dari = dir, ke = ARSIP + "/" + nama });
        }

        int nDup = rencana.Count(l => l.jenis == "DUPLIKAT"), nPindah = rencana.Count(l => l.jenis == "PINDAH"), nArsip = rencana.Count(l => l.jenis == "ARSIP");
        long mbDup = rencana.Where(l => l.jenis == "DUPLIKAT").Sum(l => new FileInfo(l.dari).Length);
        ringkas = "HASIL ANALISIS ASSETS\n" +
                  "• " + grupDup + " kelompok file kembar ditemukan.\n" +
                  "• " + nDup + " salinan kembar yang TIDAK dipakai -> Recycle Bin (" + (mbDup / 1048576f).ToString("0.0") + " MB).\n" +
                  (dupDipakai > 0 ? "• " + dupDipakai + " kelompok kembar yang sama-sama dipakai scene dibiarkan (aman).\n" : "") +
                  "• " + nPindah + " file/folder dipindah ke folder yang rapi (rujukan tetap tersambung).\n" +
                  "• " + nFont + " font dikumpulkan ke Assets/Fonts" + (arsipContohTmp ? "; contoh TextMesh Pro (font & scene demo, tidak dipakai) -> arsip" : "") + ".\n" +
                  "  (Font bawaan LiberationSans tetap di TextMesh Pro/Resources karena TMP memuatnya dari sana.)\n" +
                  "• " + nArsip + " folder tidak dipakai -> dipindah keluar Assets ke " + ARSIP + ".\n" +
                  "• " + terkunci.Count + " path yang dipakai script dikunci (tidak dipindah).";
        return rencana;
    }

    static void Laksanakan(List<Langkah> rencana)
    {
        string proyek = Path.GetDirectoryName(Application.dataPath);
        var cat = new Catatan();
        var gagal = new List<string>();

        // buat folder tujuan dulu
        foreach (var l in rencana.Where(l => l.jenis == "PINDAH"))
            BuatFolder(Path.GetDirectoryName(l.ke).Replace('\\', '/'));

        AssetDatabase.StartAssetEditing();
        try
        {
            int i = 0;
            foreach (var l in rencana)
            {
                EditorUtility.DisplayProgressBar("Rapikan Assets", l.jenis + ": " + l.dari, (float)i++ / rencana.Count);
                if (l.jenis == "DUPLIKAT")
                {
                    if (AssetDatabase.MoveAssetToTrash(l.dari)) cat.langkah.Add(l); else gagal.Add(l.dari);
                }
                else if (l.jenis == "PINDAH")
                {
                    string err = AssetDatabase.MoveAsset(l.dari, l.ke);
                    if (string.IsNullOrEmpty(err)) cat.langkah.Add(l); else gagal.Add(l.dari + " (" + err + ")");
                }
            }
        }
        finally { AssetDatabase.StopAssetEditing(); EditorUtility.ClearProgressBar(); }

        // arsip: pindah folder (beserta .meta) keluar dari Assets
        foreach (var l in rencana.Where(l => l.jenis == "ARSIP"))
        {
            try
            {
                string dari = Path.Combine(proyek, l.dari), ke = Path.Combine(proyek, l.ke);
                Directory.CreateDirectory(Path.GetDirectoryName(ke));
                if (Directory.Exists(ke)) { gagal.Add(l.dari + " (arsip sudah ada)"); continue; }
                Directory.Move(dari, ke);
                if (File.Exists(dari + ".meta")) File.Move(dari + ".meta", ke + ".meta");
                cat.langkah.Add(l);
            }
            catch (Exception e) { gagal.Add(l.dari + " (" + e.Message + ")"); }
        }
        AssetDatabase.Refresh();
        foreach (var l in cat.langkah.Where(x => x.jenis == "PINDAH"))
            BuangFolderKosong(Path.GetDirectoryName(l.dari).Replace('\\', '/'));
        TulisDaftarFont();

        string log = Path.Combine(proyek, "Logs", "RapikanAssets_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json");
        File.WriteAllText(log, JsonUtility.ToJson(cat, true));
        string hasil = cat.langkah.Count + " langkah berhasil." + (gagal.Count > 0 ? "\n" + gagal.Count + " dilewati (lihat Console)." : "") +
                       "\n\nCatatan untuk membatalkan: Logs/" + Path.GetFileName(log) +
                       "\nCoba Play sebentar. Kalau ada yang aneh: Tools > The Lab Nightmare > Rapikan Assets > Kembalikan.";
        if (gagal.Count > 0) Debug.LogWarning("[Rapikan Assets] Dilewati:\n" + string.Join("\n", gagal));
        Debug.Log("[Rapikan Assets] " + hasil);
        Pesan(hasil);
    }

    // ------------------------------------------------------------------ bantuan
    static HashSet<string> AsetDipakai()
    {
        var akar = new List<string>();
        akar.AddRange(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));
        akar.AddRange(new[] { "Assets/Scenes/menu.unity", "Assets/Scenes/game.unity" }.Where(File.Exists));
        akar.AddRange(AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !p.StartsWith(TMP_CONTOH + "/") && (p.Contains("/Resources/") || p.StartsWith("Assets/Prefabs/"))));
        akar.AddRange(AssetDatabase.FindAssets("t:Script", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.StartsWith(TMP_CONTOH + "/")));
        return new HashSet<string>(AssetDatabase.GetDependencies(akar.Distinct().ToArray(), true));
    }

    static List<string> PathDariScript()
    {
        var hasil = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rx = new Regex("\"(Assets/[^\"\\r\\n]*)\"");
        foreach (var cs in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.EndsWith(".cs")))
        {
            if (SCRIPT_PANDUAN.Contains(Path.GetFileName(cs))) continue;
            string teks; try { teks = File.ReadAllText(cs); } catch { continue; }
            foreach (Match m in rx.Matches(teks))
            {
                string p = m.Groups[1].Value.TrimEnd('/');
                if (p.Length > "Assets".Length) hasil.Add(p);
            }
        }
        return hasil.ToList();
    }

    static string TipeAset(string p)
    {
        var t = AssetDatabase.GetMainAssetTypeAtPath(p);
        return t == null ? "" : t.Name;
    }

    static string NamaKeluargaFont(string nama)
    {
        string n = Regex.Replace(nama, @"\s*SDF.*$", "", RegexOptions.IgnoreCase);
        n = Regex.Replace(n, @"[-_ ]+(Regular|Bold|Italic|Light|Medium|Black|Thin|SemiBold|ExtraBold|BoldItalic)$", "", RegexOptions.IgnoreCase);
        n = Regex.Replace(n, @"[^\w\- ]+", "_").Trim('_', ' ', '-');
        return n.Length == 0 ? "Lainnya" : n;
    }

    // Contoh TMP boleh diarsip kalau tidak ada isinya yang dipakai scene/prefab game, tidak ada scene contoh
    // di Build Settings, dan tidak ada script game yang memakai kelas contohnya.
    static bool ContohTmpTidakDipakai(List<string> semua, HashSet<string> dipakai)
    {
        var isi = semua.Where(p => p.StartsWith(TMP_CONTOH + "/")).ToList();
        if (isi.Count == 0 || isi.Any(p => !p.EndsWith(".cs") && dipakai.Contains(p))) return false;
        if (EditorBuildSettings.scenes.Any(s => s.path.StartsWith(TMP_CONTOH + "/"))) return false;
        var skrip = isi.Where(p => p.EndsWith(".cs")).ToList();
        if (skrip.Any(DipakaiScene)) return false;   // komponen script contoh terpasang di scene/prefab game
        if (skrip.Count == 0) return true;
        var rx = new Regex(@"\b(" + string.Join("|", skrip.Select(p => Regex.Escape(Path.GetFileNameWithoutExtension(p))).ToArray()) + @")\b");
        foreach (var cs in semua.Where(p => p.EndsWith(".cs") && !p.StartsWith("Assets/TextMesh Pro/")))
        {
            if (SCRIPT_PANDUAN.Contains(Path.GetFileName(cs))) continue;
            try { if (rx.IsMatch(File.ReadAllText(cs))) return false; } catch { }
        }
        return true;
    }

    static bool DipakaiScene(string path)
    {
        var sc = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path)
                 .Concat(new[] { "Assets/Scenes/menu.unity", "Assets/Scenes/game.unity" }.Where(File.Exists))
                 .Concat(AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/Prefabs/"))).Distinct().ToArray();
        if (_depScene == null) _depScene = new HashSet<string>(AssetDatabase.GetDependencies(sc, true));
        return _depScene.Contains(path);
    }
    static HashSet<string> _depScene;

    static void BuangFolderKosong(string dir)
    {
        while (!string.IsNullOrEmpty(dir) && dir.StartsWith("Assets/") && AssetDatabase.IsValidFolder(dir)
               && !Directory.EnumerateFileSystemEntries(dir).Any())
        {
            AssetDatabase.DeleteAsset(dir);   // hanya folder yang benar-benar kosong
            dir = Path.GetDirectoryName(dir).Replace('\\', '/');
        }
    }

    static void TulisDaftarFont()
    {
        var font = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/") && (EKS_FONT.Contains(Path.GetExtension(p)) || (p.EndsWith(".asset") && TipeAset(p) == "TMP_FontAsset")))
            .OrderBy(p => p).ToList();
        BuatFolder(FONTS);
        var sb = new StringBuilder();
        sb.AppendLine("FOLDER FONT - THE LAB NIGHTMARE");
        sb.AppendLine("Semua font proyek dikumpulkan di folder ini (satu subfolder per keluarga font, file lisensi ikut).");
        sb.AppendLine("Pengecualian: font bawaan TextMesh Pro (LiberationSans SDF) tetap di 'TextMesh Pro/Resources/Fonts & Materials'");
        sb.AppendLine("karena TextMesh Pro memuatnya otomatis dari folder Resources itu. Jangan dipindah.");
        sb.AppendLine("Dibuat oleh Tools > The Lab Nightmare > Rapikan Assets.");
        sb.AppendLine();
        sb.AppendLine("DAFTAR FONT DI PROYEK (" + font.Count + "):");
        foreach (var f in font) sb.AppendLine("- " + f + (TipeAset(f) == "TMP_FontAsset" ? "   [TMP Font Asset]" : ""));
        File.WriteAllText(FONTS + "/BACA_SAYA_FONT.txt", sb.ToString(), Encoding.UTF8);
        AssetDatabase.ImportAsset(FONTS + "/BACA_SAYA_FONT.txt");
    }

    static string Md5(string path)
    {
        using (var md5 = MD5.Create())
        using (var s = File.OpenRead(path))
            return BitConverter.ToString(md5.ComputeHash(s));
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

    static void Pesan(string t) { EditorUtility.DisplayDialog("Rapikan Assets", t, "OK"); }
}
