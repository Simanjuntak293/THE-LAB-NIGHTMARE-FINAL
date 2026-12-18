using System.Collections.Generic;
using UnityEngine;

/// Kepala lampu plafon (material bercahaya) ikut terang/redup/mati mengikuti Light ruangannya:
/// lampu berkedip -> kepala lampu ikut berkedip; saklar dimatikan -> kepala lampu ikut padam.
/// Dipasang oleh "Tools > The Lab Nightmare > Lampu Kelas Menyala & Berkedip".
public class SinkronKepalaLampu : MonoBehaviour
{
    public Light lampu;
    public Renderer[] kepala;
    public float intensitasPenuh = 1.3f;
    [ColorUsage(false, true)] public Color emisi = new Color(1f, 0.97f, 0.9f) * 2.2f;

    readonly List<Material> _mat = new List<Material>();

    void Start()
    {
        if (kepala == null) return;
        foreach (var r in kepala)
        {
            if (!r) continue;
            foreach (var m in r.materials)                     // salinan material khusus renderer ini
                if (m && m.name.Contains("Lampu_Ruang")) { m.EnableKeyword("_EMISSION"); _mat.Add(m); }
        }
    }

    void LateUpdate()
    {
        float k = lampu && lampu.enabled && lampu.gameObject.activeInHierarchy ? Mathf.Clamp01(lampu.intensity / Mathf.Max(0.01f, intensitasPenuh)) : 0f;
        var c = emisi * k;
        foreach (var m in _mat) m.SetColor("_EmissionColor", c);
    }
}
