// Gedung E & F ITK - Catatan Cerita (sesuai GDD The Lab Nightmare).
// Menaruh kertas catatan di ruangan Gedung E & F. Modelnya Model/paper.obj = file ASLI "Paper" by Rosanna Faulkner
// (Sketchfab, CC BY 4.0), tidak diubah sama sekali; ukurannya hanya diatur lewat Transform (skala) di Unity.
// Tiap kertas memakai script NoteInteractable MILIK GAME KAMU, jadi panel catatan yang sama ikut dipakai
// (judul + isi + tombol E untuk menutup). Isi & posisi catatan: Model/TataLetakHoror.json -> "catatan".
// Menu: Gedung E & F ITK > Pasang Catatan Cerita (GDD). Juga dipasang otomatis oleh tombol PASANG Mode Horor.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GedungE.EditorTools
{
    public static class CatatanCerita
    {
        const string NAMA_GRUP = "Catatan_Cerita";
        const string NAMA_ROOT = "GedungEF_ITK_Horor";

        [System.Serializable] class Catatan { public string nama, judul, isi; public Vector3 pos; public float yaw; }
        [System.Serializable] class Isi { public Catatan[] catatan; }

        [MenuItem("Gedung E & F ITK/Pasang Catatan Cerita (GDD)", priority = 6)]
        static void Menu()
        {
            var root = GameObject.Find(NAMA_ROOT);
            if (!root)
            {
                EditorUtility.DisplayDialog("Catatan Cerita", "Gedung E & F (Mode Horor) belum ada di scene.\nKlik PASANG di jendela Mode Horor dulu.", "OK");
                return;
            }
            Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Pasang Catatan Cerita");
            string pesan;
            int n = Pasang(root.transform, out pesan);
            EditorUtility.DisplayDialog("Catatan Cerita", n + " catatan dipasang.\n\n" + pesan + "\nTekan Ctrl+S untuk menyimpan scene.", "OK");
        }

        /// Pasang semua catatan di bawah root Mode Horor (koordinat JSON = koordinat lokal root). Mengembalikan jumlah catatan.
        public static int Pasang(Transform root, out string pesan)
        {
            pesan = "";
            string objPath = GedungESetup.CariModel();
            if (objPath == null) { pesan = "Model GedungEF_ITK.obj tidak ditemukan."; return 0; }
            string folderModel = System.IO.Path.GetDirectoryName(objPath).Replace('\\', '/');
            string folderRoot = System.IO.Path.GetDirectoryName(folderModel).Replace('\\', '/');

            var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(folderModel + "/TataLetakHoror.json");
            var isi = ta ? JsonUtility.FromJson<Isi>(ta.text) : null;
            if (isi == null || isi.catatan == null || isi.catatan.Length == 0) { pesan = "TataLetakHoror.json tidak berisi daftar catatan."; return 0; }

            // script catatan milik game (NoteInteractable) + contoh di scene untuk menyalin panel UI-nya
            var tipeNote = CariTipe("NoteInteractable");
            if (tipeNote == null) { pesan = "Script NoteInteractable tidak ditemukan di project."; return 0; }
            Component contoh = null;
            foreach (var o in CariObjek.Semua(tipeNote, true))
            {
                var c = o as Component;
                if (c && !c.transform.IsChildOf(root)) { contoh = c; break; }
            }
            Object panel = null, judulTeks = null, isiTeks = null;
            if (contoh)
            {
                var so = new SerializedObject(contoh);
                panel = Ref(so, "noteUIPanel"); judulTeks = Ref(so, "judulText"); isiTeks = Ref(so, "isiText");
            }

            var model = GedungESetup.MuatModel(folderModel + "/paper.obj");
            var mat = MaterialKertas(folderModel, folderRoot);

            var lama = root.Find(NAMA_GRUP);
            if (lama) Undo.DestroyObjectImmediate(lama.gameObject);
            var grup = new GameObject(NAMA_GRUP);
            Undo.RegisterCreatedObjectUndo(grup, "Catatan Cerita");
            grup.transform.SetParent(root, false);
            Physics.SyncTransforms();

            int n = 0;
            foreach (var c in isi.catatan)
            {
                var g = new GameObject(c.nama);
                g.transform.SetParent(grup.transform, false);
                Vector3 p = root.TransformPoint(c.pos);
                // jatuhkan ke permukaan di bawahnya (meja / lantai / wastafel)
                RaycastHit hit;
                if (Physics.Raycast(p + Vector3.up * 0.45f, Vector3.down, out hit, 1.4f, ~0, QueryTriggerInteraction.Ignore))
                    p = hit.point + Vector3.up * 0.002f;
                g.transform.position = p;
                g.transform.rotation = root.rotation * Quaternion.Euler(0f, c.yaw, 0f);

                // tampilan kertas
                GameObject vis = null;
                if (model)
                {
                    vis = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    if (PrefabUtility.IsPartOfPrefabInstance(vis)) PrefabUtility.UnpackPrefabInstance(vis, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
                else
                {
                    vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(vis.GetComponent<Collider>());
                    vis.transform.localScale = new Vector3(0.28f, 0.003f, 0.23f);
                    vis.transform.localPosition = new Vector3(0f, 0.0015f, 0f);
                }
                vis.name = "Kertas";
                vis.transform.SetParent(g.transform, false);
                // file asli berukuran besar (±7,9 m) dan tidak di titik nol: diatur lewat Transform, file OBJ tetap asli
                if (model)
                {
                    g.transform.rotation = Quaternion.identity;
                    Bounds b = Batas(vis);
                    float sk = 0.28f / Mathf.Max(0.001f, Mathf.Max(b.size.x, b.size.z));
                    vis.transform.localScale = Vector3.one * sk;
                    b = Batas(vis);
                    vis.transform.position += new Vector3(p.x - b.center.x, p.y + 0.001f - b.min.y, p.z - b.center.z);
                    g.transform.rotation = root.rotation * Quaternion.Euler(0f, c.yaw, 0f);
                }
                foreach (var col in vis.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
                foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                // collider (agak tebal supaya mudah dibidik raycast Interactor) + NoteInteractable game kamu
                var bc = g.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.03f, 0f); bc.size = new Vector3(0.32f, 0.06f, 0.27f);
                var note = g.AddComponent(tipeNote);
                var sn = new SerializedObject(note);
                SetStr(sn, "interactPrompt", "Tekan E untuk Membaca Catatan");
                SetStr(sn, "judulCatatan", c.judul);
                SetStr(sn, "isiCatatan", c.isi);
                SetRef(sn, "noteUIPanel", panel); SetRef(sn, "judulText", judulTeks); SetRef(sn, "isiText", isiTeks);
                sn.ApplyModifiedPropertiesWithoutUndo();
                n++;
            }

            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            pesan = contoh
                ? "Panel catatan disalin dari '" + contoh.name + "' (catatan yang sudah ada di game kamu)."
                : "PERHATIAN: belum ada NoteInteractable lain di scene, jadi slot Note UI Panel / Judul Text / Isi Text\npada tiap catatan harus diisi manual.";
            if (!model) pesan += "\nModel paper.obj tidak ada di folder Model, dipakai kotak tipis sebagai kertas.";
            Debug.Log("[Gedung EF] " + n + " catatan cerita dipasang. " + pesan);
            return n;
        }

        static Material MaterialKertas(string folderModel, string folderRoot)
        {
            string folderGen = folderRoot + "/Generated";
            if (!AssetDatabase.IsValidFolder(folderGen)) AssetDatabase.CreateFolder(folderRoot, "Generated");
            string p = folderGen + "/Kertas_Putih.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            bool baru = m == null;
            if (baru) m = new Material(Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));
            // material putih polos (tanpa tekstur buatan) - hanya pengaturan warna di Unity
            GedungEMaterialFix.Terapkan(m, new GedungEMaterialFix.Info(0.95f, 0.95f, 0.93f, 1f, 0.1f, 0f, false, null), null);
            // sedikit bercahaya supaya catatan tetap terlihat di gedung yang gelap
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", null);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(0.18f, 0.18f, 0.17f));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (baru) AssetDatabase.CreateAsset(m, p); else EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            return m;
        }

        static Bounds Batas(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static System.Type CariTipe(string nama)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(nama);
                if (t != null && typeof(Component).IsAssignableFrom(t)) return t;
            }
            return null;
        }

        static Object Ref(SerializedObject so, string nama)
        {
            var p = so.FindProperty(nama);
            return p != null && p.propertyType == SerializedPropertyType.ObjectReference ? p.objectReferenceValue : null;
        }

        static void SetRef(SerializedObject so, string nama, Object v)
        {
            var p = so.FindProperty(nama);
            if (p != null && p.propertyType == SerializedPropertyType.ObjectReference && v) p.objectReferenceValue = v;
        }

        static void SetStr(SerializedObject so, string nama, string v)
        {
            var p = so.FindProperty(nama);
            if (p != null && p.propertyType == SerializedPropertyType.String) p.stringValue = v;
        }
    }
}
