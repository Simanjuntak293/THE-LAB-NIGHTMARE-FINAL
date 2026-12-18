using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// Pengaturan kecerahan (0 = paling gelap, 0.5 = normal, 1 = paling terang), disimpan di PlayerPrefs.
/// Dipakai slider "Kecerahan" di menu Pengaturan & menu Jeda, serta tombol mode GELAP / NORMAL / TERANG.
public static class Kecerahan
{
    const string KUNCI = "Kecerahan";
    public const float GELAP = 0.2f, NORMAL = 0.5f, TERANG = 0.85f;
    public static event System.Action Berubah;

    public static float Nilai
    {
        get { return PlayerPrefs.GetFloat(KUNCI, NORMAL); }
        set
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Abs(value - Nilai) < 0.0001f && PlayerPrefs.HasKey(KUNCI)) return;
            PlayerPrefs.SetFloat(KUNCI, value); PlayerPrefs.Save();
            if (Berubah != null) Berubah();
        }
    }

    public static string NamaMode(float v) { return v < 0.35f ? "GELAP" : v < 0.68f ? "NORMAL" : "TERANG"; }
}

/// Menerapkan kecerahan ke scene yang sedang berjalan: cahaya ambient (bagian gelap jadi lebih terlihat)
/// + Post Exposure (URP Color Adjustments). Dibuat otomatis tiap scene dimuat; pengaturan cahaya scene asli
/// dikembalikan saat objek ini hilang.
public class PengaturKecerahan : MonoBehaviour
{
    static PengaturKecerahan _ini;
    AmbientMode _mode; Color _sky, _eq, _gr, _flat; float _ambInt;
    Volume _vol; ColorAdjustments _ca; float _cekKamera;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Daftar()
    {
        SceneManager.sceneLoaded -= SaatDimuat;
        SceneManager.sceneLoaded += SaatDimuat;
    }

    static void SaatDimuat(Scene s, LoadSceneMode m)
    {
        if (m != LoadSceneMode.Single && _ini) return;
        if (_ini) Destroy(_ini.gameObject);
        _ini = new GameObject("Pengatur_Kecerahan").AddComponent<PengaturKecerahan>();
    }

    void Awake()
    {
        _mode = RenderSettings.ambientMode;
        _sky = RenderSettings.ambientSkyColor; _eq = RenderSettings.ambientEquatorColor; _gr = RenderSettings.ambientGroundColor;
        _flat = RenderSettings.ambientLight; _ambInt = RenderSettings.ambientIntensity;
        _vol = gameObject.AddComponent<Volume>();
        _vol.isGlobal = true; _vol.priority = 1000f;
        _vol.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        _ca = _vol.profile.Add<ColorAdjustments>(true);
        Kecerahan.Berubah += Terapkan;
        Terapkan();
    }

    void OnDestroy()
    {
        Kecerahan.Berubah -= Terapkan;
        RenderSettings.ambientMode = _mode;
        RenderSettings.ambientSkyColor = _sky; RenderSettings.ambientEquatorColor = _eq; RenderSettings.ambientGroundColor = _gr;
        RenderSettings.ambientLight = _flat; RenderSettings.ambientIntensity = _ambInt;
        if (_vol && _vol.profile) Destroy(_vol.profile);
        if (_ini == this) _ini = null;
    }

    void Update()
    {
        // post-processing kamera harus aktif supaya Post Exposure bekerja (kamera pemain bisa muncul belakangan)
        if (Time.unscaledTime < _cekKamera) return;
        _cekKamera = Time.unscaledTime + 1f;
        foreach (var cam in Camera.allCameras)
        {
            var d = cam.GetComponent<UniversalAdditionalCameraData>();
            if (d && !d.renderPostProcessing) d.renderPostProcessing = true;
        }
    }

    void Terapkan()
    {
        float v = Kecerahan.Nilai;
        float f = v < 0.5f ? Mathf.Lerp(0.45f, 1f, v / 0.5f) : Mathf.Lerp(1f, 4.5f, (v - 0.5f) / 0.5f);     // pengali ambient
        float exp = v < 0.5f ? Mathf.Lerp(-0.7f, 0f, v / 0.5f) : Mathf.Lerp(0f, 1.2f, (v - 0.5f) / 0.5f);  // post exposure (EV)
        switch (_mode)
        {
            case AmbientMode.Trilight:
                RenderSettings.ambientSkyColor = _sky * f; RenderSettings.ambientEquatorColor = _eq * f; RenderSettings.ambientGroundColor = _gr * f; break;
            case AmbientMode.Flat:
                RenderSettings.ambientLight = _flat * f; break;
            default:
                RenderSettings.ambientIntensity = _ambInt * f; break;
        }
        DynamicGI.UpdateEnvironment();
        if (_ca != null) _ca.postExposure.Override(exp);
    }
}
