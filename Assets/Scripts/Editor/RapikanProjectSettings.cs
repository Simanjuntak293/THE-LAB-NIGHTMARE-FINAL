using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// Jendela untuk merapikan Project Settings The Lab Nightmare.
/// Setiap perbaikan bisa dicentang/tidak; nilai lama disimpan di Logs/RapikanProjectSettings_*.json
/// sehingga bisa dikembalikan lewat tombol "Kembalikan".
public class RapikanProjectSettings : EditorWindow
{
    const string MENU = "Tools/The Lab Nightmare/Rapikan Assets/Rapikan Project Settings";

    // pilihan
    bool cPerusahaan = true, cId = true, cVersi = true, cLayar = true, cDomain = true, cScene = true, cPindahSimpanan = true;
    string perusahaan = "Brian Frisco Simanjuntak";
    string versi = "1.0.0";
    Vector2 gulir;

    [Serializable] class Cadangan
    {
        public string companyName, appId, bundleVersion;
        public int lebar, tinggi; public bool resizable;
        public bool playModeOptionsEnabled; public int playModeOptions;
        public string[] scenePaths; public bool[] sceneEnabled;
    }

    [MenuItem(MENU, false, 30)]
    static void Buka()
    {
        var w = GetWindow<RapikanProjectSettings>(true, "Rapikan Project Settings");
        w.minSize = new Vector2(560, 560);
        if (PlayerSettings.companyName != "DefaultCompany") w.perusahaan = PlayerSettings.companyName;
        if (PlayerSettings.bundleVersion != "0.1.0") w.versi = PlayerSettings.bundleVersion;
    }

    string IdBaru { get { return "com." + Bersih(perusahaan) + "." + Bersih(PlayerSettings.productName); } }
    static string Bersih(string s) { return Regex.Replace((s ?? "").ToLowerInvariant(), "[^a-z0-9]", ""); }
    static string IdLama { get { return PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone); } }

    List<EditorBuildSettingsScene> SceneHilang()
    {
        return EditorBuildSettings.scenes.Where(s => string.IsNullOrEmpty(s.path) || !File.Exists(s.path)).ToList();
    }

    void OnGUI()
    {
        var judul = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
        var kecil = new GUIStyle(EditorStyles.wordWrappedMiniLabel);
        GUILayout.Label("Rapikan Project Settings — The Lab Nightmare", judul);
        EditorGUILayout.HelpBox("Centang yang ingin dirapikan, lalu tekan TERAPKAN. Nilai lama dicadangkan ke folder Logs dan bisa dikembalikan.", MessageType.Info);
        gulir = EditorGUILayout.BeginScrollView(gulir);

        // 1. Company name
        Bagian(ref cPerusahaan, "Nama pembuat (Company Name)",
            "Sekarang: " + PlayerSettings.companyName + (PlayerSettings.companyName == "DefaultCompany" ? "  ← sisa template" : ""));
        if (cPerusahaan)
        {
            perusahaan = EditorGUILayout.TextField("Nama baru", perusahaan);
            cPindahSimpanan = EditorGUILayout.ToggleLeft("Pindahkan data simpanan (poin TOKO, item, pengaturan) ke nama baru", cPindahSimpanan);
            GUILayout.Label("Nama ini dipakai Windows sebagai folder data simpanan game. Tanpa dipindah, data simpanan lama tidak terbaca lagi.", kecil);
        }

        // 2. App ID
        Bagian(ref cId, "ID aplikasi (Standalone)", "Sekarang: " + IdLama + (IdLama.Contains("template") ? "  ← sisa template" : "") + "\nBaru: " + IdBaru);

        // 3. Versi
        Bagian(ref cVersi, "Versi game", "Sekarang: " + PlayerSettings.bundleVersion);
        if (cVersi) versi = EditorGUILayout.TextField("Versi baru", versi);

        // 4. Layar
        Bagian(ref cLayar, "Ukuran jendela (mode windowed)",
            "Sekarang: " + PlayerSettings.defaultScreenWidth + "x" + PlayerSettings.defaultScreenHeight + (PlayerSettings.resizableWindow ? ", bisa diubah" : ", tidak bisa diubah") +
            "\nBaru: 1280x720 (16:9, sesuai HUD 1920x1080), jendela bisa diubah ukurannya. Mode fullscreen tidak berubah.");

        // 5. Domain reload
        bool domainMati = EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0;
        Bagian(ref cDomain, "Enter Play Mode: Reload Domain",
            domainMati ? "Sekarang: domain TIDAK di-reload (bawaan template). Variabel static (Jimat sekali per run, Botol 2x, efek item TOKO, dll.) bisa terbawa dari Play sebelumnya sehingga di Editor muncul bug yang tidak ada di build.\nBaru: reload domain tiap Play (sama seperti game hasil build; Play sedikit lebih lambat)."
                       : "Sudah benar (domain di-reload tiap Play).");

        // 6. Scene
        var hilang = SceneHilang();
        Bagian(ref cScene, "Daftar scene Build Settings",
            "Sekarang: " + string.Join(", ", EditorBuildSettings.scenes.Select(s => Path.GetFileNameWithoutExtension(s.path) + (s.enabled ? "" : " (mati)")).ToArray()) +
            (hilang.Count > 0 ? "\n" + hilang.Count + " scene sudah tidak ada → dibuang dari daftar." : "\nSudah rapi (menu → game).") +
            "\nUrutan dipastikan: menu (0) lalu game (1).");

        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox("Tidak disentuh: URP & Quality (PC/Mobile), Input (Both: Input Manager + Input System dipakai script), Tags/Layers, Graphics, ikon & splash.", MessageType.None);
        EditorGUILayout.EndScrollView();

        EditorGUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.6f, 1f, 0.6f);
        if (GUILayout.Button("TERAPKAN", GUILayout.Height(32))) Terapkan();
        GUI.backgroundColor = Color.white;
        if (GUILayout.Button("Kembalikan perubahan terakhir", GUILayout.Height(32))) Kembalikan();
        EditorGUILayout.EndHorizontal();
    }

    static void Bagian(ref bool centang, string judul, string isi)
    {
        EditorGUILayout.Space(4);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        centang = EditorGUILayout.ToggleLeft(judul, centang, EditorStyles.boldLabel);
        GUILayout.Label(isi, EditorStyles.wordWrappedMiniLabel);
        EditorGUILayout.EndVertical();
    }

    void Terapkan()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Rapikan Project Settings", "Keluar dari Play Mode dulu.", "OK"); return; }
        if (cPerusahaan && string.IsNullOrEmpty(perusahaan.Trim())) { EditorUtility.DisplayDialog("Rapikan Project Settings", "Nama pembuat tidak boleh kosong.", "OK"); return; }

        var c = new Cadangan
        {
            companyName = PlayerSettings.companyName, appId = IdLama, bundleVersion = PlayerSettings.bundleVersion,
            lebar = PlayerSettings.defaultScreenWidth, tinggi = PlayerSettings.defaultScreenHeight, resizable = PlayerSettings.resizableWindow,
            playModeOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled, playModeOptions = (int)EditorSettings.enterPlayModeOptions,
            scenePaths = EditorBuildSettings.scenes.Select(s => s.path).ToArray(), sceneEnabled = EditorBuildSettings.scenes.Select(s => s.enabled).ToArray(),
        };
        var catatan = new List<string>();

        if (cPerusahaan && perusahaan.Trim() != PlayerSettings.companyName)
        {
            string lama = PlayerSettings.companyName, baru = perusahaan.Trim();
            if (cPindahSimpanan) catatan.AddRange(PindahkanSimpanan(lama, baru, PlayerSettings.productName));
            PlayerSettings.companyName = baru;
            catatan.Add("Company Name: " + lama + " → " + baru);
        }
        if (cId && IdBaru != IdLama) { PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, IdBaru); catatan.Add("ID aplikasi → " + IdBaru); }
        if (cVersi && versi.Trim().Length > 0 && versi.Trim() != PlayerSettings.bundleVersion) { PlayerSettings.bundleVersion = versi.Trim(); catatan.Add("Versi → " + versi.Trim()); }
        if (cLayar)
        {
            PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.resizableWindow = true;
            catatan.Add("Jendela windowed → 1280x720, bisa diubah ukurannya");
        }
        if (cDomain && EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0)
        {
            EditorSettings.enterPlayModeOptions &= ~EnterPlayModeOptions.DisableDomainReload;
            if (EditorSettings.enterPlayModeOptions == EnterPlayModeOptions.None) EditorSettings.enterPlayModeOptionsEnabled = false;
            catatan.Add("Enter Play Mode → reload domain tiap Play");
        }
        if (cScene)
        {
            var ada = EditorBuildSettings.scenes.Where(s => !string.IsNullOrEmpty(s.path) && File.Exists(s.path)).ToList();
            int buang = EditorBuildSettings.scenes.Length - ada.Count;
            var urut = ada.OrderBy(s => s.path.EndsWith("/menu.unity") ? 0 : s.path.EndsWith("/game.unity") ? 1 : 2).ToList();
            foreach (var wajib in new[] { "Assets/Scenes/menu.unity", "Assets/Scenes/game.unity" })
                if (File.Exists(wajib) && !urut.Any(s => s.path == wajib)) urut.Insert(wajib.EndsWith("menu.unity") ? 0 : Math.Min(1, urut.Count), new EditorBuildSettingsScene(wajib, true));
            if (buang > 0 || !urut.Select(s => s.path).SequenceEqual(EditorBuildSettings.scenes.Select(s => s.path)))
            {
                EditorBuildSettings.scenes = urut.ToArray();
                catatan.Add("Build Settings: " + string.Join(" → ", urut.Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray()) + (buang > 0 ? " (" + buang + " scene hilang dibuang)" : ""));
            }
        }

        if (catatan.Count == 0) { EditorUtility.DisplayDialog("Rapikan Project Settings", "Tidak ada yang berubah — pengaturan sudah rapi.", "OK"); return; }

        string proyek = Path.GetDirectoryName(Application.dataPath);
        Directory.CreateDirectory(Path.Combine(proyek, "Logs"));
        File.WriteAllText(Path.Combine(proyek, "Logs", "RapikanProjectSettings_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json"), JsonUtility.ToJson(c, true));
        AssetDatabase.SaveAssets();
        string hasil = string.Join("\n• ", catatan.ToArray());
        Debug.Log("[Rapikan Project Settings]\n• " + hasil);
        EditorUtility.DisplayDialog("Rapikan Project Settings", "Selesai:\n• " + hasil + "\n\nTekan Play untuk memastikan semuanya normal.", "OK");
        Repaint();
    }

    void Kembalikan()
    {
        string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs");
        var log = Directory.Exists(folder) ? Directory.GetFiles(folder, "RapikanProjectSettings_2*.json").OrderBy(x => x).LastOrDefault() : null;
        if (log == null) { EditorUtility.DisplayDialog("Kembalikan", "Belum ada catatan perubahan Project Settings.", "OK"); return; }
        var c = JsonUtility.FromJson<Cadangan>(File.ReadAllText(log));
        if (!EditorUtility.DisplayDialog("Kembalikan", "Kembalikan Project Settings seperti sebelum " + Path.GetFileName(log) + "?\n(Data simpanan yang sudah dipindah tetap ada di kedua tempat.)", "Kembalikan", "Batal")) return;

        PlayerSettings.companyName = c.companyName;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, c.appId);
        PlayerSettings.bundleVersion = c.bundleVersion;
        PlayerSettings.defaultScreenWidth = c.lebar; PlayerSettings.defaultScreenHeight = c.tinggi; PlayerSettings.resizableWindow = c.resizable;
        EditorSettings.enterPlayModeOptionsEnabled = c.playModeOptionsEnabled; EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)c.playModeOptions;
        if (c.scenePaths != null)
            EditorBuildSettings.scenes = c.scenePaths.Select((p, i) => new EditorBuildSettingsScene(p, c.sceneEnabled[i])).ToArray();
        AssetDatabase.SaveAssets();
        File.Move(log, log + ".dikembalikan");
        EditorUtility.DisplayDialog("Kembalikan", "Project Settings dikembalikan.", "OK");
        Repaint();
    }

    // Data simpanan (PlayerPrefs & persistentDataPath) memakai Company Name sebagai nama folder/kunci.
    // Disalin (bukan dipindah) ke nama baru supaya poin TOKO, item, dan pengaturan tidak hilang.
    static List<string> PindahkanSimpanan(string lama, string baru, string produk)
    {
        var hasil = new List<string>();
        PlayerPrefs.Save();
#if UNITY_EDITOR_WIN
        int n = 0;
        n += SalinRegistry(@"Software\Unity\UnityEditor\" + lama + @"\" + produk, @"Software\Unity\UnityEditor\" + baru + @"\" + produk);   // PlayerPrefs saat Play di Editor
        n += SalinRegistry(@"Software\" + lama + @"\" + produk, @"Software\" + baru + @"\" + produk);                                         // PlayerPrefs game hasil build
        if (n > 0) hasil.Add(n + " data PlayerPrefs disalin ke nama baru");
#endif
        try
        {
            string lamaDir = Application.persistentDataPath;                       // ...\LocalLow\<lama>\<produk>
            string akar = Path.GetDirectoryName(Path.GetDirectoryName(lamaDir));
            string baruDir = Path.Combine(Path.Combine(akar, baru), produk);
            if (Directory.Exists(lamaDir) && Directory.EnumerateFileSystemEntries(lamaDir).Any() && !Directory.Exists(baruDir))
            {
                SalinFolder(lamaDir, baruDir);
                hasil.Add("Folder simpanan disalin ke " + baruDir);
            }
        }
        catch (Exception e) { Debug.LogWarning("[Rapikan Project Settings] Gagal menyalin folder simpanan: " + e.Message); }
        return hasil;
    }

#if UNITY_EDITOR_WIN
    static int SalinRegistry(string dari, string ke)
    {
        try
        {
            using (var src = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(dari))
            {
                if (src == null) return 0;
                using (var dst = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(ke))
                {
                    int n = 0;
                    foreach (var nama in src.GetValueNames())
                    {
                        if (dst.GetValue(nama) != null) continue;   // jangan timpa data yang sudah ada
                        dst.SetValue(nama, src.GetValue(nama), src.GetValueKind(nama)); n++;
                    }
                    return n;
                }
            }
        }
        catch (Exception e) { Debug.LogWarning("[Rapikan Project Settings] Gagal menyalin PlayerPrefs: " + e.Message); return 0; }
    }
#endif

    static void SalinFolder(string dari, string ke)
    {
        Directory.CreateDirectory(ke);
        foreach (var f in Directory.GetFiles(dari)) File.Copy(f, Path.Combine(ke, Path.GetFileName(f)), false);
        foreach (var d in Directory.GetDirectories(dari)) SalinFolder(d, Path.Combine(ke, Path.GetFileName(d)));
    }
}
