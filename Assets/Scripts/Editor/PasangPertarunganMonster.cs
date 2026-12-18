using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Menu: Tools > The Lab Nightmare > Pasang Pertarungan Monster (jeriken)
/// Monster (hasil "Spawn Monster di Titik Scene View") disembunyikan sampai pemain mengambil jeriken bensin.
/// Dinding tak terlihat di pintu kaca lobi lantai 1 (satu-satunya jalan keluar lobi jeriken) selama pertarungan;
/// hilang setelah monster tumbang. Monster tetap bisa lewat (NavMesh tidak terhalang collider).
public static class PasangPertarunganMonster
{
    const string NAMA = "Pertarungan_Monster_Lab";
    const string NAMA_LAB = "LabTerpadu2_ITK";

    [MenuItem("Tools/The Lab Nightmare/Pasang Pertarungan Monster (jeriken)")]
    public static void Pasang()
    {
        // model monster yang diseret langsung ke scene (tanpa AI) -> dilengkapi otomatis
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(PasangMonster.FBX);
        int dilengkapi = 0;
        if (model)
        {
            var mentah = new System.Collections.Generic.List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var g = t.gameObject;
                if (!g.scene.IsValid() || PrefabUtility.GetNearestPrefabInstanceRoot(g) != g) continue;
                if (PrefabUtility.GetCorrespondingObjectFromOriginalSource(g) != model) continue;
                if (g.GetComponentInParent<MonsterAnimasi>(true)) continue;
                mentah.Add(g);
            }
            if (mentah.Count > 0)
            {
                PasangMonster.SiapkanImport();
                var controller = PasangMonster.BuatController();
                foreach (var g in mentah)
                {
                    Vector3 titik = g.transform.position;
                    if (UnityEngine.AI.NavMesh.SamplePosition(titik, out UnityEngine.AI.NavMeshHit nh, 3f, UnityEngine.AI.NavMesh.AllAreas)) titik = nh.position;
                    Vector3 f = g.transform.forward; f.y = 0f; if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                    PasangMonster.JadikanMonster(g, model, controller, titik, Quaternion.LookRotation(f.normalized, Vector3.up));
                    dilengkapi++;
                }
            }
        }
        var monster = Object.FindObjectsByType<MonsterAnimasi>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(m => m.gameObject).ToArray();
        if (monster.Length == 0)
        {
            EditorUtility.DisplayDialog("Pertarungan Monster", "Belum ada monster di scene.\nJalankan dulu: Tools > The Lab Nightmare > Spawn Monster di Titik Scene View.", "OK");
            return;
        }
        var lab = GameObject.Find(NAMA_LAB);
        if (!lab)
        {
            EditorUtility.DisplayDialog("Pertarungan Monster", "Lab Terpadu 2 (" + NAMA_LAB + ") tidak ditemukan. Jalankan dulu Pasang Lab Terpadu 2.", "OK");
            return;
        }

        // ---- area pertarungan = lobi lantai 1 Lab Terpadu 2 (tempat jeriken).
        //      Koordinat file OBJ lab: lobi x 1.88..8.53, z -13.12..-1.88; pintu kaca lobi di x 1.8, z -8.8..-4.6.
        //      Titik OBJ (x, y, z) di scene = lab.TransformPoint(-x, y, z) (importer OBJ membalik X).
        System.Func<Vector3, Vector3> titikObj = q => lab.transform.TransformPoint(new Vector3(-q.x, q.y, q.z));
        Bounds area = new Bounds(titikObj(new Vector3(1.88f, 0f, -13.12f)), Vector3.zero);
        area.Encapsulate(titikObj(new Vector3(8.53f, 3.2f, -1.88f)));
        string catatan = "";
        var jeriken = Object.FindObjectsByType<ItemCerita>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(i => i.id == "Bensin");
        if (!jeriken) catatan += "\nPERHATIAN: jeriken bensin (ItemCerita id \"Bensin\") tidak ditemukan - jalankan Pasang Lab Terpadu 2.";
        else if (!area.Contains(new Vector3(jeriken.transform.position.x, area.center.y, jeriken.transform.position.z))) catatan += "\nPERHATIAN: jeriken berada di luar lobi (dinding tak terlihat hanya menutup pintu lobi).";

        // ---- pasang ulang
        foreach (var lama in Object.FindObjectsByType<PertarunganMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Undo.DestroyObjectImmediate(lama.gameObject);
        var go = new GameObject(NAMA);
        Undo.RegisterCreatedObjectUndo(go, "Pertarungan monster");
        var pm = go.AddComponent<PertarunganMonster>();
        pm.monster = monster;
        pm.area = area;

        var dinding = new GameObject("Dinding_Tak_Terlihat");
        dinding.transform.SetParent(go.transform, false);
        // menutup bukaan pintu kaca lobi dari luar (sisi barat), setinggi bukaan + sisa ke atas
        var w = new GameObject("Dinding_Pintu_Kaca_Lobi");
        w.transform.SetParent(dinding.transform, false);
        w.transform.position = titikObj(new Vector3(1.42f, 1.9f, -6.7f));
        w.transform.rotation = lab.transform.rotation;
        w.AddComponent<BoxCollider>().size = new Vector3(0.4f, 4.6f, 4.6f);       // tebal x, tinggi, lebar (z OBJ -9.0..-4.4)
        GameObjectUtility.SetStaticEditorFlags(w, 0);
        pm.dindingTakTerlihat = dinding;
        dinding.SetActive(false);

        foreach (var m in monster)
        {
            if (!m.GetComponent<MonsterNyawa>()) Undo.AddComponent<MonsterNyawa>(m);
            Undo.RecordObject(m, "Sembunyikan monster");
            m.SetActive(false);          // muncul saat jeriken diambil
        }
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
        string info = (dilengkapi > 0 ? dilengkapi + " model monster di scene dilengkapi AI, animasi & titik patroli.\n" : "") + monster.Length + " monster disembunyikan dan muncul saat jeriken bensin diambil.\n" +
                      "Dinding tak terlihat di pintu kaca lobi Lab Terpadu 2 (aktif selama pertarungan, hilang setelah monster kalah)." + catatan;
        Debug.Log("[Pertarungan Monster] " + info.Replace("\n", " "));
        EditorUtility.DisplayDialog("Pertarungan Monster", info + "\n\nJangan lupa Ctrl+S.", "OK");
    }
}
