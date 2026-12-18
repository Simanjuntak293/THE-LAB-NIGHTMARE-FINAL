// Tools > The Lab Nightmare > Build Gratis (itch.io) / Build Premium (itch.io) / Uji Edisi Premium di Editor
// Membuat dua versi game Windows untuk satu halaman itch.io:
//   Gratis  -> diupload & dicentang "This file is a demo and can be downloaded for free"
//   Premium -> file berbayar (simbol EDISI_PREMIUM aktif, lihat EdisiPremium.cs)
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildItch
{
    const string MENU_UJI = "Tools/The Lab Nightmare/Uji Edisi Premium di Editor";

    [MenuItem("Tools/The Lab Nightmare/Build Gratis (itch.io)", false, 300)]
    static void BuildGratis() { Build(false); }

    [MenuItem("Tools/The Lab Nightmare/Build Premium (itch.io)", false, 301)]
    static void BuildPremium() { Build(true); }

    [MenuItem(MENU_UJI, false, 320)]
    static void UjiPremium()
    {
        bool v = !EditorPrefs.GetBool(EdisiPremium.KUNCI_UJI, false);
        EditorPrefs.SetBool(EdisiPremium.KUNCI_UJI, v);
        EditorUtility.DisplayDialog("Edisi Premium", v ? "Uji Edisi Premium AKTIF di Editor (tekan Play untuk mencoba).\nBuild Gratis tetap tanpa fitur premium."
                                                       : "Uji Edisi Premium dimatikan. Play di Editor = versi gratis.", "OK");
    }

    [MenuItem(MENU_UJI, true)]
    static bool UjiPremiumCek() { Menu.SetChecked(MENU_UJI, EditorPrefs.GetBool(EdisiPremium.KUNCI_UJI, false)); return true; }

    static void Build(bool premium)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) { EditorUtility.DisplayDialog("Build", "Belum ada scene di File > Build Profiles (Scene List). Tambahkan scene menu & game dulu.", "OK"); return; }
        string induk = EditorUtility.SaveFolderPanel("Pilih folder hasil build (sebaiknya di drive D:)", PlayerPrefs.GetString("TLN_FolderBuild", ""), "");
        if (string.IsNullOrEmpty(induk)) return;
        PlayerPrefs.SetString("TLN_FolderBuild", induk);

        string nama = premium ? "TheLabNightmare_Premium" : "TheLabNightmare_Gratis";
        string folder = Path.Combine(induk, nama);
        Directory.CreateDirectory(folder);
        var opsi = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(folder, "TheLabNightmare.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
            extraScriptingDefines = premium ? new[] { "EDISI_PREMIUM" } : new string[0],
        };
        var hasil = BuildPipeline.BuildPlayer(opsi);
        if (hasil.summary.result == BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Build " + (premium ? "Premium" : "Gratis") + " selesai",
                "Hasil: " + folder + "\n\nLangkah berikut: klik kanan folder '" + nama + "' > Compress to ZIP file, lalu upload ke itch.io." +
                (premium ? "\nFile ini = versi BERBAYAR." : "\nCentang 'This file is a demo and can be downloaded for free' untuk file ini."), "OK");
            EditorUtility.RevealInFinder(folder);
        }
        else EditorUtility.DisplayDialog("Build gagal", "Hasil: " + hasil.summary.result + "\nLihat Console untuk detail (cek juga sisa ruang disk).", "OK");
    }
}
