// Tools > The Lab Nightmare > Suasana Malam (Gelap + Lampu Jalan Menyala)
// - Lampu jalan/parkir di halaman Gedung E & F diberi cahaya (spot light ke bawah + kepala lampu bercahaya).
// - Suasana dibuat malam & gelap: cahaya bulan redup, ambient gelap, kabut tipis. Pemain mengandalkan senter.
// - Pengaturan lama disimpan di objek "Suasana_Malam" -> bisa dikembalikan lewat menu "Kembalikan Suasana Lama".
// Model tidak diubah: hanya lampu (Light) baru, material pada objek di scene, dan pengaturan cahaya scene.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class PasangSuasanaMalam
{
    const string NAMA = "Suasana_Malam";
    const string FOLDER = "Assets/Materials/SuasanaMalam";
    static readonly string[] KATA_LAMPU_JALAN = { "parkir_lampu", "lampu_jalan", "lampujalan", "streetlight", "street_light", "lamppost", "lamp_post", "tiang_lampu" };

    [MenuItem("Tools/The Lab Nightmare/Suasana Malam (Gelap + Lampu Jalan Menyala)")]
    public static void Pasang()
    {
        var scene = EditorSceneManager.GetActiveScene();
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Suasana malam");

        // ---- objek pencatat (dibuat ulang; pengaturan lama hanya dicatat sekali)
        var lama = GameObject.Find(NAMA);
        CatatanSuasana cat = lama ? lama.GetComponent<CatatanSuasana>() : null;
        if (lama) { foreach (Transform t in lama.transform.Cast<Transform>().ToList()) Undo.DestroyObjectImmediate(t.gameObject); }
        else { lama = new GameObject(NAMA); Undo.RegisterCreatedObjectUndo(lama, "Suasana malam"); }
        if (!cat) { cat = lama.AddComponent<CatatanSuasana>(); cat.Catat(); }

        // ---- 1-2. suasana gelap HANYA saat Play: dipasang sebagai komponen; scene di editor tetap terang
        var matahari = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                             .Where(l => l.type == LightType.Directional).OrderByDescending(l => l.intensity).FirstOrDefault();
        if (matahari && !cat.adaMatahari) { cat.adaMatahari = true; cat.matahari = matahari; cat.intensitasMatahari = matahari.intensity; cat.warnaMatahari = matahari.color; cat.rotasiMatahari = matahari.transform.rotation; cat.bayanganMatahari = matahari.shadowStrength; }
        if (matahari) { Undo.RecordObject(matahari, "Matahari"); Undo.RecordObject(matahari.transform, "Matahari"); }
        cat.PulihkanCahayaSaja();                         // editor: kembali terang seperti sebelum suasana malam
        var malam = lama.GetComponent<SuasanaMalamSaatMain>();
        if (!malam) malam = Undo.AddComponent<SuasanaMalamSaatMain>(lama);
        malam.matahari = matahari;

        // ---- 3. lampu jalan / parkir menyala
        Directory.CreateDirectory(FOLDER);
        var matNyala = MaterialNyala();
        var grupLampu = new GameObject("Cahaya_Lampu_Jalan"); grupLampu.transform.SetParent(lama.transform, false);
        int nLampu = 0;
        foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string nm = mr.gameObject.name.ToLowerInvariant();
            if (!KATA_LAMPU_JALAN.Any(k => nm.Contains(k))) continue;
            var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
            // slot material kepala lampu ("Lampu") -> material menyala; kalau tidak ada slot bernama lampu, seluruh objek dianggap tiang
            var ms = mr.sharedMaterials; var slotLampu = new List<int>();
            for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.ToLowerInvariant().Contains("lampu") || (ms[i] && ms[i].name.ToLowerInvariant().Contains("lamp"))) slotLampu.Add(i);
            if (slotLampu.Count == 0) continue;
            if (!cat.rendererLama.Contains(mr)) { cat.rendererLama.Add(mr); cat.materialLama.Add(new DaftarMaterial { m = ms.ToArray() }); }
            Undo.RecordObject(mr, "Lampu jalan");
            var baru = ms.ToArray(); foreach (int i in slotLampu) baru[i] = matNyala; mr.sharedMaterials = baru;
            // satu cahaya untuk tiap kepala lampu (kelompok verteks yang berdekatan)
            foreach (var pusat in KepalaLampu(mf, slotLampu))
            {
                var g = new GameObject("Lampu_Jalan_" + (++nLampu));
                g.transform.SetParent(grupLampu.transform, false);
                g.transform.position = pusat + Vector3.down * 0.15f;
                g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var l = g.AddComponent<Light>();
                l.type = LightType.Spot; l.spotAngle = 125f; l.innerSpotAngle = 60f;
                l.range = Mathf.Clamp(pusat.y * 2.6f, 12f, 24f);
                l.intensity = 7f; l.color = new Color(1f, 0.80f, 0.52f);
                l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
                // pendar lembut di sekitar kepala lampu
                var g2 = new GameObject("Pendar"); g2.transform.SetParent(g.transform, false);
                var p = g2.AddComponent<Light>(); p.type = LightType.Point; p.range = 3.5f; p.intensity = 1.2f; p.color = l.color; p.shadows = LightShadows.None;
            }
        }

        // ---- 4. senter pemain sedikit lebih kuat supaya tetap nyaman di tempat gelap
        int nSenter = 0;
        foreach (var s in Object.FindObjectsByType<SenterPonsel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var l = s.lampuSenter; if (!l) continue;
            Undo.RecordObject(l, "Senter");
            if (!cat.senterLama.Contains(l)) { cat.senterLama.Add(l); cat.senterIntensitas.Add(l.intensity); cat.senterJarak.Add(l.range); }
            l.range = Mathf.Max(l.range, 28f);
            l.intensity = Mathf.Max(l.intensity, 4f);
            if (l.type == LightType.Spot && l.spotAngle < 50f) l.spotAngle = 55f;
            nSenter++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = lama;
        EditorUtility.DisplayDialog("Suasana Malam",
            "Suasana malam terpasang (gelap saat Play, terang di editor).\n- " + nLampu + " lampu jalan/parkir menyala\n- cahaya bulan redup, ambient gelap, kabut tipis\n- " + nSenter + " senter pemain disesuaikan\n\n" +
            "Di editor scene tetap TERANG supaya mudah ditata; suasana gelap baru berlaku saat Play / game dimainkan.\nTekan Ctrl+S untuk menyimpan scene.\n" +
            "Batal: Tools > The Lab Nightmare > Kembalikan Suasana Lama.", "OK");
    }

    [MenuItem("Tools/The Lab Nightmare/Kembalikan Suasana Lama")]
    public static void Kembalikan()
    {
        var g = GameObject.Find(NAMA);
        var cat = g ? g.GetComponent<CatatanSuasana>() : null;
        if (!cat) { EditorUtility.DisplayDialog("Suasana", "Belum ada catatan suasana lama di scene ini.", "OK"); return; }
        cat.Pulihkan();
        Undo.DestroyObjectImmediate(g);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Suasana", "Pengaturan cahaya lama dikembalikan. Tekan Ctrl+S.", "OK");
    }

    /// Pusat (dunia) tiap kepala lampu: verteks submesh lampu dikelompokkan bila berjarak < 1 m.
    static List<Vector3> KepalaLampu(MeshFilter mf, List<int> slot)
    {
        var mesh = mf.sharedMesh; var v = mesh.vertices; var titik = new List<Vector3>();
        var dipakai = new HashSet<int>();
        foreach (int s in slot) if (s < mesh.subMeshCount) foreach (int i in mesh.GetIndices(s)) dipakai.Add(i);
        foreach (int i in dipakai) titik.Add(mf.transform.TransformPoint(v[i]));
        var kelompok = new List<List<Vector3>>();
        foreach (var p in titik)
        {
            var k = kelompok.FirstOrDefault(c => (c[0] - p).sqrMagnitude < 1f);
            if (k == null) kelompok.Add(new List<Vector3> { p }); else k.Add(p);
        }
        return kelompok.Select(c => { var s = Vector3.zero; foreach (var p in c) s += p; return s / c.Count; }).ToList();
    }

    static Material MaterialNyala()
    {
        string path = FOLDER + "/Lampu_Jalan_Menyala.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        var warna = new Color(1f, 0.93f, 0.78f);
        m.SetColor("_BaseColor", warna); m.SetColor("_Color", warna);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.55f) * 4f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }
}
