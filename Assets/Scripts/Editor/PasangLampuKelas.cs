// Tools > The Lab Nightmare > Lampu Kelas Menyala & Berkedip
// Beberapa lampu ruang kelas Gedung E & F dinyalakan (tetap) dan beberapa lagi berkedip seperti neon rusak.
// Lampu (Light) "Lampu_<gedung>_L<lantai>_<ruang>" sudah ada di scene (dibuat Mode Horor, awalnya mati).
// Kepala lampu plafon ruangan itu diberi material bercahaya pada objek di scene (file model tidak diubah).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using GedungE;

public static class PasangLampuKelas
{
    // ubah daftar ini kalau ingin ruangan lain
    static readonly string[] NYALA = { "E_L1_E102", "E_L2_E204", "F_L1_F102", "F_L3_F306" };
    static readonly string[] BERKEDIP = { "E_L1_E105", "E_L3_E303", "F_L2_F204", "F_L2_F205", "E_L1_Koridor2N", "F_L2_Koridor1K" };
    const string FOLDER = "Assets/Materials/SuasanaMalam";

    [MenuItem("Tools/The Lab Nightmare/Lampu Kelas Menyala & Berkedip")]
    public static void Pasang()
    {
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Lampu kelas");
        var semuaLampu = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var semuaRenderer = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var mat = MaterialNyala();
        int nNyala = 0, nKedip = 0; var hilang = new List<string>();

        foreach (var suf in NYALA.Concat(BERKEDIP))
        {
            bool kedip = BERKEDIP.Contains(suf);
            var l = semuaLampu.FirstOrDefault(x => x.name == "Lampu_" + suf);
            if (!l) { hilang.Add(suf); continue; }
            Undo.RecordObject(l, "Lampu"); Undo.RecordObject(l.gameObject, "Lampu");
            l.gameObject.SetActive(true);
            l.enabled = true;
            l.type = LightType.Point;
            l.color = new Color(0.93f, 0.96f, 1f);                 // putih neon
            l.intensity = 1.3f;
            l.range = suf.Contains("Koridor") ? 8f : 9.5f;
            l.shadows = LightShadows.None;                        // tanpa bayangan: ringan untuk laptop
            var lb = l.GetComponent<LampuBerkedip>();
            if (kedip)
            {
                if (!lb) lb = Undo.AddComponent<LampuBerkedip>(l.gameObject);
                lb.intensitasNormal = 1.3f; lb.seringKedip = 0.35f;
            }
            else if (lb) Undo.DestroyObjectImmediate(lb);

            // saklar ruangan ikut berstatus "menyala"
            foreach (var it in Object.FindObjectsByType<ItemInteraktif>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (it.name == "Saklar_" + suf) { Undo.RecordObject(it, "Saklar"); it.aktif = true; }

            // kepala lampu plafon ruangan: objek model "<G>_L<n>_Kelas_<ruang>" / "..._Kelas_<ruang>__Lampu"
            var bagian = suf.Split('_');                         // E, L1, E102
            var kepala = new List<Renderer>();
            if (bagian.Length == 3 && !suf.Contains("Koridor"))
            {
                string dasar = bagian[0] + "_" + bagian[1] + "_Kelas_" + bagian[2];
                foreach (var r in semuaRenderer.Where(r => r.name == dasar || r.name == dasar + "__Lampu"))
                {
                    var ms = r.sharedMaterials; bool ada = false;
                    for (int i = 0; i < ms.Length; i++)
                        if (ms[i] && ms[i].name.StartsWith("Lampu")) { ms[i] = mat; ada = true; }
                    if (!ada) continue;
                    Undo.RecordObject(r, "Kepala lampu"); r.sharedMaterials = ms; kepala.Add(r);
                }
            }
            var sk = l.GetComponent<SinkronKepalaLampu>();
            if (kepala.Count > 0)
            {
                if (!sk) sk = Undo.AddComponent<SinkronKepalaLampu>(l.gameObject);
                sk.lampu = l; sk.kepala = kepala.ToArray(); sk.intensitasPenuh = 1.3f;
            }
            if (kedip) nKedip++; else nNyala++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Lampu Kelas",
            nNyala + " lampu menyala tetap: " + string.Join(", ", NYALA) + "\n" +
            nKedip + " lampu berkedip: " + string.Join(", ", BERKEDIP) +
            (hilang.Count > 0 ? "\n\nTidak ditemukan: " + string.Join(", ", hilang) : "") +
            "\n\nTekan Ctrl+S untuk menyimpan scene.", "OK");
    }

    static Material MaterialNyala()
    {
        Directory.CreateDirectory(FOLDER);
        string path = FOLDER + "/Lampu_Ruang_Menyala.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        var w = new Color(0.97f, 0.98f, 1f);
        m.SetColor("_BaseColor", w); m.SetColor("_Color", w);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(1f, 0.97f, 0.9f) * 2.2f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }
}
