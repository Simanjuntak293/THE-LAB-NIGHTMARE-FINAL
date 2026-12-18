using UnityEngine;
using UnityEngine.UI;

/// Slider kecerahan: nilai diambil dari & disimpan ke pengaturan Kecerahan. Ikut bergeser kalau mode diganti.
[RequireComponent(typeof(Slider))]
public class SliderKecerahan : MonoBehaviour
{
    public TMPro.TMP_Text teksMode;     // opsional: menampilkan GELAP / NORMAL / TERANG
    Slider _s;

    void Awake()
    {
        _s = GetComponent<Slider>();
        _s.minValue = 0f; _s.maxValue = 1f;
        _s.onValueChanged.AddListener(v => { Kecerahan.Nilai = v; Label(v); });
    }

    void OnEnable() { Kecerahan.Berubah += Sinkron; Sinkron(); }
    void OnDisable() { Kecerahan.Berubah -= Sinkron; }

    void Sinkron()
    {
        float v = Kecerahan.Nilai;
        if (_s && Mathf.Abs(_s.value - v) > 0.0001f) _s.SetValueWithoutNotify(v);
        Label(v);
    }

    void Label(float v) { if (teksMode) teksMode.text = Kecerahan.NamaMode(v) + "  " + Mathf.RoundToInt(v * 100f) + "%"; }
}
