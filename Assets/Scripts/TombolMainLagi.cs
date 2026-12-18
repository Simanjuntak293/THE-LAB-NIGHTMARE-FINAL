using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// Tombol "KEMBALI - Main Lagi dari Awal" yang muncul otomatis di SEMUA layar ending
/// (Game Over, Victory, Mobil, Kursi, Senjata). Tidak perlu dipasang di scene: dibuat sendiri saat game berjalan.
/// Klik tombol (atau tekan R / Enter) -> scene game dimuat ulang dari awal.
public class TombolMainLagi : MonoBehaviour
{
    public static string teksTombol = "KEMBALI  -  Main Lagi dari Awal";
    public static string teksPetunjuk = "atau tekan R";

    static TombolMainLagi _ada;
    GameObject _kanvas;
    bool _tampil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Pasang()
    {
        if (_ada != null) return;
        var go = new GameObject("TombolMainLagi");
        DontDestroyOnLoad(go);
        _ada = go.AddComponent<TombolMainLagi>();
    }

    void Update()
    {
        // tampil hanya setelah ending dan layar ending sudah membekukan game
        bool harusTampil = GameManager.SudahBerakhir && Time.timeScale == 0f;
        if (harusTampil != _tampil)
        {
            _tampil = harusTampil;
            if (_tampil) Tampilkan(); else if (_kanvas != null) _kanvas.SetActive(false);
        }
        if (_tampil && (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            MainLagi();
    }

    void Tampilkan()
    {
        if (_kanvas == null) Bangun();
        _kanvas.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (EventSystem.current == null)               // tombol butuh EventSystem untuk bisa diklik
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }

    public void MainLagi()
    {
        Time.timeScale = 1f;
        _tampil = false;
        if (_kanvas != null) _kanvas.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void Bangun()
    {
        _kanvas = new GameObject("KanvasTombolMainLagi");
        _kanvas.transform.SetParent(transform, false);
        var kanvas = _kanvas.AddComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 500;                       // di atas panel ending
        var skala = _kanvas.AddComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.matchWidthOrHeight = 0.5f;
        _kanvas.AddComponent<GraphicRaycaster>();

        // tombol
        var tombol = new GameObject("Tombol", typeof(RectTransform), typeof(Image), typeof(Button));
        tombol.transform.SetParent(_kanvas.transform, false);
        var rt = tombol.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.12f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(560f, 78f);
        var img = tombol.GetComponent<Image>();
        img.color = Color.white;
        var btn = tombol.GetComponent<Button>();
        var warna = btn.colors;
        warna.normalColor = new Color(0.12f, 0.12f, 0.12f, 0.92f);
        warna.highlightedColor = new Color(0.55f, 0.08f, 0.08f, 0.95f);
        warna.pressedColor = new Color(0.35f, 0.04f, 0.04f, 1f);
        warna.selectedColor = warna.normalColor;
        warna.fadeDuration = 0.08f;
        btn.colors = warna;
        btn.onClick.AddListener(MainLagi);

        Teks(tombol.transform, teksTombol, 32f, Vector2.zero, Vector2.one, Color.white, FontStyles.Bold);

        // petunjuk kecil di bawah tombol
        var p = new GameObject("Petunjuk", typeof(RectTransform));
        p.transform.SetParent(_kanvas.transform, false);
        var prt = p.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.12f);
        prt.pivot = new Vector2(0.5f, 1f);
        prt.anchoredPosition = new Vector2(0f, -46f);
        prt.sizeDelta = new Vector2(560f, 36f);
        Teks(p.transform, teksPetunjuk, 22f, Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0.75f), FontStyles.Italic);
    }

    static void Teks(Transform induk, string isi, float ukuran, Vector2 aMin, Vector2 aMax, Color warna, FontStyles gaya)
    {
        var go = new GameObject("Teks", typeof(RectTransform));
        go.transform.SetParent(induk, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = rt.offsetMax = Vector2.zero;
        if (TMP_Settings.defaultFontAsset != null)
        {
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = isi; t.fontSize = ukuran; t.color = warna; t.fontStyle = gaya;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
        }
        else
        {
            var t = go.AddComponent<Text>();
            t.text = isi; t.fontSize = Mathf.RoundToInt(ukuran); t.color = warna;
            t.alignment = TextAnchor.MiddleCenter;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.raycastTarget = false;
        }
    }
}
