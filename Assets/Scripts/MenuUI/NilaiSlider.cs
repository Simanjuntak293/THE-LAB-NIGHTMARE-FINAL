using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Menampilkan nilai slider di sebelahnya (mis. "80%" untuk volume, "2.0" untuk sensitivitas).
public class NilaiSlider : MonoBehaviour
{
    public Slider slider;
    public TMP_Text teks;
    public bool persen = true;

    void OnEnable()
    {
        if (slider) { slider.onValueChanged.RemoveListener(Perbarui); slider.onValueChanged.AddListener(Perbarui); Perbarui(slider.value); }
    }

    void OnDisable() { if (slider) slider.onValueChanged.RemoveListener(Perbarui); }

    void Perbarui(float v)
    {
        if (!teks) return;
        teks.text = persen ? Mathf.RoundToInt(v * 100f) + "%" : v.ToString("0.0");
    }
}
