using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[System.Serializable] public class DaftarMaterial { public Material[] m; }

/// Menyimpan pengaturan cahaya scene sebelum "Suasana Malam" dipasang, supaya bisa dikembalikan
/// (menu Tools > The Lab Nightmare > Kembalikan Suasana Lama). Tidak melakukan apa pun saat game berjalan.
public class CatatanSuasana : MonoBehaviour
{
    public AmbientMode ambientMode;
    public Color ambientSky, ambientEquator, ambientGround;
    public float ambientIntensity, reflectionIntensity;
    public bool fog; public FogMode fogMode; public float fogDensity; public Color fogColor;

    public bool adaMatahari; public Light matahari;
    public float intensitasMatahari, bayanganMatahari; public Color warnaMatahari; public Quaternion rotasiMatahari;

    public List<MeshRenderer> rendererLama = new List<MeshRenderer>();
    public List<DaftarMaterial> materialLama = new List<DaftarMaterial>();
    public List<Light> senterLama = new List<Light>();
    public List<float> senterIntensitas = new List<float>();
    public List<float> senterJarak = new List<float>();

    public void Catat()
    {
        ambientMode = RenderSettings.ambientMode;
        ambientSky = RenderSettings.ambientSkyColor; ambientEquator = RenderSettings.ambientEquatorColor; ambientGround = RenderSettings.ambientGroundColor;
        ambientIntensity = RenderSettings.ambientIntensity; reflectionIntensity = RenderSettings.reflectionIntensity;
        fog = RenderSettings.fog; fogMode = RenderSettings.fogMode; fogDensity = RenderSettings.fogDensity; fogColor = RenderSettings.fogColor;
    }

    /// Hanya cahaya scene (ambient, kabut, matahari) yang dikembalikan; lampu jalan & senter tetap.
    public void PulihkanCahayaSaja()
    {
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientSkyColor = ambientSky; RenderSettings.ambientEquatorColor = ambientEquator; RenderSettings.ambientGroundColor = ambientGround;
        RenderSettings.ambientIntensity = ambientIntensity; RenderSettings.reflectionIntensity = reflectionIntensity;
        RenderSettings.fog = fog; RenderSettings.fogMode = fogMode; RenderSettings.fogDensity = fogDensity; RenderSettings.fogColor = fogColor;
        if (adaMatahari && matahari)
        {
            matahari.intensity = intensitasMatahari; matahari.color = warnaMatahari;
            matahari.transform.rotation = rotasiMatahari; matahari.shadowStrength = bayanganMatahari;
        }
    }

    public void Pulihkan()
    {
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientSkyColor = ambientSky; RenderSettings.ambientEquatorColor = ambientEquator; RenderSettings.ambientGroundColor = ambientGround;
        RenderSettings.ambientIntensity = ambientIntensity; RenderSettings.reflectionIntensity = reflectionIntensity;
        RenderSettings.fog = fog; RenderSettings.fogMode = fogMode; RenderSettings.fogDensity = fogDensity; RenderSettings.fogColor = fogColor;
        if (adaMatahari && matahari)
        {
            matahari.intensity = intensitasMatahari; matahari.color = warnaMatahari;
            matahari.transform.rotation = rotasiMatahari; matahari.shadowStrength = bayanganMatahari;
        }
        for (int i = 0; i < rendererLama.Count && i < materialLama.Count; i++)
            if (rendererLama[i] && materialLama[i] != null && materialLama[i].m != null) rendererLama[i].sharedMaterials = materialLama[i].m;
        for (int i = 0; i < senterLama.Count; i++)
            if (senterLama[i]) { senterLama[i].intensity = senterIntensitas[i]; senterLama[i].range = senterJarak[i]; }
    }
}
