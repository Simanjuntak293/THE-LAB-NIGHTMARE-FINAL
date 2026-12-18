using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Jendela "Navigator Proyek": tombol untuk langsung memilih objek penting di scene
/// dan membuka script setiap fitur. Menu: Tools > The Lab Nightmare > Navigator Proyek.
public class NavigatorProyek : EditorWindow
{
    Vector2 _gulir;
    string _info = "";

    [MenuItem("Tools/The Lab Nightmare/Navigator Proyek (Cari Objek & Script)", false, 0)]
    static void Buka()
    {
        var w = GetWindow<NavigatorProyek>("Navigator Proyek");
        w.minSize = new Vector2(320, 420);
    }

    // ------------------------------------------------------------------ pencarian objek
    static IEnumerable<GameObject> SemuaAkar()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (s.isLoaded) foreach (var g in s.GetRootGameObjects()) yield return g;
        }
    }

    static List<GameObject> CariKomponen<T>(Func<T, bool> saring = null) where T : Component
    {
        var hasil = new List<GameObject>();
        foreach (var akar in SemuaAkar())
            foreach (var c in akar.GetComponentsInChildren<T>(true))
                if (saring == null || saring(c)) hasil.Add(c.gameObject);
        return hasil.Distinct().ToList();
    }

    static List<GameObject> CariNama(params string[] awalan)
    {
        var hasil = new List<GameObject>();
        foreach (var akar in SemuaAkar())
            foreach (var t in akar.GetComponentsInChildren<Transform>(true))
                foreach (var a in awalan)
                    if (t.name.Trim().StartsWith(a, StringComparison.OrdinalIgnoreCase)) { hasil.Add(t.gameObject); break; }
        return hasil;
    }

    void Pilih(string label, List<GameObject> daftar)
    {
        daftar = daftar.Where(g => g != null).ToList();
        if (daftar.Count == 0)
        {
            _info = label + ": tidak ditemukan di scene yang terbuka. " +
                    "(Beberapa objek hanya ada di scene game atau baru muncul saat Play.)";
            return;
        }
        Selection.objects = daftar.Cast<UnityEngine.Object>().ToArray();
        EditorGUIUtility.PingObject(daftar[0]);
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        _info = label + ": " + daftar.Count + " objek dipilih (lihat Hierarchy & Inspector).";
    }

    static void BukaScript(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
        if (s == null)   // file mungkin sudah dipindah (Rapikan Assets): cari berdasarkan nama
        {
            string nama = System.IO.Path.GetFileNameWithoutExtension(path);
            foreach (var g in AssetDatabase.FindAssets(nama + " t:MonoScript"))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == nama) { s = AssetDatabase.LoadAssetAtPath<MonoScript>(p); break; }
            }
        }
        if (s == null) { Debug.LogWarning("[Navigator] Script tidak ditemukan: " + path); return; }
        EditorGUIUtility.PingObject(s);
        Selection.activeObject = s;
    }

    static void BukaScene(string path)
    {
        if (EditorApplication.isPlaying) return;
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(path);
    }

    // ------------------------------------------------------------------ tampilan
    void Judul(string t) { GUILayout.Space(8); EditorGUILayout.LabelField(t, EditorStyles.boldLabel); }

    void Baris(string label, Func<List<GameObject>> cari, string script = null)
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(label, GUILayout.Height(22))) Pilih(label, cari());
        if (script != null && GUILayout.Button("Script", GUILayout.Width(60), GUILayout.Height(22))) BukaScript(script);
        EditorGUILayout.EndHorizontal();
    }

    void OnGUI()
    {
        _gulir = EditorGUILayout.BeginScrollView(_gulir);
        EditorGUILayout.HelpBox("The Lab Nightmare - Brian Frisco Simanjuntak (11241019).\n" +
            "Klik nama objek untuk memilihnya di Hierarchy. Klik 'Script' untuk menunjukkan file script-nya di Project (klik dua kali untuk membuka).", MessageType.Info);

        Judul("Scene");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Buka Scene Menu")) BukaScene("Assets/Scenes/menu.unity");
        if (GUILayout.Button("Buka Scene Game")) BukaScene("Assets/Scenes/game.unity");
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Rapikan Hierarchy")) EditorApplication.ExecuteMenuItem("Tools/The Lab Nightmare/Hierarchy/Rapikan Hierarchy Scene Ini");
        if (GUILayout.Button("Panduan (BACA SAYA)")) Pilih("BACA SAYA", CariNama("▸ 00"));
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Buat Prefab Gedung (E, F, Lab)")) EditorApplication.ExecuteMenuItem(BuatPrefabGedung.MENU);
        if (GUILayout.Button("Lihat Folder Prefab Gedung"))
        {
            var f = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Prefabs/Gedung");
            if (f != null) { Selection.activeObject = f; EditorGUIUtility.PingObject(f); } else _info = "Folder Assets/Prefabs/Gedung belum ada. Klik 'Buat Prefab Gedung' dulu.";
        }
        EditorGUILayout.EndHorizontal();

        Judul("Menu & UI");
        Baris("Main Menu", () => CariKomponen<MainMenu>(), "Assets/Scripts/MainMenu.cs");
        Baris("Menu Jeda (Pause)", () => CariKomponen<PauseMenu>(), "Assets/Scripts/PauseMenu.cs");
        Baris("Canvas UI", () => CariKomponen<Canvas>(c => c.isRootCanvas));
        Baris("GameManager (Game Over / Victory)", () => CariKomponen<GameManager>(), "Assets/Scripts/GameManager.cs");

        Judul("Pemain");
        Baris("Player", () => SemuaAkar().SelectMany(a => a.GetComponentsInChildren<Transform>(true)).Where(t => t.CompareTag("Player")).Select(t => t.gameObject).ToList(), "Assets/PlayerMovement.cs");
        Baris("Kamera Utama", () => CariKomponen<Camera>(c => c.CompareTag("MainCamera")));
        Baris("Senter Ponsel", () => CariKomponen<SenterPonsel>(), "Assets/Scripts/SenterPonsel.cs");
        Baris("Titik Awal (Spawn E101)", () => CariNama("Spawn_Kelas_E101", "Spawnpoint"));

        Judul("Musuh");
        Baris("Satpam", () => CariKomponen<SatpamAI>(s => s.GetComponent<MonsterNyawa>() == null), "Assets/Scripts/SatpamAI.cs");
        Baris("Waypoint Patroli Satpam", () => CariNama("Waypoint", "waypoint"));
        Baris("Monster Lab Terpadu 2", () => CariKomponen<MonsterNyawa>(), "Assets/Scripts/MonsterNyawa.cs");
        Baris("Pertarungan Monster (jeriken)", () => CariKomponen<PertarunganMonster>(), "Assets/Scripts/PertarunganMonster.cs");

        Judul("Interaksi & Item");
        Baris("Item Cerita (laptop, keycard, kunci, jeriken)", () => CariKomponen<ItemCerita>(), "Assets/Scripts/ItemCerita.cs");
        Baris("Keypad Kelas", () => CariKomponen<KeypadKelas>(), "Assets/Scripts/KeypadKelas.cs");
        Baris("Catatan (kode keypad)", () => CariKomponen<NoteInteractable>(), "Assets/Scripts/NoteInteractable.cs");
        Baris("Pintu Kaca (keycard)", () => CariKomponen<PintuKacaKartu>(), "Assets/Scripts/PintuKacaKartu.cs");
        Baris("Loker (sembunyi)", () => CariKomponen<HidingLocker>(), "Assets/Scripts/HidingLocker.cs");
        Baris("APAR", () => CariKomponen<AparItem>(), "Assets/Scripts/AparItem.cs");
        Baris("Erlenmeyer", () => CariKomponen<ErlenmeyerItem>(), "Assets/Scripts/ErlenmeyerItem.cs");
        Baris("Motor (bensin & Victory)", () => CariKomponen<MotorCerita>(), "Assets/Scripts/MotorCerita.cs");
        Baris("Proyektor Kelas", () => CariKomponen<ProyektorVideoAcak>(), "Assets/Scripts/ProyektorVideoAcak.cs");

        Judul("Area");
        Baris("Gedung E & F", () => CariNama("GedungEF_ITK_Horor"));
        Baris("Lab Terpadu 2", () => CariNama("LabTerpadu2_ITK"));
        Baris("Kamar Rumah Sakit (Ending Plot Twist)", () => CariNama("Hospital"), "Assets/Scripts/EndingMimpi.cs");
        Baris("Suasana Malam & Lampu", () => CariNama("Suasana_Malam"), "Assets/Scripts/SuasanaMalamSaatMain.cs");

        Judul("Sistem tanpa objek di scene (dibuat otomatis saat Play)");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Darah")) BukaScript("Assets/Scripts/DarahPemain.cs");
        if (GUILayout.Button("APAR Pemain")) BukaScript("Assets/Scripts/AparPemain.cs");
        if (GUILayout.Button("Tugas HUD")) BukaScript("Assets/Scripts/TugasHUD.cs");
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Keypad HUD")) BukaScript("Assets/Scripts/KeypadHUD.cs");
        if (GUILayout.Button("Kecerahan")) BukaScript("Assets/Scripts/MenuUI/Kecerahan.cs");
        if (GUILayout.Button("Edisi Premium")) BukaScript("Assets/Scripts/EdisiPremium.cs");
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(_info)) { GUILayout.Space(8); EditorGUILayout.HelpBox(_info, MessageType.None); }
        EditorGUILayout.EndScrollView();
    }
}
