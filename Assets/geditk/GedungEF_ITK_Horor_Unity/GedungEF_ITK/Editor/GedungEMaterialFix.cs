// Gedung E & F ITK - perbaikan material otomatis saat model diimpor (Built-in, URP, HDRP).
// Membuat kaca transparan, lampu bercahaya (emission), stainless mengkilap, dan tidak pink di URP.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GedungE.EditorTools
{
    public class GedungEMaterialFix : AssetPostprocessor
    {
        public struct Info
        {
            public Color warna; public float alpha, smooth, metal; public bool emisi; public string tekstur, normal;
            public Info(float r, float g, float b, float a, float s, float m, bool e, string t, string n = null)
            { warna = new Color(r, g, b, 1f); alpha = a; smooth = s; metal = m; emisi = e; tekstur = t; normal = n; }
        }

        public static readonly Dictionary<string, Info> Tabel = new Dictionary<string, Info>
        {
            { "Dinding_Putih", new Info(0.930f, 0.910f, 0.860f, 1.00f, 0.15f, 0.00f, false, null) },
            { "Dinding_Luar", new Info(0.950f, 0.950f, 0.940f, 1.00f, 0.10f, 0.00f, false, null) },
            { "Plafon", new Info(0.970f, 0.970f, 0.960f, 1.00f, 0.05f, 0.00f, false, null) },
            { "Beton", new Info(0.620f, 0.620f, 0.600f, 1.00f, 0.20f, 0.00f, false, null) },
            { "ACP_Abu", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.45f, 0.30f, false, "acp_abu.png") },
            { "ACP_Tosca", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.50f, 0.20f, false, "acp_tosca.png") },
            { "Tosca_Gedung", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.50f, 0.20f, false, "tosca_gedung.png") },
            { "Tosca_Frame", new Info(0.060f, 0.550f, 0.560f, 1.00f, 0.50f, 0.20f, false, null) },
            { "Huruf_Gelap", new Info(0.200f, 0.220f, 0.250f, 1.00f, 0.40f, 0.50f, false, null) },
            { "Atap_Metal", new Info(0.740f, 0.760f, 0.780f, 1.00f, 0.40f, 0.40f, false, null) },
            { "Kaca", new Info(0.700f, 0.820f, 0.880f, 0.28f, 0.95f, 0.00f, false, null) },
            { "Kaca_Gelap", new Info(0.100f, 0.140f, 0.180f, 0.70f, 0.95f, 0.20f, false, null) },
            { "Frame_Putih", new Info(0.960f, 0.960f, 0.960f, 1.00f, 0.30f, 0.00f, false, null) },
            { "Kayu_Pintu", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.35f, 0.00f, false, "kayu_pintu.png") },
            { "Stainless", new Info(0.860f, 0.860f, 0.880f, 1.00f, 0.75f, 0.60f, false, null) },
            { "Lantai_Atrium", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.85f, 0.00f, false, "lantai_atrium.png") },
            { "Lantai_Keramik", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.80f, 0.00f, false, "lantai_keramik.png") },
            { "Lantai_WC", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.50f, 0.00f, false, "lantai_wc.png") },
            { "Marmer_WC", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.60f, 0.00f, false, "marmer_wc.png") },
            { "Mozaik", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.70f, 0.00f, false, "mozaik.png") },
            { "Plint_Hitam", new Info(0.070f, 0.070f, 0.080f, 1.00f, 0.80f, 0.00f, false, null) },
            { "Granit_Tangga", new Info(0.300f, 0.310f, 0.330f, 1.00f, 0.70f, 0.00f, false, null) },
            { "Granit_Hitam", new Info(0.060f, 0.060f, 0.070f, 1.00f, 0.85f, 0.00f, false, null) },
            { "Lampu", new Info(1.000f, 1.000f, 0.960f, 1.00f, 0.20f, 0.00f, true, null) },
            { "Exit_Hijau", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.20f, 0.00f, true, "exit.png") },
            { "Papan_Nama", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.20f, 0.00f, false, "papan_nama.png") },
            { "Papan_Toilet", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.20f, 0.00f, false, "papan_toilet.png") },
            { "Tanda_APAR", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.20f, 0.00f, false, "tanda_apar.png") },
            { "Kursi_Biru", new Info(0.120f, 0.220f, 0.620f, 1.00f, 0.35f, 0.00f, false, null) },
            { "Kursi_Lipat", new Info(0.070f, 0.070f, 0.080f, 1.00f, 0.45f, 0.20f, false, null) },
            { "Kursi_Merah", new Info(0.550f, 0.070f, 0.080f, 1.00f, 0.35f, 0.00f, false, null) },
            { "Meja_Lipat", new Info(0.930f, 0.930f, 0.920f, 1.00f, 0.40f, 0.00f, false, null) },
            { "Besi_Hitam", new Info(0.120f, 0.120f, 0.130f, 1.00f, 0.50f, 0.60f, false, null) },
            { "Besi_Abu", new Info(0.550f, 0.560f, 0.580f, 1.00f, 0.50f, 0.60f, false, null) },
            { "Papan_Tulis", new Info(0.980f, 0.980f, 0.980f, 1.00f, 0.90f, 0.00f, false, null) },
            { "Aluminium", new Info(0.760f, 0.770f, 0.790f, 1.00f, 0.60f, 0.80f, false, null) },
            { "Layar_Proyektor", new Info(0.970f, 0.970f, 0.970f, 1.00f, 0.10f, 0.00f, false, null) },
            { "Kayu_Meja", new Info(0.800f, 0.680f, 0.520f, 1.00f, 0.35f, 0.00f, false, null) },
            { "Plastik_Hitam", new Info(0.060f, 0.060f, 0.070f, 1.00f, 0.50f, 0.00f, false, null) },
            { "AC_Putih", new Info(0.950f, 0.950f, 0.950f, 1.00f, 0.40f, 0.00f, false, null) },
            { "AC_Outdoor", new Info(0.800f, 0.810f, 0.820f, 1.00f, 0.30f, 0.20f, false, null) },
            { "Saklar_Putih", new Info(0.970f, 0.970f, 0.960f, 1.00f, 0.50f, 0.00f, false, null) },
            { "Porselen", new Info(0.980f, 0.980f, 0.980f, 1.00f, 0.90f, 0.00f, false, null) },
            { "Cermin", new Info(0.800f, 0.860f, 0.900f, 1.00f, 0.97f, 0.75f, false, null) },
            { "Partisi_WC", new Info(0.860f, 0.810f, 0.720f, 1.00f, 0.40f, 0.00f, false, null) },
            { "Ember_Biru", new Info(0.100f, 0.350f, 0.780f, 1.00f, 0.50f, 0.00f, false, null) },
            { "Galon_Biru", new Info(0.300f, 0.580f, 0.900f, 0.75f, 0.90f, 0.00f, false, null) },
            { "Sampah_Kuning", new Info(0.960f, 0.780f, 0.080f, 1.00f, 0.40f, 0.00f, false, null) },
            { "Rangka_Baja", new Info(0.950f, 0.950f, 0.950f, 1.00f, 0.40f, 0.30f, false, null) },
            { "Polikarbonat", new Info(0.620f, 0.620f, 0.900f, 0.45f, 0.90f, 0.00f, false, null) },
            { "APAR_Merah", new Info(0.800f, 0.050f, 0.050f, 1.00f, 0.60f, 0.00f, false, null) },
            { "Rumput", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.05f, 0.00f, false, "rumput.png") },
            { "Paving", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.12f, 0.00f, false, "paving.png", "paving_normal.png") },
            { "Aspal", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.12f, 0.00f, false, "aspal.png", "aspal_normal.png") },
            { "Daun", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.10f, 0.00f, false, "daun.png") },
            { "Batang", new Info(0.360f, 0.260f, 0.170f, 1.00f, 0.10f, 0.00f, false, null) },
            { "Papan_Hijau", new Info(0.080f, 0.450f, 0.280f, 1.00f, 0.30f, 0.00f, false, null) },
            { "Cat_Marka", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.30f, 0.00f, false, "cat_marka.png") },
            { "Median_Cat", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.20f, 0.00f, false, "beton_cat.png") },
            { "Kanstin", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.15f, 0.00f, false, "beton.png", "beton_normal.png") },
            { "Penahan_Roda", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.20f, 0.00f, false, "penahan_roda.png") },
            { "Noda_Oli", new Info(1.000f, 1.000f, 1.000f, 0.97f, 0.60f, 0.00f, false, "noda_oli.png") },
            { "Panah_Lurus", new Info(1.000f, 1.000f, 1.000f, 0.97f, 0.30f, 0.00f, false, "panah_lurus.png") },
            { "Panah_Belok", new Info(1.000f, 1.000f, 1.000f, 0.97f, 0.30f, 0.00f, false, "panah_belok.png") },
            { "Papan_Parkir", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.20f, 0.00f, false, "papan_parkir.png") },
            { "Penanda", new Info(1.000f, 0.000f, 1.000f, 0.00f, 0.20f, 0.00f, false, null) },
            { "Slide_E", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.20f, 0.00f, true, "slide_E.png") },
            { "Slide_F", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.20f, 0.00f, true, "slide_F.png") },
            { "Air", new Info(0.600f, 0.800f, 0.980f, 0.55f, 0.95f, 0.00f, false, null) },
            { "Cat_Mobil", new Info(0.920f, 0.920f, 0.910f, 1.00f, 0.88f, 0.35f, false, null) },
            { "Cat_Motor", new Info(0.070f, 0.070f, 0.080f, 1.00f, 0.88f, 0.45f, false, null) },
            { "Kaca_Mobil", new Info(0.050f, 0.070f, 0.090f, 0.72f, 0.97f, 0.20f, false, null) },
            { "Kaca_Visor", new Info(0.100f, 0.120f, 0.140f, 0.50f, 0.97f, 0.00f, false, null) },
            { "Karet_Hitam", new Info(0.035f, 0.035f, 0.037f, 1.00f, 0.25f, 0.00f, false, null) },
            { "Bawah_Mobil", new Info(0.040f, 0.040f, 0.045f, 1.00f, 0.10f, 0.00f, false, null) },
            { "Trim_Hitam", new Info(0.015f, 0.015f, 0.018f, 1.00f, 0.90f, 0.10f, false, null) },
            { "Velg", new Info(0.740f, 0.750f, 0.770f, 1.00f, 0.85f, 0.90f, false, null) },
            { "Velg_Gelap", new Info(0.120f, 0.120f, 0.130f, 1.00f, 0.60f, 0.70f, false, null) },
            { "Velg_Motor", new Info(0.060f, 0.060f, 0.065f, 1.00f, 0.75f, 0.50f, false, null) },
            { "Rem_Cakram", new Info(0.600f, 0.600f, 0.620f, 1.00f, 0.60f, 0.95f, false, null) },
            { "Kaliper", new Info(0.780f, 0.100f, 0.070f, 1.00f, 0.65f, 0.20f, false, null) },
            { "Lampu_Depan", new Info(0.920f, 0.930f, 0.960f, 1.00f, 0.97f, 0.60f, false, null) },
            { "Lampu_Belakang", new Info(0.620f, 0.030f, 0.030f, 1.00f, 0.95f, 0.00f, false, null) },
            { "Sein", new Info(0.980f, 0.550f, 0.060f, 1.00f, 0.95f, 0.00f, false, null) },
            { "Krom", new Info(0.880f, 0.890f, 0.910f, 1.00f, 0.97f, 1.00f, false, null) },
            { "Interior_Gelap", new Info(0.100f, 0.100f, 0.110f, 1.00f, 0.15f, 0.00f, false, null) },
            { "Plat_Mobil", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.40f, 0.00f, false, "plat_mobil.png") },
            { "Plat_Motor", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.40f, 0.00f, false, "plat_motor.png") },
            { "Gril", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.50f, 0.00f, false, "gril.png") },
            { "Mesin", new Info(0.330f, 0.330f, 0.350f, 1.00f, 0.55f, 0.75f, false, null) },
            { "Rangka", new Info(0.680f, 0.690f, 0.710f, 1.00f, 0.65f, 0.85f, false, null) },
            { "Garpu", new Info(0.820f, 0.620f, 0.180f, 1.00f, 0.85f, 0.95f, false, null) },
            { "Knalpot", new Info(0.100f, 0.100f, 0.110f, 1.00f, 0.70f, 0.60f, false, null) },
            { "Jok", new Info(0.045f, 0.045f, 0.050f, 1.00f, 0.35f, 0.00f, false, null) },
            { "Rantai", new Info(0.300f, 0.300f, 0.310f, 1.00f, 0.50f, 0.85f, false, null) },
            { "Instrumen", new Info(0.020f, 0.030f, 0.040f, 1.00f, 0.95f, 0.00f, false, null) },
            { "Seragam_Krem", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.12f, 0.00f, false, "seragam_krem.png") },
            { "Celana_Coklat", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.12f, 0.00f, false, "celana_coklat.png") },
            { "Kulit_Satpam", new Info(0.550f, 0.380f, 0.270f, 1.00f, 0.35f, 0.00f, false, null) },
            { "Rambut_Hitam", new Info(0.030f, 0.025f, 0.020f, 1.00f, 0.30f, 0.00f, false, null) },
            { "Topi_Satpam", new Info(0.110f, 0.080f, 0.055f, 1.00f, 0.20f, 0.00f, false, null) },
            { "Sepatu_PDL", new Info(0.020f, 0.020f, 0.022f, 1.00f, 0.80f, 0.05f, false, null) },
            { "Sabuk_Hitam", new Info(0.025f, 0.025f, 0.028f, 1.00f, 0.55f, 0.00f, false, null) },
            { "Kuningan", new Info(0.780f, 0.600f, 0.250f, 1.00f, 0.80f, 0.90f, false, null) },
            { "Atribut_Satpam", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.30f, 0.00f, false, "atribut_satpam.png") },
            { "Mata_Gelap", new Info(0.020f, 0.015f, 0.012f, 1.00f, 0.90f, 0.00f, false, null) },
            { "Mata_Putih", new Info(0.820f, 0.800f, 0.760f, 1.00f, 0.85f, 0.00f, false, null) },
            { "Bibir", new Info(0.400f, 0.220f, 0.180f, 1.00f, 0.45f, 0.00f, false, null) },
            { "Senter_Badan", new Info(0.050f, 0.050f, 0.055f, 1.00f, 0.55f, 0.60f, false, null) },
            { "Lensa_Senter", new Info(1.000f, 0.970f, 0.880f, 1.00f, 0.95f, 0.00f, true, null) },
            { "Cat_Loker", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.45f, 0.35f, false, "cat_loker.png", "cat_loker_normal.png") },
            { "Loker_Dalam", new Info(0.130f, 0.140f, 0.150f, 1.00f, 0.30f, 0.30f, false, null) },
            { "Kayu_Bangku", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.30f, 0.00f, false, "kayu_bangku.png") },
            { "Besi_Bangku", new Info(0.060f, 0.090f, 0.070f, 1.00f, 0.45f, 0.55f, false, null) },
            { "Pistol_Hitam", new Info(0.035f, 0.035f, 0.038f, 1.00f, 0.55f, 0.60f, false, null) },
            { "Pistol_Pegangan", new Info(0.050f, 0.050f, 0.052f, 1.00f, 0.20f, 0.00f, false, null) },
            { "Plester_Pos", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.10f, 0.00f, false, "plester_pos.png", "plester_pos_normal.png") },
            { "Papan_PosSatpam", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.30f, 0.00f, false, "papan_pos.png") },
            { "Layar_CCTV", new Info(1.000f, 1.000f, 1.000f, 1.00f, 0.90f, 0.00f, false, "layar_cctv.png") },
        };

        bool Milik() { return assetPath.Replace('\\', '/').Contains("GedungEF_ITK"); }

        void OnPreprocessModel()
        {
            if (!Milik()) return;
            var mi = assetImporter as ModelImporter;
            if (mi == null) return;
            mi.globalScale = 1f;
            mi.addCollider = false;                         // collider dipasang oleh "Siapkan Scene"
            mi.importNormals = ModelImporterNormals.Import;
            mi.indexFormat = ModelImporterIndexFormat.Auto;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }

        // File OBJ memecah grup bermaterial banyak menjadi  <grup>__<material>  (importer OBJ Unity hanya memberi
        // SATU material per objek). Di sini pecahan dijadikan anak dari <grup> supaya ikut bergerak bersama
        // (pintu, satpam, motor, dll.) dan script yang mencari nama <grup> tetap bekerja.
        void OnPostprocessModel(GameObject root)
        {
            if (!Milik()) return;
            var semua = root.GetComponentsInChildren<Transform>(true);
            var peta = new Dictionary<string, Transform>();
            foreach (var t in semua)
                if (t != root.transform && !t.name.Contains("__") && !peta.ContainsKey(t.name)) peta[t.name] = t;
            foreach (var t in semua)
            {
                int i = t.name.IndexOf("__", System.StringComparison.Ordinal);
                if (i <= 0) continue;
                Transform induk;
                if (peta.TryGetValue(t.name.Substring(0, i), out induk) && induk != t) t.SetParent(induk, true);
            }
        }

        void OnPreprocessTexture()
        {
            if (!Milik()) return;
            var ti = assetImporter as TextureImporter;
            if (ti == null) return;
            string f = System.IO.Path.GetFileName(assetPath).ToLowerInvariant();
            if (f.EndsWith("_normal.png")) ti.textureType = TextureImporterType.NormalMap;
            if (f.StartsWith("noda_") || f.StartsWith("panah_")) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; }
            if (f.StartsWith("plat_") || f.StartsWith("slide_") || f.StartsWith("papan_") || f.StartsWith("tosca_gedung")) ti.wrapMode = TextureWrapMode.Clamp;
            ti.anisoLevel = 4;
        }

        void OnPostprocessMaterial(Material m)
        {
            if (!Milik()) return;
            string nama = m.name.Replace(" (Instance)", "");
            Info info;
            if (!Tabel.TryGetValue(nama, out info)) return;
            string folder = System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/');
            Texture tex = null;
            if (!string.IsNullOrEmpty(info.tekstur))
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + info.tekstur);
            if (tex == null && !string.IsNullOrEmpty(info.tekstur))
            {
                if (m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex");
                if (tex == null && m.HasProperty("_BaseMap")) tex = m.GetTexture("_BaseMap");
            }
            Texture nrm = string.IsNullOrEmpty(info.normal) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + info.normal);
            Terapkan(m, info, tex, nrm);
        }

        public static string Pipeline()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return "BuiltIn";
            string n = rp.GetType().Name;
            if (n.Contains("Universal")) return "URP";
            if (n.Contains("HD")) return "HDRP";
            return "BuiltIn";
        }

        public static void Terapkan(Material m, Info info, Texture tex, Texture normal = null)
        {
            string pl = Pipeline();
            bool decal = m.name.StartsWith("Noda_") || m.name.StartsWith("Panah_");
            Color c = info.warna; c.a = info.alpha;
            bool transparan = info.alpha < 0.99f;
            Color emisi = info.emisi ? info.warna * 1.6f : Color.black;
            if (pl == "URP")
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) return;
                m.shader = sh;
                m.SetColor("_BaseColor", c);
                m.SetTexture("_BaseMap", tex);
                m.SetFloat("_Smoothness", info.smooth);
                m.SetFloat("_Metallic", info.metal);
                if (transparan)
                {
                    m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0f); m.SetOverrideTag("RenderType", "Transparent");
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
                else
                {
                    m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f);
                    m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    m.SetOverrideTag("RenderType", "Opaque"); m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = -1;
                }
                if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
                else m.DisableKeyword("_NORMALMAP");
            }
            else if (pl == "HDRP")
            {
                var sh = Shader.Find("HDRP/Lit"); if (sh == null) return;
                m.shader = sh;
                m.SetColor("_BaseColor", c);
                m.SetTexture("_BaseColorMap", tex);
                m.SetFloat("_Smoothness", info.smooth);
                m.SetFloat("_Metallic", info.metal);
                if (transparan) { m.SetFloat("_SurfaceType", 1f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent; }
                if (normal) { m.SetTexture("_NormalMap", normal); m.EnableKeyword("_NORMALMAP"); }
                if (info.emisi) { m.SetColor("_EmissiveColor", emisi * 20f); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
                return;
            }
            else
            {
                var sh = Shader.Find("Standard"); if (sh == null) return;
                m.shader = sh;
                m.SetColor("_Color", c);
                m.SetTexture("_MainTex", tex);
                m.SetFloat("_Glossiness", info.smooth);
                m.SetFloat("_Metallic", info.metal);
                if (transparan && decal)
                {
                    m.SetFloat("_Mode", 2f);                                  // Fade: stiker/cat jalan
                    m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.DisableKeyword("_ALPHATEST_ON"); m.EnableKeyword("_ALPHABLEND_ON"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
                else if (transparan)
                {
                    m.SetFloat("_Mode", 3f);
                    m.SetInt("_SrcBlend", (int)BlendMode.One); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHABLEND_ON"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
                if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
                else m.DisableKeyword("_NORMALMAP");
            }
            if (info.emisi)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emisi);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            }
        }
    }
}
