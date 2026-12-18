using UnityEngine;
using UnityEngine.UI;

/// Tombol mode kecerahan (GELAP / NORMAL / TERANG). Tombol yang sedang aktif ditandai garis merah tebal.
[RequireComponent(typeof(Button))]
public class TombolModeKecerahan : MonoBehaviour
{
    public float nilai = 0.5f;
    public Image penanda;

    void Awake() { GetComponent<Button>().onClick.AddListener(() => Kecerahan.Nilai = nilai); }
    void OnEnable() { Kecerahan.Berubah += Tandai; Tandai(); }
    void OnDisable() { Kecerahan.Berubah -= Tandai; }

    void Tandai()
    {
        if (!penanda) return;
        bool aktif = Kecerahan.NamaMode(Kecerahan.Nilai) == Kecerahan.NamaMode(nilai);
        var r = penanda.rectTransform; r.sizeDelta = new Vector2(r.sizeDelta.x, aktif ? 7f : 3f);
        penanda.color = aktif ? new Color(0.91f, 0.15f, 0.12f, 1f) : new Color(0.45f, 0.12f, 0.1f, 1f);
    }
}
