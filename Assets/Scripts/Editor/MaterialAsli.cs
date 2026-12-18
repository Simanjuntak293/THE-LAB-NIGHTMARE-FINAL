using System.IO;
using UnityEditor;
using UnityEngine;

/// Membuat material PBR (URP Lit / Standard) dari tekstur asli pembuat model unduhan.
/// File gambar tidak diubah; hanya pengaturan impor (sRGB / normal map) dan material baru yang dibuat.
public static class MaterialAsli
{
    /// prefix = path tanpa akhiran, mis. "Assets/Models/KunciMotor/textures/Key_02_Ring"
    /// -> mencari prefix + "_BaseColor.png", "_Metallic.png", "_Roughness.png", "_Normal.png" / "_Normal_OpenGL.png" / "_Normal_DirectX.png"
    public static Material Buat(string prefix, string pathMaterial)
    {
        var baseTex = Muat(prefix, "_BaseColor", "_Base_Color", "_Albedo", "_Diffuse");
        if (baseTex == null) return null;
        string pMetal = Cari(prefix, "_Metallic", "_Metalness");
        string pRough = Cari(prefix, "_Roughness");
        string pNormal = Cari(prefix, "_Normal", "_Normal_OpenGL", "_Normal_DirectX");
        string pAO = Cari(prefix, "_Mixed_AO", "_AO", "_AmbientOcclusion");
        AturImpor(pMetal, false, false); AturImpor(pRough, false, false); AturImpor(pAO, false, false);
        if (pNormal != null) AturImpor(pNormal, true, pNormal.Contains("DirectX"));

        var m = AssetDatabase.LoadAssetAtPath<Material>(pathMaterial);
        bool baru = m == null;
        if (baru) m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", baseTex); m.SetColor("_BaseColor", Color.white); }
        if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", baseTex); if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white); }
        var normal = pNormal != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(pNormal) : null;
        if (normal && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        var metal = pMetal != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(pMetal) : null;
        if (metal && m.HasProperty("_MetallicGlossMap")) { m.SetTexture("_MetallicGlossMap", metal); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_METALLICGLOSSMAP"); }
        var ao = pAO != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(pAO) : null;
        if (ao && m.HasProperty("_OcclusionMap")) { m.SetTexture("_OcclusionMap", ao); m.EnableKeyword("_OCCLUSIONMAP"); }
        float halus = pRough != null ? NilaiHalus(pRough) : 0.4f;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", halus);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", halus);
        if (baru)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(pathMaterial));
            AssetDatabase.CreateAsset(m, pathMaterial);
        }
        else EditorUtility.SetDirty(m);
        return m;
    }

    /// Material warna polos (dipakai Lab Terpadu 2 dari file .mtl). transparan = alpha < 1.
    public static Material Polos(string pathMaterial, Color warna, bool emisi)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(pathMaterial);
        bool baru = m == null;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        bool urp = shader != null;
        if (baru) m = new Material(shader ?? Shader.Find("Standard"));
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warna);
        if (m.HasProperty("_Color")) m.SetColor("_Color", warna);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", warna.a < 1f ? 0.85f : 0.25f);
        if (warna.a < 0.999f)
        {
            if (urp)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else
            {
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue = 3000;
            }
        }
        if (emisi && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(warna.r, warna.g, warna.b) * 1.5f);
        }
        if (baru)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(pathMaterial));
            AssetDatabase.CreateAsset(m, pathMaterial);
        }
        else EditorUtility.SetDirty(m);
        return m;
    }

    static string Cari(string prefix, params string[] akhiran)
    {
        foreach (var a in akhiran)
            foreach (var ext in new[] { ".png", ".jpg", ".jpeg", ".tga" })
                if (File.Exists(prefix + a + ext)) return prefix + a + ext;
        return null;
    }

    static Texture2D Muat(string prefix, params string[] akhiran)
    {
        var p = Cari(prefix, akhiran);
        return p != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(p) : null;
    }

    static void AturImpor(string path, bool normalMap, bool directX)
    {
        if (path == null) return;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        bool ubah = false;
        if (normalMap)
        {
            if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; ubah = true; }
            if (imp.flipGreenChannel != directX) { imp.flipGreenChannel = directX; ubah = true; }
        }
        else if (imp.sRGBTexture) { imp.sRGBTexture = false; ubah = true; }
        if (ubah) imp.SaveAndReimport();
    }

    static float NilaiHalus(string path)
    {
        try
        {
            var t = new Texture2D(2, 2);
            if (!t.LoadImage(File.ReadAllBytes(path))) return 0.4f;
            var px = t.GetPixels32();
            double jumlah = 0; int langkah = Mathf.Max(1, px.Length / 50000), n = 0;
            for (int i = 0; i < px.Length; i += langkah) { jumlah += px[i].r; n++; }
            Object.DestroyImmediate(t);
            return Mathf.Clamp01(1f - (float)(jumlah / n / 255.0));
        }
        catch { return 0.4f; }
    }

    /// Pasang material asli ke semua renderer model: tiap slot dicocokkan dengan nama material aslinya.
    /// formatPrefix memakai {0} = nama material asli, mis. "Assets/Models/KunciMotor/textures/Key_02_{0}".
    public static void TerapkanPerNama(GameObject vis, string formatPrefix, string folderMaterial)
    {
        foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] ? mats[i].name.Replace(" (Instance)", "") : "";
                if (n.Length == 0) continue;
                var m = Buat(string.Format(formatPrefix, n), folderMaterial + "/" + n + "_Asli.mat");
                if (m) mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }
}
