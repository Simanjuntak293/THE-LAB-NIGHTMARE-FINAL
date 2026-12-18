// Gedung E & F ITK - menu "Gedung E & F ITK > Mode Horor (The Lab Nightmare)..."
// Memasang Gedung E & F + parkiran ke SCENE GAME KAMU (tanpa pemain/kamera/matahari tambahan), lalu menambahkan:
//   - satpam berpatroli (script SatpamAI milikmu + SatpamGerakHalus agar luwes) di tiap lantai & parkiran
//   - loker untuk bersembunyi (script HidingLocker milikmu + animasi pintu)
//   - pistol di pos satpam (ItemSenjataEnding), mobil parkir (MobilEnding), bangku panjang lobi (KursiEnding)
//   - NavMesh, pintu kelas yang bisa dibuka satpam & pemain, lampu gedung mati (suasana horor)
//   - pintu teleport "Pergi ke ITK" (TeleportDoor) diarahkan ke depan Gedung E
// Pengaturan UI (panel ending, teks prompt, suara) DISALIN dari objek sejenis yang sudah ada di scene kamu,
// jadi tidak perlu menyambung ulang satu per satu. Script game kamu tidak diubah dan tidak dirujuk langsung
// (dicari lewat nama), sehingga folder ini tetap bisa dikompilasi di proyek lain.
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace GedungE.EditorTools
{
    public class GedungEFHoror : EditorWindow
    {
        const string NAMA = "GedungEF_ITK_Horor";

        [System.Serializable] public class Titik { public string nama; public Vector3 pos; public float yaw; public string gedung; public int lantai; }
        [System.Serializable] public class Rute { public string nama; public string gedung; public int lantai; public Vector3[] titik; }
        [System.Serializable] public class Tata { public Titik[] loker; public Rute[] rute; public Titik[] bangku; public Titik posSatpam; public Titik spawn; }

        bool posisiOtomatis = true; Vector3 posisi;
        readonly Dictionary<string, bool> pakaiRute = new Dictionary<string, bool>();
        GameObject modelSatpamSendiri;
        bool pasangLoker = true, pasangSenjata = true, pasangMobil = true, pasangBangku = true, lampuMati = true, arahkanTeleport = true;
        Tata tata; Vector2 gulir;

        static readonly string[] SCRIPT_GAME = { "SatpamAI", "HidingLocker", "ItemSenjataEnding", "MobilEnding", "KursiEnding", "TeleportDoor" };

        [MenuItem("Gedung E & F ITK/Mode Horor (The Lab Nightmare)...", priority = 5)]
        static void Buka() { GetWindow<GedungEFHoror>("Mode Horor Gedung E&F").minSize = new Vector2(420, 560); }

        void OnEnable() { tata = BacaTata(); }

        // ------------------------------------------------------------------ GUI
        void OnGUI()
        {
            gulir = EditorGUILayout.BeginScrollView(gulir);
            EditorGUILayout.HelpBox("1) Buka scene game kamu (mis. Assets/Scenes/game.unity).\n2) Atur pilihan di bawah, klik PASANG.\n" +
                                    "Gedung E & F ditaruh di area kosong di samping map kamu. Pemain, kamera, matahari & Canvas kamu tidak disentuh.\n" +
                                    "Batalkan semuanya kapan saja dengan Ctrl+Z.", MessageType.Info);
            if (tata == null)
            {
                EditorGUILayout.HelpBox("TataLetakHoror.json tidak ditemukan di folder Model. Salin ulang folder GedungEF_ITK.", MessageType.Error);
                EditorGUILayout.EndScrollView(); return;
            }
            EditorGUILayout.LabelField("Script game yang terdeteksi", EditorStyles.boldLabel);
            foreach (var n in SCRIPT_GAME)
                EditorGUILayout.LabelField("   " + (CariTipe(n) != null ? "✔ " : "✖ (tidak ada, fitur dilewati) ") + n);

            GUILayout.Space(6);
            EditorGUILayout.LabelField("Posisi gedung", EditorStyles.boldLabel);
            posisiOtomatis = EditorGUILayout.ToggleLeft("Otomatis (di luar area map kamu, tidak menimpa apa pun)", posisiOtomatis);
            using (new EditorGUI.DisabledScope(posisiOtomatis)) posisi = EditorGUILayout.Vector3Field("Posisi", posisi);

            GUILayout.Space(6);
            EditorGUILayout.LabelField("Satpam patroli", EditorStyles.boldLabel);
            foreach (var r in tata.rute)
            {
                if (!pakaiRute.ContainsKey(r.nama)) pakaiRute[r.nama] = true;
                pakaiRute[r.nama] = EditorGUILayout.ToggleLeft("   " + LabelRute(r), pakaiRute[r.nama]);
            }
            modelSatpamSendiri = (GameObject)EditorGUILayout.ObjectField(new GUIContent("Model satpam sendiri (opsional)",
                "Kosongkan = pakai model satpam PDH dari paket ini. Boleh diisi prefab satpam kamu (mis. Bodyguard)."), modelSatpamSendiri, typeof(GameObject), false);

            GUILayout.Space(6);
            EditorGUILayout.LabelField("Isi lainnya", EditorStyles.boldLabel);
            pasangLoker = EditorGUILayout.ToggleLeft("   Loker untuk bersembunyi (" + tata.loker.Length + " buah, di dalam kelas dekat pintu)", pasangLoker);
            pasangSenjata = EditorGUILayout.ToggleLeft("   Pistol di pos satpam -> DARK ENDING", pasangSenjata);
            pasangMobil = EditorGUILayout.ToggleLeft("   Satu mobil di parkiran -> BAD ENDING kecelakaan", pasangMobil);
            pasangBangku = EditorGUILayout.ToggleLeft("   Bangku panjang di lobi Gedung E & F -> BAD ENDING", pasangBangku);
            lampuMati = EditorGUILayout.ToggleLeft("   Lampu gedung mati di awal (nyalakan lewat saklar)", lampuMati);
            arahkanTeleport = EditorGUILayout.ToggleLeft("   Pintu 'Pergi ke ITK' (TeleportDoor) diarahkan ke Gedung E & F", arahkanTeleport);

            GUILayout.Space(10);
            if (GUILayout.Button("PASANG GEDUNG E & F (MODE HOROR)", GUILayout.Height(34))) Pasang();
            GUILayout.Space(4);
            if (GUILayout.Button("Bake ulang NavMesh Gedung E & F")) { var root = GameObject.Find(NAMA); if (root) BakeNavMesh(root); else Debug.LogWarning("[Gedung EF] Belum dipasang."); }
            if (GUILayout.Button("Hapus Gedung E & F dari scene ini"))
            {
                var root = GameObject.Find(NAMA);
                if (root && EditorUtility.DisplayDialog("Mode Horor", "Hapus " + NAMA + " dari scene? (bisa Ctrl+Z)", "Hapus", "Batal"))
                { Undo.DestroyObjectImmediate(root); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); }
            }
            EditorGUILayout.EndScrollView();
        }

        static string LabelRute(Rute r)
        {
            if (r.gedung == "E" || r.gedung == "F") return "Gedung " + r.gedung + " lantai " + r.lantai;
            return "Halaman parkir + pos satpam";
        }

        // ------------------------------------------------------------------ alat bantu
        static System.Type CariTipe(string nama)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(nama);
                if (t != null) return t;
            }
            return null;
        }

        static Tata BacaTata()
        {
            string obj = GedungESetup.CariModel();
            if (obj == null) return null;
            var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(System.IO.Path.GetDirectoryName(obj).Replace('\\', '/') + "/TataLetakHoror.json");
            return ta ? JsonUtility.FromJson<Tata>(ta.text) : null;
        }

        /// komponen contoh (yang sudah ada di scene kamu, di luar Gedung E & F) untuk disalin pengaturannya
        static Component Contoh(System.Type t, Transform kecuali)
        {
            if (t == null) return null;
            foreach (var o in CariObjek.Semua(t, true))
            {
                var c = o as Component;
                if (c && (!kecuali || !c.transform.IsChildOf(kecuali))) return c;
            }
            return null;
        }

        static Component TambahDariContoh(GameObject g, System.Type t, Component contoh)
        {
            if (t == null) return null;
            var c = g.AddComponent(t);
            if (contoh) EditorUtility.CopySerialized(contoh, c);
            return c;
        }

        static void AturRef(Component c, string field, Object nilai)
        {
            if (!c) return;
            var so = new SerializedObject(c); var p = so.FindProperty(field);
            if (p != null) { p.objectReferenceValue = nilai; so.ApplyModifiedPropertiesWithoutUndo(); }
            else Debug.LogWarning("[Gedung EF] Field '" + field + "' tidak ada di " + c.GetType().Name);
        }

        static void AturAngka(Component c, string field, float nilai)
        {
            if (!c) return;
            var so = new SerializedObject(c); var p = so.FindProperty(field);
            if (p != null) { p.floatValue = nilai; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static float BacaAngka(Component c, string field, float awal)
        {
            if (!c) return awal;
            var p = new SerializedObject(c).FindProperty(field);
            return p != null ? p.floatValue : awal;
        }

        static GameObject Taruh(GameObject model, Transform induk, string nama, Vector3 pos, float yaw, out Dictionary<string, Vector3> pen)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (PrefabUtility.IsPartOfPrefabInstance(g)) PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            g.name = nama;
            g.transform.SetParent(induk, false);
            g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            pen = new Dictionary<string, Vector3>(); var hapus = new List<GameObject>();
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t == g.transform) continue;
                if (t.name.StartsWith("Penanda_") || t.name.StartsWith("Engsel_")) { pen[t.name] = GedungESetup.Pusat(t.gameObject); hapus.Add(t.gameObject); }
            }
            foreach (var x in hapus) Object.DestroyImmediate(x);
            return g;
        }

        static GameObject Grup(string nama, Transform induk)
        {
            var g = new GameObject(nama); g.transform.SetParent(induk, false); return g;
        }

        static Bounds BatasLokal(GameObject g)
        {
            var b = new Bounds(); bool ada = false;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var q = g.transform.InverseTransformPoint(r.transform.TransformPoint(p));
                    if (!ada) { b = new Bounds(q, Vector3.zero); ada = true; } else b.Encapsulate(q);
                }
            }
            return b;
        }

        static void ColliderKotak(GameObject g, float perbesar = 1f, float minimal = 0f)
        {
            var b = BatasLokal(g);
            var bc = g.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = Vector3.Max(b.size * perbesar, Vector3.one * minimal);
        }

        static void ColliderMesh(GameObject g)
        {
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }

        static Material MaterialGenerated(string nama, string folderRoot, System.Func<Material> buat)
        {
            string folderGen = folderRoot + "/Generated";
            if (!AssetDatabase.IsValidFolder(folderGen)) AssetDatabase.CreateFolder(folderRoot, "Generated");
            string p = folderGen + "/" + nama + ".mat";
            var lama = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (lama) AssetDatabase.DeleteAsset(p);
            var m = buat(); if (!m) return null;
            m.name = nama; AssetDatabase.CreateAsset(m, p);
            return m;
        }

        static void GantiMaterialPersis(GameObject akar, string nama, Material baru)
        {
            if (!baru) return;
            foreach (var r in akar.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials; bool ubah = false;
                for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name == nama) { ms[i] = baru; ubah = true; }
                if (ubah) r.sharedMaterials = ms;
            }
        }

        // ------------------------------------------------------------------ PASANG
        void Pasang()
        {
            tata = BacaTata();
            if (tata == null) { EditorUtility.DisplayDialog("Mode Horor", "TataLetakHoror.json tidak ditemukan.", "OK"); return; }
            string objPath = GedungESetup.CariModel();
            string folderModel = System.IO.Path.GetDirectoryName(objPath).Replace('\\', '/');
            string folderRoot = System.IO.Path.GetDirectoryName(folderModel).Replace('\\', '/');
            var tipe = SCRIPT_GAME.ToDictionary(n => n, n => CariTipe(n));

            Undo.IncrementCurrentGroup(); int grup = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Pasang Gedung E & F (Mode Horor)");
            var lama = GameObject.Find(NAMA);
            if (lama) Undo.DestroyObjectImmediate(lama);

            // posisi otomatis: di samping semua benda yang sudah ada di scene
            if (posisiOtomatis)
            {
                Bounds b = new Bounds(); bool ada = false;
                foreach (var r in CariObjek.Semua<Renderer>())
                {
                    if (r.bounds.size.magnitude > 3000f || r is ParticleSystemRenderer) continue;
                    if (!ada) { b = r.bounds; ada = true; } else b.Encapsulate(r.bounds);
                }
                posisi = ada ? new Vector3(Mathf.Ceil(b.max.x + 90f), 0f, Mathf.Round(b.center.z - 20f)) : Vector3.zero;
            }

            // contoh komponen dari game kamu (diambil SEBELUM gedung dibuat)
            var contoh = SCRIPT_GAME.ToDictionary(n => n, n => Contoh(tipe[n], null));

            var root = new GameObject(NAMA);
            Undo.RegisterCreatedObjectUndo(root, "Mode Horor");
            EditorUtility.DisplayProgressBar("Mode Horor", "Membangun gedung, pintu, lampu, kendaraan...", 0.1f);
            try
            {
                var h = GedungESetup.BangunInti(root.transform);
                if (h == null) { Object.DestroyImmediate(root); return; }

                // motor hanya pajangan di mode horor (pemain kamu yang dipakai, bukan PemainFPS)
                foreach (var m in h.motor) { var mk = m.GetComponent<MotorKendaraan>(); if (mk) Object.DestroyImmediate(mk); }
                if (lampuMati)
                {
                    foreach (var it in h.saklar) it.aktif = false;
                    foreach (var l in h.lampu.Values) l.enabled = false;
                    GedungEMaterialFix.Info info;
                    if (GedungEMaterialFix.Tabel.TryGetValue("Lampu", out info))
                    {
                        info.emisi = false; info.warna = new Color(0.82f, 0.82f, 0.8f);
                        var mati = MaterialGenerated("Lampu_Mati", folderRoot, () =>
                        {
                            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("HDRP/Lit");
                            var mm = new Material(sh); GedungEMaterialFix.Terapkan(mm, info, null); return mm;
                        });
                        GantiMaterialPersis(h.root, "Lampu", mati);
                    }
                }
                root.AddComponent<InteraksiGedungEF>();
                root.AddComponent<SatpamTerdekat>();

                var grupHoror = Grup("Horor", root.transform);
                var mLoker = GedungESetup.MuatModel(folderModel + "/Loker.obj");
                var mPistol = GedungESetup.MuatModel(folderModel + "/Pistol.obj");
                var mBangku = GedungESetup.MuatModel(folderModel + "/BangkuPanjang.obj");
                var mPos = GedungESetup.MuatModel(folderModel + "/PosSatpam.obj");
                var mSatpam = modelSatpamSendiri ? modelSatpamSendiri : GedungESetup.MuatModel(folderModel + "/Satpam.obj");
                int nLoker = 0, nSatpam = 0, nBangku = 0; bool adaPistol = false; string mobilEnding = "-";

                // ---- pos satpam (+ pintu beranimasi, lampu neon berkedip, monitor CCTV menyala)
                Dictionary<string, Vector3> pen;
                if (mPos && tata.posSatpam != null)
                {
                    var pos = Taruh(mPos, grupHoror.transform, "Pos_Satpam", tata.posSatpam.pos, tata.posSatpam.yaw, out pen);
                    ColliderMesh(pos);
                    var objek = new Dictionary<string, Transform>();
                    foreach (var t in pos.GetComponentsInChildren<Transform>(true)) if (!objek.ContainsKey(t.name)) objek[t.name] = t;
                    GedungESetup.PasangPintu(objek, pen);
                    Vector3 pl;
                    if (pen.TryGetValue("Penanda_LampuPos", out pl))
                    {
                        var lg = new GameObject("Lampu_Neon"); lg.transform.SetParent(pos.transform, false); lg.transform.position = pl;
                        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 5.5f; l.intensity = 1.1f;
                        l.color = new Color(0.86f, 0.95f, 1f); l.shadows = LightShadows.Soft;
                        lg.AddComponent<LampuBerkedip>().intensitasNormal = 1.1f;
                    }
                    var rCctv = pos.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).FirstOrDefault(m => m && m.name == "Layar_CCTV");
                    if (rCctv)
                    {
                        var nyala = MaterialGenerated("Layar_CCTV_Nyala", folderRoot, () =>
                        {
                            var mm = new Material(rCctv);
                            Texture tx = mm.HasProperty("_BaseMap") ? mm.GetTexture("_BaseMap") : mm.mainTexture;
                            mm.EnableKeyword("_EMISSION");
                            if (mm.HasProperty("_EmissionMap")) mm.SetTexture("_EmissionMap", tx);
                            if (mm.HasProperty("_EmissionColor")) mm.SetColor("_EmissionColor", Color.white * 0.85f);
                            mm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                            return mm;
                        });
                        GantiMaterialPersis(pos, "Layar_CCTV", nyala);
                    }
                    // ---- pistol di meja jaga -> ItemSenjataEnding
                    Vector3 ps;
                    if (pasangSenjata && mPistol && tipe["ItemSenjataEnding"] != null && pen.TryGetValue("Penanda_Senjata", out ps))
                    {
                        var pis = Taruh(mPistol, pos.transform, "Pistol_Satpam", ps + Vector3.up * 0.016f, 0f, out pen);
                        pis.transform.rotation = Quaternion.Euler(0f, tata.posSatpam.yaw + 70f, 90f);
                        ColliderKotak(pis, 1.8f, 0.12f);
                        TambahDariContoh(pis, tipe["ItemSenjataEnding"], contoh["ItemSenjataEnding"]);
                        adaPistol = true;
                    }
                }

                // ---- loker (HidingLocker milikmu + LokerAnimasi)
                if (pasangLoker && mLoker && tipe["HidingLocker"] != null)
                {
                    var grupLoker = Grup("Loker", grupHoror.transform);
                    foreach (var lk in tata.loker)
                    {
                        var g = Taruh(mLoker, grupLoker.transform, lk.nama, lk.pos, lk.yaw, out pen);
                        var daun = g.transform.Find("Loker_Pintu");
                        var pivot = new GameObject("Pivot_Pintu").transform; pivot.SetParent(g.transform, false);
                        Vector3 eng; if (pen.TryGetValue("Engsel_Loker", out eng)) pivot.position = eng;
                        if (daun) daun.SetParent(pivot, true);
                        var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.95f, 0f); bc.size = new Vector3(0.5f, 1.9f, 0.5f);
                        var keluar = new GameObject("Titik_Keluar").transform; keluar.SetParent(g.transform, false);
                        Vector3 kp; keluar.position = pen.TryGetValue("Penanda_KeluarLoker", out kp) ? new Vector3(kp.x, lk.pos.y + 1.15f, kp.z) : g.transform.position + g.transform.forward * 0.8f + Vector3.up * 1.15f;
                        keluar.rotation = g.transform.rotation;
                        var hl = TambahDariContoh(g, tipe["HidingLocker"], contoh["HidingLocker"]);
                        AturRef(hl, "exitPoint", keluar);
                        g.AddComponent<LokerAnimasi>().pintu = pivot;
                        nLoker++;
                    }
                }

                // ---- bangku panjang lobi -> KursiEnding
                if (pasangBangku && mBangku && tipe["KursiEnding"] != null)
                    foreach (var bk in tata.bangku)
                    {
                        var g = Taruh(mBangku, grupHoror.transform, bk.nama, bk.pos, bk.yaw, out pen);
                        ColliderKotak(g);
                        var td = new GameObject("Titik_Duduk").transform; td.SetParent(g.transform, false);
                        Vector3 dp; td.position = pen.TryGetValue("Penanda_Duduk", out dp) ? new Vector3(dp.x, bk.pos.y + 1.0f, dp.z) : g.transform.position + Vector3.up;
                        td.rotation = g.transform.rotation;
                        var ke = TambahDariContoh(g, tipe["KursiEnding"], contoh["KursiEnding"]);
                        AturRef(ke, "titikDuduk", td);
                        nBangku++;
                    }

                // ---- satpam + rute patroli
                var tSatpam = tipe["SatpamAI"];
                if (tSatpam != null && mSatpam)
                {
                    var grupSatpam = Grup("Satpam", grupHoror.transform);
                    var grupRute = Grup("Rute_Patroli", grupHoror.transform);
                    foreach (var r in tata.rute)
                    {
                        bool pakai; if (pakaiRute.TryGetValue(r.nama, out pakai) && !pakai) continue;
                        if (r.titik == null || r.titik.Length < 2) continue;
                        var gr = Grup("Rute_" + r.nama, grupRute.transform);
                        var wp = new Transform[r.titik.Length];
                        for (int i = 0; i < r.titik.Length; i++)
                        {
                            wp[i] = new GameObject("Titik_" + (i + 1).ToString("00")).transform;
                            wp[i].SetParent(gr.transform, false); wp[i].position = r.titik[i];
                        }
                        var s = BuatSatpam(mSatpam, grupSatpam.transform, "Satpam_" + r.nama, modelSatpamSendiri != null);
                        Vector3 awal = r.titik[0] - Vector3.up * 0.05f, arah = r.titik[1] - r.titik[0]; arah.y = 0f;
                        s.transform.position = awal;
                        if (arah.sqrMagnitude > 0.01f) s.transform.rotation = Quaternion.LookRotation(arah);
                        var ai = TambahDariContoh(s, tSatpam, contoh["SatpamAI"]);
                        var so = new SerializedObject(ai);
                        var pw = so.FindProperty("waypoints");
                        if (pw != null && pw.isArray)
                        {
                            pw.arraySize = wp.Length;
                            for (int i = 0; i < wp.Length; i++) pw.GetArrayElementAtIndex(i).objectReferenceValue = wp[i];
                        }
                        var pm = so.FindProperty("obstacleMask");
                        if (pm != null && pm.intValue == 0) pm.intValue = 1;            // Default: dinding menghalangi pandangan
                        so.ApplyModifiedPropertiesWithoutUndo();
                        nSatpam++;
                    }
                    // pastikan dinding Gedung E & F ikut menghalangi pandangan satpam (pakai layer yang dipakai obstacleMask kamu)
                    var acuan = contoh["SatpamAI"];
                    if (acuan)
                    {
                        var pm = new SerializedObject(acuan).FindProperty("obstacleMask");
                        int mask = pm != null ? pm.intValue : 1;
                        if (mask != 0 && (mask & 1) == 0)
                        {
                            int layer = 0; while (layer < 32 && (mask & (1 << layer)) == 0) layer++;
                            foreach (var t in h.root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
                            var pos = grupHoror.transform.Find("Pos_Satpam");
                            if (pos) foreach (var t in pos.GetComponentsInChildren<Transform>(true)) if (!t.name.StartsWith("Pistol")) t.gameObject.layer = layer;
                            Debug.Log("[Gedung EF] Dinding Gedung E & F dipindah ke layer '" + LayerMask.LayerToName(layer) + "' agar satpam tidak melihat tembus tembok.");
                        }
                    }
                }

                // ---- spawn + pindahkan seluruh gedung ke posisinya
                var spawn = new GameObject("Spawn_GedungEF").transform; spawn.SetParent(root.transform, false);
                spawn.position = tata.spawn.pos + Vector3.up * 1.0f; spawn.rotation = Quaternion.Euler(0f, tata.spawn.yaw, 0f);
                root.transform.position = posisi;
                Physics.SyncTransforms();

                // ---- catatan cerita (GDD): kertas + NoteInteractable game kamu di ruangan Gedung E & F
                string pesanCatatan; int nCatatan = 0;
                try { nCatatan = CatatanCerita.Pasang(root.transform, out pesanCatatan); }
                catch (System.Exception e) { pesanCatatan = e.Message; Debug.LogWarning("[Gedung EF] Catatan cerita dilewati: " + e.Message); }

                // ---- kunci kelas (keypad + keycard + spawn E101) - script game: Assets/Scripts/Editor/PasangKunciKelas.cs
                string pesanKunci = "tidak dipasang";
                try
                {
                    System.Type tk = null;
                    foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies()) { tk = asm.GetType("PasangKunciKelas"); if (tk != null) break; }
                    var mk = tk != null ? tk.GetMethod("PasangSemua", BindingFlags.Public | BindingFlags.Static) : null;
                    if (mk != null)
                    {
                        var arg = new object[] { root.transform, null };
                        int nk = (int)mk.Invoke(null, arg);
                        pesanKunci = nk + " kelas dikunci";
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("[Gedung EF] Kunci kelas dilewati: " + (e.InnerException ?? e).Message); }

                // ---- toilet, urinal & laptop asli (model unduhan) + intro tertidur - Assets/Scripts/Editor/PasangPerabotAsli.cs
                string pesanPerabot = "tidak dipasang";
                try
                {
                    System.Type tp = null;
                    foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies()) { tp = asm.GetType("PasangPerabotAsli"); if (tp != null) break; }
                    var mp = tp != null ? tp.GetMethod("PasangSemua", BindingFlags.Public | BindingFlags.Static) : null;
                    if (mp != null)
                    {
                        var arg = new object[] { root.transform, null };
                        int np = (int)mp.Invoke(null, arg);
                        pesanPerabot = np + " toilet & urinal asli";
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("[Gedung EF] Perabot asli dilewati: " + (e.InnerException ?? e).Message); }

                // ---- alur cerita: keycard pintu kaca E, keycard Gedung F, kunci motor, motor pemain - Assets/Scripts/Editor/PasangAlurCerita.cs
                string pesanAlur = "tidak dipasang";
                try
                {
                    System.Type ta = null;
                    foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies()) { ta = asm.GetType("PasangAlurCerita"); if (ta != null) break; }
                    var ma = ta != null ? ta.GetMethod("PasangSemua", BindingFlags.Public | BindingFlags.Static) : null;
                    if (ma != null)
                    {
                        var arg = new object[] { root.transform, null };
                        int na = (int)ma.Invoke(null, arg);
                        pesanAlur = na + " item cerita, pintu kaca E & F dikunci, motor pemain";
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("[Gedung EF] Alur cerita dilewati: " + (e.InnerException ?? e).Message); }

                // ---- Lab Terpadu 2 + jeriken bensin - Assets/Scripts/Editor/PasangLabTerpadu2.cs
                string pesanLab = "tidak dipasang";
                try
                {
                    System.Type tl = null;
                    foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies()) { tl = asm.GetType("PasangLabTerpadu2"); if (tl != null) break; }
                    var ml = tl != null ? tl.GetMethod("PasangSemua", BindingFlags.Public | BindingFlags.Static) : null;
                    if (ml != null)
                    {
                        var arg = new object[] { root.transform, null };
                        int nl = (int)ml.Invoke(null, arg);
                        pesanLab = nl > 0 ? "dipasang + jeriken bensin" : (string)arg[1];
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("[Gedung EF] Lab Terpadu 2 dilewati: " + (e.InnerException ?? e).Message); }

                // ---- mobil ending: pilih mobil yang di depannya ada jalan lurus sebelum menabrak (dinding/pembatas)
                if (pasangMobil && tipe["MobilEnding"] != null && h.mobil.Count > 0)
                {
                    GameObject pilih = null; float jarakPilih = -1f;
                    foreach (var m in h.mobil)
                    {
                        var mp = m.GetComponent<MobilParkir>();
                        float pj = mp ? mp.panjang : 4.2f;
                        Vector3 o = m.transform.position + Vector3.up * 0.6f + m.transform.forward * (pj / 2f + 0.05f);
                        RaycastHit hit;
                        if (Physics.Raycast(o, m.transform.forward, out hit, 30f, ~0, QueryTriggerInteraction.Ignore) && hit.distance >= 5f && hit.distance <= 22f && hit.distance > jarakPilih)
                        { pilih = m; jarakPilih = hit.distance; }
                    }
                    if (!pilih) { pilih = h.mobil[0]; jarakPilih = 12f; }
                    var me = TambahDariContoh(pilih, tipe["MobilEnding"], contoh["MobilEnding"]);
                    var sopir = new GameObject("Titik_Sopir").transform; sopir.SetParent(pilih.transform, false);
                    sopir.localPosition = new Vector3(0.37f, 1.0f, -0.1f); sopir.localRotation = Quaternion.identity;
                    AturRef(me, "titikSopir", sopir);
                    AturRef(me, "objekMobil", pilih.transform);
                    float durasi = Mathf.Max(0.5f, BacaAngka(me, "durasiSebelumTabrakan", 1.6f));
                    AturAngka(me, "kecepatanMobil", Mathf.Clamp((jarakPilih - 0.3f) / durasi, 3f, 14f));
                    pilih.name += "_ENDING";
                    mobilEnding = pilih.name + " (" + jarakPilih.ToString("0.0") + " m ke tabrakan)";
                }

                // ---- pintu teleport "Pergi ke ITK"
                int nTeleport = 0;
                if (arahkanTeleport && tipe["TeleportDoor"] != null)
                    foreach (var o in CariObjek.Semua(tipe["TeleportDoor"], true))
                    {
                        var c = o as Component; if (!c || c.transform.IsChildOf(root.transform)) continue;
                        Undo.RecordObject(c, "Teleport ke Gedung EF");
                        AturRef(c, "teleportDestination", spawn); nTeleport++;
                    }

                try { int a, b, c; PerbaikiWarna.Jalankan(true, out a, out b, out c); }
                catch (System.Exception e) { Debug.LogWarning("[Gedung EF] Perbaiki warna dilewati: " + e.Message); }

                EditorUtility.DisplayProgressBar("Mode Horor", "Membuat NavMesh (jalur satpam)...", 0.7f);
                bool nav = BakeNavMesh(root);

                Undo.CollapseUndoOperations(grup);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                Selection.activeGameObject = root;
                string pesan = string.Format("Gedung E & F dipasang di posisi {0}.\n\n{1} satpam patroli, {2} loker, {3} bangku ending, pistol: {4}\nCatatan cerita: " + nCatatan + "\nKunci kelas: " + pesanKunci + "\nPerabot asli: " + pesanPerabot + "\nAlur cerita: " + pesanAlur + "\nLab Terpadu 2: " + pesanLab + "\nMobil ending: {5}\nPintu teleport ITK diarahkan: {6}\nNavMesh: {7}\n\nTekan Ctrl+S untuk menyimpan scene, lalu Play.",
                    posisi, nSatpam, nLoker, nBangku, adaPistol ? "ya" : "tidak", mobilEnding, nTeleport, nav ? "berhasil" : "GAGAL (lihat Console)");
                Debug.Log("[Gedung EF] " + pesan.Replace("\n", " "));
                EditorUtility.DisplayDialog("Mode Horor Gedung E & F", pesan, "OK");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ------------------------------------------------------------------ satpam
        static GameObject BuatSatpam(GameObject model, Transform induk, string nama, bool modelSendiri)
        {
            var s = new GameObject(nama); s.transform.SetParent(induk, false);
            var agent = s.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f; agent.height = 1.8f; agent.speed = 1.25f; agent.acceleration = 5f; agent.angularSpeed = 720f;
            agent.stoppingDistance = 0.2f; agent.autoBraking = true; agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            var cap = s.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0f, 0.9f, 0f); cap.height = 1.8f; cap.radius = 0.28f;
            var rb = s.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var gerak = s.AddComponent<SatpamGerakHalus>();
            var visual = new GameObject("Visual").transform; visual.SetParent(s.transform, false);

            if (modelSendiri)
            {
                var v = (GameObject)PrefabUtility.InstantiatePrefab(model, visual);
                v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity;
                foreach (var c in v.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var r in v.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
                var b = BatasLokal(v);
                if (b.size.y > 0.1f) v.transform.localScale = Vector3.one * (1.75f / b.size.y);
                b = BatasLokal(v); v.transform.localPosition = new Vector3(0f, -b.min.y * v.transform.localScale.y, 0f);
                gerak.animator = v.GetComponentInChildren<Animator>();
                var lg = new GameObject("Senter"); lg.transform.SetParent(visual, false);
                lg.transform.localPosition = new Vector3(0.25f, 1.1f, 0.45f); lg.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                gerak.senter = BuatSenter(lg);
                return s;
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (PrefabUtility.IsPartOfPrefabInstance(inst)) PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(visual, false);
            var pen = new Dictionary<string, Vector3>(); var bag = new Dictionary<string, Transform>();
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t == inst.transform) continue;
                if (t.name.StartsWith("Penanda_")) pen[t.name] = visual.InverseTransformPoint(GedungESetup.Pusat(t.gameObject));
                else if (!bag.ContainsKey(t.name)) bag[t.name] = t;
            }
            System.Func<string, Vector3, Transform> pivot = (n, p) => { var x = new GameObject(n).transform; x.localPosition = p; return x; };
            System.Func<string, Vector3> P = n => pen.ContainsKey(n) ? pen[n] : Vector3.zero;
            System.Action<Transform, Transform> pasang = (piv, ind) => { piv.SetParent(ind, false); piv.localRotation = Quaternion.identity; };
            System.Action<string, Transform> masuk = (n, piv) => { Transform t; if (bag.TryGetValue(n, out t)) t.SetParent(piv, true); };

            var pPanggul = pivot("Pivot_Panggul", Vector3.zero); pasang(pPanggul, visual); pPanggul.localPosition = P("Penanda_Pinggang");
            var pBadan = new GameObject("Pivot_Badan").transform; pasang(pBadan, pPanggul); pBadan.localPosition = Vector3.zero;
            System.Func<string, string, Transform, Transform> sendi = (n, pn, ind) =>
            {
                var x = new GameObject(n).transform; pasang(x, ind);
                x.position = visual.TransformPoint(P(pn)); return x;
            };
            var pKepala = sendi("Pivot_Kepala", "Penanda_Leher", pBadan);
            var pBahuL = sendi("Pivot_BahuL", "Penanda_Bahu_L", pBadan); var pSikuL = sendi("Pivot_SikuL", "Penanda_Siku_L", pBahuL);
            var pBahuR = sendi("Pivot_BahuR", "Penanda_Bahu_R", pBadan); var pSikuR = sendi("Pivot_SikuR", "Penanda_Siku_R", pBahuR);
            var pPahaL = sendi("Pivot_PinggulL", "Penanda_Pinggul_L", pPanggul); var pLututL = sendi("Pivot_LututL", "Penanda_Lutut_L", pPahaL);
            var pPahaR = sendi("Pivot_PinggulR", "Penanda_Pinggul_R", pPanggul); var pLututR = sendi("Pivot_LututR", "Penanda_Lutut_R", pPahaR);
            masuk("Satpam_Panggul", pPanggul); masuk("Satpam_Badan", pBadan); masuk("Satpam_Kepala", pKepala);
            masuk("Satpam_LenganAtas_L", pBahuL); masuk("Satpam_LenganBawah_L", pSikuL);
            masuk("Satpam_LenganAtas_R", pBahuR); masuk("Satpam_LenganBawah_R", pSikuR);
            masuk("Satpam_Paha_L", pPahaL); masuk("Satpam_Betis_L", pLututL);
            masuk("Satpam_Paha_R", pPahaR); masuk("Satpam_Betis_R", pLututR);
            var lgS = new GameObject("Senter"); lgS.transform.SetParent(pSikuR, false);
            lgS.transform.position = visual.TransformPoint(P("Penanda_Senter"));
            Vector3 arah = visual.TransformPoint(P("Penanda_SenterArah")) - lgS.transform.position;
            if (arah.sqrMagnitude > 1e-4f) lgS.transform.rotation = Quaternion.LookRotation(arah.normalized);
            Object.DestroyImmediate(inst);

            gerak.panggul = pPanggul; gerak.badan = pBadan; gerak.kepala = pKepala;
            gerak.lenganAtasL = pBahuL; gerak.lenganAtasR = pBahuR; gerak.lenganBawahL = pSikuL; gerak.lenganBawahR = pSikuR;
            gerak.pahaL = pPahaL; gerak.pahaR = pPahaR; gerak.betisL = pLututL; gerak.betisR = pLututR;
            gerak.senter = BuatSenter(lgS);
            return s;
        }

        static Light BuatSenter(GameObject g)
        {
            var l = g.AddComponent<Light>();
            l.type = LightType.Spot; l.range = 16f; l.spotAngle = 44f; l.innerSpotAngle = 18f; l.intensity = 3.2f;
            l.color = new Color(1f, 0.95f, 0.84f); l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
            return l;
        }

        // ------------------------------------------------------------------ NavMesh
        static bool BakeNavMesh(GameObject root)
        {
            // daun pintu & satpam tidak ikut dipanggang: satpam boleh lewat pintu (pintunya dibuka otomatis)
            var colMati = new List<Collider>();
            foreach (var p in root.GetComponentsInChildren<PintuInteraktif>(true))
                foreach (var c in p.GetComponentsInChildren<Collider>(true)) if (c.enabled) { c.enabled = false; colMati.Add(c); }
            var satpamMati = new List<GameObject>();
            foreach (var s in root.GetComponentsInChildren<SatpamGerakHalus>(true)) if (s.gameObject.activeSelf) { s.gameObject.SetActive(false); satpamMati.Add(s.gameObject); }
            bool ok = false;
            try
            {
                var tSurf = CariTipe("Unity.AI.Navigation.NavMeshSurface");
                if (tSurf != null)
                {
                    var surf = root.GetComponent(tSurf) ?? root.AddComponent(tSurf);
                    var pCollect = tSurf.GetProperty("collectObjects");
                    if (pCollect != null) pCollect.SetValue(surf, System.Enum.Parse(pCollect.PropertyType, "Children"), null);
                    var pGeom = tSurf.GetProperty("useGeometry");
                    if (pGeom != null) pGeom.SetValue(surf, NavMeshCollectGeometry.PhysicsColliders, null);
                    tSurf.GetMethod("BuildNavMesh", System.Type.EmptyTypes).Invoke(surf, null);
                    var pData = tSurf.GetProperty("navMeshData");
                    var data = pData != null ? pData.GetValue(surf, null) as NavMeshData : null;
                    if (data)
                    {
                        string folderRoot = System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(GedungESetup.CariModel())).Replace('\\', '/');
                        string folderGen = folderRoot + "/Generated";
                        if (!AssetDatabase.IsValidFolder(folderGen)) AssetDatabase.CreateFolder(folderRoot, "Generated");
                        string nm = EditorSceneManager.GetActiveScene().name;
                        string path = folderGen + "/NavMesh_GedungEF_" + (string.IsNullOrEmpty(nm) ? "scene" : nm) + ".asset";
                        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(path)) AssetDatabase.DeleteAsset(path);
                        AssetDatabase.CreateAsset(data, path);
                        pData.SetValue(surf, data, null);
                        EditorUtility.SetDirty(surf);
                        AssetDatabase.SaveAssets();
                        ok = true;
                    }
                }
                else
                {
                    // tanpa paket AI Navigation: pakai bake lama (seluruh scene, objek bertanda Navigation Static)
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.GetComponentInParent<PintuInteraktif>() || t.GetComponentInParent<SatpamGerakHalus>(true)) continue;
                        var f = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                        GameObjectUtility.SetStaticEditorFlags(t.gameObject, f | (StaticEditorFlags)8);
                    }
                    var tb = System.Type.GetType("UnityEditor.AI.NavMeshBuilder, UnityEditor");
                    var mb = tb != null ? tb.GetMethod("BuildNavMesh", BindingFlags.Public | BindingFlags.Static, null, System.Type.EmptyTypes, null) : null;
                    if (mb != null) { mb.Invoke(null, null); ok = true; }
                    else Debug.LogError("[Gedung EF] Paket 'AI Navigation' tidak ada. Pasang lewat Window > Package Manager > AI Navigation, lalu klik 'Bake ulang NavMesh'.");
                }
            }
            catch (System.Exception e) { Debug.LogError("[Gedung EF] Gagal membuat NavMesh: " + e); }
            finally
            {
                foreach (var c in colMati) if (c) c.enabled = true;
                foreach (var g in satpamMati) if (g) g.SetActive(true);
            }
            if (ok)
            {
                int geser = TempelKeNavMesh(root);
                Debug.Log("[Gedung EF] NavMesh Gedung E & F selesai dibuat." + (geser > 0 ? " " + geser + " titik patroli/satpam ditempelkan ke NavMesh." : ""));
            }
            return ok;
        }

        // titik patroli & satpam dipindah ke titik NavMesh terdekat, supaya selalu bisa dicapai (tidak macet)
        static int TempelKeNavMesh(GameObject root)
        {
            int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                bool titik = t.name.StartsWith("Titik_") && t.parent && t.parent.name.StartsWith("Rute_");
                bool satpam = t.GetComponent<SatpamGerakHalus>() != null;
                if (!titik && !satpam) continue;
                NavMeshHit hit;
                if (NavMesh.SamplePosition(t.position, out hit, 2.5f, NavMesh.AllAreas))
                {
                    if ((hit.position - t.position).sqrMagnitude > 0.0004f) { Undo.RecordObject(t, "Tempel ke NavMesh"); t.position = hit.position; n++; }
                }
                else Debug.LogWarning("[Gedung EF] " + (t.parent ? t.parent.name + "/" : "") + t.name + " berada di luar NavMesh.");
            }
            return n;
        }
    }
}
