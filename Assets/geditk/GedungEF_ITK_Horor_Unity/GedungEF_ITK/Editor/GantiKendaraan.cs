// Gedung E & F ITK - menu "Gedung E & F ITK > Ganti Model Kendaraan dengan Prefab Sendiri..."
// Kalau kamu sudah punya model mobil/motor sendiri (mis. dari Asset Store), pilih prefabnya di jendela ini.
// Semua mobil/motor di parkiran akan diganti tampilannya, posisi + collider + script motor tetap jalan.
// Motor: roda/setang dari prefab dicari otomatis dari nama objek (wheel/roda, front/depan, rear/back/belakang,
// handle/steer/kemudi/fork). Kalau tidak ketemu, motor tetap bisa dikendarai, hanya rodanya tidak berputar.
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GedungE.EditorTools
{
    public class GantiKendaraan : EditorWindow
    {
        GameObject prefabMobil, prefabMotor;
        float putarMobil = 0f, putarMotor = 0f;
        bool samakanUkuran = true;

        [MenuItem("Gedung E & F ITK/Ganti Model Kendaraan dengan Prefab Sendiri...", priority = 40)]
        static void Buka() { GetWindow<GantiKendaraan>("Ganti Kendaraan").minSize = new Vector2(360, 260); }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("Jalankan 'Siapkan Scene' dulu. Prefab harus menghadap ke depan (+Z). " +
                                    "Kalau terbalik/menyamping, isi Putar Y (90 / 180 / -90).", MessageType.Info);
            prefabMobil = (GameObject)EditorGUILayout.ObjectField("Prefab Mobil", prefabMobil, typeof(GameObject), false);
            putarMobil = EditorGUILayout.FloatField("Putar Y mobil", putarMobil);
            prefabMotor = (GameObject)EditorGUILayout.ObjectField("Prefab Motor", prefabMotor, typeof(GameObject), false);
            putarMotor = EditorGUILayout.FloatField("Putar Y motor", putarMotor);
            samakanUkuran = EditorGUILayout.Toggle("Samakan ukuran", samakanUkuran);
            GUILayout.Space(8);
            using (new EditorGUI.DisabledScope(!prefabMobil))
                if (GUILayout.Button("Ganti semua MOBIL di parkiran")) GantiMobil();
            using (new EditorGUI.DisabledScope(!prefabMotor))
                if (GUILayout.Button("Ganti semua MOTOR di parkiran")) GantiMotor();
        }

        static GameObject Pasang(GameObject prefab, Transform induk, float putarY, float panjangTarget, bool samakan)
        {
            var v = (GameObject)PrefabUtility.InstantiatePrefab(prefab, induk);
            v.transform.localPosition = Vector3.zero;
            v.transform.localRotation = Quaternion.Euler(0f, putarY, 0f);
            v.transform.localScale = Vector3.one;
            foreach (var c in v.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in v.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            Bounds b = BatasLokal(v, induk);
            if (samakan && b.size.z > 0.01f) { v.transform.localScale = Vector3.one * (panjangTarget / b.size.z); b = BatasLokal(v, induk); }
            v.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            return v;
        }

        static Bounds BatasLokal(GameObject g, Transform acuan)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            Bounds hasil = new Bounds(Vector3.zero, Vector3.zero); bool ada = false;
            foreach (var r in rs)
            {
                var mf = r.GetComponent<MeshFilter>();
                Bounds lb = mf && mf.sharedMesh ? mf.sharedMesh.bounds : new Bounds(r.transform.InverseTransformPoint(r.bounds.center), Vector3.zero);
                Vector3 c = lb.center, e = lb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var p = c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var q = acuan.InverseTransformPoint(r.transform.TransformPoint(p));
                    if (!ada) { hasil = new Bounds(q, Vector3.zero); ada = true; } else hasil.Encapsulate(q);
                }
            }
            return hasil;
        }

        void GantiMobil()
        {
            int n = 0;
            foreach (var mp in CariObjek.Semua<MobilParkir>())
            {
                Undo.RegisterFullObjectHierarchyUndo(mp.gameObject, "Ganti mobil");
                for (int i = mp.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(mp.transform.GetChild(i).gameObject);
                foreach (var r in mp.GetComponents<Renderer>()) r.enabled = false;
                var v = Pasang(prefabMobil, mp.transform, putarMobil, mp.panjang, samakanUkuran);
                Bounds b = BatasLokal(v, mp.transform);
                var bc = mp.GetComponent<BoxCollider>();
                if (!bc) bc = mp.gameObject.AddComponent<BoxCollider>();
                bc.center = b.center; bc.size = b.size;
                n++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Gedung EF] " + n + " mobil diganti dengan " + prefabMobil.name);
        }

        static Transform Cari(Transform akar, params string[][] syarat)
        {
            foreach (var t in akar.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                foreach (var s in syarat)
                    if (s.All(k => n.Contains(k))) return t;
            }
            return null;
        }

        void GantiMotor()
        {
            int n = 0;
            foreach (var mk in CariObjek.Semua<MotorKendaraan>())
            {
                if (!mk.visual) continue;
                Undo.RegisterFullObjectHierarchyUndo(mk.gameObject, "Ganti motor");
                Vector3 duduk = mk.titikDuduk ? mk.visual.InverseTransformPoint(mk.titikDuduk.position) : new Vector3(0f, 0.84f, -0.18f);
                Vector3 lampu = mk.lampuDepan ? mk.visual.InverseTransformPoint(mk.lampuDepan.transform.position) : new Vector3(0f, 0.9f, 0.99f);
                for (int i = mk.visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(mk.visual.GetChild(i).gameObject);
                var v = Pasang(prefabMotor, mk.visual, putarMotor, mk.panjang, samakanUkuran);
                var td = new GameObject("Titik_Duduk").transform; td.SetParent(mk.visual, false); td.localPosition = duduk;
                var lg = new GameObject("Lampu_Depan"); lg.transform.SetParent(mk.visual, false); lg.transform.localPosition = lampu; lg.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
                var l = lg.AddComponent<Light>(); l.type = LightType.Spot; l.range = 28f; l.spotAngle = 55f; l.intensity = 2.4f; l.enabled = false;
                mk.titikDuduk = td; mk.lampuDepan = l; mk.standar = null;
                mk.rodaDepan = Cari(v.transform, new[] { "front", "wheel" }, new[] { "wheel", "_f" }, new[] { "roda", "depan" });
                mk.rodaBelakang = Cari(v.transform, new[] { "rear", "wheel" }, new[] { "back", "wheel" }, new[] { "wheel", "_r" }, new[] { "roda", "belakang" });
                mk.kemudi = Cari(v.transform, new[] { "handle" }, new[] { "steer" }, new[] { "fork" }, new[] { "kemudi" });
                if (mk.rodaDepan && mk.kemudi && !mk.rodaDepan.IsChildOf(mk.kemudi)) { /* roda tetap berputar sendiri */ }
                n++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Gedung EF] " + n + " motor diganti dengan " + prefabMotor.name + " (masih bisa dinaiki)");
        }
    }
}
