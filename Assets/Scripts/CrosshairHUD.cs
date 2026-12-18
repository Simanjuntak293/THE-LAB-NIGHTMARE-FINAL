using UnityEngine;
using UnityEngine.UI;

/// Crosshair (tanda +) di tengah layar.
/// Tekstur: "Crosshairs" by OccaSoftware (Unity Asset Store) - Assets/OccaSoftware/Crosshairs/Art/Textures/Crosshair_04.png,
/// dipakai apa adanya (tidak diubah).
/// - Berubah kuning saat membidik benda yang bisa di-interaksi (catatan, pintu, item).
/// - Otomatis disembunyikan saat membaca catatan, pause, keypad, atau layar ending (saat kursor mouse terlihat).
/// - Penjaga kursor: selama bermain (tidak ada catatan/keypad/pause/ending yang terbuka) kursor mouse selalu
///   dikunci & disembunyikan, jadi yang terlihat hanya crosshair.
public class CrosshairHUD : MonoBehaviour
{
    [Tooltip("Tekstur crosshair dari paket OccaSoftware Crosshairs")]
    public Texture2D tekstur;
    [Tooltip("Ukuran crosshair (piksel pada layar 1920x1080)")]
    public float ukuran = 30f;
    public Color warnaNormal = new Color(1f, 1f, 1f, 0.85f);
    public Color warnaBisaInteraksi = new Color(1f, 0.82f, 0.25f, 1f);
    [Tooltip("Jarak bidik untuk mengecek benda yang bisa di-interaksi (samakan dengan Interact Range)")]
    public float jarakInteraksi = 3f;

    RawImage _gambar;
    GameObject _kanvas;
    KeypadUIController[] _keypadLab;

    void Start()
    {
        // mulai bermain: kunci & sembunyikan kursor (dari Main Menu kursor masih terlihat)
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
#if UNITY_6000_6_OR_NEWER
        _keypadLab = FindObjectsByType<KeypadUIController>(FindObjectsInactive.Include);
#else
        _keypadLab = FindObjectsByType<KeypadUIController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#endif

        _kanvas = new GameObject("KanvasCrosshair");
        _kanvas.transform.SetParent(transform, false);
        var kanvas = _kanvas.AddComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 50;
        var skala = _kanvas.AddComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.matchWidthOrHeight = 0.5f;

        var go = new GameObject("Crosshair", typeof(RectTransform));
        go.transform.SetParent(_kanvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(ukuran, ukuran);
        _gambar = go.AddComponent<RawImage>();
        _gambar.texture = tekstur;
        _gambar.color = warnaNormal;
        _gambar.raycastTarget = false;
        if (tekstur == null) Debug.LogWarning("[CrosshairHUD] Tekstur belum diisi. Seret Crosshair_04 (OccaSoftware) ke slot Tekstur.");
    }

    void LateUpdate()
    {
        if (_gambar == null) return;

        // ada layar yang butuh mouse? (pause, catatan, keypad pintu, keypad lab, ending)
        bool butuhMouse = Time.timeScale == 0f || NoteInteractable.SedangMembaca || KeypadHUD.SedangTerbuka
                          || GameManager.SudahBerakhir || KeypadLabTerbuka();
        if (!butuhMouse)
        {
            // penjaga kursor: saat bermain kursor selalu terkunci & tidak terlihat, hanya crosshair
            if (Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
            if (Cursor.visible) Cursor.visible = false;
        }

        bool tampil = !butuhMouse && Cursor.lockState == CursorLockMode.Locked;
        if (_gambar.enabled != tampil) _gambar.enabled = tampil;
        if (!tampil) return;

        _gambar.rectTransform.sizeDelta = new Vector2(ukuran, ukuran);
        _gambar.color = MembidikInteraksi() ? warnaBisaInteraksi : warnaNormal;
    }

    bool KeypadLabTerbuka()
    {
        if (_keypadLab == null) return false;
        foreach (var k in _keypadLab)
            if (k != null && k.keypadPanel != null && k.keypadPanel.activeInHierarchy) return true;
        return false;
    }

    bool MembidikInteraksi()
    {
        var cam = Camera.main;
        if (cam == null) return false;
        RaycastHit hit;
        if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, jarakInteraksi, ~0, QueryTriggerInteraction.Ignore))
            return false;
        if (hit.collider.GetComponent<IInteractable>() != null) return true;
        // pintu Gedung E & F (dibuka dengan E) juga dianggap bisa di-interaksi
        if (!_tipePintuDicari) { _tipePintuDicari = true; _tipePintu = System.Type.GetType("GedungE.PintuInteraktif, Assembly-CSharp"); }
        return _tipePintu != null && hit.collider.GetComponentInParent(_tipePintu) != null;
    }

    static System.Type _tipePintu;
    static bool _tipePintuDicari;

#if UNITY_EDITOR
    // saat komponen ditambahkan / di-reset: isi tekstur otomatis dengan Crosshair_04 dari OccaSoftware
    void Reset()
    {
        tekstur = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/OccaSoftware/Crosshairs/Art/Textures/Crosshair_04.png");
    }
#endif
}
