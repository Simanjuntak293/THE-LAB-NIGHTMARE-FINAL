using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// Efek tombol menu utama: saat disorot, teks bergeser ke kanan, berubah merah, dan garis merah di kiri memanjang.
public class MenuTombolEfek : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public TMP_Text label;
    public RectTransform penanda;
    public Color warnaNormal = new Color(0.82f, 0.82f, 0.84f, 1f);
    public Color warnaSorot = new Color(0.95f, 0.16f, 0.14f, 1f);
    public float geser = 22f;
    public float lebarPenanda = 46f;

    float _t, _target, _xAwal;
    bool _siap;

    void Awake()
    {
        if (label) _xAwal = label.rectTransform.anchoredPosition.x;
        _siap = true;
    }

    void OnDisable() { _t = _target = 0f; Terapkan(); }

    public void OnPointerEnter(PointerEventData e) { _target = 1f; }
    public void OnPointerExit(PointerEventData e) { _target = 0f; }
    public void OnSelect(BaseEventData e) { _target = 1f; }
    public void OnDeselect(BaseEventData e) { _target = 0f; }

    void Update()
    {
        if (!_siap) return;
        _t = Mathf.MoveTowards(_t, _target, Time.unscaledDeltaTime * 6f);
        Terapkan();
    }

    void Terapkan()
    {
        float k = Mathf.SmoothStep(0f, 1f, _t);
        if (label)
        {
            label.color = Color.Lerp(warnaNormal, warnaSorot, k);
            var p = label.rectTransform.anchoredPosition; p.x = _xAwal + geser * k; label.rectTransform.anchoredPosition = p;
        }
        if (penanda) penanda.sizeDelta = new Vector2(lebarPenanda * k, penanda.sizeDelta.y);
    }
}
