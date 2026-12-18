using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// Merapikan folder Packages:
///  1. Folder paket di Packages/ yang TIDAK punya package.json (sisa paket rusak/setengah terhapus,
///     mis. com.genies.avatar-sdk.client) dipindah keluar ke <project>/_Arsip_Assets_Tidak_Dipakai/Packages/.
///  2. Paket di manifest.json yang terbukti tidak dipakai dilepas:
///     - com.unity.collab-proxy  (Unity Version Control)  -> kecuali proyek memakai Plastic (.plastic ada)
///     - com.unity.ide.rider                               -> kecuali Rider dipakai sebagai editor script
///     - com.unity.cinemachine, com.unity.ai.navigation    -> hanya jika tidak ada scene/prefab/script yang memakainya
///  Paket inti (URP, Input System, uGUI, Visual Studio) dan modul bawaan Unity tidak disentuh.
///  manifest.json dicadangkan dulu ke Logs/, dan bisa dikembalikan lewat menu "Kembalikan Rapikan Packages".
public static class RapikanPackages
{
    const string MENU = "Tools/The Lab Nightmare/Rapikan Assets/";
    const string ARSIP_PKG = "_Arsip_Assets_Tidak_Dipakai/Packages";

    class Calon { public string nama, alasan; public string[] jejak; public Func<bool> tetapDipakai; }

    [Serializable] class Catatan { public string cadanganManifest; public List<string> folderDiarsip = new List<string>(); public List<string> paketDilepas = new List<string>(); }

    static string Proyek { get { return Path.GetDirectoryName(Application.dataPath); } }
    static string Manifest { get { return Path.Combine(Proyek, "Packages", "manifest.json"); } }

    [MenuItem(MENU + "Rapikan Packages", false, 20)]
    static void Jalankan()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Pesan("Keluar dari Play Mode dulu."); return; }
        if (!File.Exists(Manifest)) { Pesan("Packages/manifest.json tidak ditemukan."); return; }
        string json = File.ReadAllText(Manifest);

        // --- 1. folder paket rusak (tanpa package.json)
        var rusak = Directory.GetDirectories(Path.Combine(Proyek, "Packages"))
            .Where(d => !File.Exists(Path.Combine(d, "package.json")))
            .Select(Path.GetFileName).ToList();

        // --- 2. paket manifest yang tidak dipakai
        var dep = SemuaDependensiGame();
        var teksScript = TeksScriptGame();
        string editorScript = (EditorPrefs.GetString("kScriptsDefaultApp", "") ?? "").ToLowerInvariant();

        var calon = new[]
        {
            new Calon { nama = "com.unity.collab-proxy", alasan = "Unity Version Control (Plastic) tidak dipakai proyek ini",
                        tetapDipakai = () => Directory.Exists(Path.Combine(Proyek, ".plastic")) },
            new Calon { nama = "com.unity.ide.rider", alasan = "editor script kamu bukan JetBrains Rider",
                        tetapDipakai = () => editorScript.Contains("rider") },
            new Calon { nama = "com.unity.cinemachine", alasan = "tidak ada kamera Cinemachine di scene/prefab/script",
                        jejak = new[] { "Cinemachine" } },
            new Calon { nama = "com.unity.ai.navigation", alasan = "tidak ada NavMeshSurface/NavMeshLink/NavMeshModifier yang dipakai",
                        jejak = new[] { "Unity.AI.Navigation", "NavMeshSurface", "NavMeshLink", "NavMeshModifier" } },
        };

        var lepas = new List<Calon>();
        var dipertahankan = new List<string>();
        foreach (var c in calon)
        {
            if (!Regex.IsMatch(json, "\"" + Regex.Escape(c.nama) + "\"\\s*:")) continue;
            bool pakai = c.tetapDipakai != null && c.tetapDipakai();
            if (!pakai && c.jejak != null)
                pakai = dep.Any(p => p.StartsWith("Packages/" + c.nama + "/", StringComparison.OrdinalIgnoreCase))
                        || c.jejak.Where(j => j.Length > 0).Any(j => teksScript.Contains(j));
            if (pakai) dipertahankan.Add(c.nama); else lepas.Add(c);
        }

        if (rusak.Count == 0 && lepas.Count == 0)
        {
            Pesan("Packages sudah rapi." + (dipertahankan.Count > 0 ? "\nDipertahankan karena dipakai: " + string.Join(", ", dipertahankan.ToArray()) : ""));
            return;
        }

        string ringkas = "RENCANA RAPIKAN PACKAGES\n";
        if (rusak.Count > 0)
            ringkas += "\nFolder paket rusak (tanpa package.json, tidak dimuat Unity) -> dipindah ke " + ARSIP_PKG + ":\n• " + string.Join("\n• ", rusak.ToArray()) + "\n";
        if (lepas.Count > 0)
            ringkas += "\nPaket dilepas dari manifest:\n• " + string.Join("\n• ", lepas.Select(c => c.nama + "  (" + c.alasan + ")").ToArray()) + "\n";
        if (dipertahankan.Count > 0)
            ringkas += "\nDipertahankan karena dipakai:\n• " + string.Join("\n• ", dipertahankan.ToArray()) + "\n";
        ringkas += "\nURP, Input System, uGUI, Visual Studio & modul bawaan Unity tidak disentuh.\nmanifest.json dicadangkan ke Logs/ dan bisa dikembalikan.";

        if (!EditorUtility.DisplayDialog("Rapikan Packages", ringkas, "Jalankan", "Batal")) return;

        var cat = new Catatan();
        string waktu = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        Directory.CreateDirectory(Path.Combine(Proyek, "Logs"));

        // cadangkan + ubah manifest
        if (lepas.Count > 0)
        {
            cat.cadanganManifest = Path.Combine("Logs", "manifest_sebelum_rapikan_" + waktu + ".json");
            File.Copy(Manifest, Path.Combine(Proyek, cat.cadanganManifest), true);
            foreach (var c in lepas)
            {
                json = Regex.Replace(json, "^[ \\t]*\"" + Regex.Escape(c.nama) + "\"\\s*:\\s*\"[^\"]*\"\\s*,?[ \\t]*\\r?\\n", "", RegexOptions.Multiline);
                cat.paketDilepas.Add(c.nama);
            }
            json = Regex.Replace(json, ",(\\s*\\})", "$1");   // jaga JSON tetap valid
            File.WriteAllText(Manifest, json);
        }

        // arsipkan folder rusak
        var gagal = new List<string>();
        foreach (var r in rusak)
        {
            try
            {
                string dari = Path.Combine(Proyek, "Packages", r), ke = Path.Combine(Proyek, ARSIP_PKG, r);
                if (Directory.Exists(ke)) ke += "_" + waktu;
                Directory.CreateDirectory(Path.GetDirectoryName(ke));
                Directory.Move(dari, ke);
                cat.folderDiarsip.Add(r + "|" + ke.Substring(Proyek.Length + 1));
            }
            catch (Exception e) { gagal.Add(r + " (" + e.Message + ")"); }
        }

        File.WriteAllText(Path.Combine(Proyek, "Logs", "RapikanPackages_" + waktu + ".json"), JsonUtility.ToJson(cat, true));
        UnityEditor.PackageManager.Client.Resolve();
        AssetDatabase.Refresh();

        string hasil = "Selesai. " + cat.paketDilepas.Count + " paket dilepas, " + cat.folderDiarsip.Count + " folder rusak diarsipkan." +
                       (gagal.Count > 0 ? "\nGagal: " + string.Join(", ", gagal.ToArray()) + "\n(Tutup Unity, pindahkan folder itu manual.)" : "") +
                       "\n\nTunggu Unity selesai memuat ulang paket, lalu cek Console & tekan Play." +
                       "\nKalau ada error: Tools > The Lab Nightmare > Rapikan Assets > Kembalikan Rapikan Packages.";
        Debug.Log("[Rapikan Packages] " + hasil);
        Pesan(hasil);
    }

    [MenuItem(MENU + "Kembalikan Rapikan Packages", false, 21)]
    static void Kembalikan()
    {
        string folder = Path.Combine(Proyek, "Logs");
        var log = Directory.Exists(folder) ? Directory.GetFiles(folder, "RapikanPackages_2*.json").OrderBy(x => x).LastOrDefault() : null;
        if (log == null) { Pesan("Belum ada catatan Rapikan Packages."); return; }
        var cat = JsonUtility.FromJson<Catatan>(File.ReadAllText(log));
        if (!EditorUtility.DisplayDialog("Kembalikan Packages", "Kembalikan manifest.json & folder paket dari\n" + Path.GetFileName(log) + "?", "Kembalikan", "Batal")) return;

        if (!string.IsNullOrEmpty(cat.cadanganManifest) && File.Exists(Path.Combine(Proyek, cat.cadanganManifest)))
            File.Copy(Path.Combine(Proyek, cat.cadanganManifest), Manifest, true);
        foreach (var f in cat.folderDiarsip)
        {
            var bagian = f.Split('|');
            string dari = Path.Combine(Proyek, bagian[1]), ke = Path.Combine(Proyek, "Packages", bagian[0]);
            if (Directory.Exists(dari) && !Directory.Exists(ke)) Directory.Move(dari, ke);
        }
        File.Move(log, log + ".dikembalikan");
        UnityEditor.PackageManager.Client.Resolve();
        AssetDatabase.Refresh();
        Pesan("Packages dikembalikan seperti semula.");
    }

    // ------------------------------------------------------------------ bantuan
    static HashSet<string> SemuaDependensiGame()
    {
        var akar = EditorBuildSettings.scenes.Select(s => s.path)
            .Concat(AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") &&
                   (p.EndsWith(".unity") || p.EndsWith(".prefab") || p.Contains("/Resources/"))))
            .Where(p => !p.StartsWith("Assets/TextMesh Pro/Examples & Extras/"))
            .Distinct().ToArray();
        return new HashSet<string>(AssetDatabase.GetDependencies(akar, true));
    }

    static string TeksScriptGame()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var p in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.EndsWith(".cs")
                 && !p.EndsWith("/RapikanPackages.cs") && !p.StartsWith("Assets/TextMesh Pro/Examples & Extras/")))
        {
            try { sb.AppendLine(File.ReadAllText(p)); } catch { }
        }
        return sb.ToString();
    }

    static void Pesan(string t) { EditorUtility.DisplayDialog("Rapikan Packages", t, "OK"); }
}
