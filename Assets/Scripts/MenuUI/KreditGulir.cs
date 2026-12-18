using UnityEngine;
using UnityEngine.UI;

/// Kredit bergulir otomatis dari atas ke bawah. Kalau pemain menggulir dengan mouse, gulir otomatis berhenti
/// sebentar lalu lanjut lagi.
public class KreditGulir : MonoBehaviour
{
    public ScrollRect gulir;
    public float kecepatan = 45f;         // piksel per detik
    public float jedaAwal = 1.2f;

    float _mulai, _jedaSampai;
    float _posTerakhir;

    void OnEnable()
    {
        _mulai = Time.unscaledTime + jedaAwal;
        if (gulir) { gulir.verticalNormalizedPosition = 1f; _posTerakhir = 1f; }
    }

    void Update()
    {
        if (!gulir || !gulir.content) return;
        // pemain menggulir sendiri -> tahan gulir otomatis 3 detik
        if (Mathf.Abs(gulir.verticalNormalizedPosition - _posTerakhir) > 0.0005f) _jedaSampai = Time.unscaledTime + 3f;
        if (Time.unscaledTime >= _mulai && Time.unscaledTime >= _jedaSampai)
        {
            float tinggi = gulir.content.rect.height - gulir.viewport.rect.height;
            if (tinggi > 1f && gulir.verticalNormalizedPosition > 0f)
                gulir.verticalNormalizedPosition = Mathf.Max(0f, gulir.verticalNormalizedPosition - kecepatan * Time.unscaledDeltaTime / tinggi);
        }
        _posTerakhir = gulir.verticalNormalizedPosition;
    }
}
