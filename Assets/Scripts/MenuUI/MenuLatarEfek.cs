using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Suasana menu utama: latar bergerak pelan (zoom & geser), lampu "berkedip" sesekali, judul ikut bergetar halus.
public class MenuLatarEfek : MonoBehaviour
{
    public RectTransform latar;
    public Graphic lapisanGelap;          // hitam semi transparan; alfanya dinaikkan sesaat saat "lampu berkedip"
    public TMP_Text judul;
    [Range(0f, 1f)] public float alfaGelap = 0.62f;
    public float skalaZoom = 0.05f;

    float _kedipSampai, _kedipBerikut, _waktu;
    Vector2 _posJudul;

    void OnEnable()
    {
        _kedipBerikut = Time.unscaledTime + Random.Range(2f, 5f);
        if (judul) _posJudul = judul.rectTransform.anchoredPosition;
    }

    void Update()
    {
        _waktu += Time.unscaledDeltaTime;
        if (latar)
        {
            float s = 1.06f + skalaZoom * (0.5f + 0.5f * Mathf.Sin(_waktu * 0.07f));
            latar.localScale = new Vector3(s, s, 1f);
            latar.anchoredPosition = new Vector2(Mathf.Sin(_waktu * 0.05f) * 18f, Mathf.Cos(_waktu * 0.04f) * 10f);
        }
        if (Time.unscaledTime >= _kedipBerikut)
        {
            _kedipSampai = Time.unscaledTime + Random.Range(0.06f, 0.22f);
            _kedipBerikut = Time.unscaledTime + Random.Range(2.5f, 7f);
        }
        bool kedip = Time.unscaledTime < _kedipSampai;
        if (lapisanGelap)
        {
            var c = lapisanGelap.color;
            c.a = kedip ? Mathf.Min(0.95f, alfaGelap + 0.28f) : alfaGelap + Mathf.Sin(_waktu * 1.3f) * 0.02f;
            lapisanGelap.color = c;
        }
        if (judul)
        {
            var c = judul.color; c.a = kedip ? Random.Range(0.35f, 0.7f) : 1f; judul.color = c;
            judul.rectTransform.anchoredPosition = _posJudul + (kedip ? Random.insideUnitCircle * 3f : Vector2.zero);
        }
    }
}
