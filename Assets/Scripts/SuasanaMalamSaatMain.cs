using UnityEngine;
using UnityEngine.Rendering;

/// Suasana malam (gelap) yang HANYA dipakai saat game berjalan (Play / game hasil build).
/// Di editor scene tetap terang supaya mudah ditata. Nilai diisi oleh
/// "Tools > The Lab Nightmare > Suasana Malam (Gelap + Lampu Jalan Menyala)".
[DefaultExecutionOrder(-1000)]
public class SuasanaMalamSaatMain : MonoBehaviour
{
    [Header("Cahaya bulan (matahari scene)")]
    public Light matahari;
    public float intensitasBulan = 0.12f;
    public Color warnaBulan = new Color(0.55f, 0.64f, 0.85f);
    public float sudutBulan = 52f;
    [Range(0f, 1f)] public float bayanganBulan = 0.7f;

    [Header("Ambient & kabut")]
    public Color ambientLangit = new Color(0.050f, 0.058f, 0.085f);
    public Color ambientTengah = new Color(0.030f, 0.034f, 0.048f);
    public Color ambientTanah = new Color(0.014f, 0.014f, 0.018f);
    public float intensitasPantulan = 0.25f;
    public bool kabut = true;
    public float kepadatanKabut = 0.018f;
    public Color warnaKabut = new Color(0.025f, 0.03f, 0.045f);

    void Awake()
    {
        if (matahari)
        {
            matahari.intensity = intensitasBulan;
            matahari.color = warnaBulan;
            matahari.shadows = LightShadows.Soft; matahari.shadowStrength = bayanganBulan;
            matahari.transform.rotation = Quaternion.Euler(sudutBulan, matahari.transform.eulerAngles.y, 0f);
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ambientLangit;
        RenderSettings.ambientEquatorColor = ambientTengah;
        RenderSettings.ambientGroundColor = ambientTanah;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.reflectionIntensity = intensitasPantulan;
        RenderSettings.fog = kabut;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = kepadatanKabut;
        RenderSettings.fogColor = warnaKabut;
        DynamicGI.UpdateEnvironment();
    }
}
