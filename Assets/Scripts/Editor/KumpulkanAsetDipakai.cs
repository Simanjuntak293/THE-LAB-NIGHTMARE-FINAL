using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// Menyalin semua aset yang BENAR-BENAR dipakai game (model, video, audio, tekstur, material, animasi,
/// efek/shader, font, prefab, script, data scene) ke satu folder "YANG DIGUNAKAN" di File Explorer,
/// dikelompokkan per jenis, lengkap dengan daftar CSV dan ringkasan.
///
/// Cara menentukan "dipakai":
///  1. semua dependensi scene game (Build Settings, atau menu.unity + game.unity) = semua yang ada di Hierarchy
///     beserta model/material/tekstur/klip yang dirujuknya;
///  2. aset di folder Resources yang namanya dipanggil dari script (Resources.Load("...")), mis. suara APAR & EKG.
///
/// Aman: hanya MENYALIN. Tidak ada file di project yang dipindah, diubah, atau dihapus.
public static class KumpulkanAsetDipakai
{
    const string NAMA_FOLDER = "YANG DIGUNAKAN";

    [MenuItem("Tools/The Lab Nightmare/Kumpulkan Aset yang Digunakan (folder YANG DIGUNAKAN)", false, 3)]
    static void Jalankan()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog(NAMA_FOLDER, "Keluar dari Play Mode dulu.", "OK"); return; }
        UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        // ---------- 1. scene yang dipakai
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToList();
        if (scenes.Count == 0)
            scenes = new[] { "Assets/Scenes/menu.unity", "Assets/Scenes/game.unity" }.Where(File.Exists).ToList();
        if (scenes.Count == 0) { EditorUtility.DisplayDialog(NAMA_FOLDER, "Scene game tidak ditemukan.", "OK"); return; }

        var dipakaiDi = new Dictionary<string, SortedSet<string>>();
        Action<string, string> Catat = (path, oleh) =>
        {
            SortedSet<string> set;
            if (!dipakaiDi.TryGetValue(path, out set)) { set = new SortedSet<string>(); dipakaiDi[path] = set; }
            set.Add(oleh);
        };

        EditorUtility.DisplayProgressBar(NAMA_FOLDER, "Membaca dependensi scene...", 0.1f);
        foreach (var sc in scenes)
            foreach (var d in AssetDatabase.GetDependencies(sc, true))
                Catat(d, Path.GetFileNameWithoutExtension(sc));

        // ---------- 2. Resources yang dipanggil dari script
        EditorUtility.DisplayProgressBar(NAMA_FOLDER, "Mencari Resources.Load di script...", 0.3f);
        var teks = new HashSet<string>();
        var rx = new Regex("\"([^\"\\\\\\r\\n]{2,200})\"");
        foreach (var cs in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.EndsWith(".cs")))
        {
            try { foreach (Match m in rx.Matches(File.ReadAllText(cs))) teks.Add(m.Groups[1].Value); } catch { }
        }
        foreach (var p in AssetDatabase.GetAllAssetPaths())
        {
            if (!p.StartsWith("Assets/") || AssetDatabase.IsValidFolder(p)) continue;
            int i = p.IndexOf("/Resources/", StringComparison.Ordinal);
            if (i < 0) continue;
            string kunci = p.Substring(i + 11);
            kunci = kunci.Substring(0, kunci.Length - Path.GetExtension(kunci).Length);
            bool dipanggil = teks.Contains(kunci) || teks.Any(t => kunci.StartsWith(t + "/", StringComparison.Ordinal));
            if (!dipanggil) continue;
            foreach (var d in AssetDatabase.GetDependencies(p, true)) Catat(d, "Resources.Load (script)");
        }
        EditorUtility.ClearProgressBar();

        // ---------- 3. kelompokkan
        var daftar = dipakaiDi.Keys.Where(p => p.StartsWith("Assets/") && File.Exists(p)).OrderBy(p => p).ToList();
        var paket = dipakaiDi.Keys.Where(p => p.StartsWith("Packages/")).OrderBy(p => p).ToList();
        var folderScene = scenes.Select(s => s.Substring(0, s.Length - 6) + "/").ToList();   // Assets/Scenes/game/
        var kat = daftar.ToDictionary(p => p, p => Kategori(p, folderScene));
        long total = daftar.Sum(p => new FileInfo(p).Length);

        // ---------- 4. folder tujuan
        string awal = Directory.Exists(@"D:\Data Download") ? @"D:\Data Download" : Path.GetDirectoryName(Application.dataPath);
        string pilih = EditorUtility.SaveFolderPanel("Pilih tempat folder \"" + NAMA_FOLDER + "\" (disarankan drive D:)", awal, "");
        if (string.IsNullOrEmpty(pilih)) return;
        string tujuan = Path.GetFileName(pilih.TrimEnd('/', '\\')) == NAMA_FOLDER ? pilih : Path.Combine(pilih, NAMA_FOLDER);
        string proyek = Path.GetFullPath(Path.GetDirectoryName(Application.dataPath));
        if (Path.GetFullPath(tujuan).StartsWith(Path.Combine(proyek, "Assets"), StringComparison.OrdinalIgnoreCase))
        {
            EditorUtility.DisplayDialog(NAMA_FOLDER, "Jangan taruh di dalam folder Assets (Unity akan mengimpor ulang semua salinan). Pilih folder lain.", "OK");
            return;
        }
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(tujuan)));
            if (drive.AvailableFreeSpace < total + 50L * 1024 * 1024)
            {
                EditorUtility.DisplayDialog(NAMA_FOLDER, "Ruang kosong di drive " + drive.Name + " tidak cukup.\nDibutuhkan " + MB(total) + ", tersedia " + MB(drive.AvailableFreeSpace) + ".", "OK");
                return;
            }
        }
        catch { }
        if (!EditorUtility.DisplayDialog(NAMA_FOLDER,
                daftar.Count + " file aset yang dipakai game (" + MB(total) + ") akan DISALIN ke:\n" + tujuan +
                "\n\nFile di project tidak diubah. Lanjutkan?", "Salin", "Batal")) return;

        // ---------- 5. salin
        int n = 0, gagal = 0;
        try
        {
            foreach (var p in daftar)
            {
                if (EditorUtility.DisplayCancelableProgressBar(NAMA_FOLDER, "Menyalin " + Path.GetFileName(p), (float)n / daftar.Count)) break;
                string rel = p.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar);
                string ke = Path.Combine(tujuan, kat[p], rel);
                try { Directory.CreateDirectory(Path.GetDirectoryName(ke)); File.Copy(p, ke, true); }
                catch (Exception e) { gagal++; Debug.LogWarning("[YANG DIGUNAKAN] gagal menyalin " + p + ": " + e.Message); }
                n++;
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        // ---------- 6. laporan
        var csv = new StringBuilder("Kategori;Nama File;Lokasi di Project;Ukuran (KB);Dipakai di\n");
        foreach (var p in daftar)
            csv.Append(kat[p]).Append(';').Append(Path.GetFileName(p)).Append(';').Append(p).Append(';')
               .Append((new FileInfo(p).Length / 1024.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(';')
               .Append(string.Join(", ", dipakaiDi[p])).Append('\n');
        foreach (var p in paket) csv.Append("Paket Unity (tidak disalin);").Append(Path.GetFileName(p)).Append(';').Append(p).Append(";;").Append(string.Join(", ", dipakaiDi[p])).Append('\n');
        File.WriteAllText(Path.Combine(tujuan, "DAFTAR_ASET.csv"), csv.ToString(), new UTF8Encoding(true));

        var ring = new StringBuilder();
        ring.AppendLine("ASET YANG DIGUNAKAN - THE LAB NIGHTMARE");
        ring.AppendLine("Brian Frisco Simanjuntak (11241019) - Informatika ITK");
        ring.AppendLine("Dibuat: " + DateTime.Now.ToString("dd-MM-yyyy HH:mm") + "  |  Scene: " + string.Join(", ", scenes));
        ring.AppendLine();
        ring.AppendLine("Isi folder ini = salinan semua file yang dipakai game (dirujuk objek di Hierarchy scene,");
        ring.AppendLine("atau dimuat script lewat Resources.Load). Struktur di dalam tiap kategori = lokasi asli di folder Assets.");
        ring.AppendLine("Daftar lengkap per file (dan scene yang memakainya): DAFTAR_ASET.csv (buka dengan Excel).");
        ring.AppendLine("Sumber/kredit tiap aset: menu KREDIT di game (Assets/UI/Menu/Kredit.txt).");
        ring.AppendLine();
        foreach (var g in daftar.GroupBy(p => kat[p]).OrderBy(g => g.Key))
            ring.AppendLine(string.Format("{0,-34} {1,5} file  {2,10}", g.Key, g.Count(), MB(g.Sum(p => new FileInfo(p).Length))));
        ring.AppendLine(string.Format("{0,-34} {1,5} file  {2,10}", "TOTAL", daftar.Count, MB(total)));
        ring.AppendLine();
        ring.AppendLine("Paket Unity yang dipakai (tidak disalin, bawaan Unity Package Manager): " + paket.Count + " file");
        ring.AppendLine("Catatan: file .meta tidak ikut disalin. Folder ini untuk dilihat/diperiksa, bukan untuk diimpor ulang ke Unity.");
        File.WriteAllText(Path.Combine(tujuan, "BACA_SAYA.txt"), ring.ToString(), new UTF8Encoding(true));

        Debug.Log("[YANG DIGUNAKAN] " + n + " file disalin ke " + tujuan + (gagal > 0 ? " (" + gagal + " gagal, lihat Console)" : "") + "\n" + ring);
        EditorUtility.RevealInFinder(Path.Combine(tujuan, "BACA_SAYA.txt"));
    }

    static string MB(long b) => (b / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB";

    static readonly Dictionary<string, string> EKS = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        {".unity","01_Scene"},
        {".fbx","02_Model_3D"},{".obj","02_Model_3D"},{".blend","02_Model_3D"},{".dae","02_Model_3D"},{".3ds","02_Model_3D"},{".max","02_Model_3D"},
        {".ma","02_Model_3D"},{".mb","02_Model_3D"},{".gltf","02_Model_3D"},{".glb","02_Model_3D"},{".stl","02_Model_3D"},{".ply","02_Model_3D"},{".skp","02_Model_3D"},{".mtl","02_Model_3D"},
        {".prefab","03_Prefab"},
        {".mat","04_Material"},{".physicMaterial","04_Material"},{".physicsMaterial","04_Material"},
        {".png","05_Tekstur_Gambar"},{".jpg","05_Tekstur_Gambar"},{".jpeg","05_Tekstur_Gambar"},{".tga","05_Tekstur_Gambar"},{".psd","05_Tekstur_Gambar"},
        {".tif","05_Tekstur_Gambar"},{".tiff","05_Tekstur_Gambar"},{".bmp","05_Tekstur_Gambar"},{".exr","05_Tekstur_Gambar"},{".hdr","05_Tekstur_Gambar"},
        {".gif","05_Tekstur_Gambar"},{".svg","05_Tekstur_Gambar"},{".dds","05_Tekstur_Gambar"},{".cubemap","05_Tekstur_Gambar"},{".spriteatlas","05_Tekstur_Gambar"},
        {".mp4","06_Video"},{".mov","06_Video"},{".webm","06_Video"},{".avi","06_Video"},{".m4v","06_Video"},{".ogv","06_Video"},{".mpg","06_Video"},{".mpeg","06_Video"},{".wmv","06_Video"},
        {".mp3","07_Audio"},{".wav","07_Audio"},{".ogg","07_Audio"},{".aif","07_Audio"},{".aiff","07_Audio"},{".flac","07_Audio"},{".m4a","07_Audio"},{".mod","07_Audio"},{".it","07_Audio"},{".xm","07_Audio"},{".mixer","07_Audio"},
        {".anim","08_Animasi"},{".controller","08_Animasi"},{".overrideController","08_Animasi"},{".mask","08_Animasi"},{".playable","08_Animasi"},
        {".shader","09_Efek_Shader_PostProcess"},{".shadergraph","09_Efek_Shader_PostProcess"},{".shadersubgraph","09_Efek_Shader_PostProcess"},{".vfx","09_Efek_Shader_PostProcess"},
        {".hlsl","09_Efek_Shader_PostProcess"},{".cginc","09_Efek_Shader_PostProcess"},{".compute","09_Efek_Shader_PostProcess"},{".renderTexture","09_Efek_Shader_PostProcess"},
        {".ttf","10_Font_UI"},{".otf","10_Font_UI"},{".fontsettings","10_Font_UI"},{".uxml","10_Font_UI"},{".uss","10_Font_UI"},
        {".cs","11_Script"},{".asmdef","11_Script"},{".dll","11_Script"},
        {".txt","12_Teks_Data"},{".json","12_Teks_Data"},{".csv","12_Teks_Data"},{".xml","12_Teks_Data"},{".bytes","12_Teks_Data"},
    };

    static string Kategori(string p, List<string> folderScene)
    {
        if (folderScene.Any(f => p.StartsWith(f, StringComparison.Ordinal)) || p.EndsWith(".lighting")) return "13_Data_Scene_NavMesh_Cahaya";
        string ext = Path.GetExtension(p);
        if (ext.Equals(".asset", StringComparison.OrdinalIgnoreCase))
        {
            var t = AssetDatabase.GetMainAssetTypeAtPath(p);
            string n = t != null ? t.Name : "";
            if (n.Contains("Volume") || n.Contains("PostProcess") || n.Contains("Particle") || n.Contains("VisualEffect") || n.Contains("Renderer") || n.Contains("Pipeline")) return "09_Efek_Shader_PostProcess";
            if (n.StartsWith("TMP_") || n.Contains("Font")) return "10_Font_UI";
            if (n.Contains("Animation") || n.Contains("Avatar")) return "08_Animasi";
            if (n.Contains("NavMesh") || n.Contains("Lighting")) return "13_Data_Scene_NavMesh_Cahaya";
            if (n == "Mesh") return "02_Model_3D";
            return "14_Lain_Lain";
        }
        return EKS.TryGetValue(ext, out var k) ? k : "14_Lain_Lain";
    }
}
