// Letakkan file ini di folder:  Assets/Editor/LabTerpadu2MaterialFix.cs
// Fungsi: otomatis mengubah material hasil import OBJ "LabTerpadu2" agar tidak pink
// di URP, kaca jadi transparan, dan menambah MeshCollider (bisa dipakai walkthrough).
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class LabTerpadu2MaterialFix : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("LabTerpadu2")) return;
        var mi = (ModelImporter)assetImporter;
        mi.addCollider = true;          // MeshCollider di semua bagian
        mi.globalScale = 1f;            // 1 unit = 1 meter
    }

    void OnPostprocessMaterial(Material m)
    {
        if (!assetPath.Contains("LabTerpadu2")) return;

        var rp = GraphicsSettings.currentRenderPipeline;
        bool urp = rp != null && rp.GetType().Name.Contains("Universal");

        Color c = m.HasProperty("_Color") ? m.color : Color.white;
        Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
        bool glass = m.name.Contains("Kaca");
        bool stainless = m.name.Contains("Stainless");

        if (urp)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) return;
            m.shader = sh;
            m.SetColor("_BaseColor", glass ? new Color(c.r, c.g, c.b, 0.3f) : c);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Smoothness", glass ? 0.9f : (stainless ? 0.7f : 0.15f));
            m.SetFloat("_Metallic", stainless ? 0.8f : 0f);
            if (glass)
            {
                m.SetFloat("_Surface", 1);   // Transparent
                m.SetFloat("_Blend", 0);     // Alpha
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
        }
        else
        {
            var sh = Shader.Find("Standard");
            if (sh == null) return;
            m.shader = sh;
            if (tex != null) m.SetTexture("_MainTex", tex);
            m.color = glass ? new Color(c.r, c.g, c.b, 0.3f) : c;
            m.SetFloat("_Glossiness", glass ? 0.9f : (stainless ? 0.7f : 0.15f));
            m.SetFloat("_Metallic", stainless ? 0.8f : 0f);
            if (glass)
            {
                m.SetFloat("_Mode", 3);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
        }
    }
}
