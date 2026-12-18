#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor tool Gedung Laboratorium Terpadu 2 ITK (versi 3).
/// Menempatkan 116 daun pintu (pintu kayu, pintu ganda, pintu kisi toilet/janitor/shaft,
/// pintu kaca entrance, pintu bilik WC), 6 daun pintu lift, kabin lift dan titik panggil lift
/// dari penempatan_pintu.json - lengkap dengan DoorController & LiftController.
///
/// Konversi sumbu Unity saat mengimpor OBJ dideteksi OTOMATIS lewat objek
/// "PENANDA_SUMBU_X_jangan_dihapus" di dalam model gedung.
///
/// Menu:  ITK  ->  Tempatkan Pintu dan Lift Lab Terpadu 2
/// </summary>
public class PenempatanPintu : EditorWindow
{
    [System.Serializable] public class Posisi { public float x, y, z; }

    [System.Serializable]
    public class DataPintu
    {
        public string nama, tipe, ruang;
        public int lantai;
        public Posisi posisi;
        public float rotasiY;
        public int arahBuka = 1;
        public float lebar;
    }

    [System.Serializable]
    public class DataPintuLift { public string nama; public int lantai; public Posisi posisi; public float rotasiY; }

    [System.Serializable]
    public class TitikTunggu { public int lantai; public Posisi posisi; }

    [System.Serializable]
    public class DataLift
    {
        public float lebar_daun;
        public Posisi kabin_posisi_awal;
        public float kabin_rotasiY;
        public List<float> lantai_y;
        public List<DataPintuLift> pintu_lantai;
        public List<TitikTunggu> titik_tunggu;
    }

    [System.Serializable]
    public class Berkas { public string gedung; public List<DataPintu> pintu; public DataLift lift; }

    private TextAsset json;
    private Transform gedung;
    private GameObject pKayu, pGanda, pKisi, pKaca, pKacaGanda, pWC, pLift, pKabin;
    private float sudutRuang = 95f, sudutWC = 85f;
    private DoorController.Pemicu pemicu = DoorController.Pemicu.Otomatis;
    private bool buatCollider = true;
    private Vector2 scroll;

    [MenuItem("ITK/Tempatkan Pintu dan Lift Lab Terpadu 2")]
    static void Buka() => GetWindow<PenempatanPintu>("Pintu & Lift ITK");

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.HelpBox(
            "1. Seret model gedung LabTerpadu2_ITK dari Hierarchy ke slot 'Gedung'.\n" +
            "2. Isi JSON dan prefab pintu.\n3. Tekan 'Tempatkan Semua'.\n" +
            "Konversi sumbu Unity dideteksi otomatis dari objek penanda di dalam model.",
            MessageType.Info);
        gedung = (Transform)EditorGUILayout.ObjectField("Gedung (di Scene)", gedung, typeof(Transform), true);
        json = (TextAsset)EditorGUILayout.ObjectField("penempatan_pintu.json", json, typeof(TextAsset), false);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Prefab daun pintu", EditorStyles.boldLabel);
        pKayu = F("Pintu_Kayu", pKayu);
        pGanda = F("Pintu_Ganda_Daun", pGanda);
        pKisi = F("Pintu_Kisi", pKisi);
        pKaca = F("Pintu_Kaca", pKaca);
        pKacaGanda = F("Pintu_Kaca_Ganda_Daun", pKacaGanda);
        pWC = F("Pintu_WC", pWC);
        EditorGUILayout.LabelField("Prefab lift", EditorStyles.boldLabel);
        pLift = F("Pintu_Lift_Daun", pLift);
        pKabin = F("Kabin_Lift", pKabin);
        EditorGUILayout.Space();
        sudutRuang = EditorGUILayout.Slider("Sudut buka pintu ruang", sudutRuang, 30f, 160f);
        sudutWC = EditorGUILayout.Slider("Sudut buka pintu WC", sudutWC, 30f, 140f);
        pemicu = (DoorController.Pemicu)EditorGUILayout.EnumPopup("Pemicu", pemicu);
        buatCollider = EditorGUILayout.Toggle("Tambah BoxCollider", buatCollider);
        EditorGUILayout.Space();
        GUI.enabled = json != null && gedung != null && pKayu != null;
        if (GUILayout.Button("Tempatkan Semua", GUILayout.Height(34))) Tempatkan();
        GUI.enabled = true;
        EditorGUILayout.EndScrollView();
    }

    static GameObject Pilih(GameObject a, GameObject b) => a != null ? a : b;

    GameObject F(string label, GameObject cur) =>
        (GameObject)EditorGUILayout.ObjectField(label, cur, typeof(GameObject), false);

    bool DeteksiBalikX()
    {
        foreach (var r in gedung.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.name.StartsWith("PENANDA_SUMBU_X")) continue;
            Vector3 lokal = gedung.InverseTransformPoint(r.bounds.center);
            bool balik = lokal.x < 0f;
            Debug.Log($"[ITK] Penanda sumbu di x lokal = {lokal.x:F1} -> " +
                      (balik ? "Unity membalik sumbu X, data disesuaikan." : "sumbu tidak dibalik."));
            return balik;
        }
        Debug.LogWarning("[ITK] Objek PENANDA_SUMBU_X tidak ditemukan; dianggap Unity membalik sumbu X.");
        return true;
    }

    GameObject Spawn(GameObject prefab, Transform parent, string nama, Posisi p, float rotY, bool balik)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (inst == null) inst = Instantiate(prefab, parent);
        Undo.RegisterCreatedObjectUndo(inst, "Tempatkan " + nama);
        inst.name = nama;
        inst.transform.localPosition = new Vector3(balik ? -p.x : p.x, p.y, p.z);
        inst.transform.localRotation = Quaternion.Euler(0f, balik ? -rotY : rotY, 0f);
        inst.transform.localScale = Vector3.one;
        if (buatCollider && inst.GetComponentInChildren<Collider>() == null)
        {
            var mf = inst.GetComponentInChildren<MeshFilter>();
            if (mf != null)
            {
                var bc = mf.gameObject.AddComponent<BoxCollider>();
                bc.center = mf.sharedMesh.bounds.center;
                bc.size = mf.sharedMesh.bounds.size;
            }
        }
        return inst;
    }

    Transform Grup(Transform parent, string nama)
    {
        var t = parent.Find(nama);
        if (t != null) return t;
        var go = new GameObject(nama);
        Undo.RegisterCreatedObjectUndo(go, "Grup " + nama);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    void Tempatkan()
    {
        var data = JsonUtility.FromJson<Berkas>(json.text);
        if (data == null || data.pintu == null)
        {
            EditorUtility.DisplayDialog("Gagal", "File JSON tidak terbaca.", "OK");
            return;
        }
        bool balik = DeteksiBalikX();
        var root = Grup(gedung, "Pintu_dan_Lift");
        var gPintu = Grup(root, "Pintu_Ruang");
        var gWC = Grup(root, "Pintu_Bilik_WC");

        int n = 0, nwc = 0;
        foreach (var d in data.pintu)
        {
            GameObject prefab;
            bool wc = d.tipe == "wc";
            switch (d.tipe)
            {
                case "kayu": prefab = pKayu; break;
                case "ganda": case "ganda_daun2": prefab = Pilih(pGanda, pKayu); break;
                case "kisi": prefab = Pilih(pKisi, pKayu); break;
                case "kaca": prefab = Pilih(pKaca, pKayu); break;
                case "kaca_ganda": case "kaca_ganda_daun2": prefab = Pilih(pKacaGanda, Pilih(pKaca, pKayu)); break;
                case "wc": prefab = Pilih(pWC, Pilih(pKisi, pKayu)); break;
                default: prefab = pKayu; break;
            }
            var inst = Spawn(prefab, wc ? gWC : gPintu, d.nama, d.posisi, d.rotasiY, balik);
            var dc = inst.GetComponent<DoorController>();
            if (dc == null) dc = inst.AddComponent<DoorController>();
            int arah = balik ? -d.arahBuka : d.arahBuka;
            dc.sudutBuka = (wc ? sudutWC : sudutRuang) * arah;
            dc.pemicu = pemicu;
            if (wc) dc.jarakDeteksi = 1.4f;
            if (wc) nwc++; else n++;
        }

        int nl = 0;
        if (data.lift != null && pLift != null)
        {
            var gLift = Grup(root, "Lift");
            var lc = gLift.GetComponent<LiftController>();
            if (lc == null) lc = gLift.gameObject.AddComponent<LiftController>();
            lc.lantai = new List<LiftController.Lantai>();
            var per = new SortedDictionary<int, LiftController.Lantai>();
            foreach (var pd in data.lift.pintu_lantai)
            {
                var inst = Spawn(pLift, gLift, pd.nama, pd.posisi, pd.rotasiY, balik);
                if (!per.TryGetValue(pd.lantai, out var L))
                {
                    L = new LiftController.Lantai { nama = "Lantai " + pd.lantai };
                    per[pd.lantai] = L;
                }
                L.tinggiY = gedung.TransformPoint(new Vector3(0, pd.posisi.y, 0)).y;
                if (pd.nama.EndsWith("Kiri")) L.daunKiri = inst.transform; else L.daunKanan = inst.transform;
                nl++;
            }
            if (data.lift.titik_tunggu != null)
                foreach (var tt in data.lift.titik_tunggu)
                {
                    var go = new GameObject("TitikPanggil_Lift_L" + tt.lantai);
                    Undo.RegisterCreatedObjectUndo(go, "Titik panggil");
                    go.transform.SetParent(gLift, false);
                    go.transform.localPosition = new Vector3(balik ? -tt.posisi.x : tt.posisi.x, tt.posisi.y, tt.posisi.z);
                    if (per.TryGetValue(tt.lantai, out var L)) L.titikTunggu = go.transform;
                }
            foreach (var kv in per) lc.lantai.Add(kv.Value);
            lc.jarakGeser = data.lift.lebar_daun;
            if (pKabin != null)
                lc.kabin = Spawn(pKabin, gLift, "Kabin_Lift", data.lift.kabin_posisi_awal,
                                 data.lift.kabin_rotasiY, balik).transform;
        }

        Debug.Log($"[ITK] {n} pintu ruang, {nwc} pintu bilik WC, {nl} daun pintu lift ditempatkan.");
        EditorUtility.DisplayDialog("Selesai",
            $"{n} pintu ruang\n{nwc} pintu bilik WC\n{nl} daun pintu lift + kabin\n\n" +
            (balik ? "Konversi sumbu X Unity terdeteksi dan sudah disesuaikan." : "Tanpa konversi sumbu."),
            "Mantap");
    }
}
#endif
