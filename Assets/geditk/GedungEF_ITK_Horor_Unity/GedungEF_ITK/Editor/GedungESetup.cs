// Gedung E & F ITK - menu "Gedung E & F ITK > Siapkan Scene".
// Sekali klik: menaruh model, collider, pintu beranimasi (engsel + kaca geser otomatis),
// item interaktif (saklar lampu, keran/wastafel, dispenser, proyektor + layar, kursi duduk),
// mobil & motor di parkiran (motor bisa dinaiki), lampu interior, matahari, reflection probe,
// pemain FPS, dan tur kamera.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace GedungE.EditorTools
{
    public static class GedungESetup
    {
        const string NAMA_ROOT = "GedungEF_ITK";

        public class HasilBangun
        {
            public GameObject root, grupLampu, grupKendaraan;
            public Dictionary<string, Vector3> penanda;
            public Dictionary<string, PintuInteraktif> pintu;
            public Dictionary<string, Light> lampu;
            public List<ItemInteraktif> saklar = new List<ItemInteraktif>();
            public List<GameObject> mobil = new List<GameObject>(), motor = new List<GameObject>();
            public string folderModel, folderRoot;
            public int nCol, nSaklar, nKeran, nProyektor, nKursi, nMobil, nMotor;
        }

        /// Membangun gedung + collider + pintu + lampu + item + kendaraan (tanpa pemain/matahari/tur).
        /// induk = null -> di akar scene; selain itu semua dibuat di bawah induk (posisi lokal = posisi model).
        public static HasilBangun BangunInti(Transform induk)
        {
            var hasil = new HasilBangun();
            string path = CariModel();
            if (path == null)
            {
                EditorUtility.DisplayDialog("Gedung E & F ITK", "Model GedungEF_ITK.obj tidak ditemukan di folder Assets.\nSalin folder GedungEF_ITK ke Assets dulu.", "OK");
                return null;
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Gedung EF] Gagal memuat " + path); return null; }
            string folderModel = Path.GetDirectoryName(path).Replace('\\', '/');
            string folderRoot = Path.GetDirectoryName(folderModel).Replace('\\', '/');

            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (PrefabUtility.IsPartOfPrefabInstance(root))
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = NAMA_ROOT;
            if (induk) root.transform.SetParent(induk, false);
            root.transform.localPosition = Vector3.zero; root.transform.localRotation = Quaternion.identity;
            Undo.RegisterCreatedObjectUndo(root, "Siapkan Gedung E & F");

            // 1) baca penanda lalu hapus
            var penanda = new Dictionary<string, Vector3>();
            var hapus = new List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.Contains("__")) continue;
                if (n.StartsWith("Penanda_") || n.StartsWith("Engsel_") || n.StartsWith("Geser_"))
                {
                    penanda[n] = Pusat(t.gameObject);
                    hapus.Add(t.gameObject);
                }
            }
            foreach (var g in hapus) if (g) Object.DestroyImmediate(g);

            // 2) collider + static
            int nCol = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.GetComponent<Collider>()) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh; nCol++;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);

            var objek = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (!t.name.Contains("__") && !objek.ContainsKey(t.name)) objek[t.name] = t;

            // 3) pintu
            var pintuMap = PasangPintu(objek, penanda);

            // 4) lampu interior
            var grupLampu = new GameObject("Lampu_Interior");
            if (induk) grupLampu.transform.SetParent(induk, false);
            Undo.RegisterCreatedObjectUndo(grupLampu, "Lampu");
            var lampuMap = new Dictionary<string, Light>();
            foreach (var kv in penanda.Where(k => k.Key.StartsWith("Penanda_Lampu_")).OrderBy(k => k.Key))
            {
                string suf = kv.Key.Substring("Penanda_Lampu_".Length);
                var go = new GameObject("Lampu_" + suf);
                go.transform.SetParent(grupLampu.transform, false);
                go.transform.position = kv.Value;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.97f, 0.92f);
                bool kecil = suf.Contains("_T1_") || suf.Contains("_T2_") || suf.Contains("Tangga");
                l.range = suf.Contains("Koridor") ? 8f : (kecil ? 6f : 9.5f);
                l.intensity = kecil ? 0.9f : 1.25f;
                l.shadows = LightShadows.None;
                lampuMap[suf] = l;
            }

            // 5) item interaktif
            var matSlide = new Dictionary<char, Material>
            {
                { 'E', BuatMaterial("Slide_E", folderModel, folderRoot) },
                { 'F', BuatMaterial("Slide_F", folderModel, folderRoot) },
            };
            var matAir = BuatMaterial("Air", folderModel, folderRoot);
            int nSaklar = 0, nKeran = 0, nProyektor = 0, nKursi = 0;
            foreach (var t in objek.Values.ToList())
            {
                string n = t.name;
                if (n.StartsWith("Saklar_"))
                {
                    string suf = n.Substring("Saklar_".Length);
                    var it = t.gameObject.AddComponent<ItemInteraktif>();
                    it.jenis = ItemInteraktif.Jenis.Saklar; it.label = "lampu"; it.aktif = true;
                    Light l; it.lampu = lampuMap.TryGetValue(suf, out l) ? new[] { l } : new Light[0];
                    nSaklar++;
                }
                else if (n.StartsWith("Keran_"))
                {
                    string suf = n.Substring("Keran_".Length);
                    Vector3 atas, bawah;
                    if (!penanda.TryGetValue("Penanda_Air_" + suf, out atas)) continue;
                    if (!penanda.TryGetValue("Penanda_AirBawah_" + suf, out bawah)) bawah = atas - Vector3.up * 0.2f;
                    float panjang = Mathf.Max(0.05f, atas.y - bawah.y);
                    var pivot = new GameObject("Air_" + suf);
                    pivot.transform.SetParent(t, false);
                    pivot.transform.position = atas;
                    var silinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(silinder.GetComponent<Collider>());
                    silinder.name = "Aliran";
                    silinder.transform.SetParent(pivot.transform, false);
                    float tebal = suf.EndsWith("Dispenser") ? 0.018f : 0.022f;
                    silinder.transform.localPosition = new Vector3(0f, -panjang / 2f, 0f);
                    silinder.transform.localScale = new Vector3(tebal, panjang / 2f, tebal);
                    silinder.GetComponent<Renderer>().sharedMaterial = matAir;
                    silinder.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    BukanStatic(pivot);
                    pivot.SetActive(false);
                    var it = t.gameObject.AddComponent<ItemInteraktif>();
                    it.jenis = ItemInteraktif.Jenis.Keran; it.air = pivot.transform;
                    if (suf.EndsWith("Dispenser")) { it.label = "dispenser"; it.matiOtomatisDetik = 2.5f; }
                    else it.label = "keran";
                    nKeran++;
                }
                else if (n.StartsWith("Proyektor_"))
                {
                    string suf = n.Substring("Proyektor_".Length);
                    Transform layarT;
                    if (!objek.TryGetValue("Layar_" + suf, out layarT)) continue;
                    var rend = layarT.GetComponentInChildren<Renderer>();
                    BukanStatic(layarT.gameObject);
                    var it = t.gameObject.AddComponent<ItemInteraktif>();
                    it.jenis = ItemInteraktif.Jenis.Proyektor; it.label = "proyektor";
                    it.layar = rend; it.materialMati = rend ? rend.sharedMaterial : null;
                    Material slide; it.materialNyala = matSlide.TryGetValue(suf[0], out slide) ? slide : matSlide['E'];
                    Vector3 lensa;
                    if (penanda.TryGetValue("Penanda_Lensa_" + suf, out lensa) && rend)
                    {
                        var go = new GameObject("Sorot_Proyektor");
                        go.transform.SetParent(t, false);
                        go.transform.position = lensa;
                        go.transform.rotation = Quaternion.LookRotation(rend.bounds.center - lensa);
                        var l = go.AddComponent<Light>();
                        l.type = LightType.Spot; l.spotAngle = 32f; l.range = Vector3.Distance(lensa, rend.bounds.center) + 1.5f;
                        l.intensity = 1.6f; l.color = new Color(0.95f, 0.97f, 1f); l.shadows = LightShadows.None;
                        l.enabled = false;
                        it.sorot = l;
                    }
                    var itLayar = layarT.gameObject.AddComponent<ItemInteraktif>();
                    itLayar.jenis = ItemInteraktif.Jenis.Proyektor; itLayar.induk = it; itLayar.label = "proyektor";
                    nProyektor++;
                }
                else if (n.StartsWith("Kursi_"))
                {
                    string suf = n.Substring("Kursi_".Length);
                    Vector3 depan;
                    if (!penanda.TryGetValue("Penanda_Depan_" + suf, out depan)) continue;
                    var it = t.gameObject.AddComponent<ItemInteraktif>();
                    it.jenis = ItemInteraktif.Jenis.Kursi; it.label = "kursi"; it.titikDepan = depan;
                    nKursi++;
                }
            }

            // 5b) kendaraan di parkiran: mobil (pajangan) + motor (bisa dinaiki)
            int nMobil = 0, nMotor = 0;
            var grupKendaraan = new GameObject("Kendaraan");
            if (induk) grupKendaraan.transform.SetParent(induk, false);
            Undo.RegisterCreatedObjectUndo(grupKendaraan, "Kendaraan");
            var modelHatch = MuatModel(folderModel + "/Mobil_Hatchback.obj");
            var modelMpv = MuatModel(folderModel + "/Mobil_MPV.obj");
            var modelMotor = MuatModel(folderModel + "/Motor_Sport.obj");
            foreach (var kv in penanda.Where(k => k.Key.StartsWith("Penanda_Mobil_")).OrderBy(k => k.Key))
            {
                var bag = kv.Key.Split('_');              // Penanda_Mobil_01_H_Putih
                if (bag.Length < 5) continue;
                Vector3 arahPos;
                if (!penanda.TryGetValue("Penanda_MobilArah_" + bag[2], out arahPos)) continue;
                var model = bag[3] == "M" ? modelMpv : modelHatch;
                if (!model) continue;
                var mobil = BuatMobil(model, "Mobil_" + bag[2], bag[3] == "M" ? "MPV" : "Hatchback", bag[4], folderModel, folderRoot, grupKendaraan.transform);
                Pose(mobil.transform, kv.Value, arahPos);
                hasil.mobil.Add(mobil);
                nMobil++;
            }
            foreach (var kv in penanda.Where(k => k.Key.StartsWith("Penanda_Motor_")).OrderBy(k => k.Key))
            {
                var bag = kv.Key.Split('_');              // Penanda_Motor_10_Hitam
                if (bag.Length < 4 || !modelMotor) continue;
                Vector3 arahPos;
                if (!penanda.TryGetValue("Penanda_MotorArah_" + bag[2], out arahPos)) continue;
                var motor = BuatMotor(modelMotor, "Motor_" + bag[2], bag[3], folderModel, folderRoot, grupKendaraan.transform);
                if (!motor) continue;
                Pose(motor.transform, kv.Value, arahPos);
                hasil.motor.Add(motor);
                nMotor++;
            }

            hasil.root = root; hasil.grupLampu = grupLampu; hasil.grupKendaraan = grupKendaraan;
            hasil.penanda = penanda; hasil.pintu = pintuMap; hasil.lampu = lampuMap;
            hasil.folderModel = folderModel; hasil.folderRoot = folderRoot;
            hasil.nCol = nCol; hasil.nSaklar = nSaklar; hasil.nKeran = nKeran; hasil.nProyektor = nProyektor; hasil.nKursi = nKursi;
            hasil.nMobil = nMobil; hasil.nMotor = nMotor;
            return hasil;
        }

        /// Pintu engsel/geser: daun bernama "Pintu..." + penanda "Engsel_<nama>" / "Geser_<nama>" -> pivot + PintuInteraktif.
        public static Dictionary<string, PintuInteraktif> PasangPintu(Dictionary<string, Transform> objek, Dictionary<string, Vector3> penanda)
        {
            var pintuMap = new Dictionary<string, PintuInteraktif>();
            foreach (var daun in objek.Values.Where(t => t && t.name.StartsWith("Pintu")).ToList())
            {
                string n = daun.name;
                bool engsel = penanda.ContainsKey("Engsel_" + n), geser = penanda.ContainsKey("Geser_" + n);
                if (!engsel && !geser) continue;
                Vector3 pusat = Pusat(daun.gameObject);
                var pivot = new GameObject(n + "_Pivot");
                pivot.transform.SetParent(daun.parent, false);
                pivot.transform.position = engsel ? new Vector3(penanda["Engsel_" + n].x, pusat.y, penanda["Engsel_" + n].z) : pusat;
                daun.SetParent(pivot.transform, true);
                BukanStatic(pivot);
                var p = pivot.AddComponent<PintuInteraktif>();
                if (geser)
                {
                    p.jenis = PintuInteraktif.Jenis.Geser;
                    Vector3 d = penanda["Geser_" + n] - pusat; d.y = 0f;
                    p.offsetGeser = pivot.transform.parent ? pivot.transform.parent.InverseTransformVector(d) : d;
                    p.kecepatan = 4f;
                }
                else if (n.Contains("Bilik")) p.sudutBuka = 90f;
                pintuMap[n] = p;
            }
            foreach (var kv in pintuMap)
            {
                if (!kv.Key.EndsWith("_A")) continue;
                PintuInteraktif b;
                if (pintuMap.TryGetValue(kv.Key.Substring(0, kv.Key.Length - 2) + "_B", out b))
                { kv.Value.pasangan = b; b.pasangan = kv.Value; }
            }
            return pintuMap;
        }

        [MenuItem("Gedung E & F ITK/Siapkan Scene (model + pemain + pintu + item)", priority = 0)]
        public static void Siapkan()
        {
            foreach (var nama in new[] { NAMA_ROOT, "Pemain", "Lampu_Interior", "PengaturLampu", "Probe_Atrium", "Kendaraan" })
            {
                var lama = GameObject.Find(nama);
                if (lama) Undo.DestroyObjectImmediate(lama);
            }
            var h = BangunInti(null);
            if (h == null) return;
            var root = h.root; var penanda = h.penanda; var lampuMap = h.lampu; var pintuMap = h.pintu;
            int nCol = h.nCol, nSaklar = h.nSaklar, nKeran = h.nKeran, nProyektor = h.nProyektor, nKursi = h.nKursi, nMobil = h.nMobil, nMotor = h.nMotor;

            // 6) matahari, ambient, reflection probe
            var matahari = CariObjek.Semua<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (!matahari)
            {
                var go = new GameObject("Matahari");
                matahari = go.AddComponent<Light>(); matahari.type = LightType.Directional;
                Undo.RegisterCreatedObjectUndo(go, "Matahari");
            }
            matahari.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            matahari.intensity = 1.15f; matahari.color = new Color(1f, 0.96f, 0.9f);
            matahari.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.83f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.66f, 0.64f);
            RenderSettings.ambientGroundColor = new Color(0.48f, 0.46f, 0.43f);
            var grupProbe = new GameObject("Probe_Atrium");
            Undo.RegisterCreatedObjectUndo(grupProbe, "Probe");
            foreach (var kv in penanda.Where(k => k.Key.StartsWith("Penanda_Atrium")))
            {
                var go = new GameObject(kv.Key.Replace("Penanda_", "Probe_"));
                go.transform.SetParent(grupProbe.transform, false);
                go.transform.position = kv.Value;
                var rp = go.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Realtime;
                rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                rp.size = new Vector3(32f, 16f, 52f);
            }

            var pengatur = new GameObject("PengaturLampu").AddComponent<PengaturLampu>();
            pengatur.lampu = lampuMap.Values.ToList();
            var matLampu = new HashSet<Material>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m && (m.name.StartsWith("Lampu") || m.name.StartsWith("Exit_Hijau"))) matLampu.Add(m);
            pengatur.materialLampu = matLampu.ToList();
            Undo.RegisterCreatedObjectUndo(pengatur.gameObject, "PengaturLampu");

            // 7) pemain FPS + tur kamera
            foreach (var cam in CariObjek.Semua<Camera>())
                if (cam.CompareTag("MainCamera")) Undo.DestroyObjectImmediate(cam.gameObject);
            var pemain = new GameObject("Pemain");
            Undo.RegisterCreatedObjectUndo(pemain, "Pemain");
            var cc = pemain.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.28f; cc.center = new Vector3(0f, 0.875f, 0f);
            cc.stepOffset = 0.4f; cc.slopeLimit = 50f; cc.skinWidth = 0.03f;
            var camGo = new GameObject("Kamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pemain.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var kamera = camGo.AddComponent<Camera>();
            kamera.nearClipPlane = 0.08f; kamera.farClipPlane = 900f; kamera.fieldOfView = 65f;
            camGo.AddComponent<AudioListener>();
            Vector3 spawn = penanda.ContainsKey("Penanda_Spawn") ? penanda["Penanda_Spawn"] : new Vector3(25f, 0.1f, 18f);
            Vector3 lihat = penanda.ContainsKey("Penanda_SpawnLihat") ? penanda["Penanda_SpawnLihat"] : Vector3.zero;
            pemain.transform.position = spawn + Vector3.up * 0.05f;
            Vector3 arah = lihat - spawn; arah.y = 0f;
            if (arah.sqrMagnitude > 0.01f) pemain.transform.rotation = Quaternion.LookRotation(arah);
            var fps = pemain.AddComponent<PemainFPS>(); fps.kamera = kamera;
            var tur = pemain.AddComponent<TurKamera>(); tur.kamera = kamera;
            var titik = new List<Vector3>(); var lihatT = new List<Vector3>();
            for (int i = 1; i < 100; i++)
            {
                string k = i.ToString("00");
                if (!penanda.ContainsKey("Penanda_Tur_" + k)) break;
                titik.Add(penanda["Penanda_Tur_" + k]);
                lihatT.Add(penanda.ContainsKey("Penanda_Lihat_" + k) ? penanda["Penanda_Lihat_" + k] : penanda["Penanda_Tur_" + k] + Vector3.forward);
            }
            tur.titik = titik.ToArray(); tur.lihat = lihatT.ToArray();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = pemain;
            Debug.Log(string.Format("[Gedung EF] Siap: {0} collider, {1} pintu, {2} saklar, {3} keran/dispenser, {4} proyektor, {5} kelompok kursi, {6} lampu, {7} titik tur, {8} mobil, {9} motor (bisa dinaiki). Tekan Play.",
                nCol, pintuMap.Count, nSaklar, nKeran, nProyektor, nKursi, lampuMap.Count, titik.Count, nMobil, nMotor));
        }

        [MenuItem("Gedung E & F ITK/Mainkan tur kamera saat Play", priority = 20)]
        public static void TurOtomatis()
        {
            var t = CariObjek.Semua<TurKamera>().FirstOrDefault();
            if (!t) { EditorUtility.DisplayDialog("Gedung E & F ITK", "Jalankan 'Siapkan Scene' dulu.", "OK"); return; }
            Undo.RecordObject(t, "Tur otomatis");
            t.mulaiOtomatis = !t.mulaiOtomatis;
            Debug.Log("[Gedung EF] Tur otomatis saat Play: " + (t.mulaiOtomatis ? "AKTIF" : "mati"));
        }

        // ------------------------------------------------------------------ kendaraan
        public static readonly Dictionary<string, Color> WarnaCat = new Dictionary<string, Color>
        {
            { "Putih", new Color(0.92f, 0.92f, 0.91f) }, { "Silver", new Color(0.60f, 0.62f, 0.65f) },
            { "Hitam", new Color(0.035f, 0.035f, 0.04f) }, { "Merah", new Color(0.55f, 0.04f, 0.04f) },
            { "Biru", new Color(0.08f, 0.18f, 0.48f) }, { "AbuGelap", new Color(0.22f, 0.23f, 0.25f) },
        };

        public static GameObject MuatModel(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("[Gedung EF] Model tidak ada: " + path); return null; }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        public static void Pose(Transform t, Vector3 pos, Vector3 arah)
        {
            Vector3 d = arah - pos; d.y = 0f;
            t.position = pos;
            if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d);
        }

        public static Material VarianCat(string dasar, string warna, string folderModel, string folderRoot)
        {
            GedungEMaterialFix.Info info;
            if (!GedungEMaterialFix.Tabel.TryGetValue(dasar, out info)) return null;
            Color c;
            if (!WarnaCat.TryGetValue(warna, out c)) c = info.warna;
            info.warna = c;
            string folderGen = folderRoot + "/Generated";
            if (!AssetDatabase.IsValidFolder(folderGen)) AssetDatabase.CreateFolder(folderRoot, "Generated");
            string p = folderGen + "/" + dasar + "_" + warna + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("HDRP/Lit");
                m = new Material(sh) { name = dasar + "_" + warna };
                AssetDatabase.CreateAsset(m, p);
            }
            GedungEMaterialFix.Terapkan(m, info, null);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void GantiMaterial(GameObject g, string awalanNama, Material baru)
        {
            if (!baru) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials; bool ubah = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && mats[i].name.StartsWith(awalanNama)) { mats[i] = baru; ubah = true; }
                if (ubah) r.sharedMaterials = mats;
            }
        }

        static GameObject BuatMobil(GameObject model, string nama, string tipe, string warna, string folderModel, string folderRoot, Transform induk)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (PrefabUtility.IsPartOfPrefabInstance(inst)) PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = nama;
            inst.transform.SetParent(induk, false);
            inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity;
            GantiMaterial(inst, "Cat_Mobil", VarianCat("Cat_Mobil", warna, folderModel, folderRoot));
            Bounds b = BatasDunia(inst);
            var bc = inst.AddComponent<BoxCollider>();
            bc.center = b.center; bc.size = b.size;
            var mp = inst.AddComponent<MobilParkir>();
            mp.tipe = tipe; mp.warna = warna; mp.panjang = b.size.z;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            return inst;
        }

        static GameObject BuatMotor(GameObject model, string nama, string warna, string folderModel, string folderRoot, Transform induk)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (PrefabUtility.IsPartOfPrefabInstance(inst)) PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity;
            var pen = new Dictionary<string, Vector3>();
            var bagian = new Dictionary<string, Transform>();
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t == inst.transform || t.name.Contains("__")) continue;
                if (t.name.StartsWith("Penanda_")) pen[t.name] = Pusat(t.gameObject);
                else if (!bagian.ContainsKey(t.name)) bagian[t.name] = t;
            }
            string[] wajib = { "Penanda_KemudiAtas", "Penanda_KemudiBawah", "Penanda_RodaDepan", "Penanda_RodaBelakang", "Penanda_Standar", "Penanda_StandarKaki", "Penanda_Duduk", "Penanda_LampuDepan" };
            foreach (var w in wajib) if (!pen.ContainsKey(w)) { Debug.LogError("[Gedung EF] Penanda motor hilang: " + w); Object.DestroyImmediate(inst); return null; }

            var root = new GameObject(nama);
            root.transform.SetParent(induk, false);
            var visual = new GameObject("Visual").transform; visual.SetParent(root.transform, false);
            System.Func<string, Transform> ambil = n => bagian.ContainsKey(n) ? bagian[n] : null;
            var badan = ambil("Motor_Badan"); if (badan) badan.SetParent(visual, true);
            Vector3 H = pen["Penanda_KemudiAtas"], A = pen["Penanda_KemudiBawah"];
            var pk = new GameObject("Pivot_Kemudi").transform; pk.SetParent(visual, false);
            pk.position = H; pk.rotation = Quaternion.FromToRotation(Vector3.up, (H - A).normalized);
            var kemudi = ambil("Motor_Kemudi"); if (kemudi) kemudi.SetParent(pk, true);
            var prd = new GameObject("Pivot_RodaDepan").transform; prd.SetParent(pk, true);
            prd.position = pen["Penanda_RodaDepan"]; prd.rotation = Quaternion.identity;
            var rd = ambil("Motor_RodaDepan"); if (rd) rd.SetParent(prd, true);
            var prb = new GameObject("Pivot_RodaBelakang").transform; prb.SetParent(visual, false);
            prb.position = pen["Penanda_RodaBelakang"];
            var rbk = ambil("Motor_RodaBelakang"); if (rbk) rbk.SetParent(prb, true);
            var ps = new GameObject("Pivot_Standar").transform; ps.SetParent(visual, false);
            ps.position = pen["Penanda_Standar"];
            var st = ambil("Motor_Standar"); if (st) st.SetParent(ps, true);
            var duduk = new GameObject("Titik_Duduk").transform; duduk.SetParent(visual, false);
            duduk.position = pen["Penanda_Duduk"];
            var lampuGo = new GameObject("Lampu_Depan"); lampuGo.transform.SetParent(visual, false);
            lampuGo.transform.position = pen["Penanda_LampuDepan"]; lampuGo.transform.rotation = Quaternion.Euler(9f, 0f, 0f);
            var lampu = lampuGo.AddComponent<Light>();
            lampu.type = LightType.Spot; lampu.range = 28f; lampu.spotAngle = 55f; lampu.intensity = 2.4f;
            lampu.color = new Color(1f, 0.97f, 0.9f); lampu.shadows = LightShadows.None; lampu.enabled = false;
            Object.DestroyImmediate(inst);

            GantiMaterial(root, "Cat_Motor", VarianCat("Cat_Motor", warna, folderModel, folderRoot));
            Vector3 fD = pen["Penanda_RodaDepan"], fB = pen["Penanda_RodaBelakang"];
            var body = root.AddComponent<Rigidbody>(); body.isKinematic = true; body.mass = 190f;
            var sd = root.AddComponent<SphereCollider>(); sd.center = fD; sd.radius = fD.y;
            var sb = root.AddComponent<SphereCollider>(); sb.center = fB; sb.radius = fB.y;
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.86f, (fD.z + fB.z) / 2f); bc.size = new Vector3(0.46f, 0.52f, Mathf.Abs(fD.z - fB.z) + 0.45f);
            var mk = root.AddComponent<MotorKendaraan>();
            mk.visual = visual; mk.kemudi = pk; mk.rodaDepan = prd; mk.rodaBelakang = prb; mk.standar = ps; mk.titikDuduk = duduk;
            mk.lampuDepan = lampu;
            mk.kakiStandarLokal = ps.InverseTransformPoint(pen["Penanda_StandarKaki"]);
            mk.jariRodaDepan = fD.y; mk.jariRodaBelakang = fB.y; mk.jarakSumbu = Mathf.Abs(fD.z - fB.z);
            mk.panjang = BatasDunia(root).size.z;
            BukanStatic(root);
            return root;
        }

        public static Bounds BatasDunia(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        public static Material BuatMaterial(string nama, string folderModel, string folderRoot)
        {
            GedungEMaterialFix.Info info;
            if (!GedungEMaterialFix.Tabel.TryGetValue(nama, out info)) return null;
            string folderGen = folderRoot + "/Generated";
            if (!AssetDatabase.IsValidFolder(folderGen)) AssetDatabase.CreateFolder(folderRoot, "Generated");
            string p = folderGen + "/" + nama + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("HDRP/Lit");
                m = new Material(sh) { name = nama };
                AssetDatabase.CreateAsset(m, p);
            }
            Texture tex = string.IsNullOrEmpty(info.tekstur) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(folderModel + "/" + info.tekstur);
            GedungEMaterialFix.Terapkan(m, info, tex);
            if (info.emisi && tex && m.HasProperty("_EmissionMap"))
            {
                m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", Color.white * 0.9f);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void BukanStatic(GameObject g)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        public static string CariModel()
        {
            var paths = AssetDatabase.FindAssets("GedungEF_ITK").Select(AssetDatabase.GUIDToAssetPath).ToList();
            return paths.FirstOrDefault(p => p.EndsWith("GedungEF_ITK.obj")) ?? paths.FirstOrDefault(p => p.EndsWith("GedungEF_ITK.glb"));
        }

        public static Vector3 Pusat(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return g.transform.position;
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }
    }
}
