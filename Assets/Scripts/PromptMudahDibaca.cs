using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Membuat teks prompt interaksi ("Tekan E untuk ...") selalu mudah dibaca:
/// dipindah sedikit ke bawah crosshair (tidak tertutup sorot senter di tengah layar),
/// diberi kotak latar gelap transparan + garis tepi hitam pada huruf.
/// Dipasang otomatis saat scene dimuat ke teks prompt milik Interactor (script Interactor tidak diubah).
public class PromptMudahDibaca : MonoBehaviour
{
    [Tooltip("Posisi tinggi prompt di layar (0 = bawah, 0.5 = tengah)")]
    public float posisiTinggi = 0.33f;
    public Color warnaLatar = new Color(0f, 0f, 0f, 0.72f);
    public Vector2 jarakTepi = new Vector2(36f, 16f);

    TextMeshProUGUI _teks;
    RectTransform _latar;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Daftar()
    {
        SceneManager.sceneLoaded -= SaatDimuat;
        SceneManager.sceneLoaded += SaatDimuat;
    }

    static void SaatDimuat(Scene s, LoadSceneMode m)
    {
        var f = typeof(Interactor).GetField("promptText", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (f == null) return;
        foreach (var it in Object.FindObjectsByType<Interactor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var t = f.GetValue(it) as TextMeshProUGUI;
            if (t != null && t.GetComponent<PromptMudahDibaca>() == null) t.gameObject.AddComponent<PromptMudahDibaca>();
        }
    }

    void Awake()
    {
        _teks = GetComponent<TextMeshProUGUI>();
        if (_teks == null) { enabled = false; return; }
        var rt = _teks.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, posisiTinggi);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 1000f), Mathf.Max(rt.sizeDelta.y, 90f));
        _teks.alignment = TextAlignmentOptions.Center;
        _teks.color = Color.white;
        _teks.fontStyle |= FontStyles.Bold;
        _teks.raycastTarget = false;
        _teks.outlineWidth = 0.22f;
        _teks.outlineColor = new Color32(0, 0, 0, 255);

        // kotak latar: saudara (sibling) tepat di belakang teks
        var g = new GameObject("Latar_Prompt", typeof(RectTransform), typeof(Image));
        g.layer = gameObject.layer;
        _latar = (RectTransform)g.transform;
        _latar.SetParent(rt.parent, false);
        _latar.SetSiblingIndex(rt.GetSiblingIndex());
        _latar.anchorMin = _latar.anchorMax = rt.anchorMin;
        _latar.pivot = new Vector2(0.5f, 0.5f);
        var img = g.GetComponent<Image>(); img.color = warnaLatar; img.raycastTarget = false;
        g.SetActive(gameObject.activeInHierarchy);
    }

    void OnEnable() { if (_latar) _latar.gameObject.SetActive(true); }
    void OnDisable() { if (_latar) _latar.gameObject.SetActive(false); }
    void OnDestroy() { if (_latar) Destroy(_latar.gameObject); }

    void LateUpdate()
    {
        if (_teks == null || _latar == null) return;
        bool ada = !string.IsNullOrEmpty(_teks.text);
        if (_latar.gameObject.activeSelf != ada) _latar.gameObject.SetActive(ada);
        if (!ada) return;
        var rt = _teks.rectTransform;
        Vector2 uk = _teks.GetPreferredValues(_teks.text, rt.rect.width, 0f);
        _latar.anchoredPosition = rt.anchoredPosition;
        _latar.sizeDelta = new Vector2(Mathf.Min(uk.x, rt.rect.width) + jarakTepi.x, uk.y + jarakTepi.y);
    }
}
